using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace RamenSea.Foundation3DEditor.AgentGuide {
    // The Foundation3D section in the AGENTS.md text of a game. Text outside the markers belongs to the game.
    // Has no Unity code. DotNet/Foundation.Tests also compiles this file.
    public static class AgentGuideSection {
        public const string BEGIN = "<!-- BEGIN:foundation3d -->";
        public const string END = "<!-- END:foundation3d -->";
        public const string VERSION_TOKEN = "{{version}}";

        public static bool Contains(string text) => text.Contains(BEGIN) || text.Contains(END);

        // True if the text of a CLAUDE.md has the section, because it is a link to AGENTS.md, or imports that AGENTS.md.
        // Claude Code resolves an import from the folder of the file that has it.
        public static bool IsLoadedBy(string claudePath, string claudeText, string agentsPath) =>
            Contains(claudeText) || Regex.Matches(claudeText, @"(?<!\S)@((?:\\ |\S)*AGENTS\.md)").Cast<Match>()
                .Select(match => match.Groups[1].Value.Replace("\\ ", " "))
                .Any(import => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(claudePath), import)) ==
                               Path.GetFullPath(agentsPath));

        // Replaces the section, or adds it at the end if the text has none. Keeps the line endings of the text.
        public static string Write(string text, string guide, string version) {
            var newLine = text.Contains("\r\n") ? "\r\n" : "\n";
            var body = guide.Replace("\r\n", "\n").Trim().Replace(VERSION_TOKEN, version);
            var section = $"{BEGIN}\n{body}\n{END}".Replace("\n", newLine);

            if (!Contains(text)) {
                var before = text.TrimEnd();
                return before.Length == 0 ? section + newLine : before + newLine + newLine + section + newLine;
            }

            var begin = text.IndexOf(BEGIN, StringComparison.Ordinal);
            var end = text.IndexOf(END, StringComparison.Ordinal);
            var isOnePair = begin >= 0 && end > begin &&
                            begin == text.LastIndexOf(BEGIN, StringComparison.Ordinal) &&
                            end == text.LastIndexOf(END, StringComparison.Ordinal);
            if (!isOnePair) {
                throw new FormatException($"Expected one {BEGIN} and then one {END}. Fix or delete these lines.");
            }
            return text.Substring(0, begin) + section + text.Substring(end + END.Length);
        }
    }
}
