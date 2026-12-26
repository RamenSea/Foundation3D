using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using NUnit.Framework;

namespace RamenSea.Foundation3D.TestsWithoutUnity {
    // Fails for each banned call that is not in known-faults.txt, so an old project can use the bans from the first day.
    public class KnownFaultsTests {
        private const string RULE = "RS0030";

        [Test]
        public void ThereIsNoNewBannedCall() {
            var listPath = PathOf("KnownFaults");
            var calls = ReadCalls(PathOf("FaultLog"));
            if (Environment.GetEnvironmentVariable("WRITE_KNOWN_FAULTS") == "1") {
                File.WriteAllLines(listPath, calls.Select(call => call.key).OrderBy(key => key, StringComparer.Ordinal));
            }

            // Two equal lines in a file need two lines in the list.
            var unused = File.Exists(listPath)
                ? File.ReadAllLines(listPath).Where(line => line.Length > 0).ToList()
                : new List<string>();
            var newCalls = calls.Where(call => !unused.Remove(call.key)).Select(call => call.place).ToList();
            Assert.That(newCalls, Is.Empty,
                "New banned calls. Fix them. If one is right, put it between #pragma warning disable RS0030 and restore, " +
                "with the reason in a comment. Do not add it to known-faults.txt.");
            Assert.That(unused, Is.Empty, "These old faults are gone. Delete their lines in known-faults.txt.");
        }

        private static string PathOf(string key) => typeof(KnownFaultsTests).Assembly
            .GetCustomAttributes<AssemblyMetadataAttribute>().Single(data => data.Key == key).Value;

        // The compiler writes each warning to this file, in the SARIF format.
        private static List<(string key, string place)> ReadCalls(string path) {
            using var log = JsonDocument.Parse(File.ReadAllText(path));
            var foundation = PathOf("Foundation");
            var calls = new List<(string key, string place)>();
            foreach (var result in log.RootElement.GetProperty("runs")[0].GetProperty("results").EnumerateArray()) {
                // A result with suppressions is inside a #pragma warning disable.
                if (result.GetProperty("ruleId").GetString() != RULE || result.TryGetProperty("suppressions", out _)) {
                    continue;
                }
                var location = result.GetProperty("locations")[0].GetProperty("physicalLocation");
                var file = new Uri(location.GetProperty("artifactLocation").GetProperty("uri").GetString()).LocalPath;
                // The game cannot change the code of the package.
                if (file.StartsWith(foundation, StringComparison.OrdinalIgnoreCase)) {
                    continue;
                }
                var line = location.GetProperty("region").GetProperty("startLine").GetInt32();
                // Without the line number, because other changes in the file move the line.
                calls.Add(($"{Path.GetFileName(file)}: {File.ReadLines(file).ElementAt(line - 1).Trim()}",
                    $"{file}:{line} {result.GetProperty("message").GetProperty("text").GetString()}"));
            }
            return calls;
        }
    }
}
