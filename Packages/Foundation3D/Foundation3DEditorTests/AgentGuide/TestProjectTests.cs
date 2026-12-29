#nullable enable
using System;
using System.IO;
using System.Runtime.CompilerServices;
using NUnit.Framework;
using RamenSea.Foundation3DEditor.AgentGuide;

namespace RamenSea.Foundation3DEditorTests.AgentGuide
{
    // Uses the real template of the package.
    public class TestProjectTests
    {
        private const string ITEM = "<Compile Include=\"../Assets/Code/**/*.cs\" LinkBase=\"Source\" />";

        private string _game = null!;
        private TestProject _project = null!;

        private static string PackagePath([CallerFilePath] string path = "") =>
            Path.GetFullPath(Path.Combine(Path.GetDirectoryName(path)!, "../.."));

        private string PathOf(string file) => Path.Combine(_game, "DotNet", file);
        private void Install(params string[] items) => _project.Install(items, Path.Combine(_game, "Temp", "New"));

        [SetUp]
        public void SetUp()
        {
            _game = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(Path.Combine(_game, "Temp"));
            _project = new TestProject(PackagePath(), _game);
        }
        [TearDown]
        public void TearDown() => Directory.Delete(_game, true);

        [Test]
        public void InstallWritesTheTemplateWithTheFoundCode()
        {
            Assert.IsTrue(_project.canInstall);
            Install(ITEM);
            Assert.IsTrue(_project.isInstalled);
            Assert.IsFalse(_project.canInstall);
            Assert.IsTrue(File.Exists(PathOf(".gitignore")));
            Assert.IsFalse(File.Exists(PathOf("gitignore.txt")));
            var text = File.ReadAllText(PathOf(TestProject.PROJECT_FILE));
            StringAssert.Contains(ITEM, text);
            StringAssert.DoesNotContain("../Assets/Scripts", text);
            Assert.IsFalse(_project.Update());
        }
        [Test]
        public void InstallWithoutSharedCodeKeepsTheExamples()
        {
            Install();
            StringAssert.Contains("../Assets/Scripts/Shared/", File.ReadAllText(PathOf(TestProject.PROJECT_FILE)));
        }
        [Test]
        public void AnEmptyFolderDoesNotStopTheInstall()
        {
            Directory.CreateDirectory(PathOf(""));
            Install(ITEM);
            Assert.IsTrue(_project.isInstalled);
        }
        [Test]
        public void AFailedInstallChangesNothing()
        {
            Directory.CreateDirectory(PathOf(""));
            File.WriteAllText(Path.Combine(_game, "Temp", "New"), "");
            Assert.Catch<IOException>(() => Install(ITEM));
            Assert.IsTrue(Directory.Exists(PathOf("")));
            Assert.IsTrue(_project.canInstall);
        }
        [Test]
        public void AnotherDotNetFolderStays()
        {
            Directory.CreateDirectory(PathOf(""));
            File.WriteAllText(PathOf("Server.csproj"), "mine");
            Assert.IsFalse(_project.canInstall);
            Assert.IsFalse(_project.isInstalled);
            Assert.Throws<InvalidOperationException>(() => Install(ITEM));
            Assert.AreEqual(1, Directory.GetFileSystemEntries(PathOf("")).Length);
        }
        [Test]
        public void UpdateReplacesOnlyTheFolderOfThePackage()
        {
            Install(ITEM);
            File.WriteAllText(PathOf(TestProject.PROJECT_FILE), "mine");
            var settings = PathOf("Foundation3D/Tests.props");
            var text = File.ReadAllText(settings);
            File.WriteAllText(settings, "old");
            File.WriteAllText(PathOf("Foundation3D/Old.cs"), "old");
            Assert.IsTrue(_project.Update());
            Assert.AreEqual(text, File.ReadAllText(settings));
            Assert.IsFalse(File.Exists(PathOf("Foundation3D/Old.cs")));
            Assert.AreEqual("mine", File.ReadAllText(PathOf(TestProject.PROJECT_FILE)));
            Assert.IsFalse(_project.Update());
        }
        [Test]
        public void UpdateKeepsAHiddenFile()
        {
            Install(ITEM);
            File.WriteAllText(PathOf("Foundation3D/.DS_Store"), "");
            Assert.IsFalse(_project.Update());
            Assert.IsTrue(File.Exists(PathOf("Foundation3D/.DS_Store")));
        }
        [Test]
        public void UpdateAddsAMissingFile()
        {
            Install(ITEM);
            File.Delete(PathOf("Foundation3D/tests.runsettings"));
            Assert.IsTrue(_project.Update());
            Assert.IsTrue(File.Exists(PathOf("Foundation3D/tests.runsettings")));
        }
        [Test]
        public void OtherLineEndingsAreNoUpdate()
        {
            Install(ITEM);
            foreach (var path in Directory.GetFiles(PathOf("Foundation3D")))
            {
                File.WriteAllText(path, File.ReadAllText(path).Replace("\r\n", "\n").Replace("\n", "\r\n"));
            }
            Assert.IsFalse(_project.Update());
        }
    }
}
