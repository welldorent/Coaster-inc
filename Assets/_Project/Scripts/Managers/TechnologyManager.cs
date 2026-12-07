using System;
using System.Collections.Generic;
using UnityEngine;
using CoasterInc.Core;
using CoasterInc.Data;

namespace CoasterInc.Systems
{
    /// <summary>
    /// Gère l'arbre de recherche : technologies débloquées, recherche en cours, brevets.
    /// Une seule recherche à la fois (GameConstants.MAX_CONCURRENT_RESEARCH) ; son coût
    /// est payé au lancement. Rechercher une technologie avant sa date historique
    /// coûte plus cher mais peut rapporter un brevet (réputation + prime sur les contrats).
    /// </summary>
    public class TechnologyManager : MonoBehaviour
    {
        // ===================================================================
        // SINGLETON
        // ===================================================================

        private static TechnologyManager _instance;
        public static TechnologyManager Instance
        {
            get
            {
                if (_instance == null) _instance = FindAnyObjectByType<TechnologyManager>();
                return _instance;
            }
        }

        // ===================================================================
        // ÉTAT
        // ===================================================================

        [Header("=== RECHERCHE ===")]
        [Tooltip("Identifiants des technologies débloquées")]
        [SerializeField] private List<string> unlockedTechIds = new List<string>();

        [Tooltip("Technologie en cours de recherche (vide = aucune)")]
        [SerializeField] private string currentResearchId = "";

        [Tooltip("Mois de recherche écoulés")]
        [SerializeField] private int researchMonthsDone;

        [Tooltip("Durée totale de la recherche en cours (mois)")]
        [SerializeField] private int researchMonthsTotal;

        [Header("=== BREVETS ===")]
        [SerializeField] private List<Patent> patents = new List<Patent>();

        private readonly HashSet<string> unlockedSet = new HashSet<string>();

        public IReadOnlyCollection<string> UnlockedTechIds => unlockedSet;
        public IReadOnlyList<Patent> Patents => patents;
        public bool IsResearching => !string.IsNullOrEmpty(currentResearchId);
        public TechnologyData CurrentResearch => GameDatabase.GetTechnology(currentResearchId);
        public float ResearchProgress => researchMonthsTotal > 0 ? (float)researchMonthsDone / researchMonthsTotal : 0f;
        public int ResearchMonthsRemaining => Mathf.Max(0, researchMonthsTotal - researchMonthsDone);

        // ===================================================================
        // ÉVÉNEMENTS
        // ===================================================================

        public event Action<TechnologyData> OnResearchStarted;
        public event Action<TechnologyData> OnResearchCompleted;
        public event Action<TechnologyData> OnPatentGranted;

        // ===================================================================
        // LIFECYCLE UNITY
        // ===================================================================

        private void Awake()
        {
            if (_instance != null && _instance != this) { Destroy(this); return; }
            _instance = this;
        }

        // ===================================================================
        // INITIALISATION
        // ===================================================================

        /// <summary>Nouvelle partie : seules les technologies de départ sont débloquées</summary>
        public void Initialize()
        {
            unlockedTechIds.Clear();
            unlockedSet.Clear();
            patents.Clear();
            currentResearchId = "";
            researchMonthsDone = researchMonthsTotal = 0;

            foreach (var t in GameDatabase.Technologies)
                if (t.unlockedAtStart) Unlock(t.id);

            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[TechnologyManager] Initialisé — {unlockedSet.Count} technologies de départ");
        }

        public void Reset() => Initialize();

        // ===================================================================
        // REQUÊTES
        // ===================================================================

        public bool IsUnlocked(string techId) => unlockedSet.Contains(techId);

