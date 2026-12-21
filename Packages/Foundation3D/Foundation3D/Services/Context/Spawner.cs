#nullable enable
using RamenSea.Foundation.Contexts;
using UnityEngine;

namespace RamenSea.Foundation3D.Services.Context {
    /// <summary>
    /// Creates prefabs and injects them before their Awake.
    /// </summary>
    public class Spawner {
        private readonly BaseContext context;
        private readonly Transform root;

        /// <param name="context">The context that injects the prefabs</param>
        /// <param name="owner">An object in the scene that gets the prefabs, usually the scene host</param>
        public Spawner(BaseContext context, Transform owner) {
            this.context = context;

            // Awake does not run below an inactive parent, so a prefab can be injected first.
            var go = new GameObject("Spawner");
            go.SetActive(false);
            go.transform.SetParent(owner, false);
            this.root = go.transform;
        }

        public T Spawn<T>(T prefab, Transform? parent = null) where T: Component {
            var instance = this.Create(prefab);
            instance.transform.SetParent(parent, false);
            return instance;
        }
        public T Spawn<T>(T prefab, Vector3 position, Quaternion rotation) where T: Component {
            var instance = this.Create(prefab);
            instance.transform.SetLocalPositionAndRotation(position, rotation);
            instance.transform.SetParent(null, false);
            return instance;
        }

        private T Create<T>(T prefab) where T: Component {
            var instance = Object.Instantiate(prefab, this.root, false);
            this.context.InjectGameObject(instance.gameObject);
            return instance;
        }
    }
}