using System;
using System.Collections.Generic;
using System.Globalization;
using NUnit.Framework;
using RamenSea.Foundation.General;
using RamenSea.Foundation3D.Services.KeyStore;
using UnityEngine;
using UnityEngine.TestTools;

namespace RamenSea.Foundation3DTests.KeyStore
{
    // Does not call DeleteAll, because that also deletes the PlayerPrefs of the project that runs the tests.
    public class KeyStoreServiceTests
    {
        [Serializable]
        public class Save
        {
            public int level;
        }
        public class NotSerializable
        {
            public int level;
        }
        public class Properties
        {
            public int level { get; set; }
        }
        public class Inventory : List<int> { }
        public class Empty { }
        public class EmptyAsset : ScriptableObject { }
        public class OnlyCache
        {
            [NonSerialized] public int cache = 1;
        }
        public enum Mode { A, B }

        private const string KEY = "key";
        private const string RAW_KEY = "Foundation3DTests.key";
        private KeyStoreService _store;

        [SetUp]
        public void SetUp()
        {
            _store = new KeyStoreService
            {
                keyPrefix = "Foundation3DTests.",
                jsonSerializer = new UnityJsonSerializer(),
            };
            _store.Remove(KEY);
        }
        [TearDown]
        public void TearDown() => _store.Remove(KEY);

