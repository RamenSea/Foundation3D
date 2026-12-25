using System;
using NUnit.Framework;
using RamenSea.Foundation3DEditor.AgentGuide;

namespace RamenSea.Foundation3DEditorTests.AgentGuide {
    // Has no Unity code. DotNet/Foundation.Tests also compiles this file.
    public class AgentGuideSectionTests {
        private const string GUIDE = "## Foundation3D\nVersion: {{version}}\n";
        private const string SECTION_1 =
            "<!-- BEGIN:foundation3d -->\n## Foundation3D\nVersion: 1.0.0\n<!-- END:foundation3d -->";
        private const string SECTION_2 =
            "<!-- BEGIN:foundation3d -->\n## Foundation3D\nVersion: 2.0.0\n<!-- END:foundation3d -->";

        [Test]
        public void EmptyFileGetsOnlyTheSection() {
            Assert.AreEqual(SECTION_1 + "\n", AgentGuideSection.Write("", GUIDE, "1.0.0"));
        }
        [Test]
        public void SectionGoesAfterTheTextOfTheGame() {
            Assert.AreEqual($"# My game\n\n{SECTION_1}\n", AgentGuideSection.Write("# My game\n", GUIDE, "1.0.0"));
        }
        [Test]
        public void UpdateKeepsTheTextOfTheGame() {
            var updated = AgentGuideSection.Write($"# My game\n\n{SECTION_1}\n\n  More rules", GUIDE, "2.0.0");
            Assert.AreEqual($"# My game\n\n{SECTION_2}\n\n  More rules", updated);
        }
        [Test]
        public void SecondWriteChangesNothing() {
            var text = AgentGuideSection.Write("# My game", GUIDE, "1.0.0");
            Assert.AreEqual(text, AgentGuideSection.Write(text, GUIDE, "1.0.0"));
        }
        [Test]
        public void KeepsWindowsLineEndings() {
            var text = AgentGuideSection.Write("# My game\r\n", GUIDE, "1.0.0");
            Assert.AreEqual($"# My game\n\n{SECTION_1}\n".Replace("\n", "\r\n"), text);
            Assert.AreEqual(text, AgentGuideSection.Write(text, GUIDE.Replace("\n", "\r\n"), "1.0.0"));
        }
        [TestCase("/repo/My Game/CLAUDE.md", "# Rules\n@AGENTS.md", true)]
        [TestCase("/repo/My Game/CLAUDE.md", SECTION_1, true)]
        [TestCase("/repo/My Game/.claude/CLAUDE.md", "@../AGENTS.md", true)]
        [TestCase("/repo/CLAUDE.md", "@My\\ Game/AGENTS.md", true)]
        [TestCase("/repo/My Game/CLAUDE.md", "See AGENTS.md or `@AGENTS.md`", false)]
        [TestCase("/repo/My Game/.claude/CLAUDE.md", "@AGENTS.md", false)]
        [TestCase("/repo/CLAUDE.md", "@AGENTS.md", false)]
        public void FindsAnImportOfTheAgentsFile(string claudePath, string claudeText, bool isLoaded) {
            Assert.AreEqual(isLoaded, AgentGuideSection.IsLoadedBy(claudePath, claudeText, "/repo/My Game/AGENTS.md"));
        }
        [TestCase(AgentGuideSection.BEGIN + "\nText")]
        [TestCase("Text\n" + AgentGuideSection.END)]
        [TestCase(AgentGuideSection.END + "\n" + AgentGuideSection.BEGIN)]
        [TestCase(SECTION_1 + "\n" + SECTION_1)]
        public void BrokenMarkersThrow(string text) {
            Assert.IsTrue(AgentGuideSection.Contains(text));
            Assert.Throws<FormatException>(() => AgentGuideSection.Write(text, GUIDE, "1.0.0"));
        }
    }
}
