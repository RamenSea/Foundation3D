#nullable enable
using System;
using System.Collections.Generic;
using RamenSea.Foundation3D.Extensions;
using RamenSea.Foundation3D.Services.Context;
using UnityEngine;

namespace RamenSea.Foundation3D.Components.Recyclers {
    public interface IRecycler {
        public void Recycle(object o);
    }
    public interface ITypedRecycler<T>: IRecycler {
        public T Get();
    }
    public interface IRecyclableObject {
        public IRecycler recycler { get; set; }
        public void Recycle() => RecyclerErrors.NeedRecycler(this.recycler, this).Recycle(this);
    }
    /// <summary>
    /// Reuses the instances of one prefab. It does not set the recycler property of an object, so give objects
    /// back with Recycle on this class.
    /// </summary>
    public class PrefabRecycler<T>: ITypedRecycler<T> where T: MonoBehaviour {
        public Transform? parentTransform;
        public readonly T prefab;
        public Spawner? spawner;
        private readonly RecyclerPool<T> pool = new();

        public PrefabRecycler(T prefab, Transform? parentTransform = null, Spawner? spawner = null) {
            this.prefab = prefab;
            this.parentTransform = parentTransform;
            this.spawner = spawner;
        }
        /// <summary>
        /// Returns an active object below parentTransform, with the local position, rotation and scale of the prefab.
        /// </summary>
        public T Get() {
            var pooled = this.pool.Take(this.prefab.transform, this.parentTransform);
            if (pooled != null) {
                return pooled;
            }

            var created = this.spawner != null
                ? this.spawner.Spawn(this.prefab, this.parentTransform)
                : this.prefab.Instantiate(this.parentTransform);
            created.gameObject.SetActive(true); // the prefab can be inactive
            return created;
        }
        public void Recycle(object o) => this.Recycle((T) o);
        /// <summary>
        /// Deactivates the object and keeps it for the next Get. Ignores an object that is already in the pool.
        /// </summary>
        public void Recycle(T t) => this.pool.Add(t);
        internal void Recycle(T t, Action<T> beforeDeactivate) => this.pool.Add(t, beforeDeactivate);
        /// <summary>
        /// True if the object is in the pool, which means that it is not in use.
        /// </summary>
        public bool Contains(T t) => this.pool.Contains(t);
        /// <summary>
        /// Destroys the objects in the pool. It does not change the objects in use.
        /// </summary>
        public void Clear() => this.pool.Clear();
    }


    public interface IKeyedRecycler<K> {
        public void Recycle(K key, object o);
    }
    public interface ITypedKeyedRecycler<K, T>: IKeyedRecycler<K> {
        public T Get(K key);
    }
    public interface IKeyedRecyclableObject<K> {
        public K recyclerKey { get; }
        public IKeyedRecycler<K> recycler { get; set; }
        public void Recycle() => RecyclerErrors.NeedRecycler(this.recycler, this).Recycle(this.recyclerKey, this);
    }
    /// <summary>
    /// Reuses the instances of several prefabs, with one PrefabRecycler for each key.
    /// </summary>
    public class KeyedPrefabRecycler<K, T>: ITypedKeyedRecycler<K, T> where K: notnull where T: MonoBehaviour {
        private Transform? _parentTransform;
        public Transform? parentTransform {
            get => this._parentTransform;
            set {
                this._parentTransform = value;
                foreach (var recycler in this.indexedPrefabs.Values) {
                    recycler.parentTransform = value;
                }
            }
        }
        private Spawner? _spawner;
        public Spawner? spawner {
            get => this._spawner;
            set {
                this._spawner = value;
                foreach (var recycler in this.indexedPrefabs.Values) {
                    recycler.spawner = value;
                }
            }
        }
        public readonly Dictionary<K, PrefabRecycler<T>> indexedPrefabs = new();

        public KeyedPrefabRecycler(Dictionary<K, T> indexedPrefabs, Transform? parentTransform = null,
            Spawner? spawner = null) {
            this._parentTransform = parentTransform;
            this._spawner = spawner;
            foreach (var pair in indexedPrefabs) {
                this.indexedPrefabs[pair.Key] = new PrefabRecycler<T>(pair.Value, parentTransform, spawner);
            }
        }

        public T Get(K key) => this.indexedPrefabs[key].Get();
        public void Recycle(K key, object o) => this.Recycle(key, (T) o);
        public void Recycle(K key, T t) => this.indexedPrefabs[key].Recycle(t);
        internal void Recycle(K key, T t, Action<T> beforeDeactivate) =>
            this.indexedPrefabs[key].Recycle(t, beforeDeactivate);
        /// <inheritdoc cref="PrefabRecycler{T}.Contains"/>
        public bool Contains(K key, T t) => this.indexedPrefabs[key].Contains(t);
        /// <inheritdoc cref="PrefabRecycler{T}.Clear"/>
        public void Clear() {
            foreach (var recycler in this.indexedPrefabs.Values) {
                recycler.Clear();
            }
        }
    }
}
