#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace RamenSea.Foundation3DEditor.AgentGuide
{
    // The AGENTS.md of a game.
    internal sealed class AgentsFile
    {
        private readonly string _projectPath;
        public readonly string path;

        public AgentsFile(string projectPath)
        {
            this._projectPath = projectPath;
            this.path = Path.Combine(projectPath, "AGENTS.md");
        }

        private bool hasSection => File.Exists(this.path) && AgentGuideSection.Contains(File.ReadAllText(this.path));

        // Does nothing in a game without the section. Returns true if the file changed.
        public bool Update(string guide, string version) => this.hasSection && this.Write(guide, version);

        // Returns false if the file already has this guide. Throws if it can not keep the encoding of the file.
        public bool Write(string guide, string version)
        {
            var current = "";
            Encoding encoding = new UTF8Encoding(false);
            if (File.Exists(this.path))
            {
                using var reader = new StreamReader(this.path, encoding);
                current = reader.ReadToEnd();
                encoding = reader.CurrentEncoding;
                var bytes = encoding.GetPreamble().Concat(encoding.GetBytes(current));
                var isUtf16WithoutMark = current.Contains('\0');
                if (isUtf16WithoutMark || !bytes.SequenceEqual(File.ReadAllBytes(this.path)))
                {
                    throw new InvalidDataException(
                        $"The encoding of {this.path} is not clear. Save the file as UTF-8 and try again.");
                }
            }
            var updated = AgentGuideSection.Write(current, guide, version);
            if (updated == current)
            {
                return false;
            }
            File.WriteAllText(this.path, updated, encoding);
            return true;
        }

        // The nearest CLAUDE.md that makes Claude Code skip this file, or null if there is none or if one of them
        // imports this file. Claude Code also reads the folders above the project, but not the root of the file system.
        // .claude/CLAUDE.md in the home folder does not count.
        public string? FindClaudeFileThatHidesIt(string homePath)
        {
            var userPath = Path.GetFullPath(Path.Combine(homePath, ".claude/CLAUDE.md"));
            var claudePaths = new List<string>();
            for (var folder = new DirectoryInfo(this._projectPath); folder.Parent != null; folder = folder.Parent)
            {
                claudePaths.AddRange(new[] { "CLAUDE.md", ".claude/CLAUDE.md", "CLAUDE.local.md" }
                    .Select(name => Path.GetFullPath(Path.Combine(folder.FullName, name)))
                    .Where(claudePath => claudePath != userPath && File.Exists(claudePath)));
            }
            var isLoaded = claudePaths.Any(claudePath =>
                AgentGuideSection.IsLoadedBy(claudePath, File.ReadAllText(claudePath), this.path));
            return isLoaded ? null : claudePaths.FirstOrDefault();
        }
    }
}
