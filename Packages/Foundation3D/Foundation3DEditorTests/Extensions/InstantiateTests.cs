using NUnit.Framework;
using RamenSea.Foundation3D.Extensions;
using UnityEditor;
using UnityEngine;

namespace RamenSea.Foundation3DEditorTests.Extensions {
    public class InstantiateTests {
        private const string PREFAB_PATH = "Assets/Foundation3DInstantiateTest.prefab";

        [Test]
        public void CopiesAnObjectThatIsNotAPrefab() {
            var original = new GameObject("Original");
            var copy = original.Instantiate();
            Assert.IsTrue(copy != null);
            Assert.AreNotSame(original, copy);
            Object.DestroyImmediate(copy);
            Object.DestroyImmediate(original);
        }
        [Test]
        public void KeepsTheLinkToAPrefabAsset() {
            var original = new GameObject("Original");
            GameObject instance = null;
            try {
                var prefab = PrefabUtility.SaveAsPrefabAsset(original, PREFAB_PATH);
                instance = prefab.Instantiate();
                Assert.AreSame(prefab, PrefabUtility.GetCorrespondingObjectFromSource(instance));
            } finally {
                Object.DestroyImmediate(instance);
                Object.DestroyImmediate(original);
                AssetDatabase.DeleteAsset(PREFAB_PATH);
            }
        }
    }
}
