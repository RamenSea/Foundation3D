using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using RamenSea.Foundation.Contexts;
using RamenSea.Foundation3D.Components.Recyclers;
using RamenSea.Foundation3D.Services.Context;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace RamenSea.Foundation3DTests.Contexts
{
    public class HostTests
    {
        public class Counter : ITickable, IFixedTickable, ILateTickable, IDisposable
        {
            public int ticks;
            public int fixedTicks;
            public int lateTicks;
            public int disposes;
            public void Tick(float deltaTime) => this.ticks++;
            public void FixedTick(float deltaTime) => this.fixedTicks++;
            public void LateTick(float deltaTime) => this.lateTicks++;
            public void Dispose() => this.disposes++;
        }
        public class AppContext : BaseContext
        {
            public Counter counter { get; }
            public AppComponent component { get; }
            public AppContext(AppComponent component = null)
            {
                this.counter = this.Own(new Counter());
                this.component = component;
            }
        }
        public class AppComponent : MonoBehaviour, IInject<AppContext>
        {
            [NonSerialized] public AppContext context;
            public bool wasInjectedBeforeAwake;
            public int updates;
            public void Inject(AppContext context) => this.context = context;
            private void Awake() => this.wasInjectedBeforeAwake = this.context != null;
            private void Update() => this.updates++;
        }
        public class SceneContext : BaseContext
        {
            public Counter counter { get; }
            public Spawner spawner { get; }
            public AppContext app { get; }
            public SceneContext(AppContext app, Transform owner) : base(app)
            {
                this.app = app;
                this.counter = this.Own(new Counter());
                this.spawner = new Spawner(this, owner);
            }
        }
        public class AppHost : BaseAppHost<AppContext>
        {
            public static AppContext last;
            public static void Boot() => Boot<AppHost>();
            public void AddLate() => this.AddService<AppComponent>();
            protected override AppContext Create() => last = new AppContext(this.AddService<AppComponent>());
        }
        public class BadAppHost : BaseAppHost<AppContext>
        {
            public static AppContext last;
            public static void Boot() => Boot<BadAppHost>();
            protected override AppContext Create()
            {
                this.AddService<BadView>();
                return last = new AppContext();
            }
        }
        public class SceneHost : BaseSceneHost<SceneContext, AppContext>
        {
            public View prefabToSpawn;
            public View spawned;
            public T Find<T>() where T : Component => this.FindInScene<T>();
            protected override SceneContext Create(AppContext app)
            {
                var context = new SceneContext(app, this.transform);
                if (this.prefabToSpawn != null)
                {
                    this.spawned = context.spawner.Spawn(this.prefabToSpawn, this.transform);
                }
                return context;
            }
        }
        public class OtherSceneHost : BaseSceneHost<AppContext, AppContext>
        {
            protected override AppContext Create(AppContext app) => new();
        }
        public class LoneContext : BaseContext
        {
            public Counter counter { get; }
            public LoneContext()
            {
                this.counter = this.Own(new Counter());
            }
        }
        public class LoneView : MonoBehaviour, IInject<LoneContext>
        {
            [NonSerialized] public LoneContext context;
            public bool wasInjectedBeforeAwake;
            public void Inject(LoneContext context) => this.context = context;
            private void Awake() => this.wasInjectedBeforeAwake = this.context != null;
        }
        public class LoneHost : BaseSceneHost<LoneContext>
        {
            protected override LoneContext Create() => new();
        }
        public class BadView : MonoBehaviour, IInject<HostTests>
        {
            public void Inject(HostTests context) { }
        }
        public class KeyedView : MonoBehaviour, IInject<SceneContext>, IKeyedRecyclableObject<int>
        {
            public bool wasInjectedBeforeAwake;
            private SceneContext _context;
            public int recyclerKey => 1;
            public IKeyedRecycler<int> recycler { get; set; }
            public void Inject(SceneContext context) => this._context = context;
            private void Awake() => this.wasInjectedBeforeAwake = this._context != null;
        }
        public class View : RecyclableObject, IInject<SceneContext>
        {
            [NonSerialized] public SceneContext context;
            public bool wasInjectedBeforeAwake;
            public Vector3 positionInAwake;
            public int injections;
            public void Inject(SceneContext context)
            {
                this.context = context;
                this.injections++;
            }
            private void Awake()
            {
                this.wasInjectedBeforeAwake = this.context != null;
                this.positionInAwake = this.transform.position;
            }
        }

        private GameObject _sceneRoot;
        private View _prefab;

        [SetUp]
        public void SetUp()
        {
            this._prefab = new GameObject("Prefab").AddComponent<View>();
            // The prefab stays out of the scene that a host injects.
            Object.DontDestroyOnLoad(this._prefab.gameObject);
        }
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Object.Destroy(this._sceneRoot);
            Object.Destroy(this._prefab.gameObject);
            foreach (var host in Object.FindObjectsByType<AppHost>())
            {
                Object.Destroy(host.gameObject);
            }
            yield return null;
        }
        // The objects are inactive until the scene is complete, as in a scene load.
        private SceneHost CreateScene(out View view, bool spawnInCreate = false)
        {
            this._sceneRoot = new GameObject("Scene");
            this._sceneRoot.SetActive(false);
            var host = this._sceneRoot.AddComponent<SceneHost>();
            var viewObject = new GameObject("View");
            viewObject.SetActive(false);
            viewObject.transform.SetParent(this._sceneRoot.transform);
            view = viewObject.AddComponent<View>();
            host.prefabToSpawn = spawnInCreate ? this._prefab : null;
            this._sceneRoot.SetActive(true);
            return host;
        }

        [UnityTest]
        public IEnumerator SceneHostInjectsInactiveObjects()
        {
            AppHost.Boot();
            var host = this.CreateScene(out var view);
            Assert.AreSame(host.context, view.context);
            view.gameObject.SetActive(true);
            Assert.IsTrue(view.wasInjectedBeforeAwake);
            yield return null;
        }
        [UnityTest]
        public IEnumerator HostsTickAndDispose()
        {
            AppHost.Boot();
            var app = AppHost.last;
            var scene = this.CreateScene(out _).context;
            yield return new WaitForFixedUpdate();
            yield return null;
            yield return null;
            foreach (var counter in new[] { app.counter, scene.counter })
            {
                Assert.Greater(counter.ticks, 0);
                Assert.Greater(counter.fixedTicks, 0);
                Assert.Greater(counter.lateTicks, 0);
            }

            Object.Destroy(this._sceneRoot);
            yield return null;
            Assert.AreEqual(1, scene.counter.disposes);
            Assert.AreEqual(0, app.counter.disposes);
        }
        [UnityTest]
        public IEnumerator AppHostDisposesTheSceneContext()
        {
            AppHost.Boot();
            var app = AppHost.last;
            var scene = this.CreateScene(out _).context;
            Object.Destroy(Object.FindAnyObjectByType<AppHost>().gameObject);
            yield return null;
            Assert.AreEqual(1, scene.counter.disposes);
            Assert.AreEqual(1, app.counter.disposes);

            // A second boot makes a new context.
            AppHost.Boot();
            Assert.AreNotSame(app, AppHost.last);
        }
        [UnityTest]
        public IEnumerator BootTwiceMakesOneHost()
        {
            AppHost.Boot();
            AppHost.Boot();
            Assert.AreEqual(1, Object.FindObjectsByType<AppHost>().Length);
            yield return null;
        }
        [UnityTest]
        public IEnumerator ASecondAppHostThrowsAndTheFirstKeepsRunning()
        {
            AppHost.Boot();
            var app = AppHost.last;
            LogAssert.Expect(LogType.Exception, new Regex("AppContext is already running"));
            Object.Destroy(new GameObject("Second").AddComponent<AppHost>().gameObject);
            yield return null;

            Assert.AreSame(app, AppHost.last);
            Assert.AreEqual(0, app.counter.disposes);
            var ticks = app.counter.ticks;
            yield return null;
            yield return null;
            Assert.Greater(app.counter.ticks, ticks);
            AppHost.Boot();
            Assert.AreSame(app, AppHost.last);
        }
        [UnityTest]
        public IEnumerator AppHostInjectsComponentServicesBeforeAwake()
        {
            AppHost.Boot();
            var app = AppHost.last;
            Assert.AreSame(app, app.component.context);
            Assert.IsTrue(app.component.wasInjectedBeforeAwake);
            yield return null;
            yield return null;
            Assert.Greater(app.component.updates, 0);
        }
        [UnityTest]
        public IEnumerator AddServiceThrowsAfterCreate()
        {
            AppHost.Boot();
            var host = Object.FindAnyObjectByType<AppHost>();
            Assert.Throws<InvalidOperationException>(() => host.AddLate());
            yield return null;
        }
        [UnityTest]
        public IEnumerator FailedInjectionStopsTheAppContext()
        {
            LogAssert.Expect(LogType.Exception, new Regex("BadView needs HostTests"));
            BadAppHost.Boot();
            LogAssert.Expect(LogType.Exception, new Regex("AppContext is not running"));
            this.CreateScene(out _);
            Object.Destroy(Object.FindAnyObjectByType<BadAppHost>().gameObject);
            yield return null;
            Assert.AreEqual(1, BadAppHost.last.counter.disposes);
        }
        [UnityTest]
        public IEnumerator AppServicesSpanScenes()
        {
            AppHost.Boot();
            var app = AppHost.last;
            var testScene = SceneManager.GetActiveScene();
            var contexts = new List<SceneContext>();
            for (var i = 0; i < 2; i++)
            {
                var scene = SceneManager.CreateScene($"Level{i}");
                SceneManager.SetActiveScene(scene);
                var context = this.CreateScene(out var view).context;
                Assert.AreEqual(scene, view.gameObject.scene);
                Assert.AreSame(app, view.context.app);
                contexts.Add(context);

                SceneManager.SetActiveScene(testScene);
                yield return SceneManager.UnloadSceneAsync(scene);
                Assert.AreEqual(1, context.counter.disposes);
                Assert.AreEqual(0, app.counter.disposes);
                Assert.IsTrue(app.component != null);
            }
            Assert.AreNotSame(contexts[0], contexts[1]);
        }
        [UnityTest]
        public IEnumerator SceneHostNeedsAppHost()
        {
            LogAssert.Expect(LogType.Exception, new Regex("AppContext is not running"));
            this.CreateScene(out _);
            yield return null;
        }
        [UnityTest]
        public IEnumerator SceneHostRunsWithNoAppHost()
        {
            this._sceneRoot = new GameObject("Scene");
            this._sceneRoot.SetActive(false);
            var host = this._sceneRoot.AddComponent<LoneHost>();
            var view = this._sceneRoot.AddComponent<LoneView>();
            Assert.IsNull(host.context);
            this._sceneRoot.SetActive(true);
            var context = host.context;
            Assert.AreSame(context, view.context);
            Assert.IsTrue(view.wasInjectedBeforeAwake);
            yield return null;
            yield return null;
            Assert.Greater(context.counter.ticks, 0);

            Object.Destroy(this._sceneRoot);
            yield return null;
            Assert.AreEqual(1, context.counter.disposes);
        }
        [Test]
        public void HostsKeepTheirExecutionOrder()
        {
            foreach (var type in new[] { typeof(LoneHost), typeof(SceneHost) })
            {
                var order = (DefaultExecutionOrder)Attribute.GetCustomAttribute(type, typeof(DefaultExecutionOrder));
                Assert.AreEqual(ContextExecutionOrder.SCENE_HOST, order.order);
            }
        }
        [UnityTest]
        public IEnumerator SpawnerInjectsBeforeAwake()
        {
            AppHost.Boot();
            var scene = this.CreateScene(out _).context;

            var child = scene.spawner.Spawn(this._prefab, this._sceneRoot.transform);
            Assert.IsTrue(child.wasInjectedBeforeAwake);
            Assert.AreSame(this._sceneRoot.transform, child.transform.parent);

            var root = scene.spawner.Spawn(this._prefab, new Vector3(1, 2, 3), Quaternion.identity);
            Assert.IsTrue(root.wasInjectedBeforeAwake);
            Assert.IsNull(root.transform.parent);
            Assert.AreEqual(this._sceneRoot.scene, root.gameObject.scene);
            Object.Destroy(root.gameObject);
            yield return null;
        }
        [UnityTest]
        public IEnumerator SpawnWithAPoseIgnoresTheTransformOfTheOwner()
        {
            AppHost.Boot();
            var spawner = this.CreateScene(out _).context.spawner;
            var owner = this._sceneRoot.transform;
            owner.SetPositionAndRotation(new Vector3(5, 6, 7), Quaternion.Euler(10, 20, 30));
            owner.localScale = new Vector3(2, 3, 4);
            var position = new Vector3(1, 2, 3);
            var rotation = Quaternion.Euler(40, 50, 60);
            var scale = new Vector3(1, 2, 0.5f);
            this._prefab.transform.localScale = scale;

            var view = spawner.Spawn(this._prefab, position, rotation);
            var spawned = view.transform;
            Object.Destroy(view.gameObject);
            Assert.AreEqual(0, Vector3.Distance(position, view.positionInAwake), 0.001f);
            Assert.AreEqual(0, Vector3.Distance(position, spawned.position), 0.001f);
            Assert.AreEqual(0, Quaternion.Angle(rotation, spawned.rotation), 0.1f);
            Assert.AreEqual(0, Vector3.Distance(scale, spawned.lossyScale), 0.001f);
            yield return null;
        }
        [UnityTest]
        public IEnumerator RecyclerUsesSpawner()
        {
            AppHost.Boot();
            var scene = this.CreateScene(out _).context;
            var recycler = new PrefabRecycler<View>(this._prefab, this._sceneRoot.transform, scene.spawner);
            Assert.IsTrue(recycler.Get().wasInjectedBeforeAwake);

            var plain = new PrefabRecycler<View>(this._prefab, this._sceneRoot.transform);
            Assert.IsFalse(plain.Get().wasInjectedBeforeAwake);
            yield return null;
        }
        [UnityTest]
        public IEnumerator KeyedRecyclerUsesSpawner()
        {
            AppHost.Boot();
            var scene = this.CreateScene(out _).context;
            var keyedPrefab = new GameObject("KeyedPrefab").AddComponent<KeyedView>();
            keyedPrefab.transform.SetParent(this._sceneRoot.transform);
            var prefabs = new Dictionary<int, KeyedView> { [1] = keyedPrefab };
            var recycler = new KeyedPrefabRecycler<int, KeyedView>(prefabs, this._sceneRoot.transform);
            Assert.IsFalse(recycler.Get(1).wasInjectedBeforeAwake);

            recycler.spawner = scene.spawner;
            Assert.IsTrue(recycler.Get(1).wasInjectedBeforeAwake);
            yield return null;
        }
        [UnityTest]
        public IEnumerator ObjectSpawnedInCreateIsInjectedOnce()
        {
            AppHost.Boot();
            var host = this.CreateScene(out _, true);
            Assert.AreEqual(1, host.spawned.injections);
            Assert.IsTrue(host.spawned.wasInjectedBeforeAwake);
            yield return null;
        }
        [UnityTest]
        public IEnumerator SpawnerThrowsAfterOwnerIsDestroyed()
        {
            AppHost.Boot();
            var spawner = this.CreateScene(out _).context.spawner;
            Object.Destroy(this._sceneRoot);
            yield return null;
            Assert.Throws<InvalidOperationException>(() => spawner.Spawn(this._prefab));
        }
        [UnityTest]
        public IEnumerator SpawnerNamesTheObjectAndRemovesItAfterAnError()
        {
            AppHost.Boot();
            var spawner = this.CreateScene(out _).context.spawner;
            var badPrefab = new GameObject("Bad").AddComponent<BadView>();
            badPrefab.transform.SetParent(this._sceneRoot.transform);
            var error = Assert.Throws<InvalidOperationException>(() => spawner.Spawn(badPrefab));
            StringAssert.Contains("BadView on Bad", error.Message);
            yield return null;
            Assert.AreEqual(1, Object.FindObjectsByType<BadView>(FindObjectsInactive.Include).Length);
        }
        [UnityTest]
        public IEnumerator TwoHostsInOneSceneThrow()
        {
            AppHost.Boot();
            this.CreateScene(out _);
            LogAssert.Expect(LogType.Exception, new Regex("more than one BaseSceneHost"));
            this._sceneRoot.AddComponent<OtherSceneHost>();
            yield return null;
        }
        [UnityTest]
        public IEnumerator FindInSceneFindsOneInactiveObject()
        {
            AppHost.Boot();
            var host = this.CreateScene(out var view);
            Assert.AreSame(view, host.Find<View>());
            Assert.Throws<InvalidOperationException>(() => host.Find<BadView>());
            view.gameObject.AddComponent<View>();
            Assert.Throws<InvalidOperationException>(() => host.Find<View>());
            yield return null;
        }
    }
}
