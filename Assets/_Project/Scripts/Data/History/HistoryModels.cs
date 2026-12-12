using System;
using System.Collections.Generic;

namespace CoasterInc.Data.History
{
    // =======================================================================
    // Base de données historique (Resources/Data/History/*.json).
    // Classes C# pures (aucune dépendance à Unity) : chargées par JsonUtility dans le jeu,
    // et vérifiables hors de Unity par HistoryValidator.
    // Convention : nombre inconnu = -1, texte inconnu = "".
    // =======================================================================

    /// <summary>Rôle d'une entreprise : concurrente du joueur selon son mode de jeu</summary>
    public static class CompanyRoles
    {
        public const string MANUFACTURER = "manufacturer";   // bureau d'études / constructeur d'attractions
        public const string OPERATOR = "operator";           // exploitant d'attractions ou de parcs
    }

    [Serializable]
    public class NamePeriod
    {
        public string name = "";
        public int from;
        public int to;          // 0 = toujours en vigueur
        public bool approx;     // dates de changement non documentées (choisies pour le jeu)
    }

    // ------------------------------------------------------------------ Types

    [Serializable]
    public class CostModel
    {
        // Millions de dollars US de 2024 (« base » dans le JSON)
        public float @base;
        public float perLengthM;
        public float perHeightM;
        public float perSpeedKmh;
        public float perInversion;
        public float indoorMultiplier = 1f;
    }

    [Serializable]
    public class AttractionSubtype
    {
        public string id = "";
        public string name = "";
        public string description = "";
        public float costMultiplier = 1f;
        public string gameCoasterId = "";   // type de coaster du jeu (gravure de la Gazette)
    }

    [Serializable]
    public class AttractionType
    {
        public string id = "";
        public string name = "";
        public string description = "";
        public CostModel costModel = new CostModel();
        public List<AttractionSubtype> subtypes = new List<AttractionSubtype>();
    }

    // ------------------------------------------------------------- Entreprises

    [Serializable]
    public class CompanyEvent
    {
        public int year;
        public int month;           // 0 = mois inconnu
        public string type = "";    // foundation, rename, merger, acquisition, bankruptcy, ownership, ipo, exit, closure...
        public string text = "";
        public string relatedId = "";
    }

    [Serializable]
    public class FinancialPoint
    {
        public int year;
        public string metric = "";      // revenue, parks_segment_revenue, employees
        public float value;             // millions (sauf employees)
        public string currency = "";
        public bool approx;             // la source dit « environ »
        public bool estimate;           // estimation du jeu, non sourcée
        public string source = "";
    }

    [Serializable]
    public class Company
    {
        public string id = "";
        public string role = CompanyRoles.MANUFACTURER;
        public string country = "";
        public string hq = "";
        public int foundedYear;
        public string founders = "";
        public int activeFrom;          // concurrente dans le jeu à partir de...
        public int activeTo;            // ... jusqu'à cette année incluse (0 = toujours active)
        public string endType = "";
        public string successorId = "";
        public float fictionalCoastersPerYear;
        public List<NamePeriod> names = new List<NamePeriod>();
        public List<CompanyEvent> events = new List<CompanyEvent>();
        public List<FinancialPoint> financials = new List<FinancialPoint>();
        public string notes = "";
        public List<string> sources = new List<string>();

        /// <summary>Nom en vigueur l'année donnée (le premier ou le dernier connu en dehors des périodes)</summary>
        public string NameAt(int year)
        {
            if (names == null || names.Count == 0) return id;
            foreach (NamePeriod n in names)
                if (year >= n.from && (n.to == 0 || year < n.to)) return n.name;
            return year < names[0].from ? names[0].name : names[names.Count - 1].name;
        }

        public string CurrentName => names != null && names.Count > 0 ? names[names.Count - 1].name : id;

        public bool IsActive(int year) => year >= activeFrom && (activeTo == 0 || year <= activeTo);
    }

    // ------------------------------------------------------------------ Parcs

    [Serializable]
    public class OperatorPeriod
    {
        public string companyId = "";
        public string name = "";        // si l'exploitant n'est pas dans la base
        public int from;
        public int to;                  // 0 = jusqu'à aujourd'hui
    }

