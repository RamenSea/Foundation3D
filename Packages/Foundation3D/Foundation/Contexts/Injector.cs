using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace RamenSea.Foundation.Contexts {
    /// <summary>
    /// Calls one IInject&lt;TContext&gt; of a target. Reflection runs once for each target type.
    /// </summary>
    internal abstract class Injector {
        private static readonly ConcurrentDictionary<Type, Injector[]> Cache = new();

        public abstract Type contextType { get; }
        public abstract void Inject(IInjectable target, BaseContext context);

        public static Injector[] For(Type targetType) => Cache.GetOrAdd(targetType, Create);

        private static Injector[] Create(Type targetType) {
            var injectors = new List<Injector>();
            foreach (var type in targetType.GetInterfaces()) {
                if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IInject<>)) {
                    var injectorType = typeof(Injector<>).MakeGenericType(type.GetGenericArguments());
                    injectors.Add((Injector) Activator.CreateInstance(injectorType));
                }
            }
            if (injectors.Count == 0) {
                throw new InvalidOperationException(
                    $"{targetType.Name} must implement IInject<TContext>, not IInjectable.");
            }
            return injectors.ToArray();
        }
    }

    // The direct call to Inject keeps the method in an IL2CPP build, where unused code is removed.
    internal sealed class Injector<TContext>: Injector where TContext: class {
        public override Type contextType => typeof(TContext);

        public override void Inject(IInjectable target, BaseContext context) {
            ((IInject<TContext>) target).Inject((TContext) (object) context);
        }
    }
}