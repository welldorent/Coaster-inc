using System;
using System.Collections.Generic;
using UnityEngine;

namespace CoasterInc.Data
{
    /// <summary>
    /// Base de données du jeu (types de coasters et technologies).
    /// Les données sont écrites en JSON dans Assets/_Project/Resources/Data/
    /// et converties au premier accès en ScriptableObjects (CoasterData, TechnologyData)
    /// créés en mémoire. Les références entre données (prérequis, technologies
    /// requises…) sont résolues par identifiant.
    /// </summary>
    public static class GameDatabase
    {
        // ===================================================================
        // CHEMINS (relatifs à un dossier Resources)
        // ===================================================================

        private const string TECHNOLOGIES_PATH = "Data/technologies";
        private const string COASTERS_PATH     = "Data/coasters";
        private const string PATENTS_PATH      = "Data/patents";
        private const string COMPETITORS_PATH  = "Data/competitors";

        // ===================================================================
        // ÉTAT
        // ===================================================================

        private static bool isLoaded;
        private static readonly List<TechnologyData> technologies = new List<TechnologyData>();
        private static readonly List<CoasterData>    coasters     = new List<CoasterData>();
        private static readonly List<PatentData>     patents      = new List<PatentData>();
        private static readonly Dictionary<string, PatentData> patentById = new Dictionary<string, PatentData>();
        private static readonly List<CompetitorData> competitors = new List<CompetitorData>();
        private static readonly Dictionary<string, TechnologyData> techById    = new Dictionary<string, TechnologyData>();
        private static readonly Dictionary<string, CoasterData>    coasterById = new Dictionary<string, CoasterData>();

        /// <summary>Toutes les technologies, dans l'ordre du fichier JSON</summary>
        public static IReadOnlyList<TechnologyData> Technologies { get { EnsureLoaded(); return technologies; } }

        /// <summary>Tous les types de coasters, dans l'ordre du fichier JSON</summary>
        public static IReadOnlyList<CoasterData> Coasters { get { EnsureLoaded(); return coasters; } }

        /// <summary>Tous les brevets (découvertes généralistes), dans l'ordre du JSON</summary>
        public static IReadOnlyList<PatentData> Patents { get { EnsureLoaded(); return patents; } }

        /// <summary>Entreprises concurrentes (fictives), dans l'ordre du JSON</summary>
        public static IReadOnlyList<CompetitorData> Competitors { get { EnsureLoaded(); return competitors; } }

        public static PatentData GetPatent(string id)
        {
            EnsureLoaded();
            return !string.IsNullOrEmpty(id) && patentById.TryGetValue(id, out var p) ? p : null;
        }

        // ===================================================================
        // ACCÈS
        // ===================================================================

        /// <summary>Retourne une technologie par identifiant (null si inconnue)</summary>
        public static TechnologyData GetTechnology(string id)
        {
            EnsureLoaded();
            return id != null && techById.TryGetValue(id, out var t) ? t : null;
        }

        /// <summary>Retourne un type de coaster par identifiant (null si inconnu)</summary>
        public static CoasterData GetCoaster(string id)
        {
            EnsureLoaded();
            return id != null && coasterById.TryGetValue(id, out var c) ? c : null;
        }

        /// <summary>Types d'attractions d'une famille (coaster, flat, tower, water, dark, transport)</summary>
        public static List<CoasterData> GetRidesOfFamily(string family)
        {
            EnsureLoaded();
            return coasters.FindAll(c => c.family == family);
        }

        /// <summary>Retourne le premier type de coaster correspondant à une catégorie</summary>
        public static CoasterData GetCoaster(CoasterType type)
        {
            EnsureLoaded();
            return coasters.Find(c => c.coasterType == type);
        }

        /// <summary>Force le rechargement (utile après modification des JSON en jeu)</summary>
        public static void Reload()
        {
            isLoaded = false;
            EnsureLoaded();
        }

        // ===================================================================
        // CHARGEMENT
        // ===================================================================

