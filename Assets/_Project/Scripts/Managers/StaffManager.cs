using System;
using System.Collections.Generic;
using UnityEngine;
using CoasterInc.Core;

namespace CoasterInc.Systems
{
    /// <summary>
    /// Salariés du bureau d'études (étape 5, D53).
    ///
    /// - Au départ, le fondateur travaille seul : profil moyen (compétence 1 sur chaque axe), sans salaire
    ///   (sa rémunération est comprise dans les frais de bureau).
    /// - Tous les CANDIDATES_REFRESH_MONTHS mois, de nouveaux candidats se présentent, avec une spécialité
    ///   (ou un profil polyvalent) ; une meilleure réputation attire plus de candidats, et de meilleurs.
    /// - Embaucher coûte des frais (un mois de salaire), puis le salaire s'ajoute aux dépenses mensuelles.
    ///   Licencier coûte une indemnité. Le fondateur ne peut pas être licencié.
    /// - Chaque mois passé sur un axe fait progresser le salarié sur cet axe (rendements décroissants).
    ///
    /// L'affectation aux axes des projets est gérée par CoasterManager (AddStaff / RemoveStaff).
    ///
    /// Ressources humaines (D56) :
    /// - Deux métiers : concepteurs (trois compétences, une par axe de production) et chercheurs
    ///   (une compétence de recherche ; ils travaillent tous ensemble au laboratoire interne, voir ResearchManager).
    /// - Moral (0 à 100) : il suit chaque mois une valeur visée qui dépend du salaire comparé au marché
    ///   (le salaire du marché monte avec la compétence), de l'ennui (mois sans travail) et des bonus
    ///   (augmentation, formation, belle livraison). Il règle la productivité ; trop bas, le salarié peut démissionner.
    /// - Formation : quelques mois d'indisponibilité contre un gain de compétence. Augmentation : +10 % de salaire.
    /// </summary>
    public class StaffManager : MonoBehaviour
    {
        // ===================================================================
        // SINGLETON
        // ===================================================================

        private static StaffManager _instance;
        public static StaffManager Instance
        {
            get
            {
                if (_instance == null) _instance = FindAnyObjectByType<StaffManager>();
                return _instance;
            }
        }

        /// <summary>Part des candidats polyvalents (sans spécialité marquée)</summary>
        private const float GENERALIST_SHARE = 0.3f;


        private static readonly string[] FIRST_NAMES =
        {
            "Marcel", "Simone", "André", "Odette", "Pierre", "Jeanne", "Lucien", "Colette", "Henri", "Yvonne",
            "Jacques", "Monique", "Paul", "Hélène", "Louis", "Suzanne", "Georges", "Denise", "Robert", "Madeleine",
            "Karl", "Greta", "Hans", "Ingrid", "Walter", "Ruth", "Frank", "Doris", "Enzo", "Lucia"
        };

        private static readonly string[] LAST_NAMES =
        {
            "Martin", "Bernard", "Dubois", "Thomas", "Robert", "Richard", "Petit", "Durand", "Leroy", "Moreau",
            "Simon", "Laurent", "Lefebvre", "Michel", "Garcia", "David", "Bertrand", "Roux", "Vincent", "Fournier",
            "Morel", "Girard", "Bonnet", "Dupont", "Lambert", "Fontaine", "Rousseau", "Blanc", "Guerin", "Muller"
        };

        // ===================================================================
        // ÉTAT
        // ===================================================================

        [SerializeField] private List<StaffMember> staff = new List<StaffMember>();
        [SerializeField] private List<StaffMember> candidates = new List<StaffMember>();
        [SerializeField] private int nextId = 1;
        [SerializeField] private int monthsSinceRefresh;

        public IReadOnlyList<StaffMember> Staff => staff;
        public IReadOnlyList<StaffMember> Candidates => candidates;
        public int TotalStaff => staff.Count;
        public bool IsFull => staff.Count >= GameConstants.MAX_STAFF;

