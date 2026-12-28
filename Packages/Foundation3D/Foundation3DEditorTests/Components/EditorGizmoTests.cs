using NUnit.Framework;
using RamenSea.Foundation3D.Components;
using UnityEngine;

namespace RamenSea.Foundation3DEditorTests.Components
{
    public class EditorGizmoTests
    {
        private class Gizmo : EditorGizmo
        {
            public Mesh DirectionMesh => GetDirectionMesh();
        }

        [Test]
        public void FindsTheMeshOfADirection()
        {
            var gameObject = new GameObject("Gizmo");
            try
            {
                Assert.IsTrue(gameObject.AddComponent<Gizmo>().DirectionMesh != null);
            }
            finally
            {
                Object.DestroyImmediate(gameObject);
            }
        }
    }
}
