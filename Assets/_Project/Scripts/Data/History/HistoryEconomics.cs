using System;
using System.Collections.Generic;

namespace CoasterInc.Data.History
{
    /// <summary>
    /// Conversions économiques de la base historique (C# pur, sans Unity) :
    /// montants réels → dollars de 1950 (CPI) → monnaie du jeu (HISTORY_MONEY_SCALE × inflation du jeu),
    /// coût estimé d'une attraction selon ses caractéristiques, valeur d'une entreprise réelle à une date.
    /// </summary>
    public class HistoryEconomics
    {
        private const float CPI_GROWTH_AFTER_LAST = 0.025f;     // prolongation du CPI après la dernière année connue
        private const int COST_MODEL_YEAR = 2024;               // les modèles de coût sont en dollars de 2024
        private const int BASE_YEAR = 1950;

        private readonly List<CpiPoint> cpi;
        private readonly Dictionary<string, float> fx = new Dictionary<string, float>();

        public HistoryEconomics(ReferenceData reference)
        {
            cpi = new List<CpiPoint>(reference != null && reference.cpi != null ? reference.cpi : new List<CpiPoint>());
            cpi.Sort((a, b) => a.year.CompareTo(b.year));
            if (reference != null && reference.fx != null)
                foreach (FxRate r in reference.fx) fx[r.currency] = r.toUsd;
        }

        // ===================================================================
        // MONNAIE
        // ===================================================================

        /// <summary>Indice des prix (CPI des États-Unis) interpolé ; prolongé après la dernière année</summary>
        public float Cpi(float year)
        {
            if (cpi.Count == 0) return 1f;
            if (year <= cpi[0].year) return cpi[0].value;
            for (int i = 1; i < cpi.Count; i++)
                if (year <= cpi[i].year)
                {
                    CpiPoint a = cpi[i - 1], b = cpi[i];
                    float t = (year - a.year) / (b.year - a.year);
                    return (float)(a.value * Math.Pow(b.value / a.value, t));
                }
            CpiPoint last = cpi[cpi.Count - 1];
            return (float)(last.value * Math.Pow(1f + CPI_GROWTH_AFTER_LAST, year - last.year));
        }

        public float ToUsd(float amount, string currency)
        {
            if (string.IsNullOrEmpty(currency)) return amount;
            return fx.TryGetValue(currency, out float rate) ? amount * rate : amount;
        }

        public bool KnowsCurrency(string currency) => string.IsNullOrEmpty(currency) || fx.ContainsKey(currency);

        /// <summary>Montant de l'année en dollars de 1950 (pouvoir d'achat)</summary>
        public float ToUsd1950(float amount, string currency, float year) => ToUsd(amount, currency) * Cpi(BASE_YEAR) / Cpi(year);

        /// <summary>Inflation du jeu (identique à CalculationSystem.Inflation)</summary>
        public static float GameInflation(float year) =>
            (float)Math.Pow(1f + GameConstants.ANNUAL_INFLATION, Math.Max(0f, year - GameConstants.STARTING_YEAR));

        /// <summary>Montant réel (unités, pas millions) de l'année → monnaie du jeu à cette même année</summary>
        public float ToGameMoney(float amount, string currency, float year) =>
            ToUsd1950(amount, currency, year) * GameConstants.HISTORY_MONEY_SCALE * GameInflation(year);

        // ===================================================================
        // COÛT ESTIMÉ D'UNE ATTRACTION
        // ===================================================================

