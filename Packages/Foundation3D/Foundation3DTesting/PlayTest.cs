using System;
using UnityEngine;

namespace RamenSea.Foundation3D.Testing {
    /// <summary>
    /// Cleans up after a test.
    /// </summary>
    public static class PlayTest {
        /// <summary>
        /// Ends a SimulatedInput and a FixedFrameTime that a test left, and a pause of the game, because Time.timeScale
        /// stays for the next test. When a check inside PlaySteps fails, Unity does not run the rest of the test, also
        /// not its using. So call this in the TearDown of each test class that uses PlaySteps, SimulatedInput or
        /// FixedFrameTime.
        /// </summary>
        public static void Reset() {
#if FOUNDATION3D_INPUT_SYSTEM
            SimulatedInput.current?.Dispose();
#endif
            FixedFrameTime.current?.Dispose();
            PauseLimit.End();
            Time.timeScale = 1;
        }

        internal static void NeedNone(object current) {
            if (current != null) {
                throw new InvalidOperationException($"Another {current.GetType().Name} still exists. Dispose it first. " +
                    "If an earlier test left it, call PlayTest.Reset in the TearDown of that test class.");
            }
        }
    }
}
