using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace RamenSea.Foundation3D.Testing {
    /// <summary>
    /// Lets the physics go on when the game stays paused while PlaySteps.FixedSteps waits for a step. Without this, the
    /// wait never ends, and also the time limit of a test does not end it. There is one for all that wait. It ends by
    /// itself when nobody waits, because Unity does not run the rest of a coroutine whose object is destroyed.
    /// </summary>
    [DefaultExecutionOrder(int.MaxValue)]
    internal sealed partial class PauseLimit: MonoBehaviour {
        private const double SECONDS = 5;
        // On a busy computer, one frame can take seconds.
        private const int FRAMES = 100;

        [AutoStaticsCleanup] private static PauseLimit current;

        private double start;
        private int frames;
        private bool isNeeded;

        /// <summary>
        /// How many pauses it ended. When this changes during a wait, no real step came.
        /// </summary>
        [AutoStaticsCleanup] internal static int endedPauses { get; private set; }

        /// <summary>
        /// Limits a pause until the next physics step.
        /// </summary>
        internal static void NeedStep() {
            if (current == null) {
                current = new GameObject(nameof(PauseLimit)).AddComponent<PauseLimit>();
                DontDestroyOnLoad(current.gameObject);
            }
            current.isNeeded = true;
        }
        internal static void End() {
            if (current == null) {
                return;
            }
            // Unity destroys it later. Until then, it must do nothing, and a new wait needs a new one.
            current.enabled = false;
            Destroy(current.gameObject);
            current = null;
        }
        // It comes before those that wait for the step, and they ask again.
        private void FixedUpdate() {
            if (!this.isNeeded) {
                End();
            }
            this.isNeeded = false;
            // The next pause has its own 5 seconds.
            this.frames = 0;
        }
        // The last one in the frame, because a pause menu can set the time in each frame.
        private void LateUpdate() {
            if (Time.timeScale > 0 || !this.isNeeded || this.frames == 0) {
                this.start = Time.realtimeSinceStartupAsDouble;
                this.frames = Time.timeScale > 0 || !this.isNeeded ? 0 : 1;
                return;
            }
            this.frames++;
            if (this.frames > FRAMES && Time.realtimeSinceStartupAsDouble - this.start > SECONDS) {
                // A pause menu can stop the time again in the next frame. So the limit stays over until the next step.
                endedPauses++;
                Time.timeScale = 1;
            }
        }
    }
}