        public int FreeStaff
        {
            get
            {
                int n = 0;
                foreach (StaffMember m in staff) if (m.IsFree) n++;
                return n;
            }
        }

        /// <summary>Total des salaires mensuels</summary>
        public float MonthlyPayroll
        {
            get
            {
                float total = 0f;
                foreach (StaffMember m in staff) total += m.salary;
                return total;
            }
        }

        /// <summary>Mois avant les prochains candidats</summary>
        public int MonthsUntilRefresh => Mathf.Max(1, GameConstants.CANDIDATES_REFRESH_MONTHS - monthsSinceRefresh);

        // ===================================================================
        // ÉVÉNEMENTS
        // ===================================================================

        /// <summary>Embauche, licenciement, progression ou nouveaux candidats</summary>
        public event Action OnStaffChanged;

        /// <summary>Un salarié a progressé d'un dixième de point sur un axe</summary>
        public event Action<StaffMember, int> OnSkillUp;

        // ===================================================================
        // LIFECYCLE
        // ===================================================================

        private void Awake()
        {
            if (_instance != null && _instance != this) { Destroy(this); return; }
            _instance = this;
        }

        public void Initialize()
        {
            staff.Clear();
            candidates.Clear();
            nextId = 1;
            monthsSinceRefresh = 0;

            float s = GameConstants.FOUNDER_SKILL;
            staff.Add(new StaffMember
            {
                id = nextId++,
                name = "Vous (fondateur)",
                initials = "VF",
                isFounder = true,
                skills = new[] { s, s, s },
                morale = 100f,
                hiredYear = GameManager.Time != null ? GameManager.Time.CurrentYear : GameConstants.STARTING_YEAR
            });
            GenerateCandidates();

            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[StaffManager] Initialisé : fondateur seul, {candidates.Count} candidat(s)");
        }

        public void Reset() => Initialize();

        // ===================================================================
        // REQUÊTES
        // ===================================================================

        public StaffMember GetStaff(int id) => staff.Find(m => m.id == id);

        public int ResearcherCount
        {
            get
            {
                int n = 0;
                foreach (StaffMember m in staff) if (m.IsResearcher && !m.InTraining) n++;
                return n;
            }
        }

        /// <summary>Puissance du laboratoire interne : somme des compétences de recherche x productivité</summary>
        public float ResearchPower
        {
            get
            {
                float p = 0f;
                foreach (StaffMember m in staff)
                    if (m.IsResearcher && !m.InTraining) p += m.research / GameConstants.SKILL_POINTS_PER_STAFF * Productivity(m);
                return p;
            }
        }

        /// <summary>Moral moyen (fondateur exclu)</summary>
        public float AverageMorale
        {
            get
            {
                float sum = 0f; int n = 0;
                foreach (StaffMember m in staff) if (!m.isFounder) { sum += m.morale; n++; }
                return n > 0 ? sum / n : GameConstants.MORALE_START;
            }
        }

        /// <summary>Productivité d'un salarié selon son moral (le fondateur est toujours à 1)</summary>
        public static float Productivity(StaffMember m)
        {
            if (m == null || m.isFounder) return 1f;
            return Mathf.Lerp(GameConstants.PRODUCTIVITY_MIN, GameConstants.PRODUCTIVITY_MAX, Mathf.Clamp01(m.morale / 100f));
        }

        /// <summary>Spécialité (D56) : axe le plus fort, ou généraliste si les deux meilleurs axes sont proches ; chercheur à part</summary>
        public static StaffSpecialty Specialty(StaffMember m)
        {
            if (m.IsResearcher) return StaffSpecialty.Researcher;
            int best = BestAxis(m);
            float second = 0f;
            for (int a = 0; a < m.skills.Length; a++) if (a != best) second = Mathf.Max(second, m.skills[a]);
            if (m.skills[best] - second < GameConstants.GENERALIST_GAP * m.skills[best]) return StaffSpecialty.Generalist;
            return (StaffSpecialty)best;
        }

