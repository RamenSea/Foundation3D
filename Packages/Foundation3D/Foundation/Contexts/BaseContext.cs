#nullable enable
using System;
using System.Collections.Generic;

namespace RamenSea.Foundation.Contexts
{
    /// <summary>
    /// Creates services in its constructor and exposes them as typed properties.
    /// It needs no Unity code, so the same context can run in a client and in a server.
    /// Use one context from one thread. Contexts that share a parent can run on different threads.
    /// </summary>
    public abstract class BaseContext : ITickable, IFixedTickable, ILateTickable, IDisposable
    {
        private readonly BaseContext? parent;
        private volatile object[] owned = Array.Empty<object>();
        private readonly List<BaseContext> children = new();
        private BaseContext? owner;
        private int runningTicks;
        private bool isDisposed = false;

        protected BaseContext(BaseContext? parent = null)
        {
            this.parent = parent;
            if (parent == null)
            {
                return;
            }
            lock (parent.children)
            {
                parent.ThrowIfDisposed();
                parent.children.Add(this);
            }
        }

        /// <summary>
        /// The context disposes the service if it is IDisposable,
        /// and updates it if it is ITickable, IFixedTickable or ILateTickable.
        /// The service can be a child context that groups services: Own(new PipesContext(this)). Then this context also
        /// updates the group, injects it, and disposes it in the order of the owned services.
        /// </summary>
        protected T Own<T>(T service) where T : class
        {
            this.ThrowIfDisposed();
            var group = service as BaseContext;
            if (group?.parent != null && group.parent != this)
            {
                throw new InvalidOperationException($"{this.GetType().Name} can not own {group.GetType().Name}, " +
                    $"because its parent is a {group.parent.GetType().Name}. Give it this context as its parent.");
            }
            this.owned = [.. this.owned, service ?? throw new ArgumentNullException(nameof(service))];
            if (group != null)
            {
                group.owner = this;
                lock (this.children)
                {
                    this.children.Remove(group);
                }
            }
            return service;
        }

        /// <summary>
        /// Calls each IInject of the target with the nearest context that fits: this one first, then its groups, then its
        /// parent and the groups of that, and so on. A group is a context that another context owns.
        /// </summary>
        public void Inject(IInjectable target)
        {
            this.ThrowIfDisposed();
            foreach (var injector in Injector.For(target.GetType()))
            {
                injector.Inject(target, this.Find(injector.contextType, target));
            }
        }
        private BaseContext Find(Type contextType, IInjectable target)
        {
            for (var context = this; context != null; context = context.parent)
            {
                var found = contextType.IsInstanceOfType(context) ? context : context.FindInGroups(contextType, target);
                if (found != null)
                {
                    return found;
                }
            }
            throw new InvalidOperationException($"{target.GetType().Name} needs {contextType.Name}, " +
                $"but {this.GetType().Name} and its parents do not provide it.");
        }
        private BaseContext? FindInGroups(Type contextType, IInjectable target)
        {
            BaseContext? found = null;
            foreach (var service in this.owned)
            {
                if (service is not BaseContext { isDisposed: false } group)
                {
                    continue;
                }
                var match = contextType.IsInstanceOfType(group) ? group : group.FindInGroups(contextType, target);
                if (match == null)
                {
                    continue;
                }
                if (found != null)
                {
                    throw new InvalidOperationException($"{target.GetType().Name} needs {contextType.Name}, " +
                        $"but {this.GetType().Name} has more than one group that provides it.");
                }
                found = match;
            }
            return found;
        }

        /// <summary>
        /// Ticks the owned services in the order that they were added.
        /// It does not tick a child context that it does not own. Tick each of these yourself, or use a host in Unity.
        /// If a service throws, the exception goes to the caller, and the services after it do not run in that call.
        /// </summary>
        public void Tick(float deltaTime)
        {
            this.TickOwned(deltaTime, static (service, deltaTime) => (service as ITickable)?.Tick(deltaTime));
        }
        /// <summary>
        /// The same as Tick, for the services that are IFixedTickable. Call it at a fixed rate.
        /// </summary>
        public void FixedTick(float deltaTime)
        {
            this.TickOwned(deltaTime, static (service, deltaTime) => (service as IFixedTickable)?.FixedTick(deltaTime));
        }
        /// <summary>
        /// The same as Tick, for the services that are ILateTickable. Call it after Tick on all contexts.
        /// </summary>
        public void LateTick(float deltaTime)
        {
            this.TickOwned(deltaTime, static (service, deltaTime) => (service as ILateTickable)?.LateTick(deltaTime));
        }
        private void TickOwned(float deltaTime, Action<object, float> tick)
        {
            this.runningTicks++;
            try
            {
                for (var i = 0; i < this.owned.Length; i++)
                {
                    tick(this.owned[i], deltaTime);
                }
            }
            finally
            {
                this.runningTicks--;
                this.ReleaseDisposedGroups();
            }
        }
        private void ReleaseDisposedGroups()
        {
            if (this.runningTicks == 0 && !this.isDisposed && Array.Exists(this.owned, IsDisposedGroup))
            {
                this.owned = Array.FindAll(this.owned, static service => !IsDisposedGroup(service));
            }
        }
        private static bool IsDisposedGroup(object service) => service is BaseContext { isDisposed: true };

        /// <summary>
        /// Disposes the child contexts that it does not own, then the owned services and groups, in reverse order.
        /// If some of them throw, the others are still disposed, and then this throws an AggregateException.
        /// </summary>
        public void Dispose()
        {
            BaseContext[] openChildren;
            lock (this.children)
            {
                if (this.isDisposed)
                {
                    return;
                }
                this.isDisposed = true;
                openChildren = this.children.ToArray();
                this.children.Clear();
            }
            if (this.parent != null)
            {
                lock (this.parent.children)
                {
                    this.parent.children.Remove(this);
                }
            }
            this.owner?.ReleaseDisposedGroups();

            var errors = new List<Exception>();
            for (var i = openChildren.Length - 1; i >= 0; i--)
            {
                TryDispose(openChildren[i], errors);
            }
            for (var i = this.owned.Length - 1; i >= 0; i--)
            {
                TryDispose(this.owned[i], errors);
            }
            this.owned = Array.Empty<object>();
            if (errors.Count > 0)
            {
                throw new AggregateException($"{this.GetType().Name} could not dispose all its services.", errors);
            }
        }
        private static void TryDispose(object target, List<Exception> errors)
        {
            try
            {
                (target as IDisposable)?.Dispose();
            }
            catch (Exception e)
            {
                errors.Add(e);
            }
        }
        private void ThrowIfDisposed()
        {
            if (this.isDisposed)
            {
                throw new ObjectDisposedException(this.GetType().Name);
            }
        }
    }
}
