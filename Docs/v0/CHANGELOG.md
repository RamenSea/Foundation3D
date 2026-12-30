Unreleased

- New guide `ProjectCopies.md`: how to work in several copies of a game at once, with Git worktrees, one folder for all copies, a copied
  `Library` and the clean-up

V 0.8.1

- Agent guide: a search for faults ends after 1 hour and 2 rounds without a different limit from the user, and an open serious fault
  of the change, such as a lost save, stops the merge until the user accepts it, also if the merge policy lets agents merge
- New guide `LongRuns.md`: how to do a long study, such as AI training or bot matches, and a search for faults
- Agent guide: after a fix, an agent runs again only what the fix can affect, and it does not end its turn while a run that it needs is
  active
- Agent guide: limits for the time of the fast tests. Each slow test checks for a fault or saves a result. Only a new feature needs a
  PlayMode test in the scene of the game, not a fix or a small change
- Agent guide: after a change to the format of saved data, the agent also loads a save from before the change
- Agent guide: no test or bot for what only a person can judge, and test the smallest part that can show the fault first

V 0.8.0

- Breaking: `PredictableRandom` throws `ArgumentOutOfRangeException` in `Next(max)` for a maximum below 0, and in
  `Next(min, max)` for a maximum below the minimum, as `System.Random`. It returned a number outside the range before.
  The numbers of the other ranges do not change
- Breaking: removed `Copy` of `PredictableRandom.State`. `random.state.Copy(saved)` changed only a copy. Use
  `random.state = saved`. In place of `saved.Copy(random.state)`, use `saved = random.state`
- Breaking: the parameter `percentChance` of `NextBool` is `probability`, because it is from 0 to 1
- Breaking: removed the serialization constructor of `BaseFoundationException`. Remove the call of it from a subclass
- `Third Party Notices.md` has the licenses of the code that `PredictableRandom` and `SerializableUuid` are based on
- `PredictableRandom` throws for a saved state with indexes that no random has. It returned only 0 for some of them
  before
- `Shuffle` also takes a `PredictableRandom`
- More Unity tests: hosts, `Spawner`, `SerializableUuid`, `VariationAudioSource` and simulated input
- `StringBuilderScope`: a second `Dispose` no longer gives the builder of the next owner to a third one
- Contexts: a context no longer keeps a group in memory that was disposed before it
- Breaking: `context` of `BaseSceneHost` is public to read, so a test needs no reflection. A test that finds it with
  reflection and only `BindingFlags.NonPublic` gets null. Use `host.context` there
- Breaking: `Own` throws for a context that has a different parent
- Breaking: key store: with `UnityJsonSerializer`, `Set` throws for an object if `JsonUtility` can write none of its fields, such as
  a class with only properties. It stored `{}` over the old value before
- Breaking: key store: `GetDeserializedObject` throws for a type that `jsonSerializer` does not support, such as `List<int>`.
  It always returned the default value before
- Key store: `GetLong`, `GetDouble`, `GetUuid` and `GetDeserializedObject` log an error for a key that holds a `bool`, an
  `int` or a `float`, such as after `Set(key, 5)` in place of `Set(key, 5L)`
- Key store: `IKeyStoreService`, `IKeyStoreJsonSerializer` and `KeyStoreService` have nullable annotations. Code with
  `#nullable enable` that calls or implements them can get nullable warnings. Give a default value that is not null, or
  check the result. Implement `T? Deserialize<T>(string json, T? defaultValue)`, with `where T : default` if it is explicit
- Nullable annotations for the recyclers, the hosts, `SerializableUuid`, `VariationAudioSource`, `PlaySteps`, `GetDefault`,
  `FlatMap` and some helpers. Nothing changes at run time. Code with `#nullable enable` can get nullable warnings:
  implement `IRecycler? recycler` or `IKeyedRecycler<TKey>? recycler`, and add `where TKey: notnull` to a generic subclass of
  `KeyedRecyclerBehavior`. Check `context` of `BaseSceneHost`, which is null until `Awake`, and `assetReference` of
  `AddressableRecyclerObject`, which is null until a recycler makes the object
