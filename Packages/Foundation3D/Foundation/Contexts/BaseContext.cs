using System;
using System.Collections.Generic;

namespace RamenSea.Foundation.Contexts {
    /// <summary>
    /// Creates services in its constructor and exposes them as typed properties.
    /// It needs no Unity code, so the same context can run in a client and in a server.
    /// Use one context from one thread. Contexts that share a parent can run on different threads.
    /// </summary>
    public abstract class BaseContext: ITickable, IFixedTickable, ILateTickable, IDisposable {
        private readonly BaseContext parent;
        private readonly List<object> owned = new();
        private readonly List<BaseContext> children = new();
        private bool isDisposed = false;

        protected BaseContext(BaseContext parent = null) {
            this.parent = parent;
            if (parent == null) {
                return;
            }
            lock (parent.children) {
                parent.ThrowIfDisposed();
                parent.children.Add(this);
            }
        }

        /// <summary>
        /// The context disposes the service if it is IDisposable,
        /// and updates it if it is ITickable, IFixedTickable or ILateTickable.
        /// </summary>
        protected T Own<T>(T service) where T: class {
            this.ThrowIfDisposed();
            this.owned.Add(service ?? throw new ArgumentNullException(nameof(service)));
            return service;
        }

        /// <summary>
        /// Calls each IInject of the target with the nearest context that fits: this one first, then its parents.
        /// </summary>
        public void Inject(IInjectable target) {
            this.ThrowIfDisposed();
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
            throw new InvalidOperationException($"{target.GetType().Name} needs {contextType.Name}, " +
                $"but {this.GetType().Name} and its parents do not provide it.");
        }

        /// <summary>
        /// Ticks the owned services in the order that they were added.
        /// It does not tick child contexts. Tick each context yourself, or use a host in Unity.
        /// If a service throws, the exception goes to the caller, and the services after it do not run in that call.
        /// </summary>
        public void Tick(float deltaTime) {
            for (var i = 0; i < this.owned.Count; i++) {
                (this.owned[i] as ITickable)?.Tick(deltaTime);
            }
        }
        /// <summary>
        /// The same as Tick, for the services that are IFixedTickable. Call it at a fixed rate.
        /// </summary>
        public void FixedTick(float deltaTime) {
            for (var i = 0; i < this.owned.Count; i++) {
                (this.owned[i] as IFixedTickable)?.FixedTick(deltaTime);
            }
        }
        /// <summary>
        /// The same as Tick, for the services that are ILateTickable. Call it after Tick on all contexts.
        /// </summary>
        public void LateTick(float deltaTime) {
            for (var i = 0; i < this.owned.Count; i++) {
                (this.owned[i] as ILateTickable)?.LateTick(deltaTime);
            }
        }

        /// <summary>
        /// Disposes the child contexts, then the owned services, in reverse order.
        /// If some of them throw, the others are still disposed, and then this throws an AggregateException.
        /// </summary>
        public void Dispose() {
            BaseContext[] openChildren;
            lock (this.children) {
                if (this.isDisposed) {
                    return;
                }
                this.isDisposed = true;
                openChildren = this.children.ToArray();
                this.children.Clear();
            }
            if (this.parent != null) {
                lock (this.parent.children) {
                    this.parent.children.Remove(this);
                }
            }

            var errors = new List<Exception>();
            for (var i = openChildren.Length - 1; i >= 0; i--) {
                TryDispose(openChildren[i], errors);
            }
            for (var i = this.owned.Count - 1; i >= 0; i--) {
                TryDispose(this.owned[i], errors);
            }
            this.owned.Clear();
            if (errors.Count > 0) {
                throw new AggregateException($"{this.GetType().Name} could not dispose all its services.", errors);
            }
        }
        private static void TryDispose(object target, List<Exception> errors) {
            try {
                (target as IDisposable)?.Dispose();
            } catch (Exception e) {
                errors.Add(e);
            }
        }
        private void ThrowIfDisposed() {
            if (this.isDisposed) {
                throw new ObjectDisposedException(this.GetType().Name);
            }
        }
    }
}