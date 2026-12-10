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

        /// <summary>Bonus de compétence des candidats au niveau de réputation maximal</summary>
        private const float REPUTATION_SKILL_BONUS = 0.25f;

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

        // ===================================================================
        // TICK MENSUEL (après la production)
        // ===================================================================

        public void OnMonthTick(int year, int month)
        {
            // Progression : un mois sur un axe fait gagner de la compétence sur cet axe
            bool changed = false;
            foreach (StaffMember m in staff)
            {
                if (m.IsFree || m.axis < 0) continue;
                float before = m.skills[m.axis];
                float gain = GameConstants.STAFF_XP_PER_MONTH * (1f - before / GameConstants.STAFF_SKILL_MAX);
                m.skills[m.axis] = Mathf.Min(GameConstants.STAFF_SKILL_MAX, before + Mathf.Max(0f, gain));
                m.monthsWorked++;
                if (Mathf.Floor(m.skills[m.axis] * 10f) > Mathf.Floor(before * 10f)) OnSkillUp?.Invoke(m, m.axis);
                changed = true;
            }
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
            float bonus = reputation * REPUTATION_SKILL_BONUS;
            var skills = new float[ProductionModel.AXIS_COUNT];
            if (UnityEngine.Random.value < GENERALIST_SHARE)
            {
                for (int a = 0; a < skills.Length; a++) skills[a] = Round1(UnityEngine.Random.Range(0.75f, 1.15f) + bonus);
            }
            else
            {
                int specialty = UnityEngine.Random.Range(0, skills.Length);
                for (int a = 0; a < skills.Length; a++)
                    skills[a] = Round1(a == specialty
                        ? UnityEngine.Random.Range(GameConstants.CANDIDATE_SPECIALTY_MIN, GameConstants.CANDIDATE_SPECIALTY_MAX) + bonus
                        : UnityEngine.Random.Range(GameConstants.CANDIDATE_OTHER_MIN, GameConstants.CANDIDATE_OTHER_MAX) + bonus * 0.5f);
            }

            string first = FIRST_NAMES[UnityEngine.Random.Range(0, FIRST_NAMES.Length)];
            string last = LAST_NAMES[UnityEngine.Random.Range(0, LAST_NAMES.Length)];
            var m = new StaffMember
            {
                id = nextId++,
                name = $"{first} {last}",
                initials = $"{first[0]}{last[0]}",
                skills = skills,
                hiredYear = year
            };
            m.salary = SalaryFor(m, year);
            return m;
        }

        /// <summary>Salaire mensuel (€ de l'année) selon la compétence moyenne</summary>
        public static float SalaryFor(StaffMember m, int year)
        {
            float avg = 0f;
            foreach (float s in m.skills) avg += s;
            avg /= Mathf.Max(1, m.skills.Length);
            float salary = GameConstants.STAFF_SALARY_BASE * Mathf.Pow(Mathf.Max(0.1f, avg), GameConstants.STAFF_SALARY_EXPONENT)
                           * CalculationSystem.Inflation(year);
            return Mathf.Round(salary / 10f) * 10f;
        }

        private static float Round1(float v) => Mathf.Round(Mathf.Clamp(v, 0.1f, GameConstants.STAFF_SKILL_MAX) * 10f) / 10f;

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
            OnStaffChanged?.Invoke();
        }

#if UNITY_EDITOR
        [ContextMenu("Nouveaux candidats")]
        private void DebugCandidates() { GenerateCandidates(); OnStaffChanged?.Invoke(); }
#endif
    }

    /// <summary>
    /// Salarié du bureau d'études (ou candidat). Une compétence par axe de travail (1 = moyen) ;
    /// la charge d'un axe = somme des compétences des salariés qui y travaillent.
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

        public bool IsFree => projectId < 0;
    }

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
