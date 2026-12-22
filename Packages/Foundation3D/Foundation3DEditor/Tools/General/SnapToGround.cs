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

            foreach (Transform transform in Selection.transforms) {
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
            foreach (var hit in Physics.RaycastAll(top, Vector3.down, Mathf.Infinity, Physics.DefaultRaycastLayers,
                         QueryTriggerInteraction.Ignore)) {
                if (!hit.collider.transform.IsChildOf(transform)) {
                    ground = Mathf.Max(ground, hit.point.y);
                }
            }
            if (float.IsNegativeInfinity(ground)) {
                return;
            }
            var translation = new Vector3(0, ground - Bottom(pivot, colliders, bounds), 0);
            transform.Translate(translation, Space.World);
            PrefabUtility.RecordPrefabInstancePropertyModifications(transform);
        }
        // The solid colliders, or the triggers of an object that has only triggers.
        private static List<Collider> OwnColliders(Transform transform) {
            var enabled = transform.GetComponentsInChildren<Collider>().Where(collider => collider.enabled).ToList();
            var solid = enabled.Where(collider => !collider.isTrigger).ToList();
            return solid.Count > 0 ? solid : enabled;
        }
        // The lowest point below the pivot. The bounds of a rotated mesh are too large, so they are only the fallback
        // for a pivot that has no collider above or below it.
        private static float Bottom(Vector3 pivot, List<Collider> colliders, Bounds bounds) {
            const float margin = 1f;
            var ray = new Ray(new Vector3(pivot.x, bounds.min.y - margin, pivot.z), Vector3.up);
            var bottom = float.PositiveInfinity;
            foreach (var collider in colliders) {
                if (collider.Raycast(ray, out var hit, bounds.size.y + margin * 2f)) {
                    bottom = Mathf.Min(bottom, hit.point.y);
                }
            }
            return float.IsPositiveInfinity(bottom) ? bounds.min.y : bottom;
        }
        
        private static void RegisterUndo() {
            Undo.RegisterCompleteObjectUndo(Selection.transforms as UnityEngine.Object[], NAME);
        }

    }
}