using UnityEngine;
using CoasterInc.Data;

namespace CoasterInc.Systems
{
    /// <summary>Clientèle visée par un contrat (D61, D66). Ajouter à la fin : les valeurs sont dans les sauvegardes.</summary>
    public enum Audience { None, Family, Youth, Enthusiasts, Novices, Toddlers, Seniors, Tourists, RecordHunters }

    /// <summary>Critères sur lesquels une clientèle a des attentes (paramètres concrets de la Planification)</summary>
    public enum AudienceCriterion { Speed, Size, Inversions, Decor, Automation }

    /// <summary>
    /// Clientèles et attentes cachées (D61, GDD § 2.1.6). Chaque contrat vise une clientèle principale (80 %)
    /// et parfois une secondaire (20 %). Pour chaque couple clientèle x type d'attraction, il existe des attentes
    /// sur les paramètres de la Planification (vitesse, taille, inversions, décors, automatisation), exprimées
    /// de 0 à 1 (vitesse, taille et inversions par rapport aux limites du moment ; décors et automatisation
    /// par niveau sur 3, attentes plafonnées par les niveaux que l'époque permet). Elles sont cachées : le joueur les
    /// découvre (Contrats > Clientèles) en livrant ce couple avec une qualité d'au moins 95/100.
    /// L'adéquation du plan à ces attentes compte pour l'essentiel de la qualité du plan ; elle n'est pas montrée
    /// pendant la Planification, seulement révélée par la qualité estimée une fois la conception lancée.
    /// Classe sans état : les attentes sont calculées de façon déterministe.
    /// </summary>
    public static class AudienceSystem
    {
        public const int CRITERIA = 5;
        public const int MAX_DECOR_LEVEL = 3;
        public const int MAX_AUTOMATION_LEVEL = 3;

        public static readonly Audience[] All = 
        {
            Audience.Family, Audience.Youth, Audience.Enthusiasts, Audience.Novices,
            Audience.Toddlers, Audience.Seniors, Audience.Tourists, Audience.RecordHunters
        };
        public static readonly AudienceCriterion[] Criteria =
            { AudienceCriterion.Speed, AudienceCriterion.Size, AudienceCriterion.Inversions, AudienceCriterion.Decor, AudienceCriterion.Automation };

        // Attentes de base (vitesse, taille, inversions, décors, automatisation), avant les nuances du type d'attraction
        private static readonly float[][] BASE =
        {
            new[] { 0.35f, 0.50f, 0.05f, 0.80f, 0.60f },   // familles : décors, douceur, confort
            new[] { 0.80f, 0.60f, 0.60f, 0.65f, 0.40f },   // jeunes : vitesse, thème, frissons
            new[] { 0.95f, 0.85f, 0.85f, 0.45f, 0.50f },   // passionnés : sensations pures, grand parcours
            new[] { 0.40f, 0.35f, 0.10f, 0.40f, 0.85f },   // novices : un peu de vitesse, sécurité rassurante
            new[] { 0.10f, 0.10f, 0.00f, 0.95f, 0.80f },   // tout-petits : tout petit, très décoré, rassurant
            new[] { 0.15f, 0.50f, 0.00f, 0.85f, 0.90f },   // seniors : douceur, beaux décors, exploitation sans faille
            new[] { 0.45f, 0.95f, 0.05f, 0.85f, 0.55f },   // touristes : l'emblème que l'on voit de loin
            new[] { 1.00f, 1.00f, 0.45f, 0.00f, 0.55f },   // chasseurs de records : vitesse et taille (décors : indifférents)
        };
        // Année où chaque clientèle commence à commander (même ordre que All, D66)
        private static readonly int[] ARRIVAL = { 1950, 1950, 1970, 1950, 1950, 1985, 1980, 1989 };

        // Attractions concernées par les clientèles spécialisées (km/h du type)
        private const float TODDLER_MAX_SPEED = 45f;
        private const float SENIOR_MAX_SPEED = 65f;
        private const float RECORD_MIN_SPEED = 90f;

        private const float TYPE_JITTER = 0.18f;          // nuance propre à chaque couple clientèle x type
        private const float SCENIC_DECOR_BONUS = 0.15f;   // un parcours scénique est attendu plus décoré
        private const float STEP = 0.05f;                 // attentes arrondies (lisibles une fois découvertes)

        // ===================================================================
        // TEXTES
        // ===================================================================

        public static string Name(Audience a) => a switch
        {
            Audience.Family      => "Familles",
            Audience.Youth       => "Jeunes",
            Audience.Enthusiasts => "Passionnés",
            Audience.Novices     => "Novices",
            Audience.Toddlers    => "Tout-petits",
            Audience.Seniors     => "Seniors",
            Audience.Tourists    => "Touristes",
            Audience.RecordHunters => "Chasseurs de records",
            _                    => "Tout public"
        };

