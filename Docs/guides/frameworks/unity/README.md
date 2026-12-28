# Unity

These traps are not in [the Unity rules](../../../../Packages/Foundation3D/Documentation~/AgentGuide.md#unity-rules) of the guide for games.
They come from AgentFoundation. Nobody tested them in a Unity Editor.

- **Read a button press in `Update`, and use it in `FixedUpdate`.** A press is missed or used two times if you read it in `FixedUpdate`. Store it, use it one time and clear it. The exception is an Input System with the update mode `FixedUpdate`: read it only there.
- **Move a `Rigidbody` in `FixedUpdate`.** Use forces or its velocity for a dynamic body, and `MovePosition` for a kinematic body. A write to `transform.position` looks correct but breaks the physics.
- **Await a `UniTask` or an `Awaitable` one time.** They are pooled. For several callers, use `UniTaskCompletionSource`.
- **Call the Unity API only on the main thread.** Be careful after `Task.Run` and `ConfigureAwait(false)`. A release build does not check this.
- **Do not read `renderer.material` without an owner.** It makes a copy that your code must destroy. Use `sharedMaterial` to read.
- **Check for a full buffer after a `NonAlloc` physics call.** It drops hits with no error, and the hits have no order.
- **Do not use `Lerp(current, target, speed * Time.deltaTime)`.** The result depends on the frame rate. Use `SmoothDamp`, `MoveTowards` or `1 - exp(-speed * dt)`.
- **Do not depend on the order of `Awake` or `Update` between components.** Let one service call the others. The exception is an order that the code declares, as `ContextExecutionOrder` does for the hosts.
- **Do not allocate memory in each frame.** Change UI text only when its value changes, and do not use LINQ in `Update`.
