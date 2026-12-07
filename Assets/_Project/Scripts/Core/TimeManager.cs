using UnityEngine;
using System;
using System.Collections.Generic;

namespace CoasterInc.Core
{
    /// <summary>
    /// Manager du temps et de la progression historique
    /// Gère l'écoulement du temps, les saisons, et notifie les autres systèmes
    /// Point central de la timeline 1950-2030
    /// </summary>
    public class TimeManager : MonoBehaviour
    {
        // ===================================================================
        // SINGLETON (accessible depuis GameManager)
        // ===================================================================

        private static TimeManager _instance;
        public static TimeManager Instance
        {
            get
            {
                if (_instance == null)
                    _instance = FindAnyObjectByType<TimeManager>();
                return _instance;
            }
        }

        // ===================================================================
        // DATE COURANTE
        // ===================================================================

        [Header("=== DATE & TEMPS ===")]

        [Tooltip("Année courante dans le jeu")]
        [SerializeField] private int currentYear = GameConstants.STARTING_YEAR;

        [Tooltip("Mois courant (1 = Janvier, 12 = Décembre)")]
        [SerializeField] [Range(1, 12)] private int currentMonth = 1;

        [Tooltip("Jour courant (1-28/30/31 selon le mois)")]
        [SerializeField] [Range(1, 31)] private int currentDay = 1;

        // Propriétés publiques en lecture seule
        public int CurrentYear  => currentYear;
        public int CurrentMonth => currentMonth;
        public int CurrentDay   => currentDay;

        /// <summary>
        /// Saison courante calculée à partir du mois
        /// </summary>
        public Season CurrentSeason => GetSeasonFromMonth(currentMonth);

        /// <summary>
        /// Nombre d'années écoulées depuis le début de la partie
        /// </summary>
        public int YearsElapsed => currentYear - GameConstants.STARTING_YEAR;

        /// <summary>
        /// Retourne la date formatée pour l'UI (ex: "Mars 1952")
        /// </summary>
        public string FormattedDate => $"{GetMonthName(currentMonth)} {currentYear}";

        // ===================================================================
        // VITESSE DU TEMPS
        // ===================================================================

        [Header("=== VITESSE DU TEMPS ===")]

        [Tooltip("Vitesse d'écoulement du temps (multiplicateur)")]
        [SerializeField] private float timeSpeed = 1f;

        [Tooltip("Le temps est-il en pause ?")]
        [SerializeField] private bool isPaused = false;

        /// <summary>Nombre de secondes réelles nécessaires pour simuler 1 mois de jeu</summary>
        private float secondsPerGameMonth;

        /// <summary>Accumulateur de temps pour déclencher les ticks mensuels</summary>
        private float timeAccumulator = 0f;

        // Vitesses disponibles
        public static readonly float[] AVAILABLE_SPEEDS = { 1f, 2f, 3f };

        public float TimeSpeed => timeSpeed;
        public bool  IsPaused  => isPaused;

        // ===================================================================
        // ÉVÉNEMENTS (abonnez-vous pour réagir au temps)
        // ===================================================================

        /// <summary>Déclenché chaque jour simulé</summary>
        public event Action<int, int, int> OnDayPassed;            // (année, mois, jour)

        /// <summary>Déclenché chaque mois simulé — principal tick de gameplay</summary>
        public event Action<int, int> OnMonthPassed;               // (année, mois)

        /// <summary>Déclenché chaque année simulée</summary>
        public event Action<int> OnYearPassed;                     // (année)

        /// <summary>Déclenché quand une nouvelle saison commence</summary>
        public event Action<Season> OnSeasonChanged;               // (nouvelle saison)

        /// <summary>Déclenché quand la vitesse du temps change</summary>
        public event Action<float, bool> OnTimeSpeedChanged;       // (vitesse, estEnPause)

        // ===================================================================
        // DONNÉES INTERNES
        // ===================================================================

        /// <summary>Saison précédente pour détecter les changements</summary>
        private Season lastSeason;

        /// <summary>Nombre de jours dans chaque mois (sans tenir compte des années bissextiles)</summary>
        private static readonly int[] DAYS_IN_MONTH = { 0, 31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31 };

        // ===================================================================
        // LIFECYCLE UNITY
        // ===================================================================

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;

            // Calcul : YEAR_DURATION_SECONDS / 12 mois = durée d'un mois en secondes réelles
            secondsPerGameMonth = GameConstants.YEAR_DURATION_SECONDS / 12f;

            lastSeason = CurrentSeason;
        }

