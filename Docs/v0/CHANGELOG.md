Unreleased

- The agent guide points to Unity's official agent skills and no longer repeats what they cover. The guide wins when they
  disagree
- The agent guide tells agents to check a change in Play mode, and the diff of scenes and prefabs, before they finish
- Added `Documentation~/GameDesign.md`, a guide for agents that write a game design. The agent guide points to it
- The agent guide tells agents how to keep saved values when they rename a serialized field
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