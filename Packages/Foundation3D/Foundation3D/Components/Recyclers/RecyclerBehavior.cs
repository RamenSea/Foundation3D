#nullable enable
using System;
using RamenSea.Foundation3D.Services.Context;
using UnityEngine;

namespace RamenSea.Foundation3D.Components.Recyclers
{
    /// <summary>
    /// The most basic recycler component. It reuses the instances of one prefab.
    /// </summary>
    /// <typeparam name="T">The component on the root of the prefab</typeparam>
    public class RecyclerBehavior<T> : RecyclerComponent, ITypedRecycler<T> where T : MonoBehaviour, IRecyclableObject
    {
        [SerializeField] protected T prefab = null!;
        [SerializeField] protected Transform? parentingTransform;

        private PrefabRecycler<T>? _prefabRecycler;
        // Made on first use, because another component can call Get before the Awake of this one.
        protected PrefabRecycler<T> prefabRecycler
        {
            get
            {
                if (_prefabRecycler == null)
                {
                    _prefabRecycler = new PrefabRecycler<T>(prefab, parentingTransform, spawner);
                    EndWithOwner();
                }
                return _prefabRecycler;
            }
        }
        public T Get()
        {
            ThrowIfGone();
            var t = prefabRecycler.Get();
            t.recycler = this;
            return t;
        }
        protected virtual void Reset()
        {
            parentingTransform = transform;
        }
        public void Recycle(object o) => Recycle((T)o);
        /// <summary>
        /// Deactivates the object and keeps it for the next Get. Ignores an object that is already in the pool.
        /// If this recycler is destroyed, it destroys the object. Throws for an object of a different recycler. An
        /// object with no recycler then belongs to this one.
        /// </summary>
        public void Recycle(T t)
        {
            if (DestroyIfGone(t) || prefabRecycler.Contains(t))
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
            prefabRecycler.Recycle(t, _onRecycle ??= OnRecycle);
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
    }
}
