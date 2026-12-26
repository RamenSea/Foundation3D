# Tests without Unity

The folder `DotNet` here is a ready project that runs the tests of shared code with the .NET SDK. It works on macOS, Linux
and Windows, on a build server and in a cloud agent that has no Unity.

1. Copy the folder `DotNet` into the Unity project folder, next to `Assets`. Then rename `gitignore.txt` in the copy to
   `.gitignore`. Without it, git can ignore the project file. Unity removes a `.gitignore` from a package, so it has another name here.
2. In `DotNet/SharedTests.csproj`, set the paths of the shared code and of its tests. Add each package that they use.
3. Run `dotnet test` in the folder `DotNet`. For some tests only: `dotnet test --filter MatchTests`.
4. For a run on each pull request on GitHub, copy `tests.yml` to `.github/workflows/tests.yml`. In a private repository,
   GitHub counts these minutes. If the Unity project is not at the root of the repository, change the two paths in the file.
5. Commit `DotNet` and `Packages/packages-lock.json`. Unity still runs the same tests in EditMode.

The tests of shared code need their own folder, because a file that uses `UnityEngine` does not compile here. Give the
assembly definition of these tests `noEngineReferences: true`, so that Unity also shows the error.

- The first run downloads the Foundation3D commit that is in `Packages/packages-lock.json` to `DotNet/.foundation3d`, with git.
  After an update of the package, the next run downloads the new one.
- The .NET SDK must be version 10. On a Mac without it, use the one in the Unity Editor:
  `/Applications/Unity/Hub/Editor/<version>/Unity.app/Contents/Resources/Scripting/DotNetSdk/dotnet`. On Ubuntu, install
  `dotnet-sdk-10.0`.
- Unity has NUnit 3.5, so asserts from later versions, such as `Assert.Multiple`, `Assert.Warn` and `Is.AnyOf`, compile here
  but not in Unity.
- Shared code and tests are in one assembly here. If a test uses an `internal` member, Unity also needs `InternalsVisibleTo`.