        /// <summary>Qui sont-ils (sans dévoiler leurs attentes)</summary>
        public static string Description(Audience a) => a switch
        {
            Audience.Family      => "Parents et enfants qui viennent ensemble",
            Audience.Youth       => "Adolescents et jeunes adultes en bande",
            Audience.Enthusiasts => "Amateurs d'attractions qui comparent tout",
            Audience.Novices     => "Visiteurs peu habitués aux parcs",
            Audience.Toddlers    => "Enfants en bas âge et leurs parents",
            Audience.Seniors     => "Visiteurs retraités, seuls ou avec leurs petits-enfants",
            Audience.Tourists    => "Voyageurs de passage, qui visitent la région",
            Audience.RecordHunters => "Passionnés qui ne se déplacent que pour les attractions hors normes",
            _                    => ""
        };

        public static string CriterionName(AudienceCriterion c) => c switch
        {
            AudienceCriterion.Speed      => "Vitesse",
            AudienceCriterion.Size       => "Taille",
            AudienceCriterion.Inversions => "Inversions",
            AudienceCriterion.Decor      => "Décors",
            _                            => "Automatisation"
        };

        /// <summary>Compétence (axe de conception) à laquelle se rattache un critère</summary>
        public static ProductionAxis Axis(AudienceCriterion c) => c switch
        {
            AudienceCriterion.Decor      => ProductionAxis.Theming,
            AudienceCriterion.Automation => ProductionAxis.Safety,
            _                            => ProductionAxis.Engineering
        };

        public static string DecorLevelName(int level) => level switch
        {
            0 => "Aucun",
            1 => "Simples",
            2 => "Thème complet",
            _ => "Spectacle"
        };

        public static string DecorLevelHint(int level) => level switch
        {
            0 => "structure nue",
            1 => "peinture, enseignes",
            2 => "histoire, façades, ambiance (thématisation)",
            _ => "effets, animatronique, projection"
        };

        public static string AutomationLevelName(int level) => level switch
        {
            0 => "Manuelle",
            1 => "Assistée",
            2 => "Automatique",
            _ => "Supervisée"
        };

        public static string AutomationLevelHint(int level) => level switch
        {
            0 => "opérateurs à chaque poste",
            1 => "contrôles assistés, freins pilotés",
            2 => "cantonnement automatique",
            _ => "supervision informatique complète"
        };

        /// <summary>Une valeur de 0 à 1 en mots</summary>
        public static string Level(float v) =>
            v < 0.15f ? "très faible" : v < 0.35f ? "faible" : v < 0.6f ? "moyen" : v < 0.8f ? "élevé" : "très élevé";

        /// <summary>« Jeunes 80 % · Passionnés 20 % » ou « Familles »</summary>
        public static string AudienceText(Contract c)
        {
            if (c == null || c.primaryAudience == Audience.None) return Name(Audience.None);
            if (c.secondaryAudience == Audience.None) return Name(c.primaryAudience);
            int p = Mathf.RoundToInt(GameConstants.AUDIENCE_PRIMARY_SHARE * 100f);
            return $"{Name(c.primaryAudience)} {p} % · {Name(c.secondaryAudience)} {100 - p} %";
        }

        // ===================================================================
        // ATTENTES
        // ===================================================================

        /// <summary>Année où cette clientèle apparaît dans les contrats (D66)</summary>
        public static int ArrivalYear(Audience a) => a == Audience.None ? 0 : ARRIVAL[(int)a - 1];

        /// <summary>Faux si ce critère est indifférent à cette clientèle : il ne compte ni en bien ni en mal</summary>
        public static bool Cares(Audience a, AudienceCriterion c) => !(a == Audience.RecordHunters && c == AudienceCriterion.Decor);

        /// <summary>Attente d'une clientèle en mots (« élevé », « indifférent »)</summary>
        public static string LevelText(Audience a, AudienceCriterion c, float[] expectations) =>
            Cares(a, c) ? Level(expectations[(int)c]) : "indifférent";

        /// <summary>Attentes cachées d'une clientèle pour un type d'attraction (0 à 1 par critère)</summary>
        public static float[] Expectations(Audience a, string rideTypeId)
        {
            var e = new float[CRITERIA];
            if (a == Audience.None) { for (int i = 0; i < CRITERIA; i++) e[i] = 0.5f; return e; }
            float[] b = BASE[(int)a - 1];
            CoasterData type = GameDatabase.GetCoaster(rideTypeId);
            var rng = new System.Random(Seed(a, rideTypeId));
            for (int i = 0; i < CRITERIA; i++)
            {
                float v = b[i] + ((float)rng.NextDouble() * 2f - 1f) * TYPE_JITTER;
                if (i == (int)AudienceCriterion.Decor && type != null && type.family == "dark") v += SCENIC_DECOR_BONUS;
                e[i] = Mathf.Round(Mathf.Clamp(v, 0f, 1f) / STEP) * STEP;
            }
            return e;
        }

