#nullable enable
using System;
using NaughtyAttributes;
using RamenSea.Foundation.Extensions;
using RamenSea.Foundation.General;
using UnityEngine;
using Random = UnityEngine.Random;

namespace RamenSea.Foundation3D.Components.Audio
{
    /// <summary>
    /// Plays the clip of an AudioSource with a random pitch and volume. Set predictableRandom for repeatable values.
    /// </summary>
    public class VariationAudioSource : MonoBehaviour
    {
        [SerializeField] public float minPitch = 1.0f;
        [SerializeField] public float maxPitch = 1.0f;
        [SerializeField] public float minVolume = 1.0f;
        [SerializeField] public float maxVolume = 1.0f;
        [SerializeField] public AudioSource audioSource = null!;

        [NonSerialized] public PredictableRandom? predictableRandom;

        [Button("Test Play", EButtonEnableMode.Playmode)]
        public virtual void Play()
        {
            FindAudioSource();
            if (predictableRandom != null)
            {
                audioSource.pitch = predictableRandom.Next(minPitch, maxPitch);
                audioSource.volume = predictableRandom.Next(minVolume, maxVolume);
            }
            else
            {
                audioSource.pitch = Random.Range(minPitch, maxPitch);
                audioSource.volume = Random.Range(minVolume, maxVolume);
            }
            audioSource.Play();
        }

        protected virtual void OnValidate() => FindAudioSource();

        private void FindAudioSource()
        {
            if (audioSource == null)
            {
                audioSource = gameObject.GetComponent<AudioSource>();
            }
        }
    }
}
