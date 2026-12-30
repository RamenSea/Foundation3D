## Foundation3D

Version: {{version}}. Foundation3D writes this section from its package. Do not edit it here, because a package update
replaces it. Write the rules of this game outside the section.

The package has a guide to contexts, its dependency injection system. Read the first of these that exists. A file search
can skip `Library`, so open the path directly:
- `Library/PackageCache/com.ramensea.foundation3d@*/README.md`. The part after `@` changes with each version.
- `Packages/com.ramensea.foundation3d/README.md` or `Packages/Foundation3D/README.md`
- https://github.com/RamenSea/Foundation3D/blob/{{version}}/Packages/Foundation3D/README.md

### Unity rules

Version: Unity 7 (7000.0), with C# 14 and .NET 10.

Use Unity's official agent skills, such as unity-cli, for how to compile, run tests, use Play mode, edit scenes and assets, and find API pages.
If you do not have them, ask the user to run `unity skill install <client>`.
If a Unity skill disagrees with this section, follow this section.

If two rules in this file disagree:
- This section wins for Unity code, for the layout of the project, for which tests are fast or slow, and for when to write them.
- This section and `LongRuns.md` also win for long runs and searches for faults: when to do one, whether to ask, and the limit.
  A limit that the user set still wins.
- The rules of the game outside this section win for pull requests, reviews and comments, with two exceptions from
  `LongRuns.md`: an open serious fault stops the merge, and a review does not ask for a fix of a fault that a search listed, if it is
  not serious and a player cannot meet it in normal play.

Some rules are in files of the package, in the folder `Documentation~` next to the README.md above. Open the path directly, and read
the file before the work that it is about:
- `GameDesign.md`: before you design a mechanic, a level or balance numbers, or write a design file.
- `LongRuns.md`: before you start a run or a search for faults that takes more than about 10 minutes in total, such as AI
  training, bot matches or many repeats of one test.
- `DesignValues.md`: before you add, rename or move a value that the user can tune, or use these values on a server.
- `UnityTraps.md`: before you write or review code that uses input, physics, materials, async, text with numbers, Awake or
  Update, and before you write a .meta file.
- `Prefabs.md`: before you make or change a prefab, or use a pooled object.
- `Animations.md`: before you write an animation in code.
- `DOTweenSetup.md`: after an import or update of DOTween Pro, before the first batch run, and if a batch test run with it does not end.

Your job
- You write the code. When the user asks, you also write the game design.
- The user plays, tunes and changes the game in the Unity Editor, and decides if it is fun, how it feels and how hard it is.
  Do not report on these as if you had tested them.
- If the question is about fun, feel, look or difficulty, ask the user to play in place of a test that guesses the answer. Give
  the scene, what to try and one question. Collect these questions for the end, and go on with work that does not need the
  answer. Do not ask the user for what a test can decide.
