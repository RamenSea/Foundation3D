using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace RamenSea.Foundation3DEditor.Tools.General {
    public static class SnapToGround {
        public const string NAME = "Snap To Ground";
        public const string MENU_ITEM_ROUTE = Tools.TOOL_MENU_PATH_BASE + NAME + " %g";
        
        [MenuItem(MENU_ITEM_ROUTE)]
        public static void Perform() {
            RegisterUndo();

            // The lowest first, so that a stacked object lands on the new position of the one below it.
            foreach (Transform transform in Selection.transforms.OrderBy(t => t.position.y)) {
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
            var translation = new Vector3(0, ground - colliders.Min(collider => Bottom(pivot, collider)), 0);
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
        // The lowest point of the collider below the pivot, or else below its own center. The bounds of a rotated mesh
        // are too large, so they are only the fallback.
        private static float Bottom(Vector3 pivot, Collider collider) {
            const float margin = 1f;
            var bounds = collider.bounds;
            foreach (var column in new[] { pivot, bounds.center }) {
                var ray = new Ray(new Vector3(column.x, bounds.min.y - margin, column.z), Vector3.up);
                if (collider.Raycast(ray, out var hit, bounds.size.y + margin * 2f)) {
                    return hit.point.y;
                }
            }
            return bounds.min.y;
        }
        
        private static void RegisterUndo() {
            Undo.RegisterCompleteObjectUndo(Selection.transforms as UnityEngine.Object[], NAME);
        }

    }
}