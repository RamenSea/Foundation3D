#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace RamenSea.Foundation3DEditor.AgentGuide {
    // The AGENTS.md of a game.
    // Has no Unity code. DotNet/Foundation.Tests also compiles this file.
    internal sealed class AgentsFile {
        private readonly string projectPath;
        public readonly string path;

        public AgentsFile(string projectPath) {
            this.projectPath = projectPath;
            this.path = Path.Combine(projectPath, "AGENTS.md");
        }

        public bool hasSection => File.Exists(this.path) && AgentGuideSection.Contains(File.ReadAllText(this.path));

        // Returns false if the file already has this guide. Throws if the file is not UTF-8 or UTF-16, because a write would
        // destroy its special characters.
        public bool Write(string guide, string version) {
            var current = "";
            Encoding encoding = new UTF8Encoding(false, true);
            if (File.Exists(this.path)) {
                using var reader = new StreamReader(this.path, encoding);
                current = reader.ReadToEnd();
                encoding = reader.CurrentEncoding;
            }
            var updated = AgentGuideSection.Write(current, guide, version);
            if (updated == current) {
                return false;
            }
            File.WriteAllText(this.path, updated, encoding);
            return true;
        }

        // The CLAUDE.md that makes Claude Code skip this file, or null. Claude Code also reads the folders above the project,
        // but not the root of the file system. The CLAUDE.md in the home folder of the user does not make it skip this file.
        public string? FindClaudeFileThatHidesIt(string homePath) {
            var userPath = Path.GetFullPath(Path.Combine(homePath, ".claude/CLAUDE.md"));
            var claudePaths = new List<string>();
            for (var folder = new DirectoryInfo(this.projectPath); folder.Parent != null; folder = folder.Parent) {
                claudePaths.AddRange(new[] { "CLAUDE.md", ".claude/CLAUDE.md", "CLAUDE.local.md" }
                    .Select(name => Path.GetFullPath(Path.Combine(folder.FullName, name)))
                    .Where(claudePath => claudePath != userPath && File.Exists(claudePath)));
            }
            return claudePaths.Any(claudePath => AgentGuideSection.IsLoadedBy(claudePath, File.ReadAllText(claudePath), this.path))
                ? null
                : claudePaths.FirstOrDefault();
        }
    }
}
