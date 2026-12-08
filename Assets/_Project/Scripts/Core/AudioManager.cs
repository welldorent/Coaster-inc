using System;
using System.Collections.Generic;
using UnityEngine;

namespace CoasterInc.Core
{
    /// <summary>Effets sonores du jeu</summary>
    public enum Sfx
    {
        Click,      // bouton
        Pop,        // bulle de points qui arrive
        Coin,       // argent reçu
        Success,    // inauguration réussie, recherche terminée
        Fail        // contrat perdu, mauvaise note
    }

    /// <summary>
    /// Son du jeu. Les effets sonores sont synthétisés en code au démarrage (aucun fichier
    /// à importer). La musique est jouée en boucle si un fichier audio nommé « music »
    /// est déposé dans Assets/_Project/Resources/Audio/. Respecte les réglages (GameSettings).
    /// Créé automatiquement au premier appel.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        private const int SAMPLE_RATE = 44100;
        private const string MUSIC_PATH = "Audio/music";
        private const float SFX_VOLUME = 0.5f;
        private const float MUSIC_VOLUME = 0.45f;
        private const float POP_MIN_INTERVAL = 0.06f;   // évite la cacophonie quand beaucoup de bulles arrivent

        private static AudioManager _instance;
        public static AudioManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("AudioManager");
                    DontDestroyOnLoad(go);
                    _instance = go.AddComponent<AudioManager>();
                }
                return _instance;
            }
        }

        private AudioSource sfxSource, musicSource;
        private readonly Dictionary<Sfx, AudioClip> clips = new Dictionary<Sfx, AudioClip>();
        private float lastPop;

        /// <summary>Une musique est installée dans Resources/Audio</summary>
        public bool HasMusic => musicSource != null && musicSource.clip != null;

        /// <summary>Joue un effet sonore (sans effet si les effets sont désactivés)</summary>
        public static void Play(Sfx sfx)
        {
            if (!GameSettings.SfxEnabled) return;
            AudioManager m = Instance;
            if (sfx == Sfx.Pop)
            {
                if (Time.unscaledTime - m.lastPop < POP_MIN_INTERVAL) return;
                m.lastPop = Time.unscaledTime;
            }
            if (m.clips.TryGetValue(sfx, out AudioClip clip))
                m.sfxSource.PlayOneShot(clip, GameSettings.Volume * SFX_VOLUME);
        }

        private void Awake()
        {
            if (_instance != null && _instance != this) { Destroy(gameObject); return; }
            _instance = this;

            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;

            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.loop = true;
            musicSource.clip = Resources.Load<AudioClip>(MUSIC_PATH);

            BuildClips();
            GameSettings.OnChanged += ApplySettings;
            ApplySettings();
        }

        private void OnDestroy()
        {
            GameSettings.OnChanged -= ApplySettings;
            if (_instance == this) _instance = null;
        }

        private void ApplySettings()
        {
            musicSource.volume = GameSettings.Volume * MUSIC_VOLUME;
            bool play = GameSettings.MusicEnabled && musicSource.clip != null;
            if (play && !musicSource.isPlaying) musicSource.Play();
            else if (!play && musicSource.isPlaying) musicSource.Stop();
        }

        // ===================================================================
        // SYNTHÈSE DES EFFETS
        // ===================================================================

        private void BuildClips()
        {
            clips[Sfx.Click]   = Tone("Click", 0.035f, k => 1500f, 90f);
            clips[Sfx.Pop]     = Tone("Pop", 0.09f, k => Mathf.Lerp(450f, 1100f, k), 35f);
            clips[Sfx.Coin]    = Notes("Coin", new[] { 987.77f, 1318.51f }, new[] { 0.08f, 0.24f }, 14f);
            clips[Sfx.Success] = Notes("Success", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, new[] { 0.09f, 0.09f, 0.09f, 0.4f }, 9f);
            clips[Sfx.Fail]    = Tone("Fail", 0.4f, k => Mathf.Lerp(392f, 196f, k), 6f);
        }

        /// <summary>Note à fréquence variable (k de 0 à 1 sur la durée), enveloppe exponentielle</summary>
        private static AudioClip Tone(string name, float duration, Func<float, float> frequency, float decay)
        {
            int count = Mathf.CeilToInt(SAMPLE_RATE * duration);
            var data = new float[count];
            Fill(data, 0, count, frequency, decay);
            return Make(name, data);
        }

        /// <summary>Suite de notes (arpège)</summary>
        private static AudioClip Notes(string name, float[] frequencies, float[] durations, float decay)
        {
            int total = 0;
            foreach (float d in durations) total += Mathf.CeilToInt(SAMPLE_RATE * d);
            var data = new float[total];
            int offset = 0;
            for (int i = 0; i < frequencies.Length; i++)
            {
                int count = Mathf.CeilToInt(SAMPLE_RATE * durations[i]);
                float f = frequencies[i];
                Fill(data, offset, count, k => f, decay);
                offset += count;
            }
            return Make(name, data);
        }

        private static void Fill(float[] data, int offset, int count, Func<float, float> frequency, float decay)
        {
            double phase = 0;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SAMPLE_RATE;
                float k = (float)i / count;
                phase += 2.0 * Math.PI * frequency(k) / SAMPLE_RATE;
                float attack = Mathf.Clamp01(t / 0.004f);
                float envelope = attack * Mathf.Exp(-decay * t);
                float wave = (float)(Math.Sin(phase) + 0.3 * Math.Sin(2.0 * phase));
                data[offset + i] = wave * envelope * 0.6f;
            }
        }

        private static AudioClip Make(string name, float[] data)
        {
            AudioClip clip = AudioClip.Create(name, data.Length, 1, SAMPLE_RATE, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
