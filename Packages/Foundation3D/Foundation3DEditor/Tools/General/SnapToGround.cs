using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEngine;

namespace RamenSea.Foundation3DEditor.Tools.General
{
    public static class SnapToGround
    {
        public const string NAME = "Snap To Ground";
        public const string MENU_ITEM_ROUTE = Tools.TOOL_MENU_PATH_BASE + NAME + " %g";

        [MenuItem(MENU_ITEM_ROUTE)]
        public static void Perform()
        {
            RegisterUndo();

            Physics.SyncTransforms();
            var objects = Selection.transforms.Select(transform => (transform, points: PointsOf(transform)))
                .Where(item => item.points.Count > 0)
                .Select(item => (item.transform, bottom: BottomOf(item.points), top: item.points.Max(p => p.y)));
            // The lowest first, so that a stacked object lands on the new position of the one below it.
            foreach (var (transform, bottom, top) in objects.OrderBy(item => item.bottom.y))
            {
                HandleMovingToGround(transform, bottom, top);
            }
        }
        // Puts the bottom on the highest surface below the top of the object.
        private static void HandleMovingToGround(Transform transform, Vector3 bottom, float top)
        {
            var ground = float.NegativeInfinity;
            var origin = new Vector3(bottom.x, top, bottom.z);
            foreach (var hit in RaycastAllDown(transform.gameObject.scene.GetPhysicsScene(), origin))
            {
                if (!hit.collider.transform.IsChildOf(transform))
                {
                    ground = Mathf.Max(ground, hit.point.y);
                }
            }
            if (float.IsNegativeInfinity(ground))
            {
                return;
            }
            transform.Translate(new Vector3(0, ground - bottom.y, 0), Space.World);
            Physics.SyncTransforms();
            PrefabUtility.RecordPrefabInstancePropertyModifications(transform);
        }
        // Physics.RaycastAll uses only the main physics scene, but Prefab Mode has its own.
        private static IEnumerable<RaycastHit> RaycastAllDown(PhysicsScene scene, Vector3 origin)
        {
            var hits = new RaycastHit[64];
            int count;
            while ((count = scene.Raycast(origin, Vector3.down, hits, Mathf.Infinity, Physics.DefaultRaycastLayers,
                       QueryTriggerInteraction.Ignore)) == hits.Length)
            {
                hits = new RaycastHit[hits.Length * 2];
            }
            return hits.Take(count);
        }
        // The solid colliders, or the triggers of an object that has only triggers. Leaves out colliders with no shape.
        private static List<Collider> OwnColliders(Transform transform)
        {
            var active = transform.GetComponentsInChildren<Collider>()
                .Where(collider => collider.enabled && collider.gameObject.activeInHierarchy && !IsEmptyMesh(collider))
                .ToList();
            var solid = active.Where(collider => !collider.isTrigger).ToList();
            return solid.Count > 0 ? solid : active;
        }
        private static bool IsEmptyMesh(Collider collider) =>
            collider is MeshCollider { sharedMesh: var mesh } && (mesh == null || mesh.vertexCount == 0);

        // The center of the lowest points: the middle of a flat underside, or of the feet of a table.
        private static Vector3 BottomOf(List<Vector3> points)
        {
            const float tolerance = 0.001f;
            var lowest = points.Min(point => point.y);
            var feet = points.Where(point => point.y <= lowest + tolerance).ToList();
            var bounds = new Bounds(feet[0], Vector3.zero);
            foreach (var foot in feet)
            {
                bounds.Encapsulate(foot);
            }
            return new Vector3(bounds.center.x, lowest, bounds.center.z);
        }
        private static List<Vector3> PointsOf(Transform transform) =>
            OwnColliders(transform).SelectMany(PointsOf).ToList();
        // Points on the collider, with its lowest and its highest point.
        private static Vector3[] PointsOf(Collider collider)
        {
            var bounds = collider.bounds;
            switch (collider)
            {
                case MeshCollider { sharedMesh: var mesh }:
                    using (var data = MeshUtility.AcquireReadOnlyMeshData(mesh))
                    using (var vertices = new NativeArray<Vector3>(mesh.vertexCount, Allocator.Temp))
                    {
                        data[0].GetVertices(vertices);
                        return vertices.Select(collider.transform.TransformPoint).ToArray();
                    }
                case BoxCollider or SphereCollider or CapsuleCollider:
                    var far = Vector3.up * (bounds.size.magnitude * 1000f);
                    var farBelow = bounds.center - far;
                    var farAbove = bounds.center + far;
                    return new[] { collider.ClosestPoint(farBelow), collider.ClosestPoint(farAbove) };
                default:
                    var half = Vector3.up * bounds.extents.y;
                    return new[] { bounds.center - half, bounds.center + half };
            }
        }

        private static void RegisterUndo()
        {
            Undo.RegisterCompleteObjectUndo(Selection.transforms as UnityEngine.Object[], NAME);
        }

    }
}
