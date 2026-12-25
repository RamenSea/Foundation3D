using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using RamenSea.Foundation.General;
using RamenSea.Foundation3D.Components.Recyclers;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace RamenSea.Foundation3DTests.Recyclers {
    // These tests need play mode, because Unity calls Awake and OnDisable only in play mode.
    public class RecyclerTests {
        public class Item: RecyclableObject {
            public bool recycleOnDisable;
            [NonSerialized] public int enables;
            private void OnEnable() => this.enables++;
            private void OnDisable() {
                if (this.recycleOnDisable) {
                    this.Recycle();
                }
            }
        }
        public class ItemRecycler: RecyclerBehavior<Item> {
            public int hooks;
            public void SetUp(Item prefab, Transform parent) {
                this.prefab = prefab;
                this.parentingTransform = parent;
            }
            protected override void OnRecycle(Item t) => this.hooks++;
        }
        public class KeyedItem: MonoBehaviour, IKeyedRecyclableObject<int> {
            public int key;
            public int recyclerKey => this.key;
            public IKeyedRecycler<int> recycler { get; set; }
        }
        public class KeyedItemRecycler: KeyedRecyclerBehavior<int, KeyedItem> {
            public int hooks;
            public void SetUp(params KeyedItem[] prefabs) => this.prefabs = prefabs;
            public void SetParent(Transform parent) => this.parentTransform = parent;
            protected override void OnRecycle(KeyedItem t) => this.hooks++;
        }
        public class Owner: MonoBehaviour {
            public Action onDestroy;
            private void OnDestroy() => this.onDestroy();
        }
        public class TypedItemA: TypedRecyclerObject { }
        public class TypedItemB: TypedRecyclerObject { }
        public class TypedItemRecycler: TypedRecyclerBehavior<TypedRecyclerObject> {
            public void SetUp(params TypedRecyclerObject[] prefabs) => this.prefabs = prefabs;
        }

        private GameObject root;
        private Item prefab;

        [SetUp]
        public void SetUp() {
            this.root = new GameObject("Root");
            this.prefab = this.Make<Item>("Prefab");
        }
        [UnityTearDown]
        public IEnumerator TearDown() {
            Object.Destroy(this.root);
            yield return null;
        }
        private Transform MakeTransform(string name) {
            var t = new GameObject(name).transform;
            t.SetParent(this.root.transform, false);
            return t;
        }
        private T Make<T>(string name) where T: Component => this.MakeTransform(name).gameObject.AddComponent<T>();
        private ItemRecycler MakeRecycler(Transform parent = null) {
            var recycler = this.Make<ItemRecycler>("Recycler");
            recycler.SetUp(this.prefab, parent != null ? parent : this.root.transform);
            return recycler;
        }

        [Test]
        public void ReusesARecycledObject() {
            var recycler = this.MakeRecycler();
            var item = recycler.Get();
            item.Recycle();
            Assert.IsFalse(item.gameObject.activeSelf);
            Assert.AreSame(item, recycler.Get());
            Assert.IsTrue(item.gameObject.activeSelf);
            Assert.AreNotSame(item, recycler.Get());
        }
        [Test]
        public void DoubleRecycleRunsTheHookOnceAndPoolsOnce() {
            var recycler = this.MakeRecycler();
            var item = recycler.Get();
            item.Recycle();
            item.Recycle();
            Assert.AreEqual(1, recycler.hooks);
            Assert.AreNotSame(recycler.Get(), recycler.Get());
        }
        [Test]
        public void RecycleInOnDisablePoolsOnce() {
            var pool = new PrefabRecycler<Item>(this.prefab, this.root.transform);
            var item = pool.Get();
            item.recycler = pool;
            item.recycleOnDisable = true;
            pool.Recycle(item);
            Assert.AreNotSame(pool.Get(), pool.Get());
        }
        [Test]
        public void AUiListThatIsFilledAgainKeepsItsOrder() {
            this.prefab.gameObject.AddComponent<RectTransform>();
            var list = this.MakeTransform("List");
            var recycler = this.MakeRecycler(list);
            var rows = new[] { recycler.Get(), recycler.Get(), recycler.Get() };
            foreach (var row in rows) {
                row.Recycle();
            }
            for (var i = 0; i < rows.Length; i++) {
                Assert.AreEqual(rows.Length - 1, recycler.Get().transform.GetSiblingIndex());
            }
        }
        [Test]
        public void GetSkipsADestroyedObject() {
            var recycler = this.MakeRecycler();
            var item = recycler.Get();
            item.Recycle();
            Object.DestroyImmediate(item.gameObject);
            Assert.IsTrue(recycler.Get() != null);
        }
        [Test]
        public void RecycleOfADestroyedObjectThrowsBeforeTheHook() {
            var recycler = this.MakeRecycler();
            var item = recycler.Get();
            Object.DestroyImmediate(item.gameObject);
            Assert.Throws<BaseFoundationException>(() => recycler.Recycle(item));
            Assert.AreEqual(0, recycler.hooks);
        }
        [Test]
        public void GetRestoresTheParentAndTheLocalTransform() {
            this.prefab.transform.localPosition = new Vector3(1, 2, 3);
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
            Assert.AreSame(this.root.transform, item.transform.parent);
            Assert.IsTrue(item.gameObject.activeInHierarchy);
            Assert.AreEqual(new Vector3(1, 2, 3), item.transform.localPosition);
            Assert.AreEqual(Quaternion.identity, item.transform.localRotation);
            Assert.AreEqual(Vector3.one, item.transform.localScale);
        }
        [Test]
        public void GetRestoresARectTransform() {
            var go = new GameObject("Ui", typeof(RectTransform));
            go.transform.SetParent(this.root.transform, false);
            var uiPrefab = go.AddComponent<Item>();
            var prefabRect = (RectTransform) go.transform;
            prefabRect.anchorMin = Vector2.zero;
            prefabRect.anchorMax = Vector2.one;
            prefabRect.sizeDelta = new Vector2(-10, -20);
            prefabRect.anchoredPosition = new Vector2(3, 4);
            var pool = new PrefabRecycler<Item>(uiPrefab, this.root.transform);
            var item = pool.Get();
            var rect = (RectTransform) item.transform;
            rect.anchorMin = rect.anchorMax = Vector2.one / 2;
            rect.sizeDelta = new Vector2(50, 50);
            rect.anchoredPosition = Vector2.zero;
            pool.Recycle(item);

            Assert.AreSame(item, pool.Get());
            Assert.AreEqual(prefabRect.anchorMin, rect.anchorMin);
            Assert.AreEqual(prefabRect.anchorMax, rect.anchorMax);
            Assert.AreEqual(prefabRect.sizeDelta, rect.sizeDelta);
            Assert.AreEqual(prefabRect.anchoredPosition, rect.anchoredPosition);
        }
        [Test]
        public void GetActivatesACopyOfAnInactivePrefab() {
            this.prefab.gameObject.SetActive(false);
            var item = this.MakeRecycler().Get();
            Assert.IsTrue(item.gameObject.activeSelf);
            Assert.AreEqual(1, item.enables);
        }
        [Test]
        public void GetWorksBeforeAwake() {
            var inactive = this.MakeTransform("Inactive");
            inactive.gameObject.SetActive(false);
            var recycler = inactive.gameObject.AddComponent<ItemRecycler>();
            recycler.SetUp(this.prefab, this.root.transform);
            var item = recycler.Get();
            item.Recycle();
            inactive.gameObject.SetActive(true);
            Assert.AreSame(item, recycler.Get());
        }
        [Test]
        public void RecycleWithoutARecyclerThrowsAClearError() {
            var error = Assert.Throws<BaseFoundationException>(() => this.prefab.Recycle());
            StringAssert.Contains("Item has no recycler", error.Message);
            Assert.Throws<BaseFoundationException>(() => ((IRecyclableObject) this.prefab).Recycle());
        }
        [UnityTest]
        public IEnumerator DestroyedRecyclerRemovesItsPoolAndKeepsObjectsInUse() {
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
        public IEnumerator DestroyOfARecyclerThatWasNeverActiveRemovesItsPool() {
            var inactive = this.MakeTransform("Inactive");
            inactive.gameObject.SetActive(false);
            var recycler = inactive.gameObject.AddComponent<ItemRecycler>();
            recycler.SetUp(this.prefab, this.root.transform);
            var item = recycler.Get();
            item.Recycle();
            var keyed = inactive.gameObject.AddComponent<KeyedItemRecycler>();
            keyed.SetUp(this.Make<KeyedItem>("One"));
            keyed.SetParent(this.root.transform);
            var keyedItem = keyed.Get(0);
            keyed.Recycle(0, keyedItem);
            Object.Destroy(inactive.gameObject);
            for (var i = 0; i < 3; i++) {
                yield return null;
            }
            Assert.IsTrue(item == null, "RecyclerBehavior");
            Assert.IsTrue(keyedItem == null, "KeyedRecyclerBehavior");
        }
        [UnityTest]
        public IEnumerator RecycleInTheOnDestroyOfTheOwnerDestroysTheObject() {
            var recycler = this.MakeRecycler();
            var used = recycler.Get();
            var keyed = recycler.gameObject.AddComponent<KeyedItemRecycler>();
            keyed.SetUp(this.Make<KeyedItem>("One"));
            keyed.SetParent(this.root.transform);
            var keyedUsed = keyed.Get(0);
            // Unity destroys the components in their order, so the recyclers are first.
            recycler.gameObject.AddComponent<Owner>().onDestroy = () => {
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
        public void KeyedRecyclerKeepsOnePoolForEachKey() {
            var one = this.Make<KeyedItem>("One");
            one.key = 1;
            var two = this.Make<KeyedItem>("Two");
            two.key = 2;
            var recycler = this.Make<KeyedItemRecycler>("Recycler");
            recycler.SetUp(one, two);
            var item = recycler.Get(1);
            ((IKeyedRecyclableObject<int>) item).Recycle();
            ((IKeyedRecyclableObject<int>) item).Recycle();
            Assert.AreEqual(1, recycler.hooks);
            Assert.AreEqual(2, recycler.Get(2).key);
            Assert.AreSame(item, recycler.Get(1));
        }
        [Test]
        public void KeyedRecyclerReportsBadPrefabs() {
            var one = this.Make<KeyedItem>("One");
            var again = this.Make<KeyedItem>("Again");
            var recycler = this.Make<KeyedItemRecycler>("Recycler");
            recycler.SetUp(one, null, again);
            LogAssert.Expect(LogType.Error, new Regex("no prefab in slot 1"));
            LogAssert.Expect(LogType.Error, new Regex("two prefabs with the key 0: One and Again"));
            StringAssert.StartsWith("Again", recycler.Get(0).name);
        }
        [Test]
        public void KeyedParentAppliesToPooledObjects() {
            var prefabs = new Dictionary<int, KeyedItem> { [0] = this.Make<KeyedItem>("One") };
            var pool = new KeyedPrefabRecycler<int, KeyedItem>(prefabs, this.root.transform);
            var item = pool.Get(0);
            pool.Recycle(0, item);
            var other = this.MakeTransform("Other");
            pool.parentTransform = other;
            Assert.AreSame(item, pool.Get(0));
            Assert.AreSame(other, item.transform.parent);
        }
        [Test]
        public void TypedRecyclerUsesTheTypeAsKey() {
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
