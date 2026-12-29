using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace RamenSea.Foundation3D.Testing
{
    /// <summary>
    /// Ends a pause that lasts too long while PlaySteps.FixedSteps waits for a physics step.
    /// In each frame, FixedUpdate runs first, if there is a step. It ends the limit if nobody waits. Then those that got
    /// their step call NeedStep again, and LateUpdate counts the frames of a pause, after all other components.
    /// </summary>
    [DefaultExecutionOrder(int.MaxValue)]
    internal sealed partial class PauseLimit : MonoBehaviour
    {
        private const double SECONDS = 5;
        private const int FRAMES = 100;

        [AutoStaticsCleanup] private static PauseLimit current;

        private double start;
        private int frames;
        private bool isNeeded;

        /// <summary>
        /// Changes when the limit ends a pause. If it changes during a wait, no real step came.
        /// </summary>
        [AutoStaticsCleanup] internal static int endedPauses { get; private set; }

        /// <summary>
        /// Limits a pause until the next physics step.
        /// </summary>
        internal static void NeedStep()
        {
            if (current == null)
            {
                current = new GameObject(nameof(PauseLimit)).AddComponent<PauseLimit>();
                DontDestroyOnLoad(current.gameObject);
            }
            current.isNeeded = true;
        }
        internal static void End()
        {
            if (current == null)
            {
                return;
            }
            current.enabled = false;
            Destroy(current.gameObject);
            current = null;
        }
        private void FixedUpdate()
        {
            if (!this.isNeeded)
            {
                End();
            }
            this.isNeeded = false;
            this.frames = 0;
        }
        private void LateUpdate()
        {
            if (Time.timeScale > 0 || !this.isNeeded || this.frames == 0)
            {
                this.start = Time.realtimeSinceStartupAsDouble;
                this.frames = Time.timeScale > 0 || !this.isNeeded ? 0 : 1;
                return;
            }
            this.frames++;
            if (this.frames > FRAMES && Time.realtimeSinceStartupAsDouble - this.start > SECONDS)
            {
                endedPauses++;
                Time.timeScale = 1;
            }
        }
    }
}