- Contexts: a child context that its parent owns, `Own(new PipesContext(this))`, is a group. The parent injects it with
  `IInject<PipesContext>`, and disposes it in the order of the owned services, not before all of them
- `BaseSceneHost<TContext>` runs a scene that needs no app context
- Recyclers: a recycler that was never active also destroys the objects in its pool when it is destroyed
- Recyclers: `Recycle` in the `OnDestroy` of another component on a destroyed recycler destroys the object
- Addressable recycler: a canceled `Get` throws `OperationCanceledException` also if the load fails
- `Instantiate` in edit mode copies only the child, if you give it a child of a prefab asset
- `Next(float, float)` never returns a value above the maximum. Rounding did that about one time in 40 million
- Install Agent Guide warns about a `CLAUDE.md` in a folder above the project, and about one that names `AGENTS.md`
  without an import of it
- The error of a scene host with no app host tells you to check the context type of the app host
- Key store: `GetDeserializedObject` with `UnityJsonSerializer` reads a nullable struct, such as `Vector3?`
- Docs: hooks of `AddressableRecyclerObject`, an exception in `Tick`, and Unity objects in the key store
- Agent guide: rules for animations in code with DOTween, and `DOTweenSetup.md` for DOTween Pro in Unity 7
- `ToUnity` and `ToNumerics` convert vectors and rotations between System.Numerics and Unity
- New assembly `Foundation3DTesting` for PlayMode tests: simulated input, a fixed frame time, exact steps and scene loads
- New project template in `Documentation~/TestsWithoutUnity` that runs the tests of shared code with the .NET SDK.
  It also checks C# rules, such as a `catch` of each exception, `async void` and `ToString` or `Parse` of a number without a culture, and bans random
  numbers without a seed and the time of the PC. In an old project, it fails only for new faults
- The agent guide separates the fast tests, which run before each merge, from slow tests for work on the game. Slow tests are welcome,
  have `[Explicit, Category("Slow")]` and never delay a merge. An agent writes them without asking first, also if a rule of the game
  outside the guide, such as one from AgentFoundation, asks for the agreement of a person
- The agent guide is shorter and says which rules win when a game has other rules. The details of design values, prefabs and animations
  are in `DesignValues.md`, `Prefabs.md` and `Animations.md`, which an agent reads when it needs them
- `UnityTraps.md` has the faults in Unity code that give no error, with six new ones, such as `Lerp` with `Time.deltaTime`
- For a game that used the template before a release: the test `ThereIsNoNewBannedCall` is now `ThereIsNoNewFault` and has more
  rules. To accept the old faults one time, see "Known faults" in `Documentation~/TestsWithoutUnity/README.md`
- Install Agent Guide also makes `DotNet` from this template, with the shared code and the tests that it finds. A package update
  replaces only `DotNet/Foundation3D`. Another `DotNet` folder of the game does not change
- The rules for agents in this repository follow version 3 of AgentFoundation, with a normal review, a required security review and squash merges. Nothing changes for games
- Tests without Unity: the test project of a game ignores a `Directory.Packages.props` and a `Directory.Build.targets` in a
  folder above the game, such as those of a server
- Docs: `KeyedPrefabRecycler`, `Recycle` of your own recyclable class, a server and the game in one repository, Play mode tests
  that share the app host, and where the test template is without Unity
- Agent guide: rules for tests, for random numbers in services, and for when a feature is done
- `.editorconfig` of this repository uses the common C# conventions. The code has its format, and `DotNet/check.sh` checks
  that, but not inside `#if` parts for Unity. Private fields and type parameters have its names. Nothing changes for games
- Agent guide: rules for shared code and classes (DRY and SOLID), keys and modes, Editor steps, and pull requests and review
- `LinterSetup.md` has the steps to add Microsoft.Unity.Analyzers to a game, and the agent guide and the README point to it
- Agent guide: use `?.` and `??` for plain C# objects, and not for Unity objects
- `DotNet/check.sh` of this repository runs the lint and type rules and the tests that need no Unity
- `DotNet/check.sh` also runs the test project of `Documentation~/TestsWithoutUnity`, and finds missing
  and unused `.meta` files
- Breaking: the package and the agent guide need C# 14 and .NET 10, as Unity 7 has. The package does not compile on a platform
  where Unity still has C# 9, such as Universal Windows Platform or Embedded Linux
