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
    /// Pour un contrat (bureau d'études), la construction est payée par le client ; sans contrat
    /// (production sur fonds propres, à venir), son coût est payé chaque mois. À la fin, le coaster
    /// attend que le joueur le livre (DeliverProject) : chaque mois d'attente apporte des finitions
    /// (défauts corrigés, quelques points), puis il est remis au client via ContractSystem.DeliverContract.
    ///
    /// Mécanique de points (inspirée de Game Dev Tycoon) :
    /// - chaque mois de chantier produit des points Sensations et Ingénierie
    ///   (répartis selon la priorité choisie) et des défauts (selon l'ambition du plan) ;
    /// - les mois d'essais corrigent les défauts ;
    /// - à la livraison, la qualité dépend des points obtenus, de l'écart au profil
    ///   idéal du type de coaster (caché jusqu'au premier coaster de ce type)
    ///   et des défauts restants. Le public donne une note sur 10.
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
        /// <summary>Construction terminée : le coaster attend que le joueur le livre (finitions en attendant)</summary>
        public event Action<CoasterProject> OnProjectReady;

        /// <summary>Coaster livré (inauguration)</summary>
        public event Action<CoasterProject> OnProjectCompleted;
        public event Action<CoasterProject> OnProjectCancelled;

        /// <summary>Bilan mensuel d'un projet (points gagnés, défauts) — utilisé par l'animation des bulles</summary>
        public event Action<CoasterProject, ProjectMonthReport> OnProjectMonthReport;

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

        /// <summary>Le joueur connaît le profil idéal d'un type s'il en a déjà livré un</summary>
        public bool IsProfileKnown(string coasterId) => builtCoasters.Exists(b => b.coasterId == coasterId);

        /// <summary>Description du profil idéal d'un type de coaster</summary>
        public static string GetProfileName(float idealSensationShare) =>
            idealSensationShare >= 0.6f ? "plutôt Sensations"
          : idealSensationShare <= 0.4f ? "plutôt Ingénierie"
          : "équilibré";

        /// <summary>Nom affiché d'une priorité</summary>
        public static string GetFocusName(ProjectFocus focus) => focus switch
        {
            ProjectFocus.Sensations  => "Sensations",
            ProjectFocus.Reliability => "Fiabilité",
            _                        => "Équilibré"
        };

        /// <summary>Nom affiché d'une phase</summary>
        public static string GetPhaseName(ProjectPhase phase) => phase switch
        {
            ProjectPhase.Design  => "Plans",
            ProjectPhase.Testing => "Essais",
            ProjectPhase.Finishing => "Finitions",
            _                    => "Chantier"
        };

        /// <summary>Points Sensations + Ingénierie attendus sur tout le projet</summary>
        public static float EstimatePoints(CoasterStats stats) =>
            stats.pleasure * GameConstants.POINTS_PER_PLEASURE + stats.innovation * GameConstants.POINTS_PER_INNOVATION;

        /// <summary>
        /// Défauts attendus pendant la construction : un plan ambitieux (vitesse proche du
        /// maximum, beaucoup d'inversions) en produit davantage ; les technologies de sécurité
        /// et de freinage et la priorité « Fiabilité » en produisent moins.
        /// </summary>
        public static float EstimateDefects(CoasterDesign design, CoasterStats stats)
        {
            float speedRatio = stats.speedCap > 0f ? Mathf.Clamp01(design.maxSpeed / stats.speedCap) : 0f;
            float invRatio = stats.inversionCap > 0 ? Mathf.Clamp01((float)design.inversions / stats.inversionCap) : 0f;
            float ambition = 0.4f + speedRatio * speedRatio + 0.8f * invRatio;

            float reliability = 0f;
            foreach (string id in stats.appliedTechIds)
            {
                TechnologyData t = GameDatabase.GetTechnology(id);
                if (t == null) continue;
                if (t.category == TechnologyCategory.Safety || t.category == TechnologyCategory.Braking)
                    reliability += GameConstants.DEFECT_REDUCTION_PER_SAFETY_TECH;
                reliability += t.maintenanceReduction;
            }
            reliability = Mathf.Min(reliability, GameConstants.MAX_DEFECT_REDUCTION);

            return GameConstants.DEFECTS_BASE_TOTAL * ambition
                 * GameConstants.FOCUS_DEFECT_MULTIPLIER[(int)design.focus] * (1f - reliability);
        }

        /// <summary>Le mois d'indice monthIndex (0 = premier) est-il uniquement consacré aux essais ?</summary>
        private static bool IsTestOnlyMonth(int monthIndex, int monthsTotal)
        {
            if (monthsTotal < 3) return false;
            float mid = (monthIndex + 0.5f) / monthsTotal;
            return mid >= 1f - GameConstants.TEST_PHASE_SHARE;
        }

        /// <summary>Phase du mois d'indice monthIndex</summary>
        public static ProjectPhase GetPhase(int monthIndex, int monthsTotal)
        {
            if (monthIndex >= monthsTotal - 1 || IsTestOnlyMonth(monthIndex, monthsTotal)) return ProjectPhase.Testing;
            float mid = (monthIndex + 0.5f) / monthsTotal;
            return mid < GameConstants.DESIGN_PHASE_SHARE ? ProjectPhase.Design : ProjectPhase.Construction;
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
            if (contract != null && contract.ExpectedMonthsLate(stats.buildMonths) > GameConstants.CONTRACT_LATE_MAX_MONTHS)
            { reason = "La construction finirait plus d'un an après la date limite : le client résilierait le contrat."; return false; }

            int generationMonths = 0;
            for (int m = 0; m < stats.buildMonths; m++)
                if (!IsTestOnlyMonth(m, stats.buildMonths)) generationMonths++;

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
                finalQuality = stats.quality,
                expectedPoints = EstimatePoints(stats),
                expectedDefects = EstimateDefects(design, stats),
                generationMonths = Mathf.Max(1, generationMonths),
                phase = GetPhase(0, stats.buildMonths),
                appliedTechIds = new List<string>(stats.appliedTechIds)
            };
            projects.Add(project);
            OnProjectStarted?.Invoke(project);
            ProduceMonth(project);              // résultats du premier mois, révélés pendant le mois

            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[CoasterManager] Projet lancé : {project.name} ({project.monthsTotal} mois, {project.totalCost:N0} €, " +
                          $"{project.expectedPoints:F0} points et {project.expectedDefects:F1} défauts attendus)");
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

                // Coaster terminé, en attente de livraison : un mois de finitions de plus
                if (p.IsReady)
                {
                    p.finishingMonths++;
                    ProduceFinishingMonth(p);
                    continue;
                }

                // Production sur fonds propres uniquement : paiement mensuel (le découvert est autorisé).
                // Pour un contrat, le client paie la construction.
                float payment = p.contractId >= 0 ? 0f
                              : p.monthsDone == p.monthsTotal - 1 ? p.totalCost - p.paidSoFar : p.monthlyCost;
                if (payment > 0f)
                {
                    GameManager.Finance?.RemoveMoney(payment, $"Construction : {p.name}", allowDebt: true);
                    p.paidSoFar += payment;
                }

                p.monthsDone++;
                if (p.monthsDone >= p.monthsTotal)
                {
                    // Le joueur décide quand livrer (DeliverProject) ; en attendant, finitions
                    p.phase = ProjectPhase.Finishing;
                    OnProjectReady?.Invoke(p);
                }
                else
                {
                    p.phase = GetPhase(p.monthsDone, p.monthsTotal);
                    ProduceMonth(p);            // résultats du mois qui commence
                }
            }
        }

        /// <summary>
        /// Production d'un mois, calculée au DÉBUT du mois (monthsDone = indice du mois qui commence)
        /// pour que l'interface puisse l'animer pendant le mois.
        /// </summary>
        private void ProduceMonth(CoasterProject p)
        {
            var report = new ProjectMonthReport { projectId = p.id, phase = GetPhase(p.monthsDone, p.monthsTotal) };
            bool isLast = p.monthsDone >= p.monthsTotal - 1;

            if (!IsTestOnlyMonth(p.monthsDone, p.monthsTotal))
            {
                float variation = GameConstants.POINTS_MONTHLY_VARIATION;
                float monthPoints = p.expectedPoints / p.generationMonths * UnityEngine.Random.Range(1f - variation, 1f + variation);
                float share = GameConstants.FOCUS_SENSATION_SHARE[(int)p.design.focus];
                report.sensationPoints = Mathf.Max(1, Mathf.RoundToInt(monthPoints * share));
                report.engineeringPoints = Mathf.Max(1, Mathf.RoundToInt(monthPoints * (1f - share)));

                float defects = p.expectedDefects / p.generationMonths;
                report.defectsAdded = Mathf.FloorToInt(defects) + (UnityEngine.Random.value < defects - Mathf.Floor(defects) ? 1 : 0);
            }

            p.sensationPoints += report.sensationPoints;
            p.engineeringPoints += report.engineeringPoints;
            p.defects += report.defectsAdded;

            // Essais : correction des défauts (plus rapide avec beaucoup d'Ingénierie)
            if (isLast || report.phase == ProjectPhase.Testing)
            {
                int capacity = GameConstants.DEFECTS_FIXED_PER_TEST_MONTH
                             + Mathf.RoundToInt(p.EngineeringShare * GameConstants.DEFECTS_FIXED_ENGINEERING_BONUS);
                report.defectsFixed = Mathf.Min(capacity, p.defects);
                p.defects -= report.defectsFixed;
                p.defectsFixed += report.defectsFixed;
            }

            OnProjectMonthReport?.Invoke(p, report);
        }

        /// <summary>
        /// Un mois de finitions écoulé (coaster terminé, pas encore livré) : correction des défauts
        /// comme pendant les essais, et quelques points de plus, de moins en moins chaque mois.
        /// </summary>
        private void ProduceFinishingMonth(CoasterProject p)
        {
            var report = new ProjectMonthReport { projectId = p.id, phase = ProjectPhase.Finishing };

            float points = p.expectedPoints * GameConstants.FINISHING_POINTS_SHARE
                         * Mathf.Pow(GameConstants.FINISHING_POINTS_DECAY, p.finishingMonths - 1);
            float share = GameConstants.FOCUS_SENSATION_SHARE[(int)p.design.focus];
            report.sensationPoints = Mathf.RoundToInt(points * share);
            report.engineeringPoints = Mathf.RoundToInt(points * (1f - share));
            p.sensationPoints += report.sensationPoints;
            p.engineeringPoints += report.engineeringPoints;

            int capacity = GameConstants.DEFECTS_FIXED_PER_TEST_MONTH
                         + Mathf.RoundToInt(p.EngineeringShare * GameConstants.DEFECTS_FIXED_ENGINEERING_BONUS);
            report.defectsFixed = Mathf.Min(capacity, p.defects);
            p.defects -= report.defectsFixed;
            p.defectsFixed += report.defectsFixed;

            OnProjectMonthReport?.Invoke(p, report);
        }

        /// <summary>
        /// Livraison décidée par le joueur (bouton « Livrer ») : calcul de la qualité finale,
        /// inauguration, puis remise au client et paiement des honoraires.
        /// </summary>
        public bool DeliverProject(int projectId, out string reason)
        {
            reason = "";
            CoasterProject p = projects.Find(x => x.id == projectId);
            if (p == null) { reason = "Projet introuvable."; return false; }
            if (!p.IsReady) { reason = "La construction n'est pas terminée."; return false; }
            CompleteProject(p, GameManager.Time != null ? GameManager.Time.CurrentYear : GameConstants.STARTING_YEAR);
            return true;
        }

        private void CompleteProject(CoasterProject p, int year)
        {
            projects.Remove(p);

            // --- Qualité finale ---
            CoasterData type = GameDatabase.GetCoaster(p.design.coasterId);
            float ideal = type != null ? type.idealSensationShare : 0.5f;
            float totalPoints = p.sensationPoints + p.engineeringPoints;
            float luck = p.expectedPoints > 0f ? Mathf.Clamp(totalPoints / p.expectedPoints, 0.7f, 1.3f) : 1f;
            float gap = p.SensationShare - ideal;
            float mismatch = Mathf.Abs(gap);

            p.finalQuality = Mathf.Clamp01(p.quality * luck * (1f - mismatch * GameConstants.PROFILE_MISMATCH_PENALTY)
                                           - p.defects * GameConstants.DEFECT_QUALITY_PENALTY);

            p.feedback = mismatch <= GameConstants.PROFILE_TOLERANCE
                ? "Équilibre idéal entre sensations et ingénierie pour ce type de coaster !"
                : gap < 0f
                    ? "Le public aurait aimé davantage de sensations sur ce type de coaster."
                    : "Beaucoup d'effets mais pas assez de solidité : misez plus sur l'ingénierie pour ce type.";
            if (p.defects > 0)
                p.feedback += $" {p.defects} défaut(s) non corrigé(s) à l'ouverture.";

            builtCoasters.Add(new BuiltCoaster
            {
                name = p.name,
                coasterId = p.design.coasterId,
                year = year,
                pleasure = p.pleasure,
                innovation = p.innovation,
                quality = p.finalQuality,
                cost = p.totalCost,
                contractId = p.contractId,
                sensationPoints = p.sensationPoints,
                engineeringPoints = p.engineeringPoints,
                defects = p.defects
            });

            // Une attraction innovante fait parler d'elle
            GameManager.Reputation?.OnInnovativeCoasterBuilt(p.innovation / 100f);

            OnProjectCompleted?.Invoke(p);

            // Livraison au client
            if (p.contractId >= 0 && ContractSystem.Instance != null)
            {
                ContractSystem.Instance.DeliverContract(p.contractId, new ContractDelivery
                {
                    coasterType = type != null ? type.coasterType : CoasterType.Wooden,
                    maxSpeed = p.design.maxSpeed,
                    trackLength = p.design.trackLength,
                    inversions = p.design.inversions,
                    qualityScore = p.finalQuality
                });
            }

            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[CoasterManager] Coaster terminé : {p.name} (qualité {p.finalQuality:P0}, " +
                          $"{p.sensationPoints} S / {p.engineeringPoints} I, {p.defects} défauts)");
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
            CoasterData type = GameDatabase.GetCoaster(design.coasterId);
            string typeName = type != null ? type.coasterName : "Coaster";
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
        public ProjectPhase phase;

        [Header("Prévisions du plan")]
        public float pleasure;
        public float innovation;
        public float quality;               // qualité prévue par le plan
        public float expectedPoints;
        public float expectedDefects;
        public int generationMonths;

        [Header("Production")]
        public int sensationPoints;
        public int engineeringPoints;
        public int defects;                 // défauts restants
        public int defectsFixed;

        [Header("Résultat")]
        public float finalQuality;          // qualité réelle à la livraison
        public string feedback = "";

        public List<string> appliedTechIds = new List<string>();

        public int finishingMonths;         // mois de finitions écoulés depuis la fin de la construction

        /// <summary>Construction terminée : le joueur peut livrer</summary>
        public bool IsReady => monthsDone >= monthsTotal;

        public float Progress => monthsTotal > 0 ? Mathf.Clamp01((float)monthsDone / monthsTotal) : 0f;

        /// <summary>« Chantier 3/8 » ou « Finitions, 2 mois »</summary>
        public string PhaseLabel => IsReady
            ? (finishingMonths > 0 ? $"Finitions, {finishingMonths} mois" : "Prêt à livrer")
            : $"{CoasterManager.GetPhaseName(phase)} {monthsDone + 1}/{monthsTotal}";
        public int TotalPoints => sensationPoints + engineeringPoints;
        public float SensationShare => TotalPoints > 0 ? (float)sensationPoints / TotalPoints : 0.5f;
        public float EngineeringShare => TotalPoints > 0 ? (float)engineeringPoints / TotalPoints : 0.5f;

        /// <summary>Note du public sur 10</summary>
        public float PublicScore => Mathf.Round(finalQuality * 100f) / 10f;
    }

    /// <summary>Bilan d'un mois de production (pour l'affichage)</summary>
    public class ProjectMonthReport
    {
        public int projectId;
        public ProjectPhase phase;
        public int sensationPoints;
        public int engineeringPoints;
        public int defectsAdded;
        public int defectsFixed;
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
        public int sensationPoints;
        public int engineeringPoints;
        public int defects;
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
