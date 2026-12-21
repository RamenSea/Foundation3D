using RamenSea.Foundation.Contexts;
using UnityEngine;

namespace RamenSea.Foundation3D.Services.Context {
    public static class ContextExtensions {
        /// <summary>
        /// Injects each IInject component on the object and its children, inactive objects included.
        /// </summary>
        public static void InjectGameObject(this BaseContext context, GameObject target) {
            foreach (var injectable in target.GetComponentsInChildren<IInjectable>(true)) {
                context.Inject(injectable);
            }
        }
    }
}