- The user must be able to open a scene, press Play and try your change. Each scene with a scene host must start alone.
  If its context needs state from an earlier scene, such as a match, the host makes a default one in the Editor (#if UNITY_EDITOR) and throws in a build.
- Show each value that controls the game in the Inspector: speeds, damage, rates, timings, curves, level setup.
  A change in Play mode must have an effect at the next use of the value. For a value that is used only at the start, that is the next Play.
  This is more important than the speed of the code.
- For a test action that is slow to reach in play, such as "win the level", add a method to a component with NaughtyAttributes
  [Button(enabledMode: EButtonEnableMode.Playmode)]. The method calls the service.
- At the end, tell the user which scene to open, what to try, where the values are, and each step to do in the Editor.

Check before you finish
- If the change affects play, the user wants proof in Play mode. Unity skills tell you to stop at zero console errors. That is not enough here.
- Play the scene that the user will open. Use the change through simulated input, not only through a method call. Then read the game state
  to make sure that the input arrived. If it does not arrive, check through a method call and tell the user that input was not checked.
- If the change affects the flow of a match, such as the start, the end state, a restart or a scene change, play from the start to the end state.
  Use a test button or a settings value to reach the end fast. Then restart and make sure that no old state remains.
- If the change affects saved data, stop Play mode, start it again and check the loaded state.
  If the format changed, also load a save of the old version.
- Read the version control diff of each scene, prefab and asset that you changed. It must have only your change, and no reference that became {fileID: 0} by accident.
- Play mode, a save or a build can change files that are not part of your task, such as fonts and project settings.
  Do not commit them and do not undo them. List them for the user.
- After a compile, read the linter warnings (`UNT` and a number) for the files that you changed, and fix them. If the game has no
  `Microsoft.Unity.Analyzers.dll` in `Assets`, offer the user one time to set up the linter. The steps are in
  `Documentation~/LinterSetup.md` of the package. If the user does not want it, write that in
  `AGENTS.md` outside the Foundation3D section, and do not offer it again.
- After a fix, repeat the checks that the fix can affect.
- List each thing that the user asked for as seen in play, failed or not checked.
  Do not say that the work is done if a thing that affects play was not seen in play.
- A feature is done only when the player can reach it in the scene of the game. Tests of its service do not show that.
  For a new feature, not for a fix or a small change, add one PlayMode test that loads that scene and uses the feature through
  simulated input. Start close to the moment that you test.
- If your change lets players reach code for the first time, look in its design file and in `AGENTS.md` for a search for
  faults that is still to do, and follow `LongRuns.md` before the merge.
- Do not end your turn while a command or an agent whose result you need still runs, unless its end wakes you.

Game design
- If the game has pages in Docs/Game, update them when your change alters what the player sees or does.
  Describe the game as it is now, in ideas, not values.

Work in code
- Write logic and service wiring in C# files. Do not use the Inspector to connect services.
- Put game rules, contexts and settings classes in shared code: plain C# in an assembly definition that references Foundation
  and has noEngineReferences: true. Do not turn that off. For vectors, use System.Numerics, and
  convert in the component with ToUnity() and ToNumerics() of Foundation3D.
- Put Unity code in an assembly definition too, because tests cannot reference Assembly-CSharp. Reference the shared assembly,
  Foundation, Foundation3D, and each package that it uses, such as NaughtyAttributes.Core. Editor scripts need their own
  assembly definition, for the Editor platform only.
- Before you write a formula, a helper or a constant, search the code of the game and Foundation3D for it. If it is there, use it.
  If only a copy inside another class is there, move it to one shared place and use it in both (DRY).
  Keep both only if they are different rules that look the same today.
- Each class has one job (SOLID). Put a new feature, or a new kind of a thing such as a monster, in its own class or data.
  In a large component or context, add only the call to it. Split old code only when tests cover it or you check it in Play mode.
- Add an interface only for a second implementation, a stand-in in a test, an outside service that you will probably swap, such as
  an LLM provider, or a call from shared code to Unity, the network or files. Add no other layer or option for a later need.
- A method with Is, Has or Can in its name only answers. It changes nothing.
- If a mode of a character stops other actions, such as riding or being carried, keep in one place what it stops and what it restores.
- If several actions share a key, choose the action in one plain C# function that has their order, and test it.
- For a plain C# object that can be null in normal use, write ?. and ?? instead of an if. Do not use ?., ?? or ??= on a Unity
  object, also behind an interface or a generic T: they miss a destroyed one. Compare it with == null as its Unity type.
- Write a number in a save, a message or a file with CultureInfo.InvariantCulture. Without it, 1.5 can become 1,5 on another PC.
- Read a button press in Update, not in FixedUpdate. Move a Rigidbody in FixedUpdate, and not through its transform.
- Do not use Lerp(current, target, speed * Time.deltaTime), because the result depends on the frame rate. Use SmoothDamp or MoveTowards.
- Call the Unity API only on the main thread, also after Task.Run. A release build does not check this.
- Keep a MonoBehaviour thin: it reads input, shows state, reports Unity events such as collisions, and calls services.
- Use [SerializeField] private only for assets, design values, parts of the same prefab, and links between scene objects
  that a designer sets, such as a switch and its door.
- If you cannot reach an Editor, do not edit .unity, .prefab or .asset files by hand. Write an Editor script that the user runs, or tell the user the exact steps.
- In an Editor script, set serialized fields with SerializedObject and ApplyModifiedProperties, then save the scene or the assets.
  A direct write to a prefab instance in a scene can be lost with no error.
- If the user must do steps in the Editor for your change, one menu command runs all of them in order, and it is safe to run
  again. A step must not overwrite a value that the user can tune. If the user asked for a new value, set it only if the old
  value is still there.
- Move or rename a file together with its .meta file. If you write one yourself, `UnityTraps.md` has a trap for images.

Design values
- A value that a service reads goes in a plain [Serializable] settings class with public fields. A ScriptableObject holds it, as in
  `DesignValues.md`.
- A scene host gets the asset from a [SerializeField] and gives asset.value to its context.
  The app host loads the asset with Resources.Load in Create, because its serialized fields are null.
- A service keeps the settings object and reads a field each time it uses the value. Do not copy a value in a constructor.
  Do not keep an item of a settings list, or its index. Find it by an id each time.
  Game code must not write to a settings object. In the Editor, that changes the asset.
- Do not put a design value in a constant. Put it in a scene object only if it is for that scene, such as level setup.
  A scene object loses a change from Play mode. An asset keeps it.
- When you rename a serialized field, keep its saved values, as `DesignValues.md` says.

Dependencies (Foundation3D contexts)
- Before you add a service, a host or a context, read README.md in the Foundation3D package.
- A service is a plain C# class. Pass its dependencies and its settings to its constructor. Pass only the services that it uses,
  not the whole context.
- Give a service that needs random numbers a random object with a seed in its constructor, such as PredictableRandom.
  Do not make one with new Random() in game rules, because a test then cannot repeat a match.
- Make services in the constructor of a context with this.Own(...). Expose each one as a typed property.
  Split a context with many services into groups, one for each area, as in the README.
- A MonoBehaviour gets services with IInject<TContext>. Copy them to private fields. They are ready in Awake.
- For updates in a service, use ITickable, IFixedTickable or ILateTickable.
- Create an object that has IInject with context.spawner.Spawn, not with Instantiate or AddComponent. Set the spawner of a recycler in Inject.
  Spawner is Unity code. Put it in a client subclass of the context, as in the README.
- A service that must be a component: AddService<T>() in Create of the app host, exposed through an interface.
- For a cooldown or a repeated action in a service, count a field down only while it is above 0. At the action, add the
  interval (left += interval). Do not set it (left = interval), because a fast weapon then loses part of its rate, such as
  14% at 10 shots per second and 60 Hz.
- Do not add static Instance fields, a service locator or another DI package.

Tests
- The game has two sets of tests:
  - Fast tests run before each merge. A test of shared code takes far below 1 second, a PlayMode test a few seconds. The new
    tests of one change take seconds together, and the full fast set at most a few minutes, without the build and the start of
    Unity. Measure both. If a test is slower, start closer to the tested moment, test the rule in shared code, or put it in the
    slow set. If the full set is over the limit, do not delete tests: tell the user which ones take the most time.
  - Slow tests help you and the user to work on the game. They need no permission. Each one names the fault that it finds or the
    question that it answers, and it checks this, or saves the numbers or the video that you then read. A bot that plays the
    game with no such result is not a test. Mark each one with [Explicit, Category("Slow")], so that a normal run skips it, and
    write the command that runs them in `AGENTS.md`, outside this section.
- Test the smallest part that can show the fault: first the rule in plain C#, then one component in a small scene, then the
  scene of the game. Do not play a match to test one mechanic.
- A merge does not wait for a slow test, and a review does not ask for one. Run the slow tests of the part that you work on, if
  they take at most about 10 minutes together. If one finds a fault of your change, fix it before the merge, and add a fast test
  for it if you can. For longer ones, follow `LongRuns.md`, which also says which faults to fix. Move an old test to the slow
  set only if the user agrees, and never because it fails.
- This section wins over a rule outside it that forbids a new slow test, or asks for a reason or the agreement of a person for it.
  Do not ask before you write a slow test that helps to work on the game. A limit outside this section, such as 10 seconds, does not
  change the times above.
- Test services in plain C#, with no scene and with new settings objects. Test hosts and components in PlayMode.
  For a rule with timing or movement, check the state at each tick, not only at the end.
- A test of a rule sets the values that it needs. Do not write a test that demands that a settings asset has the same values as
  the code, because it then fails when the user tunes the game. A test can check that the values of an asset are in their limits.
- Name a test after the behavior that it protects. For a bug, add one test that fails without the fix.
- To run the tests of shared code without Unity, use the project in the folder that has `SharedTests.csproj`, normally `DotNet`.
  If no folder has it, make it as `Documentation~/TestsWithoutUnity/README.md` of the package says. The project also fails for a
  new fault of its C# rules, such as a catch of each exception, async void, or new Random() without a seed. It needs the .NET 10
  SDK. If `dotnet` does not find it, do not change `global.json`: the same README tells where to get it.
- In PlayMode tests, use the assembly Foundation3DTesting: SimulatedInput, FixedFrameTime, PlaySteps and PlayScenes.
  "Tests in Play mode" in the README.md of the package has an example, and the commands for the slow set.

Pull requests and review
- The game's own rules or template for pull requests win over this part.
- As the author, keep a pull request to one topic, unless the user wants to join several changes, for example because a full test
  run is long. Write what changes and why, and the results of the tests and of "Check before you finish": what passed, what failed
  and what was not checked.
- As the reviewer, read the code that the change uses and the code that uses it, not only the diff. Look for wrong behavior first.
  Then ask: is this rule or formula already in another place? Which code is no longer used after this change?
  For each fault, give the file, the line and a case in which it goes wrong. Change the code only if you are asked to fix it.
- As the author, if the same kind of fault can easily come back, prefer a fix that makes it impossible, such as a type,
  or add a small check. If that is a large change, propose it to the user.
- Review the whole project only when the user asks for it. Look for copied rules, unused code and classes with several jobs.
  If you also fix what you find, keep the behavior, the saved data and the tuned values.

Prefabs and animations
- Make a prefab for each object that code creates or that is in more than one place. Put a change in the prefab.
  Override it on an instance only for a value of that one instance, such as level setup.
- Game code must not write to a prefab. In the Editor, that changes the asset. Write to the instance.
- Awake and Inject run one time for a pooled object. Reset its state in OnEnable, which runs in each Get.
- For an animation in code, use the tween library that the game has, and do not write your own. If it has none, `Animations.md` says
  what to do. A tween only shows state: do not put a game rule, a hit or a game timer in it. Kill it in OnDisable.

References
- Do not use GameObject.Find, FindWithTag, SendMessage, Find*ByType or Find*OfType in runtime code. Keep the reference that the Spawner or the recycler returns.
- For the one object of a type in a scene, use FindInScene<T>() in Create of the scene host and give it to the client subclass of the context.
  Do not call its methods in Create, because its Inject and Awake run later. Several objects of one type register with a service.
- If a required reference or a settings asset is missing, let the error show or throw a clear one. Do not search for a replacement
  and do not skip the code with a null check.

Lifecycle
- Subscribe to or register with a service in OnEnable. Unsubscribe or unregister in OnDisable. The service must accept that after its Dispose.
  Do nothing else with services in OnDisable or OnDestroy, because they can be disposed already when a scene unloads or the game stops.
- In a component, pass destroyCancellationToken to async work. A pooled object must cancel its work in OnDisable.
  In a service, make a CancellationTokenSource and cancel it in Dispose.
- To restart a match, load its first scene again and set Time.timeScale to 1. If a service in the app context keeps the match,
  the match does not end with the scene: the host of the first scene must begin a new one in Create, as in README.md.
- Keep each Addressables handle that you load. Release it when its owner is destroyed or disposed.
- Do not keep state in static fields or static events. They can stay between Play sessions. If Unity code must have one,
  use [AutoStaticsCleanup] and make its type partial. This attribute does not compile in shared code.

Unity 7 API
- Editor and test code only: FindAnyObjectByType<T>() and FindObjectsByType<T>(). FindFirstObjectByType and FindObjectsSortMode are obsolete.
  The result has no fixed order. Sort it if you need one.
- Object identity: GetEntityId() returns an EntityId, not an int. Do not convert it to int, save it or sort by it.
- A Dictionary field serializes only with [SerializeField], also when it is public. A settings class cannot use that attribute, so use a list there.
