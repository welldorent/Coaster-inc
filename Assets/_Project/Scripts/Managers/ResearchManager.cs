using System;
using System.Collections.Generic;
using UnityEngine;
using CoasterInc.Core;
using CoasterInc.Data;

namespace CoasterInc.Systems
{
    /// <summary>Ce qui est recherché</summary>
    public enum ResearchKind { Technology, Ride, Patent }

    /// <summary>
    /// Centre de recherche externe : une équipe fixe, une marge sur le coût, un risque de retard.
    /// Plus il est cher, plus il est grand et fiable.
    /// </summary>
    public class ResearchCenter
    {
        public string id;
        public string name;
        public int fromYear;            // ouvre ses portes cette année-là
        public int researchers;
        public float skill;             // compétence moyenne de ses chercheurs
        public float margin;            // marge ajoutée au coût de la recherche
        public float delayChance;       // probabilité mensuelle de perdre le mois (retard)
        public string pitch;

        public float Power => researchers * skill;
    }

    /// <summary>Recherche en cours</summary>
    [Serializable]
    public class ResearchProject
    {
        public int id;
        public ResearchKind kind;
        public string targetId;
        public string centerId = "";    // vide = laboratoire interne
        public float workTotal;         // chercheurs-mois nécessaires
        public float workDone;
        public float cost;              // payé au lancement
        public int monthsElapsed;
        public int setbacks;            // mois perdus (retards du centre externe)

        public bool IsInternal => string.IsNullOrEmpty(centerId);
        public float Progress => workTotal > 0f ? Mathf.Clamp01(workDone / workTotal) : 0f;
    }

    /// <summary>
    /// Recherche (D57) : technologies, types d'attractions et brevets passent tous par ici.
    ///
    /// - Laboratoire interne : tous les chercheurs salariés (StaffManager) y travaillent ensemble, sur un projet
    ///   à la fois. La durée dépend de leur nombre et de leur compétence ; seule une part du coût est payée
    ///   (matériel, prototypes), les salaires étant déjà versés chaque mois.
    /// - Centres externes : chacun prend un projet à la fois ; ils facturent le coût plus leur marge, avec leur
    ///   propre équipe et un risque de retard (mois perdus) propre à chacun.
    ///
    /// Les durées des données (mois) valent pour une équipe de référence de RESEARCH_REFERENCE_TEAM chercheurs
    /// de compétence 1 : travail total = mois x équipe de référence.
    /// </summary>
    public class ResearchManager : MonoBehaviour
    {
        // ===================================================================
        // SINGLETON
        // ===================================================================

        private static ResearchManager _instance;
        public static ResearchManager Instance
        {
            get
            {
                if (_instance == null) _instance = FindAnyObjectByType<ResearchManager>();
                return _instance;
            }
        }

        /// <summary>Centres externes (noms fictifs)</summary>
        public static readonly ResearchCenter[] Centers =
        {
            new ResearchCenter { id = "lemaire", name = "Atelier d'études Lemaire", fromYear = 1950, researchers = 2, skill = 0.9f,
                                 margin = 0.20f, delayChance = 0.25f, pitch = "Petit et bon marché, mais souvent en retard." },
            new ResearchCenter { id = "forges", name = "Institut technique des Forges", fromYear = 1950, researchers = 4, skill = 1.0f,
                                 margin = 0.45f, delayChance = 0.12f, pitch = "Une équipe solide au tarif raisonnable." },
            new ResearchCenter { id = "vertex", name = "Vertex Ingénierie", fromYear = 1965, researchers = 6, skill = 1.1f,
                                 margin = 0.70f, delayChance = 0.06f, pitch = "Rapide et fiable, pour les projets pressés." },
            new ResearchCenter { id = "helios", name = "Centre de R&D Hélios", fromYear = 1985, researchers = 10, skill = 1.2f,
                                 margin = 1.10f, delayChance = 0.03f, pitch = "Le plus grand centre : très rapide, très cher." }
        };

        public static ResearchCenter GetCenter(string id) => Array.Find(Centers, c => c.id == id);

