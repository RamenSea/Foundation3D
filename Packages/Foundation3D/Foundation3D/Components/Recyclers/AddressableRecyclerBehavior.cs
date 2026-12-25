#nullable enable
using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Cysharp.Threading.Tasks.Triggers;
using RamenSea.Foundation.Extensions;
using RamenSea.Foundation.General;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using RamenSea.Foundation3D.Extensions;
using RamenSea.Foundation3D.Services.Context;

namespace RamenSea.Foundation3D.Components.Recyclers {

    public interface IAddressableRecycler {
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
    public class AddressableRecycler<T>: IAddressableRecycler where T: MonoBehaviour {
        public Transform? parentTransform { get; set; }
        public Spawner? spawner { get; set; }
        public readonly AssetReference reference;
        public T? prefab { get; private set; }

        private readonly RecyclerPool<AddressableRecyclerObject> pool = new();
        // The current load, also after it is complete. All callers share it. Release removes it.
        private UniTaskCompletionSource? prefabLoad;
        private AsyncOperationHandle<GameObject> handle;
        // The component that made this recycler, if any.
        internal MonoBehaviour? owner;

        public AddressableRecycler(AssetReference reference, Transform? parentTransform = null,
            Spawner? spawner = null) {
            this.spawner = spawner;
            this.parentTransform = parentTransform;
            this.reference = reference;
        }
        /// <summary>
        /// Returns an active object below parentTransform, with the local position, rotation and scale of the prefab.
        /// It loads the prefab first if necessary.
        /// </summary>
        /// <param name="cancellationToken">If it is canceled during the load, Get makes no object and throws
        /// OperationCanceledException when the load ends. The load continues for other callers.</param>
        public async UniTask<AddressableRecyclerObject> Get(CancellationToken cancellationToken = default) {
            cancellationToken.ThrowIfCancellationRequested();
            var spawnDelay = 0f;
            if (this.prefab == null) {
                var loadTime = Time.time;
                try {
                    await this.LoadPrefabAsync();
                } catch (Exception) when (cancellationToken.IsCancellationRequested) {
                    // The next line throws the cancellation instead of the load error.
                }
                cancellationToken.ThrowIfCancellationRequested();
                spawnDelay = Time.time - loadTime;
            }
            var loaded = this.prefab;
            if (loaded == null) {
                // Another caller that waited for the same load released this recycler.
                throw new OperationCanceledException();
            }

            var o = this.pool.Take(loaded.transform, this.parentTransform);
            if (o == null) {
                var m = this.spawner != null
                    ? this.spawner.Spawn(loaded, this.parentTransform)
                    : loaded.Instantiate(this.parentTransform);
                o = m as AddressableRecyclerObject ?? m.gameObject.AddGetComponent<AddressableRecyclerObject>();
                o.script = m;
                o.assetReference = this.reference;
                _ = Addressables.ResourceManager.Acquire(this.handle);
                o.asset = this.handle;
                o.gameObject.SetActive(true); // the prefab can be inactive
                o.ReleaseAssetIfNeverActive();
            }

            o.spawnedDelay = spawnDelay;
            return o;
        }

        /// <summary>
        /// Loads the prefab once. After an error, the next call tries again.
        /// </summary>
        public UniTask LoadPrefabAsync() {
            var load = this.prefabLoad;
            if (load == null) {
                load = this.prefabLoad = new UniTaskCompletionSource();
                this.RunLoad(load).Forget();
            }
            return load.Task;
        }
        private async UniTaskVoid RunLoad(UniTaskCompletionSource load) {
            try {
                var operation = this.handle = Addressables.LoadAssetAsync<GameObject>(this.reference);
                await operation.Task;
                if (this.prefabLoad != load) {
                    return; // Release ended this load and released the handle.
                }
                if (this.owner is not null && this.owner == null) {
                    // The owner was never active, and the load ended before its destroy trigger ran.
                    this.Release();
                    return;
                }
                if (operation.Status != AsyncOperationStatus.Succeeded || operation.Result == null) {
                    throw operation.OperationException ?? new BaseFoundationException($"Failed to load addressable {this.reference}");
                }
                var component = operation.Result.GetComponent<T>();
                if (component == null) {
                    throw new BaseFoundationException($"Addressable {this.reference} has no {typeof(T).Name} on its root");
                }
                this.prefab = component;
                load.TrySetResult();
            } catch (Exception e) {
                if (this.prefabLoad != load) {
                    return;
                }
                this.ReleaseHandle();
                this.prefabLoad = null;
                load.TrySetException(e);
            }
        }
        public void Recycle(object o) {
            var castedObj = o as AddressableRecyclerObject;
            if (castedObj == null) {
                var mono = o as MonoBehaviour;
                if (mono == null) {
                    throw new BaseFoundationException("Can not recycle this object");
                }

                castedObj = mono.gameObject.GetComponent<AddressableRecyclerObject>();
                if (castedObj == null) {
                    throw new BaseFoundationException("Can not recycle this object");
                }
            }
            this.Recycle(castedObj);
        }
        /// <summary>
        /// Deactivates the object and keeps it for the next Get. Ignores an object that is already in the pool.
        /// </summary>
        public void Recycle(AddressableRecyclerObject obj) => this.pool.Add(obj);
        /// <summary>
        /// True if the object is in the pool, which means that it is not in use.
        /// </summary>
        public bool Contains(AddressableRecyclerObject obj) => this.pool.Contains(obj);
        /// <summary>
        /// Destroys the objects in the pool, cancels a load and releases the prefab. The asset stays loaded until the
        /// objects in use are destroyed too. A later Get loads the prefab again.
        /// </summary>
        public void Release() {
            this.pool.Clear();
            var load = this.prefabLoad;
            this.prefabLoad = null;
            this.prefab = null;
            this.ReleaseHandle();
            load?.TrySetCanceled();
        }
        private void ReleaseHandle() {
            // Clear the field first. A second release could take the reference of another owner of the asset.
            var released = this.handle;
            this.handle = default;
            if (released.IsValid()) {
                Addressables.Release(released);
            }
        }
    }
    /// <summary>
    /// Loads and reuses addressable prefabs. It releases them when it is destroyed.
    /// </summary>
    public class AddressableRecyclerBehavior: MonoBehaviour, IRecycler {
        [SerializeField] protected Transform? defaultTransform;

