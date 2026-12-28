#nullable enable
using RamenSea.Foundation.General;
using RamenSea.Foundation3D.Extensions;
using RamenSea.Foundation3D.Services.Context;
using UnityEngine;

namespace RamenSea.Foundation3D.Components.Recyclers {
    /// <summary>
    /// The base of all recycler components: the spawner, and what happens when the component is destroyed.
    /// </summary>
    public abstract class RecyclerComponent: MonoBehaviour {
        // Set late, or not at all, if this object was never active, so isGone also checks for null.
        private bool isDestroyed;
        private protected bool isGone => this.isDestroyed || this == null;
        private Spawner? _spawner;
        /// <summary>
        /// Creates and injects the prefabs. Without it, the recycler does not inject them.
        /// Set it in the Inject of a subclass, or of a component that uses this recycler.
        /// </summary>
        public Spawner? spawner {
            get => this._spawner;
            set {
                this._spawner = value;
                this.SetPoolSpawner(value);
            }
        }

        protected virtual void Awake() { }
        protected virtual void OnDestroy() => this.End();

        private protected abstract void SetPoolSpawner(Spawner? value);
        private protected abstract void ClearPool();
        /// <summary>
        /// Call it when the pool is made.
        /// </summary>
        private protected void EndWithOwner() => NeverActive.OnDestroy(this, this.End);
        private void End() {
            this.isDestroyed = true;
            this.ClearPool();
        }
        private protected void ThrowIfGone() {
            if (this.isGone) {
                throw new BaseFoundationException($"{this.GetType().Name} is destroyed, so it can not give out objects.");
            }
        }
        /// <summary>
        /// True if nothing is left to do for the object, because this recycler is destroyed.
        /// </summary>
        private protected bool DestroyIfGone(MonoBehaviour? t) {
            if (!this.isGone) {
                return false;
            }
            if (t != null) {
                t.gameObject.Destroy();
            }
            return true;
        }
    }
}
