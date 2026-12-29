# Design values

A design value is a value that the user tunes in the Inspector. The section "Design values" in `AGENTS.md` has the main rules.

## A settings class and its asset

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
  Unity does not serialize System.Numerics types and gives no error. In a settings class, use a float for each axis.
- A value that only the component of one prefab reads can be a [SerializeField] on it, with [Range] or [Min] and a [Tooltip] with the unit.
  In Play mode, a change to a prefab reaches only new instances. For an object that lives long, such as the player, use a settings asset.

## Rename a field

- When you rename a serialized field, keep its saved values. In Unity code, add [FormerlySerializedAs("oldName")]. Shared code cannot use it:
  add the new field, copy the value in each asset with an Editor script, then remove the old field.

## Curves and servers

- AnimationCurve is Unity code. Keep it on a component or in the ScriptableObject. If a service needs it,
  OnValidate samples it into a list of floats in the settings class. Clear and fill the same list.
- If a server needs the values, write an Editor script that exports asset.value with JsonUtility. Do not copy values by hand.
  The server reads the file with System.Text.Json and IncludeFields = true. Without it, all values stay at their defaults with no error.
