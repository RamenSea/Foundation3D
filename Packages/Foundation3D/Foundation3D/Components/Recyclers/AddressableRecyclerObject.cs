#nullable enable
using RamenSea.Foundation.General;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace RamenSea.Foundation3D.Components.Recyclers
{
    public class AddressableRecyclerObject : MonoBehaviour
    {
        public AssetReference? assetReference { internal set; get; }
        public IRecycler? recycler { internal set; get; }
        /// <summary>
        /// The seconds of game time (Time.time) that Get waited for the prefab to load. It follows Time.timeScale, so it
        /// is 0 while the game is paused. It is also 0 if the prefab was loaded already.
        /// </summary>
        public float spawnedDelay { internal set; get; }
        internal Component? _script;
        // Keeps the asset loaded while this object exists, because the object can outlive its recycler.
        internal AsyncOperationHandle<GameObject> _asset;

        internal static AddressableRecyclerObject Of(object o)
        {
            if (o is AddressableRecyclerObject self)
            {
                return self;
            }
            if (o is Component component)
            {
                if (component == null)
                {
                    throw new BaseFoundationException("Can not recycle a destroyed object.");
                }
                if (component.TryGetComponent(out AddressableRecyclerObject found))
                {
                    return found;
                }
            }
            throw new BaseFoundationException($"Can not recycle {o ?? "null"}. It has no AddressableRecyclerObject.");
        }
        public void Recycle() => RecyclerErrors.NeedRecycler(this.recycler, this).Recycle(this);
        /// <summary>
        /// Runs at the end of each Get of an AddressableRecyclerBehavior, after OnEnable. Do not call Recycle here.
        /// A plain AddressableRecycler does not call it.
        /// </summary>
        public virtual void OnGet() { }
        /// <summary>
        /// Runs before an AddressableRecyclerBehavior puts the object in its pool.
        /// A plain AddressableRecycler does not call it.
        /// </summary>
        public virtual void OnRecycle() { }
        /// <summary>
        /// Releases the asset. A subclass that overrides it must call base.
        /// </summary>
        protected virtual void OnDestroy() => this.ReleaseAsset();
        internal void ReleaseAsset() => ReleaseOnce(ref this._asset);
        internal static void ReleaseOnce(ref AsyncOperationHandle<GameObject> handle)
        {
            // Clear the field first. A second release could take the reference of another owner of the asset.
            var released = handle;
            handle = default;
            if (released.IsValid())
            {
                Addressables.Release(released);
            }
        }
    }
}
