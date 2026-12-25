using Cysharp.Threading.Tasks.Triggers;
using JetBrains.Annotations;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace RamenSea.Foundation3D.Components.Recyclers {
    public class AddressableRecyclerObject: MonoBehaviour {
        public AssetReference assetReference { internal set; get; }
        public IRecycler recycler { internal set; get; }
        /// <summary>
        /// The seconds of game time (Time.time) that Get waited for the prefab to load. It follows Time.timeScale, so it
        /// is 0 while the game is paused. It is also 0 if the prefab was loaded already.
        /// </summary>
        public float spawnedDelay { internal set; get; }
        [CanBeNull] internal MonoBehaviour script;
        // Keeps the asset loaded while this object exists, because the object can outlive its recycler.
        internal AsyncOperationHandle<GameObject> asset;

        public void Recycle() => RecyclerErrors.NeedRecycler(this.recycler, this).Recycle(this);
        /// <summary>
        /// Runs at the end of each Get of an AddressableRecyclerBehavior, after OnEnable.
        /// A plain AddressableRecycler does not call it.
        /// </summary>
        public virtual void OnGet() {}
        /// <summary>
        /// Runs before an AddressableRecyclerBehavior puts the object in its pool.
        /// A plain AddressableRecycler does not call it.
        /// </summary>
        public virtual void OnRecycle() {}
        internal void ReleaseAssetIfNeverActive() {
            if (!this.gameObject.activeInHierarchy) {
                // The trigger of UniTask also works for an object that is never active. OnDestroy does not.
                this.GetAsyncDestroyTrigger().CancellationToken.Register(this.ReleaseAsset);
            }
        }
        /// <summary>
        /// Releases the asset. A subclass that overrides it must call base.
        /// </summary>
        protected virtual void OnDestroy() => this.ReleaseAsset();
        private void ReleaseAsset() {
            // Clear the field first, because OnDestroy and the trigger can both run.
            var released = this.asset;
            this.asset = default;
            if (released.IsValid()) {
                Addressables.Release(released);
            }
        }
    }
}
