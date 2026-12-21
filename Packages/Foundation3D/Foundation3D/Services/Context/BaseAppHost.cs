using System;
using RamenSea.Foundation.Contexts;
using UnityEngine;

namespace RamenSea.Foundation3D.Services.Context {
    /// <summary>
    /// Runs the application context in Unity. It stays alive through scene loads.
    /// Call Boot from a RuntimeInitializeOnLoadMethod with BeforeSceneLoad.
    /// </summary>
    [DefaultExecutionOrder(ContextExecutionOrder.APP_HOST)]
    public abstract class BaseAppHost<TContext>: MonoBehaviour where TContext: BaseContext {
        internal static TContext Current { get; private set; }

        private TContext context;

        protected abstract TContext Create();

        protected static void Boot<THost>() where THost: BaseAppHost<TContext> {
            if (Current == null) {
                new GameObject(typeof(THost).Name).AddComponent<THost>();
            }
        }

        protected virtual void Awake() {
            if (Current != null) {
                throw new InvalidOperationException($"{typeof(TContext).Name} is already running.");
            }
            DontDestroyOnLoad(this.gameObject);
            this.context = this.Create();
            Current = this.context;
        }
        protected virtual void Update() {
            this.context?.Tick(Time.deltaTime);
        }
        protected virtual void OnDestroy() {
            if (this.context == null) {
                return;
            }
            Current = null;
            this.context.Dispose();
            this.context = null;
        }
    }
}