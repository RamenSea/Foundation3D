#nullable enable
using System;
using System.Collections.Generic;
using NaughtyAttributes;
using RamenSea.Foundation3D.Services.Context;
using UnityEngine;

namespace RamenSea.Foundation3D.Components.Recyclers
{
    /// <summary>
    /// Reuses the instances of several prefabs. The recyclerKey of a prefab selects it in Get.
    /// </summary>
    public abstract class KeyedRecyclerBehavior<TKey, T> : RecyclerComponent, ITypedKeyedRecycler<TKey, T>
        where TKey : notnull where T : MonoBehaviour, IKeyedRecyclableObject<TKey>
    {
        [SerializeField] protected Transform? parentTransform;
        [SerializeField] protected T[] prefabs = null!;
#pragma warning disable CS0414 // Only the Editor reads it.
        [SerializeField] private string prefabResourceFolder = "";
#pragma warning restore CS0414

        private KeyedPrefabRecycler<TKey, T>? _prefabRecycler;
        // Made on first use, because another component can call Get before the Awake of this one.
        protected KeyedPrefabRecycler<TKey, T> prefabRecycler
        {
            get
            {
                if (_prefabRecycler == null)
                {
                    _prefabRecycler = new KeyedPrefabRecycler<TKey, T>(GetIndexedPrefabs(),
                        parentTransform != null ? parentTransform : transform, spawner);
                    EndWithOwner();
                }
                return _prefabRecycler;
            }
        }
        /// <summary>
        /// Runs on the first use of the recycler, which can be before Awake.
        /// </summary>
        protected virtual Dictionary<TKey, T> GetIndexedPrefabs()
        {
            var d = new Dictionary<TKey, T>();
            for (var i = 0; i < prefabs.Length; i++)
            {
                var prefab = prefabs[i];
                if (prefab == null)
                {
                    Debug.LogError($"{name} has no prefab in slot {i}", this);
                    continue;
                }
                if (d.TryGetValue(prefab.recyclerKey, out var other))
                {
                    Debug.LogError($"{name} has two prefabs with the key {prefab.recyclerKey}: {other.name} and " +
                        $"{prefab.name}. It uses {prefab.name}", this);
                }
                d[prefab.recyclerKey] = prefab;
            }
            return d;
        }
        public T Get(TKey key)
        {
            ThrowIfGone();
            var t = prefabRecycler.Get(key);
            t.recycler = this;
            return t;
        }
        public void Recycle(TKey key, object o)
        {
            Recycle(key, (T)o);
        }
        /// <summary>
        /// Deactivates the object and keeps it for the next Get of the key. Ignores an object that is already in the
        /// pool of any key.
        /// If this recycler is destroyed, it destroys the object. Throws for an object of a different recycler. An
        /// object with no recycler then belongs to this one.
        /// </summary>
        public void Recycle(TKey key, T t)
        {
            if (DestroyIfGone(t) || prefabRecycler.Holds(t))
            {
                return;
            }
            NeedAlive(t);
            if (t.recycler == null)
            {
                t.recycler = this;
            }
            else
            {
                NeedOwner(t, t.recycler);
            }
            prefabRecycler.Recycle(key, t, _onRecycle ??= OnRecycle);
        }
        private Action<T>? _onRecycle;
        /// <summary>
        /// Runs before the object is deactivated.
        /// </summary>
        protected virtual void OnRecycle(T t) { }
        private protected override void ClearPool() => _prefabRecycler?.Clear();
        private protected override void SetPoolSpawner(Spawner? value)
        {
            _prefabRecycler?.spawner = value;
        }
        protected virtual void Reset()
        {
            parentTransform = transform;
        }

#if UNITY_EDITOR
        [Button("Fetch Prefabs", EButtonEnableMode.Editor)]
        public void EditorFetchPrefabsFromResources()
        {
            var found = Resources.LoadAll<T>(prefabResourceFolder);
            if (found.Length == 0)
            {
                Debug.LogError($"Found no {typeof(T).Name} in Resources/{prefabResourceFolder}. " +
                    "The list did not change.", this);
                return;
            }
            UnityEditor.Undo.RecordObject(this, "Fetch Prefabs");
            prefabs = found;
        }
#endif
    }
}
