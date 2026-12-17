using System;
using System.Collections.Generic;
using UnityEngine;
using CoasterInc.Core;
using CoasterInc.Data;

namespace CoasterInc.Systems
{
    /// <summary>
    /// Gère la production des coasters conçus par le joueur (D50 : trois axes de travail).
    ///
    /// Un projet est lancé à partir d'un plan (CoasterDesign), le plus souvent pour un contrat.
    /// Il a une difficulté technique (1 à 5) et une durée théorique (mois), et trois axes de travail :
    /// Ingénierie et structure, Thématisation et décors, Sécurité et automatisation.
    /// Chaque axe a sa ligne directrice (salariés requis, qui évolue dans le temps) ; le joueur affecte
    /// des salariés à chaque axe (+ / -) et doit suivre la ligne au plus près :
    /// - dans la tolérance : vitesse normale, aucun bug ;
    /// - au-dessus (sur-effectif) : vitesse normale, quelques bugs (défauts de coordination) ;
    /// - en dessous (sous-effectif) : vitesse proportionnelle à l'effectif, et des bugs.
    /// La simulation est continue (Simulate, appelée à chaque image par le GameManager quand le temps tourne).
    ///
    /// Quand les trois axes ont fini, le projet est prêt : le joueur décide quand livrer (DeliverProject).
    /// En attendant, les salariés restés dessus corrigent les bugs et peaufinent un peu (finitions).
    /// Pour un contrat, la construction est payée par le client ; sans contrat (fonds propres, à venir),
    /// son coût est payé chaque mois. Qualité finale = qualité du plan x alignement sur le planning
    /// + finitions - bugs restants.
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

        /// <summary>Pas minimal (mois théoriques) entre deux points de la courbe réelle</summary>
        private const float TRACE_STEP = 0.04f;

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

        /// <summary>Salariés du bureau d'études (gérés par StaffManager : embauche, salaires, progression)</summary>
        private static List<StaffMember> NoStaff = new List<StaffMember>();
        private static IReadOnlyList<StaffMember> AllStaff =>
            StaffManager.Instance != null ? StaffManager.Instance.Staff : NoStaff;
        public int TotalStaff => StaffManager.Instance != null ? StaffManager.Instance.TotalStaff : 0;
        public int FreeStaff => StaffManager.Instance != null ? StaffManager.Instance.FreeStaff : 0;
        public StaffMember GetStaff(int id) => StaffManager.Instance != null ? StaffManager.Instance.GetStaff(id) : null;

        // ===================================================================
        // ÉVÉNEMENTS
        // ===================================================================

        public event Action<CoasterProject> OnProjectStarted;

        /// <summary>Les trois axes sont terminés : le coaster attend que le joueur le livre (finitions en attendant)</summary>
        public event Action<CoasterProject> OnProjectReady;

        /// <summary>Coaster livré (inauguration)</summary>
        public event Action<CoasterProject> OnProjectCompleted;
        public event Action<CoasterProject> OnProjectCancelled;

        /// <summary>Un bug vient d'apparaître (true) ou d'être corrigé (false) sur un axe (-1 = finitions)</summary>
        public event Action<CoasterProject, int, bool> OnBug;

        /// <summary>Un axe vient d'atteindre son objectif (le peaufinage devient possible)</summary>
        public event Action<CoasterProject, int> OnAxisCompleted;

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