        // ===================================================================
        // ÉTAT
        // ===================================================================

        [SerializeField] private List<ResearchProject> projects = new List<ResearchProject>();
        [SerializeField] private int nextId = 1;

        public IReadOnlyList<ResearchProject> Projects => projects;

        /// <summary>Projet du laboratoire interne (null s'il est libre)</summary>
        public ResearchProject LabProject => projects.Find(p => p.IsInternal);

        public ResearchProject GetCenterProject(string centerId) => projects.Find(p => p.centerId == centerId);

        public ResearchProject GetProject(ResearchKind kind, string targetId) =>
            projects.Find(p => p.kind == kind && p.targetId == targetId);

        public bool IsInResearch(ResearchKind kind, string targetId) => GetProject(kind, targetId) != null;

        public List<ResearchProject> GetProjects(ResearchKind kind) => projects.FindAll(p => p.kind == kind);

        private static int Year => GameManager.Time != null ? GameManager.Time.CurrentYear : GameConstants.STARTING_YEAR;

        /// <summary>Centres ouverts cette année</summary>
        public static List<ResearchCenter> OpenCenters()
        {
            var list = new List<ResearchCenter>();
            foreach (ResearchCenter c in Centers) if (Year >= c.fromYear) list.Add(c);
            return list;
        }

        // ===================================================================
        // ÉVÉNEMENTS
        // ===================================================================

        public event Action<ResearchProject> OnResearchStarted;
        public event Action<ResearchProject> OnResearchCompleted;
        /// <summary>Un centre externe a pris du retard ce mois-ci</summary>
        public event Action<ResearchProject> OnResearchSetback;

        // ===================================================================
        // CYCLE DE VIE
        // ===================================================================

        private void Awake()
        {
            if (_instance != null && _instance != this) { Destroy(this); return; }
            _instance = this;
        }

        public void Initialize()
        {
            projects.Clear();
            nextId = 1;
        }

        public void Reset() => Initialize();

        // ===================================================================
        // CIBLES : NOM, COÛT DE BASE, DURÉE DE RÉFÉRENCE, CONDITIONS
        // ===================================================================

        public static string TargetName(ResearchKind kind, string id)
        {
            switch (kind)
            {
                case ResearchKind.Technology: { TechnologyData t = GameDatabase.GetTechnology(id); return t != null ? t.technologyName : id; }
                case ResearchKind.Ride:       { CoasterData c = GameDatabase.GetCoaster(id); return c != null ? c.coasterName : id; }
                default:                      { PatentData p = GameDatabase.GetPatent(id); return p != null ? p.patentName : id; }
            }
        }

        /// <summary>Coût de base (€ de l'année), avant part interne ou marge externe ; redevances non comprises</summary>
        public static float BaseCost(ResearchKind kind, string id)
        {
            switch (kind)
            {
                case ResearchKind.Technology: return TechnologyManager.Instance.GetBaseResearchCost(GameDatabase.GetTechnology(id));
                case ResearchKind.Ride:       return TechnologyManager.Instance.GetRideResearchCost(GameDatabase.GetCoaster(id));
                default:                      return PatentManager.Instance.GetResearchCost(GameDatabase.GetPatent(id));
            }
        }

        /// <summary>Durée avec l'équipe de référence (mois)</summary>
        public static int ReferenceMonths(ResearchKind kind, string id)
        {
            switch (kind)
            {
                case ResearchKind.Technology: return TechnologyManager.Instance.GetResearchMonths(GameDatabase.GetTechnology(id));
                case ResearchKind.Ride:       { CoasterData c = GameDatabase.GetCoaster(id); return c != null ? Mathf.Max(1, c.researchMonths) : 1; }
                default:                      return PatentManager.Instance.GetResearchMonths(GameDatabase.GetPatent(id));
            }
        }

        /// <summary>Travail total (chercheurs-mois)</summary>
        public static float Work(ResearchKind kind, string id) => ReferenceMonths(kind, id) * GameConstants.RESEARCH_REFERENCE_TEAM;

