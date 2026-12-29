#nullable enable
using System;
using RamenSea.Foundation.Contexts;
using UnityEngine;

namespace RamenSea.Foundation3D.Services.Context
{
    /// <summary>
    /// Runs the application context in Unity. It stays alive through scene loads.
    /// Call Boot from a RuntimeInitializeOnLoadMethod with BeforeSceneLoad.
    /// When the application stops, the context can be disposed before the OnDisable and OnDestroy of the component
    /// services. There, only unsubscribe or unregister from services, and make the service accept that after its Dispose.
    /// </summary>
    [DefaultExecutionOrder(ContextExecutionOrder.APP_HOST)]
    public abstract class BaseAppHost<TContext> : MonoBehaviour where TContext : BaseContext
    {
        internal static TContext? current { get; private set; }

        private TContext? _context;

        /// <summary>
        /// The parent of the services that are components. It is inactive in Create, so that the host can inject the
        /// components before their Awake.
        /// </summary>
        protected Transform services { get; private set; } = null!;

        /// <summary>
        /// Makes the context. For a service that is a component, use AddService, or instantiate its prefab
        /// below services.
        /// </summary>
        protected abstract TContext Create();

        /// <summary>
        /// Makes a service that is a component. Call it only in Create.
        /// </summary>
        protected T AddService<T>() where T : Component
        {
            if (services.gameObject.activeSelf)
            {
                throw new InvalidOperationException("Call AddService only in Create.");
            }
            var go = new GameObject(typeof(T).Name);
            go.transform.SetParent(services, false);
            return go.AddComponent<T>();
        }

        protected static void Boot<THost>() where THost : BaseAppHost<TContext>
        {
            if (current == null)
            {
                new GameObject(typeof(THost).Name).AddComponent<THost>();
            }
        }

        protected virtual void Awake()
        {
            if (current != null)
            {
                throw new InvalidOperationException($"{typeof(TContext).Name} is already running.");
            }
            DontDestroyOnLoad(gameObject);
            services = new GameObject("Services").transform;
            services.gameObject.SetActive(false);
            services.SetParent(transform, false);

            _context = Create();
            _context.InjectGameObject(services.gameObject);
            current = _context;
            services.gameObject.SetActive(true);
        }
        protected virtual void Update()
        {
            _context?.Tick(Time.deltaTime);
        }
        protected virtual void FixedUpdate()
        {
            _context?.FixedTick(Time.fixedDeltaTime);
        }
        protected virtual void LateUpdate()
        {
            _context?.LateTick(Time.deltaTime);
        }
        protected virtual void OnDestroy()
        {
            if (_context == null)
            {
                return;
            }
            if (current == _context)
            {
                current = null;
            }
            _context.Dispose();
        }
    }
}
