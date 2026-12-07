using System;
using System.Collections.Generic;
using UnityEngine;
using CoasterInc.Core;
using CoasterInc.Data;

namespace CoasterInc.Systems
{
    /// <summary>
    /// Concurrence simplifiée, pour la Gazette et le classement :
    /// - chaque entreprise (CompetitorData) entre sur le marché à son année de création, puis sa
    ///   valeur évolue chaque mois (croissance + inflation + aléas) ;
    /// - elle inaugure des coasters de l'époque (types dont les technologies existent historiquement) ;
    /// - les brevets que le joueur n'a pas déposés à temps sont attribués à une entreprise à leur date historique ;
    /// - la valeur du joueur (capitalisation estimée) est comparée aux leurs.
    /// Prépare un futur système de bourse.
    /// </summary>
    public class CompetitorManager : MonoBehaviour
    {
        // Paramètres propres aux coasters concurrents
        private const float MIN_SPEED_SHARE = 0.65f;     // vitesse = part de la vitesse max du type
        private const float VALUE_FLOOR_SHARE = 0.3f;    // une entreprise ne descend pas sous 30 % de sa valeur initiale
        private const int YEARS_PER_EXTRA_INVERSION = 5; // inversions possibles qui s'ajoutent avec les années

        private static readonly string[] COASTER_NAMES =
        {
            "Le Tonnerre", "La Comète", "Cyclone", "Le Grand Huit", "Tornado", "L'Éclair", "Le Dragon", "Vertigo",
            "La Tempête", "Le Serpent", "Thunderbolt", "Le Faucon", "Big Dipper", "La Foudre", "Le Mistral", "Typhon",
            "Le Condor", "Blizzard", "Le Titan", "Galaxie", "La Bête", "Le Géant", "Volcano", "Le Python",
            "Hurricane", "L'Ouragan", "Le Kraken", "Fusée", "Zénith", "Le Phénix"
        };

        // ===================================================================
        // SINGLETON
        // ===================================================================

        private static CompetitorManager _instance;
        public static CompetitorManager Instance
        {
            get
            {
                if (_instance == null) _instance = FindAnyObjectByType<CompetitorManager>();
                return _instance;
            }
        }

        // ===================================================================
        // ÉTAT
        // ===================================================================

        [SerializeField] private List<CompanyState> companies = new List<CompanyState>();
        [SerializeField] private List<IndustryCoaster> coasters = new List<IndustryCoaster>();
        [SerializeField] private List<PatentNews> patentNews = new List<PatentNews>();
        [SerializeField] private float[] playerIncomeByMonth = new float[12];   // chiffre d'affaires glissant (12 mois)
        [SerializeField] private float playerValueLastYear;
        [SerializeField] private int nameIndex;

        public IReadOnlyList<IndustryCoaster> Coasters => coasters;
        public IReadOnlyList<PatentNews> PatentNews => patentNews;

        private static int Year => GameManager.Time != null ? GameManager.Time.CurrentYear : GameConstants.STARTING_YEAR;
        private static int Month => GameManager.Time != null ? GameManager.Time.CurrentMonth : 1;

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
            companies.Clear();
            coasters.Clear();
            patentNews.Clear();
            playerIncomeByMonth = new float[12];
            nameIndex = UnityEngine.Random.Range(0, COASTER_NAMES.Length);
            EnterNewCompanies(Year);
            playerValueLastYear = GetPlayerValue();
        }

        public void Reset() => Initialize();

        // ===================================================================
        // REQUÊTES
        // ===================================================================

        /// <summary>
        /// Capitalisation estimée du joueur : trésorerie nette + chiffre d'affaires des 12 derniers mois
        /// × multiple + notoriété (réputation) + brevets valides. Jamais négative.
        /// </summary>
        public float GetPlayerValue()
        {
            int year = Year;
            float inflation = CalculationSystem.Inflation(year);
            float value = 0f;
            if (GameManager.Finance != null) value += GameManager.Finance.NetWorth;

            float revenue = 0f;
            foreach (float m in playerIncomeByMonth) revenue += m;
            value += revenue * GameConstants.PLAYER_VALUE_REVENUE_MULTIPLE;

            if (GameManager.Reputation != null)
                value += GameManager.Reputation.CurrentReputation * GameConstants.PLAYER_VALUE_PER_REPUTATION * inflation;

            if (GameManager.Patents != null)
                foreach (OwnedPatent o in GameManager.Patents.Owned)
                {
                    PatentData p = GameDatabase.GetPatent(o.patentId);
                    if (p != null && o.expiryYear > year)
                        value += p.researchCost * inflation * GameConstants.PLAYER_VALUE_PATENT_MULTIPLE;
                }
            return Mathf.Max(0f, Mathf.Round(value / 100f) * 100f);
        }

