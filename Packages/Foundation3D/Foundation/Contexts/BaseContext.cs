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
        private readonly BaseContext? _parent;
        private volatile object[] _owned = Array.Empty<object>();
        private readonly List<BaseContext> _children = new();
        private BaseContext? _owner;
        private int _runningTicks;
        private bool _isDisposed = false;

        protected BaseContext(BaseContext? parent = null)
        {
            _parent = parent;
            if (parent == null)
            {
                return;
            }
            lock (parent._children)
            {
                parent.ThrowIfDisposed();
                parent._children.Add(this);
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
            ThrowIfDisposed();
            var group = service as BaseContext;
            if (group?._parent != null && group._parent != this)
            {
                throw new InvalidOperationException($"{GetType().Name} can not own {group.GetType().Name}, " +
                    $"because its parent is a {group._parent.GetType().Name}. Give it this context as its parent.");
            }
            _owned = [.. _owned, service ?? throw new ArgumentNullException(nameof(service))];
            if (group != null)
            {
                group._owner = this;
                lock (_children)
                {
                    _children.Remove(group);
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
            ThrowIfDisposed();
            foreach (var injector in Injector.For(target.GetType()))
            {
                injector.Inject(target, Find(injector.contextType, target));
            }
        }
        private BaseContext Find(Type contextType, IInjectable target)
        {
            for (var context = this; context != null; context = context._parent)
            {
                var found = contextType.IsInstanceOfType(context) ? context : context.FindInGroups(contextType, target);
                if (found != null)
                {
                    return found;
                }
            }
            throw new InvalidOperationException($"{target.GetType().Name} needs {contextType.Name}, " +
                $"but {GetType().Name} and its parents do not provide it.");
        }
        private BaseContext? FindInGroups(Type contextType, IInjectable target)
        {
            BaseContext? found = null;
            foreach (var service in _owned)
            {
                if (service is not BaseContext { _isDisposed: false } group)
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
                        $"but {GetType().Name} has more than one group that provides it.");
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
            TickOwned(deltaTime, static (service, deltaTime) => (service as ITickable)?.Tick(deltaTime));
        }
        /// <summary>
        /// The same as Tick, for the services that are IFixedTickable. Call it at a fixed rate.
        /// </summary>
        public void FixedTick(float deltaTime)
        {
            TickOwned(deltaTime, static (service, deltaTime) => (service as IFixedTickable)?.FixedTick(deltaTime));
        }
        /// <summary>
        /// The same as Tick, for the services that are ILateTickable. Call it after Tick on all contexts.
        /// </summary>
        public void LateTick(float deltaTime)
        {
            TickOwned(deltaTime, static (service, deltaTime) => (service as ILateTickable)?.LateTick(deltaTime));
        }
        private void TickOwned(float deltaTime, Action<object, float> tick)
        {
            _runningTicks++;
            try
            {
                for (var i = 0; i < _owned.Length; i++)
                {
                    tick(_owned[i], deltaTime);
                }
            }
            finally
            {
                _runningTicks--;
                ReleaseDisposedGroups();
            }
        }
        private void ReleaseDisposedGroups()
        {
            if (_runningTicks == 0 && !_isDisposed && Array.Exists(_owned, IsDisposedGroup))
            {
                _owned = Array.FindAll(_owned, static service => !IsDisposedGroup(service));
            }
        }
        private static bool IsDisposedGroup(object service) => service is BaseContext { _isDisposed: true };

        /// <summary>
        /// Disposes the child contexts that it does not own, then the owned services and groups, in reverse order.
        /// If some of them throw, the others are still disposed, and then this throws an AggregateException.
        /// </summary>
        public void Dispose()
        {
            BaseContext[] openChildren;
            lock (_children)
            {
                if (_isDisposed)
                {
                    return;
                }
                _isDisposed = true;
                openChildren = _children.ToArray();
                _children.Clear();
            }
            if (_parent != null)
            {
                lock (_parent._children)
                {
                    _parent._children.Remove(this);
                }
            }
            _owner?.ReleaseDisposedGroups();

            var errors = new List<Exception>();
            for (var i = openChildren.Length - 1; i >= 0; i--)
            {
                TryDispose(openChildren[i], errors);
            }
            for (var i = _owned.Length - 1; i >= 0; i--)
            {
                TryDispose(_owned[i], errors);
            }
            _owned = Array.Empty<object>();
            if (errors.Count > 0)
            {
                throw new AggregateException($"{GetType().Name} could not dispose all its services.", errors);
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
            if (_isDisposed)
            {
                throw new ObjectDisposedException(GetType().Name);
            }
        }
    }
}