- Breaking: recycler components: `Recycle` throws for an object of a different recycler. It went into the wrong pool
  before, or `AddressableRecyclerBehavior` logged a warning and deactivated it
- Breaking: `AddressableRecyclerBehavior`: `Recycle` also throws for an object with no recycler, such as one placed by hand.
  It logged a warning and deactivated the object before
- Breaking: `RecyclerBehavior` and `KeyedRecyclerBehavior`: `Get` throws after the recycler is destroyed. It made an object
  that nobody owned
- Breaking: `PrefabRecycler.prefab` is read-only. For a different prefab, make a new recycler
- Breaking: `Preload<T>` of `AddressableRecyclerBehavior` does not check that the prefab has a `T`. `Get<T>` does. A wrong
  type in one call no longer breaks the other calls with the same key
- Recyclers: `Recycle` does nothing while the recycler changes the state of the same object: in `OnGet`, `OnDisable`,
  the `OnRecycle` hook and the `OnEnable` of a reused object. `Get` also returns a new object that went into its pool in
  its `Awake` or `OnEnable` as active and in use. Before, two callers could get one object, or the call repeated without
  end
- Recyclers: `Recycle` ignores an object that `Clear` destroyed in the same frame. The next `Get` returned it before
- Recyclers: an object that clears its pool in `OnDisable` or the `OnRecycle` hook is destroyed too
- `RecyclerBehavior` and `KeyedRecyclerBehavior`: an object with no recycler belongs to the first one that gets it with
  `Recycle`. Two recyclers could give it out before
- Keyed recyclers: `Recycle` ignores an object that is already in the pool of a different key. Two callers could get it before
- Addressable recycler: a canceled `Get` throws at once, not when the load ends, and always on the main thread
- `Fetch Prefabs` of `KeyedRecyclerBehavior` keeps the list and logs an error if it finds nothing
- The recycler components have a common base class, `RecyclerComponent`
- Install Agent Guide keeps the encoding of `AGENTS.md`, also UTF-16 and a UTF-8 byte order mark. If it can not, it
  changes nothing and shows an error
- Snap To Ground uses the lowest point of the object. A rotated object or a table that is one mesh sank into the ground
- Snap To Ground moves selected objects in the order of their lowest points, so a stack with uneven pivots stays a stack
- Agent guide: rules for button presses, a `Rigidbody` and `NonAlloc` physics calls. Numbers on the screen follow the language of the
  game, an agent reviews the whole project only when the user asks, and some rules are shorter, changed or removed
- `GameDesign.md` says what belongs in `Docs/Design` and what in `Docs/Game`
- Tests without Unity: the message for a random object without a seed says where the seed comes from, and the README tells how to
  leave out files that use Unity
- Breaking: `EditorGizmo`: `GetDirectionMesh` returns a `Mesh`, not a `UniTask<Mesh>`. Remove the `await` in a subclass. The methods
  now also exist in a build, so an override needs no `#if UNITY_EDITOR`
- `VariationAudioSource`: the button `Test Play` works only in play mode. In edit mode it changed the pitch and the volume in the
  scene

V 0.7.1

- Addressable recycler: a recycler or an object that was never active no longer keeps the asset loaded after it is
  destroyed

V 0.7.0

- Breaking: removed the empty `ILogger` and `ConsoleLogger`
- Breaking: with `UnityJsonSerializer`, `Set` of a key store throws for a type that `JsonUtility` can not write, such as a
  list, an array, an enum, a `Tuple` or a `BigInteger`. It stored `{}` before and lost the value
- Breaking: `GetDeserializedObject` of `KeyStoreService` throws if `jsonSerializer` is not set, as `Set` does
- `KeyStoreService`: `Remove` and `DeleteAll` save when `defaultAutoSave` is on, and `GetString` returns the default, also
  null, for a missing key