        /// <summary>Compétence principale (meilleur axe ou recherche)</summary>
        public static float MainSkill(StaffMember m) => m.IsResearcher ? m.research : m.skills[BestAxis(m)];

        /// <summary>Salaire du marché pour les compétences actuelles du salarié</summary>
        public static float MarketSalary(StaffMember m, int year) => SalaryFor(m, year);

        /// <summary>Coût d'une formation à l'année courante</summary>
        public static float TrainingCost(int year) => Mathf.Round(GameConstants.TRAINING_COST * CalculationSystem.Inflation(year) / 10f) * 10f;

        /// <summary>Frais d'embauche d'un candidat</summary>
        public static float HireFee(StaffMember m) => Mathf.Round(m.salary * GameConstants.HIRE_FEE_MONTHS);

        /// <summary>Indemnité de licenciement</summary>
        public static float Severance(StaffMember m) => Mathf.Round(m.salary * GameConstants.SEVERANCE_MONTHS);

        /// <summary>Axe où le salarié est le plus fort</summary>
        public static int BestAxis(StaffMember m)
        {
            int best = 0;
            for (int a = 1; a < m.skills.Length; a++) if (m.skills[a] > m.skills[best]) best = a;
            return best;
        }

        // ===================================================================
        // ACTIONS DU JOUEUR
        // ===================================================================

        /// <summary>Embauche un candidat : frais d'embauche payés, salaire ajouté aux dépenses mensuelles</summary>
        public bool Hire(int candidateId, out string reason)
        {
            reason = "";
            StaffMember c = candidates.Find(m => m.id == candidateId);
            if (c == null) { reason = "Ce candidat n'est plus disponible."; return false; }
            if (IsFull) { reason = $"Bureau complet : {GameConstants.MAX_STAFF} personnes au maximum."; return false; }

            FinanceManager f = GameManager.Finance;
            float fee = HireFee(c);
            if (f != null && f.CurrentMoney < fee) { reason = $"Trésorerie insuffisante : {fee:N0} € de frais d'embauche."; return false; }

            f?.RemoveMoney(fee, $"Embauche : {c.name}");
            f?.AddMonthlyExpense(c.salary);
            candidates.Remove(c);
            c.hiredYear = GameManager.Time != null ? GameManager.Time.CurrentYear : GameConstants.STARTING_YEAR;
            staff.Add(c);
            OnStaffChanged?.Invoke();

            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[StaffManager] Embauche : {c.name} ({c.salary:N0} €/mois)");
            return true;
        }

        /// <summary>Licencie un salarié (le fondateur ne peut pas l'être) : il quitte son axe, indemnité payée</summary>
        public bool Fire(int id, out string reason)
        {
            reason = "";
            StaffMember m = GetStaff(id);
            if (m == null) { reason = "Salarié introuvable."; return false; }
            if (m.isFounder) { reason = "Le fondateur ne peut pas être licencié."; return false; }

            CoasterManager.Instance?.Unassign(m);
            FinanceManager f = GameManager.Finance;
            f?.RemoveMoney(Severance(m), $"Indemnité de licenciement : {m.name}", allowDebt: true);
            f?.RemoveMonthlyExpense(m.salary);
            staff.Remove(m);
            OnStaffChanged?.Invoke();
            return true;
        }

        /// <summary>Augmente le salaire de RAISE_RATE : moral en hausse, dépense mensuelle mise à jour</summary>
        public bool GiveRaise(int id, out string reason)
        {
            reason = "";
            StaffMember m = GetStaff(id);
            if (m == null || m.isFounder) { reason = "Impossible pour ce salarié."; return false; }
            float before = m.salary;
            m.salary = Mathf.Round(m.salary * (1f + GameConstants.RAISE_RATE) / 10f) * 10f;
            GameManager.Finance?.RemoveMonthlyExpense(before);
            GameManager.Finance?.AddMonthlyExpense(m.salary);
            m.morale = Mathf.Min(100f, m.morale + GameConstants.MORALE_RAISE_BONUS);
            m.raises++;
            OnStaffChanged?.Invoke();
            return true;
        }

