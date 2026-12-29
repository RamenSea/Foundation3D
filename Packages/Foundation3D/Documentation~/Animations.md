# Animations in code

- For an animation that code starts, such as a UI transition or a counter, use the tween library that the game has. Do not write
  your own tween code. DOTween is in `Assets/Plugins/Demigiant`. TextMesh Pro shortcuts are only in DOTween Pro.
- If the game has no tween library, ask the user one time to import DOTween Pro from My Assets in the Package Manager.
  If they do not want it, or you cannot wait for an answer, use a coroutine and tell the user.
  Pro is a paid asset: do not download a copy, and do not commit its files to a public repository.
- After an import of DOTween Pro, and before the first batch run with it, read `DOTweenSetup.md` in this folder.
  Without that setup, batch tests can run without end, and your assembly does not find the UI shortcuts.
- A tween only shows state. Do not put a game rule, a hit or a game timer in it or in its callbacks.
  OnComplete can recycle an object that is only visual.
- Keep the tween in a field. Kill it in OnDisable, and before you start a new one on the same value.
  SetLink is not enough for a pooled object, because it can miss a Recycle and a Get in the same frame.
- Kill leaves the value where it is. Set the start scale, alpha or position before each new tween.
- Put the duration, the distance and the ease (an Ease or an AnimationCurve) in the Inspector.
- For UI that must move while Time.timeScale is 0, such as a pause menu, add SetUpdate(true).
- To await a tween, use tween.ToUniTask(TweenCancelBehaviour.KillAndCancelAwait, token). Cancel the token in OnDisable and before a
  new run. Do not call Kill on it: the code after the await then runs as if the tween was complete.
