using System;
using System.Collections;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using RamenSea.Foundation.Contexts;
using RamenSea.Foundation.General;
using RamenSea.Foundation3D.Components.Recyclers;
using RamenSea.Foundation3D.Services.Context;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Tests
{
    // These tests use the addressable prefabs of this project.
    public class AddressableRecyclerTests
    {
        // It has an AddressableRecyclerObject on its root.
        private static AssetReference Good() => new("78899a696d2d446adacf539b38c142cb");
        // It has none.
        private static AssetReference NoComponent() => new("d78b2a640772040d0b8852471c157d06");
        // It has a HookObject.
        private static AssetReference Hooks() => new("5e3c1f0a9b7d4c62a8f4d1e6b2093c75");

        public class CountingRecycler : AddressableRecyclerBehavior
        {
            public int hooks;
            public Action<AddressableRecyclerObject> onRecycle;
            protected override void OnRecycle(AddressableRecyclerObject t)
            {
                hooks++;
                onRecycle?.Invoke(t);
            }
        }
        // No prefab has it.
        public class Missing : MonoBehaviour { }
        public class SpawnerContext : BaseContext { }
        public class Owner : MonoBehaviour
        {
            public Action onDestroy;
            private void OnDestroy() => onDestroy();
        }

        private GameObject _root;
        private CountingRecycler _recycler;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Root");
            _recycler = new GameObject("Recycler").AddComponent<CountingRecycler>();
            foreach (var key in new[] { Good(), NoComponent(), Hooks() })
            {
                _recycler.SetParent<AddressableRecyclerObject>(key, _root.transform);
            }
        }
        // Without it, each early load gets its own operation, and the watch handles of these tests prove nothing.
        [UnitySetUp]
        public IEnumerator InitializeAddressables()
        {
            yield return Addressables.InitializeAsync();
        }
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_recycler != null)
            {
                Object.Destroy(_recycler.gameObject);
            }
            Object.Destroy(_root);
            yield return null;
        }
        private int Children() => _root.transform.childCount;

        private static async UniTask AssertCanceled(UniTask<AddressableRecyclerObject> task)
        {
            try
            {
                await task;
            }
            catch (OperationCanceledException)
            {
                return;
            }
            Assert.Fail("The task was not canceled");
        }

        [UnityTest]
        public IEnumerator ReusesObjectsAndIgnoresADoubleRecycle() => UniTask.ToCoroutine(async () =>
        {
            var (a, b) = await UniTask.WhenAll(_recycler.Get<AddressableRecyclerObject>(Good()),
                _recycler.Get<AddressableRecyclerObject>(Good()));
            Assert.AreNotSame(a, b);
            a.Recycle();
            a.Recycle();
            Assert.AreEqual(1, _recycler.hooks);
            Assert.AreSame(a, await _recycler.Get<AddressableRecyclerObject>(Good()));
            Assert.AreNotSame(a, await _recycler.Get<AddressableRecyclerObject>(Good()));
        });
        [UnityTest]
        public IEnumerator DestroyDuringALoadCancelsGet() => UniTask.ToCoroutine(async () =>
        {
            var get = _recycler.Get<AddressableRecyclerObject>(Good());
            Object.DestroyImmediate(_recycler.gameObject);
            await AssertCanceled(get);
            await AssertCanceled(_recycler.Get<AddressableRecyclerObject>(Good()));
            await UniTask.DelayFrame(5);
            Assert.AreEqual(0, Children());
        });
        // Unity does not call OnDestroy on it.
        private CountingRecycler NeverActiveRecycler()
        {
            var inactive = new GameObject("Inactive");
            inactive.SetActive(false);
            var neverActive = inactive.AddComponent<CountingRecycler>();
            neverActive.SetParent<AddressableRecyclerObject>(Good(), _root.transform);
            return neverActive;
        }
        [UnityTest]
        public IEnumerator DestroyOfARecyclerThatWasNeverActiveCancelsGetAndUnloadsTheAsset() => UniTask.ToCoroutine(async () =>
        {
            var neverActive = NeverActiveRecycler();
            var first = neverActive.Get<AddressableRecyclerObject>(Good());
            var second = neverActive.Get<AddressableRecyclerObject>(Good());
            var preload = neverActive.Preload<AddressableRecyclerObject>(Good()).ContinueWith(() => (AddressableRecyclerObject)null);
            Assert.AreEqual(UniTaskStatus.Pending, first.Status);
            Object.DestroyImmediate(neverActive.gameObject);
            var watch = Addressables.LoadAssetAsync<GameObject>(Good());
            await AssertCanceled(first);
            await AssertCanceled(second);
            await AssertCanceled(preload);
            await AssertCanceled(neverActive.Get<AddressableRecyclerObject>(Good()));
            Assert.AreEqual(0, Children());

            // Nothing else holds the asset, so this release unloads it.
            await watch.Task;
            Addressables.Release(watch);
            await UniTask.DelayFrame(2);
            Assert.IsFalse(watch.IsValid());
        });
        [UnityTest]
        public IEnumerator DestroyOfARecyclerThatWasNeverActiveCancelsALoadThatEnds() => UniTask.ToCoroutine(async () =>
        {
            var neverActive = NeverActiveRecycler();
            var watch = Addressables.LoadAssetAsync<GameObject>(NoComponent());
            // It waits for the load before Get does, so the recycler is gone just before its load ends.
            async UniTask DestroyWhenLoaded()
            {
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
        public IEnumerator DestroyOfARecyclerThatWasNeverActiveUnloadsAPreloadedAsset() => UniTask.ToCoroutine(async () =>
        {
            var neverActive = NeverActiveRecycler();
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
        public IEnumerator DestroyOfAnObjectThatWasNeverActiveUnloadsTheAsset() => UniTask.ToCoroutine(async () =>
        {
            _root.SetActive(false);
            var used = await _recycler.Get<AddressableRecyclerObject>(Good());
            Assert.IsFalse(used.gameObject.activeInHierarchy);
            var watch = Addressables.LoadAssetAsync<GameObject>(Good());
            await watch.Task;
            Object.Destroy(_recycler.gameObject);
            Object.Destroy(used.gameObject);
            await UniTask.DelayFrame(2);

            Addressables.Release(watch);
            await UniTask.DelayFrame(2);
            Assert.IsFalse(watch.IsValid(), "The object still holds the asset");
        });
        [UnityTest]
        public IEnumerator DestroyOfAnObjectThatBecameActiveReleasesTheAssetOnce() => UniTask.ToCoroutine(async () =>
        {
            _root.SetActive(false);
            var used = await _recycler.Get<AddressableRecyclerObject>(Good());
            _root.SetActive(true);
            var watch = Addressables.LoadAssetAsync<GameObject>(Good());
            await watch.Task;
            Object.Destroy(_recycler.gameObject);
            Object.Destroy(used.gameObject);
            await UniTask.DelayFrame(2);

            Assert.IsTrue(watch.IsValid(), "The object released the asset twice");
            Addressables.Release(watch);
            await UniTask.DelayFrame(2);
            Assert.IsFalse(watch.IsValid(), "The object still holds the asset");
        });
        [UnityTest]
        public IEnumerator RecycleDestroysTheObjectOfADestroyedRecyclerThatWasNeverActive() => UniTask.ToCoroutine(async () =>
        {
            var neverActive = NeverActiveRecycler();
            var used = await neverActive.Get<AddressableRecyclerObject>(Good());
            Object.DestroyImmediate(neverActive.gameObject);
            Assert.IsTrue(used != null);
            used.Recycle();
            Assert.AreEqual(0, neverActive.hooks);
            await UniTask.DelayFrame(2);
            Assert.IsTrue(used == null);
        });
        [UnityTest]
        public IEnumerator TokenCancelsOneGetOnly() => UniTask.ToCoroutine(async () =>
        {
            using var source = new CancellationTokenSource();
            var canceled = _recycler.Get<AddressableRecyclerObject>(Good(), source.Token);
            var other = _recycler.Get<AddressableRecyclerObject>(Good());
            source.Cancel();
            Assert.AreEqual(UniTaskStatus.Canceled, canceled.Status);
            Assert.AreEqual(UniTaskStatus.Pending, other.Status);
            await AssertCanceled(canceled);
            Assert.IsTrue(await other != null);
            Assert.AreEqual(1, Children());
        });
        [UnityTest]
        public IEnumerator TokenCancelsAGetWithALoadThatFails() => UniTask.ToCoroutine(async () =>
        {
            using var source = new CancellationTokenSource();
            var pool = new AddressableRecycler<AddressableRecyclerObject>(NoComponent());
            var canceled = pool.Get(source.Token);
            source.Cancel();
            await AssertCanceled(canceled);
            pool.Release();
        });
        private static async UniTask<int> ThreadAfterCancel(UniTask<AddressableRecyclerObject> canceled)
        {
            await AssertCanceled(canceled);
            return Thread.CurrentThread.ManagedThreadId;
        }
        [UnityTest]
        public IEnumerator ACancelOnADifferentThreadContinuesOnTheMainThread() => UniTask.ToCoroutine(async () =>
        {
            using var source = new CancellationTokenSource();
            var main = Thread.CurrentThread.ManagedThreadId;
            var canceled = _recycler.Get<AddressableRecyclerObject>(Good(), source.Token);
            var thread = ThreadAfterCancel(canceled);
            Task.Run(source.Cancel).Wait();
            Assert.AreEqual(main, await thread);
        });
        [Test]
        public void RecycleOfAnObjectWithoutARecyclerThrows()
        {
            var placed = new GameObject("Placed").AddComponent<AddressableRecyclerObject>();
            placed.transform.SetParent(_root.transform, false);
            var error = Assert.Throws<BaseFoundationException>(() => _recycler.Recycle(placed));
            StringAssert.Contains("Placed has no recycler", error.Message);
        }
        [UnityTest]
        public IEnumerator AWrongTypeDoesNotBreakTheKey() => UniTask.ToCoroutine(async () =>
        {
            var go = new GameObject("New");
            go.transform.SetParent(_root.transform, false);
            var unused = go.AddComponent<CountingRecycler>();
            unused.SetParent<Missing>(Hooks(), go.transform);
            await unused.Preload<Missing>(Hooks());
            try
            {
                await unused.Get<Missing>(Hooks());
                Assert.Fail("Get did not throw");
            }
            catch (BaseFoundationException e)
            {
                StringAssert.Contains("has no Missing", e.Message);
            }
            Assert.IsTrue(await unused.Get<HookObject>(Hooks()) != null);
            Assert.AreEqual(1, go.transform.childCount, "The object of the failed Get is not in the pool");
        });
        [UnityTest]
        public IEnumerator GetAndRecycleRunTheHooksOfTheObject() => UniTask.ToCoroutine(async () =>
        {
            var item = await _recycler.Get<HookObject>(Hooks());
            Assert.AreEqual(1, item.gets);
            Assert.AreEqual(0, item.recycles);
            item.Recycle();
            Assert.AreEqual(1, item.gets);
            Assert.AreEqual(1, item.recycles);
        });
        [UnityTest]
        public IEnumerator RecycleInOnGetDoesNothing() => UniTask.ToCoroutine(async () =>
        {
            var item = await _recycler.Get<HookObject>(Hooks());
            item.Recycle();
            item.onGet = item.Recycle;
            Assert.AreSame(item, await _recycler.Get<HookObject>(Hooks()));
            Assert.IsTrue(item.gameObject.activeSelf);
            Assert.AreNotSame(item, await _recycler.Get<HookObject>(Hooks()));
        });
        [UnityTest]
        public IEnumerator ReusesAnObjectWithoutAnAddressableRecyclerObject() => UniTask.ToCoroutine(async () =>
        {
            var component = await _recycler.Get<MonoBehaviour>(NoComponent());
            Assert.IsNotInstanceOf<AddressableRecyclerObject>(component);
            _recycler.Recycle(component);
            Assert.IsFalse(component.gameObject.activeSelf);
            Assert.AreSame(component, await _recycler.Get<MonoBehaviour>(NoComponent()));
        });
        [UnityTest]
        public IEnumerator RecycleInTheHookDoesNothing() => UniTask.ToCoroutine(async () =>
        {
            _recycler.onRecycle = t => t.Recycle();
            var item = await _recycler.Get<AddressableRecyclerObject>(Good());
            item.Recycle();
            Assert.AreEqual(1, _recycler.hooks);
            Assert.IsFalse(item.gameObject.activeSelf);
            Assert.AreSame(item, await _recycler.Get<AddressableRecyclerObject>(Good()));
            Assert.AreNotSame(item, await _recycler.Get<AddressableRecyclerObject>(Good()));
        });
        [UnityTest]
        public IEnumerator RecycleOfAnObjectOfADifferentRecyclerThrows() => UniTask.ToCoroutine(async () =>
        {
            var item = await _recycler.Get<AddressableRecyclerObject>(Good());
            var other = new GameObject("Other").AddComponent<CountingRecycler>();
            Assert.Throws<BaseFoundationException>(() => other.Recycle(item));
            Object.Destroy(other.gameObject);
            Assert.IsTrue(item.gameObject.activeSelf);
            item.Recycle();
            Assert.AreSame(item, await _recycler.Get<AddressableRecyclerObject>(Good()));
        });
        [UnityTest]
        public IEnumerator SpawnerMakesTheObjects() => UniTask.ToCoroutine(async () =>
        {
            using var context = new SpawnerContext();
            // Spawn throws after the owner is destroyed, so an error proves that the recycler uses the spawner.
            var owner = new GameObject("Owner");
            var spawner = new Spawner(context, owner.transform);
            Object.DestroyImmediate(owner);
            await _recycler.Get<AddressableRecyclerObject>(Good());
            _recycler.spawner = spawner;
            var early = _recycler.gameObject.AddComponent<CountingRecycler>();
            early.spawner = spawner;
            foreach (var user in new[] { _recycler, early })
            {
                var isUsed = false;
                try
                {
                    await user.Get<AddressableRecyclerObject>(Good());
                }
                catch (InvalidOperationException)
                {
                    isUsed = true;
                }
                Assert.IsTrue(isUsed);
            }
        });
        [UnityTest]
        public IEnumerator RecycleInTheOnDestroyOfTheOwnerDestroysTheObject() => UniTask.ToCoroutine(async () =>
        {
            var used = await _recycler.Get<AddressableRecyclerObject>(Good());
            _recycler.gameObject.AddComponent<Owner>().onDestroy = () => used.Recycle();
            Object.Destroy(_recycler.gameObject);
            await UniTask.DelayFrame(3);
            Assert.IsTrue(used == null);
        });
        [UnityTest]
        public IEnumerator FailedLoadThrowsForEachCallerAndTriesAgain() => UniTask.ToCoroutine(async () =>
        {
            var pool = new AddressableRecycler<AddressableRecyclerObject>(NoComponent());
            var errors = new BaseFoundationException[2];
            for (var i = 0; i < errors.Length; i++)
            {
                try
                {
                    await pool.Get();
                }
                catch (BaseFoundationException e)
                {
                    errors[i] = e;
                }
                StringAssert.Contains("has no AddressableRecyclerObject", errors[i]?.Message);
            }
            Assert.AreNotSame(errors[0], errors[1]);

            var watch = Addressables.LoadAssetAsync<GameObject>(NoComponent());
            await watch.Task;
            Addressables.Release(watch);
            await UniTask.DelayFrame(2);
            Assert.IsFalse(watch.IsValid(), "The failed load still holds the asset");
        });
        [UnityTest]
        public IEnumerator ReleaseKeepsTheAssetOfObjectsInUse() => UniTask.ToCoroutine(async () =>
        {
            var pool = new AddressableRecycler<AddressableRecyclerObject>(Good(), _root.transform);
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
        public IEnumerator DestroyedRecyclerKeepsObjectsInUse() => UniTask.ToCoroutine(async () =>
        {
            var used = await _recycler.Get<AddressableRecyclerObject>(Good());
            Object.Destroy(_recycler.gameObject);
            await UniTask.DelayFrame(2);
            Assert.IsTrue(used != null);
            used.Recycle();
            await UniTask.DelayFrame(2);
            Assert.IsTrue(used == null);
        });
    }
}
