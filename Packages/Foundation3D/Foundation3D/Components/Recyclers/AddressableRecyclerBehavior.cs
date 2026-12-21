#nullable enable
using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using JetBrains.Annotations;
using RamenSea.Foundation.Extensions;
using RamenSea.Foundation.General;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using RamenSea.Foundation3D.Extensions;
using RamenSea.Foundation3D.Services.Context;

namespace RamenSea.Foundation3D.Components.Recyclers {

    public interface IAddressableRecycler {
        public UniTask<AddressableRecyclerObject> Get();
        public Transform? parentTransform { get; set; }
        public Spawner? spawner { get; set; }
        public UniTask LoadPrefabAsync();
        public void Recycle(AddressableRecyclerObject obj);
        public void Release();
    }
    public class AddressableRecycler<T>: IAddressableRecycler where T: MonoBehaviour {
        public Transform? parentTransform { get; set; }
        public readonly AssetReference reference;
        public T? prefab;
        private readonly Stack<AddressableRecyclerObject> stack;
        public UniTaskCompletionSource? prefabLoad;
        private AsyncOperationHandle<GameObject> handle;

        public Spawner? spawner { get; set; }
        private bool scriptIsAddressableRecyclerObject;
        public AddressableRecycler(AssetReference reference, Transform? parentTransform = null,
            Spawner? spawner = null) {
            this.spawner = spawner;
            this.parentTransform = parentTransform;
            this.reference = reference;
            this.prefab = null;
            this.prefabLoad = null;
            this.stack = new();
            this.scriptIsAddressableRecyclerObject = typeof(T).IsSubclassOf(typeof(AddressableRecyclerObject));
        }
        public async UniTask<AddressableRecyclerObject> Get() {
            AddressableRecyclerObject o;
            float spawnDelay = 0f;
            AddressableRecyclerObject? pooled = null;
            while (this.stack.Count > 0 && pooled == null) {
                var candidate = this.stack.Pop();
                if (candidate != null) {
                    pooled = candidate;
                }
            }
            if (pooled != null) {
                o = pooled;
                o.gameObject.SetActive(true);
            } else {
                if (this.prefab == null) {
                    var loadTime = Time.time;
                    await this.LoadPrefabAsync();
                    spawnDelay = Time.time - loadTime;
                }
                var m = this.spawner != null
                    ? this.spawner.Spawn(this.prefab!, this.parentTransform)
                    : this.prefab!.Instantiate(this.parentTransform);
                if (scriptIsAddressableRecyclerObject) {
                    o = (m as AddressableRecyclerObject)!;
                } else {
                    o = m.gameObject.AddGetComponent<AddressableRecyclerObject>();
                }
                o.script = m;
                o.assetReference = this.reference;
            }

            o.spawnedDelay = spawnDelay;
            return o;
        }

        public async UniTask LoadPrefabAsync() {
            if (this.prefabLoad != null) {
                await this.prefabLoad.Task;
                return;
            }

            var load = this.prefabLoad = new UniTaskCompletionSource();
            try {
                this.handle = Addressables.LoadAssetAsync<GameObject>(this.reference);
                await this.handle.Task;
                if (this.handle.Status != AsyncOperationStatus.Succeeded || this.handle.Result == null) {
                    throw this.handle.OperationException ?? new BaseFoundationException($"Failed to load addressable {this.reference}");
                }
                var component = this.handle.Result.GetComponent<T>();
                if (component == null) {
                    throw new BaseFoundationException($"Addressable {this.reference} has no {typeof(T).Name} on its root");
                }
                this.prefab = component;
                load.TrySetResult();
            } catch (Exception e) {
                if (this.handle.IsValid()) {
                    Addressables.Release(this.handle);
                }
                this.handle = default;
                this.prefabLoad = null;
                load.TrySetException(e);
                throw;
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
        public void Recycle(AddressableRecyclerObject obj) {
            if (this.stack.Contains(obj)) {
                return;
            }
            obj.gameObject.SetActive(false);
            this.stack.Push(obj);
        }
        public void Release() {
            if (this.handle.IsValid()) {
                Addressables.Release(this.handle);
            }
        }
    }
    public class AddressableRecyclerBehavior: MonoBehaviour, IRecycler {
        [SerializeField] protected Transform? defaultTransform;

        private Dictionary<string, IAddressableRecycler> indexedRecyclers;
        private Spawner? _spawner;
        /// <summary>
        /// Creates and injects the prefabs. Without it, the recycler does not inject them.
        /// Set it in the Inject of a subclass, or of a component that uses this recycler.
        /// </summary>
        public Spawner? spawner {
            get => this._spawner;
            set {
                this._spawner = value;
                if (this.indexedRecyclers != null) {
                    foreach (var recycler in this.indexedRecyclers.Values) {
                        recycler.spawner = value;
                    }
                }
            }
        }

        protected virtual void Awake() {
            this.indexedRecyclers = new();
        }

        public void SetParent<T>(AssetReference key, Transform parent) where T : MonoBehaviour {
            IAddressableRecycler? r = this.indexedRecyclers.GetNullable(key.AssetGUID);
            if (r == null) {
                r = new AddressableRecycler<T>(key, parent, this.spawner);
                this.indexedRecyclers[key.AssetGUID] = r;
            } else {
                r.parentTransform = parent;
            }

        }
        public UniTask Preload<T>(AssetReference key) where T: MonoBehaviour {
            IAddressableRecycler? r = this.indexedRecyclers.GetNullable(key.AssetGUID);
            if (r == null) {
                r = new AddressableRecycler<T>(key, this.defaultTransform, this.spawner);
                this.indexedRecyclers[key.AssetGUID] = r;
            }
            return r.LoadPrefabAsync();
        }
        public async UniTask<T> Get<T>(AssetReference key) where T: MonoBehaviour {
            IAddressableRecycler? r = this.indexedRecyclers.GetNullable(key.AssetGUID);;
            if (r == null) {
                r = new AddressableRecycler<T>(key, this.defaultTransform, this.spawner);
                this.indexedRecyclers[key.AssetGUID] = r;
            }

            var o = await r.Get();
            o.recycler = this;
            o.OnGet();
            if (o.script is T typed) {
                return typed;
            }
            var component = o.GetComponent<T>();
            if (component == null) {
                throw new BaseFoundationException($"Recycled object for {key.AssetGUID} has no {typeof(T).Name}");
            }
            o.script = component;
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
        public void Recycle(AddressableRecyclerObject t) {
            IAddressableRecycler? r = t.assetReference == null ? null : this.indexedRecyclers.GetNullable(t.assetReference.AssetGUID);
            if (r == null) {
                Debug.LogWarning($"{t.name} does not belong to this recycler; deactivating it instead", t);
                t.gameObject.SetActive(false);
                return;
            }
            this.OnRecycle(t);
            t.OnRecycle();
            r.Recycle(t);
        }
        protected virtual void OnRecycle(AddressableRecyclerObject t) { }
        protected virtual void Reset() {
            this.defaultTransform = this.transform;
        }
        protected virtual void OnDestroy() {
            if (this.indexedRecyclers == null) {
                return;
            }
            foreach (var pair in this.indexedRecyclers) {
                pair.Value.Release();
            }
            this.indexedRecyclers.Clear();
        }
    }
}