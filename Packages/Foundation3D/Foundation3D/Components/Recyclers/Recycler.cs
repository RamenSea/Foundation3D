#nullable enable
using System;
using System.Collections.Generic;
using RamenSea.Foundation3D.Extensions;
using RamenSea.Foundation3D.Services.Context;
using UnityEngine;

namespace RamenSea.Foundation3D.Components.Recyclers
{
    public interface IRecycler
    {
        public void Recycle(object o);
    }
    public interface ITypedRecycler<T> : IRecycler
    {
        public T Get();
    }
    public interface IRecyclableObject
    {
        public IRecycler? recycler { get; set; }
        public void Recycle() => RecyclerErrors.NeedRecycler(this.recycler, this).Recycle(this);
    }
    /// <summary>
    /// Reuses the instances of one prefab. It does not set the recycler property of an object, so give objects
    /// back with Recycle on this class.
    /// </summary>
    public class PrefabRecycler<T> : ITypedRecycler<T> where T : MonoBehaviour
    {
        public Transform? parentTransform;
        public readonly T prefab;
        public Spawner? spawner;
        private readonly RecyclerPool<T> _pool = new();
        private readonly Func<T, T> _make;

        public PrefabRecycler(T prefab, Transform? parentTransform = null, Spawner? spawner = null)
        {
            this._make = this.Make;
            this.prefab = prefab;
            this.parentTransform = parentTransform;
            this.spawner = spawner;
        }
        /// <summary>
        /// Returns an active object below parentTransform, with the local position, rotation and scale of the prefab.
        /// </summary>
        public T Get() => this._pool.Get(this.prefab, this.parentTransform, this._make);
        private T Make(T from) => this.spawner != null
            ? this.spawner.Spawn(from, this.parentTransform)
            : from.Instantiate(this.parentTransform);
        public void Recycle(object o) => this.Recycle((T)o);
        /// <summary>
        /// Deactivates the object and keeps it for the next Get. Ignores an object that is already in the pool.
        /// </summary>
        public void Recycle(T t) => this._pool.Add(t);
        internal void Recycle(T t, Action<T> beforeDeactivate) => this._pool.Add(t, beforeDeactivate);
        /// <summary>
        /// True if the object is in the pool, which means that it is not in use.
        /// </summary>
        public bool Contains(T t) => this._pool.Contains(t);
        internal bool Holds(T t) => this._pool.Holds(t);
        /// <summary>
        /// Destroys the objects in the pool. It does not change the objects in use.
        /// </summary>
        public void Clear() => this._pool.Clear();
    }


    public interface IKeyedRecycler<TKey>
    {
        public void Recycle(TKey key, object o);
    }
    public interface ITypedKeyedRecycler<TKey, T> : IKeyedRecycler<TKey>
    {
        public T Get(TKey key);
    }
    public interface IKeyedRecyclableObject<TKey>
    {
        public TKey recyclerKey { get; }
        public IKeyedRecycler<TKey>? recycler { get; set; }
        public void Recycle() => RecyclerErrors.NeedRecycler(this.recycler, this).Recycle(this.recyclerKey, this);
    }
    /// <summary>
    /// Reuses the instances of several prefabs, with one PrefabRecycler for each key.
    /// </summary>
    public class KeyedPrefabRecycler<TKey, T> : ITypedKeyedRecycler<TKey, T> where TKey : notnull where T : MonoBehaviour
    {
        private Transform? _parentTransform;
        public Transform? parentTransform
        {
            get => this._parentTransform;
            set
            {
                this._parentTransform = value;
                foreach (var recycler in this.indexedPrefabs.Values)
                {
                    recycler.parentTransform = value;
                }
            }
        }
        private Spawner? _spawner;
        public Spawner? spawner
        {
            get => this._spawner;
            set
            {
                this._spawner = value;
                foreach (var recycler in this.indexedPrefabs.Values)
                {
                    recycler.spawner = value;
                }
            }
        }
        public readonly Dictionary<TKey, PrefabRecycler<T>> indexedPrefabs = new();

        public KeyedPrefabRecycler(Dictionary<TKey, T> indexedPrefabs, Transform? parentTransform = null,
            Spawner? spawner = null)
        {
            this._parentTransform = parentTransform;
            this._spawner = spawner;
            foreach (var pair in indexedPrefabs)
            {
                this.indexedPrefabs[pair.Key] = new PrefabRecycler<T>(pair.Value, parentTransform, spawner);
            }
        }

        public T Get(TKey key) => this.indexedPrefabs[key].Get();
        public void Recycle(TKey key, object o) => this.Recycle(key, (T)o);
        /// <summary>
        /// Deactivates the object and keeps it for the next Get of the key. Ignores an object that is already in the
        /// pool of any key.
        /// </summary>
        public void Recycle(TKey key, T t)
        {
            if (!this.Holds(t))
            {
                this.indexedPrefabs[key].Recycle(t);
            }
        }
        internal void Recycle(TKey key, T t, Action<T> beforeDeactivate)
        {
            if (!this.Holds(t))
            {
                this.indexedPrefabs[key].Recycle(t, beforeDeactivate);
            }
        }
        internal bool Holds(T t)
        {
            foreach (var recycler in this.indexedPrefabs.Values)
            {
                if (recycler.Holds(t))
                {
                    return true;
                }
            }
            return false;
        }
        /// <inheritdoc cref="PrefabRecycler{T}.Contains"/>
        public bool Contains(TKey key, T t) => this.indexedPrefabs[key].Contains(t);
        /// <inheritdoc cref="PrefabRecycler{T}.Clear"/>
        public void Clear()
        {
            foreach (var recycler in this.indexedPrefabs.Values)
            {
                recycler.Clear();
            }
        }
    }
}
