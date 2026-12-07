using System;
using System.Collections.Generic;
using UnityEngine;
using CoasterInc.Core;
using CoasterInc.Data;

namespace CoasterInc.Systems
{
    /// <summary>
    /// Gère la production des coasters conçus par le joueur.
    /// Un projet est lancé à partir d'un plan (CoasterDesign), souvent pour un contrat.
    /// Son coût est payé chaque mois pendant la construction ; à la fin, le coaster
    /// est livré au client via ContractSystem.DeliverContract.
    /// </summary>
    public class CoasterManager : MonoBehaviour
    {
        // ===================================================================
        // SINGLETON
        // ===================================================================

        private static CoasterManager _instance;
        public static CoasterManager Instance
        {
            get
            {
                if (_instance == null) _instance = FindAnyObjectByType<CoasterManager>();
                return _instance;
            }
        }

        // ===================================================================
        // ÉTAT
        // ===================================================================

        [Header("=== PRODUCTION ===")]
        [SerializeField] private List<CoasterProject> projects = new List<CoasterProject>();
        [SerializeField] private List<BuiltCoaster> builtCoasters = new List<BuiltCoaster>();
        [SerializeField] private int nextProjectId = 1;

        public IReadOnlyList<CoasterProject> Projects => projects;
        public IReadOnlyList<BuiltCoaster> BuiltCoasters => builtCoasters;
        public bool CanStartNewProject => projects.Count < GameConstants.MAX_CONCURRENT_PROJECTS;

        // ===================================================================
        // ÉVÉNEMENTS
        // ===================================================================

        public event Action<CoasterProject> OnProjectStarted;
        public event Action<CoasterProject> OnProjectCompleted;
        public event Action<CoasterProject> OnProjectCancelled;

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

        public void Initialize()
        {
            projects.Clear();
            builtCoasters.Clear();
            nextProjectId = 1;

            // Un contrat échoué (délai dépassé) arrête le projet associé
            if (ContractSystem.Instance != null)
            {
                ContractSystem.Instance.OnContractFailed -= HandleContractFailed;
                ContractSystem.Instance.OnContractFailed += HandleContractFailed;
            }

            if (GameConstants.DEBUG_MODE)
                Debug.Log("[CoasterManager] Initialisé");
        }

        public void Reset() => Initialize();

        private void OnDestroy()
        {
            if (ContractSystem.Instance != null)
                ContractSystem.Instance.OnContractFailed -= HandleContractFailed;
        }

        // ===================================================================
        // REQUÊTES
        // ===================================================================

        /// <summary>Évalue un plan avec les technologies du joueur à la date courante</summary>
        public CoasterStats Evaluate(CoasterDesign design, Contract contract = null)
        {
            var unlocked = TechnologyManager.Instance != null
                ? new HashSet<string>(TechnologyManager.Instance.UnlockedTechIds)
                : new HashSet<string>();
            int year = GameManager.Time != null ? GameManager.Time.CurrentYear : GameConstants.STARTING_YEAR;
            return CalculationSystem.Evaluate(design, unlocked, year, contract);
        }

        /// <summary>Projet en cours pour un contrat donné (null si aucun)</summary>
        public CoasterProject GetProjectForContract(int contractId) => projects.Find(p => p.contractId == contractId);

        /// <summary>Types de coasters que le joueur sait construire</summary>
        public List<CoasterData> GetUnlockedCoasterTypes()
        {
            var list = new List<CoasterData>();
            foreach (var c in GameDatabase.Coasters)
            {
                bool ok = true;
                foreach (var req in c.requiredTechnologies)
                    if (TechnologyManager.Instance == null || !TechnologyManager.Instance.IsUnlocked(req.id)) { ok = false; break; }
                if (ok) list.Add(c);
            }
            return list;
        }

        // ===================================================================
        // ACTIONS DU JOUEUR
        // ===================================================================

        /// <summary>
        /// Lance la production d'un coaster.
        /// </summary>
        /// <param name="design">Plan validé</param>
        /// <param name="contractId">Contrat à livrer (-1 = aucun, réservé aux ventes futures)</param>
        /// <param name="reason">Explication en cas de refus</param>
        public bool StartProject(CoasterDesign design, int contractId, out string reason)
        {
            reason = "";
            if (!CanStartNewProject) { reason = $"Atelier complet ({GameConstants.MAX_CONCURRENT_PROJECTS} projets maximum)."; return false; }

            Contract contract = null;
            if (contractId >= 0)
            {
                contract = FindActiveContract(contractId);
                if (contract == null) { reason = "Contrat introuvable ou terminé."; return false; }
                if (GetProjectForContract(contractId) != null) { reason = "Ce contrat a déjà un projet en cours."; return false; }
            }

            CoasterStats stats = Evaluate(design, contract);
            if (!stats.isValid) { reason = stats.errors[0]; return false; }
            if (contract != null && !stats.meetsRequirements) { reason = "Le plan ne respecte pas les exigences du client."; return false; }
            if (contract != null && stats.buildMonths > contract.monthsRemaining) { reason = "La construction finirait après la date limite."; return false; }

            var project = new CoasterProject
            {
                id = nextProjectId++,
                name = BuildName(design, contract),
                design = design.Clone(),
                contractId = contractId,
                totalCost = stats.cost,
                monthlyCost = Mathf.Round(stats.cost / stats.buildMonths),
                monthsTotal = stats.buildMonths,
                monthsDone = 0,
                pleasure = stats.pleasure,
                innovation = stats.innovation,
                quality = stats.quality,
                appliedTechIds = new List<string>(stats.appliedTechIds)
            };
            projects.Add(project);
            OnProjectStarted?.Invoke(project);

            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[CoasterManager] Projet lancé : {project.name} ({project.monthsTotal} mois, {project.totalCost:N0} €)");
            return true;
        }

