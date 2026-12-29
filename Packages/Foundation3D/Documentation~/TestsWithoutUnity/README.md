# Tests without Unity

The folder `DotNet` here is a ready project that runs the tests of shared code with the .NET SDK. It works on macOS, Linux
and Windows, on a build server and in a cloud agent that has no Unity.

The menu item `Foundation3D > Install Agent Guide` makes the folder `DotNet` in the game, finds the shared code and its tests,
and prints the steps that are left. From the command line, with the project closed:

    <path to Unity> -batchmode -quit -logFile - -projectPath . -executeMethod RamenSea.Foundation3DEditor.AgentGuide.AgentGuideInstaller.Install

On macOS and Linux, `-logFile -` writes the log with these steps to the terminal. On Windows, use `-logFile install.log` and read
that file.

If the game already has another folder `DotNet`, or you have no Unity, do it by hand:

1. Copy the folder `DotNet` into the Unity project folder, next to `Assets`. Then rename `gitignore.txt` in the copy to
   `.gitignore`. Without it, git can ignore the project file. Unity removes a `.gitignore` from a package, so it has another name here.
   If the game already has another folder `DotNet`, give the copy a different name, such as `SharedTests`.
   If the package is not on this computer, clone https://github.com/RamenSea/Foundation3D and check out the `hash` that
   `Packages/packages-lock.json` has for `com.ramensea.foundation3d`. The folder is in
   `Packages/Foundation3D/Documentation~/TestsWithoutUnity`.
2. In `DotNet/SharedTests.csproj`, set the paths of the shared code and of its tests. Add each package that they use.
   A path that finds no file gives no error, so change it here too when you move or rename a folder.
3. If the game already has shared code, put its old faults in a list one time, as in "Banned calls" below.
4. Run `dotnet test` in the folder `DotNet`. For some tests only: `dotnet test --filter MatchTests`.
   The test `TheTestsOfTheGameAreHere` fails until the game has its first test of shared code.
5. Commit `DotNet` and `Packages/packages-lock.json`. Unity still runs the same tests in EditMode.

The folder `DotNet/Foundation3D` belongs to the package. After an update of the package, Unity replaces it if it is in `DotNet`.
If it is in another folder, delete it and copy the new one. All other files belong to the game, so Unity does not change them:
add each new assembly of shared code to `SharedTests.csproj`.

The tests of shared code need their own folder, because a file that uses `UnityEngine` does not compile here. Give the
assembly definition of these tests `noEngineReferences: true`, so that Unity also shows the error.
If a few files in an old test folder use Unity, you cannot set that yet, and `Install Agent Guide` leaves the folder out. Until you
move them, give the folder one `Compile` line in `SharedTests.csproj`, and name them in its `Exclude`. If the line is already there,
keep its paths, with a `;` between them:

    <Compile Include="../Assets/Tests/**/*.cs" Exclude="../Assets/Tests/SceneTests.cs" LinkBase="Source" />

- If Foundation3D comes from git, the first run downloads the commit that is in `Packages/packages-lock.json` to
  `DotNet/.foundation3d`. After an update of the package, the next run downloads the new one. A package in `Packages` or in a
  `file:` path is used where it is.
- The .NET SDK must be version 10. On a Mac without it, use the one in the Unity Editor:
  `/Applications/Unity/Hub/Editor/<version>/Unity.app/Contents/Resources/Scripting/DotNetSdk/dotnet`. On Ubuntu, install
  `dotnet-sdk-10.0`. Otherwise, get it from https://dotnet.microsoft.com/download/dotnet/10.0.
- Unity has NUnit 3.5, so asserts from later versions, such as `Assert.Multiple`, `Assert.Warn` and `Is.AnyOf`, compile here
  but not in Unity.
- Shared code and tests are in one assembly here. If a test uses an `internal` member, Unity also needs `InternalsVisibleTo`.
  Two assemblies cannot have the same type here.

## Banned calls

The test `ThereIsNoNewBannedCall` fails if shared code or its tests make a random object without a seed, because a test then
cannot repeat a match. The error names the file, the line and the fix.
It does not find a class that inherits from `Random` and does not call `base(seed)`.

- For your own bans, make `DotNet/BannedSymbols.txt`. Each line has the
  [id of the symbol](https://learn.microsoft.com/dotnet/csharp/language-reference/xmldoc/#id-strings), a semicolon and the
  fix, such as `P:System.DateTime.Now;Use the clock of the match.`
- If a banned call is right in one place, such as a random choice of a sound, turn the rule off there and write the reason:
  ```csharp
  #pragma warning disable RS0030 // Only chooses a sound.
  private readonly Random random = new();
  #pragma warning restore RS0030
  ```
- In a game with old faults, write them to `DotNet/known-faults.txt` one time and commit that file. Then only new faults fail:
  `dotnet test --filter ThereIsNoNewBannedCall -e WRITE_KNOWN_FAULTS=1`
- Do not write the list again to make the test pass. Delete a line when you fix its fault. If you change the text of a line that
  has an old fault, or rename its file, the test reports it as new.
