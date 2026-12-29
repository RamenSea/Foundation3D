#nullable enable
using System;
using System.Collections;
using UnityEngine;

namespace RamenSea.Foundation3D.Testing
{
    /// <summary>
    /// Steps Play mode, in a UnityTest or in a coroutine. Use it with yield return.
    /// </summary>
    public static class PlaySteps
    {
        private static readonly WaitForFixedUpdate s_fixedStep = new();

        /// <summary>
        /// Waits for a number of frames.
        /// </summary>
        /// <param name="count">The number of frames</param>
        /// <param name="check">Runs in each of these frames, after the Update of the scene and before its
        /// LateUpdate</param>
        public static IEnumerator Frames(int count, Action? check = null)
        {
            NeedCount(count, nameof(count));
            for (var i = 0; i < count; i++)
            {
                yield return null;
                check?.Invoke();
            }
        }

        /// <summary>
        /// Waits for a number of physics steps. While Time.timeScale is 0, no step comes. If such a pause lasts too
        /// long, this sets Time.timeScale to 1 and throws.
        /// </summary>
        /// <param name="count">The number of steps</param>
        /// <param name="check">Runs after each step, so it sees the result of the physics</param>
        public static IEnumerator FixedSteps(int count, Action? check = null)
        {
            NeedCount(count, nameof(count));
            for (var i = 0; i < count; i++)
            {
                var endedPauses = PauseLimit.endedPauses;
                PauseLimit.NeedStep();
                yield return s_fixedStep;
                if (PauseLimit.endedPauses != endedPauses)
                {
                    throw new TimeoutException("Time.timeScale stayed 0, so there was no physics step.");
                }
                check?.Invoke();
            }
        }

        /// <summary>
        /// Waits until something is true, and throws if that takes too many frames.
        /// </summary>
        /// <param name="isTrue">Runs immediately, and then one time in each frame until it is true</param>
        /// <param name="maxFrames">The highest number of frames to wait</param>
        /// <param name="what">What it waits for. The error says it.</param>
        public static IEnumerator Until(Func<bool> isTrue, int maxFrames, string what)
        {
            NeedCount(maxFrames, nameof(maxFrames));
            for (var i = 0; !isTrue(); i++)
            {
                if (i == maxFrames)
                {
                    throw new TimeoutException($"After {maxFrames} frames this is still not true: {what}.");
                }
                yield return null;
            }
        }

        private static void NeedCount(int count, string name)
        {
            if (count < 0)
            {
                throw new ArgumentOutOfRangeException(name, count, "It must be 0 or more.");
            }
        }
    }
}
