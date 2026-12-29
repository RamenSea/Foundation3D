using NUnit.Framework;
using RamenSea.Foundation3D.Extensions;
using UnityEngine;
using Numerics = System.Numerics;

namespace RamenSea.Foundation3DTests.Extensions
{
    public class NumericsExtensionsTests
    {
        [Test]
        public void EachValueKeepsItsPlace()
        {
            Assert.AreEqual(new Vector2(1, 2), new Numerics.Vector2(1, 2).ToUnity());
            Assert.AreEqual(new Vector3(1, 2, 3), new Numerics.Vector3(1, 2, 3).ToUnity());
            Assert.AreEqual(new Vector4(1, 2, 3, 4), new Numerics.Vector4(1, 2, 3, 4).ToUnity());
            Assert.AreEqual(new Quaternion(1, 2, 3, 4), new Numerics.Quaternion(1, 2, 3, 4).ToUnity());

            Assert.AreEqual(new Numerics.Vector2(1, 2), new Vector2(1, 2).ToNumerics());
            Assert.AreEqual(new Numerics.Vector3(1, 2, 3), new Vector3(1, 2, 3).ToNumerics());
            Assert.AreEqual(new Numerics.Vector4(1, 2, 3, 4), new Vector4(1, 2, 3, 4).ToNumerics());
            Assert.AreEqual(new Numerics.Quaternion(1, 2, 3, 4), new Quaternion(1, 2, 3, 4).ToNumerics());
        }
        [Test]
        public void ARotationTurnsAVectorTheSameWay()
        {
            var rotation = Quaternion.Euler(20, 130, -40);
            var turned = Numerics.Vector3.Transform(new Numerics.Vector3(1, 2, 3), rotation.ToNumerics()).ToUnity();
            Assert.Less(Vector3.Distance(rotation * new Vector3(1, 2, 3), turned), 0.0001f);
        }
    }
}
