# Contexts

A context is a plain C# class that creates services and gives them to objects. It needs no Unity code, so a Unity game
and a plain C# server can use the same class.

## 1. Write the contexts

Make one context for the application, and one for each shorter lifetime, such as a match. Give the parent to `base`.

```csharp
using RamenSea.Foundation.Contexts;

public class GameContext: BaseContext {
    public SaveService save { get; }

    public GameContext() {
        this.save = this.Own(new SaveService());
    }
}

public class MatchContext: BaseContext {
    public ScoreService score { get; }

    public MatchContext(GameContext game): base(game) {
        this.score = this.Own(new ScoreService(game.save));
    }
}
```

- `Own` makes the context dispose a service that is `IDisposable`, and update a service that has one of
  these interfaces:
  - `ITickable`: `Tick` runs each frame, as `Update`.
  - `IFixedTickable`: `FixedTick` runs at a fixed rate, as `FixedUpdate`.
  - `ILateTickable`: `LateTick` runs after all `Tick` calls, as `LateUpdate`.
- Give a service its dependencies in its constructor.
- When a context is disposed, it disposes its child contexts first, except the groups of the next section.

### Split a large context into groups

When a context has many services, put the services of each area in a child context, and give that to `Own`. Such a child
is a group. It lives as long as the context that owns it.

```csharp
using RamenSea.Foundation.Contexts;

public class PipesContext: BaseContext {
    public PipeService pipes { get; }
    public PumpService pumps { get; }

    public PipesContext(MatchContext match, SeaService sea): base(match) {
        this.pipes = this.Own(new PipeService(sea));
        this.pumps = this.Own(new PumpService(this.pipes));
    }
}

public class MatchContext: BaseContext {
    public SeaService sea { get; }
    public PipesContext pipes { get; }

    public MatchContext(GameContext game): base(game) {
        this.sea = this.Own(new SeaService());
        this.pipes = this.Own(new PipesContext(this, this.sea));
    }
}
```

- The owner updates and disposes the group in its place among the owned services.
- An object that the owner or one of its child contexts injects can use `IInject<PipesContext>`. If two groups fit,
  `Inject` throws an error.
- Give a group the services that it uses in its constructor. Do not read them from the parent, because a property
  that is not set yet is null, with no error.
- Give a service the other services that it uses, or its group if it uses most of it. Do not give it the whole context.
- Do not use `Own` for a context with a shorter life than its parent, such as a level in a match. Give that context the
  owner as its parent, not a group. Then it is disposed before all services of the owner.

## 2. Use the services

```csharp
using RamenSea.Foundation.Contexts;
using UnityEngine;

public class ScoreView: MonoBehaviour, IInject<MatchContext> {
    private ScoreService score;

    public void Inject(MatchContext context) {
        this.score = context.score;
    }
    private void Awake() {
        // The services are ready here.
    }
}
```

An object can implement `IInject` for more than one context. `Inject` uses the nearest context that fits: the context
itself, its groups, its parent, the groups of the parent, and so on. It throws an error if no context fits.

## 3. Run the contexts in Unity

```csharp
using RamenSea.Foundation3D.Services.Context;
using UnityEngine;

public class GameHost: BaseAppHost<GameContext> {
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void OnLoad() => Boot<GameHost>();

    protected override GameContext Create() => new();
}

public class MatchHost: BaseSceneHost<MatchContext, GameContext> {
    protected override MatchContext Create(GameContext app) => new(app);
}
```

Put each host in its own file. Add `MatchHost` to one object in the scene. Do not add `GameHost` to a scene, because
`Boot` creates it. `MatchHost` injects each object in its scene before that object's `Awake`.

A scene that needs no `GameContext`, such as a scene that shows one part of the game alone, can have a host with only one
context. It does not need an app host. If the game has one, `Boot` still starts it, but this context does not use it:

```csharp
public class PipesLabHost: BaseSceneHost<PipesLabContext> {
    protected override PipesLabContext Create() => new();
}
```

A PlayMode test can read the context of a scene host: `Object.FindAnyObjectByType<MatchHost>().context`. In the game, use
`IInject`.

If a host needs its own `Awake`, `Update`, `FixedUpdate`, `LateUpdate` or `OnDestroy`, override the method and
call `base`.

### Prefabs

`Instantiate` does not inject. Use a `Spawner`, which injects a prefab before its `Awake`. `Spawner` is a Unity class.
If a server uses the context too, put the spawner in a subclass that only the game has, and
change `MatchHost` to use it:

```csharp
using RamenSea.Foundation3D.Services.Context;
using UnityEngine;

public class ClientMatchContext: MatchContext {
    public Spawner spawner { get; }

    public ClientMatchContext(GameContext game, Transform owner): base(game) {
        this.spawner = new Spawner(this, owner);
    }
}

public class MatchHost: BaseSceneHost<ClientMatchContext, GameContext> {
    protected override ClientMatchContext Create(GameContext app) => new(app, this.transform);
}
```

To spawn, a component implements `IInject<ClientMatchContext>`, keeps `context.spawner` and calls
`this.spawner.Spawn(this.prefab, parent)`. The type of `prefab` must be a component, not `GameObject`.

Components with `IInject<MatchContext>` still work, because a `ClientMatchContext` is a `MatchContext`. Do not spawn in
the constructor of a context, because its properties are not all set.

If you make a client subclass of the app context, use the same type in `BaseAppHost<...>` and as the second type of each
`BaseSceneHost<..., ...>`.

### Recyclers

A recycler keeps objects that are not in use and gives them out again. Add one of these components to the scene:

| Component | Use it for | The root of a prefab needs |
| --- | --- | --- |
| `SealedRecyclerBehavior` | one prefab, no code | `RecyclableObject` |
| `RecyclerBehavior<T>` | one prefab, in a subclass for your type | `T`, an `IRecyclableObject` |
| `KeyedRecyclerBehavior<TKey, T>` | several prefabs, one for each key | `T`, an `IKeyedRecyclableObject<TKey>` |
| `TypedRecyclerBehavior<T>` | several prefabs, the key is the type of the component | `T`, such as a subclass of `TypedRecyclerObject` |
| `AddressableRecyclerBehavior` | addressable prefabs, loaded on the first `Get` | the component that you ask for |

Without a component, use `PrefabRecycler<T>`, `KeyedPrefabRecycler<TKey, T>` or `AddressableRecycler<T>`. These do not set
`recycler` on an object, so give it back with `pool.Recycle(bullet)`, or with `pool.Recycle(key, bullet)` for a
`KeyedPrefabRecycler`. `AddressableRecycler<T>` also does not call `OnGet` and `OnRecycle` of an `AddressableRecyclerObject`.

A class that implements `IRecyclableObject` or `IKeyedRecyclableObject<TKey>` itself needs its own method:
`public void Recycle() => this.recycler.Recycle(this);`, or `this.recycler.Recycle(this.recyclerKey, this)` with a key.

```csharp
using RamenSea.Foundation3D.Components.Recyclers;
using UnityEngine;

public class Bullet: RecyclableObject {
    private void OnCollisionEnter(Collision collision) => this.Recycle();
}
public class BulletRecycler: RecyclerBehavior<Bullet> { }
```

Put each component in its own file.

- `Get` returns an active object below the parent of the recycler, with the local position, rotation and scale of the
  prefab. A UI object is also the last sibling. Set a different parent or position after each `Get`. You must reset all
  other state, usually in `OnEnable`.
- Do not call `Recycle` in `Awake`, `OnEnable` or `OnGet` of an object. `Get` still returns the object as active and in
  use, but the call can run `OnRecycle` and `OnEnable` one more time, or throw because `recycler` is not set yet.
- A second `Recycle` of the same object does nothing.
- Give an object back to the recycler component that made it, and with the key of its `Get`. A different component throws.
  `RecyclerBehavior` and `KeyedRecyclerBehavior` also accept an object with no recycler, such as one placed by hand. It
  then belongs to them. `AddressableRecyclerBehavior` throws for it.
- A recycler that is destroyed also destroys the objects in its pool. Objects in use stay only if they are not below the
  destroyed object. `Recycle` then destroys them, and `Get` throws. The `Get` of an
  `AddressableRecyclerBehavior` then throws `OperationCanceledException`.
- In the Editor, the parent field starts as the recycler itself. If it is empty, `KeyedRecyclerBehavior` uses itself, and
  the others use the scene root.
- A recycler injects its prefabs only if you set its `spawner`. Do that in the `Inject` of a component that uses the
  recycler: `this.recycler.spawner = context.spawner`. Set it before the first `Get` and do not change it later. The
  recycler must not outlive the context of the spawner.
- Pass `destroyCancellationToken` to the `Get` of an `AddressableRecyclerBehavior`. Then `Get` throws at once when the
  caller is destroyed, and makes no object.
- If your class has its own `OnDestroy`, override the method of the recycler or of `AddressableRecyclerObject`, and
  call `base`.