        /// <summary>La cible peut-elle être recherchée (conditions propres, hors équipe et trésorerie) ?</summary>
        public static bool TargetAvailable(ResearchKind kind, string id, out string reason)
        {
            switch (kind)
            {
                case ResearchKind.Technology: return TechnologyManager.Instance.CanResearch(GameDatabase.GetTechnology(id), out reason);
                case ResearchKind.Ride:       return TechnologyManager.Instance.CanResearchRide(GameDatabase.GetCoaster(id), out reason);
                default:                      return PatentManager.Instance.CanResearch(GameDatabase.GetPatent(id), out reason);
            }
        }

        /// <summary>Redevance due à la concurrence pour une recherche de technologie (0 sinon)</summary>
        public static float Royalty(ResearchKind kind, string id) =>
            kind == ResearchKind.Technology ? TechnologyManager.Instance.GetRoyaltyCost(GameDatabase.GetTechnology(id)) : 0f;

        // ===================================================================
        // DEVIS
        // ===================================================================

        /// <summary>Devis du laboratoire interne (months = -1 sans chercheur)</summary>
        public void QuoteInternal(ResearchKind kind, string id, out float cost, out int months)
        {
            cost = Mathf.Round(BaseCost(kind, id) * GameConstants.RESEARCH_INTERNAL_COST_SHARE / 100f) * 100f + Royalty(kind, id);
            float power = StaffManager.Instance != null ? StaffManager.Instance.ResearchPower : 0f;
            months = power > 0.01f ? Mathf.Max(1, Mathf.CeilToInt(Work(kind, id) / power)) : -1;
        }

        /// <summary>Devis d'un centre externe (durée sans retard)</summary>
        public static void QuoteCenter(ResearchCenter c, ResearchKind kind, string id, out float cost, out int months)
        {
            cost = Mathf.Round(BaseCost(kind, id) * (1f + c.margin) / 100f) * 100f + Royalty(kind, id);
            months = Mathf.Max(1, Mathf.CeilToInt(Work(kind, id) / c.Power));
        }

        /// <summary>Peut-on lancer cette recherche avec cette équipe (centerId vide = laboratoire interne) ?</summary>
        public bool CanStart(ResearchKind kind, string id, string centerId, out string reason)
        {
            if (!TargetAvailable(kind, id, out reason)) return false;
            float cost;
            if (string.IsNullOrEmpty(centerId))
            {
                if (LabProject != null) { reason = "Le laboratoire travaille déjà."; return false; }
                QuoteInternal(kind, id, out cost, out int months);
                if (months < 0) { reason = "Aucun chercheur : recrutez-en (onglet Équipe)."; return false; }
            }
            else
            {
                ResearchCenter c = GetCenter(centerId);
                if (c == null || Year < c.fromYear) { reason = "Centre indisponible."; return false; }
                if (GetCenterProject(centerId) != null) { reason = "Ce centre est déjà occupé."; return false; }
                QuoteCenter(c, kind, id, out cost, out _);
            }
            if (GameManager.Finance != null && !GameManager.Finance.CanAfford(cost)) { reason = "Fonds insuffisants."; return false; }
            reason = "";
            return true;
        }

        // ===================================================================
        // ACTIONS
        // ===================================================================

        /// <summary>Lance une recherche (paiement immédiat, redevances comprises)</summary>
        public bool StartResearch(ResearchKind kind, string id, string centerId, out string reason)
        {
            if (!CanStart(kind, id, centerId, out reason)) return false;
            bool internalLab = string.IsNullOrEmpty(centerId);
            float cost;
            if (internalLab) QuoteInternal(kind, id, out cost, out _);
            else QuoteCenter(GetCenter(centerId), kind, id, out cost, out _);

            float royalty = Royalty(kind, id);
            string team = internalLab ? "laboratoire" : GetCenter(centerId).name;
            if (cost - royalty > 0f && !GameManager.Finance.RemoveMoney(cost - royalty, $"Recherche ({team}) : {TargetName(kind, id)}"))
            { reason = "Fonds insuffisants."; return false; }
            if (royalty > 0f && kind == ResearchKind.Technology)
                GameManager.Patents?.PayRoyalties(GameDatabase.GetTechnology(id), TechnologyManager.Instance.GetBaseResearchCost(GameDatabase.GetTechnology(id)));

            var r = new ResearchProject
            {
                id = nextId++, kind = kind, targetId = id, centerId = internalLab ? "" : centerId,
                workTotal = Work(kind, id), cost = cost
            };
            projects.Add(r);
            OnResearchStarted?.Invoke(r);
            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[ResearchManager] {TargetName(kind, id)} lancée ({team}, {cost:N0} €, {r.workTotal:F1} chercheurs-mois)");
            return true;
        }

