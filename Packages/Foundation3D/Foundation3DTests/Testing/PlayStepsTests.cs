using System;
using System.Collections;
using NUnit.Framework;
using RamenSea.Foundation3D.Testing;
using UnityEngine;
using UnityEngine.TestTools;

namespace RamenSea.Foundation3DTests.Testing
{
    public class PlayStepsTests
    {
        [TearDown]
        public void Clean() => PlayTest.Reset();

        [UnityTest]
        public IEnumerator StepsTheGivenNumber()
        {
            var frame = Time.frameCount;
            var checks = 0;
            yield return PlaySteps.Frames(5, () => checks++);
            Assert.That(checks, Is.EqualTo(5));
            Assert.That(Time.frameCount - frame, Is.EqualTo(5));

            yield return PlaySteps.FixedSteps(1);
            var time = Time.fixedTimeAsDouble;
            checks = 0;
            yield return PlaySteps.FixedSteps(7, () =>
            {
                checks++;
                Assert.That(Time.fixedTimeAsDouble, Is.EqualTo(time + checks * Time.fixedDeltaTime).Within(1e-6));
            });
            Assert.That(checks, Is.EqualTo(7));
        }
        [UnityTest]
        public IEnumerator UntilStopsAtTheRightFrame()
        {
            var frame = Time.frameCount;
            yield return PlaySteps.Until(() => Time.frameCount == frame + 3, 3, "three frames");
            Assert.That(Time.frameCount, Is.EqualTo(frame + 3));
        }
        [Test]
        public void UntilGivesUp()
        {
            Assert.That(PlaySteps.Until(() => true, 0, "nothing").MoveNext(), Is.False);

            var steps = PlaySteps.Until(() => false, 2, "the moon");
            Assert.That(steps.MoveNext() && steps.MoveNext(), Is.True);
            Assert.That(Assert.Throws<TimeoutException>(() => steps.MoveNext()).Message, Does.Contain("the moon"));
        }
        [UnityTest]
        public IEnumerator EachFrameHasTheSameTime()
        {
            var before = Time.captureDeltaTime;
            using (new FixedFrameTime(0.05f))
            {
                yield return null;
                yield return PlaySteps.Frames(5, () => Assert.That(Time.deltaTime, Is.EqualTo(0.05f).Within(1e-6)));
            }
            Assert.That(Time.captureDeltaTime, Is.EqualTo(before));

            Assert.Throws<ArgumentOutOfRangeException>(() => new FixedFrameTime(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FixedFrameTime(float.NaN));
        }
        [UnityTest]
        public IEnumerator APauseDoesNotStopTheTestForever()
        {
            Time.timeScale = 0;
            var start = Time.realtimeSinceStartupAsDouble;
            var steps = PlaySteps.FixedSteps(1);
            TimeoutException error = null;
            while (error == null)
            {
                try
                {
                    Assert.IsTrue(steps.MoveNext(), "There was a physics step in the pause.");
                }
                catch (TimeoutException e)
                {
                    error = e;
                    continue;
                }
                yield return steps.Current;
            }
            Assert.That(Time.realtimeSinceStartupAsDouble - start, Is.GreaterThanOrEqualTo(5));
            Assert.That(error.Message, Does.Contain("timeScale"));
            Assert.That(Time.timeScale, Is.EqualTo(1));
        }
        [Test]
        public void ResetEndsAPauseAndAFixedFrameTime()
        {
            var before = Time.captureDeltaTime;
            Time.timeScale = 0;
            new FixedFrameTime(0.05f);
            Assert.Throws<InvalidOperationException>(() => new FixedFrameTime(0.05f));

            PlayTest.Reset();

            Assert.That(Time.timeScale, Is.EqualTo(1));
            Assert.That(Time.captureDeltaTime, Is.EqualTo(before));
        }
    }
}
