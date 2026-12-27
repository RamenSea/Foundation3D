# Linter setup

[Microsoft.Unity.Analyzers](https://github.com/microsoft/Microsoft.Unity.Analyzers) is a free linter (MIT license) for mistakes that
the C# compiler does not know, such as `?.` on a Unity object. Unity runs it each time it compiles, so an agent and a build see the
same warnings as the user. Visual Studio, and VS Code with the Unity extension, already have it, but only for the code editor.

Tested with version 1.28.0 in Unity 7000.0.0b2 on macOS.

Do these steps one time in each game. Skip each step that is already done.

1. Download [Microsoft.Unity.Analyzers](https://www.nuget.org/packages/Microsoft.Unity.Analyzers) from NuGet. An agent asks the user
   before the download. A `.nupkg` file is a zip file. Copy only `analyzers/dotnet/cs/Microsoft.Unity.Analyzers.dll` from it to
   `Assets/Linter`. No folder above the file may have an assembly definition, because the linter then checks only that assembly
   and the ones that reference it.
2. Select the file in Unity. In the Inspector, turn off `Any Platform` and each platform below it, and click `Apply`. Then add the
   asset label `RoslynAnalyzer`, with exactly these capital letters. An agent does this with an Editor script:
   `SetCompatibleWithAnyPlatform(false)`, `SetCompatibleWithEditor(false)` and `SaveAndReimport()` on the `PluginImporter` of the file,
   then `AssetDatabase.SetLabels`. Until the label is there, Unity can log `Broken assembly` for the file.
3. Make `Assets/.editorconfig` with the text below. If the game already has this file, add the lines to it. Do not skip this step:
   almost all rules of this linter have the level Info, and Unity does not write those in its log. This file makes the rules that
   find real faults a warning, only for the code in `Assets`. Do not use a `Default.ruleset` for this: it also turns the
   rules on for packages, and URP with its packages then gives more than 100 warnings that are not about the game.
   If the game had these rules in a ruleset before, Unity can show the old warnings of packages again from its build cache.
4. Check that it works. Add this script to a folder of the game, let Unity compile, and look for `warning UNT0008` in the Console or
   in the log of a batch run. Then delete the script.
   ```csharp
   using UnityEngine;
   public class LinterCheck: MonoBehaviour {
       public Transform target;
       public string Read() => this.target?.name;
   }
   ```
5. Commit the DLL, its `.meta` file and `.editorconfig`. The label is in the `.meta` file, so nobody else has to do these steps.

```ini
[*.cs]
# Slow tag comparison
dotnet_diagnostic.UNT0002.severity = warning
# fixedDeltaTime in Update
dotnet_diagnostic.UNT0004.severity = warning
# ?? on a Unity object
dotnet_diagnostic.UNT0007.severity = warning
# ?. on a Unity object
dotnet_diagnostic.UNT0008.severity = warning
# new on a component
dotnet_diagnostic.UNT0010.severity = warning
# new on a ScriptableObject
dotnet_diagnostic.UNT0011.severity = warning
# Coroutine that is not started
dotnet_diagnostic.UNT0012.severity = warning
# SerializeField that does nothing
dotnet_diagnostic.UNT0013.severity = warning
# GetComponent of a type that is no component
dotnet_diagnostic.UNT0014.severity = warning
# MenuItem on a method that is not static
dotnet_diagnostic.UNT0020.severity = warning
# ??= on a Unity object
dotnet_diagnostic.UNT0023.severity = warning
# is null on a Unity object
dotnet_diagnostic.UNT0029.severity = warning
# Destroy of a Transform
dotnet_diagnostic.UNT0030.severity = warning
# Asset loads in an InitializeOnLoad method
dotnet_diagnostic.UNT0031.severity = warning
# isStatic in a build
dotnet_diagnostic.UNT0040.severity = warning
# Typo in an #if symbol
dotnet_diagnostic.UNT0043.severity = warning
```

The [list of all rules](https://github.com/microsoft/Microsoft.Unity.Analyzers/blob/main/doc/index.md) explains each one.

## Old code

- In a game with many old warnings, do not fix them all in the pull request that adds the linter. Fix the ones in a file when you
  change that file. A fix for `?.` changes behavior when the object is destroyed, so test it.
- If a line is right as it is, turn the rule off only there, and write the reason:
  `#pragma warning disable UNT0008 // <reason>` and `#pragma warning restore UNT0008`.
- Change a rule to `Error` only when the game has no more faults of that kind. An error stops the compile.
