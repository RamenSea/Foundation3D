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
                if (this._prefabRecycler == null)
                {
                    this._prefabRecycler = new PrefabRecycler<T>(this.prefab, this.parentingTransform, this.spawner);
                    this.EndWithOwner();
                }
                return this._prefabRecycler;
            }
        }
        public T Get()
        {
            this.ThrowIfGone();
            var t = this.prefabRecycler.Get();
            t.recycler = this;
            return t;
        }
        protected virtual void Reset()
        {
            this.parentingTransform = this.transform;
        }
        public void Recycle(object o) => this.Recycle((T)o);
        /// <summary>
        /// Deactivates the object and keeps it for the next Get. Ignores an object that is already in the pool.
        /// If this recycler is destroyed, it destroys the object. Throws for an object of a different recycler. An
        /// object with no recycler then belongs to this one.
        /// </summary>
        public void Recycle(T t)
        {
            if (this.DestroyIfGone(t) || this.prefabRecycler.Contains(t))
            {
                return;
            }
            this.NeedAlive(t);
            if (t.recycler == null)
            {
                t.recycler = this;
            }
            else
            {
                this.NeedOwner(t, t.recycler);
            }
            this.prefabRecycler.Recycle(t, this._onRecycle ??= this.OnRecycle);
        }
        private Action<T>? _onRecycle;
        /// <summary>
        /// Runs before the object is deactivated.
        /// </summary>
        protected virtual void OnRecycle(T t) { }
        private protected override void ClearPool() => this._prefabRecycler?.Clear();
        private protected override void SetPoolSpawner(Spawner? value)
        {
            this._prefabRecycler?.spawner = value;
        }
    }
}
