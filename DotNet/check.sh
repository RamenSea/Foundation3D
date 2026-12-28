#!/bin/sh
# Builds the code that needs no Unity with the lint and type rules, and runs its tests.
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
