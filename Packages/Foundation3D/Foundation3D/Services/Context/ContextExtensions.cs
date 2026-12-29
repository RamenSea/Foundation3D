using System;
using RamenSea.Foundation.Contexts;
using UnityEngine;

namespace RamenSea.Foundation3D.Services.Context
{
    public static class ContextExtensions
    {
        /// <summary>
        /// Injects each IInject component on the object and its children, inactive objects included.
        /// </summary>
        public static void InjectGameObject(this BaseContext context, GameObject target)
        {
            foreach (var injectable in target.GetComponentsInChildren<IInjectable>(true))
            {
                context.InjectComponent(injectable);
            }
        }
        // Adds the name of the GameObject to an error.
        internal static void InjectComponent(this BaseContext context, IInjectable target)
        {
            try
            {
                context.Inject(target);
            }
            catch (Exception e)
            {
                var component = (Component)target;
                throw new InvalidOperationException(
                    $"Could not inject {target.GetType().Name} on {component.name}. {e.Message}", e);
            }
        }
    }
}
