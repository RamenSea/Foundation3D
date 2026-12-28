## Overview:

Foundation is a collection of Unity and C# support code I've carried with me since I began using the product ten years
ago.

Not everything is here and its a WIP right now.

Foundation's current version is: `0.7.1`

## Installation:

The package needs Unity 7000.0 or later. Add these lines to the `dependencies` in `Packages/manifest.json`:

    "com.cysharp.unitask": "https://github.com/Cysharp/UniTask.git?path=src/UniTask/Assets/Plugins/UniTask",
    "com.dbrizov.naughtyattributes": "https://github.com/dbrizov/NaughtyAttributes.git#upm",
    "com.ramensea.foundation3d": "https://github.com/RamenSea/Foundation3D.git?path=/Packages/Foundation3D#0.7.1",
    "com.unity.addressables": "5.0.0",


## Agent guide:

The package has a guide for AI agents. To add it to a game, use the menu item `Foundation3D > Install Agent Guide`, or
the command line with the project closed:

    <path to Unity> -batchmode -quit -projectPath . -executeMethod RamenSea.Foundation3DEditor.AgentGuide.AgentGuideInstaller.Install

It prints what it did and the steps that are left, and it is safe to run again. It writes two things in the Unity project folder.
When the package changes, Unity updates both. Commit them after an update.

**`AGENTS.md`** gets a Foundation3D section with the package version.

- Text outside the section does not change. Write the rules of your game there.
- If an update breaks the code of the game while Unity is closed, the section updates after the code compiles again.
- To stop the updates, delete the section and its two marker lines.
- If the Unity project folder or a folder above it has a `CLAUDE.md`, Claude Code does not read `AGENTS.md`. Then add the
  line `@AGENTS.md` to a `CLAUDE.md` next to `AGENTS.md`, or `@../AGENTS.md` if that file is in `.claude`.

**`DotNet`** is a project that runs the tests of shared code without Unity. Its
[README](Packages/Foundation3D/Documentation~/TestsWithoutUnity/README.md) tells how to use it.

- It has the assemblies in `Assets` that reference `Foundation` and do not use Unity, and their tests.
- `DotNet/Foundation3D` belongs to the package, and an update replaces it. The other files belong to the game: they are written
  only one time.
- If the game already has another `DotNet` folder, nothing changes in it.
- To stop the updates, delete `DotNet`. The next run of the command makes it again.

The text of the guide is in [AgentGuide.md](Packages/Foundation3D/Documentation~/AgentGuide.md).
It sends an agent that works on game design to [GameDesign.md](Packages/Foundation3D/Documentation~/GameDesign.md), which stays in the
package, so an agent loads it only when it needs it.

## Linter:

A linter for Unity finds mistakes that the compiler does not know, such as `?.` on a Unity object, each time Unity compiles. The
package does not install it. The steps for a game are in
[LinterSetup.md](Packages/Foundation3D/Documentation~/LinterSetup.md). An agent with the agent guide can do them: ask it to set up
the linter.

## Contexts:

`Foundation` has a small dependency injection system for Unity and for plain C# servers. See the
[guide](Packages/Foundation3D/README.md).

Run the tests that do not need Unity, with the .NET 10 SDK: `cd DotNet && dotnet test Foundation.Tests`

## Recyclers

`Foundation3D` has recyclers that reuse the instances of prefabs, addressable prefabs included. See the
[recycler guide](Packages/Foundation3D/README.md#recyclers).

Todo:

- Break out `Foundation` into its own repo so non Unity projects can depend on it
- Create a Foundation3D.Netcode project to house all the shared netcode i have
- Create a Foundation2D for the 2D specific code
- Add tests
- Add the rest of my shared code here
- Improve predictable random
- Flesh out random extension
- Backport some of the vector2,3 helper code to C# built in vector class so `Foundation` can utilize it
- Add and sanitize a few of my common service classes
- Add documenation explaining stuff
- consider having this rely on DotTween
- Create deploy script