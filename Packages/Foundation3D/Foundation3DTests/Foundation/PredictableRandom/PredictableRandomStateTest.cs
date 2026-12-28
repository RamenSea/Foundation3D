using System;
using NUnit.Framework;
using RamenSea.Foundation.Extensions;

namespace RamenSea.Foundation3DTests.PredictableRandom {
    public class PredictableRandomStateTest {
        [Test]
        public void StateDoesNotChangeWithLaterDraws() {
            var r = new Foundation.General.PredictableRandom(1);
            r.Next();
            var saved = r.state;
            var expected = new[] { r.Next(), r.Next(), r.Next() };
            r.state = saved;
            CollectionAssert.AreEqual(expected, new[] { r.Next(), r.Next(), r.Next() });
        }
        [Test]
        public void TwoRandomsWithOneStateDoNotShareIt() {
            var saved = new Foundation.General.PredictableRandom(1).state;
            var expected = new Foundation.General.PredictableRandom(1).Next();
            var first = new Foundation.General.PredictableRandom(saved);
            var second = new Foundation.General.PredictableRandom(2) { state = saved };
            for (var i = 0; i < 100; i++) {
                first.Next();
            }
            Assert.AreEqual(expected, second.Next());
        }
        [Test]
        public void EachStateOfARandomCanBeRestored() {
            var r = new Foundation.General.PredictableRandom(1);
            for (var i = 0; i < 200; i++) {
                var next = new Foundation.General.PredictableRandom(r.state).Next();
                Assert.AreEqual(r.Next(), next);
            }
        }
        [TestCase(0, 0)]
        [TestCase(34, 0)]
        [TestCase(35, 56)]
        [TestCase(0, 22)]
        [TestCase(-1, 20)]
        [TestCase(56, 22)]
        public void RejectsAStateWithIndexesThatNoRandomHas(int iNext, int iNextP) {
            var state = new Foundation.General.PredictableRandom(1).state;
            state.iNext = iNext;
            state.iNextP = iNextP;
            Assert.Throws<ArgumentException>(() => new Foundation.General.PredictableRandom(state));
        }
        [Test]
        public void RejectsAStateWithoutAFullArray() {
            Assert.Throws<ArgumentException>(
                () => new Foundation.General.PredictableRandom(default(Foundation.General.PredictableRandom.State)));
            var state = new Foundation.General.PredictableRandom(1).state;
            state.seedArray = new int[55];
            Assert.Throws<ArgumentException>(() => new Foundation.General.PredictableRandom(state));
            state.seedArray = new int[57];
            Assert.Throws<ArgumentException>(() => new Foundation.General.PredictableRandom(state));
        }
        [Test]
        public void TestState() {
            var r1 = new Foundation.General.PredictableRandom(1);
            var r2 = new Foundation.General.PredictableRandom(2);
            
            Assert.AreEqual(false, r1.Next() == r2.Next());
            r2.state = r1.state;
            Assert.AreEqual(true, r1.Next() == r2.Next());
            r1.Next();
            Assert.AreEqual(false, r1.Next() == r2.Next());
            r2.state = r1.state;
            for (int i = 0; i < 10000; i++) {
                Assert.AreEqual(true, r1.Next() == r2.Next());
            }
            
            r1 = new Foundation.General.PredictableRandom(); 
            r2 = new Foundation.General.PredictableRandom();
            for (int i = 0; i < 10000; i++) {
                r1.Next();
            }
            for (int i = 0; i < 400; i++) {
                r2.Next();
            }
            r2.state = r1.state;
            for (int i = 0; i < 10000; i++) {
                Assert.AreEqual(true, r1.Next() == r2.Next());
            }


        }
    }
}