        /// <summary>Attentes combinées d'un contrat (principale 80 %, secondaire 20 %)</summary>
        /// <param name="weights">poids de chaque critère (0 à 1) : moins de 1 si une des clientèles y est indifférente</param>
        public static float[] Expectations(Contract c, out float[] weights)
        {
            float[] p = Expectations(c.primaryAudience, c.RideTypeId);
            weights = new float[CRITERIA];
            if (c.secondaryAudience == Audience.None)
            {
                foreach (AudienceCriterion k in Criteria) weights[(int)k] = Cares(c.primaryAudience, k) ? 1f : 0f;
                return p;
            }
            float[] s = Expectations(c.secondaryAudience, c.RideTypeId);
            float w = GameConstants.AUDIENCE_PRIMARY_SHARE;
            var e = new float[CRITERIA];
            foreach (AudienceCriterion k in Criteria)
            {
                int i = (int)k;
                float wp = Cares(c.primaryAudience, k) ? w : 0f, ws = Cares(c.secondaryAudience, k) ? 1f - w : 0f;
                weights[i] = wp + ws;
                e[i] = weights[i] > 0f ? (p[i] * wp + s[i] * ws) / weights[i] : 0f;
            }
            return e;
        }

        private static int Seed(Audience a, string rideTypeId)
        {
            unchecked
            {
                int h = 23 + (int)a * 7919;
                foreach (char ch in rideTypeId ?? "") h = h * 31 + ch;
                return h;
            }
        }

        // ===================================================================
        // ADÉQUATION DU PLAN
        // ===================================================================

        /// <summary>Valeurs du plan (0 à 1 par critère), par rapport aux limites du moment</summary>
        public static float[] DesignValues(CoasterDesign design, CoasterStats stats)
        {
            CoasterData type = GameDatabase.GetCoaster(design.coasterId);
            float minSpeed = type != null ? CalculationSystem.MinSpeed(type) : 0f;
            var v = new float[CRITERIA];
            v[0] = stats.speedCap > minSpeed ? Mathf.Clamp01((design.maxSpeed - minSpeed) / (stats.speedCap - minSpeed)) : 1f;
            v[1] = stats.maxLength > stats.minLength ? Mathf.InverseLerp(stats.minLength, stats.maxLength, design.trackLength) : 0.5f;
            if (stats.maxHeight > stats.minHeight)   // montagnes russes : la taille réunit longueur et hauteur (D63)
                v[1] = (v[1] + Mathf.InverseLerp(stats.minHeight, stats.maxHeight, design.height)) * 0.5f;
            v[2] = stats.inversionCap > 0 ? Mathf.Clamp01((float)design.inversions / stats.inversionCap) : 0f;
            // Décors et automatisation : niveau absolu (sur 3), l'époque plafonne les attentes (EraCap)
            v[3] = Mathf.Clamp01((float)design.decorLevel / MAX_DECOR_LEVEL);
            v[4] = Mathf.Clamp01((float)design.automationLevel / MAX_AUTOMATION_LEVEL);
            return v;
        }

        /// <summary>Le public n'attend pas plus que ce que permettent les technologies du moment</summary>
        public static float EraCap(AudienceCriterion c, CoasterStats stats) => c switch
        {
            AudienceCriterion.Decor      => (float)stats.decorCap / MAX_DECOR_LEVEL,
            AudienceCriterion.Automation => (float)stats.automationCap / MAX_AUTOMATION_LEVEL,
            _                            => 1f
        };

        /// <summary>Un critère compte-t-il pour ce plan ? (pas d'inversions possibles = critère ignoré)</summary>
        public static bool Applies(AudienceCriterion c, CoasterStats stats) =>
            c != AudienceCriterion.Inversions || stats.inversionCap > 0;

        /// <summary>
        /// Adéquation du plan aux attentes du contrat (0 à 1) : un écart inférieur à la tolérance ne compte pas,
        /// au-delà il fait baisser l'adéquation. Sans contrat : 1.
        /// </summary>
        public static float Fit(CoasterDesign design, CoasterStats stats, Contract contract)
        {
            if (contract == null || contract.primaryAudience == Audience.None) return 1f;
            float[] e = Expectations(contract, out float[] weights);
            float[] v = DesignValues(design, stats);
            float sum = 0f, total = 0f;
            foreach (AudienceCriterion c in Criteria)
            {
                if (!Applies(c, stats)) continue;
                int i = (int)c;
                float expected = Mathf.Min(e[i], EraCap(c, stats));
                sum += weights[i] * Mathf.Max(0f, Mathf.Abs(v[i] - expected) - GameConstants.AUDIENCE_TOLERANCE);
                total += weights[i];
            }
            float meanGap = total > 0f ? sum / total : 0f;
            return Mathf.Clamp01(1f - meanGap * GameConstants.AUDIENCE_FIT_SENSITIVITY);
        }

