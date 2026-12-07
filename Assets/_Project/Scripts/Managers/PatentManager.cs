using System;
using System.Collections.Generic;
using UnityEngine;
using CoasterInc.Core;
using CoasterInc.Data;

namespace CoasterInc.Systems
{
    /// <summary>Situation d'un brevet pour le joueur</summary>
    public enum PatentStatus
    {
        Upcoming,       // pas encore découvrable (mode Histoire)
        Available,      // le joueur peut financer sa découverte
        Funding,        // découverte en cours au bureau de recherche externe
        Owned,          // détenu par le joueur, valide
        OwnedExpired,   // déposé par le joueur, expiré
        Competitor,     // détenu par la concurrence, valide (redevance due)
        PublicDomain    // brevet de la concurrence expiré : libre
    }

    /// <summary>
    /// Brevets = découvertes généralistes (PatentData), distinctes des technologies applicatives.
    /// - Le joueur finance leur découverte auprès d'un bureau de recherche externe (une à la fois,
    ///   payée au lancement) ; plus tard, ses propres scientifiques pourront s'en charger.
    /// - Mode Histoire : découvrable au plus tôt à availableFromYear, et jamais plus de
    ///   PATENT_MAX_YEARS_AHEAD ans avant la date historique. Si la concurrence dépose le brevet
    ///   (date historique) avant la fin de la découverte, l'argent est perdu.
    /// - Un brevet ne bloque personne : qui exploite une recherche utilisant un brevet détenu par
    ///   un autre (directement ou via ses prérequis) paie PATENT_ROYALTY_RATE du coût de la recherche,
    ///   pendant PATENT_DURATION_YEARS ans. Le joueur paie ces redevances à la concurrence et
    ///   perçoit celles des concurrents qui exploitent ses brevets.
    /// </summary>
    public class PatentManager : MonoBehaviour
    {
        // ===================================================================
        // SINGLETON
        // ===================================================================

        private static PatentManager _instance;
        public static PatentManager Instance
        {
            get
            {
                if (_instance == null) _instance = FindAnyObjectByType<PatentManager>();
                return _instance;
            }
        }

        // ===================================================================
        // ÉTAT
        // ===================================================================

        [SerializeField] private List<OwnedPatent> owned = new List<OwnedPatent>();
        [SerializeField] private string fundingId = "";
        [SerializeField] private int fundingMonthsDone;
        [SerializeField] private int fundingMonthsTotal;
        [SerializeField] private float royaltiesEarned;
        [SerializeField] private float royaltiesPaid;

        public IReadOnlyList<OwnedPatent> Owned => owned;
        public bool IsFunding => !string.IsNullOrEmpty(fundingId);
        public PatentData CurrentFunding => GameDatabase.GetPatent(fundingId);
        public float FundingProgress => fundingMonthsTotal > 0 ? (float)fundingMonthsDone / fundingMonthsTotal : 0f;
        public int FundingMonthsRemaining => Mathf.Max(0, fundingMonthsTotal - fundingMonthsDone);
        public float RoyaltiesEarned => royaltiesEarned;
        public float RoyaltiesPaid => royaltiesPaid;

        /// <summary>Brevets requis par chaque technologie, prérequis compris (calculé une fois)</summary>
        private static readonly Dictionary<string, List<PatentData>> lineageCache = new Dictionary<string, List<PatentData>>();

        private static int Year => GameManager.Time != null ? GameManager.Time.CurrentYear : GameConstants.STARTING_YEAR;

        // ===================================================================
        // ÉVÉNEMENTS
        // ===================================================================

        public event Action<PatentData> OnPatentGranted;
        /// <summary>La concurrence a déposé le brevet avant la fin de la découverte</summary>
        public event Action<PatentData> OnPatentLost;
        /// <summary>Redevances perçues en janvier (montant total, technologies concernées)</summary>
        public event Action<float, List<string>> OnRoyaltiesReceived;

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
            owned.Clear();
            fundingId = "";
            fundingMonthsDone = fundingMonthsTotal = 0;
            royaltiesEarned = royaltiesPaid = 0f;
            lineageCache.Clear();
        }

        public void Reset() => Initialize();

        // ===================================================================
        // REQUÊTES
        // ===================================================================

        public OwnedPatent GetOwned(string patentId) => owned.Find(o => o.patentId == patentId);

        public bool OwnsPatent(string patentId) => GetOwned(patentId) != null;

        /// <summary>Première année où le joueur peut financer la découverte</summary>
        public static int EarliestYear(PatentData p) =>
            Mathf.Max(p.availableFromYear, p.historicalYear - GameConstants.PATENT_MAX_YEARS_AHEAD);

        /// <summary>Fin de validité du brevet de la concurrence</summary>
        public static int CompetitorExpiryYear(PatentData p) => p.historicalYear + GameConstants.PATENT_DURATION_YEARS;

