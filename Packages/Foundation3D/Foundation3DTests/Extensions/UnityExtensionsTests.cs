using System.Collections.Generic;
using NUnit.Framework;
using RamenSea.Foundation.General;
using RamenSea.Foundation3D.Extensions;
using UnityEngine;

namespace RamenSea.Foundation3DTests.Extensions
{
    public class UnityExtensionsTests
    {
        [Test]
        public void AngleIsFromZeroToAFullTurnAlsoForNegativeZero()
        {
            Assert.AreEqual(180f, (-Vector2.up).AngleDegree(), 0.001f);
            Assert.AreEqual(180f, Vector2.down.AngleDegree(), 0.001f);
            Assert.AreEqual(0f, Vector2.up.AngleDegree(), 0.001f);
            Assert.AreEqual(90f, Vector2.right.AngleDegree(), 0.001f);
            Assert.AreEqual(270f, Vector2.left.AngleDegree(), 0.001f);
            Assert.AreEqual(Mathf.PI, (-Vector2.up).AngleRadian(), 0.001f);
            Assert.AreEqual(Mathf.PI * 1.5f, Vector2.left.AngleRadian(), 0.001f);
        }
        [Test]
        public void HsvKeepsAnHdrColor()
        {
            var color = new Color(2f, 1f, 0f).ToHSV().ToColor();
            Assert.AreEqual(2f, color.r, 0.001f);
            Assert.AreEqual(1f, color.g, 0.001f);
            Assert.AreEqual(0f, color.b, 0.001f);
            Assert.IsFalse(Color.red.ToHSV().hdr);
        }
        [TestCase(ScalingMode.None, 200f, 100f)]
        [TestCase(ScalingMode.Fill, 100f, 400f)]
        [TestCase(ScalingMode.AspectFit, 100f, 50f)]
        [TestCase(ScalingMode.AspectFill, 800f, 400f)]
        public void ScalesAWideSizeToATallContainer(ScalingMode mode, float width, float height)
        {
            AssertNear(new Vector2(width, height), new Vector2(200, 100).ScaleTo(new Vector2(100, 400), mode));
        }
        [TestCase(ScalingMode.AspectFit, 50f, 100f)]
        [TestCase(ScalingMode.AspectFill, 400f, 800f)]
        public void ScalesATallSizeToAWideContainer(ScalingMode mode, float width, float height)
        {
            AssertNear(new Vector2(width, height), new Vector2(100, 200).ScaleTo(new Vector2(400, 100), mode));
        }
        [Test]
        public void RotateTurnsCounterClockwise()
        {
            AssertNear(new Vector2(1.2321f, 1.8660f), new Vector2(2, 1).Rotate(30f * Mathf.Deg2Rad));
        }
        [Test]
        public void AngleIsInDegreesByDefault()
        {
            Assert.AreEqual(90f, Vector2.right.Angle(), 0.001f);
            Assert.AreEqual(Mathf.PI / 2, Vector2.right.Angle(true), 0.001f);
        }
        [Test]
        public void FitsAFlatSizeInAFlatContainer()
        {
            Assert.AreEqual(0.5f, new Vector2(200, 0).AspectFit(new Vector2(100, 0)));
        }
        [Test]
        public void FillHasNoSingleFactor()
        {
            Assert.AreEqual(1f, new Vector2(200, 100).ScaleAspect(new Vector2(100, 400), ScalingMode.Fill));
        }
        [Test]
        public void AngleIsTheOppositeOfDirection([Values(0f, 45f, 90f, 200f, 359f)] float degree)
        {
            Assert.AreEqual(degree, degree.DegreeToDirection().AngleDegree(), 0.001f);
        }
        [Test]
        public void HexagonNeighborsInAnEvenRow()
        {
            CollectionAssert.AreEquivalent(new Vector2Int[] {
                new(4, 2), new(6, 2), new(4, 3), new(5, 3), new(4, 1), new(5, 1),
            }, new Vector2Int(5, 2).HexagonSurroundingTiles());
        }
        [Test]
        public void HexagonNeighborsAreAddedToTheList()
        {
            var list = new List<Vector2Int> { new(9, 9) };
            Assert.AreSame(list, new Vector2Int(5, 2).HexagonSurroundingTiles(list));
            Assert.AreEqual(7, list.Count);
            Assert.AreEqual(new Vector2Int(9, 9), list[0]);
        }
        [TestCase(1)]
        [TestCase(-1)]
        public void HexagonNeighborsInAnOddRow(int row)
        {
            CollectionAssert.AreEquivalent(new Vector2Int[] {
                new(-1, row), new(1, row), new(0, row + 1), new(1, row + 1), new(0, row - 1), new(1, row - 1),
            }, new Vector2Int(0, row).HexagonSurroundingTiles());
        }
        [Test]
        public void LooksAwayFromATarget()
        {
            var looking = new GameObject("Looking").transform;
            var target = new GameObject("Target").transform;
            try
            {
                looking.position = new Vector3(5, 0, 2);
                target.position = new Vector3(3, 0, 2);
                looking.LookAway(target);
                Assert.AreEqual(0f, Vector3.Distance(Vector3.right, looking.forward), 0.001f);
            }
            finally
            {
                Object.DestroyImmediate(looking.gameObject);
                Object.DestroyImmediate(target.gameObject);
            }
        }
        private static void AssertNear(Vector2 expected, Vector2 actual)
        {
            Assert.AreEqual(0f, Vector2.Distance(expected, actual), 0.001f, $"Expected {expected}, but was {actual}");
        }
    }
}