        private readonly Dictionary<string, IAddressableRecycler> indexedRecyclers = new();
        private bool hasDestroyTrigger;
        // Set late, or not at all, if this object was never active, so isGone also checks for null.
        private bool isDestroyed;
        private bool isGone => this.isDestroyed || this == null;
        private Spawner? _spawner;
        /// <summary>
        /// Creates and injects the prefabs. Without it, the recycler does not inject them.
        /// Set it in the Inject of a subclass, or of a component that uses this recycler.
        /// </summary>
        public Spawner? spawner {
            get => this._spawner;
            set {
                this._spawner = value;
                foreach (var recycler in this.indexedRecyclers.Values) {
                    recycler.spawner = value;
                }
            }
        }

        // Empty, so that a subclass can call base.Awake.
        protected virtual void Awake() { }

        private IAddressableRecycler For<T>(AssetReference key) where T: MonoBehaviour {
            if (this.isGone) {
                throw new OperationCanceledException("The recycler is destroyed");
            }
            if (!this.hasDestroyTrigger && !this.gameObject.activeInHierarchy) {
                this.hasDestroyTrigger = true;
                // The trigger of UniTask also works for an object that is never active. OnDestroy does not.
                this.GetAsyncDestroyTrigger().CancellationToken.Register(this.ReleaseAll);
            }
            var r = this.indexedRecyclers.GetNullable(key.AssetGUID);
            if (r == null) {
                r = new AddressableRecycler<T>(key, this.defaultTransform, this.spawner) { owner = this };
                this.indexedRecyclers[key.AssetGUID] = r;
            }
            return r;
        }
        /// <summary>
        /// Sets the parent of the objects that Get returns from now on.
        /// </summary>
        public void SetParent<T>(AssetReference key, Transform parent) where T: MonoBehaviour {
            this.For<T>(key).parentTransform = parent;
        }
        /// <summary>
        /// Loads the prefab, so that the first Get does not wait. It makes no object.
        /// </summary>
        public UniTask Preload<T>(AssetReference key) where T: MonoBehaviour => this.For<T>(key).LoadPrefabAsync();
        /// <summary>
        /// Returns an active object with the local position, rotation and scale of the prefab. It loads the prefab
        /// first if necessary. It throws OperationCanceledException if this recycler is destroyed during the load.
        /// </summary>
        /// <param name="key">The prefab</param>
        /// <param name="cancellationToken">Usually the destroyCancellationToken of the caller. If it is canceled during
        /// the load, Get makes no object and throws OperationCanceledException when the load ends.</param>
        public async UniTask<T> Get<T>(AssetReference key, CancellationToken cancellationToken = default) where T: MonoBehaviour {
            var r = this.For<T>(key);
            var o = await r.Get(cancellationToken);
            var component = o.script as T;
            if (component == null) {
                component = o.GetComponent<T>();
            }
            if (component == null) {
                r.Recycle(o);
                throw new BaseFoundationException($"Recycled object for {key.AssetGUID} has no {typeof(T).Name}");
            }
            o.script = component;
            o.recycler = this;
            o.OnGet();
            return component;
        }
        public void Recycle(object o) {
            var aro = o as AddressableRecyclerObject;
            if (aro == null && o is MonoBehaviour mono) {
                aro = mono.GetComponent<AddressableRecyclerObject>();
            }
            if (aro == null) {
                throw new BaseFoundationException("Can not recycle this object");
            }
            this.Recycle(aro);
        }
        /// <summary>
        /// Deactivates the object and keeps it for the next Get. Ignores an object that is already in the pool.
        /// If this recycler is destroyed, it destroys the object.
        /// </summary>
        public void Recycle(AddressableRecyclerObject t) {
            if (t == null) {
                throw new BaseFoundationException("Can not recycle a destroyed object");
            }
            if (this.isGone) {
                Destroy(t.gameObject);
                return;
            }
            IAddressableRecycler? r = t.assetReference == null ? null : this.indexedRecyclers.GetNullable(t.assetReference.AssetGUID);
            if (r == null) {
                Debug.LogWarning($"{t.name} does not belong to this recycler; deactivating it instead", t);
                t.gameObject.SetActive(false);
                return;
            }
            if (r.Contains(t)) {
                return;
            }
            this.OnRecycle(t);
            t.OnRecycle();
            r.Recycle(t);
        }
        /// <summary>
        /// Runs before the object is deactivated.
        /// </summary>
        protected virtual void OnRecycle(AddressableRecyclerObject t) { }
        protected virtual void Reset() {
            this.defaultTransform = this.transform;
        }
        protected virtual void OnDestroy() => this.ReleaseAll();
        private void ReleaseAll() {
            this.isDestroyed = true;
            foreach (var pair in this.indexedRecyclers) {
                pair.Value.Release();
            }
            this.indexedRecyclers.Clear();
        }
    }
}
