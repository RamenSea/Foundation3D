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

        [Test]
        public void DeserializationDoesNotChangeEmpty() {
            var saved = new UuidHolder { id = Guid.NewGuid() };
            var holder = new UuidHolder();
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(saved), holder);
            Assert.AreEqual(saved.id, holder.id);
            Assert.AreEqual(Guid.Empty, (Guid) SerializableUuid.Empty);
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