        /// <summary>
        /// Indique si une technologie peut être recherchée maintenant.
        /// </summary>
        /// <param name="reason">Explication si ce n'est pas possible</param>
        public bool CanResearch(TechnologyData tech, out string reason)
        {
            reason = "";
            if (tech == null) { reason = "Technologie inconnue."; return false; }
            if (IsUnlocked(tech.id)) { reason = "Déjà maîtrisée."; return false; }
            if (IsResearching) { reason = "Une recherche est déjà en cours."; return false; }

            int year = GameManager.Time != null ? GameManager.Time.CurrentYear : GameConstants.STARTING_YEAR;
            if (year < tech.availableFromYear) { reason = $"Pas avant {tech.availableFromYear}."; return false; }

            foreach (var p in tech.prerequisites)
                if (!IsUnlocked(p.id)) { reason = $"Prérequis : {p.technologyName}."; return false; }

            foreach (var p in tech.requiredPatents)
                if (!IsPatentAvailable(p))
                { reason = $"Brevet « {p.technologyName} » (libre en {PatentPublicYear(p)})."; return false; }

            float rep = GameManager.Reputation != null ? GameManager.Reputation.CurrentReputation : 0f;
            if (rep < tech.minimumReputation) { reason = $"Réputation {tech.minimumReputation:F0} requise."; return false; }

            if (GameManager.Finance != null && !GameManager.Finance.CanAfford(GetResearchCost(tech)))
            { reason = "Fonds insuffisants."; return false; }

            return true;
        }

        /// <summary>
        /// Condition « brevet requis » : remplie si le joueur a breveté cette technologie, ou si le
        /// brevet de la concurrence (déposé l'année historique) a expiré et la technique est libre.
        /// </summary>
        public bool IsPatentAvailable(TechnologyData tech)
        {
            if (tech == null) return true;
            if (OwnsPatent(tech.id)) return true;
            int year = GameManager.Time != null ? GameManager.Time.CurrentYear : GameConstants.STARTING_YEAR;
            return year >= PatentPublicYear(tech);
        }

        /// <summary>Le joueur a déposé (un jour) le brevet de cette technologie</summary>
        public bool OwnsPatent(string techId) => patents.Exists(p => p.techId == techId);

        /// <summary>Année où le brevet historique tombe dans le domaine public</summary>
        public static int PatentPublicYear(TechnologyData tech) => tech.historicalFirstYear + GameConstants.PATENT_DURATION_YEARS;

        /// <summary>Coût de recherche à l'année courante (inflation + surcoût si en avance sur l'histoire)</summary>
        public float GetResearchCost(TechnologyData tech)
        {
            int year = GameManager.Time != null ? GameManager.Time.CurrentYear : GameConstants.STARTING_YEAR;
            int yearsEarly = Mathf.Max(0, tech.historicalFirstYear - year);
            float cost = tech.CalculateTotalResearchCost()
                       * (1f + yearsEarly * GameConstants.EARLY_RESEARCH_COST_PER_YEAR)
                       * CalculationSystem.Inflation(year);
            return Mathf.Round(cost / 100f) * 100f;
        }

        /// <summary>Durée de recherche en mois (un seul chercheur pour l'instant)</summary>
        public int GetResearchMonths(TechnologyData tech) =>
            Mathf.Max(1, Mathf.CeilToInt(tech.CalculateActualResearchTime(tech.minimumResearchers) / 30f));

        /// <summary>Années d'avance sur l'histoire si la recherche était lancée maintenant</summary>
        public int YearsAheadOfHistory(TechnologyData tech)
        {
            int year = GameManager.Time != null ? GameManager.Time.CurrentYear : GameConstants.STARTING_YEAR;
            return Mathf.Max(0, tech.historicalFirstYear - year);
        }

        /// <summary>Brevet actif sur une technologie ?</summary>
        public bool HasActivePatent(string techId)
        {
            int year = GameManager.Time != null ? GameManager.Time.CurrentYear : GameConstants.STARTING_YEAR;
            return patents.Exists(p => p.techId == techId && p.expiryYear > year);
        }

        // ===================================================================
        // ACTIONS DU JOUEUR
        // ===================================================================

