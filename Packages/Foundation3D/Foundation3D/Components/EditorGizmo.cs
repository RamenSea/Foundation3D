using System;
using UnityEngine;

namespace RamenSea.Foundation3D.Components
{
    [Serializable]
    public enum EditorGizmoShape
    {
        None,
        Cube,
        WireCube,
        Sphere,
        WireSphere,
        Direction,
        WireDirection,
    }
    public class EditorGizmo : MonoBehaviour
    {
        public EditorGizmoShape shape = EditorGizmoShape.Cube;

        public bool onlyDrawWhenSelected = false;

        public Vector3 size = new Vector3(0.2f, 0.2f, 0.2f);
        public Color color = new Color(1.0f, 0f, 0f, 0.3f);

#if UNITY_EDITOR
        private static Mesh s_pyramidMesh1;
#endif

        /// <summary>
        /// The mesh of Direction and WireDirection. Only for the Editor: it throws in a build.
        /// </summary>
        protected Mesh GetDirectionMesh()
        {
#if UNITY_EDITOR
            if (s_pyramidMesh1 == null)
            {
                s_pyramidMesh1 = UnityEditor.AssetDatabase.LoadAssetAtPath<Mesh>("Packages/com.ramensea.foundation3d/Foundation3DEditor/Meshes/Pyramid.fbx");
            }
            return s_pyramidMesh1;
#else
            throw new NotSupportedException("The gizmo mesh exists only in the Editor.");
#endif
        }
        protected virtual void OnDrawGizmos()
        {
            if (onlyDrawWhenSelected == false)
            {
                DrawShape();
            }
        }

        protected virtual void OnDrawGizmosSelected()
        {
            if (onlyDrawWhenSelected)
            {
                DrawShape();
            }
        }

        protected virtual void DrawShape()
        {
            if (shape == EditorGizmoShape.None)
            {
                return;
            }
            Gizmos.color = color;
            switch (shape)
            {
                case EditorGizmoShape.Cube:
                {
                    Gizmos.DrawCube(transform.position, size);
                    break;
                }
                case EditorGizmoShape.WireCube:
                {
                    Gizmos.DrawWireCube(transform.position, size);
                    break;
                }
                case EditorGizmoShape.Sphere:
                {
                    Gizmos.DrawSphere(transform.position, size.x);
                    break;
                }
                case EditorGizmoShape.WireSphere:
                {
                    Gizmos.DrawWireSphere(transform.position, size.x);
                    break;
                }
                case EditorGizmoShape.Direction:
                {
                    Gizmos.DrawMesh(GetDirectionMesh(), transform.position, transform.rotation, size);
                    break;
                }
                case EditorGizmoShape.WireDirection:
                {
                    Gizmos.DrawWireMesh(GetDirectionMesh(), transform.position, transform.rotation, size);
                    break;
                }
            }
        }
    }
}
