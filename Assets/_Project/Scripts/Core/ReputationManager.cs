using UnityEngine;
using System;
using System.Collections.Generic;

namespace CoasterInc.Core
{
    /// <summary>
    /// Manager de la réputation du joueur
    /// La réputation (0-100) influence l'accès aux contrats, aux technologies,
    /// aux employés de qualité et à l'ouverture de parcs.
    /// Elle évolue selon les actions du joueur et décroît naturellement avec le temps.
    /// </summary>
    public class ReputationManager : MonoBehaviour
    {
        // ===================================================================
        // ÉTAT DE LA RÉPUTATION
        // ===================================================================

        [Header("=== RÉPUTATION ===")]

        [Tooltip("Réputation actuelle du joueur (0-100)")]
        [SerializeField] [Range(0f, 100f)] private float currentReputation = GameConstants.STARTING_REPUTATION;

        [Tooltip("Réputation maximale atteinte depuis le début")]
        [SerializeField] private float peakReputation = GameConstants.STARTING_REPUTATION;

        // Propriétés publiques
        public float CurrentReputation => currentReputation;
        public float PeakReputation    => peakReputation;

        /// <summary>
        /// Niveau de réputation calculé à partir de la valeur numérique
        /// </summary>
        public ReputationLevel CurrentLevel => GetReputationLevel(currentReputation);

        /// <summary>
        /// Réputation normalisée entre 0 et 1 (utile pour l'UI)
        /// </summary>
        public float ReputationNormalized => currentReputation / GameConstants.MAX_REPUTATION;

        // ===================================================================
        // MODIFICATEURS ACTIFS
        // ===================================================================

        [Header("=== MODIFICATEURS ===")]

        [Tooltip("Liste des bonus/malus temporaires actifs")]
        [SerializeField] private List<ReputationModifier> activeModifiers = new List<ReputationModifier>();

        // ===================================================================
        // ÉVÉNEMENTS
        // ===================================================================

        /// <summary>Déclenché quand la réputation change</summary>
        public event Action<float, float> OnReputationChanged;         // (ancienne, nouvelle)

        /// <summary>Déclenché quand le niveau de réputation change</summary>
        public event Action<ReputationLevel, ReputationLevel> OnLevelChanged; // (ancien, nouveau)

        /// <summary>Déclenché quand un nouveau palier est débloqué</summary>
        public event Action<ReputationLevel> OnLevelUnlocked;

        // ===================================================================
        // DONNÉES INTERNES
        // ===================================================================

        private ReputationLevel lastLevel;

        // ===================================================================
        // LIFECYCLE UNITY
        // ===================================================================

        private void Awake()
        {
            lastLevel = CurrentLevel;
        }

        private void OnEnable()
        {
            // S'abonner aux événements du TimeManager
            if (TimeManager.Instance != null)
            {
                TimeManager.Instance.OnYearPassed  += HandleYearPassed;
                TimeManager.Instance.OnMonthPassed += HandleMonthPassed;
            }
        }

        private void OnDisable()
        {
            if (TimeManager.Instance != null)
            {
                TimeManager.Instance.OnYearPassed  -= HandleYearPassed;
                TimeManager.Instance.OnMonthPassed -= HandleMonthPassed;
            }
        }

        // ===================================================================
        // INITIALISATION
        // ===================================================================

        /// <summary>
        /// Initialise le ReputationManager pour une nouvelle partie
        /// </summary>
        public void Initialize()
        {
            currentReputation = GameConstants.STARTING_REPUTATION;
            peakReputation    = GameConstants.STARTING_REPUTATION;
            activeModifiers.Clear();
            lastLevel = CurrentLevel;

            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[ReputationManager] Initialisé — Réputation : {currentReputation} ({CurrentLevel})");
        }

        /// <summary>
        /// Réinitialise le manager (appelé par GameManager.Reset)
        /// </summary>
        public void Reset()
        {
            Initialize();
        }

        // ===================================================================
        // MODIFICATION DE LA RÉPUTATION
        // ===================================================================

        /// <summary>
        /// Ajoute des points de réputation avec une raison loggée
        /// </summary>
        public void AddReputation(float amount, string reason = "")
        {
            if (amount <= 0) return;
            ApplyReputationChange(amount, reason);
        }

        /// <summary>
        /// Retire des points de réputation avec une raison loggée
        /// </summary>
        public void RemoveReputation(float amount, string reason = "")
        {
            if (amount <= 0) return;
            ApplyReputationChange(-amount, reason);
        }

