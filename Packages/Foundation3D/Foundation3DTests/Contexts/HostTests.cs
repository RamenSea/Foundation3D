using System;
using System.Collections;
using System.Text.RegularExpressions;
using NUnit.Framework;
using RamenSea.Foundation.Contexts;
using RamenSea.Foundation3D.Components.Recyclers;
using RamenSea.Foundation3D.Services.Context;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace RamenSea.Foundation3DTests.Contexts {
    // These tests need play mode, because Unity calls Awake only in play mode.
    public class HostTests {
        public class Counter: ITickable, IDisposable {
            public int ticks;
            public int disposes;
            public void Tick(float deltaTime) => this.ticks++;
            public void Dispose() => this.disposes++;
        }
        public class AppContext: BaseContext {
            public Counter counter { get; }
            public AppContext() {
                this.counter = this.Own(new Counter());
            }
        }
        public class SceneContext: BaseContext {
            public Counter counter { get; }
            public Spawner spawner { get; }
            public SceneContext(AppContext app, Transform owner): base(app) {
                this.counter = this.Own(new Counter());
                this.spawner = new Spawner(this, owner);
            }
        }
        public class AppHost: BaseAppHost<AppContext> {
            public static AppContext last;
            public static void Boot() => Boot<AppHost>();
            protected override AppContext Create() => last = new AppContext();
        }
        public class SceneHost: BaseSceneHost<SceneContext, AppContext> {
            public SceneContext sceneContext => this.context;
            protected override SceneContext Create(AppContext app) => new(app, this.transform);
        }
        public class View: RecyclableObject, IInject<SceneContext> {
            public SceneContext context;
            public bool wasInjectedBeforeAwake;
            public void Inject(SceneContext context) => this.context = context;
            private void Awake() => this.wasInjectedBeforeAwake = this.context != null;
        }

        private GameObject sceneRoot;
        private View prefab;

        [SetUp]
        public void SetUp() {
            this.prefab = new GameObject("Prefab").AddComponent<View>();
        }
        [UnityTearDown]
        public IEnumerator TearDown() {
            Object.Destroy(this.sceneRoot);
            Object.Destroy(this.prefab.gameObject);
            foreach (var host in Object.FindObjectsByType<AppHost>()) {
                Object.Destroy(host.gameObject);
            }
            yield return null;
        }
        // The objects are inactive until the scene is complete, as in a scene load.
        private SceneHost CreateScene(out View view) {
            this.sceneRoot = new GameObject("Scene");
            this.sceneRoot.SetActive(false);
            var host = this.sceneRoot.AddComponent<SceneHost>();
            view = new GameObject("View").AddComponent<View>();
            view.gameObject.SetActive(false);
            view.transform.SetParent(this.sceneRoot.transform);
            // The prefab stays out of the scene that the host injects.
            Object.DontDestroyOnLoad(this.prefab.gameObject);
            this.sceneRoot.SetActive(true);
            return host;
        }

        [UnityTest]
        public IEnumerator SceneHostInjectsInactiveObjects() {
            AppHost.Boot();
            var host = this.CreateScene(out var view);
            Assert.AreSame(host.sceneContext, view.context);
            view.gameObject.SetActive(true);
            Assert.IsTrue(view.wasInjectedBeforeAwake);
            yield return null;
        }
        [UnityTest]
        public IEnumerator HostsTickAndDispose() {
            AppHost.Boot();
            var app = AppHost.last;
            var scene = this.CreateScene(out _).sceneContext;
            yield return null;
            yield return null;
            Assert.Greater(app.counter.ticks, 0);
            Assert.Greater(scene.counter.ticks, 0);

            Object.Destroy(this.sceneRoot);
            yield return null;
            Assert.AreEqual(1, scene.counter.disposes);
            Assert.AreEqual(0, app.counter.disposes);
        }
        [UnityTest]
        public IEnumerator AppHostDisposesSceneContextFirst() {
            AppHost.Boot();
            var app = AppHost.last;
            var scene = this.CreateScene(out _).sceneContext;
            Object.Destroy(Object.FindAnyObjectByType<AppHost>().gameObject);
            yield return null;
            Assert.AreEqual(1, scene.counter.disposes);
            Assert.AreEqual(1, app.counter.disposes);

            // A second boot makes a new context.
            AppHost.Boot();
            Assert.AreNotSame(app, AppHost.last);
        }
        [UnityTest]
        public IEnumerator BootTwiceMakesOneHost() {
            AppHost.Boot();
            AppHost.Boot();
            Assert.AreEqual(1, Object.FindObjectsByType<AppHost>().Length);
            yield return null;
        }
        [UnityTest]
        public IEnumerator SceneHostNeedsAppHost() {
            LogAssert.Expect(LogType.Exception, new Regex("AppContext is not running"));
            this.CreateScene(out _);
            yield return null;
        }
        [UnityTest]
        public IEnumerator SpawnerInjectsBeforeAwake() {
            AppHost.Boot();
            var scene = this.CreateScene(out _).sceneContext;

            var child = scene.spawner.Spawn(this.prefab, this.sceneRoot.transform);
            Assert.IsTrue(child.wasInjectedBeforeAwake);
            Assert.AreSame(this.sceneRoot.transform, child.transform.parent);

            var position = new Vector3(1, 2, 3);
            var root = scene.spawner.Spawn(this.prefab, position, Quaternion.identity);
            Assert.IsTrue(root.wasInjectedBeforeAwake);
            Assert.IsNull(root.transform.parent);
            Assert.AreEqual(position, root.transform.position);
            Assert.AreEqual(this.sceneRoot.scene, root.gameObject.scene);
            Object.Destroy(root.gameObject);
            yield return null;
        }
        [UnityTest]
        public IEnumerator RecyclerUsesSpawner() {
            AppHost.Boot();
            var scene = this.CreateScene(out _).sceneContext;
            var recycler = new PrefabRecycler<View>(this.prefab, this.sceneRoot.transform, scene.spawner);
            Assert.IsTrue(recycler.Get().wasInjectedBeforeAwake);

            var plain = new PrefabRecycler<View>(this.prefab, this.sceneRoot.transform);
            Assert.IsFalse(plain.Get().wasInjectedBeforeAwake);
            yield return null;
        }
    }
}