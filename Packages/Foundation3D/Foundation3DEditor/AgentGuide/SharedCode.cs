#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace RamenSea.Foundation3DEditor.AgentGuide
{
    // What an assembly definition file says. The names of the references are not GUIDs.
    internal sealed class AssemblyDefinition
    {
        public required string name;
        public required string folder; // From the project folder, such as Assets/Scripts/Shared.
        public string[] otherFolders = Array.Empty<string>(); // The folders of its assembly definition references.
        public string[] references = Array.Empty<string>();
        public string[] libraries = Array.Empty<string>(); // Such as nunit.framework.dll.
        public bool noEngineReferences;

        public bool isTest => this.libraries.Contains(SharedCode.NUNIT) || this.references.Any(SharedCode.IsTestRunner);
        public IEnumerable<string> folders => this.otherFolders.Prepend(this.folder);
    }

    // Finds the assemblies that the project DotNet can build: those that reference Foundation, also through another one of
    // them, what they use, and the tests of both. None of them uses Unity.
    internal sealed class SharedCode
    {
        public const string NUNIT = "nunit.framework.dll";
        private const string FOUNDATION = "Foundation";

        public readonly List<AssemblyDefinition> assemblies = new();
        public readonly List<(string name, string reason)> leftOut = new();
        // Packages and libraries that the assemblies use. The project DotNet does not have them.
        public readonly List<string> missingPackages = new();

        public static bool IsTestRunner(string reference) =>
            reference == "UnityEngine.TestRunner" || reference == "UnityEditor.TestRunner";

        // all: the assembly definitions in Assets.
        public static SharedCode Find(IReadOnlyCollection<AssemblyDefinition> all)
        {
            var byName = all.ToDictionary(assembly => assembly.name);
            var reasons = ReasonsToLeaveOut(byName);

            var found = new HashSet<string>();
            void Add(string name)
            {
                // Also what shared code uses, or it does not compile.
                if (byName.TryGetValue(name, out var assembly) && !reasons.ContainsKey(name) && found.Add(name))
                {
                    Array.ForEach(assembly.references, Add);
                }
            }
            // Also the assemblies that are meant as shared code but reference one that can use Unity. The report names them.
            var meant = MeantAsSharedCode(all);
            foreach (var name in meant)
            {
                Add(name);
            }
            meant.UnionWith(found);
            var tests = all.Where(assembly => assembly.isTest && assembly.references.Any(
                reference => reference == FOUNDATION || meant.Contains(reference))).ToList();
            tests.ForEach(test => Add(test.name));

            var result = new SharedCode();
            result.assemblies.AddRange(byName.Values.Where(assembly => found.Contains(assembly.name))
                .OrderBy(assembly => assembly.isTest).ThenBy(assembly => assembly.folder, StringComparer.Ordinal));
            result.leftOut.AddRange(tests.Select(test => test.name).Union(meant).Where(reasons.ContainsKey)
                .OrderBy(name => name, StringComparer.Ordinal).Select(name => (name, reasons[name])));
            result.missingPackages.AddRange(result.assemblies
                .SelectMany(assembly => assembly.references.Where(reference =>
                    reference != FOUNDATION && !IsTestRunner(reference) && !byName.ContainsKey(reference))
                    .Concat(assembly.libraries.Where(library => library != NUNIT)))
                .Distinct().OrderBy(name => name, StringComparer.Ordinal));
            return result;
        }

        private static HashSet<string> MeantAsSharedCode(IReadOnlyCollection<AssemblyDefinition> all)
        {
            var meant = new HashSet<string>();
            // An assembly can use Foundation only through another one, and Unity does not add that reference to it.
            for (var isChanged = true; isChanged;)
            {
                isChanged = false;
                foreach (var assembly in all.Where(assembly => assembly.noEngineReferences && assembly.references.Any(
                             reference => reference == FOUNDATION || meant.Contains(reference))))
                {
                    isChanged |= meant.Add(assembly.name);
                }
            }
            return meant;
        }

        private static Dictionary<string, string> ReasonsToLeaveOut(Dictionary<string, AssemblyDefinition> byName)
        {
            var reasons = byName.Values.Where(assembly => !assembly.noEngineReferences)
                .ToDictionary(assembly => assembly.name, _ => "noEngineReferences is not true");
            // An assembly that references one of these can not compile either.
            for (var isChanged = true; isChanged;)
            {
                isChanged = false;
                foreach (var assembly in byName.Values.Where(assembly => !reasons.ContainsKey(assembly.name)))
                {
                    var reference = assembly.references.FirstOrDefault(reasons.ContainsKey);
                    if (reference != null)
                    {
                        reasons[assembly.name] = $"it references {reference}, which can use Unity";
                        isChanged = true;
                    }
                }
            }
            return reasons;
        }

        // The Compile items for SharedTests.csproj. An assembly definition in a folder inside another one takes its files from it.
        // packageFolders: folders in Assets that belong to an assembly of a package.
        public static IEnumerable<string> CompileItems(IEnumerable<AssemblyDefinition> assemblies,
            IEnumerable<AssemblyDefinition> all, IEnumerable<string> packageFolders)
        {
            var allFolders = all.SelectMany(assembly => assembly.folders).Concat(packageFolders).Distinct().ToList();
            foreach (var folder in assemblies.SelectMany(assembly => assembly.folders))
            {
                var inside = allFolders.Where(other => other.StartsWith(folder + "/", StringComparison.Ordinal))
                    .OrderBy(other => other, StringComparer.Ordinal).Select(other => $"../{Escape(other)}/**").ToList();
                var exclude = inside.Count > 0 ? $" Exclude=\"{string.Join(";", inside)}\"" : "";
                yield return $"<Compile Include=\"../{Escape(folder)}/**/*.cs\"{exclude} LinkBase=\"Source\" />";
            }
        }

        // The characters that MSBuild or XML reads as code.
        private static string Escape(string path) =>
            string.Concat(path.Select(c => "%$@;()'*?&<>\"".Contains(c) ? $"%{(int)c:X2}" : c.ToString()));
    }
}
