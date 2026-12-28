using NUnit.Framework;
using RamenSea.Foundation3DEditor.Tools.General;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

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
        public void PutsTheLegsOfATableOnTheGround() {
            var table = new GameObject("Table").transform;
            table.SetParent(this.root.transform);
            table.position = new Vector3(0, GROUND + 5f, 0);
            var top = this.Make(PrimitiveType.Cube, table.position);
            top.localScale = new Vector3(4, 0.2f, 4);
            top.SetParent(table, true);
            var leg = this.Make(PrimitiveType.Cube, table.position + new Vector3(1.5f, -1f, 1.5f));
            leg.localScale = new Vector3(0.2f, 2f, 0.2f);
            leg.SetParent(table, true);
            Snap(table);
            Assert.AreEqual(GROUND + 1f, leg.position.y, 0.01f);
        }
        [Test]
        public void StackedObjectsKeepTheirOrder() {
            var upper = this.Make(PrimitiveType.Cube, new Vector3(0, GROUND + 6f, 0));
            var lower = this.Make(PrimitiveType.Cube, new Vector3(0, GROUND + 3f, 0));
            Selection.objects = new Object[] { upper.gameObject, lower.gameObject };
            SnapToGround.Perform();
            Assert.AreEqual(GROUND + 0.5f, lower.position.y, 0.01f);
            Assert.AreEqual(GROUND + 1.5f, upper.position.y, 0.01f);
        }
        [Test]
        public void DoesNotMoveAnInactiveObject() {
            var cube = this.Make(PrimitiveType.Cube, new Vector3(0, GROUND + 3f, 0));
            cube.gameObject.SetActive(false);
            Snap(cube);
            Assert.AreEqual(GROUND + 3f, cube.position.y, 0.01f);
        }
        // Prefab Mode uses a preview scene, which has its own physics scene.
        [Test]
        public void UsesTheGroundOfItsOwnScene() {
            var preview = EditorSceneManager.NewPreviewScene();
            try {
                var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                SceneManager.MoveGameObjectToScene(ground, preview);
                SceneManager.MoveGameObjectToScene(cube, preview);
                // The ground of the open scene is between them.
                ground.transform.position = new Vector3(0, GROUND - 10.5f, 0);
                cube.transform.position = new Vector3(0, GROUND + 3f, 0);
                Snap(cube.transform);
                Assert.AreEqual(GROUND - 9.5f, cube.transform.position.y, 0.01f);
            } finally {
                Selection.objects = new Object[0];
                EditorSceneManager.ClosePreviewScene(preview);
            }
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
        public void PutsTheLowestCornerOfARotatedCubeOnTheGround() {
            var cube = this.Make(PrimitiveType.Cube, new Vector3(0, GROUND + 3f, 0));
            cube.rotation = Quaternion.Euler(0, 0, 30);
            Snap(cube);
            Assert.AreEqual(GROUND + 0.683f, cube.position.y, 0.01f);
        }
        // One mesh with the shape of a table. The point below its pivot is the underside of the top.
        [TestCase(true)]
        [TestCase(false)]
        public void PutsTheLegsOfATableMeshOnTheGround(bool isReadable) {
            var cube = this.Make(PrimitiveType.Cube, Vector3.zero);
            var part = cube.GetComponent<MeshFilter>().sharedMesh;
            var mesh = new Mesh();
            mesh.CombineMeshes(new[] {
                new CombineInstance { mesh = part, transform = Matrix4x4.Scale(new Vector3(4, 0.2f, 4)) },
                new CombineInstance { mesh = part, transform = Matrix4x4.TRS(new Vector3(1.5f, -1f, 1.5f), Quaternion.identity, new Vector3(0.2f, 2f, 0.2f)) },
            });
            Object.DestroyImmediate(cube.GetComponent<Collider>());
            cube.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
            mesh.UploadMeshData(!isReadable);
            cube.position = new Vector3(0, GROUND + 5f, 0);
            Snap(cube);
            Assert.AreEqual(GROUND + 2f, cube.position.y, 0.01f);
            Object.DestroyImmediate(mesh);
        }
        [Test]
        public void ACupWithALowPivotStaysOnTheTable() {
            var table = this.Make(PrimitiveType.Cube, new Vector3(0, GROUND + 3f, 0));
            var pivot = new GameObject("Table").transform;
            pivot.SetParent(this.root.transform);
            pivot.position = new Vector3(0, GROUND + 9f, 0);
            table.SetParent(pivot, true);
            var cup = this.Make(PrimitiveType.Cube, new Vector3(0, GROUND + 6f, 0));
            Selection.objects = new Object[] { cup.gameObject, pivot.gameObject };
            SnapToGround.Perform();
            Assert.AreEqual(GROUND + 0.5f, table.position.y, 0.01f);
            Assert.AreEqual(GROUND + 1.5f, cup.position.y, 0.01f);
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
