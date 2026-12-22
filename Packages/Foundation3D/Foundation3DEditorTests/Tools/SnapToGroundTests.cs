using NUnit.Framework;
using RamenSea.Foundation3DEditor.Tools.General;
using UnityEditor;
using UnityEngine;

namespace RamenSea.Foundation3DEditorTests.Tools {
    public class SnapToGroundTests {
        // Far from the objects of an open scene.
        private const float GROUND = 5000f;
        private GameObject root;

        [SetUp]
        public void SetUp() {
            this.root = new GameObject("Root");
            this.Make(PrimitiveType.Cube, new Vector3(0, GROUND - 0.5f, 0)).localScale = new Vector3(20, 1, 20);
        }
        [TearDown]
        public void TearDown() {
            Selection.objects = new Object[0];
            Object.DestroyImmediate(this.root);
        }
        private Transform Make(PrimitiveType type, Vector3 position) {
            var t = GameObject.CreatePrimitive(type).transform;
            t.SetParent(this.root.transform);
            t.position = position;
            return t;
        }
        private static void Snap(Transform t) {
            Selection.objects = new Object[] { t.gameObject };
            SnapToGround.Perform();
        }

        [TestCase(3f)]
        [TestCase(0.2f)] // partly below the ground
        public void PutsACubeOnTheGround(float height) {
            var cube = this.Make(PrimitiveType.Cube, new Vector3(0, GROUND + height, 0));
            Snap(cube);
            Assert.AreEqual(GROUND + 0.5f, cube.position.y, 0.01f);
        }
        [Test]
        public void PivotCanBeAboveTheCollider() {
            var parent = new GameObject("Parent").transform;
            parent.SetParent(this.root.transform);
            parent.position = new Vector3(0, GROUND + 6f, 0);
            var child = this.Make(PrimitiveType.Cube, new Vector3(0, GROUND + 4f, 0));
            child.SetParent(parent, true);
            Snap(parent);
            Assert.AreEqual(GROUND + 0.5f, child.position.y, 0.01f);
        }
        [Test]
        public void IgnoresATrigger() {
            var trigger = this.Make(PrimitiveType.Cube, new Vector3(0, GROUND + 2f, 0));
            trigger.GetComponent<Collider>().isTrigger = true;
            var cube = this.Make(PrimitiveType.Cube, new Vector3(0, GROUND + 5f, 0));
            Snap(cube);
            Assert.AreEqual(GROUND + 0.5f, cube.position.y, 0.01f);
        }
        [Test]
        public void UsesTheSurfaceOfARotatedMesh() {
            var sphere = this.Make(PrimitiveType.Sphere, new Vector3(0, GROUND + 3f, 0));
            var mesh = sphere.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(sphere.GetComponent<Collider>());
            sphere.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
            sphere.rotation = Quaternion.Euler(45, 0, 45);
            Snap(sphere);
            Assert.AreEqual(GROUND + 0.5f, sphere.position.y, 0.02f);
        }
    }
}