- `SerializableUuid.Empty` is a new instance each time, so a loaded field can not change it
- `NextBool(1)` is always true. It was false about one time in 33 million
- `StringBuilderPool` does not keep a builder with a capacity of more than 1 million chars
- `StringBuilderScope` has `Append` and `Insert` for `char`, `int` and `char[]`
- `PredictableRandom.State.Copy` does not write into the array of another copy of the state
- `AngleRadian` and `AngleDegree` are correct for a vector with a negative zero, such as `-Vector2.up`
- `HSVColor` keeps an HDR color
- `Instantiate` works in edit mode for an object that is not a prefab. It returned null
- `VariationAudioSource` finds its `AudioSource` in a player build too
- `EditorGizmo`: the public fields exist in a player build, and a direction gizmo does not write a mesh into the scene
- Addressable recycler: `Get` and `Preload` are canceled if a recycler that was never active is destroyed during the load
- Recyclers: Fetch Prefabs of a keyed recycler can be undone
- Recyclers: a reused UI object is the last sibling, as a new one is, so a list that is filled again has the correct order
- Snap To Ground lifts an object that is partly below the ground, works with a pivot above the collider, ignores triggers,
  and keeps the move of a prefab instance. It also uses the lowest collider, such as the legs of a table, works in Prefab
  Mode, and moves stacked objects from the lowest to the highest
- The uuid field in the Inspector has the correct indent, and Random is off when more than one object is selected
- The agent guide installer does not change an `AGENTS.md` that it can not read without loss, such as a Windows-1252 file
  with special characters
- Install Agent Guide gives no false warning when `CLAUDE.md` is a link to `AGENTS.md`, and its warning
  has the correct import line for `.claude/CLAUDE.md`
- The agent guide tells agents not to use `System.Numerics` types in a settings class, because Unity does not save them
- No compiler warnings from the package in Unity 7: the nullable annotation in `DictionaryExtensions`, the serialization
  constructor of `BaseFoundationException`, and `prefabResourceFolder` of `KeyedRecyclerBehavior` in player builds
- The .NET project ignores the `Directory.Build.props` of a repository that contains it
- The agent guide tells agents to put Unity code in an assembly definition, so that tests can use it
- The package declares the audio, IMGUI, JSON and physics modules that it uses

V 0.6.0

- The agent guide points to Unity's official agent skills and no longer repeats what they cover. The guide wins when they
  disagree
- The agent guide tells agents to check a change in Play mode, and the diff of scenes and prefabs, before they finish
- Added `Documentation~/GameDesign.md`, a guide for agents that write a game design. The agent guide points to it
- The agent guide tells agents how to keep saved values when they rename a serialized field
- Breaking: `Get` of a recycler resets the parent and the local position, rotation and scale of a reused object to those
  of a new one. Set them after each `Get`
- Breaking: `PrefabRecycler` is a class, not a struct, and its `stack` is private
- Breaking: a recycler that is destroyed also destroys the objects in its pool. `RecyclerBehavior`,
  `KeyedRecyclerBehavior` and `AddressableRecyclerObject` have a virtual `OnDestroy` now. Override it and call `base`
- Breaking: `prefabRecycler` of `RecyclerBehavior` and `KeyedRecyclerBehavior` is read-only
- Breaking: removed the `KeyedPrefabRecycler` constructor that takes `PrefabRecycler` values. It ignored its parent
- Breaking: `TypedRecyclerBehavior` uses the `recyclerKey` of a prefab in `Get`, as it did in `Recycle`
- Breaking: `IAddressableRecycler.Get` takes a `CancellationToken`, and the interface has `Contains`. `prefabLoad` of
  `AddressableRecycler` is private, and `prefab` is read-only
- Recyclers: `RecyclableObject` and `TypedRecyclerObject` have a public `Recycle()`
- Recyclers: an object that recycles itself in `OnDisable` is no longer given to two callers
- Recyclers: a double recycle no longer runs `OnRecycle` twice, and `Recycle` stays fast with a large pool
- Recyclers: they work before their `Awake`, and a copy of an inactive prefab is active after `Get`
- Recyclers: clear errors for an object with no recycler, an empty prefab slot and two prefabs with the same key
- Recyclers: added `Contains` and `Clear` to the pools
- Addressable recycler: `Get` takes a `CancellationToken`. A recycler that is destroyed during a load cancels it
- Addressable recycler: an asset stays loaded while an object that uses it exists, is not released twice, and a failed
  load is reported one time
