using System;
using UnityEngine;

namespace CoasterInc.Core
{
    /// <summary>
    /// Réglages du joueur (menu Options), conservés d'une session à l'autre avec PlayerPrefs.
    /// Indépendants de la partie : ils ne font pas partie des sauvegardes.
    /// </summary>
    public static class GameSettings
    {
        private const string PREFIX = "CoasterInc.Settings.";

        private const bool  DEFAULT_MUSIC = true;
        private const bool  DEFAULT_SFX = true;
        private const float DEFAULT_VOLUME = 0.8f;
        private const bool  DEFAULT_SHOW_INTRO = true;
        private const bool  DEFAULT_AUTO_PAUSE = true;

        /// <summary>Déclenché à chaque modification d'un réglage</summary>
        public static event Action OnChanged;

        public static bool MusicEnabled
        {
            get => GetBool("Music", DEFAULT_MUSIC);
            set => SetBool("Music", value);
        }

        public static bool SfxEnabled
        {
            get => GetBool("Sfx", DEFAULT_SFX);
            set => SetBool("Sfx", value);
        }

        /// <summary>Volume général, de 0 à 1</summary>
        public static float Volume
        {
            get => PlayerPrefs.GetFloat(PREFIX + "Volume", DEFAULT_VOLUME);
            set { PlayerPrefs.SetFloat(PREFIX + "Volume", Mathf.Clamp01(value)); Save(); }
        }

        /// <summary>Afficher la présentation du jeu au début de chaque nouvelle partie</summary>
        public static bool ShowIntro
        {
            get => GetBool("ShowIntro", DEFAULT_SHOW_INTRO);
            set => SetBool("ShowIntro", value);
        }

        /// <summary>Le temps se met en pause tout seul sur les événements importants (coaster terminé, recherche terminée...)</summary>
        public static bool AutoPause
        {
            get => GetBool("AutoPause", DEFAULT_AUTO_PAUSE);
            set => SetBool("AutoPause", value);
        }

        /// <summary>Remet tous les réglages à leur valeur par défaut</summary>
        public static void ResetToDefaults()
        {
            PlayerPrefs.SetInt(PREFIX + "Music", DEFAULT_MUSIC ? 1 : 0);
            PlayerPrefs.SetInt(PREFIX + "Sfx", DEFAULT_SFX ? 1 : 0);
            PlayerPrefs.SetFloat(PREFIX + "Volume", DEFAULT_VOLUME);
            PlayerPrefs.SetInt(PREFIX + "ShowIntro", DEFAULT_SHOW_INTRO ? 1 : 0);
            PlayerPrefs.SetInt(PREFIX + "AutoPause", DEFAULT_AUTO_PAUSE ? 1 : 0);
            Save();
        }

        private static bool GetBool(string key, bool fallback) => PlayerPrefs.GetInt(PREFIX + key, fallback ? 1 : 0) == 1;

        private static void SetBool(string key, bool value)
        {
            PlayerPrefs.SetInt(PREFIX + key, value ? 1 : 0);
            Save();
        }

        private static void Save()
        {
            PlayerPrefs.Save();
            OnChanged?.Invoke();
        }
    }
}
