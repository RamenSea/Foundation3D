using System;
using System.Collections.Generic;

namespace RamenSea.Foundation.Contexts {
    /// <summary>
    /// Creates services in its constructor and exposes them as typed properties.
    /// It has no Unity code, so the same context can run in a client and in a server.
    /// </summary>
    public abstract class BaseContext: ITickable, IDisposable {
        private readonly BaseContext parent;
        private readonly List<object> owned = new();
        private readonly List<BaseContext> children = new();
        private bool isDisposed = false;

        protected BaseContext(BaseContext parent = null) {
            if (parent is { isDisposed: true }) {
                throw new ObjectDisposedException(parent.GetType().Name);
            }
            this.parent = parent;
            this.parent?.children.Add(this);
        }

        /// <summary>
        /// The context ticks and disposes each service that it owns.
        /// </summary>
        protected T Own<T>(T service) where T: class {
            this.owned.Add(service);
            return service;
        }

        /// <summary>
        /// Calls each IInject of the target with the nearest context that fits: this one first, then its parents.
        /// </summary>
        public void Inject(IInjectable target) {
            foreach (var injector in Injector.For(target.GetType())) {
                injector.Inject(target, this.Find(injector.contextType, target));
            }
        }
        private BaseContext Find(Type contextType, IInjectable target) {
            for (var context = this; context != null; context = context.parent) {
                if (contextType.IsInstanceOfType(context)) {
                    return context;
                }
            }
            throw new InvalidOperationException(
                $"{target.GetType().Name} needs {contextType.Name}, but {this.GetType().Name} and its parents do not provide it.");
        }

        /// <summary>
        /// Ticks the owned services in the order that they were added.
        /// </summary>
        public void Tick(float deltaTime) {
            for (var i = 0; i < this.owned.Count; i++) {
                if (this.owned[i] is ITickable tickable) {
                    tickable.Tick(deltaTime);
                }
            }
        }

        /// <summary>
        /// Disposes the child contexts, then the owned services, in reverse order.
        /// </summary>
        public void Dispose() {
            if (this.isDisposed) {
                return;
            }
            this.isDisposed = true;

            // Each child removes itself from the list.
            while (this.children.Count > 0) {
                this.children[^1].Dispose();
            }
            for (var i = this.owned.Count - 1; i >= 0; i--) {
                if (this.owned[i] is IDisposable disposable) {
                    disposable.Dispose();
                }
            }
            this.owned.Clear();
            this.parent?.children.Remove(this);
        }
    }
}