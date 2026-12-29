using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace RamenSea.Foundation3DEditor.AgentGuide
{
    // Puts the agent guide of the package in the AGENTS.md of the game, and the project for tests without Unity in the folder
    // DotNet. Updates the parts that the package owns when the package changes.
    public static class AgentGuideInstaller
    {
        public const string PACKAGE_NAME = "com.ramensea.foundation3d";
        public const string GUIDE_PATH = "Documentation~/AgentGuide.md";
        public const string MENU_ITEM_ROUTE = Tools.Tools.TOOL_MENU_PATH_BASE + "Install Agent Guide";

        private static string projectPath => Path.GetDirectoryName(Application.dataPath);
        private static AgentsFile agentsFile => new(projectPath);

        // Also for the command line: -executeMethod RamenSea.Foundation3DEditor.AgentGuide.AgentGuideInstaller.Install
        [MenuItem(MENU_ITEM_ROUTE)]
        public static void Install()
        {
            var package = PackageInfo.FindForPackageName(PACKAGE_NAME);
            var changed = agentsFile.Write(ReadGuide(package), package.version);
            Debug.Log($"{agentsFile.path} {(changed ? "now has" : "already has")} the Foundation3D {package.version} guide.");
            WarnIfClaudeSkipsAgentsFile();
            InstallTests(package);
        }

        private static void InstallTests(PackageInfo package)
        {
            var tests = new TestProject(package.resolvedPath, projectPath);
            var (definitions, packageFolders) = ReadAssemblyDefinitions();
            var shared = SharedCode.Find(definitions);
            var report = new StringBuilder();
            var isNew = tests.canInstall;
            if (isNew)
            {
                tests.Install(SharedCode.CompileItems(shared.assemblies, definitions, packageFolders).ToList(),
                    Path.Combine(projectPath, FileUtil.GetUniqueTempPathInProject()));
                report.AppendLine($"Made {tests.folder}, which runs the tests of shared code without Unity.");
            }
            else if (tests.isInstalled)
            {
                report.AppendLine($"{tests.folder}/Foundation3D {(tests.Update() ? "is now" : "was already")} from " +
                                  $"Foundation3D {package.version}. The other files there belong to the game and did not change.");
            }
            else
            {
                Debug.Log($"{tests.folder} is not empty and has no Foundation3D/Tests.props, so nothing changed there. If " +
                          "only Foundation3D is missing, restore it from version control. If the folder is left from an older install, " +
                          "rename it, run this command again and move your changes over. If it is another folder of the game, " +
                          $"add the tests without Unity by hand: read {TestProject.README_PATH} in {package.resolvedPath}.");
                return;
            }

            report.AppendLine().AppendLine("Shared code without Unity: assemblies that reference Foundation, what " +
                                           "they use, and the tests of both:");
            AppendList(report, shared.assemblies.Select(assembly =>
                $"{assembly.name} in {string.Join(", ", assembly.folders)}{(assembly.isTest ? " (tests)" : "")}"));
            report.AppendLine("Shared code and test assemblies that are left out:");
            AppendList(report, shared.leftOut.Select(assembly => $"{assembly.name}: {assembly.reason}"));

            var steps = new List<string>();
            if (!isNew)
            {
                steps.Add($"Make sure that {TestProject.PROJECT_FILE} has the folders of the assemblies above.");
            }
            else if (shared.assemblies.Count == 0)
            {
                steps.Add($"{TestProject.PROJECT_FILE} has example folders. Set the folders of the shared code and of its tests " +
                          "when the game has them. TheTestsOfTheGameAreHere fails until there is a first test.");
            }
            if (shared.leftOut.Count > 0)
            {
                steps.Add("If an assembly that is left out has code or tests that do not need Unity: set noEngineReferences: true " +
                          "in it and in the assemblies in Assets that it references, and move the files that use Unity out. " +
                          "Or add its folder by hand, without those files.");
            }
            if (shared.missingPackages.Count > 0)
            {
                steps.Add($"Shared code references {string.Join(", ", shared.missingPackages)}. If it uses them, add them to " +
                          $"{TestProject.PROJECT_FILE}, as a NuGet package with the same version as in Unity.");
            }
            steps.Add($"Run in {tests.folder}: dotnet test. It needs the .NET 10 SDK. {UnitySdk()}");
            if (isNew && shared.assemblies.Count > 0)
            {
                steps.Add("If ThereIsNoNewFault fails for old code, read \"Known faults\" in " +
                          $"{TestProject.README_PATH} of the package.");
            }
            if (shared.assemblies.Count > 0)
            {
                steps.Add($"If the build does not find a type of a library, add the library to {TestProject.PROJECT_FILE}: its NuGet " +
                          "package, or a Reference to its .dll in Assets.");
            }
            steps.Add("Commit AGENTS.md, DotNet and Packages/packages-lock.json.");
            report.AppendLine("Steps that are left:");
            for (var i = 0; i < steps.Count; i++)
            {
                report.AppendLine($"{i + 1}. {steps[i]}");
            }
            Debug.Log(report.ToString());
        }

        private static void AppendList(StringBuilder report, IEnumerable<string> lines) =>
            report.AppendLine(string.Join("\n", lines.Select(line => $"- {line}").DefaultIfEmpty("- none")));

        // Unity 7 has the .NET 10 SDK inside the Editor.
        private static string UnitySdk()
        {
            var name = Application.platform == RuntimePlatform.WindowsEditor ? "dotnet.exe" : "dotnet";
            var path = Path.Combine(EditorApplication.applicationContentsPath, "Resources/Scripting/DotNetSdk", name);
            return File.Exists(path) ? $"Unity has one: {path}" : "";
        }

        // packageFolders: folders in Assets that belong to an assembly of a package.
        private static (List<AssemblyDefinition> definitions, List<string> packageFolders) ReadAssemblyDefinitions()
        {
            var definitions = new Dictionary<string, AssemblyDefinition>();
            var packageFolders = new List<string>();
            foreach (var path in FindInAssets("AssemblyDefinitionAsset"))
            {
                var file = Read<AssemblyDefinitionFile>(path);
                definitions.Add(file.name, new AssemblyDefinition
                {
                    name = file.name,
                    folder = FolderOf(path),
                    references = file.references.Select(NameOf).ToArray(),
                    libraries = file.precompiledReferences,
                    noEngineReferences = file.noEngineReferences,
                });
            }
            // An assembly definition reference puts its folder in an assembly that is in another folder.
            foreach (var path in FindInAssets("AssemblyDefinitionReferenceAsset"))
            {
                if (definitions.TryGetValue(NameOf(Read<AssemblyDefinitionReferenceFile>(path).reference), out var definition))
                {
                    definition.otherFolders = definition.otherFolders.Append(FolderOf(path)).ToArray();
                }
                else
                {
                    packageFolders.Add(FolderOf(path));
                }
            }
            return (definitions.Values.ToList(), packageFolders);
        }

        private static IEnumerable<string> FindInAssets(string type) =>
            AssetDatabase.FindAssets($"t:{type}", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath).Distinct();

        private static T Read<T>(string path) => JsonUtility.FromJson<T>(AssetDatabase.LoadAssetAtPath<TextAsset>(path).text);

        private static string FolderOf(string path) => Path.GetDirectoryName(path).Replace('\\', '/');

        // A reference is the name of an assembly, or "GUID:" and the id of its file.
        private static string NameOf(string reference)
        {
            const string guid = "GUID:";
            var path = reference.StartsWith(guid, StringComparison.Ordinal)
                ? AssetDatabase.GUIDToAssetPath(reference.Substring(guid.Length))
                : "";
            // The file can be in a package, so this path is not a path on the disk.
            return AssetDatabase.AssetPathExists(path) ? Read<AssemblyDefinitionFile>(path).name : reference;
        }

        [Serializable]
        private class AssemblyDefinitionFile
        {
            public string name = "";
            public string[] references = Array.Empty<string>();
            public string[] precompiledReferences = Array.Empty<string>();
            public bool noEngineReferences = false;
        }

        [Serializable]
        private class AssemblyDefinitionReferenceFile
        {
            public string reference = "";
        }

        [InitializeOnLoadMethod]
        private static void OnLoad()
        {
            if (AssetDatabase.IsAssetImportWorkerProcess())
            {
                return;
            }
            Events.registeredPackages += OnRegisteredPackages;
            UpdateInstalled(PackageInfo.FindForPackageName(PACKAGE_NAME));
        }

        private static void OnRegisteredPackages(PackageRegistrationEventArgs args) =>
            UpdateInstalled(args.changedTo.FirstOrDefault(package => package.name == PACKAGE_NAME));

        // Does nothing in a game that did not install them, or that deleted them.
        private static void UpdateInstalled(PackageInfo package)
        {
            if (package != null)
            {
                UpdateGuide(package);
                UpdateTests(package);
            }
        }

        private static void UpdateTests(PackageInfo package)
        {
            var tests = new TestProject(package.resolvedPath, projectPath);
            try
            {
                if (tests.isInstalled && tests.Update())
                {
                    Debug.Log($"Updated {tests.folder}/Foundation3D to Foundation3D {package.version}. Commit the change.");
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Could not update {tests.folder}/Foundation3D: {e}");
            }
        }

        private static void UpdateGuide(PackageInfo package)
        {
            try
            {
                if (agentsFile.Update(ReadGuide(package), package.version))
                {
                    Debug.Log($"Updated the Foundation3D section of {agentsFile.path} to {package.version}. Commit the change.");
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Could not update the Foundation3D section of {agentsFile.path}: {e}");
            }
        }

        private static string ReadGuide(PackageInfo package) =>
            File.ReadAllText(Path.Combine(package.resolvedPath, GUIDE_PATH));

        private static void WarnIfClaudeSkipsAgentsFile()
        {
            var claudePath = agentsFile.FindClaudeFileThatHidesIt(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
            if (claudePath != null)
            {
                Debug.LogWarning($"Claude Code reads {claudePath} and skips {agentsFile.path}. Add a line with only " +
                                 "@AGENTS.md to a CLAUDE.md next to AGENTS.md. Make that file if it is not there.");
            }
        }
    }
}
