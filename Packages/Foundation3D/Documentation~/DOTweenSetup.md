# DOTween Pro setup for Unity 7

Tested with DOTween Pro 1.0.435 in Unity 7000.0.0b2. The setup tool of that version does not work there, so do these steps yourself.
Do them after each import, because an import can bring the deleted file back.

- Skip each step that is already done. Do not add a second assembly definition to a folder that has one.
- For another version, first look in its release notes for a Unity 7 fix. Do step 1 only if the exception occurs, and give the first
  batch run a time limit.

All paths are below `Assets/Plugins/Demigiant`.

1. Delete `DOTween/Editor/DOTweenUpgradeManager.dll` and its .meta file. It throws an exception on each Editor update. A batch test run
   then never starts its tests and writes a very large log.
2. Add three assembly definitions:

   | File | References | Platforms |
   |---|---|---|
   | `DOTween/Modules/DOTween.Modules.asmdef` | none | all |
   | `DOTweenPro/DOTweenPro.Scripts.asmdef` | DOTween.Modules, Unity.TextMeshPro | all |
   | `DOTweenPro/Editor/DOTweenPro.EditorScripts.asmdef` | DOTween.Modules, DOTweenPro.Scripts, Unity.TextMeshPro | Editor only |

   The name in each file is the file name without `.asmdef`.
3. Add the scripting defines `DOTWEEN_TEXTMESHPRO` and `UNITASK_DOTWEEN_SUPPORT` with an Editor script, for each platform that the game
   builds for. Use `PlayerSettings.GetScriptingDefineSymbols` and `SetScriptingDefineSymbols`, and keep the defines that are there.
   Without the second one, code that awaits a tween with UniTask does not compile.
4. In the Unity assembly definition of the game, reference DOTween.Modules, DOTweenPro.Scripts, UniTask and UniTask.DOTween.
   An assembly definition with `overrideReferences: true`, such as one for tests, also needs `DOTween.dll` and `DOTweenPro.dll` in
   `precompiledReferences`.

After these steps, one exception from `DOTweenUtilityWindowModules` remains after each script reload. Tests run with it. Do not try to
fix it.
