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

        [AutoStaticsCleanup] private static PauseLimit s_current;

        private double _start;
        private int _frames;
        private bool _isNeeded;

        /// <summary>
        /// Changes when the limit ends a pause. If it changes during a wait, no real step came.
        /// </summary>
        [AutoStaticsCleanup] internal static int endedPauses { get; private set; }

        /// <summary>
        /// Limits a pause until the next physics step.
        /// </summary>
        internal static void NeedStep()
        {
            if (s_current == null)
            {
                s_current = new GameObject(nameof(PauseLimit)).AddComponent<PauseLimit>();
                DontDestroyOnLoad(s_current.gameObject);
            }
            s_current._isNeeded = true;
        }
        internal static void End()
        {
            if (s_current == null)
            {
                return;
            }
            s_current.enabled = false;
            Destroy(s_current.gameObject);
            s_current = null;
        }
        private void FixedUpdate()
        {
            if (!this._isNeeded)
            {
                End();
            }
            this._isNeeded = false;
            this._frames = 0;
        }
        private void LateUpdate()
        {
            if (Time.timeScale > 0 || !this._isNeeded || this._frames == 0)
            {
                this._start = Time.realtimeSinceStartupAsDouble;
                this._frames = Time.timeScale > 0 || !this._isNeeded ? 0 : 1;
                return;
            }
            this._frames++;
            if (this._frames > FRAMES && Time.realtimeSinceStartupAsDouble - this._start > SECONDS)
            {
                endedPauses++;
                Time.timeScale = 1;
            }
        }
    }
}
