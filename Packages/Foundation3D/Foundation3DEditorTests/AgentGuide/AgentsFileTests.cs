#nullable enable
using System;
using System.IO;
using System.Text;
using NUnit.Framework;
using RamenSea.Foundation3DEditor.AgentGuide;

namespace RamenSea.Foundation3DEditorTests.AgentGuide {
    // Has no Unity code. DotNet/Foundation.Tests also compiles this file.
    public class AgentsFileTests {
        private const string GUIDE = "Version: {{version}}";
        private string root = "";
        private string game = "";

        private AgentsFile file => new(this.game);

        private string Make(string path, string text) {
            var fullPath = Path.GetFullPath(Path.Combine(this.root, path));
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
            File.WriteAllText(fullPath, text);
            return fullPath;
        }

        [SetUp]
        public void SetUp() {
            this.root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            this.game = Path.Combine(this.root, "repo", "Game");
            Directory.CreateDirectory(this.game);
        }
        [TearDown]
        public void TearDown() => Directory.Delete(this.root, true);

        [Test]
        public void WritesTheGuideOnce() {
            Assert.IsFalse(this.file.hasSection);
            Assert.IsTrue(this.file.Write(GUIDE, "1.0.0"));
            Assert.IsTrue(this.file.hasSection);
            Assert.IsFalse(this.file.Write(GUIDE, "1.0.0"));
            Assert.IsTrue(this.file.Write(GUIDE, "2.0.0"));
            StringAssert.Contains("Version: 2.0.0", File.ReadAllText(this.file.path));
        }
        private static readonly Encoding[] Encodings = {
            new UTF8Encoding(false), new UTF8Encoding(true), new UnicodeEncoding(false, true), new UnicodeEncoding(true, true),
        };
        [TestCaseSource(nameof(Encodings))]
        public void KeepsTheEncoding(Encoding encoding) {
            File.WriteAllText(this.file.path, "# Mein Spiel für Zoë\n", encoding);
            var before = File.ReadAllBytes(this.file.path);
            this.file.Write(GUIDE, "1.0.0");
            var after = File.ReadAllBytes(this.file.path);
            CollectionAssert.AreEqual(before, after[..before.Length]);
            Assert.AreEqual(encoding.GetPreamble().Length, new StreamReader(this.file.path, encoding).CurrentEncoding.GetPreamble().Length);
        }
        [Test]
        public void ThrowsForAnEncodingThatItCanNotKeep() {
            var latin1 = Encoding.GetEncoding("ISO-8859-1").GetBytes("# Zoë\n");
            File.WriteAllBytes(this.file.path, latin1);
            Assert.Throws<DecoderFallbackException>(() => this.file.Write(GUIDE, "1.0.0"));
            CollectionAssert.AreEqual(latin1, File.ReadAllBytes(this.file.path));
        }
        [TestCase("repo/Game/CLAUDE.md")]
        [TestCase("repo/Game/.claude/CLAUDE.md")]
        [TestCase("repo/Game/CLAUDE.local.md")]
        [TestCase("repo/CLAUDE.md")]
        public void FindsAClaudeFileWithoutAnImport(string path) {
            var claudePath = this.Make(path, "# Rules");
            Assert.AreEqual(claudePath, this.file.FindClaudeFileThatHidesIt(this.root));
        }
        [Test]
        public void OneImportIsEnough() {
            this.Make("repo/Game/CLAUDE.md", "# Rules");
            this.Make("repo/CLAUDE.md", "@Game/AGENTS.md");
            Assert.IsNull(this.file.FindClaudeFileThatHidesIt(this.root));
        }
        [Test]
        public void TheClaudeFileOfTheUserDoesNotCount() {
            Assert.IsNull(this.file.FindClaudeFileThatHidesIt(this.root));
            this.Make(".claude/CLAUDE.md", "# My rules");
            Assert.IsNull(this.file.FindClaudeFileThatHidesIt(this.root));
        }
    }
}
