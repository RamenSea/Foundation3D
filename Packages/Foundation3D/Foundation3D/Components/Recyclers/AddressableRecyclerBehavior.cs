#nullable enable
using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using RamenSea.Foundation.Extensions;
using RamenSea.Foundation.General;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using RamenSea.Foundation3D.Extensions;
using RamenSea.Foundation3D.Services.Context;

namespace RamenSea.Foundation3D.Components.Recyclers
{

    public interface IAddressableRecycler
    {
        public UniTask<AddressableRecyclerObject> Get(CancellationToken cancellationToken = default);
        public Transform? parentTransform { get; set; }
        public Spawner? spawner { get; set; }
        public UniTask LoadPrefabAsync();
        public void Recycle(AddressableRecyclerObject obj);
        public bool Contains(AddressableRecyclerObject obj);
        public void Release();
    }
    /// <summary>
    /// Reuses the instances of one addressable prefab. It does not set the recycler property of an object, so give
    /// objects back with Recycle on this class.
    /// </summary>
    public class AddressableRecycler<T> : IAddressableRecycler where T : Component
    {
        public Transform? parentTransform { get; set; }
        public Spawner? spawner { get; set; }
        public readonly AssetReference reference;
        public T? prefab { get; private set; }

        private readonly RecyclerPool<AddressableRecyclerObject> _pool = new();
        private readonly Func<T, AddressableRecyclerObject> _make;
        // The current load, also after it is complete. All callers share it. Release removes it.
        private UniTaskCompletionSource? _prefabLoad;
        private AsyncOperationHandle<GameObject> _handle;
        // The component that made this recycler, if any.
        internal MonoBehaviour? _owner;

        public AddressableRecycler(AssetReference reference, Transform? parentTransform = null,
            Spawner? spawner = null)
        {
            this._make = this.Make;
            this.spawner = spawner;
            this.parentTransform = parentTransform;
            this.reference = reference;
        }
        /// <summary>
        /// Returns an active object below parentTransform, with the local position, rotation and scale of the prefab.
        /// It loads the prefab first if necessary.
        /// </summary>
        /// <param name="cancellationToken">If it is canceled during the load, Get makes no object and throws
        /// OperationCanceledException at once, on the main thread. The load continues for other callers.</param>
        public async UniTask<AddressableRecyclerObject> Get(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var spawnDelay = 0f;
            if (this.prefab == null)
            {
                var loadTime = Time.time;
                try
                {
                    await this.LoadPrefabAsync().AttachExternalCancellation(cancellationToken);
                }
                finally
                {
                    await UniTask.SwitchToMainThread();
                }
                spawnDelay = Time.time - loadTime;
            }
            var loaded = this.prefab;
            if (loaded == null)
            {
                // Another caller that waited for the same load released this recycler.
                throw new OperationCanceledException();
            }

            var o = this._pool.Get(loaded, this.parentTransform, this._make);
            o.spawnedDelay = spawnDelay;
            return o;
        }
        private AddressableRecyclerObject Make(T from)
        {
            var m = this.spawner != null
                ? this.spawner.Spawn(from, this.parentTransform)
                : from.Instantiate(this.parentTransform);
            var o = m.gameObject.AddGetComponent<AddressableRecyclerObject>();
            o._script = m;
            o.assetReference = this.reference;
            _ = Addressables.ResourceManager.Acquire(this._handle);
            o._asset = this._handle;
            o.gameObject.SetActive(true); // the prefab can be inactive
            NeverActive.OnDestroy(o, o.ReleaseAsset);
            return o;
        }

        /// <summary>
        /// Loads the prefab once. After an error, the next call tries again.
        /// </summary>
        public UniTask LoadPrefabAsync()
        {
            var load = this._prefabLoad;
            if (load == null)
            {
                load = this._prefabLoad = new UniTaskCompletionSource();
                this.RunLoad(load).Forget();
            }
            return load.Task;
        }
        private async UniTaskVoid RunLoad(UniTaskCompletionSource load)
        {
            try
            {
                var operation = this._handle = Addressables.LoadAssetAsync<GameObject>(this.reference);
                await operation.Task;
                if (this._prefabLoad != load)
                {
                    return; // Release ended this load and released the handle.
                }
                if (this._owner is not null && this._owner == null)
                {
                    // The owner was never active, and the load ended before its destroy trigger ran.
                    this.Release();
                    return;
                }
                if (operation.Status != AsyncOperationStatus.Succeeded || operation.Result == null)
                {
                    throw operation.OperationException ?? new BaseFoundationException($"Failed to load addressable {this.reference}");
                }
                var component = operation.Result.GetComponent<T>();
                if (component == null)
                {
                    throw new BaseFoundationException($"Addressable {this.reference} has no {typeof(T).Name} on its root");
                }
                this.prefab = component;
                load.TrySetResult();
            }
            catch (Exception e)
            {
                if (this._prefabLoad != load)
                {
                    return;
                }
                AddressableRecyclerObject.ReleaseOnce(ref this._handle);
                this._prefabLoad = null;
                load.TrySetException(e);
            }
        }
        public void Recycle(object o)
        {
            this.Recycle(AddressableRecyclerObject.Of(o));
        }
        /// <summary>
        /// Deactivates the object and keeps it for the next Get. Ignores an object that is already in the pool.
        /// </summary>
        public void Recycle(AddressableRecyclerObject obj) => this._pool.Add(obj);
        internal void Recycle(AddressableRecyclerObject obj, Action<AddressableRecyclerObject> beforeDeactivate) =>
            this._pool.Add(obj, beforeDeactivate);
        internal void RunOnGet(AddressableRecyclerObject obj) => this._pool.RunInGet(obj, static o => o.OnGet());
        /// <summary>
        /// True if the object is in the pool, which means that it is not in use.
        /// </summary>
        public bool Contains(AddressableRecyclerObject obj) => this._pool.Contains(obj);
        /// <summary>
        /// Destroys the objects in the pool, cancels a load and releases the prefab. The asset stays loaded until the
        /// objects in use are destroyed too. A later Get loads the prefab again.
        /// </summary>
        public void Release()
        {
            this._pool.Clear();
            var load = this._prefabLoad;
            this._prefabLoad = null;
            this.prefab = null;
            AddressableRecyclerObject.ReleaseOnce(ref this._handle);
            load?.TrySetCanceled();
        }
    }
    /// <summary>
    /// Loads and reuses addressable prefabs. It releases them when it is destroyed.
    /// </summary>
    public class AddressableRecyclerBehavior : RecyclerComponent, IRecycler
    {
        [SerializeField] protected Transform? defaultTransform;