        private void Update()
        {
            // Temps manuel : seul GameManager.AdvanceTime fait avancer les mois
            if (GameConstants.MANUAL_TIME || isPaused) return;

            // Accumuler le temps écoulé (modifié par la vitesse et le Time.timeScale Unity)
            timeAccumulator += Time.deltaTime * timeSpeed;

            // Quand on a accumulé assez de temps réel pour simuler un mois entier
            if (timeAccumulator >= secondsPerGameMonth)
            {
                timeAccumulator -= secondsPerGameMonth;
                AdvanceOneMonth();
            }
        }

        // ===================================================================
        // INITIALISATION
        // ===================================================================

        /// <summary>
        /// Initialise le TimeManager pour une nouvelle partie
        /// </summary>
        public void Initialize()
        {
            currentYear  = GameConstants.STARTING_YEAR;
            currentMonth = 1;
            currentDay   = 1;
            timeSpeed    = 1f;
            isPaused     = false;
            timeAccumulator = 0f;
            lastSeason   = CurrentSeason;

            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[TimeManager] Initialisé — Départ : {FormattedDate}");
        }

        /// <summary>
        /// Réinitialise le TimeManager (appelé par GameManager.Reset)
        /// </summary>
        public void Reset()
        {
            Initialize();
        }

        // ===================================================================
        // PROGRESSION DU TEMPS
        // ===================================================================

        /// <summary>
        /// Avance le temps d'un mois — cœur de la simulation
        /// </summary>
        private void AdvanceOneMonth()
        {
            // --- Avancer le jour symbolique (on simule le 1er de chaque mois) ---
            currentDay = 1;

            // --- Avancer le mois ---
            currentMonth++;
            if (currentMonth > 12)
            {
                currentMonth = 1;
                currentYear++;
                OnYearPassed?.Invoke(currentYear);

                if (GameConstants.DEBUG_MODE)
                    Debug.Log($"[TimeManager] Nouvelle année : {currentYear}");

                // Vérifier fin du jeu
                if (currentYear > GameConstants.ENDING_YEAR)
                {
                    Debug.Log("[TimeManager] Fin de la période de jeu atteinte (2030)");
                    SetPaused(true);
                    return;
                }
            }

            // --- Notifier le tick mensuel ---
            OnMonthPassed?.Invoke(currentYear, currentMonth);
            OnDayPassed?.Invoke(currentYear, currentMonth, currentDay);

            // --- Vérifier changement de saison ---
            Season newSeason = CurrentSeason;
            if (newSeason != lastSeason)
            {
                lastSeason = newSeason;
                OnSeasonChanged?.Invoke(newSeason);

                if (GameConstants.DEBUG_MODE)
                    Debug.Log($"[TimeManager] Nouvelle saison : {newSeason} ({FormattedDate})");
            }
        }

        /// <summary>
        /// Avance le temps de N mois d'un coup (utile pour les sauts temporels et le debug)
        /// </summary>
        public void AdvanceMonths(int months)
        {
            for (int i = 0; i < months; i++)
                AdvanceOneMonth();
        }

        // ===================================================================
        // CONTRÔLE DE LA VITESSE
        // ===================================================================

        /// <summary>
        /// Met le temps en pause ou le reprend
        /// </summary>
        public void SetPaused(bool pause)
        {
            isPaused = pause;
            OnTimeSpeedChanged?.Invoke(timeSpeed, isPaused);

            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[TimeManager] {(pause ? "Pause" : "Reprise")} du temps");
        }

        /// <summary>
        /// Bascule entre pause et jeu
        /// </summary>
        public void TogglePause()
        {
            SetPaused(!isPaused);
        }

        /// <summary>
        /// Définit la vitesse du temps (1x, 2x ou 3x)
        /// </summary>
        public void SetTimeSpeed(float speed)
        {
            // Valider que la vitesse est dans les valeurs autorisées
            bool valid = false;
            foreach (float s in AVAILABLE_SPEEDS)
            {
                if (Mathf.Approximately(s, speed)) { valid = true; break; }
            }

            if (!valid)
            {
                Debug.LogWarning($"[TimeManager] Vitesse invalide : {speed}. Valeurs acceptées : 1, 2, 3");
                return;
            }

            timeSpeed = speed;
            OnTimeSpeedChanged?.Invoke(timeSpeed, isPaused);

            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[TimeManager] Vitesse du temps : {speed}x");
        }

        // ===================================================================
        // UTILITAIRES DE DATE
        // ===================================================================