### Services that outlive a scene

The object of the app host stays when a scene unloads, so each service in `GameContext` is available in all scenes.

Such a service can be a component. Add it with `AddService` in `Create` of the app host. The host injects the component
before its `Awake`. Give the context an interface, so that a server can pass its own `IMusicPlayer`:

```csharp
using RamenSea.Foundation.Contexts;

public interface IMusicPlayer {
    void Play(string song);
}

public class GameContext: BaseContext {
    public SaveService save { get; }
    public IMusicPlayer music { get; }

    public GameContext(IMusicPlayer music) {
        this.save = this.Own(new SaveService());
        this.music = music;
    }
}
```

```csharp
using RamenSea.Foundation.Contexts;
using RamenSea.Foundation3D.Services.Context;
using UnityEngine;

public class MusicPlayer: MonoBehaviour, IMusicPlayer, IInject<GameContext> {
    private SaveService save;

    public void Inject(GameContext context) {
        this.save = context.save;
    }
    public void Play(string song) {
        // Play the song.
    }
}

public class GameHost: BaseAppHost<GameContext> {
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void OnLoad() => Boot<GameHost>();

    protected override GameContext Create() => new(this.AddService<MusicPlayer>());
}
```

- Unity updates and destroys a component, so do not give it to `Own`.
- Do not call the component in the constructor of a context, because its `Inject` and `Awake` run later.
- In the `OnDisable` or `OnDestroy` of the component, only unsubscribe or unregister from other services, because they can
  be disposed already. Make the service accept that after its `Dispose`.
- For a prefab, use `Instantiate(Resources.Load<MusicPlayer>("MusicPlayer"), this.services)` in `Create`. Do not use a
  serialized field on the app host. `Boot` makes the host in code, so the field is null.

If a service must live for some scenes only, such as a match with three levels, let a service in `GameContext` keep the
context of the match:

```csharp
using RamenSea.Foundation.Contexts;

public class MatchService: ITickable, IFixedTickable, ILateTickable {
    public MatchContext current { get; private set; }

    public void Begin(GameContext game) {
        this.End();
        this.current = new MatchContext(game);
    }
    public void End() {
        this.current?.Dispose();
        this.current = null;
    }
    public void Tick(float deltaTime) => this.current?.Tick(deltaTime);
    public void FixedTick(float deltaTime) => this.current?.FixedTick(deltaTime);
    public void LateTick(float deltaTime) => this.current?.LateTick(deltaTime);
}

public class LevelContext: BaseContext {
    public LevelContext(MatchContext match): base(match) { }
}
```

```csharp
using System;
using RamenSea.Foundation3D.Services.Context;
using UnityEngine;

public class LevelHost: BaseSceneHost<LevelContext, GameContext> {
    [SerializeField, Tooltip("On in the first level only.")] private bool startsMatch;

    protected override LevelContext Create(GameContext app) {
        var starts = this.startsMatch;
#if UNITY_EDITOR
        // Makes a match when you press Play in a later level.
        starts |= app.matches.current == null;
#endif
        if (starts) {
            app.matches.Begin(app);
        }
        return new(app.matches.current ?? throw new InvalidOperationException("Load the first level first."));
    }
}
```

`GameContext` makes the service with `this.matches = this.Own(new MatchService())`.

- Turn on `startsMatch` in the scene of the first level only. If it is off there, a restart keeps the old match with no
  error.
- To restart the match, load the first level again. Its host calls `Begin`, which ends the old match.
- Do not call `Begin` from a button, because the old level still runs in that frame.
- To leave the match, load the menu. Its host calls `app.matches.End()` in `Create`.

### Saved values

`KeyStoreService` saves small values in PlayerPrefs. It is Unity code. If shared code must save, declare an interface in the
shared code, implement it in Unity code with a `KeyStoreService`, and pass it to the constructor of the context, as the
example does with `IMusicPlayer`.

- The type of the value selects the storage. Use `Set(key, 5L)` for `GetLong`, `Set(key, 5d)` for `GetDouble`, and
  `Set(key, 1f)` for `GetFloat`.
- To save an object, first set `jsonSerializer = new UnityJsonSerializer()`. Read it with `GetDeserializedObject<T>(key)`.
- Give the object public fields, because `JsonUtility` does not write properties. Mark each class or struct of your own that
  is the type of a field or of a list element with `[Serializable]`, and give it public fields too. Mark a `Dictionary`
  field with `[SerializeField]`. Do not use a field of a type such as `DateTime` or `Guid`. Otherwise the value is lost, in
  most cases with no error.