        /// <summary>
        /// Envoie un salarié en formation sur un axe (0 à 2) ou en recherche (axe 3 = AXIS_RESEARCH) :
        /// il quitte son affectation et reste indisponible TRAINING_MONTHS mois, puis gagne TRAINING_SKILL_GAIN.
        /// </summary>
        public bool StartTraining(int id, int axis, out string reason)
        {
            reason = "";
            StaffMember m = GetStaff(id);
            if (m == null) { reason = "Salarié introuvable."; return false; }
            if (m.InTraining) { reason = "Déjà en formation."; return false; }
            if (m.IsResearcher != (axis == StaffMember.AXIS_RESEARCH)) { reason = "Formation hors du métier du salarié."; return false; }
            int year = GameManager.Time != null ? GameManager.Time.CurrentYear : GameConstants.STARTING_YEAR;
            float cost = TrainingCost(year);
            FinanceManager f = GameManager.Finance;
            if (f != null && !f.CanAfford(cost)) { reason = $"Trésorerie insuffisante ({cost:N0} €)."; return false; }

            f?.RemoveMoney(cost, $"Formation : {m.name}");
            CoasterManager.Instance?.Unassign(m);
            m.trainingAxis = axis;
            m.trainingMonthsLeft = GameConstants.TRAINING_MONTHS;
            OnStaffChanged?.Invoke();
            return true;
        }

        /// <summary>Remonte le moral de toute l'équipe (belle livraison)</summary>
        public void BoostTeamMorale(float amount)
        {
            foreach (StaffMember m in staff) if (!m.isFounder) m.morale = Mathf.Clamp(m.morale + amount, 0f, 100f);
            OnStaffChanged?.Invoke();
        }

        // ===================================================================
        // TICK MENSUEL (après la production)
        // ===================================================================

        /// <summary>Un salarié a démissionné (moral trop bas)</summary>
        public event Action<StaffMember> OnResigned;

        /// <summary>Une formation est terminée</summary>
        public event Action<StaffMember> OnTrainingDone;

        public void OnMonthTick(int year, int month)
        {
            // Progression : un mois sur un axe fait gagner de la compétence sur cet axe ;
            // un mois au laboratoire (s'il travaille) fait progresser les chercheurs
            bool changed = false;
            bool labBusy = ResearchManager.Instance != null && ResearchManager.Instance.LabProject != null;
            foreach (StaffMember m in staff)
            {
                if (m.InTraining)
                {
                    m.trainingMonthsLeft--;
                    if (m.trainingMonthsLeft <= 0) FinishTraining(m);
                    changed = true;
                    continue;
                }
                if (m.IsResearcher)
                {
                    if (!labBusy) { m.idleMonths++; continue; }
                    m.idleMonths = 0;
                    float before = m.research;
                    m.research = Mathf.Min(GameConstants.STAFF_SKILL_MAX,
                        before + Mathf.Max(0f, GameConstants.RESEARCH_XP_PER_MONTH * (1f - before / GameConstants.STAFF_SKILL_MAX)));
                    m.monthsWorked++;
                    if (Mathf.Floor(m.research / 10f) > Mathf.Floor(before / 10f)) OnSkillUp?.Invoke(m, StaffMember.AXIS_RESEARCH);
                    changed = true;
                    continue;
                }
                if (!m.IsAssigned || m.axis < 0) { m.idleMonths++; continue; }
                m.idleMonths = 0;
                float b = m.skills[m.axis];
                float gain = GameConstants.STAFF_XP_PER_MONTH * (1f - b / GameConstants.STAFF_SKILL_MAX);
                m.skills[m.axis] = Mathf.Min(GameConstants.STAFF_SKILL_MAX, b + Mathf.Max(0f, gain));
                m.monthsWorked++;
                if (Mathf.Floor(m.skills[m.axis] / 10f) > Mathf.Floor(b / 10f)) OnSkillUp?.Invoke(m, m.axis);
                changed = true;
            }

            // Moral et démissions
            UpdateMorale(year);
            if (changed) CoasterManager.Instance?.RefreshForces();

            // Nouveaux candidats
            monthsSinceRefresh++;
            if (monthsSinceRefresh >= GameConstants.CANDIDATES_REFRESH_MONTHS)
            {
                monthsSinceRefresh = 0;
                GenerateCandidates();
                changed = true;
            }
            if (changed) OnStaffChanged?.Invoke();
        }

