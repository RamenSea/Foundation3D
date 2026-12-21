## Overview:

Foundation is a collection of Unity and C# support code I've carried with me since I began using the product ten years
ago.

Not everything is here and its a WIP right now.

Foundation's current version is: `0.5.0`

## Installation:

Add to your "package.json" file

    "com.cysharp.unitask": "https://github.com/Cysharp/UniTask.git?path=src/UniTask/Assets/Plugins/UniTask",
    "com.dbrizov.naughtyattributes": "https://github.com/dbrizov/NaughtyAttributes.git#upm",
    "com.ramensea.foundation3d": "https://github.com/RamenSea/Foundation3D.git?path=/Packages/Foundation3D#0.5.0",
    "com.unity.addressables": "1.21.14",


## Contexts:

A context is a plain C# class that creates services and exposes them as typed properties. It has no Unity code, so a
server can use the same class.

    public class GameContext: BaseContext {
        public SaveService save { get; }
        public GameContext() {
            this.save = this.Own(new SaveService());
        }
    }

An object asks for its context with `IInject`:

    public class ScoreView: MonoBehaviour, IInject<MatchContext> {
        private ScoreService score;
        public void Inject(MatchContext context) {
            this.score = context.score;
        }
    }

- In Unity, `BaseAppHost` runs the application context and `BaseSceneHost` runs one context for a scene. The scene host
  injects each object in its scene before that object's `Awake`. See `Assets/Scripts/Tests/Context`.
- Use `Spawner` to create prefabs. It injects them before their `Awake`. `Instantiate` does not inject. To use it in a
  recycler, set the recycler's `spawner` in `Inject`.
- In a server, call `Tick` and `Dispose` on the context yourself. Reference `DotNet/Foundation/Foundation.csproj`.

Run the tests that do not need Unity: `cd DotNet && dotnet test Foundation.Tests`

Todo:

- Create a versioning system so projects can be locked to a tag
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
- finalize a spec for the context to make using it easy in a normal project
- consider having this rely on DotTween
- Create deploy script