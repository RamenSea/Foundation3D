using System;
using System.Collections.Generic;
using RamenSea.Foundation.Contexts;
using UnityEngine;

namespace RamenSea.Foundation3D.Services.Context {
    /// <summary>
    /// Finds hosts of all types. Extend BaseSceneHost&lt;TContext, TApp&gt;, not this class.
    /// </summary>
    public abstract class BaseSceneHost: MonoBehaviour { }

    /// <summary>
    /// Runs a context for one scene, and injects each object in that scene before the object's Awake.
    /// A scene must have only one.
    /// When the scene unloads, the context can be disposed before the OnDisable and OnDestroy of the other objects.
    /// There, only unsubscribe or unregister from services, and make the service accept that after its Dispose.
    /// </summary>
    [DefaultExecutionOrder(ContextExecutionOrder.SCENE_HOST)]
    public abstract class BaseSceneHost<TContext, TApp>: BaseSceneHost
        where TContext: BaseContext where TApp: BaseContext {
        protected TContext context { private set; get; }

        protected abstract TContext Create(TApp app);

        protected virtual void Awake() {
            // Throws if the scene has two hosts.
            this.FindInScene<BaseSceneHost>();

            var app = BaseAppHost<TApp>.current;
            if (app == null) {
                throw new InvalidOperationException($"{typeof(TApp).Name} is not running. " +
                    "Call Boot before the scene loads, look for an earlier error from its host, or check that the " +
                    $"app host is a BaseAppHost<{typeof(TApp).Name}>. A host of a subclass does not count.");
            }

            // Collect before Create, because a Spawner injects the objects that Create makes.
            var targets = new List<IInjectable>();
            foreach (var root in this.gameObject.scene.GetRootGameObjects()) {
                targets.AddRange(root.GetComponentsInChildren<IInjectable>(true));
            }
            this.context = this.Create(app);
            foreach (var target in targets) {
                this.context.InjectComponent(target);
            }
        }
        protected virtual void Update() {
            this.context?.Tick(Time.deltaTime);
        }
        protected virtual void FixedUpdate() {
            this.context?.FixedTick(Time.fixedDeltaTime);
        }
        protected virtual void LateUpdate() {
            this.context?.LateTick(Time.deltaTime);
        }
        protected virtual void OnDestroy() {
            this.context?.Dispose();
        }

        /// <summary>
        /// Finds the one component of a type in this scene, inactive objects included. Use it in Create.
        /// </summary>
        protected T FindInScene<T>() where T: Component {
            T found = null;
            foreach (var root in this.gameObject.scene.GetRootGameObjects()) {
                foreach (var component in root.GetComponentsInChildren<T>(true)) {
                    if (found != null) {
                        throw new InvalidOperationException(
                            $"{this.gameObject.scene.name} has more than one {typeof(T).Name}.");
                    }
                    found = component;
                }
            }
            if (found == null) {
                throw new InvalidOperationException($"{this.gameObject.scene.name} has no {typeof(T).Name}.");
            }
            return found;
        }
    }
}