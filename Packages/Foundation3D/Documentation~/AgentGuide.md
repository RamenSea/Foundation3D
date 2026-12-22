## Foundation3D

Version: {{version}}. Foundation3D writes this section from its package. Do not edit it here, because a package update
replaces it. Write the rules of this game outside the section.

The package has a guide to contexts, its dependency injection system. Read the first of these that exists. A file search
can skip `Library`, so open the path directly:
- `Library/PackageCache/com.ramensea.foundation3d@*/README.md`. The part after `@` changes with each version.
- `Packages/com.ramensea.foundation3d/README.md` or `Packages/Foundation3D/README.md`
- https://github.com/RamenSea/Foundation3D/blob/{{version}}/Packages/Foundation3D/README.md

### Unity rules

Version: Unity 7 (7000.0).

Use Unity's official agent skills, such as unity-cli, for how to compile, run tests, use Play mode, edit scenes and assets, and find API pages.
This section does not repeat them. If you do not have them, ask the user to run `unity skill install <client>`.
If a Unity skill disagrees with this section, follow this section.

Your job
- You write the code. When the user asks, you also write the game design.
- The user plays, tunes and changes the game in the Unity Editor, and decides if it is good.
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
- Play the scene that the user will open. Use the change through real input, not only through a method call.
  Send key down and key up in separate frames. Then read the game state to make sure that the input arrived.
- If the change affects the flow of a match, play from the start to the end state. Restart two times and make sure that no old state remains.
  If the game saves, stop Play mode, start it again and check the loaded state.
- If the change affects a level, go through each new exit, jump and door with real input, and only with the abilities that the player has there.
- Read the version control diff of each scene, prefab and asset that you changed. It must have only your change, and no reference that became {fileID: 0} by accident.
- Play mode, a save or a build can change other files, such as fonts and project settings. Undo such a change only if your run made it.
  Do not touch a file that the user had already changed.
- After a fix, repeat the checks that the fix can affect.
- Capture a frame only if the change is visual.
- List each thing that the user asked for as seen in play, failed or not checked.
  Do not say that the work is done if a thing that affects play was not seen in play.

Write game design
- First read the designs and settings assets that the game already has. If you do not know the feeling that the game must give, ask the user.
- For a new game or a large mechanic, first give the user two or three ideas. They must differ in what the player does, not only in theme or numbers.
- If the open question is how something feels, build a small playable version of each idea, so that the user can compare them in play.
  Do not build the full mechanic or level before the user accepts its design.
- Write one short file for each mechanic, in Docs/Design, with these parts:
  - Goal: what the player does, and the feeling that it must give, in two sentences.
  - Rules: a numbered list, with exact conditions, and numbers with units.
  - Edge cases: pause, death, restart, two inputs at once, and each mechanic that this one touches.
  - Values: the name of each value in the settings asset, its start value and its limits. After that, the asset is the source of truth.
  - Checks: one line for each rule that a test or a Play mode run can prove.
  - Not in this version: ideas that the user did not accept. Do not build them.
- For a level, first write "This level teaches X by making the player do Y". Do not add a part only to improve a number.
- The user decides what is fun, how the game feels and how hard it is. Mark your guesses about these as guesses.
  After people play, change the design from their comments. Do not change it again and again from your own score.
- To balance numbers, play many matches in plain C# with simple bots and a different PredictableRandom seed for each match.
  Give the user the win rates and the values that you suggest. Bots compare options. They do not show how people play.
- If the code and the design differ, tell the user and correct the one that is wrong.

Work in code
- Write logic and service wiring in C# files. Do not use the Inspector to connect services.
- Put game rules, contexts and settings classes in shared code: plain C# in an assembly definition that references Foundation
  and has noEngineReferences: true. Do not turn that off. For vectors, use System.Numerics and convert in the component.
- Keep a MonoBehaviour thin: it reads input, shows state, reports Unity events such as collisions, and calls services.
- Use [SerializeField] private only for assets, design values, parts of the same prefab, and links between scene objects
  that a designer sets, such as a switch and its door.
- In an Editor script, set serialized fields with SerializedObject and ApplyModifiedProperties, then save the scene or the assets.
  A direct write to a prefab instance in a scene can be lost with no error.
- Move or rename a file together with its .meta file.

