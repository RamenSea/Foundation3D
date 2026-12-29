# Traps in Unity code

These faults give no error, or only in some cases. Read the parts for your code before you write or review it.

## Input

- Read a button press in Update. FixedUpdate can miss it or see it two times. If FixedUpdate needs the press, set a field
  to true in Update. Set it to false only in FixedUpdate and OnEnable. During a pause, disable the actions of the character. If not,
  a press in the pause menu makes it act after the pause. Only if the update mode of the Input System is FixedUpdate, read a press
  there.

## Physics

- Move a Rigidbody in FixedUpdate: a dynamic one with forces or its velocity, a kinematic one with MovePosition. A write to
  transform.position looks right, but breaks its collisions. To teleport one, such as at a respawn, set Rigidbody.position.
  Set transform.position only for the start position of a new or pooled object.
- For all hits of a physics query, use RaycastAll, SphereCastAll or OverlapSphere, or in 2D the overload with a List. In 3D, the hits
  have no order. Use a NonAlloc call only in code that runs each frame. It drops hits with no error when its array is full: if the
  count is the length of the array, use a larger array and call again.

## Text with numbers

- A number in text, also in $"...", follows the region of the PC, such as 1,5 for 1.5. In a save, a message or a file, write and
  read it with CultureInfo.InvariantCulture, or write it with FormattableString.Invariant($"..."). On the screen, use the culture of
  the language that the game shows, not of the PC: string.Create(culture, $"..."). Get it from the service that holds the language.
  In a game that is only in English, use InvariantCulture there too. If a Web build needs other cultures, turn off Invariant
  Globalization in the Player settings.

## Time and order

- Do not use Lerp(current, target, speed * Time.deltaTime). The result depends on the frame rate. Use SmoothDamp, MoveTowards, or
  1 - exp(-speed * deltaTime) as the last value of the Lerp.
- Do not depend on the order of Awake or Update between components. Let one service call the others. The exception is an order that the
  code declares, as ContextExecutionOrder of the package does for the hosts.

## Async code

- Await a UniTask or an Awaitable only one time, because they are pooled. For several callers, use UniTaskCompletionSource.
- Call the Unity API only on the main thread. Be careful after Task.Run and ConfigureAwait(false). A release build does not check this.

## Materials and memory

- renderer.material makes a copy that your code must destroy. Use sharedMaterial to read. Do not write to it, because that changes the
  asset in the Editor.
- Do not allocate memory in each frame. Change the text of the UI only when its value changes, and do not use LINQ in Update.

## Files of images

- If you write a .meta file with only a guid for a new image, Unity can import the image as a cube. Set textureType and textureShape in
  OnPreprocessTexture of an AssetPostprocessor, only for an assetPath in the folder of these images.
