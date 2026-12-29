// The bans are for the game, not for this file.
#pragma warning disable RS0030
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using NUnit.Framework;
using NUnit.Framework.Interfaces;

// Not RamenSea.Foundation3D, or a using of that Unity code would compile here.
namespace RamenSea.TestsWithoutUnity
{
    // Fails for each fault of a C# rule that is not in known-faults.txt, so an old project can use the rules from the first day.
    public class KnownFaultsTests
    {
        private const string BANNED_CALL = "RS0030";

        // The log must have this call. If it does not, the rule for banned calls is off.
        private static Random Probe() => new();

        // TreatNoTestsAsError does not see a wrong path in SharedTests.csproj, because this class always has a test.
        [Test]
        public void TheTestsOfTheGameAreHere()
        {
            var tests = typeof(KnownFaultsTests).Assembly.GetTypes().Where(type => type != typeof(KnownFaultsTests))
                .SelectMany(type => type.GetMethods())
                .Where(method => method.GetCustomAttributes(true).Any(data => data is ITestBuilder or ISimpleTestBuilder));
            Assert.That(tests.Any(), Is.True,
                "There is no test of the game. Check the paths in SharedTests.csproj, or write the first test.");
        }

        [Test]
        public void ThereIsNoNewFault()
        {
            var listPath = ValueOf("KnownFaults");
            var faults = ReadFaults(ValueOf("FaultLog"));
            if (Environment.GetEnvironmentVariable("WRITE_KNOWN_FAULTS") == "1")
            {
                File.WriteAllLines(listPath, faults.Select(fault => fault.key).OrderBy(key => key, StringComparer.Ordinal));
            }

            // Two equal lines in a file need two lines in the list.
            var unused = File.Exists(listPath)
                ? File.ReadAllLines(listPath).Where(line => line.Length > 0).ToList()
                : new List<string>();
            var newFaults = faults.Where(fault => !unused.Remove(fault.key)).Select(fault => fault.place).ToList();
            Assert.That(newFaults.Count, Is.Zero,
                "New faults. Fix them. If the rule is wrong for one line, put the line between #pragma warning disable <rule> " +
                "and restore, with the reason in a comment. Do not add new faults to known-faults.txt. If an update of " +
                "Foundation3D added a rule that old code breaks, read \"Known faults\" in TestsWithoutUnity/README.md.\n" +
                string.Join("\n", newFaults));
            Assert.That(unused, Is.Empty, "These old faults are gone. Delete their lines in known-faults.txt.");
        }

        private static string ValueOf(string key) => typeof(KnownFaultsTests).Assembly
            .GetCustomAttributes<AssemblyMetadataAttribute>().Single(data => data.Key == key).Value;

        // The compiler writes each warning to this file, in the SARIF format.
        private static List<(string key, string place)> ReadFaults(string path)
        {
            using var log = JsonDocument.Parse(File.ReadAllText(path));
            var results = log.RootElement.GetProperty("runs")[0].GetProperty("results").EnumerateArray().ToList();
            Assert.That(results.Any(result => result.GetProperty("ruleId").GetString() == BANNED_CALL), Is.True,
                $"The rule {BANNED_CALL} is off, so no banned call is found. Look for it in " +
                "DotNet/.globalconfig, NoWarn, RunAnalyzers and ErrorLog. To turn it off on purpose, use the severity suggestion.");
            var rules = ValueOf("CSharpRules").Split(';');
            var foundation = ValueOf("Foundation");
            var faults = new List<(string key, string place)>();
            foreach (var result in results)
            {
                var rule = result.GetProperty("ruleId").GetString();
                // A result with suppressions is inside a #pragma warning disable. A note is a rule that the game made weaker.
                if (!rules.Contains(rule) || result.TryGetProperty("suppressions", out _) ||
                    result.TryGetProperty("level", out var level) && level.GetString() == "note")
                {
                    continue;
                }
                var location = result.GetProperty("locations")[0].GetProperty("physicalLocation");
                var file = new Uri(location.GetProperty("artifactLocation").GetProperty("uri").GetString()).LocalPath;
                // The game cannot change the code of the package, or generated code that is not on the disk.
                if (file.StartsWith(foundation, StringComparison.OrdinalIgnoreCase) || !File.Exists(file))
                {
                    continue;
                }
                var line = location.GetProperty("region").GetProperty("startLine").GetInt32();
                // Without the line number, because other changes in the file move the line.
                faults.Add(($"{Path.GetFileName(file)}: {File.ReadLines(file).ElementAt(line - 1).Trim()}",
                    $"{file}:{line} {rule}: {result.GetProperty("message").GetProperty("text").GetString()}"));
            }
            return faults;
        }
    }
}
