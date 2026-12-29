using NUnit.Framework;
using RamenSea.Foundation3D.Extensions;
using UnityEditor;
using UnityEngine;

namespace RamenSea.Foundation3DEditorTests.Extensions
{
    public class InstantiateTests
    {
        private const string PREFAB_PATH = "Assets/Foundation3DInstantiateTest.prefab";

        [Test]
        public void CopiesAnObjectThatIsNotAPrefab()
        {
            var original = new GameObject("Original");
            var copy = original.Instantiate();
            Assert.IsTrue(copy != null);
            Assert.AreNotSame(original, copy);
            Object.DestroyImmediate(copy);
            Object.DestroyImmediate(original);
        }
        [Test]
        public void CopiesOnlyTheChildOfAPrefabAsset()
        {
            var original = new GameObject("Root");
            new GameObject("Child").transform.SetParent(original.transform);
            GameObject copy = null;
            try
            {
                var prefab = PrefabUtility.SaveAsPrefabAsset(original, PREFAB_PATH);
                copy = prefab.transform.GetChild(0).gameObject.Instantiate();
                StringAssert.StartsWith("Child", copy.name);
                Assert.IsNull(copy.transform.parent);
                Object.DestroyImmediate(copy);
                copy = prefab.transform.GetChild(0).Instantiate().gameObject;
                StringAssert.StartsWith("Child", copy.name);
                Assert.IsNull(copy.transform.parent);
            }
            finally
            {
                if (copy != null)
                {
                    Object.DestroyImmediate(copy.transform.root.gameObject);
                }
                Object.DestroyImmediate(original);
                AssetDatabase.DeleteAsset(PREFAB_PATH);
            }
        }
        [Test]
        public void KeepsTheLinkToAPrefabAsset()
        {
            var original = new GameObject("Original");
            GameObject instance = null;
            try
            {
                var prefab = PrefabUtility.SaveAsPrefabAsset(original, PREFAB_PATH);
                instance = prefab.Instantiate();
                Assert.AreSame(prefab, PrefabUtility.GetCorrespondingObjectFromSource(instance));
                Object.DestroyImmediate(instance);
                instance = prefab.transform.Instantiate(original.transform).gameObject;
                Assert.AreSame(prefab, PrefabUtility.GetCorrespondingObjectFromSource(instance));
                Assert.AreSame(original.transform, instance.transform.parent);
            }
            finally
            {
                Object.DestroyImmediate(instance);
                Object.DestroyImmediate(original);
                AssetDatabase.DeleteAsset(PREFAB_PATH);
            }
        }
    }
}
