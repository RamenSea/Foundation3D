#nullable enable
using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using RamenSea.Foundation.Extensions;
using RamenSea.Foundation.General;
using RamenSea.Foundation3D.Extensions;
using RamenSea.Foundation3D.Services.Context;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace RamenSea.Foundation3D.Components.Recyclers
{

    public interface IAddressableRecycler
    {
        UniTask<AddressableRecyclerObject> Get(CancellationToken cancellationToken = default);
        Transform? parentTransform { get; set; }
        Spawner? spawner { get; set; }
        UniTask LoadPrefabAsync();
        void Recycle(AddressableRecyclerObject obj);
        bool Contains(AddressableRecyclerObject obj);
        void Release();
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
            _make = Make;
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
            if (prefab == null)
            {
                var loadTime = Time.time;
                try
                {
                    await LoadPrefabAsync().AttachExternalCancellation(cancellationToken);
                }
                finally
                {
                    await UniTask.SwitchToMainThread();
                }
                spawnDelay = Time.time - loadTime;
            }
            var loaded = prefab;
            if (loaded == null)
            {
                // Another caller that waited for the same load released this recycler.
                throw new OperationCanceledException();
            }

            var o = _pool.Get(loaded, parentTransform, _make);
            o.spawnedDelay = spawnDelay;
            return o;
        }
        private AddressableRecyclerObject Make(T from)
        {
            var m = spawner != null
                ? spawner.Spawn(from, parentTransform)
                : from.Instantiate(parentTransform);
            var o = m.gameObject.AddGetComponent<AddressableRecyclerObject>();
            o._script = m;
            o.assetReference = reference;
            _ = Addressables.ResourceManager.Acquire(_handle);
            o._asset = _handle;
            o.gameObject.SetActive(true); // the prefab can be inactive
            NeverActive.OnDestroy(o, o.ReleaseAsset);
            return o;
        }

        /// <summary>
        /// Loads the prefab once. After an error, the next call tries again.
        /// </summary>
        public UniTask LoadPrefabAsync()
        {
            var load = _prefabLoad;
            if (load == null)
            {
                load = _prefabLoad = new UniTaskCompletionSource();
                RunLoad(load).Forget();
            }
            return load.Task;
        }
        private async UniTaskVoid RunLoad(UniTaskCompletionSource load)
        {
            try
            {
                var operation = _handle = Addressables.LoadAssetAsync<GameObject>(reference);
                await operation.Task;
                if (_prefabLoad != load)
                {
                    return; // Release ended this load and released the handle.
                }
                if (_owner is not null && _owner == null)
                {
                    // The owner was never active, and the load ended before its destroy trigger ran.
                    Release();
                    return;
                }
                if (operation.Status != AsyncOperationStatus.Succeeded || operation.Result == null)
                {
                    throw operation.OperationException ?? new BaseFoundationException($"Failed to load addressable {reference}");
                }
                var component = operation.Result.GetComponent<T>();
                if (component == null)
                {
                    throw new BaseFoundationException($"Addressable {reference} has no {typeof(T).Name} on its root");
                }
                prefab = component;
                load.TrySetResult();
            }
            catch (Exception e)
            {
                if (_prefabLoad != load)
                {
                    return;
                }
                AddressableRecyclerObject.ReleaseOnce(ref _handle);
                _prefabLoad = null;
                load.TrySetException(e);
            }
        }
        public void Recycle(object o)
        {
            Recycle(AddressableRecyclerObject.Of(o));
        }
        /// <summary>
        /// Deactivates the object and keeps it for the next Get. Ignores an object that is already in the pool.
        /// </summary>
        public void Recycle(AddressableRecyclerObject obj) => _pool.Add(obj);
        internal void Recycle(AddressableRecyclerObject obj, Action<AddressableRecyclerObject> beforeDeactivate) =>
            _pool.Add(obj, beforeDeactivate);
        internal void RunOnGet(AddressableRecyclerObject obj) => _pool.RunInGet(obj, static o => o.OnGet());
        /// <summary>
        /// True if the object is in the pool, which means that it is not in use.
        /// </summary>
        public bool Contains(AddressableRecyclerObject obj) => _pool.Contains(obj);
        /// <summary>
        /// Destroys the objects in the pool, cancels a load and releases the prefab. The asset stays loaded until the
        /// objects in use are destroyed too. A later Get loads the prefab again.
        /// </summary>
        public void Release()
        {
            _pool.Clear();
            var load = _prefabLoad;
            _prefabLoad = null;
            prefab = null;
            AddressableRecyclerObject.ReleaseOnce(ref _handle);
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
            if (isGone)
            {
                throw new OperationCanceledException("The recycler is destroyed");
            }
            if (_indexedRecyclers.Count == 0)
            {
                EndWithOwner();
            }
            var r = _indexedRecyclers.GetNullable(key.AssetGUID);
            if (r == null)
            {
                r = new AddressableRecycler<Transform>(key, defaultTransform, spawner) { _owner = this };
                _indexedRecyclers[key.AssetGUID] = r;
            }
            return r;
        }
        /// <summary>
        /// Sets the parent of the objects that Get returns from now on.
        /// </summary>
        public void SetParent<T>(AssetReference key, Transform? parent) where T : MonoBehaviour
        {
            For(key).parentTransform = parent;
        }
        /// <summary>
        /// Loads the prefab, so that the first Get does not wait. It makes no object, and it does not check that the
        /// prefab has a T. Get does that.
        /// </summary>
        public UniTask Preload<T>(AssetReference key) where T : MonoBehaviour => For(key).LoadPrefabAsync();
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
            var r = For(key);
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
            Recycle(AddressableRecyclerObject.Of(o));
        }
        /// <summary>
        /// Deactivates the object and keeps it for the next Get. Ignores an object that is already in the pool.
        /// If this recycler is destroyed, it destroys the object. Throws for an object of a different recycler, or
        /// of none.
        /// </summary>
        public void Recycle(AddressableRecyclerObject t)
        {
            if (DestroyIfGone(t))
            {
                return;
            }
            NeedAlive(t);
            NeedOwner(t, t.recycler);
            _indexedRecyclers[t.assetReference!.AssetGUID].Recycle(t, _onRecycle ??= RunHooks);
        }
        private Action<AddressableRecyclerObject>? _onRecycle;
        private void RunHooks(AddressableRecyclerObject t)
        {
            OnRecycle(t);
            t.OnRecycle();
        }
        /// <summary>
        /// Runs before the object is deactivated.
        /// </summary>
        protected virtual void OnRecycle(AddressableRecyclerObject t) { }
        protected virtual void Reset()
        {
            defaultTransform = transform;
        }
        private protected override void SetPoolSpawner(Spawner? value)
        {
            foreach (var recycler in _indexedRecyclers.Values)
            {
                recycler.spawner = value;
            }
        }
        private protected override void ClearPool()
        {
            foreach (var recycler in _indexedRecyclers.Values)
            {
                recycler.Release();
            }
            _indexedRecyclers.Clear();
        }
    }
}