        /// <summary>Évolution de la valeur du joueur sur un an (en part, 0,1 = +10 %)</summary>
        public float PlayerYearChange => playerValueLastYear > 0f ? GetPlayerValue() / playerValueLastYear - 1f : 0f;

        /// <summary>Classement par valeur décroissante, joueur compris</summary>
        public List<RankingEntry> GetRanking(string playerName)
        {
            var list = new List<RankingEntry>();
            foreach (CompanyState c in companies)
            {
                CompetitorData d = Data(c.id);
                list.Add(new RankingEntry
                {
                    name = d != null ? d.companyName : c.id,
                    country = d != null ? d.country : "",
                    value = c.value,
                    yearChange = c.valueLastYear > 0f ? c.value / c.valueLastYear - 1f : 0f,
                    coastersBuilt = c.coastersBuilt
                });
            }
            int builtByPlayer = GameManager.Coasters != null ? GameManager.Coasters.BuiltCoasters.Count : 0;
            list.Add(new RankingEntry { name = playerName, country = "Vous", value = GetPlayerValue(), yearChange = PlayerYearChange,
                                        coastersBuilt = builtByPlayer, isPlayer = true });
            list.Sort((a, b) => b.value.CompareTo(a.value));
            return list;
        }

        /// <summary>Entreprise qui détient le brevet historique (null si aucune)</summary>
        public string GetPatentHolder(string patentId)
        {
            PatentNews n = patentNews.Find(x => x.patentId == patentId && !x.isPlayer);
            return n != null ? n.companyName : null;
        }

        /// <summary>Coaster le plus cher inauguré pendant les N derniers mois (null si aucun)</summary>
        public IndustryCoaster GetMostExpensiveRecent(int months)
        {
            int now = Year * 12 + Month;
            IndustryCoaster best = null;
            foreach (IndustryCoaster c in coasters)
            {
                if (now - (c.year * 12 + c.month) >= months) continue;
                if (best == null || c.cost > best.cost) best = c;
            }
            return best;
        }

        // ===================================================================
        // ÉVÉNEMENTS DU JOUEUR (branchés par le GameManager)
        // ===================================================================

        public void RecordPlayerCoaster(CoasterProject p)
        {
            AddCoaster(new IndustryCoaster
            {
                name = p.name,
                companyName = GameManager.Instance != null ? GameManager.Instance.CompanyName : "Vous",
                isPlayer = true,
                coasterId = p.design.coasterId,
                year = Year, month = Month,
                cost = p.totalCost,
                maxSpeed = p.design.maxSpeed,
                trackLength = p.design.trackLength,
                inversions = p.design.inversions,
                publicScore = p.PublicScore
            });
        }

        public void RecordPlayerPatent(PatentData p)
        {
            AddPatentNews(new PatentNews
            {
                patentId = p.id,
                companyName = GameManager.Instance != null ? GameManager.Instance.CompanyName : "Vous",
                isPlayer = true, year = Year, month = Month
            });
        }

        /// <summary>Chiffre d'affaires du joueur (revenus des contrats, redevances...)</summary>
        public void RecordPlayerTransaction(FinanceManager.FinanceTransaction t)
        {
            if (t.type == FinanceManager.TransactionType.Income && t.amount > 0f)
                playerIncomeByMonth[(Month - 1) % 12] += t.amount;
        }

        // ===================================================================
        // TICK MENSUEL (appelé par le GameManager, après les brevets)
        // ===================================================================

