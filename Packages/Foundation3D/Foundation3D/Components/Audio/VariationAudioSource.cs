#nullable enable
using System;
using NaughtyAttributes;
using RamenSea.Foundation.General;
using RamenSea.Foundation.Extensions;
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
            this.FindAudioSource();
            if (this.predictableRandom != null)
            {
                this.audioSource.pitch = this.predictableRandom.Next(this.minPitch, this.maxPitch);
                this.audioSource.volume = this.predictableRandom.Next(this.minVolume, this.maxVolume);
            }
            else
            {
                this.audioSource.pitch = Random.Range(this.minPitch, this.maxPitch);
                this.audioSource.volume = Random.Range(this.minVolume, this.maxVolume);
            }
            this.audioSource.Play();
        }

        protected virtual void OnValidate() => this.FindAudioSource();

        private void FindAudioSource()
        {
            if (this.audioSource == null)
            {
                this.audioSource = this.gameObject.GetComponent<AudioSource>();
            }
        }
    }
}
