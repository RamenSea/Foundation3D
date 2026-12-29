#!/bin/sh
# Checks the format of the C# files, but not inside #if parts for Unity.
# Builds the code that needs no Unity with the lint and type rules, and runs its tests.
# Then looks for missing and unused .meta files, and runs the test project that games copy.
set -e
cd "$(dirname "$0")"

find_dotnet() {
  for candidate in dotnet /Applications/Unity/Hub/Editor/*/Unity.app/Contents/Resources/Scripting/DotNetSdk/dotnet; do
    if "$candidate" --version >/dev/null 2>&1; then
      echo "$candidate"
      return
    fi
  done
  echo "check.sh needs the .NET 10 SDK of global.json. Install it, or on macOS install Unity 7, which contains it." >&2
  return 1
}

dotnet=$(find_dotnet)
if ! (cd .. && git ls-files -z --cached --others --exclude-standard '*.cs' |
  xargs -0 "$dotnet" format whitespace . --folder --verify-no-changes --include); then
  echo "Correct each file. In the root of the repository: \"$dotnet\" format whitespace . --folder --include <file>" >&2
  exit 1
fi

# Finds a type such as `string?` in a file without `#nullable enable`, which is a warning in Unity
"$dotnet" build Foundation.Tests --no-incremental -p:FoundationChecks=true -p:Nullable=disable
"$dotnet" build Foundation.Tests --no-incremental -p:FoundationChecks=true
"$dotnet" test Foundation.Tests --no-build -- RunConfiguration.TreatNoTestsAsError=true

package=$(cd ../Packages/Foundation3D && pwd)
repository=$(git rev-parse --show-toplevel)

# Compares the names of the files in git, which are the files that a game gets.
# Skips hidden files and folders, and those with a ~ at the end, as Unity does.
files=$(git -C "$package" -c core.quotePath=false ls-files)
unpaired=$(echo "$files" | awk '
  /(^|\/)\./ || /~(\/|$)/ { next }
  {
    path = $0
    paths[path]
    while (sub(/\/[^\/]*$/, "", path)) paths[path]
  }
  END {
    for (path in paths) {
      partner = path ".meta"
      if (path ~ /\.meta$/) partner = substr(path, 1, length(path) - 5)
      if (!(partner in paths)) print path
    }
  }' | sort)
if [ -n "$unpaired" ]; then
  echo "Files in git without their .meta file, or .meta files without their file:" >&2
  echo "$unpaired" >&2
  echo "Unity makes a .meta file when it opens the project. A game can not make it, and then ignores the file." >&2
  exit 1
fi

# The test project of a game, in a temporary game
repository_of_game=$(mktemp -d)
trap 'rm -rf "$repository_of_game"' EXIT
game=$repository_of_game/Client
tests=$game/Assets/Scripts/Tests/Shared
mkdir -p "$game/Packages" "$tests"
cp -R "$package/Documentation~/TestsWithoutUnity/DotNet" "$game/DotNet"
# Settings of a server in the same repository, which must not apply
echo '<Project><PropertyGroup><ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally></PropertyGroup></Project>' \
  >"$repository_of_game/Directory.Packages.props"
echo '<Project><Target Name="Server" BeforeTargets="Build"><Error Text="The settings of the server apply." /></Target></Project>' \
  >"$repository_of_game/Directory.Build.targets"
printf 'is_global = true\ndotnet_diagnostic.CA1852.severity = none\n' >"$repository_of_game/.globalconfig"
cat >"$tests/SampleTests.cs" <<'EOF'
using NUnit.Framework;
using RamenSea.Foundation.General;

public class SampleTests {
    [Test]
    public void UsesFoundation() => Assert.AreEqual(534011718, new PredictableRandom(1).Next());
}
EOF

use_foundation() {
  echo "{ \"dependencies\": { \"com.ramensea.foundation3d\": { $1 } } }" >"$game/Packages/packages-lock.json"
}
cd "$game/DotNet"

# From git, as in most games. This is the last commit, without changes that are not committed.
use_foundation "\"version\": \"git+file://$repository?path=/Packages/Foundation3D#main\",
  \"hash\": \"$(git -C "$repository" rev-parse HEAD)\""
"$dotnet" test

# The settings of the game itself must apply
echo '<Project><PropertyGroup><DefineConstants>$(DefineConstants);OF_THE_GAME</DefineConstants></PropertyGroup></Project>' \
  >"$game/DotNet/Directory.Build.targets"
cat >"$tests/Settings.cs" <<'EOF'
#if !OF_THE_GAME
#error The Directory.Build.targets of the game does not apply.
#endif
EOF

use_foundation "\"version\": \"file:$package\""
"$dotnet" test

cp "$repository/DotNet/GameFaults.cs" "$tests/GameFaults.cs"
if "$dotnet" test >"$game/faults.log" 2>&1; then
  echo "The test project of games does not fail for the faults in GameFaults.cs." >&2
  exit 1
fi
rules=$(sed -n 's/^dotnet_diagnostic\.\([A-Z0-9]*\)\.severity = warning.*/\1/p' Foundation3D/CSharpRules.globalconfig)
for fault in $rules Random.Shared PredictableRandom.PredictableRandom DateTime.UtcNow TimeUtility.TimestampSeconds; do
  if ! grep "GameFaults.cs:[0-9]* [A-Z0-9]*: " "$game/faults.log" | grep -qF "$fault"; then
    cat "$game/faults.log"
    echo "The test project of games does not report $fault in GameFaults.cs." >&2
    exit 1
  fi
done

# An existing game writes its old faults to a list. Then only a new fault fails.
"$dotnet" test --filter ThereIsNoNewFault -e WRITE_KNOWN_FAULTS=1
"$dotnet" test
echo 'internal class NewFault { }' >"$tests/NewFault.cs"
if "$dotnet" test >"$game/faults.log" 2>&1 || ! grep -q "NewFault.cs:1 CA1852" "$game/faults.log" ||
  grep -q "GameFaults.cs:[0-9]* [A-Z0-9]*: " "$game/faults.log"; then
  cat "$game/faults.log"
  echo "With a list of known faults, the test project of games must report only the new fault." >&2
  exit 1
fi

# The game can turn a rule off, and on again
printf 'is_global = true\ndotnet_diagnostic.CA1852.severity = none\n' >"$game/DotNet/.globalconfig"
"$dotnet" test -e WRITE_KNOWN_FAULTS=1
if grep -q "^NewFault.cs: " "$game/DotNet/known-faults.txt"; then
  echo "The .globalconfig in the folder DotNet of the game does not turn a rule off." >&2
  exit 1
fi
rm "$game/DotNet/.globalconfig"
if "$dotnet" test >"$game/faults.log" 2>&1 || ! grep -q "NewFault.cs:1 CA1852" "$game/faults.log"; then
  cat "$game/faults.log"
  echo "Without its .globalconfig, the test project of games must report the rule again." >&2
  exit 1
fi