        /// <summary>Abandonne une recherche (sans remboursement)</summary>
        public void Abort(ResearchProject r) => projects.Remove(r);

        // ===================================================================
        // TICK MENSUEL (appelé par le GameManager, avant les brevets)
        // ===================================================================

        public void OnMonthTick(int year, int month)
        {
            float labPower = StaffManager.Instance != null ? StaffManager.Instance.ResearchPower : 0f;
            for (int i = projects.Count - 1; i >= 0; i--)
            {
                ResearchProject r = projects[i];
                r.monthsElapsed++;
                float power;
                if (r.IsInternal) power = labPower;
                else
                {
                    ResearchCenter c = GetCenter(r.centerId);
                    if (c == null) { projects.RemoveAt(i); continue; }
                    if (UnityEngine.Random.value < c.delayChance)
                    {
                        r.setbacks++;
                        OnResearchSetback?.Invoke(r);
                        continue;
                    }
                    power = c.Power;
                }
                r.workDone += power;
                if (r.workDone + 0.001f < r.workTotal) continue;

                projects.RemoveAt(i);
                Complete(r);
            }
        }

        private void Complete(ResearchProject r)
        {
            switch (r.kind)
            {
                case ResearchKind.Technology: TechnologyManager.Instance?.CompleteTechnology(r.targetId); break;
                case ResearchKind.Ride:       TechnologyManager.Instance?.UnlockRide(r.targetId); break;
                default:                      PatentManager.Instance?.Grant(GameDatabase.GetPatent(r.targetId)); break;
            }
            OnResearchCompleted?.Invoke(r);
        }

        /// <summary>Mois restants estimés (sans retard) d'un projet en cours (-1 si le laboratoire n'a pas de chercheur)</summary>
        public int MonthsRemaining(ResearchProject r)
        {
            float power = r.IsInternal ? (StaffManager.Instance != null ? StaffManager.Instance.ResearchPower : 0f)
                                       : GetCenter(r.centerId)?.Power ?? 0f;
            if (power <= 0.01f) return -1;
            return Mathf.Max(0, Mathf.CeilToInt((r.workTotal - r.workDone) / power));
        }

        /// <summary>Nom de l'équipe d'un projet</summary>
        public static string TeamName(ResearchProject r) => r.IsInternal ? "Votre laboratoire" : GetCenter(r.centerId)?.name ?? "Centre externe";

        // ===================================================================
        // SÉRIALISATION
        // ===================================================================

        public ResearchSaveData GetSaveData() => new ResearchSaveData
        {
            projects = new List<ResearchProject>(projects),
            nextId = nextId
        };

        public void LoadFromSaveData(ResearchSaveData data)
        {
            projects = data?.projects != null ? new List<ResearchProject>(data.projects) : new List<ResearchProject>();
            nextId = data != null ? Mathf.Max(1, data.nextId) : 1;
        }

#if UNITY_EDITOR
        [ContextMenu("Terminer toutes les recherches")]
        private void DebugFinishAll()
        {
            foreach (ResearchProject r in new List<ResearchProject>(projects)) { projects.Remove(r); Complete(r); }
        }
#endif
    }

    /// <summary>Données de sauvegarde du ResearchManager</summary>
    [Serializable]
    public class ResearchSaveData
    {
        public List<ResearchProject> projects = new List<ResearchProject>();
        public int nextId = 1;
    }
}
