using RamenSea.Foundation.General;
using RamenSea.Foundation3D.Services.Context;
using UnityEngine;

namespace RamenSea.Foundation3D.Components.Recyclers {
    /// <summary>
    /// The most basic recycler component. It reuses the instances of one prefab.
    /// </summary>
    /// <typeparam name="T">The component on the root of the prefab</typeparam>
    public class RecyclerBehavior<T>: MonoBehaviour, ITypedRecycler<T> where T: MonoBehaviour, IRecyclableObject {
        [SerializeField] protected T prefab;
        [SerializeField] protected Transform parentingTransform;

        private PrefabRecycler<T> _prefabRecycler;
        // Made on first use, because another component can call Get before the Awake of this one.
        protected PrefabRecycler<T> prefabRecycler {
            get {
                if (this._prefabRecycler == null) {
                    this._prefabRecycler = new PrefabRecycler<T>(this.prefab, this.parentingTransform, this._spawner);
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
        public T Get() {
            var t = this.prefabRecycler.Get();
            t.recycler = this;
            return t;
        }
        protected virtual void Reset() {
            this.parentingTransform = this.transform;
        }
        public void Recycle(object o) => this.Recycle((T) o);
        /// <summary>
        /// Deactivates the object and keeps it for the next Get. Ignores an object that is already in the pool.
        /// If this recycler is destroyed, it destroys the object.
        /// </summary>
        public void Recycle(T t) {
            if (this.isGone) {
                if (t != null) {
                    Destroy(t.gameObject);
                }
                return;
            }
            if (this.prefabRecycler.Contains(t)) {
                return;
            }
            if (t == null) {
                throw new BaseFoundationException("Can not recycle a destroyed object");
            }
            this.OnRecycle(t);
            this.prefabRecycler.Recycle(t);
        }
        /// <summary>
        /// Runs before the object is deactivated.
        /// </summary>
        protected virtual void OnRecycle(T t) { }
        protected virtual void OnDestroy() {
            this.isDestroyed = true;
            this._prefabRecycler?.Clear();
        }
    }
}
