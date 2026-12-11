using System;
using System.Collections;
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
        [Tooltip("Música del combat contra el boss. Substitueix la del nivell amb un fos quan apareix el boss.")]
        [SerializeField] private AudioClip bossMusic;
        [SerializeField, Range(0f, 1f)] private float bossMusicVolume = 0.3f;
        [SerializeField] private float crossfadeTime = 1.5f;
        [SerializeField] private SfxEntry[] sounds = Array.Empty<SfxEntry>();
        [SerializeField] private int voices = 16;
        [SerializeField] private float pitchVariation = 0.06f;

        public static AudioManager Instance { get; private set; }

        private readonly Dictionary<Sfx, SfxEntry> lookup = new();
        private AudioSource[] pool;
        private AudioSource musicSource;
        private float musicBaseVolume;   // volum propi de la pista que sona ara
        private float musicScale = 1f;   // atenuació demanada per FadeMusic (p. ex. al game over)
        private Coroutine crossfade;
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
                musicSource = CreateMusicSource(music);
                musicBaseVolume = musicVolume;
                musicSource.volume = musicVolume;
                musicSource.Play();
            }
        }

        private void OnEnable()
        {
            GameEvents.BossSpawned += OnBossSpawned;
            GameEvents.BossDefeated += OnBossDefeated;
        }

        private void OnDisable()
        {
            GameEvents.BossSpawned -= OnBossSpawned;
            GameEvents.BossDefeated -= OnBossDefeated;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        private AudioSource CreateMusicSource(AudioClip clip)
        {
            AudioSource src = gameObject.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.playOnAwake = false;
            src.ignoreListenerPause = false;
            return src;
        }

        // Quan apareix el boss, la música del nivell es fon cap a la del combat.
        private void OnBossSpawned(Enemies.BossController boss)
        {
            if (bossMusic == null)
                return;
            if (crossfade != null)
                StopCoroutine(crossfade);
            crossfade = StartCoroutine(CrossfadeTo(bossMusic, bossMusicVolume));
        }

        // En vèncer el boss, la música baixa perquè se senti el so de victòria.
        private void OnBossDefeated() => FadeMusic(0.4f);

        private IEnumerator CrossfadeTo(AudioClip clip, float targetVolume)
        {
            AudioSource from = musicSource;
            AudioSource to = CreateMusicSource(clip);
            to.volume = 0f;
            to.Play();
            float fromStart = from != null ? from.volume : 0f;

            for (float t = 0f; t < crossfadeTime; t += Time.deltaTime)
            {
                float k = t / crossfadeTime;
                if (from != null) from.volume = Mathf.Lerp(fromStart, 0f, k);
                to.volume = Mathf.Lerp(0f, targetVolume * musicScale, k);
                yield return null;
            }

            if (from != null) Destroy(from);
            musicSource = to;
            musicBaseVolume = targetVolume;
            musicSource.volume = targetVolume * musicScale;
            crossfade = null;
        }

        /// <summary>Reprodueix un efecte si hi ha un AudioManager a l'escena.</summary>
        public static void Play(Sfx id, float volumeScale = 1f) => Instance?.PlayInternal(id, volumeScale);

        public void FadeMusic(float targetVolume)
        {
            musicScale = targetVolume;
            if (musicSource != null && crossfade == null)
                musicSource.volume = targetVolume * musicBaseVolume;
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