        /// <summary>Coût estimé par le modèle, en millions de dollars de 2024 (-1 si le type est inconnu)</summary>
        public static float EstimateCostUsd2024(Attraction a, AttractionType type)
        {
            if (a == null || type == null || type.costModel == null) return -1f;
            CostModel m = type.costModel;
            float cost = m.@base;
            if (a.lengthM > 0f) cost += m.perLengthM * a.lengthM;
            if (a.heightM > 0f) cost += m.perHeightM * a.heightM;
            if (a.speedKmh > 0f) cost += m.perSpeedKmh * a.speedKmh;
            if (a.inversions > 0) cost += m.perInversion * a.inversions;

            AttractionSubtype sub = type.subtypes != null ? type.subtypes.Find(s => s.id == a.subtypeId) : null;
            if (sub != null) cost *= sub.costMultiplier;
            if (a.indoor && m.indoorMultiplier > 0f) cost *= m.indoorMultiplier;
            return cost;
        }

        /// <summary>Coût estimé en dollars courants de l'année d'ouverture (millions)</summary>
        public float EstimateCostUsdAtOpening(Attraction a, AttractionType type)
        {
            float cost2024 = EstimateCostUsd2024(a, type);
            int year = a.OpenedYear > 0 ? a.OpenedYear : COST_MODEL_YEAR;
            return cost2024 < 0f ? -1f : cost2024 * Cpi(year) / Cpi(COST_MODEL_YEAR);
        }

        /// <summary>Coût réel s'il est connu, sinon estimé, en monnaie du jeu à l'ouverture</summary>
        public float AttractionGameCost(Attraction a, AttractionType type, out bool estimated)
        {
            int year = a.OpenedYear > 0 ? a.OpenedYear : COST_MODEL_YEAR;
            estimated = !a.HasCost;
            if (a.HasCost)
            {
                // Coût de l'année du devis ramené à l'année d'ouverture
                float usd1950 = ToUsd1950(a.costMillions * 1e6f, a.costCurrency, a.CostYear);
                return usd1950 * GameConstants.HISTORY_MONEY_SCALE * GameInflation(year);
            }
            float est = EstimateCostUsdAtOpening(a, type);
            return est < 0f ? 0f : ToGameMoney(est * 1e6f, "USD", year);
        }

        // ===================================================================
        // VALEUR D'UNE ENTREPRISE
        // ===================================================================

        /// <summary>Chiffre d'affaires réel (millions de dollars de 1950) interpolé à une date ; -1 sans aucun chiffre</summary>
        public float RealRevenue1950(Company c, float year)
        {
            var points = new List<KeyValuePair<float, float>>();
            if (c.financials != null)
                foreach (FinancialPoint f in c.financials)
                {
                    if (f.metric != "revenue" && f.metric != "parks_segment_revenue") continue;
                    if (f.value <= 0f) continue;
                    points.Add(new KeyValuePair<float, float>(f.year, ToUsd1950(f.value, f.currency, f.year)));
                }
            if (points.Count == 0) return -1f;
            points.Sort((a, b) => a.Key.CompareTo(b.Key));

            if (year <= points[0].Key)
                return (float)(points[0].Value * Math.Pow(1f + GameConstants.HISTORY_GROWTH_BEFORE, year - points[0].Key));
            for (int i = 1; i < points.Count; i++)
                if (year <= points[i].Key)
                {
                    var a = points[i - 1]; var b = points[i];
                    float t = (year - a.Key) / Math.Max(0.01f, b.Key - a.Key);
                    return (float)(a.Value * Math.Pow(b.Value / a.Value, t));
                }
            var last = points[points.Count - 1];
            return (float)(last.Value * Math.Pow(1f + GameConstants.HISTORY_GROWTH_AFTER, year - last.Key));
        }

        /// <summary>Valeur de l'entreprise en monnaie du jeu (tendance, sans aléas) ; 0 sans aucun chiffre</summary>
        public float CompanyGameValue(Company c, float year)
        {
            float revenue = RealRevenue1950(c, year);
            if (revenue <= 0f) return 0f;
            float multiple = c.role == CompanyRoles.OPERATOR ? GameConstants.OPERATOR_VALUE_MULTIPLE : GameConstants.MANUFACTURER_VALUE_MULTIPLE;
            return revenue * 1e6f * multiple * GameConstants.HISTORY_MONEY_SCALE * GameInflation(year);
        }
    }
}