        /// <summary>
        /// Applique un changement de réputation et déclenche les événements nécessaires
        /// </summary>
        private void ApplyReputationChange(float delta, string reason)
        {
            float oldReputation = currentReputation;
            ReputationLevel oldLevel = CurrentLevel;

            // Appliquer le delta et rester dans les bornes [0, 100]
            currentReputation = Mathf.Clamp(
                currentReputation + delta,
                GameConstants.MIN_REPUTATION,
                GameConstants.MAX_REPUTATION
            );

            // Mettre à jour le pic
            if (currentReputation > peakReputation)
                peakReputation = currentReputation;

            // Logger si debug
            if (GameConstants.DEBUG_MODE && !string.IsNullOrEmpty(reason))
            {
                string sign = delta >= 0 ? "+" : "";
                Debug.Log($"[ReputationManager] {sign}{delta:F1} réputation ({reason}) → {currentReputation:F1}");
            }

            // Déclencher l'événement de changement
            if (!Mathf.Approximately(oldReputation, currentReputation))
                OnReputationChanged?.Invoke(oldReputation, currentReputation);

            // Vérifier changement de niveau
            ReputationLevel newLevel = CurrentLevel;
            if (newLevel != oldLevel)
            {
                OnLevelChanged?.Invoke(oldLevel, newLevel);

                // Si on monte de niveau, déclencher l'événement de déblocage
                if (newLevel > oldLevel)
                    OnLevelUnlocked?.Invoke(newLevel);

                lastLevel = newLevel;

                if (GameConstants.DEBUG_MODE)
                    Debug.Log($"[ReputationManager] Niveau changé : {oldLevel} → {newLevel}");
            }
        }

        // ===================================================================
        // RACCOURCIS — ACTIONS DU GAMEPLAY
        // ===================================================================

        /// <summary>Contrat réussi — gain de réputation</summary>
        public void OnContractCompleted(bool isExceptional = false)
        {
            float gain = GameConstants.REPUTATION_GAIN_CONTRACT;
            if (isExceptional) gain *= 2f;
            AddReputation(gain, "Contrat réussi");
        }

        /// <summary>Contrat échoué — perte de réputation</summary>
        public void OnContractFailed()
        {
            RemoveReputation(GameConstants.REPUTATION_LOSS_FAILED_CONTRACT, "Contrat échoué");
        }

        /// <summary>Prix remporté — gain important</summary>
        public void OnAwardWon(string awardName = "")
        {
            AddReputation(GameConstants.REPUTATION_GAIN_AWARD, $"Prix remporté : {awardName}");
        }

        /// <summary>Accident sur une attraction — perte importante</summary>
        public void OnAccidentOccurred(bool isMajor = false)
        {
            float loss = isMajor
                ? GameConstants.REPUTATION_LOSS_ACCIDENT * 2f
                : GameConstants.REPUTATION_LOSS_ACCIDENT;
            RemoveReputation(loss, isMajor ? "Accident majeur" : "Accident mineur");
        }

        /// <summary>Brevet découvert en premier — bonus de réputation</summary>
        public void OnPatentDiscovered()
        {
            AddReputation(GameConstants.PATENT_REPUTATION_BONUS, "Premier brevet découvert");
        }

        /// <summary>Coaster innovant construit — gain selon le score d'innovation</summary>
        public void OnInnovativeCoasterBuilt(float innovationScore)
        {
            // innovationScore entre 0 et 1
            float gain = Mathf.Lerp(0.5f, 5f, innovationScore);
            AddReputation(gain, "Coaster innovant construit");
        }

        // ===================================================================
        // MODIFICATEURS TEMPORAIRES
        // ===================================================================

        /// <summary>
        /// Ajoute un modificateur temporaire de réputation (bonus ou malus sur N mois)
        /// </summary>
        public void AddTemporaryModifier(string name, float valuePerMonth, int durationMonths)
        {
            activeModifiers.Add(new ReputationModifier
            {
                name            = name,
                valuePerMonth   = valuePerMonth,
                monthsRemaining = durationMonths
            });

            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[ReputationManager] Modificateur ajouté : {name} ({valuePerMonth:+0.0;-0.0}/mois × {durationMonths} mois)");
        }

        /// <summary>
        /// Applique et fait vieillir tous les modificateurs actifs
        /// </summary>
        private void ProcessModifiers()
        {
            for (int i = activeModifiers.Count - 1; i >= 0; i--)
            {
                ReputationModifier mod = activeModifiers[i];
                ApplyReputationChange(mod.valuePerMonth, mod.name);

                mod.monthsRemaining--;
                activeModifiers[i] = mod;

                if (mod.monthsRemaining <= 0)
                {
                    if (GameConstants.DEBUG_MODE)
                        Debug.Log($"[ReputationManager] Modificateur expiré : {mod.name}");
                    activeModifiers.RemoveAt(i);
                }
            }
        }

        // ===================================================================
        // ABONNEMENTS TIMEMANAGER
        // ===================================================================

        /// <summary>
        /// Chaque mois : appliquer les modificateurs temporaires
        /// </summary>
        private void HandleMonthPassed(int year, int month)
        {
            ProcessModifiers();
        }

        /// <summary>
        /// Chaque année : décroissance naturelle de la réputation
        /// </summary>
        private void HandleYearPassed(int year)
        {
            float decay = currentReputation * GameConstants.REPUTATION_DECAY_RATE;
            if (decay > 0.1f) // Seuil minimum pour éviter les micro-variations
                RemoveReputation(decay, "Décroissance naturelle");
        }

