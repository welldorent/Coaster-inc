using System;
using System.Collections.Generic;
using UnityEngine;
using CoasterInc.Core;
using CoasterInc.Data;
using CoasterInc.Data.History;

namespace CoasterInc.Systems
{
    /// <summary>
    /// Concurrence du mode Histoire, fondée sur la base historique (Resources/Data/History) :
    /// - les entreprises réelles entrent dans la course, changent de nom, fusionnent ou disparaissent
    ///   aux dates de la réalité (activeFrom / activeTo / names / events de companies.json) ;
    /// - leur valeur suit leur chiffre d'affaires réel (ou estimé), converti en monnaie du jeu, avec des aléas ;
    /// - les vraies montagnes russes de la base sont inaugurées à leur date réelle, sous le nom d'époque
    ///   de leur constructeur ; quelques coasters fictifs complètent l'activité des constructeurs ;
    /// - les brevets historiques que le joueur n'a pas déposés à temps vont à un constructeur actif.
    /// Le classement ne montre que les concurrents du rôle du joueur (bureau d'études ou exploitant).
    /// </summary>
    public class CompetitorManager : MonoBehaviour
    {
        // Paramètres propres aux coasters fictifs
        private const float MIN_SPEED_SHARE = 0.65f;     // vitesse = part de la vitesse max du type
        private const int YEARS_PER_EXTRA_INVERSION = 5; // inversions possibles qui s'ajoutent avec les années
        private const string ROLLER_COASTER_TYPE = "roller_coaster";
        private const string DEFAULT_ENGRAVING = "wooden";

        private static readonly string[] COASTER_NAMES =
        {
            "Le Tonnerre", "La Comète", "Cyclone", "Le Grand Huit", "Tornado", "L'Éclair", "Le Dragon", "Vertigo",
            "La Tempête", "Le Serpent", "Thunderbolt", "Le Faucon", "La Foudre", "Le Mistral", "Typhon",
            "Le Condor", "Blizzard", "Le Titan", "Galaxie", "La Bête", "Le Géant", "Volcano",
            "Hurricane", "L'Ouragan", "Le Kraken", "Fusée", "Zénith", "Le Phénix", "Avalanche", "Le Rapace"
        };

        // Événements d'entreprise repris par la Gazette (les autres restent dans la base)
        private static readonly HashSet<string> NEWS_EVENT_TYPES = new HashSet<string>
        {
            "foundation", "acquisition", "bankruptcy", "closure", "exit", "ipo", "merger", "ownership",
            "park_opening", "rename", "sale", "spin_off", "milestone"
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

        [SerializeField] private bool playerIsOperator;   // le joueur exploite au moins une attraction (GDD § 2.0)
        [SerializeField] private List<CompanyState> companies = new List<CompanyState>();
        [SerializeField] private List<IndustryCoaster> coasters = new List<IndustryCoaster>();
        [SerializeField] private List<PatentNews> patentNews = new List<PatentNews>();
        [SerializeField] private List<BusinessNews> businessNews = new List<BusinessNews>();
        [SerializeField] private float[] playerIncomeByMonth = new float[12];   // chiffre d'affaires glissant (12 mois)
        [SerializeField] private float playerValueLastYear;
        [SerializeField] private int nameIndex;

        public IReadOnlyList<IndustryCoaster> Coasters => coasters;
        public IReadOnlyList<PatentNews> PatentNews => patentNews;
        public IReadOnlyList<BusinessNews> BusinessNews => businessNews;

        /// <summary>
        /// Le joueur est toujours bureau d'études ; il devient aussi exploitant dès sa première attraction exploitée
        /// (GDD § 2.0), sans jamais perdre son bureau d'études. Il figure alors dans les deux classements.
        /// </summary>
        public bool PlayerIsOperator
        {
            get => playerIsOperator;
            set => playerIsOperator = playerIsOperator || value;   // on ne cesse pas d'être exploitant
        }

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
            businessNews.Clear();
            playerIncomeByMonth = new float[12];
            nameIndex = UnityEngine.Random.Range(0, COASTER_NAMES.Length);

            int year = Year;
            foreach (Company c in HistoryDatabase.Companies)
            {
                if (!c.IsActive(year)) continue;
                CompanyState s = NewState(c);
                s.noise = RandomGaussian() * GameConstants.COMPETITOR_VALUE_NOISE * 2f;
                s.value = TrendValue(c, year, Month) * Mathf.Exp(s.noise);
                s.valueLastYear = TrendValue(c, year - 1, Month) * Mathf.Exp(s.noise);
            }
            playerValueLastYear = GetPlayerValue();
        }