        private static void EnsureLoaded()
        {
            if (isLoaded) return;
            isLoaded = true;

            technologies.Clear(); coasters.Clear();
            techById.Clear();     coasterById.Clear();
            patents.Clear();      patentById.Clear();
            competitors.Clear();

            var techJson    = LoadJson<TechnologyJsonList>(TECHNOLOGIES_PATH);
            var coasterJson = LoadJson<CoasterJsonList>(COASTERS_PATH);
            var patentJson  = LoadJson<PatentJsonList>(PATENTS_PATH);
            var competitorJson = LoadJson<CompetitorJsonList>(COMPETITORS_PATH);
            if (competitorJson?.items != null)
                foreach (var j in competitorJson.items) competitors.Add(CreateCompetitor(j));

            // 1er passage : création des objets
            if (patentJson?.items != null)
                foreach (var j in patentJson.items)
                {
                    var p = CreatePatent(j);
                    if (patentById.ContainsKey(p.id)) { Debug.LogError($"[GameDatabase] Brevet en double : {p.id}"); continue; }
                    patents.Add(p);
                    patentById[p.id] = p;
                }

            if (techJson?.items != null)
                foreach (var j in techJson.items)
                {
                    var t = CreateTechnology(j);
                    if (techById.ContainsKey(t.id)) { Debug.LogError($"[GameDatabase] Technologie en double : {t.id}"); continue; }
                    technologies.Add(t);
                    techById[t.id] = t;
                }

            if (coasterJson?.items != null)
                foreach (var j in coasterJson.items)
                {
                    var c = CreateCoaster(j);
                    if (coasterById.ContainsKey(c.id)) { Debug.LogError($"[GameDatabase] Coaster en double : {c.id}"); continue; }
                    coasters.Add(c);
                    coasterById[c.id] = c;
                }

            // 2e passage : résolution des références par identifiant
            if (techJson?.items != null)
                foreach (var j in techJson.items)
                {
                    techById[j.id].prerequisites = ResolveTechs(j.prerequisites, $"prérequis de {j.id}");
                    techById[j.id].requiredPatents = ResolvePatents(j.requiredPatents, $"brevets requis par {j.id}");
                }

            if (coasterJson?.items != null)
                foreach (var j in coasterJson.items)
                {
                    var c = coasterById[j.id];
                    c.requiredTechnologies     = ResolveTechs(j.requiredTechnologies, $"requises par {j.id}");
                    c.recommendedTechnologies  = ResolveTechs(j.recommendedTechnologies, $"recommandées pour {j.id}");
                    c.incompatibleTechnologies = ResolveTechs(j.incompatibleTechnologies, $"incompatibles avec {j.id}");
                    c.requiredPatents          = ResolvePatents(j.requiredPatents, $"brevets requis par {j.id}");
                }

            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[GameDatabase] Chargé : {coasters.Count} types de coasters, {technologies.Count} technologies");
        }

        private static T LoadJson<T>(string path) where T : class
        {
            TextAsset asset = Resources.Load<TextAsset>(path);
            if (asset == null)
            {
                Debug.LogError($"[GameDatabase] Fichier introuvable : Resources/{path}.json");
                return null;
            }

            try { return JsonUtility.FromJson<T>(asset.text); }
            catch (Exception e)
            {
                Debug.LogError($"[GameDatabase] JSON invalide dans {path} : {e.Message}");
                return null;
            }
        }

        private static List<TechnologyData> ResolveTechs(string[] ids, string context)
        {
            var list = new List<TechnologyData>();
            if (ids == null) return list;

            foreach (string id in ids)
            {
                if (techById.TryGetValue(id, out var t)) list.Add(t);
                else Debug.LogError($"[GameDatabase] Technologie inconnue « {id} » ({context})");
            }
            return list;
        }

        private static List<PatentData> ResolvePatents(string[] ids, string context)
        {
            var list = new List<PatentData>();
            if (ids == null) return list;
            foreach (string id in ids)
            {
                if (patentById.TryGetValue(id, out var p)) list.Add(p);
                else Debug.LogError($"[GameDatabase] Brevet inconnu « {id} » ({context})");
            }
            return list;
        }

        private static CompetitorData CreateCompetitor(CompetitorJson j)
        {
            var c = ScriptableObject.CreateInstance<CompetitorData>();
            c.name = j.id;
            c.id = j.id;
            c.companyName = j.name;
            c.country = j.country;
            c.foundedYear = j.foundedYear;
            c.initialValue = j.initialValue;
            c.growth = j.growth;
            c.volatility = j.volatility;
            c.coastersPerYear = j.coastersPerYear;
            return c;
        }

