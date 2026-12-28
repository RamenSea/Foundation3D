# C#

These are the rules for C# that the checks of this repository do not fully enforce. For code that uses Unity, read also
[the Unity rules](../../../../Packages/Foundation3D/Documentation~/AgentGuide.md#unity-rules). If the two disagree, the Unity rules win. `AGENTS.md` wins over both.

## Needs judgment

- **`_ = DoAsync()` hides a warning.** Await the call. If it must run alone, use one helper that logs errors and has an owner that cancels it.
- **A broad `catch` also catches a cancellation.** Catch all errors only at one outer border, and let `OperationCanceledException` pass.
- **`!` checks nothing.** Change the type, or throw at the border.
- **`_ =>` in a switch on an enum hides a new member.** Leave it out.
- **Write `-=` in the same change as `+=`.** Use a named method, not a lambda. No analyzer finds a missing `-=`.
- **Use a class if the value must change.** A write to a copy of a struct is lost with no error. `IDE0250` finds a struct that can be `readonly`.
- **Use a `record` for small data that does not change.** Equality of a list in a record compares the reference. Use a class for services and objects with a life.
- **Write the concrete class first.** [Code structure](../../../../AGENTS.md#code-structure) says when an interface is useful. Use `sealed` by default, because a class that nobody designed for inheritance breaks when somebody inherits from it. `CA1852` checks internal classes.
- **Return `IReadOnlyList<T>`, not a lazy query.** In code that runs each frame, write a loop.
- **Do not use `ConfigureAwait`.** Code in a game often needs its context after the `await`.
- **Pass in a `TimeProvider` for the real time.** `RS0030` finds `DateTime.UtcNow` only in code that needs no Unity.