        public void Reset() => Initialize();

        // ===================================================================
        // REQUÊTES
        // ===================================================================

        /// <summary>
        /// Capitalisation estimée du joueur (détail affiché dans Journal > Mon entreprise) :
        /// trésorerie nette (trésorerie - prêts) + chiffre d'affaires des 12 derniers mois × le même multiple
        /// que les bureaux d'études concurrents + notoriété (réputation) + brevets valides. Jamais négative.
        /// </summary>
        public PlayerValueBreakdown GetPlayerValueBreakdown()
        {
            int year = Year;
            float inflation = CalculationSystem.Inflation(year);
            var b = new PlayerValueBreakdown();

            if (GameManager.Finance != null)
            {
                b.cash = GameManager.Finance.CurrentMoney;
                b.loans = GameManager.Finance.TotalLoans;
            }

            foreach (float m in playerIncomeByMonth) b.revenue12Months += m;
            b.revenuePart = b.revenue12Months * GameConstants.PLAYER_VALUE_REVENUE_MULTIPLE;

            if (GameManager.Reputation != null)
            {
                b.reputation = GameManager.Reputation.CurrentReputation;
                b.reputationPart = b.reputation * GameConstants.PLAYER_VALUE_PER_REPUTATION * inflation;
            }

            if (GameManager.Patents != null)
                foreach (OwnedPatent o in GameManager.Patents.Owned)
                {
                    PatentData p = GameDatabase.GetPatent(o.patentId);
                    if (p == null || o.expiryYear <= year) continue;
                    b.patents++;
                    b.patentsPart += p.researchCost * inflation * GameConstants.PLAYER_VALUE_PATENT_MULTIPLE;
                }

            float raw = b.cash - b.loans + b.revenuePart + b.reputationPart + b.patentsPart;
            b.total = Mathf.Max(0f, Mathf.Round(raw / 100f) * 100f);
            return b;
        }

        /// <summary>Capitalisation estimée du joueur (voir GetPlayerValueBreakdown)</summary>
        public float GetPlayerValue() => GetPlayerValueBreakdown().total;

        /// <summary>Évolution de la valeur du joueur sur un an (en part, 0,1 = +10 %)</summary>
        public float PlayerYearChange => playerValueLastYear > 0f ? GetPlayerValue() / playerValueLastYear - 1f : 0f;