        private static PatentData CreatePatent(PatentJson j)
        {
            var p = ScriptableObject.CreateInstance<PatentData>();
            p.name = j.id;
            p.id = j.id;
            p.patentName = j.name;
            p.description = j.description;
            p.field = ParseEnum(j.field, PatentField.Materials, $"brevet {j.id}");
            p.availableFromYear = j.availableFromYear;
            p.historicalYear = j.historicalYear;
            p.historicalNote = j.historicalNote;
            p.researchCost = j.researchCost;
            p.researchMonths = Mathf.Max(1, j.researchMonths);
            return p;
        }

        private static TEnum ParseEnum<TEnum>(string value, TEnum fallback, string context) where TEnum : struct
        {
            if (!string.IsNullOrEmpty(value) && Enum.TryParse(value, out TEnum result)) return result;
            Debug.LogError($"[GameDatabase] Valeur « {value} » invalide pour {typeof(TEnum).Name} ({context})");
            return fallback;
        }

        // ===================================================================
        // CONVERSION JSON → SCRIPTABLEOBJECT
        // ===================================================================

        private static TechnologyData CreateTechnology(TechnologyJson j)
        {
            var t = ScriptableObject.CreateInstance<TechnologyData>();
            t.name = $"Tech_{j.id}";
            t.id = j.id;
            t.technologyName = j.name;
            t.description = j.description;
            t.category   = ParseEnum(j.category, TechnologyCategory.Track, j.id);
            t.difficulty = ParseEnum(j.difficulty, TechnologyDifficulty.Basic, j.id);
            t.isOptional = j.isOptional;
            t.unlockedAtStart = j.unlockedAtStart;

            t.availableFromYear = j.availableFromYear;
            t.minimumReputation = j.minimumReputation;

            t.researchCost = j.researchCost;
            t.researchTimeDays = Mathf.Max(1, j.researchTimeDays);
            t.implementationCost = j.implementationCost;
            t.implementationTimeDays = j.implementationTimeDays;

            t.speedBonus = j.speedBonus;
            t.capacityBonus = j.capacityBonus;
            t.maintenanceReduction = j.maintenanceReduction;
            t.pleasureBonus = j.pleasureBonus;
            t.innovationBonus = j.innovationBonus;
            t.productionTimeReduction = j.productionTimeReduction;
            t.inversionsBonus = j.inversionsBonus;
            t.heightShare = j.heightShare;
            t.lengthShare = j.lengthShare;
            t.launchSpeed = j.launchSpeed;

            t.compatibleCoasterTypes = new List<CoasterType>();
            if (j.compatibleCoasterTypes != null)
                foreach (string s in j.compatibleCoasterTypes)
                    t.compatibleCoasterTypes.Add(ParseEnum(s, CoasterType.Steel, j.id));

            t.historicalFirstYear = j.historicalFirstYear;
            t.historicalFirstCoaster = j.historicalFirstCoaster;
            t.historicalNote = j.historicalNote;
            return t;
        }