        private readonly Dictionary<string, AddressableRecycler<Transform>> _indexedRecyclers = new();
        private AddressableRecycler<Transform> For(AssetReference key)
        {
            if (this.isGone)
            {
                throw new OperationCanceledException("The recycler is destroyed");
            }
            if (this._indexedRecyclers.Count == 0)
            {
                this.EndWithOwner();
            }
            var r = this._indexedRecyclers.GetNullable(key.AssetGUID);
            if (r == null)
            {
                r = new AddressableRecycler<Transform>(key, this.defaultTransform, this.spawner) { _owner = this };
                this._indexedRecyclers[key.AssetGUID] = r;
            }
            return r;
        }
        /// <summary>
        /// Sets the parent of the objects that Get returns from now on.
        /// </summary>
        public void SetParent<T>(AssetReference key, Transform? parent) where T : MonoBehaviour
        {
            this.For(key).parentTransform = parent;
        }
        /// <summary>
        /// Loads the prefab, so that the first Get does not wait. It makes no object, and it does not check that the
        /// prefab has a T. Get does that.
        /// </summary>
        public UniTask Preload<T>(AssetReference key) where T : MonoBehaviour => this.For(key).LoadPrefabAsync();
        /// <summary>
        /// Returns an active object with the local position, rotation and scale of the prefab. It loads the prefab
        /// first if necessary. It throws OperationCanceledException if this recycler is destroyed, also during the
        /// load, and BaseFoundationException if the root of the prefab has no T.
        /// </summary>
        /// <param name="key">The prefab</param>
        /// <param name="cancellationToken">Usually the destroyCancellationToken of the caller. If it is canceled during
        /// the load, Get makes no object and throws OperationCanceledException at once, on the main thread.</param>
        public async UniTask<T> Get<T>(AssetReference key, CancellationToken cancellationToken = default)
            where T : MonoBehaviour
        {
            var r = this.For(key);
            var o = await r.Get(cancellationToken);
            var component = o._script as T;
            if (component == null)
            {
                component = o.GetComponent<T>();
            }
            if (component == null)
            {
                r.Recycle(o);
                throw new BaseFoundationException($"Addressable {key} has no {typeof(T).Name} on its root");
            }
            o._script = component;
            o.recycler = this;
            r.RunOnGet(o);
            return component;
        }
        public void Recycle(object o)
        {
            this.Recycle(AddressableRecyclerObject.Of(o));
        }
        /// <summary>
        /// Deactivates the object and keeps it for the next Get. Ignores an object that is already in the pool.
        /// If this recycler is destroyed, it destroys the object. Throws for an object of a different recycler, or
        /// of none.
        /// </summary>
        public void Recycle(AddressableRecyclerObject t)
        {
            if (this.DestroyIfGone(t))
            {
                return;
            }
            this.NeedAlive(t);
            this.NeedOwner(t, t.recycler);
            this._indexedRecyclers[t.assetReference!.AssetGUID].Recycle(t, this._onRecycle ??= this.RunHooks);
        }
        private Action<AddressableRecyclerObject>? _onRecycle;
        private void RunHooks(AddressableRecyclerObject t)
        {
            this.OnRecycle(t);
            t.OnRecycle();
        }
        /// <summary>
        /// Runs before the object is deactivated.
        /// </summary>
        protected virtual void OnRecycle(AddressableRecyclerObject t) { }
        protected virtual void Reset()
        {
            this.defaultTransform = this.transform;
        }
        private protected override void SetPoolSpawner(Spawner? value)
        {
            foreach (var recycler in this._indexedRecyclers.Values)
            {
                recycler.spawner = value;
            }
        }
        private protected override void ClearPool()
        {
            foreach (var recycler in this._indexedRecyclers.Values)
            {
                recycler.Release();
            }
            this._indexedRecyclers.Clear();
        }
    }
}
