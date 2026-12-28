#!/bin/sh
# Runs all checks that work without Unity: the build with the lint and type rules, and the tests.
set -e
cd "$(dirname "$0")"

find_dotnet() {
    for candidate in dotnet /Applications/Unity/Hub/Editor/*/Unity.app/Contents/Resources/Scripting/DotNetSdk/dotnet; do
        if "$candidate" --version >/dev/null 2>&1; then
            echo "$candidate"
            return
        fi
    done
    echo "check.sh needs the .NET 10 SDK of global.json. Install it, or install Unity 7, which contains it." >&2
    return 1
}

dotnet=$(find_dotnet)
"$dotnet" build Foundation.Tests --no-incremental
"$dotnet" test Foundation.Tests --no-build
