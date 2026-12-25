using System;
using System.Collections;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using RamenSea.Foundation.General;
using RamenSea.Foundation3D.Components.Recyclers;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Tests {
    // These tests use the addressable prefabs of this project.
    public class AddressableRecyclerTests {
        // It has an AddressableRecyclerObject on its root.
        private static AssetReference Good() => new("78899a696d2d446adacf539b38c142cb");
        // It has none.
        private static AssetReference NoComponent() => new("d78b2a640772040d0b8852471c157d06");

        public class CountingRecycler: AddressableRecyclerBehavior {
            public int hooks;
            protected override void OnRecycle(AddressableRecyclerObject t) => this.hooks++;
        }

        private GameObject root;
        private CountingRecycler recycler;

        [SetUp]
        public void SetUp() {
            this.root = new GameObject("Root");
            this.recycler = new GameObject("Recycler").AddComponent<CountingRecycler>();
            this.recycler.SetParent<AddressableRecyclerObject>(Good(), this.root.transform);
        }
        // Without it, each early load gets its own operation, and the watch handles of these tests prove nothing.
        [UnitySetUp]
        public IEnumerator InitializeAddressables() {
            yield return Addressables.InitializeAsync();
        }
        [UnityTearDown]
        public IEnumerator TearDown() {
            if (this.recycler != null) {
                Object.Destroy(this.recycler.gameObject);
            }
            Object.Destroy(this.root);
            yield return null;
        }
        private int Children() => this.root.transform.childCount;

        private static async UniTask AssertCanceled(UniTask<AddressableRecyclerObject> task) {
            try {
                await task;
            } catch (OperationCanceledException) {
                return;
            }
            Assert.Fail("The task was not canceled");
        }

        [UnityTest]
        public IEnumerator ReusesObjectsAndIgnoresADoubleRecycle() => UniTask.ToCoroutine(async () => {
            var (a, b) = await UniTask.WhenAll(this.recycler.Get<AddressableRecyclerObject>(Good()),
                this.recycler.Get<AddressableRecyclerObject>(Good()));
            Assert.AreNotSame(a, b);
            a.Recycle();
            a.Recycle();
            Assert.AreEqual(1, this.recycler.hooks);
            Assert.AreSame(a, await this.recycler.Get<AddressableRecyclerObject>(Good()));
            Assert.AreNotSame(a, await this.recycler.Get<AddressableRecyclerObject>(Good()));
        });
        [UnityTest]
        public IEnumerator DestroyDuringALoadCancelsGet() => UniTask.ToCoroutine(async () => {
            var get = this.recycler.Get<AddressableRecyclerObject>(Good());
            Object.DestroyImmediate(this.recycler.gameObject);
            await AssertCanceled(get);
            await AssertCanceled(this.recycler.Get<AddressableRecyclerObject>(Good()));
            await UniTask.DelayFrame(5);
            Assert.AreEqual(0, this.Children());
        });
        // Unity does not call OnDestroy on it.
        private CountingRecycler NeverActiveRecycler() {
            var inactive = new GameObject("Inactive");
            inactive.SetActive(false);
            var neverActive = inactive.AddComponent<CountingRecycler>();
            neverActive.SetParent<AddressableRecyclerObject>(Good(), this.root.transform);
            return neverActive;
        }
        [UnityTest]
        public IEnumerator DestroyOfARecyclerThatWasNeverActiveCancelsGetAndUnloadsTheAsset() => UniTask.ToCoroutine(async () => {
            var neverActive = this.NeverActiveRecycler();
            var first = neverActive.Get<AddressableRecyclerObject>(Good());
            var second = neverActive.Get<AddressableRecyclerObject>(Good());
            var preload = neverActive.Preload<AddressableRecyclerObject>(Good()).ContinueWith(() => (AddressableRecyclerObject) null);
            Assert.AreEqual(UniTaskStatus.Pending, first.Status);
            Object.DestroyImmediate(neverActive.gameObject);
            var watch = Addressables.LoadAssetAsync<GameObject>(Good());
            await AssertCanceled(first);
            await AssertCanceled(second);
            await AssertCanceled(preload);
            await AssertCanceled(neverActive.Get<AddressableRecyclerObject>(Good()));
            Assert.AreEqual(0, this.Children());

            // Nothing else holds the asset, so this release unloads it.
            await watch.Task;
            Addressables.Release(watch);
            await UniTask.DelayFrame(2);
            Assert.IsFalse(watch.IsValid());
        });
        [UnityTest]
        public IEnumerator DestroyOfARecyclerThatWasNeverActiveCancelsALoadThatFails() => UniTask.ToCoroutine(async () => {
            var neverActive = this.NeverActiveRecycler();
            var watch = Addressables.LoadAssetAsync<GameObject>(NoComponent());
            // It waits for the load before Get does, so the recycler is gone just before its load ends.
            async UniTask DestroyWhenLoaded() {
                await watch.Task;
                Object.DestroyImmediate(neverActive.gameObject);
            }
            var destroy = DestroyWhenLoaded();
            var get = neverActive.Get<AddressableRecyclerObject>(NoComponent());
            await destroy;
            await AssertCanceled(get);
            Addressables.Release(watch);
        });
        [UnityTest]
        public IEnumerator DestroyOfARecyclerThatWasNeverActiveUnloadsAPreloadedAsset() => UniTask.ToCoroutine(async () => {
            var neverActive = this.NeverActiveRecycler();
            await neverActive.Preload<AddressableRecyclerObject>(Good());
            var watch = Addressables.LoadAssetAsync<GameObject>(Good());
            await watch.Task;
            Object.Destroy(neverActive.gameObject);
            await UniTask.DelayFrame(2);

            Assert.IsTrue(watch.IsValid());
            Addressables.Release(watch);
            await UniTask.DelayFrame(2);
            Assert.IsFalse(watch.IsValid(), "The recycler still holds the asset");
        });
        [UnityTest]
        public IEnumerator DestroyOfAnObjectThatWasNeverActiveUnloadsTheAsset() => UniTask.ToCoroutine(async () => {
            this.root.SetActive(false);
            var used = await this.recycler.Get<AddressableRecyclerObject>(Good());
            Assert.IsFalse(used.gameObject.activeInHierarchy);
            var watch = Addressables.LoadAssetAsync<GameObject>(Good());
            await watch.Task;
            Object.Destroy(this.recycler.gameObject);
            Object.Destroy(used.gameObject);
            await UniTask.DelayFrame(2);

            Addressables.Release(watch);
            await UniTask.DelayFrame(2);
            Assert.IsFalse(watch.IsValid(), "The object still holds the asset");
        });
        [UnityTest]
        public IEnumerator DestroyOfAnObjectThatBecameActiveReleasesTheAssetOnce() => UniTask.ToCoroutine(async () => {
            this.root.SetActive(false);
            var used = await this.recycler.Get<AddressableRecyclerObject>(Good());
            this.root.SetActive(true);
            var watch = Addressables.LoadAssetAsync<GameObject>(Good());
            await watch.Task;
            Object.Destroy(this.recycler.gameObject);
            Object.Destroy(used.gameObject);
            await UniTask.DelayFrame(2);

            Assert.IsTrue(watch.IsValid(), "The object released the asset twice");
            Addressables.Release(watch);
            await UniTask.DelayFrame(2);
            Assert.IsFalse(watch.IsValid(), "The object still holds the asset");
        });
        [UnityTest]
        public IEnumerator RecycleDestroysTheObjectOfADestroyedRecyclerThatWasNeverActive() => UniTask.ToCoroutine(async () => {
            var neverActive = this.NeverActiveRecycler();
            var used = await neverActive.Get<AddressableRecyclerObject>(Good());
            Object.DestroyImmediate(neverActive.gameObject);
            Assert.IsTrue(used != null);
            used.Recycle();
            Assert.AreEqual(0, neverActive.hooks);
            await UniTask.DelayFrame(2);
            Assert.IsTrue(used == null);
        });
        [UnityTest]
        public IEnumerator TokenCancelsOneGetOnly() => UniTask.ToCoroutine(async () => {
            using var source = new CancellationTokenSource();
            var canceled = this.recycler.Get<AddressableRecyclerObject>(Good(), source.Token);
            var other = this.recycler.Get<AddressableRecyclerObject>(Good());
            source.Cancel();
            await AssertCanceled(canceled);
            Assert.IsTrue(await other != null);
            Assert.AreEqual(1, this.Children());
        });
        [UnityTest]
        public IEnumerator TokenCancelsAGetWithALoadThatFails() => UniTask.ToCoroutine(async () => {
            using var source = new CancellationTokenSource();
            var canceled = this.recycler.Get<AddressableRecyclerObject>(NoComponent(), source.Token);
            source.Cancel();
            await AssertCanceled(canceled);
        });
        [UnityTest]
        public IEnumerator FailedLoadThrowsForEachCallerAndTriesAgain() => UniTask.ToCoroutine(async () => {
            for (var i = 0; i < 2; i++) {
                try {
                    await this.recycler.Get<AddressableRecyclerObject>(NoComponent());
                    Assert.Fail("Get did not throw");
                } catch (BaseFoundationException e) {
                    StringAssert.Contains("has no AddressableRecyclerObject", e.Message);
                }
            }
        });
        [UnityTest]
        public IEnumerator ReleaseKeepsTheAssetOfObjectsInUse() => UniTask.ToCoroutine(async () => {
            var pool = new AddressableRecycler<AddressableRecyclerObject>(Good(), this.root.transform);
            var used = await pool.Get();
            var pooled = await pool.Get();
            pool.Recycle(pooled);
            var watch = Addressables.LoadAssetAsync<GameObject>(Good());
            await watch.Task;
            pool.Release();
            pool.Release();
            await UniTask.DelayFrame(2);
            Assert.IsTrue(pooled == null);
            Assert.IsTrue(used != null);

            // Only the object in use holds the asset now, so its end unloads it.
            Addressables.Release(watch);
            Assert.IsTrue(watch.IsValid());
            Object.Destroy(used.gameObject);
            await UniTask.DelayFrame(2);
            Assert.IsFalse(watch.IsValid());

            Assert.IsTrue(await pool.Get() != null);
            pool.Release();
        });
        [UnityTest]
        public IEnumerator DestroyedRecyclerKeepsObjectsInUse() => UniTask.ToCoroutine(async () => {
            var used = await this.recycler.Get<AddressableRecyclerObject>(Good());
            Object.Destroy(this.recycler.gameObject);
            await UniTask.DelayFrame(2);
            Assert.IsTrue(used != null);
            used.Recycle();
            await UniTask.DelayFrame(2);
            Assert.IsTrue(used == null);
        });
    }
}