        private void FinishTraining(StaffMember m)
        {
            int axis = m.trainingAxis;
            m.trainingAxis = -1;
            m.trainingMonthsLeft = 0;
            if (axis == StaffMember.AXIS_RESEARCH) m.research = Mathf.Min(GameConstants.STAFF_SKILL_MAX, m.research + GameConstants.TRAINING_SKILL_GAIN);
            else if (axis >= 0 && axis < m.skills.Length) m.skills[axis] = Mathf.Min(GameConstants.STAFF_SKILL_MAX, m.skills[axis] + GameConstants.TRAINING_SKILL_GAIN);
            m.morale = Mathf.Min(100f, m.morale + GameConstants.MORALE_TRAINING_BONUS);
            OnTrainingDone?.Invoke(m);
        }

        /// <summary>Moral visé : base + écart de salaire au marché - ennui ; le moral s'en rapproche chaque mois</summary>
        public static float TargetMorale(StaffMember m, int year)
        {
            float market = Mathf.Max(1f, MarketSalary(m, year));
            float pay = (m.salary / market - 1f) * 10f * GameConstants.MORALE_PER_PAY_10PCT;
            pay = Mathf.Clamp(pay, -GameConstants.MORALE_PAY_MAX, GameConstants.MORALE_PAY_MAX);
            float idle = Mathf.Min(GameConstants.MORALE_IDLE_MAX,
                                   Mathf.Max(0, m.idleMonths - GameConstants.MORALE_IDLE_GRACE) * GameConstants.MORALE_IDLE_PER_MONTH);
            return Mathf.Clamp(GameConstants.MORALE_BASE + pay - idle, 0f, 100f);
        }

        private void UpdateMorale(int year)
        {
            for (int i = staff.Count - 1; i >= 0; i--)
            {
                StaffMember m = staff[i];
                if (m.isFounder) { m.morale = 100f; continue; }
                float target = TargetMorale(m, year);
                m.morale = Mathf.Clamp(m.morale + (target - m.morale) * GameConstants.MORALE_ADJUST_RATE, 0f, 100f);

                if (m.morale < GameConstants.MORALE_QUIT_THRESHOLD && UnityEngine.Random.value < GameConstants.MORALE_QUIT_CHANCE)
                {
                    CoasterManager.Instance?.Unassign(m);
                    GameManager.Finance?.RemoveMonthlyExpense(m.salary);
                    staff.RemoveAt(i);
                    OnResigned?.Invoke(m);
                }
            }
        }

        // ===================================================================
        // CANDIDATS
        // ===================================================================

        private void GenerateCandidates()
        {
            candidates.Clear();
            int year = GameManager.Time != null ? GameManager.Time.CurrentYear : GameConstants.STARTING_YEAR;
            float reputation = GameManager.Reputation != null ? GameManager.Reputation.CurrentReputation / 100f : 0f;
            int level = GameManager.Reputation != null ? (int)GameManager.Reputation.CurrentLevel : 0;
            int count = Mathf.Min(GameConstants.CANDIDATES_MAX, GameConstants.CANDIDATES_BASE + level / 2);

            for (int i = 0; i < count; i++)
                candidates.Add(CreateCandidate(year, reputation));
        }

