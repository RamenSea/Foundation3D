using System;
using NUnit.Framework;
using RamenSea.Foundation.Contexts;
using RamenSea.Foundation3D.Services.Context;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RamenSea.Foundation3DEditorTests.Services
{
    public class SpawnerTests
    {
        private class EmptyContext : BaseContext { }

        private class OtherContext : BaseContext { }

        private class NeedsOtherContext : MonoBehaviour, IInject<OtherContext>
        {
            public void Inject(OtherContext context) { }
        }

        [Test]
        public void AFailedSpawnInEditModeLeavesNoObject()
        {
            var owner = new GameObject("Owner");
            try
            {
                var prefab = new GameObject("Prefab").AddComponent<NeedsOtherContext>();
                prefab.transform.SetParent(owner.transform);
                using var context = new EmptyContext();
                var spawner = new Spawner(context, owner.transform);

                Assert.Throws<InvalidOperationException>(() => spawner.Spawn(prefab));
                Assert.AreEqual(1, owner.GetComponentsInChildren<NeedsOtherContext>(true).Length);
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }
    }
}
