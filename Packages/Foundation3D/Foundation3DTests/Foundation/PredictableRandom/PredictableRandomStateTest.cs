using System;
using NUnit.Framework;
using RamenSea.Foundation.Extensions;
using RamenSea.Foundation.General;

namespace RamenSea.Foundation3DTests.General
{
    public class PredictableRandomStateTest
    {
        [Test]
        public void StateDoesNotChangeWithLaterDraws()
        {
            var r = new PredictableRandom(1);
            r.Next();
            var saved = r.state;
            var expected = new[] { r.Next(), r.Next(), r.Next() };
            r.state = saved;
            CollectionAssert.AreEqual(expected, new[] { r.Next(), r.Next(), r.Next() });
        }
        [Test]
        public void AStateThatAGameSavedGivesTheSameNumbers()
        {
            var saved = new PredictableRandom.State
            {
                iNext = 0,
                iNextP = 21,
                seedArray = new[] {
                    0, 288681816, 645796012, 669912888, 1058680436, 1770552705, 1480063026, 1262621330, 1664863979,
                    1710938585, 2112117955, 1709848315, 731898113, 1457381361, 494590885, 1286704987, 2105913015,
                    250904840, 1690625948, 1422262058, 705889895, 1905756602, 1902153745, 407975132, 1814498737,
                    1549156849, 358541633, 550669467, 502232238, 1785418823, 1493470532, 732455156, 1648351228,
                    199259579, 769950088, 516565768, 1969340391, 699551987, 1791232102, 369179599, 2057377049,
                    1346276658, 2013606566, 1701603510, 62429582, 994222094, 1983060865, 2142097340, 993515765,
                    1989948259, 17978728, 1737275337, 1685288677, 109176668, 845016862, 740713381,
                },
            };
            CollectionAssert.AreEqual(saved.seedArray, new PredictableRandom(1).state.seedArray);
            Assert.AreEqual(534011718, new PredictableRandom(saved).Next());
        }
        [Test]
        public void TwoRandomsWithOneStateDoNotShareIt()
        {
            var saved = new PredictableRandom(1).state;
            var expected = new PredictableRandom(1).Next();
            var first = new PredictableRandom(saved);
            var second = new PredictableRandom(2) { state = saved };
            for (var i = 0; i < 100; i++)
            {
                first.Next();
            }
            Assert.AreEqual(expected, second.Next());
        }
        [Test]
        public void EachStateOfARandomCanBeRestored()
        {
            var r = new PredictableRandom(1);
            for (var i = 0; i < 200; i++)
            {
                var next = new PredictableRandom(r.state).Next();
                Assert.AreEqual(r.Next(), next);
            }
        }
        [TestCase(0, 0)]
        [TestCase(34, 0)]
        [TestCase(35, 56)]
        [TestCase(0, 22)]
        [TestCase(-1, 20)]
        [TestCase(56, 22)]
        public void RejectsAStateWithIndexesThatNoRandomHas(int iNext, int iNextP)
        {
            var state = new PredictableRandom(1).state;
            state.iNext = iNext;
            state.iNextP = iNextP;
            Assert.Throws<ArgumentException>(() => new PredictableRandom(state));
        }
        [Test]
        public void RejectsAStateWithoutAFullArray()
        {
            Assert.Throws<ArgumentException>(
                () => new PredictableRandom(default(PredictableRandom.State)));
            var state = new PredictableRandom(1).state;
            state.seedArray = new int[55];
            Assert.Throws<ArgumentException>(() => new PredictableRandom(state));
            state.seedArray = new int[57];
            Assert.Throws<ArgumentException>(() => new PredictableRandom(state));
        }
        [Test]
        public void TestState()
        {
            var r1 = new PredictableRandom(1);
            var r2 = new PredictableRandom(2);

            Assert.AreEqual(false, r1.Next() == r2.Next());
            r2.state = r1.state;
            Assert.AreEqual(true, r1.Next() == r2.Next());
            r1.Next();
            Assert.AreEqual(false, r1.Next() == r2.Next());
            r2.state = r1.state;
            for (int i = 0; i < 10000; i++)
            {
                Assert.AreEqual(true, r1.Next() == r2.Next());
            }

            r1 = new PredictableRandom();
            r2 = new PredictableRandom();
            for (int i = 0; i < 10000; i++)
            {
                r1.Next();
            }
            for (int i = 0; i < 400; i++)
            {
                r2.Next();
            }
            r2.state = r1.state;
            for (int i = 0; i < 10000; i++)
            {
                Assert.AreEqual(true, r1.Next() == r2.Next());
            }


        }
    }
}