Design values
- A value that a service reads goes in a plain [Serializable] settings class with public fields. A ScriptableObject holds it:
```csharp
[Serializable] // Shared code, no UnityEngine.
public class MatchSettings {
    public float moveSpeedMetersPerSecond = 5f;
    public void Clamp() => this.moveSpeedMetersPerSecond = Math.Max(0f, this.moveSpeedMetersPerSecond);
}
[CreateAssetMenu] // Unity code, in its own file.
public class MatchSettingsAsset: ScriptableObject {
    public MatchSettings value = new();
    private void OnValidate() => this.value.Clamp();
}
```
- [Range], [Min] and [Tooltip] are Unity code. In a settings class, put the unit in the field name and the limits in Clamp.
- A scene host gets the asset from a [SerializeField] and gives asset.value to its context.
  The app host loads the asset with Resources.Load in Create, because its serialized fields are null.
- A service keeps the settings object and reads a field each time it uses the value. Do not copy a value in a constructor.
  Do not keep an item of a settings list, or its index. Find the item in the list each time, by an id field.
  Game code must not write to a settings object. In the Editor, that changes the asset.
- When you rename a serialized field, keep its saved values. In Unity code, add [FormerlySerializedAs("oldName")]. Shared code cannot use it:
  add the new field, copy the value in each asset with an Editor script, then remove the old field.
- Do not put a design value in a constant. Put it in a scene object only if it is for that scene, such as level setup.
  A scene object loses a change from Play mode. An asset keeps it.
- A value that only the component of one prefab reads can be a [SerializeField] on it, with [Range] or [Min] and a [Tooltip] with the unit.
  In Play mode, a change to a prefab reaches only new instances. For an object that lives long, such as the player, use a settings asset.
- AnimationCurve is Unity code. Keep it on a component or in the ScriptableObject. If a service needs it,
  OnValidate samples it into a list of floats in the settings class. Clear and fill the same list.
- If a server needs the values, write an Editor script that exports asset.value with JsonUtility. Do not copy values by hand.
  The server reads the file with System.Text.Json and IncludeFields = true. Without it, all values stay at their defaults with no error.

Dependencies (Foundation3D contexts)
- Before you add a service, a host or a context, read README.md in the Foundation3D package.
- A service is a plain C# class. Pass its dependencies and its settings to its constructor.
- Make services in the constructor of a context with this.Own(...). Expose each one as a typed property.
- A MonoBehaviour gets services with IInject<TContext>. Copy them to private fields. They are ready in Awake.
- For updates in a service, use ITickable, IFixedTickable or ILateTickable.
- Create an object that has IInject with context.spawner.Spawn, not with Instantiate or AddComponent. Set the spawner of a recycler in Inject.
  Spawner is Unity code. Put it in a client subclass of the context, as in the README.
- A service that must be a component: AddService<T>() in Create of the app host, exposed through an interface.
- Do not add static Instance fields, a service locator or another DI package.
- Test services in plain C#, with no scene and with new settings objects. Test hosts and components in PlayMode.
  For a rule with timing or movement, check the state at each tick, not only at the end.

Prefabs
- Make a prefab for each object that code creates or that is in more than one place. Give it one main component on the root.
- Declare a prefab field with the type of that component, not GameObject.
- For a part that several prefabs share, nest a prefab. For the same object with other values or art, make a prefab variant.
  Keep variants one level deep. If the object needs other components, make a new prefab and nest the shared parts.
- Put a change in the prefab. Use an override on an instance only for a value of that one instance, such as level setup.
  An overridden value ignores later changes to the prefab.
- In an Editor script, make a prefab with PrefabUtility.SaveAsPrefabAsset and edit it with PrefabUtility.EditPrefabContentsScope.
  Put it in a scene or in another prefab with PrefabUtility.InstantiatePrefab. To make a variant, save such an instance with SaveAsPrefabAsset.
- Game code must not write to a prefab. In the Editor, that changes the asset. Write to the instance.
- Inject and Awake run one time for a pooled object. OnEnable runs in each Get, before the caller sets a value.
  Reset state in OnEnable. Start work in a method that the caller calls after Get.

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
- Keep each Addressables handle that you load. Release it when its owner is destroyed or disposed.
- Do not keep state in static fields or static events. They can stay between Play sessions. If Unity code must have one,
  use [AutoStaticsCleanup] and make its type partial. This attribute does not compile in shared code.

Unity 7 API
- Editor and test code only: FindAnyObjectByType<T>() and FindObjectsByType<T>(). FindFirstObjectByType and FindObjectsSortMode are obsolete.
  The result has no fixed order. Sort it if you need one.
- Object identity: GetEntityId() returns an EntityId, not an int. Do not convert it to int, save it or sort by it.
- A Dictionary field serializes only with [SerializeField], also when it is public. A settings class cannot use that attribute, so use a list there.