        private StaffMember CreateCandidate(int year, float reputation)
        {
            // Points (D58) : un débutant a environ 100 points au total ; la réputation attire de meilleurs profils
            float bonus = reputation * UnityEngine.Random.value * GameConstants.CANDIDATE_REPUTATION_POINTS;
            var skills = new float[ProductionModel.AXIS_COUNT];
            bool researcher = UnityEngine.Random.value < GameConstants.CANDIDATE_RESEARCHER_SHARE;
            float research = 0f;
            if (researcher)
            {
                research = RoundPoints(UnityEngine.Random.Range(GameConstants.CANDIDATE_RESEARCH_MIN, GameConstants.CANDIDATE_RESEARCH_MAX) + bonus * 0.5f);
                for (int a = 0; a < skills.Length; a++) skills[a] = RoundPoints(UnityEngine.Random.Range(5f, 25f));
            }
            else
            {
                float total = UnityEngine.Random.Range(GameConstants.CANDIDATE_TOTAL_MIN, GameConstants.CANDIDATE_TOTAL_MAX) + bonus;
                var shares = new float[skills.Length];
                if (UnityEngine.Random.value < GENERALIST_SHARE)
                    for (int a = 0; a < shares.Length; a++) shares[a] = UnityEngine.Random.Range(0.85f, 1.15f);
                else
                {
                    int specialty = UnityEngine.Random.Range(0, skills.Length);
                    float main = UnityEngine.Random.Range(GameConstants.CANDIDATE_SPECIALTY_SHARE_MIN, GameConstants.CANDIDATE_SPECIALTY_SHARE_MAX);
                    float split = UnityEngine.Random.Range(0.3f, 0.7f);
                    int other = 0;
                    for (int a = 0; a < shares.Length; a++)
                    {
                        if (a == specialty) shares[a] = main;
                        else shares[a] = (1f - main) * (other++ == 0 ? split : 1f - split);
                    }
                }
                float sum = 0f;
                foreach (float x in shares) sum += x;
                for (int a = 0; a < skills.Length; a++) skills[a] = RoundPoints(total * shares[a] / sum);
            }

            string first = FIRST_NAMES[UnityEngine.Random.Range(0, FIRST_NAMES.Length)];
            string last = LAST_NAMES[UnityEngine.Random.Range(0, LAST_NAMES.Length)];
            var m = new StaffMember
            {
                id = nextId++,
                name = $"{first} {last}",
                initials = $"{first[0]}{last[0]}",
                skills = skills,
                job = researcher ? StaffMember.JOB_RESEARCHER : StaffMember.JOB_DESIGNER,
                research = research,
                morale = GameConstants.MORALE_START,
                hiredYear = year
            };
            m.salary = SalaryFor(m, year);
            return m;
        }

        /// <summary>Total des points d'un concepteur (trois axes)</summary>
        public static float TotalPoints(StaffMember m)
        {
            float total = 0f;
            foreach (float s in m.skills) total += s;
            return total;
        }

        /// <summary>Moyenne des trois compétences (points)</summary>
        public static float AveragePoints(StaffMember m) => TotalPoints(m) / Mathf.Max(1, m.skills.Length);

        /// <summary>Salaire mensuel (€ de l'année) selon le total des points (D58)</summary>
        public static float SalaryFor(StaffMember m, int year)
        {
            float points = m.IsResearcher ? m.research * GameConstants.RESEARCHER_SALARY_FACTOR : TotalPoints(m);
            float salary = GameConstants.STAFF_SALARY_BASE
                           * Mathf.Pow(Mathf.Max(0.1f, points / GameConstants.SKILL_POINTS_PER_STAFF), GameConstants.STAFF_SALARY_EXPONENT)
                           * CalculationSystem.Inflation(year);
            return Mathf.Round(salary / 10f) * 10f;
        }

        private static float RoundPoints(float v) => Mathf.Round(Mathf.Clamp(v, 1f, GameConstants.STAFF_SKILL_MAX));