    [Serializable]
    public class AttendancePoint
    {
        public int year;
        public float millions;
        public bool approx;
    }

    [Serializable]
    public class Park
    {
        public string id = "";
        public string name = "";
        public List<NamePeriod> formerNames = new List<NamePeriod>();
        public string city = "";
        public string region = "";
        public string country = "";
        public string opened = "";
        public string closed = "";
        public float areaHa = -1f;
        public List<OperatorPeriod> operators = new List<OperatorPeriod>();
        public List<AttendancePoint> attendance = new List<AttendancePoint>();
        public string notes = "";
        public bool partial;
        public List<string> sources = new List<string>();
    }

    // ------------------------------------------------------------- Attractions

    [Serializable]
    public class Attraction
    {
        public string id = "";
        public string name = "";
        public List<string> formerNames = new List<string>();
        public string parkId = "";
        public string typeId = "";
        public string subtypeId = "";
        public string rideTypeId = "";      // type d'attraction du jeu (coasters.json, D55)
        public string manufacturerId = "";
        public string manufacturerName = "";
        public string designer = "";
        public string opened = "";
        public string closed = "";
        public bool indoor;
        public float heightM = -1f;
        public float dropM = -1f;
        public float speedKmh = -1f;
        public float lengthM = -1f;
        public int inversions = -1;
        public int capacityPerHour = -1;
        public int durationSec = -1;
        public float costMillions = -1f;
        public string costCurrency = "";
        public int costYear;            // 0 = année d'ouverture
        public bool costApprox;
        public string notability = "";
        public bool partial;
        public List<string> sources = new List<string>();

        public int OpenedYear => HistoryDates.Year(opened);
        public int OpenedMonth => HistoryDates.Month(opened);
        public int ClosedYear => HistoryDates.Year(closed);
        public bool HasCost => costMillions > 0f && !string.IsNullOrEmpty(costCurrency);
        public int CostYear => costYear > 0 ? costYear : OpenedYear;
    }

    // ----------------------------------------------------------------- Repères

    [Serializable]
    public class CpiPoint { public int year; public float value; }

    [Serializable]
    public class FxRate { public string currency = ""; public float toUsd = 1f; }

    // --------------------------------------------------------------- Listes JSON

    [Serializable] public class AttractionTypeList { public List<AttractionType> items = new List<AttractionType>(); }
    [Serializable] public class CompanyList { public List<Company> items = new List<Company>(); }
    [Serializable] public class ParkList { public List<Park> items = new List<Park>(); }
    [Serializable] public class AttractionList { public List<Attraction> items = new List<Attraction>(); }
    [Serializable] public class ReferenceData { public List<CpiPoint> cpi = new List<CpiPoint>(); public List<FxRate> fx = new List<FxRate>(); }

    /// <summary>Toutes les tables de la base</summary>
    public class HistoryData
    {
        public List<AttractionType> types = new List<AttractionType>();
        public List<Company> companies = new List<Company>();
        public List<Park> parks = new List<Park>();
        public List<Attraction> attractions = new List<Attraction>();
        public ReferenceData reference = new ReferenceData();
    }

    /// <summary>Dates « AAAA-MM-JJ », « AAAA-MM » ou « AAAA »</summary>
    public static class HistoryDates
    {
        public static int Year(string date)
        {
            if (string.IsNullOrEmpty(date) || date.Length < 4) return 0;
            return int.TryParse(date.Substring(0, 4), out int y) ? y : 0;
        }

        /// <summary>Mois (1-12), 0 si inconnu</summary>
        public static int Month(string date)
        {
            if (string.IsNullOrEmpty(date) || date.Length < 7) return 0;
            return int.TryParse(date.Substring(5, 2), out int m) && m >= 1 && m <= 12 ? m : 0;
        }

        public static bool IsValid(string date)
        {
            if (string.IsNullOrEmpty(date)) return true;
            if (Year(date) == 0) return false;
            if (date.Length == 4) return true;
            if (date.Length != 7 && date.Length != 10) return false;
            if (Month(date) == 0) return false;
            if (date.Length == 10) return int.TryParse(date.Substring(8, 2), out int d) && d >= 1 && d <= 31;
            return true;
        }
    }
}