- Added a guide for recyclers to the package `README.md`
- The root `README.md` has the correct install steps, Unity version and Addressables version
- Fixed the match sample in the package `README.md`: a restart now makes a new match, and `FixedTick` and `LateTick` reach it
- The package `README.md` shows how to dispose the services of a context when its constructor throws
- The agent guide tells agents how to restart a match and how to count a cooldown

V 0.5.0

- Breaking: removed VContainer. A project that uses it must add it to its own manifest
- Breaking: removed `Composer`, `BaseContextProvider`, `SealedContextProvider` and the VContainer `BaseContext`
- Breaking: `BaseContext.EXECUTION_ORDER_CONTEXT` and `BaseContextProvider.EXECUTION_ORDER_SCENE_PROVIDER` are now
  `ContextExecutionOrder.APP_HOST` and `ContextExecutionOrder.SCENE_HOST`
- Breaking: removed `BaseMechanicRunner` and `BaseMechanicBehavior`. Use a scene context for the
  wiring and the update order. The sorted mechanic lists and `EditorSetUp` have no replacement
- Added contexts in the `Foundation` assembly: `BaseContext`, `IInject<TContext>`, `ITickable`, `IFixedTickable`,
  `ILateTickable`. They run without Unity
- Added `BaseAppHost`, `BaseSceneHost` and `Spawner` to run contexts in Unity
- Added `BaseAppHost.AddService` for services that are components and stay in all scenes
- Recyclers can use a `Spawner` to inject the prefabs that they create
- Added `DotNet/Foundation`, a project file to build `Foundation` without Unity
- Added a guide for contexts to the package `README.md`
- Added a guide for AI agents. `Foundation3D > Install Agent Guide` puts it in the `AGENTS.md` of a game, and package
  updates keep it current

V 0.4.0

- Upgraded base project to Unity 7000.0 (CoreCLR); UniTask, VContainer 1.20.0, NaughtyAttributes 2.1.6
- Fixed `SerializableUuid` equality (stack overflow) and hash code
- Fixed player builds failing on unguarded `using UnityEditor`
- Addressable recycler: failed loads no longer hang, recycling a non-recycler `T` works, `OnDestroy` is overridable
- Recyclers skip destroyed pooled objects and ignore double recycles
- KeyStore: `Set` now honours `keyPrefix`; numbers saved with invariant culture; `GetUuid` no longer throws
- Fixed `HSVColor.FromColor` value, `GetBit(31)`, `PredictableRandom.state` snapshots, `Direction` NaN, `ScaleTo`/`ScaleAspect`, `SetLocalPositionAndRotation(Transform)`
- `KeyedRecyclerBehavior` uses its serialized parent transform
- Editor: fixed `SerializableUuid` drawer layout and the Snap To Ground menu path

V 0.3.4

- Updated base project to Unity 6
- Broke `Vector2`'s `Angle` method into `AngleRadian` and `AngleDegree`
- Added `Vector2.Rotate`
- Added `float.DegreeToRadian` and `float.RadianToDegree`

V 0.3.3

- Added some more minor extensions

V 0.3.2

- Made the new mechanic runner more configurable

V 0.3.1

- Some minor extension improvements

V 0.3.0

- Implemented a first draft of a simple DI system
- Implemented a first draft of a game mechanic ordering system to help with game jams

V 0.2.4

- Fixed minor issue with AddressableRecyclerBehavior

V 0.2.3

- Fixed how issue with AddressableRecyclerBehavior allow shared addressables to be used
- 
V 0.2.2

- Did some improvements to the AddressableRecyclerBehavior, realizing generalizing it further made it extremely useful
as an general purpose shared recycler

V 0.2.1

- Continued rolling out experimental generic recyclers, this time using Unity's new Addressable system

V 0.2.0

- Finally brought in some recycler types into the library. Its a WIP to generalize these enough to be useful

V 0.1.8

- Locked PredictableRandom to a hard set of random values
- Cleaned PredictableRandom up a bit
- Created a reproducible, serializable, and sharable state for PredictableRandom 

V 0.1.7

- Began cleaning hte project up more
- Added some more common code

V 0.1.6

- Added a Vector2 extension

V 0.1.5

- Added VariationAudioSource
- Added HSVColor