        private static CoasterData CreateCoaster(CoasterJson j)
        {
            var c = ScriptableObject.CreateInstance<CoasterData>();
            c.name = $"Coaster_{j.id}";
            c.id = j.id;
            c.coasterName = j.name;
            c.description = j.description;
            c.coasterType = ParseEnum(j.coasterType, CoasterType.Wooden, j.id);
            c.yearInvented = j.yearInvented;

            c.maxSpeed = j.maxSpeed;
            c.minTrackLength = j.minTrackLength;
            c.maxTrackLength = j.maxTrackLength;
            c.limitTrackLength = Mathf.Max(j.maxTrackLength, j.limitTrackLength);
            c.minHeight = j.minHeight;
            c.maxHeight = j.maxHeight;
            c.limitHeight = Mathf.Max(j.maxHeight, j.limitHeight);
            c.launchTechId = j.launchTechnology ?? "";
            c.minInversions = 0;
            c.maxInversions = j.maxInversions;

            c.baseProductionCost = j.baseProductionCost;
            c.costPerMeter = j.costPerMeter;
            c.costPerInversion = j.costPerInversion;
            c.baseBuildMonths = Mathf.Max(1f, j.baseBuildMonths);
            c.idealSensationShare = Mathf.Clamp01(j.idealSensationShare);
            c.maintenanceRate = j.maintenanceRate;
            c.baseInnovation = j.baseInnovation;
            c.numberOfTrains = Mathf.Max(1, j.numberOfTrains);
            c.maxCapacityPerTrain = Mathf.Max(1, j.maxCapacityPerTrain);
            c.minCapacityPerTrain = Mathf.Min(c.minCapacityPerTrain, c.maxCapacityPerTrain);

            c.thrillLevel = j.thrillLevel;
            c.excitementLevel = j.excitementLevel;
            c.fearLevel = j.fearLevel;

            // Type d'attraction (D55)
            c.family = string.IsNullOrEmpty(j.family) ? "coaster" : j.family;
            c.sizeLabel = string.IsNullOrEmpty(j.sizeLabel) ? "Longueur" : j.sizeLabel;
            c.trackBased = j.trackBased || c.family == "coaster";
            c.designMonthsMin = Mathf.Max(1, j.designMonthsMin > 0 ? j.designMonthsMin : Mathf.RoundToInt(j.baseBuildMonths));
            c.designMonthsMax = Mathf.Max(c.designMonthsMin, j.designMonthsMax);
            c.siteBuildMonths = Mathf.Max(1, j.buildMonths);
            c.unlockedAtStart = j.unlockedAtStart;
            c.researchCost = j.researchCost;
            c.researchMonths = Mathf.Max(1, j.researchMonths);
            if (j.rideDuration > 0f) c.rideDuration = j.rideDuration;
            if (j.axisWeights != null && j.axisWeights.Length == 3) c.axisWeights = j.axisWeights;
            return c;
        }

        // ===================================================================
        // STRUCTURES JSON (JsonUtility ne lit que des champs publics)
        // ===================================================================
#pragma warning disable 0649 // champs remplis par JsonUtility

        [Serializable] private class TechnologyJsonList { public TechnologyJson[] items; }
        [Serializable] private class CoasterJsonList    { public CoasterJson[] items; }
        [Serializable] private class PatentJsonList     { public PatentJson[] items; }
        [Serializable] private class CompetitorJsonList { public CompetitorJson[] items; }

        [Serializable]
        private class CompetitorJson
        {
            public string id, name, country;
            public int foundedYear;
            public float initialValue, growth, volatility, coastersPerYear;
        }

        [Serializable]
        private class PatentJson
        {
            public string id, name, description, field, historicalNote;
            public int availableFromYear, historicalYear, researchMonths;
            public float researchCost;
        }

        [Serializable]
        private class TechnologyJson
        {
            public string id, name, description, category, difficulty;
            public bool isOptional, unlockedAtStart;
            public int availableFromYear, historicalFirstYear;
            public string historicalFirstCoaster, historicalNote;
            public string[] prerequisites;
            public string[] requiredPatents;
            public float minimumReputation;
            public float researchCost;
            public int researchTimeDays;
            public float implementationCost;
            public int implementationTimeDays;
            public float speedBonus, capacityBonus, maintenanceReduction, pleasureBonus, innovationBonus, productionTimeReduction;
            public int inversionsBonus;
            public float heightShare, lengthShare;      // progrès des dimensions (D63)
            public float launchSpeed;                   // système de lancement (D64)
            public string[] compatibleCoasterTypes;
        }

        [Serializable]
        private class CoasterJson
        {
            public string id, name, description, coasterType;
            public int yearInvented;
            public string[] requiredTechnologies, recommendedTechnologies, incompatibleTechnologies;
            public float maxSpeed, minTrackLength, maxTrackLength;
            public float limitTrackLength, minHeight, maxHeight, limitHeight;   // D63
            public string launchTechnology;                                     // D64
            public int maxInversions;
            public float baseProductionCost, costPerMeter, costPerInversion, baseBuildMonths, idealSensationShare;
            public float maintenanceRate, baseInnovation;
            public int numberOfTrains, maxCapacityPerTrain;
            public int thrillLevel, excitementLevel, fearLevel;
            // Type d'attraction (D55)
            public string family, sizeLabel;
            public bool trackBased, unlockedAtStart;
            public int designMonthsMin, designMonthsMax, buildMonths, researchMonths;
            public float researchCost, rideDuration;
            public float[] axisWeights;
            public string[] requiredPatents;
        }
#pragma warning restore 0649
    }
}
