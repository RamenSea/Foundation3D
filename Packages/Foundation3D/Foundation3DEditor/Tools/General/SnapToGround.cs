using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEngine;

namespace RamenSea.Foundation3DEditor.Tools.General {
    public static class SnapToGround {
        public const string NAME = "Snap To Ground";
        public const string MENU_ITEM_ROUTE = Tools.TOOL_MENU_PATH_BASE + NAME + " %g";
        
        [MenuItem(MENU_ITEM_ROUTE)]
        public static void Perform() {
            RegisterUndo();

            Physics.SyncTransforms();
            // The lowest first, so that a stacked object lands on the new position of the one below it.
            foreach (Transform transform in Selection.transforms.OrderBy(Bottom)) {
                HandleMovingToGround(transform);
            }
        }
        private static void HandleMovingToGround(Transform transform) {
            // Edits and earlier moves do not reach the physics scene without this.
            Physics.SyncTransforms();
            var colliders = OwnColliders(transform);
            if (colliders.Count == 0) {
                return;
            }
            var bounds = colliders[0].bounds;
            foreach (var collider in colliders) {
                bounds.Encapsulate(collider.bounds);
            }

            // Start above the object, because it can be partly below the ground.
            var pivot = transform.position;
            var top = new Vector3(pivot.x, Mathf.Max(pivot.y, bounds.max.y), pivot.z);
            var ground = float.NegativeInfinity;
            foreach (var hit in RaycastAllDown(transform.gameObject.scene.GetPhysicsScene(), top)) {
                if (!hit.collider.transform.IsChildOf(transform)) {
                    ground = Mathf.Max(ground, hit.point.y);
                }
            }
            if (float.IsNegativeInfinity(ground)) {
                return;
            }
            var translation = new Vector3(0, ground - Bottom(transform), 0);
            transform.Translate(translation, Space.World);
            PrefabUtility.RecordPrefabInstancePropertyModifications(transform);
        }
        // Physics.RaycastAll uses only the main physics scene, but Prefab Mode has its own.
        private static IEnumerable<RaycastHit> RaycastAllDown(PhysicsScene scene, Vector3 origin) {
            var hits = new RaycastHit[64];
            int count;
            while ((count = scene.Raycast(origin, Vector3.down, hits, Mathf.Infinity, Physics.DefaultRaycastLayers,
                       QueryTriggerInteraction.Ignore)) == hits.Length) {
                hits = new RaycastHit[hits.Length * 2];
            }
            return hits.Take(count);
        }
        // The solid colliders, or the triggers of an object that has only triggers. An inactive collider has no bounds.
        private static List<Collider> OwnColliders(Transform transform) {
            var active = transform.GetComponentsInChildren<Collider>()
                .Where(collider => collider.enabled && collider.gameObject.activeInHierarchy).ToList();
            var solid = active.Where(collider => !collider.isTrigger).ToList();
            return solid.Count > 0 ? solid : active;
        }
        private static float Bottom(Transform transform) =>
            OwnColliders(transform).Select(Bottom).DefaultIfEmpty(transform.position.y).Min();
        private static float Bottom(Collider collider) {
            // The bounds of a rotated mesh are larger than the mesh.
            if (collider is not MeshCollider { sharedMesh: var mesh } || mesh == null || mesh.vertexCount == 0) {
                return collider.bounds.min.y;
            }
            using var data = MeshUtility.AcquireReadOnlyMeshData(mesh);
            using var vertices = new NativeArray<Vector3>(mesh.vertexCount, Allocator.Temp);
            data[0].GetVertices(vertices);
            return vertices.Min(vertex => collider.transform.TransformPoint(vertex).y);
        }

        private static void RegisterUndo() {
            Undo.RegisterCompleteObjectUndo(Selection.transforms as UnityEngine.Object[], NAME);
        }

    }
}