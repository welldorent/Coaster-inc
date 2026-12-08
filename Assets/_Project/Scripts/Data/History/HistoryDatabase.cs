using System.Collections.Generic;
using UnityEngine;

namespace CoasterInc.Data.History
{
    /// <summary>
    /// Accès à la base de données historique (entreprises réelles, parcs, attractions, types).
    /// Les fichiers JSON sont dans Assets/_Project/Resources/Data/History/ et se complètent à la main ;
    /// la fenêtre « Coaster Inc > Base de données » de l'éditeur permet de les consulter et de les vérifier.
    /// </summary>
    public static class HistoryDatabase
    {
        private const string FOLDER = "Data/History/";
        private const string TYPES_FILE = "attraction_types";
        private const string COMPANIES_FILE = "companies";
        private const string PARKS_FILE = "parks";
        private const string ATTRACTIONS_FILE = "attractions";
        private const string REFERENCE_FILE = "reference";

        private static HistoryData data;
        private static HistoryEconomics economics;
        private static readonly Dictionary<string, Company> companyById = new Dictionary<string, Company>();
        private static readonly Dictionary<string, Park> parkById = new Dictionary<string, Park>();
        private static readonly Dictionary<string, AttractionType> typeById = new Dictionary<string, AttractionType>();

        public static HistoryData Data { get { EnsureLoaded(); return data; } }
        public static HistoryEconomics Economics { get { EnsureLoaded(); return economics; } }
        public static IReadOnlyList<Company> Companies => Data.companies;
        public static IReadOnlyList<Park> Parks => Data.parks;
        public static IReadOnlyList<Attraction> Attractions => Data.attractions;
        public static IReadOnlyList<AttractionType> Types => Data.types;

        public static Company GetCompany(string id) { EnsureLoaded(); return Find(companyById, id); }
        public static Park GetPark(string id) { EnsureLoaded(); return Find(parkById, id); }
        public static AttractionType GetAttractionType(string id) { EnsureLoaded(); return Find(typeById, id); }

        public static AttractionSubtype GetSubtype(string typeId, string subtypeId)
        {
            AttractionType t = GetAttractionType(typeId);
            return t != null ? t.subtypes.Find(s => s.id == subtypeId) : null;
        }

        /// <summary>Nom du constructeur d'une attraction à une date (nom d'époque si l'entreprise est dans la base)</summary>
        public static string ManufacturerName(Attraction a, int year)
        {
            Company c = GetCompany(a.manufacturerId);
            if (c != null) return c.NameAt(year);
            return string.IsNullOrEmpty(a.manufacturerName) ? "constructeur inconnu" : a.manufacturerName;
        }

        /// <summary>Relit les fichiers (fenêtre de l'éditeur après une modification)</summary>
        public static void Reload()
        {
            data = null;
            EnsureLoaded();
        }

        private static void EnsureLoaded()
        {
            if (data != null) return;
            data = new HistoryData
            {
                types = Load<AttractionTypeList>(TYPES_FILE)?.items ?? new List<AttractionType>(),
                companies = Load<CompanyList>(COMPANIES_FILE)?.items ?? new List<Company>(),
                parks = Load<ParkList>(PARKS_FILE)?.items ?? new List<Park>(),
                attractions = Load<AttractionList>(ATTRACTIONS_FILE)?.items ?? new List<Attraction>(),
                reference = Load<ReferenceData>(REFERENCE_FILE) ?? new ReferenceData()
            };
            economics = new HistoryEconomics(data.reference);

            companyById.Clear(); parkById.Clear(); typeById.Clear();
            foreach (Company c in data.companies) companyById[c.id] = c;
            foreach (Park p in data.parks) parkById[p.id] = p;
            foreach (AttractionType t in data.types) typeById[t.id] = t;

            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[HistoryDatabase] {data.companies.Count} entreprises, {data.parks.Count} parcs, " +
                          $"{data.attractions.Count} attractions, {data.types.Count} types chargés");
        }

        // Classes C# pures (pas des objets Unity) : « ?. » et « ?? » sont sans risque ici
        private static T Load<T>(string file) where T : class
        {
            TextAsset asset = Resources.Load<TextAsset>(FOLDER + file);
            if (asset == null)
            {
                Debug.LogError($"[HistoryDatabase] Fichier introuvable : Resources/{FOLDER}{file}.json");
                return null;
            }
            try { return JsonUtility.FromJson<T>(asset.text); }
            catch (System.Exception e)
            {
                Debug.LogError($"[HistoryDatabase] JSON invalide dans {file}.json : {e.Message}");
                return null;
            }
        }

        private static T Find<T>(Dictionary<string, T> dict, string id) where T : class =>
            !string.IsNullOrEmpty(id) && dict.TryGetValue(id, out T v) ? v : null;
    }
}