- Put a list, an array or an enum in a class with a public field. `Set` throws for one alone.
- `DeleteAll` deletes all PlayerPrefs of the game, not only the keys with `keyPrefix`.

## 4. Run the contexts in a server

Add the Foundation3D repository as a git submodule and reference `DotNet/Foundation/Foundation.csproj`. Keep the full
repository, because the project compiles the source in `Packages/`. The server needs .NET 10.

- Put the submodule outside the folder of the server project, because .NET compiles each `.cs` file below that folder.
- Compile the shared code of the game from its place in `Assets`, and do not copy it. For example, in the project file of
  the server: `<Compile Include="../Client/Assets/Scripts/Shared/**/*.cs" />`.

```csharp
using var game = new GameContext();
using var match = new MatchContext(game);
while (isRunning) {
    game.Tick(deltaTime);
    match.Tick(deltaTime);
}
```

If a service needs them, also call `FixedTick` at a fixed rate and `LateTick` after `Tick` on all contexts.

If the constructor of a context throws, the services that it already made stay alive until its parent is disposed, or
are never disposed if it has no parent. A server can run for a long time, so dispose them in the constructor:

```csharp
public MatchContext(GameContext game): base(game) {
    try {
        this.score = this.Own(new ScoreService(game.save));
    } catch {
        this.Dispose();
        throw;
    }
}
```

`Tick`, `FixedTick` and `LateTick` go to groups, but not to other child contexts.
Use one context from one thread. Matches that share a
`GameContext` can run on different threads, but then the services in `GameContext` must be thread-safe. Stop the match
threads before you dispose the `GameContext`.

# Tests in Play mode

The assembly `Foundation3DTesting` plays a scene in a test. Add it to the references of the PlayMode test assembly. For
`SimulatedInput`, also add `Unity.InputSystem`. `SimulatedInput` exists only if the game has the Input System package.

```csharp
using System.Collections;
using NUnit.Framework;
using RamenSea.Foundation3D.Testing;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

public class WalkTests {
    [TearDown]
    public void Clean() => PlayTest.Reset();

    [UnityTest]
    public IEnumerator ThePlayerWalksForward() {
        using var time = new FixedFrameTime(1f / 60f);
        using var input = new SimulatedInput();
        var keyboard = input.AddKeyboard();
        yield return PlayScenes.Load("Assets/Scenes/Match.unity");
        var player = Object.FindAnyObjectByType<PlayerView>();
        var start = player.transform.position.z;

        keyboard.Press(Key.W);
        yield return PlaySteps.Until(() => player.transform.position.z > start + 1f, 120, "the player walked 1 meter");
    }
}
```

- `SimulatedInput` adds keyboards, mice and gamepads that the game sees as real ones. Real devices are off while it exists.
  It works only with the Input System. `UnityEngine.Input` does not see these devices.
  Real devices stay in lists such as `Gamepad.all`, so in a test use the `device` of the simulated one.
- `FixedFrameTime` gives each frame the same length, so a slow computer gives the same result.
- `PlaySteps.Frames` waits for frames, `FixedSteps` for physics steps, and `Until` for a condition. The first two can check
  the state in each step.
- `PlayScenes.Load` loads a scene by its path. In the Editor, the scene list does not need to have it.
- The app host and its `GameContext` stay for all tests of a run, and so do saved values. Set the state that a test needs at
  its start.
- Call `PlayTest.Reset` in `TearDown`. When a check fails inside `PlaySteps`, Unity does not run the `using` of the test.

A test that takes more than a few seconds, such as a full match, is useful while you work on the game, but it must not delay each
merge. Mark it, so that a normal run and `Run All` skip it:

```csharp
[UnityTest, Explicit, Category("Slow"), Timeout(600000)]
public IEnumerator ABotPlaysAFullMatch() {
```

- `Timeout` is in milliseconds. Without it, Unity stops a test after 180 seconds.
- Run the slow tests from the command line, with the project closed:
  `<path to Unity> -batchmode -projectPath . -runTests -testPlatform PlayMode -testCategory Slow -testResults slow.xml`.
  For those of one class, add `-testFilter <class>`. Without `-testCategory`, a name filter in Unity also runs slow tests. To skip them,
  add `-testCategory '!Slow'`. In `cmd.exe`, write it without the quotes.
  In the Test Runner window, select a slow test and choose `Run Selected`.

To run the tests of plain C# code without Unity, see `Documentation~/TestsWithoutUnity/README.md`.
