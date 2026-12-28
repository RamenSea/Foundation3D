using System;
using System.Collections;
using NUnit.Framework;
using RamenSea.Foundation3D.Components;
using RamenSea.Foundation3D.Components.Audio;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace RamenSea.Foundation3DTests.Components {
    public class ComponentTests {
        [Serializable]
        public class UuidHolder {
            public SerializableUuid id = SerializableUuid.Empty;
        }

        [Serializable]
        public class DefaultHolder {
            public static readonly Guid Default = Guid.Parse("11111111-2222-3333-4444-555555555555");
            public SerializableUuid id = new(Default);
        }

        [Test]
        public void DeserializationDoesNotChangeEmpty() {
            var saved = new UuidHolder { id = Guid.NewGuid() };
            var holder = new UuidHolder();
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(saved), holder);
            Assert.AreEqual(saved.id, holder.id);
            Assert.AreEqual(Guid.Empty, (Guid) SerializableUuid.Empty);
        }
        [Test]
        public void ReadsAUuidThatAGameSaved() {
            var holder = JsonUtility.FromJson<UuidHolder>(
                @"{""id"":{""lowBytes"":7383445245961249331,""highBytes"":18441921395520346504}}");
            Assert.AreEqual(new Guid("00112233-4455-6677-8899-aabbccddeeff"), (Guid) holder.id);
        }
        [Test]
        public void AMissingFieldKeepsItsDefault() {
            Assert.AreEqual(DefaultHolder.Default, (Guid) JsonUtility.FromJson<DefaultHolder>("{}").id);
        }
        [UnityTest]
        public IEnumerator VariationAudioSourceFindsItsAudioSource() {
            var gameObject = new GameObject("Audio");
            var source = gameObject.AddComponent<AudioSource>();
            var variation = gameObject.AddComponent<VariationAudioSource>();
            // As in a player, where OnValidate does not run.
            variation.audioSource = null;
            variation.Play();
            Assert.AreSame(source, variation.audioSource);
            Object.Destroy(gameObject);
            yield return null;
        }
    }
}
