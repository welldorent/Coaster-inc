using System;
using System.Collections.Generic;
using UnityEngine;
using CoasterInc.Core;
using CoasterInc.Data;

namespace CoasterInc.Systems
{
    /// <summary>
    /// Savoir-faire du joueur : technologies applicatives et types d'attractions maîtrisés (D55).
    /// Les recherches elles-mêmes (équipe, durée, coût) sont menées par ResearchManager (D57),
    /// qui appelle CompleteTechnology / UnlockRide à la fin. Rechercher avant la date historique coûte plus cher.
    /// Les brevets (découvertes généralistes) sont gérés par PatentManager : une technologie
    /// exige que ses brevets soient découverts, et paie une redevance s'ils appartiennent à la concurrence.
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

        [Header("=== SAVOIR-FAIRE ===")]
        [Tooltip("Identifiants des technologies débloquées")]
        [SerializeField] private List<string> unlockedTechIds = new List<string>();

        [Tooltip("Types d'attractions que le bureau d'études sait concevoir")]
        [SerializeField] private List<string> unlockedRideIds = new List<string>();

        private readonly HashSet<string> unlockedSet = new HashSet<string>();
        private readonly HashSet<string> rideSet = new HashSet<string>();

        public IReadOnlyCollection<string> UnlockedTechIds => unlockedSet;
        public IReadOnlyCollection<string> UnlockedRideIds => rideSet;

        /// <summary>Une technologie est-elle en cours de recherche (laboratoire ou centre externe) ?</summary>
        public bool IsResearchingTech(string techId) =>
            ResearchManager.Instance != null && ResearchManager.Instance.IsInResearch(ResearchKind.Technology, techId);

        // ===================================================================
        // ÉVÉNEMENTS
        // ===================================================================

        public event Action<TechnologyData> OnResearchCompleted;
        /// <summary>Un nouveau type d'attraction est maîtrisé</summary>
        public event Action<CoasterData> OnRideUnlocked;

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
            unlockedRideIds.Clear();
            rideSet.Clear();

            foreach (var t in GameDatabase.Technologies)
                if (t.unlockedAtStart) Unlock(t.id);
            AddStartRides();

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
            if (IsResearchingTech(tech.id)) { reason = "Recherche déjà en cours."; return false; }

            int year = GameManager.Time != null ? GameManager.Time.CurrentYear : GameConstants.STARTING_YEAR;
            if (year < tech.availableFromYear) { reason = $"Pas avant {tech.availableFromYear}."; return false; }

            foreach (var p in tech.prerequisites)
                if (!IsUnlocked(p.id)) { reason = $"Prérequis : {p.technologyName}."; return false; }

            PatentManager patents = GameManager.Patents;
            foreach (var p in tech.requiredPatents)
                if (patents != null && !patents.IsDiscovered(p))
                { reason = $"Brevet « {p.patentName} » pas encore découvert."; return false; }

            float rep = GameManager.Reputation != null ? GameManager.Reputation.CurrentReputation : 0f;
            if (rep < tech.minimumReputation) { reason = $"Réputation {tech.minimumReputation:F0} requise."; return false; }

