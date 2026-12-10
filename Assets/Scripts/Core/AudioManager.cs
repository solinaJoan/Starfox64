using System;
using System.Collections.Generic;
using UnityEngine;

namespace RailShooter.Core
{
    /// <summary>
    /// Reprodueix la música i els efectes de so amb un petit grup d'AudioSources reutilitzables.
    /// Els sons són 2D (estil arcade): s'escolten igual independentment de la distància.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        [Serializable]
        private struct SfxEntry
        {
            public Sfx id;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume;
        }

        [SerializeField] private AudioClip music;
        [SerializeField, Range(0f, 1f)] private float musicVolume = 0.45f;
        [SerializeField] private SfxEntry[] sounds = Array.Empty<SfxEntry>();
        [SerializeField] private int voices = 16;
        [SerializeField] private float pitchVariation = 0.06f;

        public static AudioManager Instance { get; private set; }

        private readonly Dictionary<Sfx, SfxEntry> lookup = new();
        private AudioSource[] pool;
        private AudioSource musicSource;
        private int next;

        private void Awake()
        {
            Instance = this;
            foreach (SfxEntry e in sounds)
                lookup[e.id] = e;

            pool = new AudioSource[voices];
            for (int i = 0; i < voices; i++)
            {
                pool[i] = gameObject.AddComponent<AudioSource>();
                pool[i].playOnAwake = false;
            }

            if (music != null)
            {
                musicSource = gameObject.AddComponent<AudioSource>();
                musicSource.clip = music;
                musicSource.loop = true;
                musicSource.volume = musicVolume;
                musicSource.ignoreListenerPause = false;
                musicSource.Play();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        /// <summary>Reprodueix un efecte si hi ha un AudioManager a l'escena.</summary>
        public static void Play(Sfx id, float volumeScale = 1f) => Instance?.PlayInternal(id, volumeScale);

        public void FadeMusic(float targetVolume)
        {
            if (musicSource != null)
                musicSource.volume = targetVolume * musicVolume;
        }

        private void PlayInternal(Sfx id, float volumeScale)
        {
            if (!lookup.TryGetValue(id, out SfxEntry e) || e.clip == null)
                return;

            AudioSource src = pool[next];
            next = (next + 1) % pool.Length;
            src.pitch = 1f + UnityEngine.Random.Range(-pitchVariation, pitchVariation);
            src.PlayOneShot(e.clip, e.volume * volumeScale);
        }
    }
}
