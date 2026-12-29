using NUnit.Framework;
using RamenSea.Foundation3DEditor.Tools.General;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RamenSea.Foundation3DEditorTests.Tools
{
    public class SnapToGroundTests
    {
        // Far from the objects of an open scene.
        private const float GROUND = 5000f;
        private GameObject _root;

        [SetUp]
        public void SetUp()
        {
            this._root = new GameObject("Root");
            this.Make(PrimitiveType.Cube, new Vector3(0, GROUND - 0.5f, 0)).localScale = new Vector3(20, 1, 20);
        }
        [TearDown]
        public void TearDown()
        {
            Selection.objects = new Object[0];
            Object.DestroyImmediate(this._root);
        }
        private Transform Make(PrimitiveType type, Vector3 position)
        {
            var t = GameObject.CreatePrimitive(type).transform;
            t.SetParent(this._root.transform);
            t.position = position;
            return t;
        }
        private static void Snap(Transform t)
        {
            Selection.objects = new Object[] { t.gameObject };
            SnapToGround.Perform();
        }

        [TestCase(3f)]
        [TestCase(0.2f)] // partly below the ground
        public void PutsACubeOnTheGround(float height)
        {
            var cube = this.Make(PrimitiveType.Cube, new Vector3(0, GROUND + height, 0));
            Snap(cube);
            Assert.AreEqual(GROUND + 0.5f, cube.position.y, 0.01f);
        }
        [Test]
        public void PutsACharacterControllerOnTheGround()
        {
            var character = new GameObject("Character").transform;
            character.SetParent(this._root.transform);
            character.position = new Vector3(0, GROUND + 3f, 0);
            character.gameObject.AddComponent<CharacterController>().height = 2f;
            Snap(character);
            Assert.AreEqual(GROUND + 1f, character.position.y, 0.01f);
        }
        [Test]
        public void PivotCanBeAboveTheCollider()
        {
            var parent = new GameObject("Parent").transform;
            parent.SetParent(this._root.transform);
            parent.position = new Vector3(0, GROUND + 6f, 0);
            var child = this.Make(PrimitiveType.Cube, new Vector3(0, GROUND + 4f, 0));
            child.SetParent(parent, true);
            Snap(parent);
            Assert.AreEqual(GROUND + 0.5f, child.position.y, 0.01f);
        }
        [Test]
        public void PutsTheLegsOfATableOnTheGround()
        {
            var table = new GameObject("Table").transform;
            table.SetParent(this._root.transform);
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
        public void StackedObjectsKeepTheirOrder()
        {
            var upper = this.Make(PrimitiveType.Cube, new Vector3(0, GROUND + 6f, 0));
            var lower = this.Make(PrimitiveType.Cube, new Vector3(0, GROUND + 3f, 0));
            Selection.objects = new Object[] { upper.gameObject, lower.gameObject };
            SnapToGround.Perform();
            Assert.AreEqual(GROUND + 0.5f, lower.position.y, 0.01f);
            Assert.AreEqual(GROUND + 1.5f, upper.position.y, 0.01f);
        }
        [Test]
        public void DoesNotMoveAnInactiveObject()
        {
            var cube = this.Make(PrimitiveType.Cube, new Vector3(0, GROUND + 3f, 0));
            cube.gameObject.SetActive(false);
            Snap(cube);
            Assert.AreEqual(GROUND + 3f, cube.position.y, 0.01f);
        }
        // Prefab Mode uses a preview scene, which has its own physics scene.
        [Test]
        public void UsesTheGroundOfItsOwnScene()
        {
            var preview = EditorSceneManager.NewPreviewScene();
            try
            {
                var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                SceneManager.MoveGameObjectToScene(ground, preview);
                SceneManager.MoveGameObjectToScene(cube, preview);
                // The ground of the open scene is between them.
                ground.transform.position = new Vector3(0, GROUND - 10.5f, 0);
                cube.transform.position = new Vector3(0, GROUND + 3f, 0);
                Snap(cube.transform);
                Assert.AreEqual(GROUND - 9.5f, cube.transform.position.y, 0.01f);
            }
            finally
            {
                Selection.objects = new Object[0];
                EditorSceneManager.ClosePreviewScene(preview);
            }
        }
        [Test]
        public void IgnoresATrigger()
        {
            var trigger = this.Make(PrimitiveType.Cube, new Vector3(0, GROUND + 2f, 0));
            trigger.GetComponent<Collider>().isTrigger = true;
            var cube = this.Make(PrimitiveType.Cube, new Vector3(0, GROUND + 5f, 0));
            Snap(cube);
            Assert.AreEqual(GROUND + 0.5f, cube.position.y, 0.01f);
        }
        [Test]
        public void PutsTheLowestCornerOfARotatedCubeOnTheGround()
        {
            var cube = this.Make(PrimitiveType.Cube, new Vector3(0, GROUND + 3f, 0));
            cube.rotation = Quaternion.Euler(0, 0, 30);
            Snap(cube);
            Assert.AreEqual(GROUND + 0.683f, cube.position.y, 0.01f);
        }
        // One mesh with the shape of a table. The point below its pivot is the underside of the top.
        [TestCase(true, 1f)]
        [TestCase(false, 1f)]
        [TestCase(true, 2f)]
        public void PutsTheLegsOfATableMeshOnTheGround(bool isReadable, float scale)
        {
            var table = this.Make(PrimitiveType.Cube, Vector3.zero);
            var part = table.GetComponent<MeshFilter>().sharedMesh;
            var leg = Matrix4x4.TRS(new Vector3(1.5f, -1f, 1.5f), Quaternion.identity, new Vector3(0.2f, 2f, 0.2f));
            var mesh = new Mesh();
            try
            {
                mesh.CombineMeshes(new[] {
                    new CombineInstance { mesh = part, transform = Matrix4x4.Scale(new Vector3(4, 0.2f, 4)) },
                    new CombineInstance { mesh = part, transform = leg },
                });
                UseMeshCollider(table, mesh);
                mesh.UploadMeshData(!isReadable);
                table.localScale = Vector3.one * scale;
                table.position = new Vector3(0, GROUND + 5f, 0);
                Snap(table);
                Assert.AreEqual(GROUND + 2f * scale, table.position.y, 0.01f);
            }
            finally
            {
                Object.DestroyImmediate(mesh);
            }
        }
        private static void UseMeshCollider(Transform t, Mesh mesh)
        {
            Object.DestroyImmediate(t.GetComponent<Collider>());
            t.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
        }
        // Returns the height of the surface at x = 0 and z = 0.
        private float MakeSlope(float angle)
        {
            var slope = this.Make(PrimitiveType.Cube, new Vector3(0, GROUND + 10f, 0));
            slope.localScale = new Vector3(20, 1, 20);
            slope.rotation = Quaternion.Euler(0, 0, angle);
            return GROUND + 10f + 0.5f / Mathf.Cos(angle * Mathf.Deg2Rad);
        }
        [TestCase(4f, 0.2f, false)]
        [TestCase(4f, 0.2f, true)]
        [TestCase(1f, 1f, false)]
        [TestCase(1f, 1f, true)]
        public void AnObjectThatIsAlignedWithASlopeLiesOnIt(float width, float height, bool isMesh)
        {
            const float angle = 20f;
            var surface = this.MakeSlope(angle);
            var plank = this.Make(PrimitiveType.Cube, new Vector3(0, GROUND + 15f, 0));
            if (isMesh)
            {
                UseMeshCollider(plank, plank.GetComponent<MeshFilter>().sharedMesh);
            }
            plank.localScale = new Vector3(width, height, 1);
            plank.rotation = Quaternion.Euler(0, 0, angle);
            Snap(plank);
            Assert.AreEqual(surface + height / 2f / Mathf.Cos(angle * Mathf.Deg2Rad), plank.position.y, 0.01f);
        }
        [TestCase(false)]
        [TestCase(true)]
        public void TheCenterOfAnUprightObjectTouchesASlope(bool isMesh)
        {
            var surface = this.MakeSlope(20f);
            var cube = this.Make(PrimitiveType.Cube, new Vector3(0, GROUND + 15f, 0));
            if (isMesh)
            {
                UseMeshCollider(cube, cube.GetComponent<MeshFilter>().sharedMesh);
            }
            Snap(cube);
            Assert.AreEqual(surface + 0.5f, cube.position.y, 0.01f);
        }
        [Test]
        public void IgnoresAMeshColliderWithoutAMesh()
        {
            var cube = this.Make(PrimitiveType.Cube, new Vector3(0, GROUND + 3f, 0));
            cube.gameObject.AddComponent<MeshCollider>().sharedMesh = null;
            Snap(cube);
            Assert.AreEqual(GROUND + 0.5f, cube.position.y, 0.01f);
        }
        // The bounds of the rotated mesh reach above the roof.
        [Test]
        public void ARotatedMeshStaysBelowALowRoof()
        {
            this.Make(PrimitiveType.Cube, new Vector3(0, GROUND + 3.65f, 0)).localScale = new Vector3(4, 0.1f, 4);
            var sphere = this.Make(PrimitiveType.Sphere, new Vector3(0, GROUND + 3f, 0));
            UseMeshCollider(sphere, sphere.GetComponent<MeshFilter>().sharedMesh);
            sphere.rotation = Quaternion.Euler(45, 0, 45);
            Snap(sphere);
            Assert.AreEqual(GROUND + 0.5f, sphere.position.y, 0.02f);
        }
        [Test]
        public void ACupStaysOnATableWithAHighPivot()
        {
            var table = this.Make(PrimitiveType.Cube, new Vector3(0, GROUND + 3f, 0));
            var pivot = new GameObject("Table").transform;
            pivot.SetParent(this._root.transform);
            pivot.position = new Vector3(0, GROUND + 9f, 0);
            table.SetParent(pivot, true);
            var cup = this.Make(PrimitiveType.Cube, new Vector3(0, GROUND + 6f, 0));
            Selection.objects = new Object[] { cup.gameObject, pivot.gameObject };
            SnapToGround.Perform();
            Assert.AreEqual(GROUND + 0.5f, table.position.y, 0.01f);
            Assert.AreEqual(GROUND + 1.5f, cup.position.y, 0.01f);
        }
        [Test]
        public void UsesTheSurfaceOfARotatedMesh()
        {
            var sphere = this.Make(PrimitiveType.Sphere, new Vector3(0, GROUND + 3f, 0));
            UseMeshCollider(sphere, sphere.GetComponent<MeshFilter>().sharedMesh);
            sphere.rotation = Quaternion.Euler(45, 0, 45);
            Snap(sphere);
            Assert.AreEqual(GROUND + 0.5f, sphere.position.y, 0.02f);
        }
    }
}
