#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace RamenSea.Foundation3DEditor.AgentGuide
{
    // The folder DotNet of a game, from the template in Documentation~/TestsWithoutUnity.
    // The package owns DotNet/Foundation3D. The game owns the other files, so this writes them only one time.
    internal sealed class TestProject
    {
        public const string README_PATH = "Documentation~/TestsWithoutUnity/README.md";
        private const string TEMPLATE_PATH = "Documentation~/TestsWithoutUnity/DotNet";
        public const string PROJECT_FILE = "SharedTests.csproj";
        private const string PACKAGE_FOLDER = "Foundation3D";
        private const string SETTINGS_FILE = "Tests.props";

        private readonly string _template;
        public readonly string folder;

        public TestProject(string packagePath, string projectPath)
        {
            this._template = Path.Combine(packagePath, TEMPLATE_PATH);
            this.folder = Path.Combine(projectPath, "DotNet");
        }

        private string packageFolder => Path.Combine(this.folder, PACKAGE_FOLDER);

        public bool isInstalled => File.Exists(Path.Combine(this.packageFolder, SETTINGS_FILE));
        public bool canInstall => !Directory.Exists(this.folder) || !Directory.EnumerateFileSystemEntries(this.folder).Any();

        // Makes the folder with these Compile items. With none, the examples of the template stay.
        // temporaryFolder: a path on the same drive with nothing there, so that an error leaves no half folder.
        public void Install(IReadOnlyCollection<string> compileItems, string temporaryFolder)
        {
            if (!this.canInstall)
            {
                throw new InvalidOperationException($"{this.folder} is not empty.");
            }
            foreach (var path in FilesIn(this._template))
            {
                var text = File.ReadAllText(Path.Combine(this._template, path));
                // Unity removes a .gitignore from a package, so it has another name there.
                Write(Path.Combine(temporaryFolder, path == "gitignore.txt" ? ".gitignore" : path),
                    path == PROJECT_FILE ? WithCompileItems(text, compileItems) : text);
            }
            if (Directory.Exists(this.folder))
            {
                Directory.Delete(this.folder);
            }
            Directory.Move(temporaryFolder, this.folder);
        }

        // Makes DotNet/Foundation3D the same as in the package. Returns false if it was already.
        public bool Update()
        {
            var source = Path.Combine(this._template, PACKAGE_FOLDER);
            var paths = FilesIn(source).ToList();
            var isChanged = false;
            // First, because on macOS and Windows a new name can differ from the old name only in its case.
            foreach (var path in FilesIn(this.packageFolder).Except(paths).ToList())
            {
                File.Delete(Path.Combine(this.packageFolder, path));
                isChanged = true;
            }
            foreach (var path in paths)
            {
                var text = File.ReadAllText(Path.Combine(source, path));
                var target = Path.Combine(this.packageFolder, path);
                // Git can change the line endings.
                if (!File.Exists(target) || WithoutCarriageReturns(File.ReadAllText(target)) != WithoutCarriageReturns(text))
                {
                    Write(target, text);
                    isChanged = true;
                }
            }
            return isChanged;
        }

        public static string WithCompileItems(string projectText, IReadOnlyCollection<string> compileItems)
        {
            if (compileItems.Count == 0)
            {
                return projectText;
            }
            var examples = new Regex(@"(?:[ \t]*<Compile Include=""\.\./Assets/[^\n]*\n)+");
            if (examples.Matches(projectText).Count != 1)
            {
                throw new InvalidOperationException($"{PROJECT_FILE} in the package has no place for the shared code.");
            }
            var newLine = projectText.Contains("\r\n") ? "\r\n" : "\n";
            return examples.Replace(projectText, _ => string.Concat(compileItems.Select(item => $"        {item}{newLine}")));
        }

        // Without hidden files, such as .DS_Store.
        private static IEnumerable<string> FilesIn(string folder) =>
            Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
                .Where(path => !Path.GetFileName(path).StartsWith('.'))
                .Select(path => Path.GetRelativePath(folder, path).Replace('\\', '/'));

        private static string WithoutCarriageReturns(string text) => text.Replace("\r\n", "\n");

        private static void Write(string path, string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, text);
        }
    }
}