        // ===================================================================
        // UTILITAIRES
        // ===================================================================

        /// <summary>
        /// Retourne le niveau de réputation correspondant à une valeur numérique
        /// </summary>
        public static ReputationLevel GetReputationLevel(float reputation)
        {
            return reputation switch
            {
                >= 90f => ReputationLevel.Legendary,
                >= 75f => ReputationLevel.Renowned,
                >= 55f => ReputationLevel.Established,
                >= 35f => ReputationLevel.Known,
                >= 15f => ReputationLevel.Beginner,
                _      => ReputationLevel.Unknown
            };
        }

        /// <summary>
        /// Retourne le nom du niveau en français
        /// </summary>
        public static string GetLevelName(ReputationLevel level)
        {
            return level switch
            {
                ReputationLevel.Unknown    => "Inconnu",
                ReputationLevel.Beginner   => "Débutant",
                ReputationLevel.Known      => "Reconnu",
                ReputationLevel.Established => "Établi",
                ReputationLevel.Renowned   => "Réputé",
                ReputationLevel.Legendary  => "Légendaire",
                _ => "?"
            };
        }

        /// <summary>
        /// Retourne le seuil de réputation requis pour le niveau suivant
        /// </summary>
        public float ReputationToNextLevel()
        {
            return CurrentLevel switch
            {
                ReputationLevel.Unknown    => 15f  - currentReputation,
                ReputationLevel.Beginner   => 35f  - currentReputation,
                ReputationLevel.Known      => 55f  - currentReputation,
                ReputationLevel.Established => 75f - currentReputation,
                ReputationLevel.Renowned   => 90f  - currentReputation,
                _ => 0f // Déjà Légendaire
            };
        }

        /// <summary>
        /// Retourne vrai si le joueur a la réputation minimale requise
        /// </summary>
        public bool HasMinimumReputation(float required)
        {
            return currentReputation >= required;
        }

        // ===================================================================
        // SERIALISATION (sauvegarde)
        // ===================================================================

        public ReputationData GetSaveData()
        {
            return new ReputationData
            {
                currentReputation = this.currentReputation,
                peakReputation    = this.peakReputation,
                activeModifiers   = new List<ReputationModifier>(this.activeModifiers)
            };
        }

        public void LoadFromSaveData(ReputationData data)
        {
            currentReputation = data.currentReputation;
            peakReputation    = data.peakReputation;
            activeModifiers   = data.activeModifiers ?? new List<ReputationModifier>();
            lastLevel         = CurrentLevel;

            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[ReputationManager] Chargé — Réputation : {currentReputation:F1} ({CurrentLevel})");
        }

        // ===================================================================
        // DEBUG
        // ===================================================================

#if UNITY_EDITOR
        [ContextMenu("Afficher réputation")]
        private void DebugPrint() =>
            Debug.Log($"[ReputationManager] Réputation : {currentReputation:F1}/100 | Niveau : {GetLevelName(CurrentLevel)} | Pic : {peakReputation:F1}");

        [ContextMenu("+10 réputation")]
        private void DebugAdd() => AddReputation(10f, "Debug");

        [ContextMenu("-10 réputation")]
        private void DebugRemove() => RemoveReputation(10f, "Debug");

        [ContextMenu("Simuler accident")]
        private void DebugAccident() => OnAccidentOccurred(true);
#endif
    }

    // ===================================================================
    // TYPES ASSOCIÉS
    // ===================================================================

    /// <summary>
    /// Niveaux de réputation avec leurs seuils
    /// Unknown=0, Beginner=15, Known=35, Established=55, Renowned=75, Legendary=90
    /// </summary>
    public enum ReputationLevel
    {
        Unknown     = 0,    // 0-14   : Inconnu
        Beginner    = 1,    // 15-34  : Débutant
        Known       = 2,    // 35-54  : Reconnu
        Established = 3,    // 55-74  : Établi
        Renowned    = 4,    // 75-89  : Réputé
        Legendary   = 5     // 90-100 : Légendaire
    }

    /// <summary>
    /// Modificateur temporaire de réputation (bonus/malus sur une durée)
    /// </summary>
    [Serializable]
    public struct ReputationModifier
    {
        [Tooltip("Nom du modificateur (affiché dans l'UI)")]
        public string name;

        [Tooltip("Valeur appliquée chaque mois (positif = bonus, négatif = malus)")]
        public float valuePerMonth;

        [Tooltip("Nombre de mois restants")]
        public int monthsRemaining;
    }

    /// <summary>
    /// Données sérialisables du ReputationManager pour la sauvegarde
    /// </summary>
    [Serializable]
    public class ReputationData
    {
        public float currentReputation;
        public float peakReputation;
        public List<ReputationModifier> activeModifiers;
    }
}
