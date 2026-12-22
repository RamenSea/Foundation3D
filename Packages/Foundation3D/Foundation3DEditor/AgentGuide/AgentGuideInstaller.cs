using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace RamenSea.Foundation3DEditor.AgentGuide {
    // Puts the agent guide of the package in the AGENTS.md of the game, and updates it when the package changes.
    public static class AgentGuideInstaller {
        public const string PACKAGE_NAME = "com.ramensea.foundation3d";
        public const string GUIDE_PATH = "Documentation~/AgentGuide.md";
        public const string MENU_ITEM_ROUTE = Tools.Tools.TOOL_MENU_PATH_BASE + "Install Agent Guide";

        private static string projectPath => Path.GetDirectoryName(Application.dataPath);
        private static string agentsPath => Path.Combine(projectPath, "AGENTS.md");

        // Also for the command line: -executeMethod RamenSea.Foundation3DEditor.AgentGuide.AgentGuideInstaller.Install
        [MenuItem(MENU_ITEM_ROUTE)]
        public static void Install() {
            var package = PackageInfo.FindForPackageName(PACKAGE_NAME);
            var changed = Write(package);
            Debug.Log($"{agentsPath} {(changed ? "now has" : "already has")} the Foundation3D {package.version} guide.");
            WarnIfClaudeSkipsAgentsFile();
        }

        [InitializeOnLoadMethod]
        private static void OnLoad() {
            if (AssetDatabase.IsAssetImportWorkerProcess()) {
                return;
            }
            Events.registeredPackages += OnRegisteredPackages;
            UpdateInstalled(PackageInfo.FindForPackageName(PACKAGE_NAME));
        }

        private static void OnRegisteredPackages(PackageRegistrationEventArgs args) =>
            UpdateInstalled(args.changedTo.FirstOrDefault(package => package.name == PACKAGE_NAME));

        // Does nothing in a game that did not install the guide, or that deleted the section.
        private static void UpdateInstalled(PackageInfo package) {
            try {
                if (package == null || !File.Exists(agentsPath) ||
                    !AgentGuideSection.Contains(File.ReadAllText(agentsPath))) {
                    return;
                }
                if (Write(package)) {
                    Debug.Log($"Updated the Foundation3D section of {agentsPath} to {package.version}. Commit the change.");
                }
            } catch (Exception e) {
                Debug.LogWarning($"Could not update the Foundation3D section of {agentsPath}: {e.Message}");
            }
        }

        private static bool Write(PackageInfo package) {
            var guide = File.ReadAllText(Path.Combine(package.resolvedPath, GUIDE_PATH));
            // Throws if the file is not UTF-8, because a write would destroy its special characters.
            var current = File.Exists(agentsPath) ? File.ReadAllText(agentsPath, new UTF8Encoding(false, true)) : "";
            var updated = AgentGuideSection.Write(current, guide, package.version);
            if (updated == current) {
                return false;
            }
            File.WriteAllText(agentsPath, updated);
            return true;
        }

        private static void WarnIfClaudeSkipsAgentsFile() {
            var claudePaths = new[] { "CLAUDE.md", ".claude/CLAUDE.md", "CLAUDE.local.md" }
                .Select(path => Path.Combine(projectPath, path)).Where(File.Exists).ToList();
            // A CLAUDE.md that is a link to AGENTS.md has the section itself.
            if (claudePaths.Count > 0 && !claudePaths.Select(path => File.ReadAllText(path))
                    .Any(text => text.Contains("AGENTS.md") || AgentGuideSection.Contains(text))) {
                // Claude Code resolves an import from the folder of the file that has it.
                var import = claudePaths[0].EndsWith(".claude/CLAUDE.md") ? "@../AGENTS.md" : "@AGENTS.md";
                Debug.LogWarning($"Claude Code reads {claudePaths[0]} and skips AGENTS.md. " +
                                 $"Add an import of AGENTS.md to it, such as a line with only {import}.");
            }
        }
    }
}