        /// <summary>Classement par valeur décroissante des concurrents actifs d'un rôle (CompanyRoles), joueur compris</summary>
        public List<RankingEntry> GetRanking(string playerName, string role = CompanyRoles.MANUFACTURER)
        {
            int year = Year;
            var list = new List<RankingEntry>();
            foreach (CompanyState s in companies)
            {
                Company c = HistoryDatabase.GetCompany(s.id);
                if (c == null || !s.active || c.role != role) continue;
                list.Add(new RankingEntry
                {
                    id = c.id,
                    name = c.NameAt(year),
                    country = c.country,
                    value = s.value,
                    yearChange = s.valueLastYear > 0f ? s.value / s.valueLastYear - 1f : 0f,
                    coastersBuilt = s.coastersBuilt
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

        /// <summary>Nouvelles d'entreprises des N derniers mois concernant les activités du joueur, de la plus récente à la plus ancienne</summary>
        public List<BusinessNews> GetRecentBusinessNews(int months)
        {
            int now = Year * 12 + Month;
            var list = new List<BusinessNews>();
            for (int i = businessNews.Count - 1; i >= 0; i--)
            {
                BusinessNews n = businessNews[i];
                if (now - (n.year * 12 + n.month) >= months) break;
                if (n.role == CompanyRoles.MANUFACTURER || playerIsOperator) list.Add(n);
            }
            return list;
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
                UpdateActiveCompanies(year);
                foreach (CompanyState s in companies) s.valueLastYear = s.value;
                playerValueLastYear = GetPlayerValue();
                FileHistoricalPatents(year, month);
            }

            PublishCompanyEvents(year, month);
            OpenHistoricalCoasters(year, month);

            foreach (CompanyState s in companies)
            {
                if (!s.active) continue;
                Company c = HistoryDatabase.GetCompany(s.id);
                if (c == null) continue;

                // Écart à la tendance : marche aléatoire rappelée vers 0
                s.noise = s.noise * (1f - GameConstants.COMPETITOR_NOISE_REVERSION) + RandomGaussian() * GameConstants.COMPETITOR_VALUE_NOISE;
                s.value = TrendValue(c, year, month) * Mathf.Exp(s.noise);

                if (c.fictionalCoastersPerYear > 0f && UnityEngine.Random.value < c.fictionalCoastersPerYear / 12f)
                    BuildFictionalCoaster(s, c, year, month);
            }

            // Fenêtre glissante de 12 mois : la case du mois suivant (vieille d'un an) repart de zéro.
            // (Remise à zéro en fin de tick : les revenus de ce mois, déjà encaissés pendant le tick, sont conservés.)
            playerIncomeByMonth[month % 12] = 0f;
        }

        /// <summary>Entrées et sorties de la course (créations, faillites, fusions, rachats)</summary>
        private void UpdateActiveCompanies(int year)
        {
            foreach (Company c in HistoryDatabase.Companies)
            {
                CompanyState s = companies.Find(x => x.id == c.id);
                bool active = c.IsActive(year);

                if (active && (s == null || !s.active))
                {
                    if (s == null) s = NewState(c);
                    s.active = true;
                    s.value = s.valueLastYear = TrendValue(c, year, 1) * Mathf.Exp(s.noise);
                    if (!HasNewsEvent(c, year))
                        AddBusinessNews(c, year, 1, EntryText(c));
                }
                else if (!active && s != null && s.active)
                {
                    s.active = false;
                    if (!HasNewsEvent(c, year) && !HasNewsEvent(c, year - 1))
                        AddBusinessNews(c, year, 1, ExitText(c));
                }
            }
        }

        private void PublishCompanyEvents(int year, int month)
        {
            foreach (Company c in HistoryDatabase.Companies)
            {
                if (c.events == null) continue;
                foreach (CompanyEvent e in c.events)
                {
                    if (e.year != year || !NEWS_EVENT_TYPES.Contains(e.type)) continue;
                    int m = e.month >= 1 && e.month <= 12 ? e.month : 1;   // mois inconnu : annoncé en janvier
                    if (m == month) AddBusinessNews(c, year, month, e.text);
                }
            }
        }

        /// <summary>Les montagnes russes réelles de la base sont inaugurées à leur date historique</summary>
        private void OpenHistoricalCoasters(int year, int month)
        {
            foreach (Attraction a in HistoryDatabase.Attractions)
            {
                if (a.typeId != ROLLER_COASTER_TYPE || a.OpenedYear != year) continue;
                int m = a.OpenedMonth > 0 ? a.OpenedMonth : GameConstants.HISTORY_DEFAULT_OPENING_MONTH;
                if (m != month) continue;

                Park park = HistoryDatabase.GetPark(a.parkId);
                AttractionSubtype sub = HistoryDatabase.GetSubtype(a.typeId, a.subtypeId);
                float cost = HistoryDatabase.Economics.AttractionGameCost(a, HistoryDatabase.GetAttractionType(a.typeId), out bool estimated);

                CreditCoaster(a.manufacturerId);
                if (park != null) CreditCoaster(OperatorAt(park, year));

                AddCoaster(new IndustryCoaster
                {
                    name = a.name,
                    companyName = HistoryDatabase.ManufacturerName(a, year),
                    country = park != null ? park.country : "",
                    parkName = park != null ? park.name : "",
                    isReal = true,
                    costEstimated = estimated,
                    coasterId = sub != null && !string.IsNullOrEmpty(sub.gameCoasterId) ? sub.gameCoasterId : DEFAULT_ENGRAVING,
                    year = year, month = month,
                    cost = Mathf.Round(cost / 100f) * 100f,
                    maxSpeed = Mathf.Max(0f, a.speedKmh),
                    trackLength = Mathf.Max(0f, a.lengthM),
                    inversions = Mathf.Max(0, a.inversions),
                    publicScore = -1f
                });
            }
        }

        /// <summary>Les brevets dont c'est l'année historique, non déposés par le joueur, vont à un constructeur actif</summary>
        private void FileHistoricalPatents(int year, int month)
        {
            if (GameManager.Patents == null) return;
            foreach (PatentData p in GameDatabase.Patents)
            {
                if (p.historicalYear != year || GameManager.Patents.OwnsPatent(p.id)) continue;
                CompanyState holder = PickByValue(CompanyRoles.MANUFACTURER);
                if (holder == null) return;
                Company c = HistoryDatabase.GetCompany(holder.id);
                AddPatentNews(new PatentNews { patentId = p.id, companyName = c != null ? c.NameAt(year) : holder.id, year = year, month = month });
            }
        }

        private void BuildFictionalCoaster(CompanyState s, Company c, int year, int month)
        {
            // Types que l'industrie sait construire cette année-là
            var types = new List<CoasterData>();
            foreach (CoasterData t in GameDatabase.Coasters)
            {
                if (!t.IsCoaster || t.yearInvented > year) continue;
                bool ok = true;
                foreach (TechnologyData req in t.requiredTechnologies)
                    if (req.historicalFirstYear > year) { ok = false; break; }
                if (ok) types.Add(t);
            }
            if (types.Count == 0) return;

            CoasterData type = types[UnityEngine.Random.Range(0, types.Count)];
            CalculationSystem.SizeCaps(type, t => t.unlockedAtStart || t.historicalFirstYear <= year, out float eraLength, out _);
            float length = Mathf.Round(UnityEngine.Random.Range(type.minTrackLength, eraLength) / 10f) * 10f;
            float speed = Mathf.Round(type.maxSpeed * UnityEngine.Random.Range(MIN_SPEED_SHARE, 1f));
            int inversions = 0;
            int firstInversionYear = FirstInversionYear();
            if (type.maxInversions > 0 && year >= firstInversionYear)
            {
                int eraMax = 1 + (year - firstInversionYear) / YEARS_PER_EXTRA_INVERSION;
                inversions = UnityEngine.Random.Range(0, Mathf.Min(type.maxInversions, eraMax) + 1);
            }
            float cost = (type.baseProductionCost + type.costPerMeter * length + type.costPerInversion * inversions)
                       * type.costMultiplier * CalculationSystem.Inflation(year);

            s.coastersBuilt++;
            AddCoaster(new IndustryCoaster
            {
                name = NextName(), companyName = c.NameAt(year), country = c.country,
                coasterId = type.id, year = year, month = month,
                cost = Mathf.Round(cost / 100f) * 100f, maxSpeed = speed, trackLength = length, inversions = inversions, publicScore = -1f
            });
        }

        // ===================================================================
        // UTILITAIRES
        // ===================================================================

        private CompanyState NewState(Company c)
        {
            var s = new CompanyState { id = c.id, active = true };
            companies.Add(s);
            return s;
        }

        /// <summary>Valeur de tendance (sans aléas) au mois donné</summary>
        private static float TrendValue(Company c, int year, int month) =>
            HistoryDatabase.Economics.CompanyGameValue(c, year + (month - 1) / 12f);

        private void CreditCoaster(string companyId)
        {
            if (string.IsNullOrEmpty(companyId)) return;
            CompanyState s = companies.Find(x => x.id == companyId);
            if (s != null) s.coastersBuilt++;
        }

        /// <summary>Exploitant d'un parc à une année (identifiant dans la base, "" sinon)</summary>
        private static string OperatorAt(Park park, int year)
        {
            foreach (OperatorPeriod o in park.operators)
                if (year >= o.from && (o.to == 0 || year <= o.to)) return o.companyId;
            return "";
        }

        private static bool HasNewsEvent(Company c, int year)
        {
            if (c.events == null) return false;
            foreach (CompanyEvent e in c.events)
                if (e.year == year && NEWS_EVENT_TYPES.Contains(e.type)) return true;
            return false;
        }

        private static string EntryText(Company c)
        {
            string where = !string.IsNullOrEmpty(c.hq) ? c.hq : c.country;
            return string.IsNullOrEmpty(where) ? "entre dans la course." : $"entre dans la course ({where}).";
        }

        private static string ExitText(Company c)
        {
            Company successor = HistoryDatabase.GetCompany(c.successorId);
            string to = successor != null ? successor.NameAt(c.activeTo + 1) : "";
            switch (c.endType)
            {
                case "bankruptcy": return to != "" ? $"fait faillite ; ses activités sont reprises par {to}." : "fait faillite.";
                case "merger": return to != "" ? $"fusionne avec {to}." : "fusionne avec un concurrent.";
                case "acquisition": return to != "" ? $"est rachetée par {to}." : "est rachetée.";
                default: return "se retire du marché.";
            }
        }

        /// <summary>Tirage d'une entreprise active du rôle donné, pondéré par sa valeur (null si aucune)</summary>
        private CompanyState PickByValue(string role)
        {
            var pool = companies.FindAll(s => s.active && HistoryDatabase.GetCompany(s.id) is Company c && c.role == role);
            if (pool.Count == 0) return null;
            float total = 0f;
            foreach (CompanyState s in pool) total += Mathf.Max(1f, s.value);
            float r = UnityEngine.Random.value * total;
            foreach (CompanyState s in pool)
            {
                r -= Mathf.Max(1f, s.value);
                if (r <= 0f) return s;
            }
            return pool[pool.Count - 1];
        }

        /// <summary>Première année historique d'une technologie qui permet des inversions</summary>
        private static int FirstInversionYear()
        {
            int first = int.MaxValue;
            foreach (TechnologyData t in GameDatabase.Technologies)
                if (t.inversionsBonus > 0) first = Mathf.Min(first, t.historicalFirstYear);
            return first;
        }

        private string NextName()
        {
            string name = COASTER_NAMES[nameIndex % COASTER_NAMES.Length];
            nameIndex += 7;     // premier avec la taille de la liste : parcours sans répétition rapprochée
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

        private void AddBusinessNews(Company c, int year, int month, string text)
        {
            businessNews.Add(new BusinessNews { companyId = c.id, companyName = c.NameAt(year), role = c.role, year = year, month = month, text = text });
            if (businessNews.Count > GameConstants.NEWS_HISTORY_SIZE) businessNews.RemoveAt(0);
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
            playerIsOperator = playerIsOperator,
            companies = new List<CompanyState>(companies),
            coasters = new List<IndustryCoaster>(coasters),
            patentNews = new List<PatentNews>(patentNews),
            businessNews = new List<BusinessNews>(businessNews),
            playerIncomeByMonth = (float[])playerIncomeByMonth.Clone(),
            playerValueLastYear = playerValueLastYear,
            nameIndex = nameIndex
        };

        public void LoadFromSaveData(CompetitorSaveData data)
        {
            playerIsOperator = data.playerIsOperator;
            companies = new List<CompanyState>(data.companies);
            coasters = new List<IndustryCoaster>(data.coasters);
            patentNews = new List<PatentNews>(data.patentNews);
            businessNews = data.businessNews != null ? new List<BusinessNews>(data.businessNews) : new List<BusinessNews>();
            playerIncomeByMonth = data.playerIncomeByMonth != null && data.playerIncomeByMonth.Length == 12 ? data.playerIncomeByMonth : new float[12];
            playerValueLastYear = data.playerValueLastYear;
            nameIndex = data.nameIndex;
        }
    }

    /// <summary>État d'une entreprise réelle dans la partie</summary>
    [Serializable]
    public class CompanyState
    {
        public string id;
        public bool active;         // dans la course cette année
        public float value;
        public float valueLastYear;
        public float noise;         // écart (logarithmique) à la valeur de tendance
        public int coastersBuilt;
    }

    /// <summary>Coaster inauguré dans l'industrie (joueur, attraction réelle ou coaster fictif d'un concurrent)</summary>
    [Serializable]
    public class IndustryCoaster
    {
        public string name;
        public string companyName;
        public string country;
        public string parkName;     // attractions réelles
        public bool isPlayer;
        public bool isReal;         // attraction réelle de la base historique
        public bool costEstimated;  // coût réel inconnu : estimé d'après les caractéristiques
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

    /// <summary>Vie des affaires : création, rachat, fusion, faillite, changement de nom...</summary>
    [Serializable]
    public class BusinessNews
    {
        public string companyId;
        public string companyName;  // nom à la date de l'événement
        public string role;
        public int year, month;
        public string text;
    }

    /// <summary>Détail de la capitalisation estimée du joueur</summary>
    public class PlayerValueBreakdown
    {
        public float cash;
        public float loans;
        public float revenue12Months;
        public float revenuePart;
        public float reputation;
        public float reputationPart;
        public int patents;
        public float patentsPart;
        public float total;
    }

    /// <summary>Ligne du classement</summary>
    public class RankingEntry
    {
        public string id;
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
        public bool playerIsOperator;
        public List<CompanyState> companies = new List<CompanyState>();
        public List<IndustryCoaster> coasters = new List<IndustryCoaster>();
        public List<PatentNews> patentNews = new List<PatentNews>();
        public List<BusinessNews> businessNews = new List<BusinessNews>();
        public float[] playerIncomeByMonth = new float[12];
        public float playerValueLastYear;
        public int nameIndex;
    }
}