        public PatentStatus GetStatus(PatentData p)
        {
            int year = Year;
            OwnedPatent o = GetOwned(p.id);
            if (o != null) return year < o.expiryYear ? PatentStatus.Owned : PatentStatus.OwnedExpired;
            if (fundingId == p.id) return PatentStatus.Funding;
            if (year >= p.historicalYear) return year < CompetitorExpiryYear(p) ? PatentStatus.Competitor : PatentStatus.PublicDomain;
            return year >= EarliestYear(p) ? PatentStatus.Available : PatentStatus.Upcoming;
        }

        /// <summary>La découverte existe (joueur ou concurrence) : les recherches qui l'exploitent sont possibles</summary>
        public bool IsDiscovered(PatentData p)
        {
            PatentStatus s = GetStatus(p);
            return s == PatentStatus.Owned || s == PatentStatus.OwnedExpired || s == PatentStatus.Competitor || s == PatentStatus.PublicDomain;
        }

        /// <summary>Brevets exploités par une technologie : les siens et ceux de tous ses prérequis</summary>
        public static List<PatentData> GetLineage(TechnologyData tech)
        {
            if (tech == null) return new List<PatentData>();
            if (lineageCache.TryGetValue(tech.id, out var cached)) return cached;

            var result = new List<PatentData>();
            var visited = new HashSet<string>();
            void Visit(TechnologyData t)
            {
                if (t == null || !visited.Add(t.id)) return;
                foreach (PatentData p in t.requiredPatents) if (!result.Contains(p)) result.Add(p);
                foreach (TechnologyData pre in t.prerequisites) Visit(pre);
            }
            Visit(tech);
            lineageCache[tech.id] = result;
            return result;
        }

        /// <summary>Brevets de la lignée détenus par la concurrence (redevance due si le joueur recherche cette technologie)</summary>
        public List<PatentData> GetRoyaltyPatents(TechnologyData tech)
        {
            var list = new List<PatentData>();
            foreach (PatentData p in GetLineage(tech))
                if (GetStatus(p) == PatentStatus.Competitor) list.Add(p);
            return list;
        }

        /// <summary>Taux de redevance total sur la recherche d'une technologie</summary>
        public float GetRoyaltyRate(TechnologyData tech) => GetRoyaltyPatents(tech).Count * GameConstants.PATENT_ROYALTY_RATE;

        /// <summary>Technologies de l'arbre qui exploitent ce brevet (directement ou via leurs prérequis)</summary>
        public static List<TechnologyData> GetUsers(PatentData p)
        {
            var list = new List<TechnologyData>();
            foreach (TechnologyData t in GameDatabase.Technologies)
                if (GetLineage(t).Contains(p)) list.Add(t);
            return list;
        }

        public float GetFundingCost(PatentData p) =>
            Mathf.Round(p.researchCost * CalculationSystem.Inflation(Year) / 100f) * 100f;

        public int GetFundingMonths(PatentData p) => Mathf.Max(1, p.researchMonths);

        public bool CanFund(PatentData p, out string reason)
        {
            reason = "";
            if (p == null) { reason = "Brevet inconnu."; return false; }
            switch (GetStatus(p))
            {
                case PatentStatus.Upcoming:     reason = $"Découvrable dès {EarliestYear(p)}."; return false;
                case PatentStatus.Funding:      reason = "Découverte en cours."; return false;
                case PatentStatus.Owned:
                case PatentStatus.OwnedExpired: reason = "Déjà déposé par vous."; return false;
                case PatentStatus.Competitor:
                case PatentStatus.PublicDomain: reason = "Déjà déposé par la concurrence."; return false;
            }
            if (IsFunding) { reason = "Le bureau externe travaille déjà sur une découverte."; return false; }
            if (GameManager.Finance != null && !GameManager.Finance.CanAfford(GetFundingCost(p)))
            { reason = "Fonds insuffisants."; return false; }
            return true;
        }

        // ===================================================================
        // ACTIONS
        // ===================================================================

        /// <summary>Finance la découverte auprès du bureau de recherche externe (paiement immédiat)</summary>
        public bool StartFunding(string patentId)
        {
            PatentData p = GameDatabase.GetPatent(patentId);
            if (!CanFund(p, out string reason))
            {
                Debug.LogWarning($"[PatentManager] Financement impossible ({patentId}) : {reason}");
                return false;
            }
            float cost = GetFundingCost(p);
            if (!GameManager.Finance.RemoveMoney(cost, $"Bureau de recherche externe : {p.patentName}")) return false;

            fundingId = p.id;
            fundingMonthsDone = 0;
            fundingMonthsTotal = GetFundingMonths(p);
            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[PatentManager] Découverte financée : {p.patentName} ({fundingMonthsTotal} mois, {cost:N0} €)");
            return true;
        }

