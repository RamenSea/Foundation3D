using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using NUnit.Framework;
using NUnit.Framework.Interfaces;

// Not RamenSea.Foundation3D, or a using of that Unity code would compile here.
namespace RamenSea.TestsWithoutUnity {
    // Fails for each banned call that is not in known-faults.txt, so an old project can use the bans from the first day.
    public class KnownFaultsTests {
        private const string RULE = "RS0030";

        // The log must have this call. If it does not, the rule is off.
        #pragma warning disable RS0030
        private static Random Probe() => new();
        #pragma warning restore RS0030

        // TreatNoTestsAsError does not see a wrong path in SharedTests.csproj, because this class always has a test.
        [Test]
        public void TheTestsOfTheGameAreHere() {
            var tests = typeof(KnownFaultsTests).Assembly.GetTypes().Where(type => type != typeof(KnownFaultsTests))
                .SelectMany(type => type.GetMethods())
                .Where(method => method.GetCustomAttributes(true).Any(data => data is ITestBuilder or ISimpleTestBuilder));
            Assert.That(tests.Any(), Is.True,
                "There is no test of the game. Check the paths in SharedTests.csproj, or write the first test.");
        }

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
            Assert.That(newCalls.Count, Is.Zero,
                "New banned calls. Fix them. If one is right, put it between #pragma warning disable RS0030 and restore, " +
                "with the reason in a comment. Do not add it to known-faults.txt.\n" + string.Join("\n", newCalls));
            Assert.That(unused, Is.Empty, "These old faults are gone. Delete their lines in known-faults.txt.");
        }

        private static string PathOf(string key) => typeof(KnownFaultsTests).Assembly
            .GetCustomAttributes<AssemblyMetadataAttribute>().Single(data => data.Key == key).Value;

        // The compiler writes each warning to this file, in the SARIF format.
        private static List<(string key, string place)> ReadCalls(string path) {
            using var log = JsonDocument.Parse(File.ReadAllText(path));
            var results = log.RootElement.GetProperty("runs")[0].GetProperty("results").EnumerateArray().ToList();
            Assert.That(results.Any(result => result.GetProperty("ruleId").GetString() == RULE), Is.True,
                $"The rule {RULE} is off, so no banned call is found. Look for it in NoWarn, RunAnalyzers, ErrorLog and .editorconfig.");
            var foundation = PathOf("Foundation");
            var calls = new List<(string key, string place)>();
            foreach (var result in results) {
                // A result with suppressions is inside a #pragma warning disable.
                if (result.GetProperty("ruleId").GetString() != RULE || result.TryGetProperty("suppressions", out _)) {
                    continue;
                }
                var location = result.GetProperty("locations")[0].GetProperty("physicalLocation");
                var file = new Uri(location.GetProperty("artifactLocation").GetProperty("uri").GetString()).LocalPath;
                // The game cannot change the code of the package, or generated code that is not on the disk.
                if (file.StartsWith(foundation, StringComparison.OrdinalIgnoreCase) || !File.Exists(file)) {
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
