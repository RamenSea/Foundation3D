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
        void Recycle(object o);
    }
    public interface ITypedRecycler<T> : IRecycler
    {
        T Get();
    }
    public interface IRecyclableObject
    {
        IRecycler? recycler { get; set; }
        void Recycle() => RecyclerErrors.NeedRecycler(recycler, this).Recycle(this);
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
            _make = Make;
            this.prefab = prefab;
            this.parentTransform = parentTransform;
            this.spawner = spawner;
        }
        /// <summary>
        /// Returns an active object below parentTransform, with the local position, rotation and scale of the prefab.
        /// </summary>
        public T Get() => _pool.Get(prefab, parentTransform, _make);
        private T Make(T from) => spawner != null
            ? spawner.Spawn(from, parentTransform)
            : from.Instantiate(parentTransform);
        public void Recycle(object o) => Recycle((T)o);
        /// <summary>
        /// Deactivates the object and keeps it for the next Get. Ignores an object that is already in the pool.
        /// </summary>
        public void Recycle(T t) => _pool.Add(t);
        internal void Recycle(T t, Action<T> beforeDeactivate) => _pool.Add(t, beforeDeactivate);
        /// <summary>
        /// True if the object is in the pool, which means that it is not in use.
        /// </summary>
        public bool Contains(T t) => _pool.Contains(t);
        internal bool Holds(T t) => _pool.Holds(t);
        /// <summary>
        /// Destroys the objects in the pool. It does not change the objects in use.
        /// </summary>
        public void Clear() => _pool.Clear();
    }


    public interface IKeyedRecycler<TKey>
    {
        void Recycle(TKey key, object o);
    }
    public interface ITypedKeyedRecycler<TKey, T> : IKeyedRecycler<TKey>
    {
        T Get(TKey key);
    }
    public interface IKeyedRecyclableObject<TKey>
    {
        TKey recyclerKey { get; }
        IKeyedRecycler<TKey>? recycler { get; set; }
        void Recycle() => RecyclerErrors.NeedRecycler(recycler, this).Recycle(recyclerKey, this);
    }
    /// <summary>
    /// Reuses the instances of several prefabs, with one PrefabRecycler for each key.
    /// </summary>
    public class KeyedPrefabRecycler<TKey, T> : ITypedKeyedRecycler<TKey, T> where TKey : notnull where T : MonoBehaviour
    {
        private Transform? _parentTransform;
        public Transform? parentTransform
        {
            get => _parentTransform;
            set
            {
                _parentTransform = value;
                foreach (var recycler in indexedPrefabs.Values)
                {
                    recycler.parentTransform = value;
                }
            }
        }
        private Spawner? _spawner;
        public Spawner? spawner
        {
            get => _spawner;
            set
            {
                _spawner = value;
                foreach (var recycler in indexedPrefabs.Values)
                {
                    recycler.spawner = value;
                }
            }
        }
        public readonly Dictionary<TKey, PrefabRecycler<T>> indexedPrefabs = new();

        public KeyedPrefabRecycler(Dictionary<TKey, T> indexedPrefabs, Transform? parentTransform = null,
            Spawner? spawner = null)
        {
            _parentTransform = parentTransform;
            _spawner = spawner;
            foreach (var pair in indexedPrefabs)
            {
                this.indexedPrefabs[pair.Key] = new PrefabRecycler<T>(pair.Value, parentTransform, spawner);
            }
        }

        public T Get(TKey key) => indexedPrefabs[key].Get();
        public void Recycle(TKey key, object o) => Recycle(key, (T)o);
        /// <summary>
        /// Deactivates the object and keeps it for the next Get of the key. Ignores an object that is already in the
        /// pool of any key.
        /// </summary>
        public void Recycle(TKey key, T t)
        {
            if (!Holds(t))
            {
                indexedPrefabs[key].Recycle(t);
            }
        }
        internal void Recycle(TKey key, T t, Action<T> beforeDeactivate)
        {
            if (!Holds(t))
            {
                indexedPrefabs[key].Recycle(t, beforeDeactivate);
            }
        }
        internal bool Holds(T t)
        {
            foreach (var recycler in indexedPrefabs.Values)
            {
                if (recycler.Holds(t))
                {
                    return true;
                }
            }
            return false;
        }
        /// <inheritdoc cref="PrefabRecycler{T}.Contains"/>
        public bool Contains(TKey key, T t) => indexedPrefabs[key].Contains(t);
        /// <inheritdoc cref="PrefabRecycler{T}.Clear"/>
        public void Clear()
        {
            foreach (var recycler in indexedPrefabs.Values)
            {
                recycler.Clear();
            }
        }
    }
}