        /// <summary>Sauvegarde antérieure à D58 : compétences en facteur (1 = moyen) converties en points</summary>
        private static void MigrateToPoints(StaffMember m)
        {
            float max = m.research;
            foreach (float s in m.skills) max = Mathf.Max(max, s);
            if (max <= 0f || max > 5f) return;
            for (int a = 0; a < m.skills.Length; a++) m.skills[a] = Mathf.Round(m.skills[a] * GameConstants.SKILL_POINTS_PER_STAFF);
            m.research = Mathf.Round(m.research * GameConstants.SKILL_POINTS_PER_STAFF);
        }

        // ===================================================================
        // SÉRIALISATION
        // ===================================================================

        public StaffSaveData GetSaveData() => new StaffSaveData
        {
            staff = new List<StaffMember>(staff),
            candidates = new List<StaffMember>(candidates),
            nextId = nextId,
            monthsSinceRefresh = monthsSinceRefresh
        };

        public void LoadFromSaveData(StaffSaveData data)
        {
            if (data == null || data.staff == null || data.staff.Count == 0) { Initialize(); return; }
            staff = new List<StaffMember>(data.staff);
            candidates = data.candidates != null ? new List<StaffMember>(data.candidates) : new List<StaffMember>();
            nextId = data.nextId;
            monthsSinceRefresh = data.monthsSinceRefresh;
            foreach (StaffMember m in staff)
            {
                if (m.morale <= 0f) m.morale = m.isFounder ? 100f : GameConstants.MORALE_START;   // sauvegarde antérieure au moral
                MigrateToPoints(m);
            }
            foreach (StaffMember m in candidates) MigrateToPoints(m);
            OnStaffChanged?.Invoke();
        }

#if UNITY_EDITOR
        [ContextMenu("Nouveaux candidats")]
        private void DebugCandidates() { GenerateCandidates(); OnStaffChanged?.Invoke(); }
#endif
    }

    /// <summary>
    /// Salarié du bureau d'études (ou candidat). Une compétence par axe de travail, en points (D58 : 100 points = charge 1) ;
    /// la charge d'un axe = somme des points des salariés qui y travaillent / 100.
    /// Un salarié travaille sur un seul axe à la fois et peut en changer à tout moment.
    /// </summary>
    [Serializable]
    public class StaffMember
    {
        public int id;
        public string name;
        public string initials;
        public bool isFounder;
        public float[] skills = new float[ProductionModel.AXIS_COUNT];
        public float salary;            // € par mois (0 pour le fondateur)
        public int hiredYear;
        public int monthsWorked;
        public int projectId = -1;      // -1 = libre
        public int axis = -1;

        // Ressources humaines (D56)
        public const int JOB_DESIGNER = 0;
        public const int JOB_RESEARCHER = 1;
        public const int AXIS_RESEARCH = 3;  // formation en recherche

        public int job;                 // JOB_DESIGNER ou JOB_RESEARCHER
        public float research;          // compétence de recherche (chercheurs)
        public float morale = 70f;      // 0 à 100
        public int idleMonths;          // mois consécutifs sans travail
        public int trainingAxis = -1;   // axe de la formation en cours (AXIS_RESEARCH pour un chercheur)
        public int trainingMonthsLeft;
        public int raises;

        public bool IsResearcher => job == JOB_RESEARCHER;
        public bool InTraining => trainingMonthsLeft > 0;
        public bool IsAssigned => projectId >= 0;

        /// <summary>Concepteur disponible pour un axe de production</summary>
        public bool IsFree => !IsResearcher && !InTraining && projectId < 0;
    }

    /// <summary>Spécialité affichée d'un salarié (les trois premières valeurs = axes de production)</summary>
    public enum StaffSpecialty { Engineering = 0, Theming = 1, Automation = 2, Generalist = 3, Researcher = 4 }

    /// <summary>Données de sauvegarde du StaffManager</summary>
    [Serializable]
    public class StaffSaveData
    {
        public List<StaffMember> staff = new List<StaffMember>();
        public List<StaffMember> candidates = new List<StaffMember>();
        public int nextId = 1;
        public int monthsSinceRefresh;
    }
}
