#nullable enable
using System;
using RamenSea.Foundation.Contexts;
using RamenSea.Foundation3D.Extensions;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RamenSea.Foundation3D.Services.Context
{
    /// <summary>
    /// Creates prefabs and injects them before their Awake.
    /// </summary>
    public class Spawner
    {
        private readonly BaseContext _context;
        private readonly Transform _root;

        /// <param name="context">The context that injects the prefabs</param>
        /// <param name="owner">An object in the scene that gets the prefabs, usually the scene host</param>
        public Spawner(BaseContext context, Transform owner)
        {
            this._context = context;

            var go = new GameObject("Spawner");
            go.SetActive(false);
            go.transform.SetParent(owner, false);
            this._root = go.transform;
        }

        public T Spawn<T>(T prefab, Transform? parent = null) where T : Component
        {
            var instance = this.Create(prefab);
            instance.transform.SetParent(parent, false);
            return instance;
        }
        public T Spawn<T>(T prefab, Vector3 position, Quaternion rotation) where T : Component
        {
            var instance = this.Create(prefab);
            instance.transform.SetLocalPositionAndRotation(position, rotation);
            instance.transform.SetParent(null, false);
            return instance;
        }

        private T Create<T>(T prefab) where T : Component
        {
            if (this._root == null)
            {
                throw new InvalidOperationException(
                    $"Can not spawn {prefab.name}. The owner of the Spawner is destroyed.");
            }

            var instance = Object.Instantiate(prefab, this._root, false);
            try
            {
                this._context.InjectGameObject(instance.gameObject);
            }
            catch
            {
                instance.gameObject.Destroy();
                throw;
            }
            return instance;
        }
    }
}
