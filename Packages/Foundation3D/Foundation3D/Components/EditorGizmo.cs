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
            if (s_pyramidMesh1 == null) {
                s_pyramidMesh1 = UnityEditor.AssetDatabase.LoadAssetAtPath<Mesh>("Packages/com.ramensea.foundation3d/Foundation3DEditor/Meshes/Pyramid.fbx");
            }
            return s_pyramidMesh1;
#else
            throw new NotSupportedException("The gizmo mesh exists only in the Editor.");
#endif
        }
        protected virtual void OnDrawGizmos()
        {
            if (this.onlyDrawWhenSelected == false)
            {
                this.DrawShape();
            }
        }

        protected virtual void OnDrawGizmosSelected()
        {
            if (this.onlyDrawWhenSelected)
            {
                this.DrawShape();
            }
        }

        protected virtual void DrawShape()
        {
            if (this.shape == EditorGizmoShape.None)
            {
                return;
            }
            Gizmos.color = this.color;
            switch (this.shape)
            {
                case EditorGizmoShape.Cube:
                {
                    Gizmos.DrawCube(this.transform.position, this.size);
                    break;
                }
                case EditorGizmoShape.WireCube:
                {
                    Gizmos.DrawWireCube(this.transform.position, this.size);
                    break;
                }
                case EditorGizmoShape.Sphere:
                {
                    Gizmos.DrawSphere(this.transform.position, this.size.x);
                    break;
                }
                case EditorGizmoShape.WireSphere:
                {
                    Gizmos.DrawWireSphere(this.transform.position, this.size.x);
                    break;
                }
                case EditorGizmoShape.Direction:
                {
                    Gizmos.DrawMesh(this.GetDirectionMesh(), this.transform.position, this.transform.rotation, this.size);
                    break;
                }
                case EditorGizmoShape.WireDirection:
                {
                    Gizmos.DrawWireMesh(this.GetDirectionMesh(), this.transform.position, this.transform.rotation, this.size);
                    break;
                }
            }
        }
    }
}
