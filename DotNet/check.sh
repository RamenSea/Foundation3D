#!/bin/sh
# Builds the code that needs no Unity with the lint and type rules, and runs its tests.
# Then runs the test project that games copy, and looks for missing .meta files.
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
# Finds a type such as `string?` in a file without `#nullable enable`, which is a warning in Unity
"$dotnet" build Foundation.Tests --no-incremental -p:FoundationChecks=true -p:Nullable=disable
"$dotnet" build Foundation.Tests --no-incremental -p:FoundationChecks=true
"$dotnet" test Foundation.Tests --no-build -- RunConfiguration.TreatNoTestsAsError=true

package=$(cd ../Packages/Foundation3D && pwd)

# A package from git is read-only in a game. Unity ignores a file without a .meta file there.
# Unity makes no .meta file for a hidden file, or for a folder whose name ends with ~.
missing=$(find "$package" -mindepth 1 \( -name '.*' -o -name '*~' \) -prune -o ! -name '*.meta' -print |
  while IFS= read -r file; do [ -e "$file.meta" ] || echo "$file"; done)
unused=$(find "$package" -mindepth 1 \( -name '.*' -o -name '*~' \) -prune -o -name '*.meta' -print |
  while IFS= read -r file; do [ -e "${file%.meta}" ] || echo "$file"; done)
if [ -n "$missing$unused" ]; then
  echo "Files without a .meta file, which Unity makes when it opens the project:" >&2
  echo "${missing:-none}" >&2
  echo "Files .meta that belong to no file:" >&2
  echo "${unused:-none}" >&2
  exit 1
fi

# The test project of a game, in a temporary game with one test
game=$(mktemp -d)
trap 'rm -rf "$game"' EXIT
mkdir -p "$game/Packages" "$game/Assets/Scripts/Tests/Shared"
cp -R "$package/Documentation~/TestsWithoutUnity/DotNet" "$game/DotNet"
echo '{ "dependencies": {} }' >"$game/Packages/packages-lock.json"
cat >"$game/Assets/Scripts/Tests/Shared/SampleTests.cs" <<'EOF'
using NUnit.Framework;
using RamenSea.Foundation.General;

public class SampleTests {
    [Test]
    public void UsesFoundation() => Assert.AreEqual(new PredictableRandom(1).Next(), new PredictableRandom(1).Next());
}
EOF
"$dotnet" test "$game/DotNet/SharedTests.csproj" -p:Foundation3DPath="$package"
