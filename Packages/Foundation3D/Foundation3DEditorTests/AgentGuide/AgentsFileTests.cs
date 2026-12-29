#nullable enable
using System;
using System.IO;
using System.Text;
using NUnit.Framework;
using RamenSea.Foundation3DEditor.AgentGuide;

namespace RamenSea.Foundation3DEditorTests.AgentGuide
{
    public class AgentsFileTests
    {
        private const string GUIDE = "Version: {{version}}";
        private string _root = "";
        private string _game = "";

        private AgentsFile file => new(_game);

        private string Make(string path, string text)
        {
            var fullPath = Path.GetFullPath(Path.Combine(_root, path));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
            File.WriteAllText(fullPath, text);
            return fullPath;
        }

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            _game = Path.Combine(_root, "repo", "Game");
            Directory.CreateDirectory(_game);
        }
        [TearDown]
        public void TearDown() => Directory.Delete(_root, true);

        [Test]
        public void WritesTheGuideOnce()
        {
            Assert.IsTrue(file.Write(GUIDE, "1.0.0"));
            Assert.IsFalse(file.Write(GUIDE, "1.0.0"));
            Assert.IsTrue(file.Update(GUIDE, "2.0.0"));
            StringAssert.Contains("Version: 2.0.0", File.ReadAllText(file.path));
        }
        [Test]
        public void AnUpdateDoesNotAddTheSection()
        {
            Assert.IsFalse(file.Update(GUIDE, "1.0.0"));
            Assert.IsFalse(File.Exists(file.path));
            Make("repo/Game/AGENTS.md", "# Game");
            Assert.IsFalse(file.Update(GUIDE, "1.0.0"));
            Assert.AreEqual("# Game", File.ReadAllText(file.path));
        }
        private static readonly TestCaseData[] s_encodings = {
            new TestCaseData(new UTF8Encoding(false)).SetName("KeepsUtf8"),
            new TestCaseData(new UTF8Encoding(true)).SetName("KeepsUtf8WithAByteOrderMark"),
            new TestCaseData(new UnicodeEncoding(false, true)).SetName("KeepsUtf16LittleEndian"),
            new TestCaseData(new UnicodeEncoding(true, true)).SetName("KeepsUtf16BigEndian"),
        };
        [TestCaseSource(nameof(s_encodings))]
        public void KeepsTheEncoding(Encoding encoding)
        {
            File.WriteAllText(file.path, "# Mein Spiel für Zoë\n", encoding);
            var before = File.ReadAllBytes(file.path);
            file.Write(GUIDE, "1.0.0");
            var after = File.ReadAllBytes(file.path);
            CollectionAssert.AreEqual(before, after[..before.Length]);
            StringAssert.Contains("Version: 1.0.0", encoding.GetString(after));
        }
        [TestCase("5A 6F EB 0A", TestName = "ThrowsForLatin1")]
        [TestCase("EF BB BF 5A 6F EB 0A", TestName = "ThrowsForLatin1AfterAUtf8ByteOrderMark")]
        [TestCase("FF FE 5A 00 00 D8 0A 00", TestName = "ThrowsForInvalidUtf16")]
        [TestCase("5A 00 6F 00 0A 00", TestName = "ThrowsForUtf16WithoutAByteOrderMark")]
        public void ThrowsForAnEncodingThatItCanNotKeep(string hex)
        {
            var before = Convert.FromHexString(hex.Replace(" ", ""));
            File.WriteAllBytes(file.path, before);
            var error = Assert.Throws<InvalidDataException>(() => file.Write(GUIDE, "1.0.0"));
            StringAssert.Contains(file.path, error!.Message);
            CollectionAssert.AreEqual(before, File.ReadAllBytes(file.path));
        }
        [TestCase("repo/Game/CLAUDE.md")]
        [TestCase("repo/Game/.claude/CLAUDE.md")]
        [TestCase("repo/Game/CLAUDE.local.md")]
        [TestCase("repo/CLAUDE.md")]
        public void FindsAClaudeFileWithoutAnImport(string path)
        {
            var claudePath = Make(path, "# Rules");
            Assert.AreEqual(claudePath, file.FindClaudeFileThatHidesIt(_root));
        }
        [Test]
        public void FindsTheNearestClaudeFile()
        {
            Make("repo/CLAUDE.md", "# Rules");
            var nearest = Make("repo/Game/CLAUDE.md", "# Rules");
            Assert.AreEqual(nearest, file.FindClaudeFileThatHidesIt(_root));
        }
        [Test]
        public void OneImportIsEnough()
        {
            Make("repo/Game/CLAUDE.md", "# Rules");
            Make("repo/CLAUDE.md", "@Game/AGENTS.md");
            Assert.IsNull(file.FindClaudeFileThatHidesIt(_root));
        }
        [Test]
        public void TheClaudeFileOfTheUserDoesNotCount()
        {
            var realFile = file.FindClaudeFileThatHidesIt(_root);
            Make(".claude/CLAUDE.md", "# My rules");
            Assert.AreEqual(realFile, file.FindClaudeFileThatHidesIt(_root));
        }
    }
}