        /// <summary>Qualité du plan : qualité technique (plaisir) et adéquation à la clientèle</summary>
        public static float CombinedQuality(float technical, float fit) =>
            Mathf.Clamp01(GameConstants.QUALITY_TECH_WEIGHT * technical + GameConstants.QUALITY_FIT_WEIGHT * fit);

        // ===================================================================
        // CONTRATS
        // ===================================================================

        /// <summary>Clientèles d'un nouveau contrat, selon le type d'attraction, sa difficulté et l'époque</summary>
        public static void Pick(CoasterData type, ContractDifficulty difficulty, int year, out Audience primary, out Audience secondary)
        {
            // Poids : familles, jeunes, passionnés, novices, tout-petits, seniors, touristes, chasseurs de records
            float[] w = { 1f, 1f, 1f, 1f, 0f, 0f, 0.4f, 0f };
            if (type != null)
            {
                bool thrill = type.IsCoaster && type.maxSpeed >= 70f;
                if (thrill) { w[1] += 1f; w[2] += 1.5f; w[3] *= 0.4f; }
                else { w[0] += 1f; w[3] += 0.8f; w[2] *= 0.5f; }
                bool scenic = type.family == "dark" || type.family == "transport";
                if (scenic) { w[0] += 1f; w[2] *= 0.5f; }

                // Clientèles spécialisées (D66) : seulement sur les attractions qui peuvent leur plaire
                if (type.maxSpeed <= TODDLER_MAX_SPEED) w[4] = type.family == "tower" ? 0.3f : 1.3f;
                if (type.maxSpeed <= SENIOR_MAX_SPEED) w[5] = scenic || type.family == "tower" ? 1.3f : 0.6f;
                if (type.family == "tower") w[6] = 2.5f;
                else if (scenic || type.HasHeight) w[6] = 0.8f;
                // Rares : réservés aux gros contrats sur des montagnes russes rapides
                if (type.IsCoaster && type.maxSpeed >= RECORD_MIN_SPEED && difficulty >= ContractDifficulty.Hard) w[7] = 1.5f;
            }
            w[2] *= 1f + 0.4f * (int)difficulty;            // les gros contrats visent plus souvent les passionnés
            for (int i = 0; i < w.Length; i++) if (year < ArrivalYear(All[i])) w[i] = 0f;
            primary = Draw(w, Audience.None);
            secondary = Audience.None;
            if (Random.value >= GameConstants.AUDIENCE_SECONDARY_CHANCE) return;
            // Seconde clientèle : seulement un public qui va avec le premier (D67)
            float total = 0f;
            for (int i = 0; i < w.Length; i++)
            {
                if (!GoTogether(primary, All[i])) w[i] = 0f;
                total += w[i];
            }
            if (total > 0f) secondary = Draw(w, primary);
        }

        // Publics qu'un même parc peut viser ensemble (D67)
        private static readonly (Audience, Audience)[] PAIRS =
        {
            (Audience.Family, Audience.Toddlers), (Audience.Family, Audience.Youth), (Audience.Family, Audience.Novices),
            (Audience.Family, Audience.Seniors), (Audience.Family, Audience.Tourists),
            (Audience.Youth, Audience.Enthusiasts), (Audience.Youth, Audience.Tourists),
            (Audience.Enthusiasts, Audience.RecordHunters),
            (Audience.Novices, Audience.Seniors), (Audience.Novices, Audience.Tourists),
            (Audience.Toddlers, Audience.Seniors), (Audience.Seniors, Audience.Tourists)
        };

        /// <summary>Ces deux clientèles peuvent-elles être visées par le même contrat ?</summary>
        public static bool GoTogether(Audience a, Audience b)
        {
            foreach ((Audience x, Audience y) in PAIRS)
                if ((x == a && y == b) || (x == b && y == a)) return true;
            return false;
        }

        private static Audience Draw(float[] weights, Audience exclude)
        {
            float total = 0f;
            for (int i = 0; i < weights.Length; i++) if (All[i] != exclude) total += weights[i];
            float r = Random.value * total;
            for (int i = 0; i < weights.Length; i++)
            {
                if (All[i] == exclude) continue;
                r -= weights[i];
                if (r <= 0f) return All[i];
            }
            return All[0] == exclude ? All[1] : All[0];
        }

        /// <summary>Clé d'une combinaison découverte : clientèle et type d'attraction</summary>
        public static string Key(Audience a, string rideTypeId) => $"{(int)a}|{rideTypeId}";
    }
}