        public void OnMonthTick(int year, int month)
        {
            if (month == 1)
            {
                EnterNewCompanies(year);
                foreach (CompanyState c in companies) c.valueLastYear = c.value;
                playerValueLastYear = GetPlayerValue();
                FileHistoricalPatents(year, month);
            }

            float inflationStep = Mathf.Pow(1f + GameConstants.ANNUAL_INFLATION, 1f / 12f);
            foreach (CompanyState c in companies)
            {
                CompetitorData d = Data(c.id);
                if (d == null) continue;
                float noise = RandomGaussian() * d.volatility;
                c.value *= inflationStep * (1f + d.growth / 12f + noise);
                c.value = Mathf.Max(c.value, d.initialValue * CalculationSystem.Inflation(year) * VALUE_FLOOR_SHARE);

                if (UnityEngine.Random.value < d.coastersPerYear / 12f)
                    BuildCompetitorCoaster(c, d, year, month);
            }

            // Fenêtre glissante de 12 mois : la case du mois suivant (vieille d'un an) repart de zéro.
            // (Remise à zéro en fin de tick : les revenus de ce mois, déjà encaissés pendant le tick, sont conservés.)
            playerIncomeByMonth[month % 12] = 0f;
        }

        private void EnterNewCompanies(int year)
        {
            foreach (CompetitorData d in GameDatabase.Competitors)
            {
                if (d.foundedYear > year || companies.Exists(c => c.id == d.id)) continue;
                float value = d.initialValue * CalculationSystem.Inflation(year);
                companies.Add(new CompanyState { id = d.id, value = value, valueLastYear = value });
            }
        }

        /// <summary>Les brevets dont c'est l'année historique, non déposés par le joueur, vont à une entreprise</summary>
        private void FileHistoricalPatents(int year, int month)
        {
            if (companies.Count == 0 || GameManager.Patents == null) return;
            foreach (PatentData p in GameDatabase.Patents)
            {
                if (p.historicalYear != year || GameManager.Patents.OwnsPatent(p.id)) continue;
                CompanyState holder = PickByValue();
                CompetitorData d = Data(holder.id);
                AddPatentNews(new PatentNews { patentId = p.id, companyName = d != null ? d.companyName : holder.id, year = year, month = month });
            }
        }

        private void BuildCompetitorCoaster(CompanyState c, CompetitorData d, int year, int month)
        {
            // Types que l'industrie sait construire cette année-là
            var types = new List<CoasterData>();
            foreach (CoasterData t in GameDatabase.Coasters)
            {
                bool ok = true;
                foreach (TechnologyData req in t.requiredTechnologies)
                    if (req.historicalFirstYear > year) { ok = false; break; }
                if (ok) types.Add(t);
            }
            if (types.Count == 0) return;

            CoasterData type = types[UnityEngine.Random.Range(0, types.Count)];
            float length = Mathf.Round(UnityEngine.Random.Range(type.minTrackLength, type.maxTrackLength) / 10f) * 10f;
            float speed = Mathf.Round(type.maxSpeed * UnityEngine.Random.Range(MIN_SPEED_SHARE, 1f));
            int inversions = 0;
            if (type.maxInversions > 0 && InversionsExist(year))
            {
                int eraMax = 1 + (year - FirstInversionYear()) / YEARS_PER_EXTRA_INVERSION;
                inversions = UnityEngine.Random.Range(0, Mathf.Min(type.maxInversions, eraMax) + 1);
            }
            float cost = (type.baseProductionCost + type.costPerMeter * length + type.costPerInversion * inversions)
                       * type.costMultiplier * CalculationSystem.Inflation(year);
            cost = Mathf.Round(cost / 100f) * 100f;

            c.coastersBuilt++;
            c.value += cost * GameConstants.COMPETITOR_COASTER_PROFIT;
            AddCoaster(new IndustryCoaster
            {
                name = NextName(), companyName = d.companyName, country = d.country,
                coasterId = type.id, year = year, month = month,
                cost = cost, maxSpeed = speed, trackLength = length, inversions = inversions, publicScore = -1f
            });
        }

        private static bool InversionsExist(int year) => year >= FirstInversionYear();

        /// <summary>Première année historique d'une technologie qui permet des inversions</summary>
        private static int FirstInversionYear()
        {
            int first = int.MaxValue;
            foreach (TechnologyData t in GameDatabase.Technologies)
                if (t.inversionsBonus > 0) first = Mathf.Min(first, t.historicalFirstYear);
            return first;
        }