        [Test]
        public void MissingStringIsTheDefault()
        {
            Assert.IsNull(_store.GetString(KEY));
            Assert.AreEqual("a", _store.GetString(KEY, "a"));
            _store.Set(KEY, "");
            Assert.AreEqual("", _store.GetString(KEY, "a"));
        }
        [Test]
        public void RemoveDeletesTheKey()
        {
            _store.Set(KEY, 5);
            Assert.IsTrue(_store.Contains(KEY));
            _store.Remove(KEY);
            Assert.IsFalse(_store.Contains(KEY));
        }
        [Test]
        public void StoresASerializableObject()
        {
            _store.Set(KEY, new Save { level = 3 });
            Assert.AreEqual(3, _store.GetDeserializedObject<Save>(KEY).level);
        }
        [Test]
        public void TheSavedTextOfARandomStateDoesNotChange()
        {
            var random = new PredictableRandom(1);
            _store.Set(KEY, random.state);
            StringAssert.IsMatch(@"^\{""iNext"":0,""iNextP"":21,""seedArray"":\[(-?\d+,){55}-?\d+\]\}$",
                PlayerPrefs.GetString(RAW_KEY));
            var restored = new PredictableRandom(
                _store.GetDeserializedObject<PredictableRandom.State>(KEY));
            Assert.AreEqual(random.Next(), restored.Next());
        }
        [Test]
        public void StoresAValueTuple()
        {
            _store.Set(KEY, (1, 2));
            Assert.AreEqual((1, 2), _store.GetDeserializedObject<(int, int)>(KEY));
        }
        [Test]
        public void ReadsAStructAsNullable()
        {
            Assert.IsNull(_store.GetDeserializedObject<UnityEngine.Vector3?>(KEY));
            _store.Set(KEY, new UnityEngine.Vector3(1, 2, 3));
            Assert.AreEqual(new UnityEngine.Vector3(1, 2, 3),
                _store.GetDeserializedObject<UnityEngine.Vector3?>(KEY));
        }
        [Test]
        public void TypesThatJsonUtilityLosesThrowAndKeepTheOldValue()
        {
            _store.Set(KEY, "old");
            foreach (var value in new object[] {
                         new List<int> { 1 }, new[] { 1 }, new Dictionary<int, int>(), Mode.B, 5u, 5m, DateTime.UtcNow,
                         new System.Numerics.BigInteger(5), new Version(1, 2), Tuple.Create(1, 2),
                         new Properties { level = 3 }, new Inventory { 1 }, (DateTime.UtcNow, Guid.NewGuid()),
                     })
            {
                Assert.Throws<BaseFoundationException>(() => _store.Set(KEY, value), value.GetType().Name);
            }
            Assert.AreEqual("old", _store.GetString(KEY));
        }
        [Test]
        public void StoresAnObjectWithNothingToLose()
        {
            var asset = ScriptableObject.CreateInstance<EmptyAsset>();
            try
            {
                foreach (var value in new object[] { new Empty(), new OnlyCache(), asset })
                {
                    _store.Remove(KEY);
                    Assert.DoesNotThrow(() => _store.Set(KEY, value), value.GetType().Name);
                    Assert.IsTrue(_store.Contains(KEY), value.GetType().Name);
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(asset);
            }
        }
        [Test]
        public void StoresWhatJsonUtilityCanWriteOfASystemType()
        {
            _store.Set(KEY, new System.Numerics.Vector3(1, 2, 3));
            Assert.AreEqual(new System.Numerics.Vector3(1, 2, 3),
                _store.GetDeserializedObject<System.Numerics.Vector3>(KEY));
            _store.Set(KEY, (new List<int> { 1 }, 2));
            Assert.AreEqual(2, _store.GetDeserializedObject<(List<int>, int)>(KEY).Item2);
        }
        [Test]
        public void ReadsTheValuesOfOlderVersions()
        {
            PlayerPrefs.SetInt(RAW_KEY, 1);
            Assert.IsTrue(_store.GetBool(KEY));
            PlayerPrefs.SetInt(RAW_KEY, 0);
            Assert.IsFalse(_store.GetBool(KEY, true));
            PlayerPrefs.SetInt(RAW_KEY, -7);
            Assert.AreEqual(-7, _store.GetInt(KEY));
            PlayerPrefs.SetFloat(RAW_KEY, 1.5f);
            Assert.AreEqual(1.5f, _store.GetFloat(KEY));
            PlayerPrefs.SetString(RAW_KEY, "9007199254740993");
            Assert.AreEqual(9007199254740993L, _store.GetLong(KEY));
            PlayerPrefs.SetString(RAW_KEY, "-0.1");
            Assert.AreEqual(-0.1, _store.GetDouble(KEY));
            PlayerPrefs.SetString(RAW_KEY, "00112233-4455-6677-8899-aabbccddeeff");
            Assert.AreEqual(new Guid("00112233-4455-6677-8899-aabbccddeeff"), _store.GetUuid(KEY));
            PlayerPrefs.SetString(RAW_KEY, "{\"level\":3}");
            Assert.AreEqual(3, _store.GetDeserializedObject<Save>(KEY).level);
        }
        [Test]
        public void ReadsADoubleThatAnOlderVersionWroteWithTheCultureOfThePlayer()
        {
            var culture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("de-DE");
                PlayerPrefs.SetString(RAW_KEY, "1,5");
                Assert.AreEqual(1.5, _store.GetDouble(KEY));
                _store.Set(KEY, 2.5);
                Assert.AreEqual("2.5", PlayerPrefs.GetString(RAW_KEY));
            }
            finally
            {
                CultureInfo.CurrentCulture = culture;
            }
        }
        [Test]
        public void ReadsEachTypeThatItStores()
        {
            _store.Set(KEY, true);
            Assert.IsTrue(_store.GetBool(KEY));
            _store.Set(KEY, 5);
            Assert.AreEqual(5, _store.GetInt(KEY));
            _store.Set(KEY, long.MinValue);
            Assert.AreEqual(long.MinValue, _store.GetLong(KEY));
            _store.Set(KEY, 1.5f);
            Assert.AreEqual(1.5f, _store.GetFloat(KEY));
            _store.Set(KEY, 0.1 + 0.2);
            Assert.AreEqual(0.1 + 0.2, _store.GetDouble(KEY));
            var uuid = Guid.NewGuid();
            _store.Set(KEY, uuid);
            Assert.AreEqual(uuid, _store.GetUuid(KEY));
        }
        [Test]
        public void MissingValuesAreTheDefaultWithNoError()
        {
            AssertTextGettersReturnTheDefault();
            LogAssert.NoUnexpectedReceived();
        }
        [Test]
        public void EmptyTextIsTheDefaultWithNoError()
        {
            _store.Set(KEY, "");
            AssertTextGettersReturnTheDefault();
            LogAssert.NoUnexpectedReceived();
        }
        [Test]
        public void LogsAnErrorForAnIntThatIsReadAsText()
        {
            _store.Set(KEY, 5);
            for (var i = 0; i < 4; i++)
            {
                LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex($"^{KEY} holds"));
            }
            AssertTextGettersReturnTheDefault();
        }
        private void AssertTextGettersReturnTheDefault()
        {
            var uuid = Guid.NewGuid();
            var save = new Save { level = 7 };
            Assert.AreEqual(7L, _store.GetLong(KEY, 7));
            Assert.AreEqual(1.5, _store.GetDouble(KEY, 1.5));
            Assert.AreEqual(uuid, _store.GetUuid(KEY, uuid));
            Assert.AreSame(save, _store.GetDeserializedObject(KEY, save));
        }
        [Test]
        public void AnotherPrefixIsAnotherValue()
        {
            _store.Set(KEY, 5);
            var other = new KeyStoreService { keyPrefix = "Foundation3DTests.other." };
            Assert.IsFalse(other.Contains(KEY));
            Assert.AreEqual(5, PlayerPrefs.GetInt(RAW_KEY));
        }
        [Test]
        public void GetDeserializedObjectThrowsForATypeThatTheSerializerDoesNotSupport()
        {
            Assert.Throws<BaseFoundationException>(() => _store.GetDeserializedObject<List<int>>(KEY));
        }
        [Test]
        public void StoresAClassWithoutTheSerializableAttribute()
        {
            _store.Set(KEY, new NotSerializable { level = 3 });
            Assert.AreEqual(3, _store.GetDeserializedObject<NotSerializable>(KEY).level);
        }
        [Test]
        public void GetDeserializedObjectThrowsWithNoSerializer()
        {
            _store.jsonSerializer = null;
            Assert.Throws<BaseFoundationException>(() => _store.GetDeserializedObject<Save>(KEY));
        }
    }
}