        /// <summary>
        /// Retourne la saison correspondant à un mois donné (hémisphère nord)
        /// </summary>
        public static Season GetSeasonFromMonth(int month)
        {
            return month switch
            {
                3 or 4 or 5   => Season.Spring,
                6 or 7 or 8   => Season.Summer,
                9 or 10 or 11 => Season.Autumn,
                _             => Season.Winter    // 12, 1, 2
            };
        }

        /// <summary>
        /// Retourne le nombre de jours dans un mois donné pour une année donnée
        /// </summary>
        public static int GetDaysInMonth(int month, int year)
        {
            if (month == 2 && IsLeapYear(year)) return 29;
            return DAYS_IN_MONTH[month];
        }

        /// <summary>
        /// Retourne vrai si l'année est bissextile
        /// </summary>
        public static bool IsLeapYear(int year)
        {
            return (year % 4 == 0 && year % 100 != 0) || (year % 400 == 0);
        }

        /// <summary>
        /// Retourne le nom du mois en français
        /// </summary>
        public static string GetMonthName(int month)
        {
            string[] names = {
                "", "Janvier", "Février", "Mars", "Avril", "Mai", "Juin",
                "Juillet", "Août", "Septembre", "Octobre", "Novembre", "Décembre"
            };
            return (month >= 1 && month <= 12) ? names[month] : "?";
        }

        /// <summary>
        /// Retourne le nom de la saison en français
        /// </summary>
        public static string GetSeasonName(Season season)
        {
            return season switch
            {
                Season.Spring => "Printemps",
                Season.Summer => "Été",
                Season.Autumn => "Automne",
                Season.Winter => "Hiver",
                _ => "?"
            };
        }

        /// <summary>
        /// Retourne le nombre de mois écoulés depuis le début de la partie
        /// </summary>
        public int TotalMonthsElapsed =>
            (currentYear - GameConstants.STARTING_YEAR) * 12 + (currentMonth - 1);

        /// <summary>
        /// Retourne vrai si une date donnée est déjà passée (utile pour les événements historiques)
        /// </summary>
        public bool HasDatePassed(int year, int month = 1)
        {
            if (currentYear > year) return true;
            if (currentYear == year && currentMonth >= month) return true;
            return false;
        }

        /// <summary>
        /// Retourne vrai si on est dans l'intervalle [startYear, endYear] (inclus)
        /// </summary>
        public bool IsInEra(int startYear, int endYear)
        {
            return currentYear >= startYear && currentYear <= endYear;
        }

        // ===================================================================
        // SERIALISATION (pour la sauvegarde)
        // ===================================================================

        /// <summary>
        /// Retourne les données de temps sérialisables pour la sauvegarde
        /// </summary>
        public TimeData GetSaveData()
        {
            return new TimeData
            {
                year      = currentYear,
                month     = currentMonth,
                day       = currentDay,
                timeSpeed = timeSpeed
            };
        }

        /// <summary>
        /// Charge les données de temps depuis une sauvegarde
        /// </summary>
        public void LoadFromSaveData(TimeData data)
        {
            currentYear  = data.year;
            currentMonth = data.month;
            currentDay   = data.day;
            timeSpeed    = data.timeSpeed;
            isPaused     = false;
            lastSeason   = CurrentSeason;

            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[TimeManager] Chargé depuis sauvegarde — Date : {FormattedDate}");
        }

        // ===================================================================
        // DEBUG (Editor uniquement)
        // ===================================================================

#if UNITY_EDITOR
        [ContextMenu("Avancer d'1 mois")]
        private void DebugAdvanceOneMonth() => AdvanceOneMonth();

        [ContextMenu("Avancer d'1 an")]
        private void DebugAdvanceOneYear() => AdvanceMonths(12);

        [ContextMenu("Avancer de 5 ans")]
        private void DebugAdvanceFiveYears() => AdvanceMonths(60);

        [ContextMenu("Afficher date courante")]
        private void DebugPrintDate() =>
            Debug.Log($"[TimeManager] Date : {FormattedDate} | Saison : {GetSeasonName(CurrentSeason)} | Mois joués : {TotalMonthsElapsed}");
#endif
    }

    // ===================================================================
    // STRUCTURE DE SAUVEGARDE
    // ===================================================================

    /// <summary>
    /// Données du TimeManager sérialisables pour la sauvegarde JSON
    /// </summary>
    [Serializable]
    public class TimeData
    {
        public int   year;
        public int   month;
        public int   day;
        public float timeSpeed;
    }
}
