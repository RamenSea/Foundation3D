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
        public void CopyDoesNotWriteIntoASharedArray() {
            var first = new Foundation.General.PredictableRandom(1).state;
            var expected = (int[]) first.seedArray.Clone();
            var second = first;
            second.Copy(new Foundation.General.PredictableRandom(2).state);
            CollectionAssert.AreEqual(expected, first.seedArray);
            CollectionAssert.AreNotEqual(expected, second.seedArray);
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