        /// <summary>Paie à la concurrence la redevance d'une recherche lancée par le joueur ; retourne le montant</summary>
        public float PayRoyalties(TechnologyData tech, float baseCost)
        {
            List<PatentData> patents = GetRoyaltyPatents(tech);
            if (patents.Count == 0) return 0f;
            float amount = Mathf.Round(baseCost * patents.Count * GameConstants.PATENT_ROYALTY_RATE / 100f) * 100f;
            if (amount <= 0f) return 0f;
            var names = new List<string>();
            foreach (PatentData p in patents) names.Add(p.patentName);
            if (!GameManager.Finance.RemoveMoney(amount, $"Redevance ({string.Join(", ", names)}) : {tech.technologyName}")) return 0f;
            royaltiesPaid += amount;
            return amount;
        }

        // ===================================================================
        // TICK MENSUEL (appelé par le GameManager, après la recherche)
        // ===================================================================

        public void OnMonthTick(int year, int month)
        {
            UpdateFunding(year);
            if (month == 1) CollectRoyalties(year);
        }

        private void UpdateFunding(int year)
        {
            if (!IsFunding) return;
            PatentData p = CurrentFunding;
            if (p == null) { fundingId = ""; return; }

            // La concurrence dépose le brevet à sa date historique : course perdue
            if (year >= p.historicalYear)
            {
                fundingId = "";
                fundingMonthsDone = fundingMonthsTotal = 0;
                OnPatentLost?.Invoke(p);
                return;
            }

            fundingMonthsDone++;
            if (fundingMonthsDone < fundingMonthsTotal) return;

            fundingId = "";
            fundingMonthsDone = fundingMonthsTotal = 0;
            owned.Add(new OwnedPatent { patentId = p.id, grantedYear = year, expiryYear = year + GameConstants.PATENT_DURATION_YEARS });
            GameManager.Reputation?.OnPatentDiscovered();
            OnPatentGranted?.Invoke(p);
            if (GameConstants.DEBUG_MODE) Debug.Log($"[PatentManager] Brevet obtenu : {p.patentName}");
        }

        /// <summary>
        /// Chaque janvier, les concurrents développent les technologies dont c'est l'année historique :
        /// pour chacune qui exploite un brevet valide du joueur, ils lui versent la redevance.
        /// </summary>
        private void CollectRoyalties(int year)
        {
            if (owned.Count == 0) return;
            float total = 0f;
            var techs = new List<string>();
            foreach (TechnologyData t in GameDatabase.Technologies)
            {
                if (t.historicalFirstYear != year) continue;
                foreach (PatentData p in GetLineage(t))
                {
                    OwnedPatent o = GetOwned(p.id);
                    if (o == null || year >= o.expiryYear) continue;
                    float amount = t.CalculateTotalResearchCost() * CalculationSystem.Inflation(year)
                                 * GameConstants.PATENT_ROYALTY_RATE * GameConstants.ROYALTY_COMPETITOR_USERS;
                    amount = Mathf.Round(amount / 100f) * 100f;
                    if (amount <= 0f) continue;
                    o.royaltiesEarned += amount;
                    total += amount;
                    if (!techs.Contains(t.technologyName)) techs.Add(t.technologyName);
                }
            }
            if (total <= 0f) return;
            royaltiesEarned += total;
            GameManager.Finance?.AddMoney(total, $"Redevances de brevets ({string.Join(", ", techs)})");
            OnRoyaltiesReceived?.Invoke(total, techs);
        }

        // ===================================================================
        // SÉRIALISATION
        // ===================================================================

        public PatentSaveData GetSaveData() => new PatentSaveData
        {
            owned = new List<OwnedPatent>(owned),
            fundingId = fundingId,
            fundingMonthsDone = fundingMonthsDone,
            fundingMonthsTotal = fundingMonthsTotal,
            royaltiesEarned = royaltiesEarned,
            royaltiesPaid = royaltiesPaid
        };

        public void LoadFromSaveData(PatentSaveData data)
        {
            owned = new List<OwnedPatent>(data.owned);
            fundingId = data.fundingId;
            fundingMonthsDone = data.fundingMonthsDone;
            fundingMonthsTotal = data.fundingMonthsTotal;
            royaltiesEarned = data.royaltiesEarned;
            royaltiesPaid = data.royaltiesPaid;
        }

#if UNITY_EDITOR
        [ContextMenu("Terminer la découverte en cours")]
        private void DebugFinishFunding()
        {
            if (!IsFunding || GameManager.Time == null) return;
            fundingMonthsDone = fundingMonthsTotal - 1;
            UpdateFunding(GameManager.Time.CurrentYear);
        }
#endif
    }

    /// <summary>Brevet déposé par le joueur</summary>
    [Serializable]
    public class OwnedPatent
    {
        public string patentId;
        public int grantedYear;
        public int expiryYear;
        public float royaltiesEarned;
    }

    /// <summary>Données de sauvegarde du PatentManager</summary>
    [Serializable]
    public class PatentSaveData
    {
        public List<OwnedPatent> owned = new List<OwnedPatent>();
        public string fundingId;
        public int fundingMonthsDone;
        public int fundingMonthsTotal;
        public float royaltiesEarned;
        public float royaltiesPaid;
    }
}
