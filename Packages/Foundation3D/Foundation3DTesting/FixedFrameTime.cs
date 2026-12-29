using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace RamenSea.Foundation3D.Testing
{
    /// <summary>
    /// While this exists, the game time moves by the same amount in each frame, however long the frame really takes. So
    /// a test gives the same result on a slow computer. Dispose gives the real time back. Only one can exist at a time.
    /// </summary>
    public sealed partial class FixedFrameTime : IDisposable
    {
        [AutoStaticsCleanup] internal static FixedFrameTime current { get; private set; }

        private readonly float _before;

        public FixedFrameTime(float secondsPerFrame)
        {
            if (!(secondsPerFrame > 0) || float.IsInfinity(secondsPerFrame))
            {
                throw new ArgumentOutOfRangeException(nameof(secondsPerFrame), secondsPerFrame, "It must be above 0.");
            }
            PlayTest.NeedNone(current);
            current = this;
            this._before = Time.captureDeltaTime;
            Time.captureDeltaTime = secondsPerFrame;
        }
        public void Dispose()
        {
            if (current != this)
            {
                return;
            }
            current = null;
            Time.captureDeltaTime = this._before;
        }
    }
}
