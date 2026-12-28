using System.Collections.Generic;
using NUnit.Framework;
using RamenSea.Foundation.Extensions;
using RamenSea.Foundation.General;

namespace RamenSea.Foundation3DTests.Extensions {
    // Has no Unity code. DotNet/Foundation.Tests also compiles this file.
    public class RandomExtensionsTests {
        private class Fixed: Foundation.General.PredictableRandom {
            public double value;
            public override double NextDouble() => this.value;
        }
        private class FixedSystemRandom: System.Random {
            public double value;
            public override double NextDouble() => this.value;
        }

        [Test]
        public void NextIsNeverMoreThanTheMaximum() {
            var highest = new Fixed { value = (int.MaxValue - 1) * (1.0 / int.MaxValue) };
            Assert.AreEqual(0.2f, highest.Next(-0.1f, 0.2f));
            Assert.AreEqual(0.1f, highest.Next(-1f, 0.1f));
            Assert.AreEqual(1f, highest.Next(5f, 1f));
        }
        [Test]
        public void ShuffleGivesTheSameOrderForASeed() {
            var array = new[] { 0, 1, 2, 3, 4, 5, 6, 7 };
            var list = new List<int>(array);
            array.Shuffle(new Foundation.General.PredictableRandom(1));
            list.Shuffle(new Foundation.General.PredictableRandom(1));
            CollectionAssert.AreEqual(new[] { 4, 6, 7, 5, 3, 2, 0, 1 }, array);
            CollectionAssert.AreEqual(array, list);
        }
        [Test]
        public void NextBoolWithAChanceOf1IsAlwaysTrue() {
            // The largest sample. As a float, it is 1.
            var highest = new Fixed { value = (int.MaxValue - 1) * (1.0 / int.MaxValue) };
            Assert.IsTrue(highest.NextBool(1f));
            Assert.IsFalse(highest.NextBool(0.999f));
            Assert.IsFalse(new Fixed { value = 0 }.NextBool(0f));
            var highestSystem = new FixedSystemRandom { value = highest.value };
            Assert.IsTrue(highestSystem.NextBool(1f));
            Assert.IsFalse(highestSystem.NextBool(0.999f));
            Assert.IsFalse(new FixedSystemRandom { value = 0 }.NextBool(0f));
        }
    }
}
