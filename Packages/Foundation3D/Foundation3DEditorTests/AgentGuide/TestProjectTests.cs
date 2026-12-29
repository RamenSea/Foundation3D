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

        private string game = null!;
        private TestProject project = null!;

        private static string PackagePath([CallerFilePath] string path = "") =>
            Path.GetFullPath(Path.Combine(Path.GetDirectoryName(path)!, "../.."));

        private string PathOf(string file) => Path.Combine(this.game, "DotNet", file);
        private void Install(params string[] items) => this.project.Install(items, Path.Combine(this.game, "Temp", "New"));

        [SetUp]
        public void SetUp()
        {
            this.game = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(Path.Combine(this.game, "Temp"));
            this.project = new TestProject(PackagePath(), this.game);
        }
        [TearDown]
        public void TearDown() => Directory.Delete(this.game, true);

        [Test]
        public void InstallWritesTheTemplateWithTheFoundCode()
        {
            Assert.IsTrue(this.project.canInstall);
            this.Install(ITEM);
            Assert.IsTrue(this.project.isInstalled);
            Assert.IsFalse(this.project.canInstall);
            Assert.IsTrue(File.Exists(this.PathOf(".gitignore")));
            Assert.IsFalse(File.Exists(this.PathOf("gitignore.txt")));
            var text = File.ReadAllText(this.PathOf(TestProject.PROJECT_FILE));
            StringAssert.Contains(ITEM, text);
            StringAssert.DoesNotContain("../Assets/Scripts", text);
            Assert.IsFalse(this.project.Update());
        }
        [Test]
        public void InstallWithoutSharedCodeKeepsTheExamples()
        {
            this.Install();
            StringAssert.Contains("../Assets/Scripts/Shared/", File.ReadAllText(this.PathOf(TestProject.PROJECT_FILE)));
        }
        [Test]
        public void AnEmptyFolderDoesNotStopTheInstall()
        {
            Directory.CreateDirectory(this.PathOf(""));
            this.Install(ITEM);
            Assert.IsTrue(this.project.isInstalled);
        }
        [Test]
        public void AFailedInstallChangesNothing()
        {
            Directory.CreateDirectory(this.PathOf(""));
            File.WriteAllText(Path.Combine(this.game, "Temp", "New"), "");
            Assert.Catch<IOException>(() => this.Install(ITEM));
            Assert.IsTrue(Directory.Exists(this.PathOf("")));
            Assert.IsTrue(this.project.canInstall);
        }
        [Test]
        public void AnotherDotNetFolderStays()
        {
            Directory.CreateDirectory(this.PathOf(""));
            File.WriteAllText(this.PathOf("Server.csproj"), "mine");
            Assert.IsFalse(this.project.canInstall);
            Assert.IsFalse(this.project.isInstalled);
            Assert.Throws<InvalidOperationException>(() => this.Install(ITEM));
            Assert.AreEqual(1, Directory.GetFileSystemEntries(this.PathOf("")).Length);
        }
        [Test]
        public void UpdateReplacesOnlyTheFolderOfThePackage()
        {
            this.Install(ITEM);
            File.WriteAllText(this.PathOf(TestProject.PROJECT_FILE), "mine");
            var settings = this.PathOf("Foundation3D/Tests.props");
            var text = File.ReadAllText(settings);
            File.WriteAllText(settings, "old");
            File.WriteAllText(this.PathOf("Foundation3D/Old.cs"), "old");
            Assert.IsTrue(this.project.Update());
            Assert.AreEqual(text, File.ReadAllText(settings));
            Assert.IsFalse(File.Exists(this.PathOf("Foundation3D/Old.cs")));
            Assert.AreEqual("mine", File.ReadAllText(this.PathOf(TestProject.PROJECT_FILE)));
            Assert.IsFalse(this.project.Update());
        }
        [Test]
        public void UpdateKeepsAHiddenFile()
        {
            this.Install(ITEM);
            File.WriteAllText(this.PathOf("Foundation3D/.DS_Store"), "");
            Assert.IsFalse(this.project.Update());
            Assert.IsTrue(File.Exists(this.PathOf("Foundation3D/.DS_Store")));
        }
        [Test]
        public void UpdateAddsAMissingFile()
        {
            this.Install(ITEM);
            File.Delete(this.PathOf("Foundation3D/tests.runsettings"));
            Assert.IsTrue(this.project.Update());
            Assert.IsTrue(File.Exists(this.PathOf("Foundation3D/tests.runsettings")));
        }
        [Test]
        public void OtherLineEndingsAreNoUpdate()
        {
            this.Install(ITEM);
            foreach (var path in Directory.GetFiles(this.PathOf("Foundation3D")))
            {
                File.WriteAllText(path, File.ReadAllText(path).Replace("\r\n", "\n").Replace("\n", "\r\n"));
            }
            Assert.IsFalse(this.project.Update());
        }
    }
}
