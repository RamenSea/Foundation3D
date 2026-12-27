# Linter setup

[Microsoft.Unity.Analyzers](https://github.com/microsoft/Microsoft.Unity.Analyzers) is a free linter (MIT license) for mistakes that
the C# compiler does not know, such as `?.` on a Unity object. Unity runs it each time it compiles, so an agent and a build see the
same warnings as the user. Visual Studio, and VS Code with the Unity extension, already have it, but only for the code editor.

Do these steps one time in each game. Skip each step that is already done.

1. Download [Microsoft.Unity.Analyzers](https://www.nuget.org/packages/Microsoft.Unity.Analyzers) from NuGet. An agent asks the user
   before the download. A `.nupkg` file is a zip file. Copy only `analyzers/dotnet/cs/Microsoft.Unity.Analyzers.dll` from it to
   `Assets/Analyzers`. No folder above the file may have an assembly definition, because the linter then checks only that assembly
   and the ones that reference it.
2. Select the file in Unity. In the Inspector, turn off `Any Platform` and each platform below it, and click `Apply`. Then add the
   asset label `RoslynAnalyzer`, with exactly these capital letters.
3. Make `Assets/Default.ruleset` with the text below. Most rules of this linter have the level Info, which is easy to miss.
   This file makes the ones that find real faults a warning.
4. Check that it works. Add this script to a folder of the game, let Unity compile, and look for `UNT0008` in the Console.
   Then delete the script.
   ```csharp
   using UnityEngine;
   public class LinterCheck: MonoBehaviour {
       public Transform target;
       public string Read() => this.target?.name;
   }
   ```
5. Commit the DLL, `Default.ruleset` and their `.meta` files. The label is in the `.meta` file, so nobody else has to do these steps.

```xml
<?xml version="1.0" encoding="utf-8"?>
<RuleSet Name="Default" ToolsVersion="10.0">
  <Rules AnalyzerId="Microsoft.Unity.Analyzers" RuleNamespace="Microsoft.Unity.Analyzers">
    <Rule Id="UNT0002" Action="Warning" /> <!-- Slow tag comparison -->
    <Rule Id="UNT0004" Action="Warning" /> <!-- fixedDeltaTime in Update -->
    <Rule Id="UNT0007" Action="Warning" /> <!-- ?? on a Unity object -->
    <Rule Id="UNT0008" Action="Warning" /> <!-- ?. on a Unity object -->
    <Rule Id="UNT0010" Action="Warning" /> <!-- new on a component -->
    <Rule Id="UNT0011" Action="Warning" /> <!-- new on a ScriptableObject -->
    <Rule Id="UNT0012" Action="Warning" /> <!-- Coroutine that is not started -->
    <Rule Id="UNT0013" Action="Warning" /> <!-- SerializeField that does nothing -->
    <Rule Id="UNT0014" Action="Warning" /> <!-- GetComponent of a type that is no component -->
    <Rule Id="UNT0020" Action="Warning" /> <!-- MenuItem on a method that is not static -->
    <Rule Id="UNT0023" Action="Warning" /> <!-- ??= on a Unity object -->
    <Rule Id="UNT0029" Action="Warning" /> <!-- is null on a Unity object -->
    <Rule Id="UNT0030" Action="Warning" /> <!-- Destroy of a Transform -->
    <Rule Id="UNT0031" Action="Warning" /> <!-- Asset loads in an InitializeOnLoad method -->
    <Rule Id="UNT0040" Action="Warning" /> <!-- isStatic in a build -->
    <Rule Id="UNT0043" Action="Warning" /> <!-- Typo in an #if symbol -->
  </Rules>
</RuleSet>
```

The [list of all rules](https://github.com/microsoft/Microsoft.Unity.Analyzers/blob/main/doc/index.md) explains each one.

## Old code

- In a game with many old warnings, do not fix them all in the pull request that adds the linter. Fix the ones in a file when you
  change that file. A fix for `?.` changes behavior when the object is destroyed, so test it.
- If a line is right as it is, turn the rule off only there, and write the reason:
  `#pragma warning disable UNT0008 // <reason>` and `#pragma warning restore UNT0008`.
- Change a rule to `Error` only when the game has no more faults of that kind. An error stops the compile.
