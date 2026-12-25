using System;
using System.Collections.Generic;
using NUnit.Framework;
using RamenSea.Foundation.General;
using RamenSea.Foundation3D.Services.KeyStore;

namespace RamenSea.Foundation3DTests.KeyStore {
    // Does not call DeleteAll, because that also deletes the PlayerPrefs of the project that runs the tests.
    public class KeyStoreServiceTests {
        [Serializable]
        public class Save {
            public int level;
        }
        public class NotSerializable {
            public int level;
        }
        public class Asset: UnityEngine.ScriptableObject {
            public int level;
        }
        public enum Mode { A, B }

        private const string KEY = "key";
        private KeyStoreService store;

        [SetUp]
        public void SetUp() {
            this.store = new KeyStoreService {
                keyPrefix = "Foundation3DTests.",
                jsonSerializer = new UnityJsonSerializer(),
            };
            this.store.Remove(KEY);
        }
        [TearDown]
        public void TearDown() => this.store.Remove(KEY);

        [Test]
        public void MissingStringIsTheDefault() {
            Assert.IsNull(this.store.GetString(KEY));
            Assert.AreEqual("a", this.store.GetString(KEY, "a"));
            this.store.Set(KEY, "");
            Assert.AreEqual("", this.store.GetString(KEY, "a"));
        }
        [Test]
        public void RemoveDeletesTheKey() {
            this.store.Set(KEY, 5);
            Assert.IsTrue(this.store.Contains(KEY));
            this.store.Remove(KEY);
            Assert.IsFalse(this.store.Contains(KEY));
        }
        [Test]
        public void StoresASerializableObject() {
            this.store.Set(KEY, new Save { level = 3 });
            Assert.AreEqual(3, this.store.GetDeserializedObject<Save>(KEY).level);
        }
        [Test]
        public void StoresAValueTuple() {
            this.store.Set(KEY, (1, 2));
            Assert.AreEqual((1, 2), this.store.GetDeserializedObject<(int, int)>(KEY));
        }
        [Test]
        public void TypesThatJsonUtilityLosesThrowAndKeepTheOldValue() {
            this.store.Set(KEY, "old");
            foreach (var value in new object[] {
                         new List<int> { 1 }, new[] { 1 }, new Dictionary<int, int>(), Mode.B, 5u, 5m, DateTime.UtcNow,
                         new System.Numerics.BigInteger(5), new Version(1, 2), Tuple.Create(1, 2),
                     }) {
                Assert.Throws<BaseFoundationException>(() => this.store.Set(KEY, value), value.GetType().Name);
            }
            Assert.AreEqual("old", this.store.GetString(KEY));
        }
        [Test]
        public void StoresAClassWithoutTheSerializableAttribute() {
            this.store.Set(KEY, new NotSerializable { level = 3 });
            Assert.AreEqual(3, this.store.GetDeserializedObject<NotSerializable>(KEY).level);
        }
        [Test]
        public void AUnityObjectThrows() {
            var asset = UnityEngine.ScriptableObject.CreateInstance<Asset>();
            try {
                Assert.Throws<BaseFoundationException>(() => this.store.Set(KEY, asset));
            } finally {
                UnityEngine.Object.DestroyImmediate(asset);
            }
        }
        [Test]
        public void GetDeserializedObjectThrowsWithNoSerializer() {
            this.store.jsonSerializer = null;
            Assert.Throws<BaseFoundationException>(() => this.store.GetDeserializedObject<Save>(KEY));
        }
    }
}