        // ===================================================================
        // UTILITAIRES
        // ===================================================================

        private static CompetitorData Data(string id)
        {
            foreach (CompetitorData d in GameDatabase.Competitors) if (d.id == id) return d;
            return null;
        }

        /// <summary>Tirage d'une entreprise, pondéré par sa valeur</summary>
        private CompanyState PickByValue()
        {
            float total = 0f;
            foreach (CompanyState c in companies) total += c.value;
            float r = UnityEngine.Random.value * total;
            foreach (CompanyState c in companies)
            {
                r -= c.value;
                if (r <= 0f) return c;
            }
            return companies[companies.Count - 1];
        }

        private string NextName()
        {
            string name = COASTER_NAMES[nameIndex % COASTER_NAMES.Length];
            nameIndex += 7;     // pas premier avec la taille de la liste : parcours sans répétition rapprochée
            return name;
        }

        private void AddCoaster(IndustryCoaster c)
        {
            coasters.Add(c);
            if (coasters.Count > GameConstants.NEWS_HISTORY_SIZE) coasters.RemoveAt(0);
        }

        private void AddPatentNews(PatentNews n)
        {
            patentNews.Add(n);
            if (patentNews.Count > GameConstants.NEWS_HISTORY_SIZE) patentNews.RemoveAt(0);
        }

        private static float RandomGaussian()
        {
            float u1 = Mathf.Max(1e-6f, UnityEngine.Random.value), u2 = UnityEngine.Random.value;
            return Mathf.Sqrt(-2f * Mathf.Log(u1)) * Mathf.Cos(2f * Mathf.PI * u2);
        }

        // ===================================================================
        // SÉRIALISATION
        // ===================================================================

        public CompetitorSaveData GetSaveData() => new CompetitorSaveData
        {
            companies = new List<CompanyState>(companies),
            coasters = new List<IndustryCoaster>(coasters),
            patentNews = new List<PatentNews>(patentNews),
            playerIncomeByMonth = (float[])playerIncomeByMonth.Clone(),
            playerValueLastYear = playerValueLastYear,
            nameIndex = nameIndex
        };

        public void LoadFromSaveData(CompetitorSaveData data)
        {
            companies = new List<CompanyState>(data.companies);
            coasters = new List<IndustryCoaster>(data.coasters);
            patentNews = new List<PatentNews>(data.patentNews);
            playerIncomeByMonth = data.playerIncomeByMonth != null && data.playerIncomeByMonth.Length == 12 ? data.playerIncomeByMonth : new float[12];
            playerValueLastYear = data.playerValueLastYear;
            nameIndex = data.nameIndex;
        }
    }

    /// <summary>État d'une entreprise concurrente</summary>
    [Serializable]
    public class CompanyState
    {
        public string id;
        public float value;
        public float valueLastYear;
        public int coastersBuilt;
    }

    /// <summary>Coaster inauguré dans l'industrie (joueur ou concurrent)</summary>
    [Serializable]
    public class IndustryCoaster
    {
        public string name;
        public string companyName;
        public string country;
        public bool isPlayer;
        public string coasterId;
        public int year, month;
        public float cost;
        public float maxSpeed;
        public float trackLength;
        public int inversions;
        public float publicScore;   // note du public sur 10 (-1 si inconnue)
    }

    /// <summary>Dépôt d'un brevet (joueur ou concurrent)</summary>
    [Serializable]
    public class PatentNews
    {
        public string patentId;
        public string companyName;
        public bool isPlayer;
        public int year, month;
    }

    /// <summary>Ligne du classement</summary>
    public class RankingEntry
    {
        public string name;
        public string country;
        public float value;
        public float yearChange;
        public int coastersBuilt;
        public bool isPlayer;
    }

    /// <summary>Données de sauvegarde du CompetitorManager</summary>
    [Serializable]
    public class CompetitorSaveData
    {
        public List<CompanyState> companies = new List<CompanyState>();
        public List<IndustryCoaster> coasters = new List<IndustryCoaster>();
        public List<PatentNews> patentNews = new List<PatentNews>();
        public float[] playerIncomeByMonth = new float[12];
        public float playerValueLastYear;
        public int nameIndex;
    }
}
