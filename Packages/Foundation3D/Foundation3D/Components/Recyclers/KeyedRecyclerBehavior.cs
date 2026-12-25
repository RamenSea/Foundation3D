using System.Collections.Generic;
using NaughtyAttributes;
using RamenSea.Foundation.General;
using RamenSea.Foundation3D.Services.Context;
using UnityEngine;

namespace RamenSea.Foundation3D.Components.Recyclers {
    /// <summary>
    /// Reuses the instances of several prefabs. The recyclerKey of a prefab selects it in Get.
    /// </summary>
    public abstract class KeyedRecyclerBehavior<K, T>: MonoBehaviour, ITypedKeyedRecycler<K, T>
        where T: MonoBehaviour, IKeyedRecyclableObject<K> {
        [SerializeField] protected Transform parentTransform;
        [SerializeField] protected T[] prefabs;
#pragma warning disable CS0414 // Only the Editor reads it.
        [SerializeField] private string prefabResourceFolder = "";
#pragma warning restore CS0414

        private KeyedPrefabRecycler<K, T> _prefabRecycler;
        // Made on first use, because another component can call Get before the Awake of this one.
        protected KeyedPrefabRecycler<K, T> prefabRecycler {
            get {
                if (this._prefabRecycler == null) {
                    this._prefabRecycler = new KeyedPrefabRecycler<K, T>(this.GetIndexedPrefabs(),
                        this.parentTransform != null ? this.parentTransform : this.transform, this._spawner);
                    NeverActive.OnDestroy(this, this._prefabRecycler.Clear);
                }
                return this._prefabRecycler;
            }
        }
        private Spawner _spawner;
        /// <summary>
        /// Creates and injects the prefabs. Without it, the recycler does not inject them.
        /// Set it in the Inject of a subclass, or of a component that uses this recycler.
        /// </summary>
        public Spawner spawner {
            get => this._spawner;
            set {
                this._spawner = value;
                if (this._prefabRecycler != null) {
                    this._prefabRecycler.spawner = value;
                }
            }
        }

        // Set late, or not at all, if this object was never active, so isGone also checks for null.
        private bool isDestroyed;
        private bool isGone => this.isDestroyed || this == null;

        // Empty, so that a subclass can call base.Awake.
        protected virtual void Awake() { }
        /// <summary>
        /// Runs on the first use of the recycler, which can be before Awake.
        /// </summary>
        protected virtual Dictionary<K, T> GetIndexedPrefabs() {
            var d = new Dictionary<K, T>();
            for (var i = 0; i < this.prefabs.Length; i++) {
                var prefab = this.prefabs[i];
                if (prefab == null) {
                    Debug.LogError($"{this.name} has no prefab in slot {i}", this);
                    continue;
                }
                if (d.TryGetValue(prefab.recyclerKey, out var other)) {
                    Debug.LogError($"{this.name} has two prefabs with the key {prefab.recyclerKey}: {other.name} and " +
                        $"{prefab.name}. It uses {prefab.name}", this);
                }
                d[prefab.recyclerKey] = prefab;
            }
            return d;
        }
        public T Get(K key) {
            var t = this.prefabRecycler.Get(key);
            t.recycler = this;
            return t;
        }
        public void Recycle(K key, object o) {
            this.Recycle(key, (T) o);
        }
        /// <summary>
        /// Deactivates the object and keeps it for the next Get. Ignores an object that is already in the pool.
        /// If this recycler is destroyed, it destroys the object.
        /// </summary>
        public void Recycle(K key, T t) {
            if (this.isGone) {
                if (t != null) {
                    Destroy(t.gameObject);
                }
                return;
            }
            if (this.prefabRecycler.Contains(key, t)) {
                return;
            }
            if (t == null) {
                throw new BaseFoundationException("Can not recycle a destroyed object");
            }
            this.OnRecycle(t);
            this.prefabRecycler.Recycle(key, t);
        }
        /// <summary>
        /// Runs before the object is deactivated.
        /// </summary>
        protected virtual void OnRecycle(T t) { }
        protected virtual void OnDestroy() {
            this.isDestroyed = true;
            this._prefabRecycler?.Clear();
        }
        protected virtual void Reset() {
            this.parentTransform = this.transform;
        }

#if UNITY_EDITOR
        [Button("Fetch Prefabs", EButtonEnableMode.Editor)]
        public void EditorFetchPrefabsFromResources() {
            if (this.prefabResourceFolder != null) {
                UnityEditor.Undo.RecordObject(this, "Fetch Prefabs");
                this.prefabs = Resources.LoadAll<T>(this.prefabResourceFolder);
            }
        }
#endif
    }
}