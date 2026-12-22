using NUnit.Framework;
using RamenSea.Foundation3D.Extensions;
using UnityEngine;

namespace RamenSea.Foundation3DTests.Extensions {
    public class UnityExtensionsTests {
        [Test]
        public void AngleIsFromZeroToAFullTurnAlsoForNegativeZero() {
            Assert.AreEqual(180f, (-Vector2.up).AngleDegree(), 0.001f);
            Assert.AreEqual(180f, Vector2.down.AngleDegree(), 0.001f);
            Assert.AreEqual(0f, Vector2.up.AngleDegree(), 0.001f);
            Assert.AreEqual(90f, Vector2.right.AngleDegree(), 0.001f);
            Assert.AreEqual(270f, Vector2.left.AngleDegree(), 0.001f);
            Assert.AreEqual(Mathf.PI, (-Vector2.up).AngleRadian(), 0.001f);
            Assert.AreEqual(Mathf.PI * 1.5f, Vector2.left.AngleRadian(), 0.001f);
        }
        [Test]
        public void HsvKeepsAnHdrColor() {
            var color = new Color(2f, 1f, 0f).ToHSV().ToColor();
            Assert.AreEqual(2f, color.r, 0.001f);
            Assert.AreEqual(1f, color.g, 0.001f);
            Assert.AreEqual(0f, color.b, 0.001f);
            Assert.IsFalse(Color.red.ToHSV().hdr);
        }
    }
}