        // ===================================================================
        // TICK MENSUEL (appelé par le GameManager, AVANT les contrats)
        // ===================================================================

        public void OnMonthTick(int year, int month)
        {
            for (int i = projects.Count - 1; i >= 0; i--)
            {
                CoasterProject p = projects[i];

                // Paiement mensuel de la construction (le découvert est autorisé)
                float payment = p.monthsDone == p.monthsTotal - 1 ? p.totalCost - p.paidSoFar : p.monthlyCost;
                if (payment > 0f)
                {
                    GameManager.Finance?.RemoveMoney(payment, $"Construction : {p.name}", allowDebt: true);
                    p.paidSoFar += payment;
                }

                p.monthsDone++;
                if (p.monthsDone >= p.monthsTotal)
                    CompleteProject(p, year);
            }
        }

        private void CompleteProject(CoasterProject p, int year)
        {
            projects.Remove(p);

            builtCoasters.Add(new BuiltCoaster
            {
                name = p.name,
                coasterId = p.design.coasterId,
                year = year,
                pleasure = p.pleasure,
                innovation = p.innovation,
                quality = p.quality,
                cost = p.totalCost,
                contractId = p.contractId
            });

            // Une attraction innovante fait parler d'elle
            GameManager.Reputation?.OnInnovativeCoasterBuilt(p.innovation / 100f);

            OnProjectCompleted?.Invoke(p);

            // Livraison au client
            if (p.contractId >= 0 && ContractSystem.Instance != null)
            {
                bool usesPatent = false;
                if (TechnologyManager.Instance != null)
                    foreach (string id in p.appliedTechIds)
                        if (TechnologyManager.Instance.HasActivePatent(id)) { usesPatent = true; break; }

                ContractSystem.Instance.DeliverContract(p.contractId, new ContractDelivery
                {
                    coasterType = GameDatabase.GetCoaster(p.design.coasterId)?.coasterType ?? CoasterType.Wooden,
                    maxSpeed = p.design.maxSpeed,
                    trackLength = p.design.trackLength,
                    inversions = p.design.inversions,
                    qualityScore = p.quality,
                    usesActivePatent = usesPatent
                });
            }

            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[CoasterManager] Coaster terminé : {p.name} (qualité {p.quality:P0})");
        }

        private void HandleContractFailed(Contract contract)
        {
            CoasterProject p = GetProjectForContract(contract.id);
            if (p == null) return;
            projects.Remove(p);
            OnProjectCancelled?.Invoke(p);
        }

        // ===================================================================
        // UTILITAIRES
        // ===================================================================

        private static Contract FindActiveContract(int id)
        {
            if (ContractSystem.Instance == null) return null;
            foreach (var c in ContractSystem.Instance.ActiveContracts)
                if (c.id == id) return c;
            return null;
        }

        private string BuildName(CoasterDesign design, Contract contract)
        {
            string typeName = GameDatabase.GetCoaster(design.coasterId)?.coasterName ?? "Coaster";
            return contract != null ? $"{typeName} pour {contract.clientName}" : $"{typeName} n°{nextProjectId}";
        }

        // ===================================================================
        // SÉRIALISATION
        // ===================================================================

        public CoasterSaveData GetSaveData() => new CoasterSaveData
        {
            projects = new List<CoasterProject>(projects),
            builtCoasters = new List<BuiltCoaster>(builtCoasters),
            nextProjectId = nextProjectId
        };

        public void LoadFromSaveData(CoasterSaveData data)
        {
            projects = new List<CoasterProject>(data.projects);
            builtCoasters = new List<BuiltCoaster>(data.builtCoasters);
            nextProjectId = data.nextProjectId;
        }
    }

    /// <summary>Coaster en cours de construction</summary>
    [Serializable]
    public class CoasterProject
    {
        public int id;
        public string name;
        public CoasterDesign design;
        public int contractId = -1;
        public float totalCost;
        public float monthlyCost;
        public float paidSoFar;
        public int monthsTotal;
        public int monthsDone;
        public float pleasure;
        public float innovation;
        public float quality;
        public List<string> appliedTechIds = new List<string>();

        public float Progress => monthsTotal > 0 ? (float)monthsDone / monthsTotal : 0f;
    }

    /// <summary>Coaster terminé (portfolio de l'entreprise)</summary>
    [Serializable]
    public class BuiltCoaster
    {
        public string name;
        public string coasterId;
        public int year;
        public float pleasure;
        public float innovation;
        public float quality;
        public float cost;
        public int contractId;
    }

    /// <summary>Données de sauvegarde du CoasterManager</summary>
    [Serializable]
    public class CoasterSaveData
    {
        public List<CoasterProject> projects = new List<CoasterProject>();
        public List<BuiltCoaster> builtCoasters = new List<BuiltCoaster>();
        public int nextProjectId = 1;
    }
}
