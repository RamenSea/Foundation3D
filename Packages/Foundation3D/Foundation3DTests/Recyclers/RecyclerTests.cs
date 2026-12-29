using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using RamenSea.Foundation.Contexts;
using RamenSea.Foundation.General;
using RamenSea.Foundation3D.Components.Recyclers;
using RamenSea.Foundation3D.Services.Context;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace RamenSea.Foundation3DTests.Recyclers
{
    public class RecyclerTests
    {
        public class Item : RecyclableObject
        {
            public bool recycleOnDisable;
            [NonSerialized] public int enables;
            public Action onEnable;
            public Action onDisable;
            private void OnEnable()
            {
                this.enables++;
                this.onEnable?.Invoke();
            }
            private void OnDisable()
            {
                if (this.recycleOnDisable)
                {
                    this.Recycle();
                }
                this.onDisable?.Invoke();
            }
        }
        public class AwakeItem : RecyclableObject
        {
            public static Action<AwakeItem> onAwake;
            private void Awake() => onAwake?.Invoke(this);
        }
        public class AwakeItemRecycler : RecyclerBehavior<AwakeItem>
        {
            public void SetUp(AwakeItem prefab) => this.prefab = prefab;
            public void ClearPool() => this.prefabRecycler.Clear();
        }
        public class ItemRecycler : RecyclerBehavior<Item>
        {
            public int hooks;
            public Action<Item> onRecycle;
            public void SetUp(Item prefab, Transform parent)
            {
                this.prefab = prefab;
                this.parentingTransform = parent;
            }
            public void ClearPool() => this.prefabRecycler.Clear();
            protected override void OnRecycle(Item t)
            {
                this.hooks++;
                this.onRecycle?.Invoke(t);
            }
        }
        public class KeyedItem : MonoBehaviour, IKeyedRecyclableObject<int>
        {
            public int key;
            public int recyclerKey => this.key;
            public IKeyedRecycler<int> recycler { get; set; }
        }
        public class KeyedItemRecycler : KeyedRecyclerBehavior<int, KeyedItem>
        {
            public int hooks;
            public Action<KeyedItem> onRecycle;
            public void SetUp(params KeyedItem[] prefabs) => this.prefabs = prefabs;
            public void SetParent(Transform parent) => this.parentTransform = parent;
            protected override void OnRecycle(KeyedItem t)
            {
                this.hooks++;
                this.onRecycle?.Invoke(t);
            }
        }
        public class Owner : MonoBehaviour
        {
            public Action onDestroy;
            private void OnDestroy() => this.onDestroy();
        }
        public class SpawnerContext : BaseContext { }
        public class InjectedItem : RecyclableObject, IInject<SpawnerContext>
        {
            [NonSerialized] public bool isInjected;
            [NonSerialized] public bool wasInjectedBeforeAwake;
            public void Inject(SpawnerContext context) => this.isInjected = true;
            private void Awake() => this.wasInjectedBeforeAwake = this.isInjected;
        }
        public class InjectedItemRecycler : RecyclerBehavior<InjectedItem>
        {
            public void SetUp(InjectedItem prefab) => this.prefab = prefab;
        }
        public class InjectedKeyedItem : KeyedItem, IInject<SpawnerContext>
        {
            [NonSerialized] public bool isInjected;
            public void Inject(SpawnerContext context) => this.isInjected = true;
        }
        public class TypedItemA : TypedRecyclerObject { }
        public class TypedItemB : TypedRecyclerObject { }
        public class TypedItemRecycler : TypedRecyclerBehavior<TypedRecyclerObject>
        {
            public void SetUp(params TypedRecyclerObject[] prefabs) => this.prefabs = prefabs;
        }

        private GameObject _root;
        private Item _prefab;

        [SetUp]
        public void SetUp()
        {
            this._root = new GameObject("Root");
            this._prefab = this.Make<Item>("Prefab");
        }
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            AwakeItem.onAwake = null;
            Object.Destroy(this._root);
            yield return null;
        }
        private Transform MakeTransform(string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(this._root.transform, false);
            return t;
        }
        private T Make<T>(string name) where T : Component => this.MakeTransform(name).gameObject.AddComponent<T>();
        private ItemRecycler MakeRecycler(Transform parent = null)
        {
            var recycler = this.Make<ItemRecycler>("Recycler");
            recycler.SetUp(this._prefab, parent != null ? parent : this._root.transform);
            return recycler;
        }

        [Test]
        public void ReusesARecycledObject()
        {
            var recycler = this.MakeRecycler();
            var item = recycler.Get();
            item.Recycle();
            Assert.IsFalse(item.gameObject.activeSelf);
            Assert.AreSame(item, recycler.Get());
            Assert.IsTrue(item.gameObject.activeSelf);
            Assert.AreNotSame(item, recycler.Get());
        }
        [Test]
        public void DoubleRecycleRunsTheHookOnceAndPoolsOnce()
        {
            var recycler = this.MakeRecycler();
            var item = recycler.Get();
            item.Recycle();
            item.Recycle();
            Assert.AreEqual(1, recycler.hooks);
            Assert.AreNotSame(recycler.Get(), recycler.Get());
        }
        [Test]
        public void RecycleInOnDisablePoolsOnce()
        {
            var pool = new PrefabRecycler<Item>(this._prefab, this._root.transform);
            var item = pool.Get();
            item.recycler = pool;
            item.recycleOnDisable = true;
            pool.Recycle(item);
            Assert.AreNotSame(pool.Get(), pool.Get());
        }
        [Test]
        public void RecycleInOnEnableOfAReusedObjectDoesNotGiveItOutTwice()
        {
            var recycler = this.MakeRecycler();
            var item = recycler.Get();
            item.Recycle();
            item.onEnable = item.Recycle;
            Assert.AreSame(item, recycler.Get());
            Assert.IsTrue(item.gameObject.activeSelf);
            Assert.AreNotSame(item, recycler.Get());
        }
        [Test]
        public void RecycleInAwakeOfANewObjectDoesNotGiveItOutTwice()
        {
            var recycler = this.Make<AwakeItemRecycler>("Recycler");
            recycler.SetUp(this.Make<AwakeItem>("Prefab"));
            AwakeItem nested = null;
            AwakeItem.onAwake = t =>
            {
                AwakeItem.onAwake = null;
                recycler.Recycle(t);
                nested = recycler.Get();
            };
            var item = recycler.Get();
            Assert.IsTrue(item.gameObject.activeSelf);
            Assert.AreNotSame(item, nested);
            Assert.AreNotSame(item, recycler.Get());
            item.Recycle();
            Assert.AreSame(item, recycler.Get());
        }
        [UnityTest]
        public IEnumerator ClearInAwakeOfANewObjectKeepsThatObject()
        {
            var recycler = this.Make<AwakeItemRecycler>("Recycler");
            recycler.SetUp(this.Make<AwakeItem>("Prefab"));
            var other = recycler.Get();
            AwakeItem.onAwake = t =>
            {
                recycler.Recycle(t);
                recycler.Recycle(other);
                recycler.ClearPool();
            };
            var item = recycler.Get();
            AwakeItem.onAwake = null;
            yield return null;
            Assert.IsTrue(other == null);
            Assert.IsTrue(item.gameObject.activeSelf);
        }
        [UnityTest]
        public IEnumerator ClearAndRecycleInTheHookDestroysTheObject()
        {
            var recycler = this.MakeRecycler();
            recycler.onRecycle = t =>
            {
                recycler.onRecycle = null;
                recycler.ClearPool();
                t.Recycle();
            };
            var item = recycler.Get();
            item.Recycle();
            Assert.AreNotSame(item, recycler.Get());
            yield return null;
            Assert.IsTrue(item == null);
        }
        [TestCase(false)]
        [TestCase(true)] // Clear in the hook
        public void GetDoesNotReturnAnObjectThatClearDestroyed(bool isInHook)
        {
            var recycler = this.MakeRecycler();
            var item = recycler.Get();
            if (isInHook)
            {
                recycler.onRecycle = _ => recycler.ClearPool();
                item.Recycle();
                recycler.onRecycle = null;
            }
            else
            {
                item.Recycle();
                recycler.ClearPool();
                recycler.ClearPool();
            }
            item.Recycle();
            Assert.AreNotSame(item, recycler.Get());
        }
        [UnityTest]
        public IEnumerator RecycleThrowsWhenUnityHasDestroyedTheObject()
        {
            var recycler = new PrefabRecycler<Item>(this._prefab, this._root.transform);
            var item = recycler.Get();
            recycler.Recycle(item);
            recycler.Clear();
            yield return null;
            Assert.Catch(() => recycler.Recycle(item));
        }
        [Test]
        public void ClearAndRecycleInOnEnableDoesNotGiveTheObjectOutTwice()
        {
            var recycler = this.MakeRecycler();
            var item = recycler.Get();
            item.Recycle();
            item.onEnable = () =>
            {
                recycler.ClearPool();
                item.Recycle();
            };
            Assert.AreSame(item, recycler.Get());
            Assert.IsTrue(item.gameObject.activeSelf);
            Assert.AreNotSame(item, recycler.Get());
        }
        [Test]
        public void RecycleInTheHookDoesNothing()
        {
            var recycler = this.MakeRecycler();
            recycler.onRecycle = t => t.Recycle();
            var item = recycler.Get();
            item.Recycle();
            Assert.AreEqual(1, recycler.hooks);
            Assert.IsFalse(item.gameObject.activeSelf);
            Assert.AreNotSame(recycler.Get(), recycler.Get());

            var keyed = this.Make<KeyedItemRecycler>("Keyed");
            keyed.SetUp(this.Make<KeyedItem>("One"));
            keyed.onRecycle = t => keyed.Recycle(0, t);
            var keyedItem = keyed.Get(0);
            keyed.Recycle(0, keyedItem);
            Assert.AreEqual(1, keyed.hooks);
            Assert.IsFalse(keyedItem.gameObject.activeSelf);
            Assert.AreNotSame(keyed.Get(0), keyed.Get(0));
        }
        [Test]
        public void RecycleWorksAfterAHookThatThrows()
        {
            var recycler = this.MakeRecycler();
            recycler.onRecycle = _ => throw new InvalidOperationException("bad");
            var item = recycler.Get();
            Assert.Throws<InvalidOperationException>(() => item.Recycle());
            Assert.IsTrue(item.gameObject.activeSelf);
            recycler.onRecycle = null;
            item.Recycle();
            Assert.AreSame(item, recycler.Get());
        }
        [UnityTest]
        public IEnumerator ClearInOnDisableAlsoDestroysTheObject()
        {
            var recycler = this.MakeRecycler();
            var item = recycler.Get();
            item.onDisable = recycler.ClearPool;
            item.Recycle();
            Assert.AreNotSame(item, recycler.Get());
            yield return null;
            Assert.IsTrue(item == null);
        }
        [Test]
        public void RecycleOfAnObjectOfADifferentRecyclerThrows()
        {
            var a = this.MakeRecycler();
            var b = this.MakeRecycler();
            var item = a.Get();
            Assert.Throws<BaseFoundationException>(() => b.Recycle(item));
            Assert.AreEqual(0, b.hooks);
            Assert.IsTrue(item.gameObject.activeSelf);
            a.Recycle(item);
            Assert.AreSame(item, a.Get());

            var one = this.Make<KeyedItem>("One");
            var keyedA = this.Make<KeyedItemRecycler>("A");
            keyedA.SetUp(one);
            var keyedB = this.Make<KeyedItemRecycler>("B");
            keyedB.SetUp(one);
            Assert.Throws<BaseFoundationException>(() => keyedB.Recycle(0, keyedA.Get(0)));
        }
        [Test]
        public void AnObjectWithoutARecyclerBelongsToTheFirstOneThatGetsIt()
        {
            var recycler = this.MakeRecycler();
            var placed = this.Make<Item>("Placed");
            recycler.Recycle(placed);
            Assert.Throws<BaseFoundationException>(() => this.MakeRecycler().Recycle(placed));
            Assert.AreSame(placed, recycler.Get());

            var one = this.Make<KeyedItem>("One");
            var keyed = this.Make<KeyedItemRecycler>("Keyed");
            keyed.SetUp(one);
            var other = this.Make<KeyedItemRecycler>("Other");
            other.SetUp(one);
            var keyedPlaced = this.Make<KeyedItem>("Placed");
            keyed.Recycle(0, keyedPlaced);
            Assert.Throws<BaseFoundationException>(() => other.Recycle(0, keyedPlaced));
            Assert.AreSame(keyedPlaced, keyed.Get(0));
        }
        [Test]
        public void GetOfADestroyedRecyclerThrowsAndMakesNothing()
        {
            var used = this.MakeRecycler();
            used.Get();
            var unused = this.MakeRecycler();
            var keyed = this.Make<KeyedItemRecycler>("Keyed");
            keyed.SetUp(this.Make<KeyedItem>("One"));
            keyed.SetParent(this._root.transform);
            Object.DestroyImmediate(used.gameObject);
            Object.DestroyImmediate(unused.gameObject);
            Object.DestroyImmediate(keyed.gameObject);
            var children = this._root.transform.childCount;
            Assert.Throws<BaseFoundationException>(() => used.Get());
            Assert.Throws<BaseFoundationException>(() => unused.Get());
            Assert.Throws<BaseFoundationException>(() => keyed.Get(0));
            Assert.AreEqual(children, this._root.transform.childCount);
        }
        [Test]
        public void SpawnerInjectsAlsoIfItIsSetAfterTheFirstGet()
        {
            using var context = new SpawnerContext();
            var spawner = new Spawner(context, this._root.transform);
            var recycler = this.Make<InjectedItemRecycler>("Recycler");
            recycler.SetUp(this.Make<InjectedItem>("Prefab"));
            Assert.IsFalse(recycler.Get().isInjected);
            recycler.spawner = spawner;
            Assert.IsTrue(recycler.Get().wasInjectedBeforeAwake);
            var early = this.Make<InjectedItemRecycler>("Early");
            early.SetUp(this.Make<InjectedItem>("Prefab"));
            early.spawner = spawner;
            Assert.IsTrue(early.Get().wasInjectedBeforeAwake);

            var keyed = this.Make<KeyedItemRecycler>("Keyed");
            keyed.SetUp(this.Make<InjectedKeyedItem>("One"));
            Assert.IsFalse(((InjectedKeyedItem)keyed.Get(0)).isInjected);
            keyed.spawner = spawner;
            Assert.IsTrue(((InjectedKeyedItem)keyed.Get(0)).isInjected);
            var earlyKeyed = this.Make<KeyedItemRecycler>("Early");
            earlyKeyed.SetUp(this.Make<InjectedKeyedItem>("One"));
            earlyKeyed.spawner = spawner;
            Assert.IsTrue(((InjectedKeyedItem)earlyKeyed.Get(0)).isInjected);
        }
        [Test]
        public void KeyedRecyclerIsTheParentIfNoneIsSet()
        {
            var one = this.Make<KeyedItem>("One");
            var recycler = this.Make<KeyedItemRecycler>("Recycler");
            recycler.SetUp(one);
            Assert.AreSame(recycler.transform, recycler.Get(0).transform.parent);
            var withParent = this.Make<KeyedItemRecycler>("Recycler");
            withParent.SetUp(one);
            withParent.SetParent(this._root.transform);
            Assert.AreSame(this._root.transform, withParent.Get(0).transform.parent);
        }
        [Test]
        public void AUiListThatIsFilledAgainKeepsItsOrder()
        {
            this._prefab.gameObject.AddComponent<RectTransform>();
            var list = this.MakeTransform("List");
            var recycler = this.MakeRecycler(list);
            var rows = new[] { recycler.Get(), recycler.Get(), recycler.Get() };
            foreach (var row in rows)
            {
                row.Recycle();
            }
            for (var i = 0; i < rows.Length; i++)
            {
                Assert.AreEqual(rows.Length - 1, recycler.Get().transform.GetSiblingIndex());
            }
        }
        [Test]
        public void GetSkipsADestroyedObject()
        {
            var recycler = this.MakeRecycler();
            var item = recycler.Get();
            item.Recycle();
            Object.DestroyImmediate(item.gameObject);
            Assert.IsTrue(recycler.Get() != null);
        }
        [Test]
        public void RecycleOfADestroyedObjectThrowsBeforeTheHook()
        {
            var recycler = this.MakeRecycler();
            var item = recycler.Get();
            Object.DestroyImmediate(item.gameObject);
            Assert.Throws<BaseFoundationException>(() => recycler.Recycle(item));
            Assert.AreEqual(0, recycler.hooks);
        }
        [Test]
        public void GetRestoresTheParentAndTheLocalTransform()
        {
            this._prefab.transform.localPosition = new Vector3(1, 2, 3);
            this._prefab.transform.localRotation = Quaternion.Euler(0, 0, 90);
            this._prefab.transform.localScale = new Vector3(1, 2, 3);
            var recycler = this.MakeRecycler();
            var item = recycler.Get();
            var enemy = this.MakeTransform("Enemy");
            enemy.localScale = Vector3.one * 4;
            item.transform.SetParent(enemy, true);
            item.transform.localPosition = Vector3.one * 9;
            item.transform.localRotation = Quaternion.Euler(0, 90, 0);
            enemy.gameObject.SetActive(false);
            item.Recycle();

            Assert.AreSame(item, recycler.Get());
            Assert.AreSame(this._root.transform, item.transform.parent);
            Assert.IsTrue(item.gameObject.activeInHierarchy);
            Assert.AreEqual(new Vector3(1, 2, 3), item.transform.localPosition);
            var angle = Quaternion.Angle(this._prefab.transform.localRotation, item.transform.localRotation);
            Assert.AreEqual(0, angle, 0.01f);
            Assert.AreEqual(new Vector3(1, 2, 3), item.transform.localScale);
        }
        [Test]
        public void GetRestoresARectTransform()
        {
            var go = new GameObject("Ui", typeof(RectTransform));
            go.transform.SetParent(this._root.transform, false);
            var uiPrefab = go.AddComponent<Item>();
            var prefabRect = (RectTransform)go.transform;
            prefabRect.anchorMin = Vector2.zero;
            prefabRect.anchorMax = Vector2.one;
            prefabRect.sizeDelta = new Vector2(-10, -20);
            prefabRect.pivot = new Vector2(0, 1);
            prefabRect.anchoredPosition3D = new Vector3(3, 4, 5);
            prefabRect.localRotation = Quaternion.Euler(0, 0, 90);
            prefabRect.localScale = new Vector3(1, 2, 3);
            var pool = new PrefabRecycler<Item>(uiPrefab, this._root.transform);
            var item = pool.Get();
            var rect = (RectTransform)item.transform;
            rect.anchorMin = rect.anchorMax = Vector2.one / 2;
            rect.sizeDelta = new Vector2(50, 50);
            rect.pivot = Vector2.one;
            rect.anchoredPosition3D = Vector3.zero;
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;
            pool.Recycle(item);

            Assert.AreSame(item, pool.Get());
            Assert.AreEqual(prefabRect.anchorMin, rect.anchorMin);
            Assert.AreEqual(prefabRect.anchorMax, rect.anchorMax);
            Assert.AreEqual(prefabRect.sizeDelta, rect.sizeDelta);
            Assert.AreEqual(prefabRect.pivot, rect.pivot);
            Assert.AreEqual(prefabRect.anchoredPosition3D, rect.anchoredPosition3D);
            Assert.AreEqual(0, Quaternion.Angle(prefabRect.localRotation, rect.localRotation), 0.01f);
            Assert.AreEqual(prefabRect.localScale, rect.localScale);
        }
        [Test]
        public void GetActivatesACopyOfAnInactivePrefab()
        {
            this._prefab.gameObject.SetActive(false);
            var item = this.MakeRecycler().Get();
            Assert.IsTrue(item.gameObject.activeSelf);
            Assert.AreEqual(1, item.enables);
        }
        [Test]
        public void GetWorksBeforeAwake()
        {
            var inactive = this.MakeTransform("Inactive");
            inactive.gameObject.SetActive(false);
            var recycler = inactive.gameObject.AddComponent<ItemRecycler>();
            recycler.SetUp(this._prefab, this._root.transform);
            var item = recycler.Get();
            item.Recycle();
            inactive.gameObject.SetActive(true);
            Assert.AreSame(item, recycler.Get());
        }
        [Test]
        public void RecycleWithoutARecyclerThrowsAClearError()
        {
            var error = Assert.Throws<BaseFoundationException>(() => this._prefab.Recycle());
            StringAssert.Contains("Item has no recycler", error.Message);
            Assert.Throws<BaseFoundationException>(() => ((IRecyclableObject)this._prefab).Recycle());
        }
        [UnityTest]
        public IEnumerator DestroyedRecyclerRemovesItsPoolAndKeepsObjectsInUse()
        {
            var other = this.MakeTransform("Other");
            var recycler = this.MakeRecycler(other);
            var pooled = recycler.Get();
            var used = recycler.Get();
            pooled.Recycle();
            Object.Destroy(recycler.gameObject);
            yield return null;
            Assert.IsTrue(pooled == null);
            Assert.IsTrue(used != null);

            used.Recycle();
            yield return null;
            Assert.IsTrue(used == null);
        }
        [UnityTest]
        public IEnumerator DestroyOfARecyclerThatWasNeverActiveRemovesItsPool()
        {
            var inactive = this.MakeTransform("Inactive");
            inactive.gameObject.SetActive(false);
            var recycler = inactive.gameObject.AddComponent<ItemRecycler>();
            recycler.SetUp(this._prefab, this._root.transform);
            var item = recycler.Get();
            item.Recycle();
            var keyed = inactive.gameObject.AddComponent<KeyedItemRecycler>();
            keyed.SetUp(this.Make<KeyedItem>("One"));
            keyed.SetParent(this._root.transform);
            var keyedItem = keyed.Get(0);
            keyed.Recycle(0, keyedItem);
            Object.Destroy(inactive.gameObject);
            for (var i = 0; i < 3; i++)
            {
                yield return null;
            }
            Assert.IsTrue(item == null, "RecyclerBehavior");
            Assert.IsTrue(keyedItem == null, "KeyedRecyclerBehavior");
        }
        [UnityTest]
        public IEnumerator RecycleInTheOnDestroyOfTheOwnerDestroysTheObject()
        {
            var recycler = this.MakeRecycler();
            var used = recycler.Get();
            var keyed = recycler.gameObject.AddComponent<KeyedItemRecycler>();
            keyed.SetUp(this.Make<KeyedItem>("One"));
            keyed.SetParent(this._root.transform);
            var keyedUsed = keyed.Get(0);
            // Unity destroys the components in their order, so the recyclers are first.
            recycler.gameObject.AddComponent<Owner>().onDestroy = () =>
            {
                used.Recycle();
                keyed.Recycle(0, keyedUsed);
            };
            Object.Destroy(recycler.gameObject);
            yield return null;
            yield return null;
            Assert.IsTrue(used == null, "RecyclerBehavior");
            Assert.IsTrue(keyedUsed == null, "KeyedRecyclerBehavior");
            Assert.AreEqual(0, recycler.hooks + keyed.hooks);
        }
        [Test]
        public void KeyedRecyclerKeepsOnePoolForEachKey()
        {
            var one = this.Make<KeyedItem>("One");
            one.key = 1;
            var two = this.Make<KeyedItem>("Two");
            two.key = 2;
            var recycler = this.Make<KeyedItemRecycler>("Recycler");
            recycler.SetUp(one, two);
            var item = recycler.Get(1);
            ((IKeyedRecyclableObject<int>)item).Recycle();
            ((IKeyedRecyclableObject<int>)item).Recycle();
            Assert.AreEqual(1, recycler.hooks);
            Assert.AreEqual(2, recycler.Get(2).key);
            Assert.AreSame(item, recycler.Get(1));
        }
        [Test]
        public void AnObjectCanNotGoIntoThePoolsOfTwoKeys()
        {
            var one = this.Make<KeyedItem>("One");
            one.key = 1;
            var two = this.Make<KeyedItem>("Two");
            two.key = 2;
            var recycler = this.Make<KeyedItemRecycler>("Recycler");
            recycler.SetUp(one, two);
            recycler.onRecycle = t => recycler.Recycle(2, t);
            var item = recycler.Get(1);
            recycler.Recycle(1, item);
            recycler.Recycle(2, item);
            Assert.AreEqual(1, recycler.hooks);
            Assert.AreNotSame(item, recycler.Get(2));
            Assert.AreSame(item, recycler.Get(1));

            var prefabs = new Dictionary<int, KeyedItem> { [1] = one, [2] = two };
            var pool = new KeyedPrefabRecycler<int, KeyedItem>(prefabs, this._root.transform);
            var plain = pool.Get(1);
            pool.Recycle(1, plain);
            pool.Recycle(2, plain);
            Assert.AreNotSame(plain, pool.Get(2));
        }
#if UNITY_EDITOR
        [Test]
        public void FetchPrefabsKeepsTheListIfItFindsNothing() {
            var recycler = this.Make<KeyedItemRecycler>("Recycler");
            recycler.SetUp(this.Make<KeyedItem>("One"));
            LogAssert.Expect(LogType.Error, new Regex("Found no KeyedItem"));
            recycler.EditorFetchPrefabsFromResources();
            Assert.IsTrue(recycler.Get(0) != null);
        }
#endif
        [Test]
        public void KeyedRecyclerReportsBadPrefabs()
        {
            var one = this.Make<KeyedItem>("One");
            var again = this.Make<KeyedItem>("Again");
            var recycler = this.Make<KeyedItemRecycler>("Recycler");
            recycler.SetUp(one, null, again);
            LogAssert.Expect(LogType.Error, new Regex("no prefab in slot 1"));
            LogAssert.Expect(LogType.Error, new Regex("two prefabs with the key 0: One and Again"));
            StringAssert.StartsWith("Again", recycler.Get(0).name);
        }
        [Test]
        public void KeyedParentAppliesToPooledObjects()
        {
            var prefabs = new Dictionary<int, KeyedItem> { [0] = this.Make<KeyedItem>("One") };
            var pool = new KeyedPrefabRecycler<int, KeyedItem>(prefabs, this._root.transform);
            var item = pool.Get(0);
            pool.Recycle(0, item);
            var other = this.MakeTransform("Other");
            pool.parentTransform = other;
            Assert.AreSame(item, pool.Get(0));
            Assert.AreSame(other, item.transform.parent);
        }
        [Test]
        public void TypedRecyclerUsesTheTypeAsKey()
        {
            var recycler = this.Make<TypedItemRecycler>("Recycler");
            recycler.SetUp(this.Make<TypedItemA>("A"), this.Make<TypedItemB>("B"));
            var b = recycler.Get(typeof(TypedItemB));
            Assert.IsInstanceOf<TypedItemB>(b);
            b.Recycle();
            Assert.IsInstanceOf<TypedItemA>(recycler.Get(typeof(TypedItemA)));
            Assert.AreSame(b, recycler.Get(typeof(TypedItemB)));
        }
    }
}