            return true;
        }

        // ===================================================================
        // TYPES D'ATTRACTIONS (D55)
        // ===================================================================

        public bool IsRideUnlocked(string rideId) => rideSet.Contains(rideId);

        /// <summary>Types d'attractions maîtrisés, dans l'ordre de la base</summary>
        public List<CoasterData> GetUnlockedRides()
        {
            var list = new List<CoasterData>();
            foreach (CoasterData c in GameDatabase.Coasters) if (rideSet.Contains(c.id)) list.Add(c);
            return list;
        }

        /// <summary>
        /// Le type peut-il être recherché maintenant ? Il faut maîtriser ses technologies requises
        /// et que ses brevets soient découverts (par le joueur ou la concurrence).
        /// </summary>
        public bool CanResearchRide(CoasterData ride, out string reason)
        {
            reason = "";
            if (ride == null) { reason = "Type inconnu."; return false; }
            if (IsRideUnlocked(ride.id)) { reason = "Déjà maîtrisé."; return false; }
            if (ResearchManager.Instance != null && ResearchManager.Instance.IsInResearch(ResearchKind.Ride, ride.id))
            { reason = "Recherche déjà en cours."; return false; }
            foreach (TechnologyData t in ride.requiredTechnologies)
                if (!IsUnlocked(t.id)) { reason = $"Technologie requise : {t.technologyName}."; return false; }
            PatentManager patents = GameManager.Patents;
            if (patents != null)
                foreach (PatentData p in PatentManager.GetRideLineage(ride))
                    if (!patents.IsDiscovered(p)) { reason = $"Brevet « {p.patentName} » pas encore découvert."; return false; }
            return true;
        }

        /// <summary>Coût de base de la recherche d'un type (inflation + surcoût si en avance sur l'histoire)</summary>
        public float GetRideResearchCost(CoasterData ride)
        {
            int year = GameManager.Time != null ? GameManager.Time.CurrentYear : GameConstants.STARTING_YEAR;
            int yearsEarly = Mathf.Max(0, ride.yearInvented - year);
            float cost = ride.researchCost * (1f + yearsEarly * GameConstants.EARLY_RESEARCH_COST_PER_YEAR) * CalculationSystem.Inflation(year);
            return Mathf.Round(cost / 100f) * 100f;
        }

        /// <summary>Le joueur maîtrise désormais ce type d'attraction</summary>
        public void UnlockRide(string rideId)
        {
            if (string.IsNullOrEmpty(rideId) || !rideSet.Add(rideId)) return;
            unlockedRideIds.Add(rideId);
            CoasterData ride = GameDatabase.GetCoaster(rideId);
            if (ride != null) OnRideUnlocked?.Invoke(ride);
        }

        private void AddStartRides()
        {
            foreach (CoasterData c in GameDatabase.Coasters)
                if (c.unlockedAtStart && rideSet.Add(c.id)) unlockedRideIds.Add(c.id);
        }

        /// <summary>Coût total de recherche : coût de base + redevances dues à la concurrence</summary>
        public float GetResearchCost(TechnologyData tech) => GetBaseResearchCost(tech) + GetRoyaltyCost(tech);

        /// <summary>Redevance due à la concurrence pour les brevets exploités par cette recherche</summary>
        public float GetRoyaltyCost(TechnologyData tech)
        {
            if (GameManager.Patents == null) return 0f;
            return Mathf.Round(GetBaseResearchCost(tech) * GameManager.Patents.GetRoyaltyRate(tech) / 100f) * 100f;
        }

        /// <summary>Coût de recherche à l'année courante (inflation + surcoût si en avance sur l'histoire)</summary>
        public float GetBaseResearchCost(TechnologyData tech)
        {
            int year = GameManager.Time != null ? GameManager.Time.CurrentYear : GameConstants.STARTING_YEAR;
            int yearsEarly = Mathf.Max(0, tech.historicalFirstYear - year);
            float cost = tech.CalculateTotalResearchCost()
                       * (1f + yearsEarly * GameConstants.EARLY_RESEARCH_COST_PER_YEAR)
                       * CalculationSystem.Inflation(year);
            return Mathf.Round(cost / 100f) * 100f;
        }

        /// <summary>Durée de recherche avec l'équipe de référence (mois)</summary>
        public int GetResearchMonths(TechnologyData tech) =>
            Mathf.Max(1, Mathf.CeilToInt(tech.researchTimeDays / 30f));

        /// <summary>Années d'avance sur l'histoire si la recherche était lancée maintenant</summary>
        public int YearsAheadOfHistory(TechnologyData tech)
        {
            int year = GameManager.Time != null ? GameManager.Time.CurrentYear : GameConstants.STARTING_YEAR;
            return Mathf.Max(0, tech.historicalFirstYear - year);
        }

        /// <summary>Fin d'une recherche (appelé par ResearchManager)</summary>
        public void CompleteTechnology(string techId)
        {
            TechnologyData tech = GameDatabase.GetTechnology(techId);
            if (tech == null || IsUnlocked(tech.id)) return;
            Unlock(tech.id);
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
            unlockedTechIds = new List<string>(unlockedTechIds),
            unlockedRideIds = new List<string>(unlockedRideIds)
        };

        public void LoadFromSaveData(TechnologySaveData data)
        {
            unlockedTechIds.Clear(); unlockedSet.Clear();
            unlockedRideIds.Clear(); rideSet.Clear();
            foreach (string id in data.unlockedTechIds) Unlock(id);
            if (data.unlockedRideIds != null)
                foreach (string id in data.unlockedRideIds)
                    if (GameDatabase.GetCoaster(id) != null && rideSet.Add(id)) unlockedRideIds.Add(id);
            AddStartRides();
        }

#if UNITY_EDITOR
        [ContextMenu("Débloquer toutes les technologies")]
        private void DebugUnlockAll()
        {
            foreach (var t in GameDatabase.Technologies) Unlock(t.id);
        }

        [ContextMenu("Débloquer tous les types d'attractions")]
        private void DebugUnlockRides()
        {
            foreach (var c in GameDatabase.Coasters) UnlockRide(c.id);
        }
#endif
    }

    /// <summary>Données de sauvegarde du TechnologyManager</summary>
    [Serializable]
    public class TechnologySaveData
    {
        public List<string> unlockedTechIds = new List<string>();
        public List<string> unlockedRideIds = new List<string>();
    }
}