            // Un contrat perdu (plus d'un an de retard, abandon) arrête le projet associé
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
            if (contract != null && contract.isTest)   // CONTRAT TEST (à supprimer)
                foreach (TechnologyData t in GameDatabase.Technologies) unlocked.Add(t.id);
            int year = GameManager.Time != null ? GameManager.Time.CurrentYear : GameConstants.STARTING_YEAR;
            return CalculationSystem.Evaluate(design, unlocked, year, contract);
        }

        /// <summary>Planning (difficulté, durée, lignes directrices) d'un plan, identique à celui du projet lancé</summary>
        public ProductionPlanning PreviewPlanning(CoasterDesign design, Contract contract) =>
            ProductionModel.BuildPlanning(design, Evaluate(design, contract), contract);

        /// <summary>Projet en cours pour un contrat donné (null si aucun)</summary>
        public CoasterProject GetProjectForContract(int contractId) => projects.Find(p => p.contractId == contractId);

        public CoasterProject GetProject(int projectId) => projects.Find(p => p.id == projectId);

        /// <summary>Types d'attractions que le joueur sait concevoir (recherchés, D55)</summary>
        public List<CoasterData> GetUnlockedCoasterTypes() =>
            TechnologyManager.Instance != null ? TechnologyManager.Instance.GetUnlockedRides() : new List<CoasterData>();

        /// <summary>Nom affiché d'une phase</summary>
        public static string GetPhaseName(ProjectPhase phase) => phase switch
        {
            ProjectPhase.Design    => "Plans",
            ProjectPhase.Testing   => "Essais",
            ProjectPhase.Finishing => "Finitions",
            _                      => "Chantier"
        };

        /// <summary>Phase affichée selon l'avancement global</summary>
        public static ProjectPhase GetPhase(CoasterProject p) =>
            p.IsReady ? ProjectPhase.Finishing
          : p.Progress < GameConstants.DESIGN_PHASE_SHARE ? ProjectPhase.Design
          : p.Progress >= GameConstants.TEST_PHASE_START ? ProjectPhase.Testing
          : ProjectPhase.Construction;

        // ===================================================================
        // ACTIONS DU JOUEUR
        // ===================================================================

        /// <summary>
        /// Lance la production d'un coaster (aucun salarié affecté au départ : au joueur de les placer).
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

            ProductionPlanning planning = ProductionModel.BuildPlanning(design, stats, contract);
            // Qualité du plan : technique + adéquation à la clientèle, révélée seulement maintenant (D61)
            float fit = AudienceSystem.Fit(design, stats, contract);
            float planQuality = contract != null ? AudienceSystem.CombinedQuality(stats.quality, fit) : stats.quality;
            var project = new CoasterProject
            {
                id = nextProjectId++,
                name = BuildName(design, contract),
                design = design.Clone(),
                contractId = contractId,
                totalCost = stats.cost,
                monthlyCost = Mathf.Round(stats.cost / stats.buildMonths),
                monthsTotal = planning.months,
                difficulty = planning.difficulty,
                pointsPerMonth = planning.pointsPerMonth,
                pleasure = stats.pleasure,
                innovation = stats.innovation,
                quality = planQuality,
                finalQuality = planQuality,
                technicalQuality = stats.quality,
                audienceFit = fit,
                bugReduction = ProductionModel.Reliability(stats.appliedTechIds),
                appliedTechIds = new List<string>(stats.appliedTechIds)
            };
            for (int a = 0; a < ProductionModel.AXIS_COUNT; a++)
            {
                var axis = new AxisState { guideline = planning.guidelines[a] };
                axis.trace.Add(Vector2.zero);
                project.axes.Add(axis);
            }
            project.phase = GetPhase(project);
            projects.Add(project);

            // Redevance : le type exploite des brevets détenus par la concurrence (D55)
            CoasterData rideType = GameDatabase.GetCoaster(design.coasterId);
            if (PatentManager.Instance != null && rideType != null)
                PatentManager.Instance.PayRideRoyalty(rideType, contract != null ? contract.fee : stats.cost * GameConstants.RIDE_ROYALTY_BASE_SHARE);

            OnProjectStarted?.Invoke(project);

            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[CoasterManager] Projet lancé : {project.name} ({project.monthsTotal} mois théoriques, difficulté {project.difficulty}, " +
                          $"{project.totalCost:N0} €)");
            return true;
        }

        /// <summary>
        /// Affecte à un axe le salarié libre le plus compétent sur cet axe (bouton +).
        /// Sur un axe dont l'objectif est atteint, il peaufine (petit gain de qualité) et corrige les bugs.
        /// </summary>
        public bool AddStaff(int projectId, ProductionAxis axis)
        {
            CoasterProject p = GetProject(projectId);
            if (p == null) return false;
            int a = (int)axis;
            StaffMember best = null;
            foreach (StaffMember m in AllStaff)
                if (m.IsFree && (best == null || m.skills[a] > best.skills[a])) best = m;
            if (best == null) return false;
            Assign(p, best, a);
            return true;
        }

        /// <summary>Affecte un salarié précis à un axe (il quitte son axe précédent s'il en avait un)</summary>
        public bool AssignStaff(int projectId, int staffId, ProductionAxis axis)
        {
            CoasterProject p = GetProject(projectId);
            StaffMember m = GetStaff(staffId);
            if (p == null || m == null) return false;
            if (m.IsResearcher || m.InTraining) return false;
            if (m.projectId == p.id && m.axis == (int)axis) return false;
            Unassign(m);
            Assign(p, m, (int)axis);
            return true;
        }

        private void Assign(CoasterProject p, StaffMember m, int a)
        {
            m.projectId = p.id;
            m.axis = a;
            p.axes[a].staffIds.Add(m.id);
            UpdateForce(p, a);
        }

        /// <summary>Retire d'un axe son salarié le moins compétent sur cet axe (bouton -) : il redevient libre</summary>
        public bool RemoveStaff(int projectId, ProductionAxis axis)
        {
            CoasterProject p = GetProject(projectId);
            if (p == null) return false;
            int a = (int)axis;
            StaffMember worst = null;
            foreach (int id in p.axes[a].staffIds)
            {
                StaffMember m = GetStaff(id);
                if (m != null && (worst == null || m.skills[a] < worst.skills[a])) worst = m;
            }
            if (worst == null) return false;
            Unassign(worst);
            return true;
        }

        /// <summary>Libère un salarié de son axe (licenciement, changement d'affectation)</summary>
        public void Unassign(StaffMember m)
        {
            if (m == null || !m.IsAssigned) return;
            CoasterProject p = GetProject(m.projectId);
            if (p != null && m.axis >= 0 && m.axis < p.axes.Count)
            {
                p.axes[m.axis].staffIds.Remove(m.id);
                int axis = m.axis;
                m.projectId = -1;
                m.axis = -1;
                UpdateForce(p, axis);
            }
            m.projectId = -1;
            m.axis = -1;
        }

        /// <summary>Recalcule la charge de tous les axes (après une progression des salariés)</summary>
        public void RefreshForces()
        {
            foreach (CoasterProject p in projects)
                for (int a = 0; a < p.axes.Count; a++) UpdateForce(p, a);
        }

        /// <summary>Charge fournie sur un axe = somme des compétences de ses salariés</summary>
        private void UpdateForce(CoasterProject p, int axis)
        {
            AxisState s = p.axes[axis];
            float force = 0f;
            foreach (int id in s.staffIds)
            {
                StaffMember m = GetStaff(id);
                if (m != null) force += m.skills[axis] / GameConstants.SKILL_POINTS_PER_STAFF * StaffManager.Productivity(m);
            }
            if (Mathf.Approximately(force, s.force) && s.trace.Count > 0) return;
            s.force = force;
            AddTracePoint(p, s, force: true);
        }

        /// <summary>Libère tous les salariés d'un projet (livraison, résiliation)</summary>
        private void ReleaseStaff(CoasterProject p)
        {
            foreach (StaffMember m in AllStaff)
                if (m.projectId == p.id) { m.projectId = -1; m.axis = -1; }
            foreach (AxisState s in p.axes) { s.staffIds.Clear(); s.force = 0f; }
        }

        /// <summary>
        /// Livraison décidée par le joueur (bouton « Livrer ») : calcul de la qualité finale,
        /// inauguration, puis remise au client et paiement des honoraires. Les salariés sont libérés.
        /// </summary>
        public bool DeliverProject(int projectId, out string reason)
        {
            reason = "";
            CoasterProject p = GetProject(projectId);
            if (p == null) { reason = "Projet introuvable."; return false; }
            if (!p.IsReady) { reason = "La production n'est pas terminée."; return false; }
            CompleteProject(p, GameManager.Time != null ? GameManager.Time.CurrentYear : GameConstants.STARTING_YEAR);
            return true;
        }

        // ===================================================================
        // SIMULATION CONTINUE (appelée à chaque image quand le temps tourne)
        // ===================================================================

        /// <summary>Fait avancer tous les projets de dtMonths mois de jeu</summary>
        public void Simulate(float dtMonths)
        {
            if (dtMonths <= 0f) return;
            for (int i = projects.Count - 1; i >= 0; i--)
            {
                CoasterProject p = projects[i];
                if (p.IsReady) SimulateFinishing(p, dtMonths);
                else SimulateProduction(p, dtMonths);
            }
        }

        private void SimulateProduction(CoasterProject p, float dt)
        {
            float bugFactor = 1f - p.bugReduction;
            bool perfect = true, working = false;
            for (int a = 0; a < p.axes.Count; a++)
            {
                AxisState s = p.axes[a];
                if (s.IsDone(p.monthsTotal)) { Improve(p, s, dt); continue; }

                // Personne dessus alors qu'il y a du travail : l'axe est bloqué (ni bug ni alignement, seulement du retard)
                float target = ProductionModel.Target(s.guideline, p.pointsPerMonth, s.progress);
                if (ProductionModel.IsStalled(s.force, target)) { perfect = false; continue; }
                working |= s.force > 0f;

                s.progress = Mathf.Min(p.monthsTotal, s.progress + dt * ProductionModel.Speed(s.force, target));
                float accuracy = ProductionModel.Accuracy(s.force, target);
                if (accuracy < 1f) perfect = false;
                s.alignmentSum += accuracy * dt;
                s.alignmentTime += dt;

                p.bugAccumulator[a] += ProductionModel.BugRate(s.force, target) * bugFactor * dt;
                while (p.bugAccumulator[a] >= 1f)
                {
                    p.bugAccumulator[a] -= 1f;
                    p.defects++;
                    s.bugMarks.Add(s.progress);
                    perfect = false;
                    p.streak = 0f;
                    OnBug?.Invoke(p, a, true);
                }
                AddTracePoint(p, s, force: false);
                if (s.IsDone(p.monthsTotal)) OnAxisCompleted?.Invoke(p, a);
            }
            FixBugs(p);

            // Série parfaite : tous les axes en cours dans la tolérance, sans bug
            if (perfect && working)
            {
                p.streak += dt;
                p.bestStreak = Mathf.Max(p.bestStreak, p.streak);
            }
            else if (!perfect) p.streak = 0f;

            p.phase = GetPhase(p);
            if (p.AllAxesDone)
            {
                p.ready = true;
                p.streak = 0f;
                p.phase = ProjectPhase.Finishing;
                OnProjectReady?.Invoke(p);
                if (GameConstants.DEBUG_MODE)
                    Debug.Log($"[CoasterManager] Production terminée : {p.name} (alignement {p.Alignment:P0}, {p.defects} bug(s))");
            }
        }

        /// <summary>Finitions : tous les axes sont terminés ; les salariés restés dessus peaufinent et corrigent les bugs</summary>
        private void SimulateFinishing(CoasterProject p, float dt)
        {
            p.finishingTime += dt;
            foreach (AxisState s in p.axes) Improve(p, s, dt);
            FixBugs(p);
        }

        /// <summary>
        /// Peaufinage d'un axe dont l'objectif est atteint (D52) : les salariés restés dessus corrigent les bugs
        /// et ajoutent un petit gain de qualité, de plus en plus faible à l'approche du maximum.
        /// </summary>
        private static void Improve(CoasterProject p, AxisState s, float dt)
        {
            if (s.force <= 0f) return;
            if (p.defects > 0) p.fixAccumulator += s.force * GameConstants.BUGS_FIXED_PER_STAFF_MONTH * dt;
            float room = 1f - s.polish / GameConstants.AXIS_POLISH_MAX;
            s.polish = Mathf.Min(GameConstants.AXIS_POLISH_MAX, s.polish + GameConstants.AXIS_POLISH_RATE * s.force * room * dt);
        }

        private void FixBugs(CoasterProject p)
        {
            while (p.fixAccumulator >= 1f && p.defects > 0)
            {
                p.fixAccumulator -= 1f;
                p.defects--;
                p.defectsFixed++;
                OnBug?.Invoke(p, -1, false);
            }
            if (p.defects == 0) p.fixAccumulator = 0f;
        }

        /// <summary>Ajoute un point à la courbe réelle (palier vertical si l'effectif a changé)</summary>
        private static void AddTracePoint(CoasterProject p, AxisState s, bool force)
        {
            Vector2 last = s.trace.Count > 0 ? s.trace[s.trace.Count - 1] : Vector2.zero;
            bool staffChanged = !Mathf.Approximately(last.y, s.force);
            if (staffChanged)
            {
                if (s.progress > last.x) s.trace.Add(new Vector2(s.progress, last.y));
                s.trace.Add(new Vector2(s.progress, s.force));
                return;
            }
            if (force || s.progress - last.x >= TRACE_STEP || (s.progress >= p.monthsTotal && last.x < p.monthsTotal))
                s.trace.Add(new Vector2(s.progress, s.force));
        }

        // ===================================================================
        // TICK MENSUEL (appelé par le GameManager, AVANT les contrats)
        // ===================================================================

        public void OnMonthTick(int year, int month)
        {
            foreach (CoasterProject p in projects)
            {
                p.monthsElapsed++;

                // Production sur fonds propres uniquement : paiement mensuel (le découvert est autorisé).
                // Pour un contrat, le client paie la construction.
                if (p.contractId >= 0 || p.IsReady || p.paidSoFar >= p.totalCost) continue;
                float payment = Mathf.Min(p.monthlyCost, p.totalCost - p.paidSoFar);
                GameManager.Finance?.RemoveMoney(payment, $"Construction : {p.name}", allowDebt: true);
                p.paidSoFar += payment;
            }
        }

        // ===================================================================
        // LIVRAISON
        // ===================================================================

        private void CompleteProject(CoasterProject p, int year)
        {
            projects.Remove(p);
            ReleaseStaff(p);

            // --- Qualité finale ---
            float alignment = p.Alignment;
            p.finalQuality = p.EstimatedQuality;

            p.feedback = alignment >= 0.9f ? "Planning suivi à la perfection : le public sent le travail soigné !"
                       : alignment >= 0.7f ? "Équipe bien dimensionnée la plupart du temps."
                       : "Le planning a souvent été mal suivi : sous-effectif ou sur-effectif se ressentent.";
            if (p.defects > 0)
                p.feedback += $" {p.defects} bug(s) non corrigé(s) à l'ouverture.";
            if (p.Polish >= 0.01f)
                p.feedback += $" Peaufinage : +{p.Polish * 100f:F1} % de qualité.";
            if (p.bestStreak >= GameConstants.PERFECT_STREAK_SHOW)
                p.feedback += $" Meilleure série parfaite : {p.bestStreak:0.0} mois.";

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
                difficulty = p.difficulty,
                alignment = alignment,
                defects = p.defects,
                polish = p.Polish,
                bestStreak = p.bestStreak
            });

            // Une attraction innovante fait parler d'elle
            GameManager.Reputation?.OnInnovativeCoasterBuilt(p.innovation / 100f);

            OnProjectCompleted?.Invoke(p);

            // Livraison au client
            if (p.contractId >= 0 && ContractSystem.Instance != null)
            {
                CoasterData type = GameDatabase.GetCoaster(p.design.coasterId);
                ContractSystem.Instance.DeliverContract(p.contractId, new ContractDelivery
                {
                    coasterType = type != null ? type.coasterType : CoasterType.Wooden,
                    rideTypeId = p.design.coasterId,
                    maxSpeed = p.design.maxSpeed,
                    trackLength = p.design.trackLength,
                    height = p.design.height,
                    inversions = p.design.inversions,
                    decorLevel = p.design.decorLevel,
                    automationLevel = p.design.automationLevel,
                    qualityScore = p.finalQuality
                });
            }

            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[CoasterManager] Coaster livré : {p.name} (qualité {p.finalQuality:P0}, alignement {alignment:P0}, {p.defects} bug(s))");
        }

        private void HandleContractFailed(Contract contract)
        {
            CoasterProject p = GetProjectForContract(contract.id);
            if (p == null) return;
            projects.Remove(p);
            ReleaseStaff(p);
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

    /// <summary>Coaster en production</summary>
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
        public ProjectPhase phase;

        [Header("Planning")]
        public int monthsTotal;             // durée théorique (mois)
        public int difficulty;              // difficulté technique (1 à 5)
        public int pointsPerMonth;          // points de ligne directrice par mois
        public int monthsElapsed;           // mois réellement écoulés depuis le lancement
        public List<AxisState> axes = new List<AxisState>();

        [Header("Prévisions du plan")]
        public float pleasure;
        public float innovation;
        public float quality;               // qualité prévue par le plan (technique + clientèle)
        public float technicalQuality = -1f;// part technique (plaisir), -1 = ancienne sauvegarde
        public float audienceFit = -1f;     // adéquation aux attentes de la clientèle (0 à 1), -1 = inconnue
        public float bugReduction;          // apportée par les technologies de sécurité

        [Header("Production")]
        public int defects;                 // bugs restants
        public int defectsFixed;
        public float[] bugAccumulator = new float[ProductionModel.AXIS_COUNT];
        public float fixAccumulator;
        public bool ready;                  // les trois axes ont fini
        public float finishingTime;         // mois de finitions écoulés
        public float streak;                // série parfaite en cours (mois)
        public float bestStreak;            // meilleure série parfaite (mois)

        [Header("Résultat")]
        public float finalQuality;          // qualité réelle à la livraison
        public string feedback = "";

        public List<string> appliedTechIds = new List<string>();

        public bool IsReady => ready;

        public int TotalStaff
        {
            get
            {
                int n = 0;
                foreach (AxisState a in axes) n += a.StaffCount;
                return n;
            }
        }

        /// <summary>Charge totale fournie sur le projet (somme des compétences des salariés affectés)</summary>
        public float TotalForce
        {
            get
            {
                float f = 0f;
                foreach (AxisState a in axes) f += a.force;
                return f;
            }
        }

        public bool AllAxesDone
        {
            get
            {
                foreach (AxisState a in axes) if (a.progress < monthsTotal) return false;
                return axes.Count > 0;
            }
        }

        /// <summary>Avancement global (moyenne des trois axes), de 0 à 1</summary>
        public float Progress
        {
            get
            {
                if (axes.Count == 0 || monthsTotal <= 0) return 0f;
                float sum = 0f;
                foreach (AxisState a in axes) sum += a.progress;
                return Mathf.Clamp01(sum / (axes.Count * monthsTotal));
            }
        }

        /// <summary>Alignement moyen des trois axes sur leur ligne directrice (0 à 1)</summary>
        public float Alignment
        {
            get
            {
                if (axes.Count == 0) return 1f;
                float sum = 0f;
                foreach (AxisState a in axes) sum += a.Alignment;
                return sum / axes.Count;
            }
        }

        /// <summary>Gain de qualité du peaufinage (somme des trois axes)</summary>
        public float Polish
        {
            get
            {
                float sum = 0f;
                foreach (AxisState a in axes) sum += a.polish;
                return sum;
            }
        }

        /// <summary>Bonus de qualité de la meilleure série parfaite</summary>
        public float StreakBonus => Mathf.Min(GameConstants.STREAK_QUALITY_MAX, bestStreak * GameConstants.STREAK_QUALITY_PER_MONTH);

        /// <summary>Qualité si le coaster était livré maintenant : plan x alignement + peaufinage + série - bugs restants</summary>
        public float EstimatedQuality
        {
            get
            {
                float floor = GameConstants.ALIGNMENT_QUALITY_FLOOR;
                return Mathf.Clamp01(quality * (floor + (1f - floor) * Alignment) + Polish + StreakBonus
                                     - defects * GameConstants.DEFECT_QUALITY_PENALTY);
            }
        }

        /// <summary>Note sur 5 étoiles (demi-étoiles) de la qualité estimée</summary>
        public float Stars => Mathf.Round(EstimatedQuality * 10f) / 2f;

        /// <summary>Note du public sur 10 (à l'inauguration)</summary>
        public float PublicScore => Mathf.Clamp(finalQuality * 10f, 0f, 10f);

        /// <summary>« Plans 18 % », « Finitions, 2 mois » ou « Prêt à livrer »</summary>
        public string PhaseLabel => IsReady
            ? (finishingTime >= 1f ? $"Finitions, {Mathf.FloorToInt(finishingTime)} mois" : "Prêt à livrer")
            : $"{CoasterManager.GetPhaseName(phase)} {Progress * 100f:F0} %";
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
        public int difficulty;
        public float alignment;
        public int defects;
        public float polish;            // gain de qualité du peaufinage
        public float bestStreak;        // meilleure série parfaite (mois)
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
