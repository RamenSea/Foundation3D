using System;
using System.Linq;
using NUnit.Framework;
using RamenSea.Foundation3DEditor.AgentGuide;

namespace RamenSea.Foundation3DEditorTests.AgentGuide
{
    public class SharedCodeTests
    {
        private static AssemblyDefinition Assembly(string name, bool noEngineReferences, params string[] references) =>
            new() { name = name, folder = $"Assets/{name}", noEngineReferences = noEngineReferences, references = references };

        private static AssemblyDefinition Tests(string name, bool noEngineReferences, params string[] references)
        {
            var assembly = Assembly(name, noEngineReferences, references);
            assembly.libraries = new[] { SharedCode.NUNIT };
            return assembly;
        }

        private static string[] Names(SharedCode code) => code.assemblies.Select(assembly => assembly.name).ToArray();

        [Test]
        public void FindsSharedCodeAndItsTestsButNoUnityCode()
        {
            var code = SharedCode.Find(new[] {
                Tests("Shared.Tests", true, "Shared", "UnityEngine.TestRunner", "UnityEditor.TestRunner"),
                Assembly("Shared", true, "Foundation"),
                Assembly("Game", false, "Foundation", "Shared"),
                Assembly("OtherLibrary", true),
            });
            Assert.AreEqual(new[] { "Shared", "Shared.Tests" }, Names(code));
            Assert.IsEmpty(code.leftOut);
            Assert.IsEmpty(code.missingPackages);
        }
        [Test]
        public void FindsAssembliesThatSharedCodeUses()
        {
            var code = SharedCode.Find(new[] {
                Assembly("Shared", true, "Foundation", "Numbers"), Assembly("Numbers", true, "Base"), Assembly("Base", true),
            });
            Assert.AreEqual(new[] { "Base", "Numbers", "Shared" }, Names(code));
        }
        [Test]
        public void FindsCodeThatUsesFoundationThroughSharedCode()
        {
            var code = SharedCode.Find(new[] {
                Tests("Rules.Tests", true, "Rules"), Assembly("Rules", true, "Shared"), Assembly("Shared", true, "Foundation"),
            });
            Assert.AreEqual(new[] { "Rules", "Shared", "Rules.Tests" }, Names(code));
        }
        [Test]
        public void FindsTestsOfAssembliesThatSharedCodeUses()
        {
            var code = SharedCode.Find(new[] {
                Assembly("Shared", true, "Foundation", "Numbers"),
                Assembly("Numbers", true),
                Assembly("Numbers.Tests", true, "Numbers", "UnityEngine.TestRunner"),
                Tests("Game.Tests", false, "Foundation"),
            });
            Assert.AreEqual(new[] { "Numbers", "Shared", "Numbers.Tests" }, Names(code));
            Assert.AreEqual(new[] { ("Game.Tests", "noEngineReferences is not true") }, code.leftOut);
        }
        [Test]
        public void TellsWhyATestAssemblyIsLeftOut()
        {
            var code = SharedCode.Find(new[] {
                Assembly("Shared", true, "Foundation"),
                Assembly("Game", false, "Shared"),
                Tests("A", false, "Shared"),
                Tests("B", true, "Shared", "Game"),
                Tests("NotOfSharedCode", false, "Game"),
            });
            Assert.AreEqual(new[] { "Shared" }, Names(code));
            Assert.AreEqual(new[] {
                ("A", "noEngineReferences is not true"), ("B", "it references Game, which can use Unity"),
            }, code.leftOut);
        }
        [Test]
        public void TellsWhySharedCodeIsLeftOut()
        {
            var code = SharedCode.Find(new[] {
                Assembly("Shared", true, "Foundation", "Numbers"), Assembly("Numbers", true, "Library"), Assembly("Library", false),
                Tests("Shared.Tests", true, "Shared"),
            });
            Assert.IsEmpty(code.assemblies);
            Assert.AreEqual(new[] {
                ("Shared", "it references Numbers, which can use Unity"), ("Shared.Tests", "it references Shared, which can use Unity"),
            }, code.leftOut);
        }
        [Test]
        public void ListsPackagesThatAreNotInTheProject()
        {
            var shared = Assembly("Shared", true, "Foundation", "UniTask");
            shared.libraries = new[] { "Newtonsoft.Json.dll" };
            Assert.AreEqual(new[] { "Newtonsoft.Json.dll", "UniTask" }, SharedCode.Find(new[] { shared }).missingPackages);
        }
        [Test]
        public void AnAssemblyInsideAnotherFolderIsNotCompiledTwice()
        {
            var shared = Assembly("Shared", true, "Foundation");
            shared.otherFolders = new[] { "Assets/More" };
            var tests = Tests("Shared.Tests", true, "Shared");
            tests.folder = "Assets/Shared/Tests";
            tests.otherFolders = new[] { "Assets/Shared/Cases" };
            var near = Assembly("Shared2", true);
            Assert.AreEqual(new[] {
                "<Compile Include=\"../Assets/Shared/**/*.cs\" Exclude=\"../Assets/Shared/Cases/**;../Assets/Shared/Tests/**\" LinkBase=\"Source\" />",
                "<Compile Include=\"../Assets/More/**/*.cs\" LinkBase=\"Source\" />",
                "<Compile Include=\"../Assets/Shared/Tests/**/*.cs\" LinkBase=\"Source\" />",
                "<Compile Include=\"../Assets/Shared/Cases/**/*.cs\" LinkBase=\"Source\" />",
            }, SharedCode.CompileItems(new[] { shared, tests }, new[] { shared, tests, near }, Array.Empty<string>()));
        }
        [Test]
        public void AFolderOfAPackageAssemblyIsNotCompiled()
        {
            var shared = Assembly("Shared", true, "Foundation");
            Assert.AreEqual("<Compile Include=\"../Assets/Shared/**/*.cs\" Exclude=\"../Assets/Shared/Hooks/**\" LinkBase=\"Source\" />",
                SharedCode.CompileItems(new[] { shared }, new[] { shared }, new[] { "Assets/Shared/Hooks" }).Single());
        }
        [Test]
        public void EscapesTheFolder()
        {
            var shared = Assembly("A & B (50%) $@;'", true, "Foundation");
            Assert.AreEqual("<Compile Include=\"../Assets/A %26 B %2850%25%29 %24%40%3B%27/**/*.cs\" LinkBase=\"Source\" />",
                SharedCode.CompileItems(new[] { shared }, new[] { shared }, Array.Empty<string>()).Single());
        }
    }
}