        /// <summary>Lance la recherche d'une technologie (paiement immédiat)</summary>
        public bool StartResearch(string techId)
        {
            TechnologyData tech = GameDatabase.GetTechnology(techId);
            if (!CanResearch(tech, out string reason))
            {
                Debug.LogWarning($"[TechnologyManager] Recherche impossible ({techId}) : {reason}");
                return false;
            }

            float cost = GetResearchCost(tech);
            if (cost > 0f && !GameManager.Finance.RemoveMoney(cost, $"Recherche : {tech.technologyName}"))
                return false;

            currentResearchId   = tech.id;
            researchMonthsDone  = 0;
            researchMonthsTotal = GetResearchMonths(tech);
            OnResearchStarted?.Invoke(tech);

            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[TechnologyManager] Recherche lancée : {tech.technologyName} ({researchMonthsTotal} mois, {cost:N0} €)");
            return true;
        }

        /// <summary>Abandonne la recherche en cours (sans remboursement)</summary>
        public void CancelResearch()
        {
            currentResearchId = "";
            researchMonthsDone = researchMonthsTotal = 0;
        }

        // ===================================================================
        // TICK MENSUEL (appelé par le GameManager)
        // ===================================================================

        public void OnMonthTick(int year, int month)
        {
            if (!IsResearching) return;

            researchMonthsDone++;
            if (researchMonthsDone < researchMonthsTotal) return;

            TechnologyData tech = CurrentResearch;
            currentResearchId = "";
            researchMonthsDone = researchMonthsTotal = 0;
            if (tech == null) return;

            Unlock(tech.id);

            // Brevet : premier au monde (avant la date historique réelle)
            if (tech.isPatent && year < tech.historicalFirstYear)
            {
                patents.Add(new Patent { techId = tech.id, grantedYear = year, expiryYear = year + tech.patentDurationYears });
                GameManager.Reputation?.OnPatentDiscovered();
                OnPatentGranted?.Invoke(tech);
            }

            OnResearchCompleted?.Invoke(tech);

            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[TechnologyManager] Recherche terminée : {tech.technologyName}");
        }

        // ===================================================================
        // UTILITAIRES
        // ===================================================================

        private void Unlock(string techId)
        {
            if (unlockedSet.Add(techId)) unlockedTechIds.Add(techId);
        }

        // ===================================================================
        // SÉRIALISATION
        // ===================================================================

        public TechnologySaveData GetSaveData() => new TechnologySaveData
        {
            unlockedTechIds     = new List<string>(unlockedTechIds),
            currentResearchId   = currentResearchId,
            researchMonthsDone  = researchMonthsDone,
            researchMonthsTotal = researchMonthsTotal,
            patents             = new List<Patent>(patents)
        };

        public void LoadFromSaveData(TechnologySaveData data)
        {
            unlockedTechIds.Clear(); unlockedSet.Clear();
            foreach (string id in data.unlockedTechIds) Unlock(id);
            currentResearchId   = data.currentResearchId;
            researchMonthsDone  = data.researchMonthsDone;
            researchMonthsTotal = data.researchMonthsTotal;
            patents = new List<Patent>(data.patents);
        }

#if UNITY_EDITOR
        [ContextMenu("Débloquer toutes les technologies")]
        private void DebugUnlockAll()
        {
            foreach (var t in GameDatabase.Technologies) Unlock(t.id);
        }

        [ContextMenu("Terminer la recherche en cours")]
        private void DebugFinishResearch()
        {
            if (!IsResearching || GameManager.Time == null) return;
            researchMonthsDone = researchMonthsTotal - 1;
            OnMonthTick(GameManager.Time.CurrentYear, GameManager.Time.CurrentMonth);
        }
#endif
    }

    /// <summary>Brevet détenu par le joueur sur une technologie</summary>
    [Serializable]
    public class Patent
    {
        public string techId;
        public int grantedYear;
        public int expiryYear;
    }

    /// <summary>Données de sauvegarde du TechnologyManager</summary>
    [Serializable]
    public class TechnologySaveData
    {
        public List<string> unlockedTechIds = new List<string>();
        public string currentResearchId;
        public int researchMonthsDone;
        public int researchMonthsTotal;
        public List<Patent> patents = new List<Patent>();
    }
}
