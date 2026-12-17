using System;
using System.Collections.Generic;
using UnityEngine;
using CoasterInc.Data;

namespace CoasterInc.Systems
{
    /// <summary>
    /// Plan d'un coaster conçu par le joueur : un type et quelques paramètres.
    /// C'est ce qui est envoyé en production puis livré au client.
    /// </summary>
    [Serializable]
    public class CoasterDesign
    {
        [Tooltip("Identifiant du type de coaster (CoasterData.id)")]
        public string coasterId = "wooden";

        [Tooltip("Longueur du circuit (m)")]
        public float trackLength = 300f;

        [Tooltip("Vitesse maximale visée (km/h)")]
        public float maxSpeed = 60f;

        [Tooltip("Hauteur (m), montagnes russes seulement (D63)")]
        public float height = 0f;

        [Tooltip("Nombre d'inversions")]
        public int inversions = 0;

        [Tooltip("Technologies optionnelles cochées (éléments…)")]
        public List<string> optionTechIds = new List<string>();

        [Tooltip("Système de lancement choisi (TechnologyData.id), vide = lift classique (D64)")]
        public string launchTechId = "";

        [Tooltip("Décors (thématisation) : 0 aucun, 1 simples, 2 thème complet, 3 spectacle")]
        public int decorLevel = 1;

        [Tooltip("Automatisation (sécurité) : 0 manuelle, 1 assistée, 2 automatique, 3 supervisée")]
        public int automationLevel = 1;

        /// <summary>Copie indépendante du plan</summary>
        public CoasterDesign Clone() => new CoasterDesign
        {
            coasterId    = coasterId,
            trackLength  = trackLength,
            maxSpeed     = maxSpeed,
            height       = height,
            inversions   = inversions,
            optionTechIds = new List<string>(optionTechIds),
            launchTechId = launchTechId,
            decorLevel   = decorLevel,
            automationLevel = automationLevel
        };
    }

    /// <summary>
    /// Résultat de l'évaluation d'un plan : coûts, délais, scores et problèmes éventuels.
    /// </summary>
    [Serializable]
    public class CoasterStats
    {
        public bool  isValid;
        public List<string> errors   = new List<string>();   // bloquants
        public List<string> warnings = new List<string>();   // informatifs

        // Limites du type avec les technologies disponibles
        public float speedCap;              // vitesse maximale du type, toutes hauteurs et tous lancements confondus
        public float reachableSpeed;        // vitesse atteignable avec la hauteur et le lancement du plan (D64)
        public float launchSpeed;           // vitesse donnée par le système de lancement (0 = lift)
        public float minLength;
        public float maxLength;
        public float minHeight;
        public float maxHeight;             // 0 = pas de réglage de hauteur
        public int   inversionCap;
        public int   decorCap;              // niveau de décors maximal (technologies)
        public int   automationCap;         // niveau d'automatisation maximal (technologies)

        // Résultats
        public float cost;                  // € de l'année courante
        public int   buildMonths;
        public float durationSeconds;
        public int   hourlyCapacity;
        public float yearlyMaintenance;
        public float innovation;            // 0–100
        public float pleasure;              // 0–100
        public float synergy;               // -0,5 à +1
        public float quality;               // 0–1
        public bool  meetsRequirements = true;
        public List<string> appliedTechIds = new List<string>();
    }

    /// <summary>
    /// Formules de calcul des coasters (coûts, délais, plaisir, qualité) et
    /// estimation du niveau technologique historique d'une époque.
    /// Classe sans état : toutes les fonctions sont pures, faciles à tester et à rééquilibrer.
    /// </summary>
    public static class CalculationSystem
    {
        // ===================================================================
        // PARAMÈTRES DES FORMULES
        // ===================================================================

        /// <summary>Surcoût max lié à la vitesse (part du coût de base, au maximum du type)</summary>
        private const float SPEED_COST_FACTOR = 0.5f;

        /// <summary>Surcoût de la hauteur (part du coût de base, à la hauteur maximale d'origine du type)</summary>
        private const float HEIGHT_COST_FACTOR = 0.4f;

        /// <summary>Accélération de la pesanteur (m/s²) et passage des m/s aux km/h</summary>
        private const float GRAVITY = 9.81f;
        private const float MS_TO_KMH = 3.6f;

        /// <summary>Plaisir apporté par mètre de hauteur</summary>
        private const float PLEASURE_PER_HEIGHT_METER = 0.1f;

        // Décors et automatisation (D61) : technologies qui débloquent les niveaux supérieurs
        public const string THEMING_TECH = "theming";
        private const int THEMING_DECOR_LEVEL = 2;
        private static readonly string[] SHOW_TECHS = { "show_control", "animatronics", "projection" };
        private const string AUTOMATIC_TECH = "block_system";
        private const string SUPERVISED_TECH = "cad_design";

        /// <summary>Décors : simples d'office, thème complet avec la thématisation, spectacle avec une technologie de spectacle</summary>
        public static int MaxDecorLevel(ICollection<string> unlocked)
        {
            if (unlocked == null) return 1;
            foreach (string id in SHOW_TECHS) if (unlocked.Contains(id) && unlocked.Contains(THEMING_TECH)) return 3;
            return unlocked.Contains(THEMING_TECH) ? 2 : 1;
        }

        /// <summary>Automatisation : assistée d'office, automatique avec le cantonnement, supervisée avec la CAO</summary>
        public static int MaxAutomationLevel(ICollection<string> unlocked)
        {
            if (unlocked == null) return 1;
            if (unlocked.Contains(SUPERVISED_TECH) && unlocked.Contains(AUTOMATIC_TECH)) return 3;
            return unlocked.Contains(AUTOMATIC_TECH) ? 2 : 1;
        }

        /// <summary>Longueur de référence pour l'allongement des délais (m)</summary>
        private const float BUILD_LENGTH_REFERENCE = 1500f;

        /// <summary>Mois supplémentaires par inversion</summary>
        private const float BUILD_MONTHS_PER_INVERSION = 0.25f;

        /// <summary>Réduction maximale des délais par les technologies</summary>
        private const float MAX_PRODUCTION_REDUCTION = 0.5f;

        /// <summary>Plaisir attendu par le client selon la difficulté (Easy → Expert)</summary>
        private static readonly float[] EXPECTED_PLEASURE = { 18f, 28f, 40f, 55f };

        /// <summary>Qualité obtenue quand le plaisir égale exactement l'attente</summary>
        private const float BASE_QUALITY = 0.6f;

        /// <summary>Écart de plaisir qui fait varier la qualité de 1 point entier</summary>
        private const float QUALITY_PLEASURE_SCALE = 40f;

        /// <summary>Bonus d'innovation quand une technologie précède l'histoire réelle</summary>
        private const float AHEAD_OF_HISTORY_FACTOR = 1.5f;

        /// <summary>Part de l'innovation du type dans l'innovation totale</summary>
        private const float TYPE_INNOVATION_WEIGHT = 0.6f;

        // ===================================================================
        // INFLATION
        // ===================================================================

        /// <summary>Multiplicateur de prix d'une année par rapport à 1950</summary>
        public static float Inflation(int year) =>
            Mathf.Pow(1f + GameConstants.ANNUAL_INFLATION, Mathf.Max(0, year - GameConstants.STARTING_YEAR));

        // ===================================================================
        // ÉVALUATION D'UN PLAN
        // ===================================================================

        /// <summary>
        /// Dimensions maximales d'un type selon les technologies connues (D63). Un même type progresse avec les
        /// époques : de son maximum d'origine (maxTrackLength, maxHeight) à sa limite (limitTrackLength, limitHeight),
        /// au prorata des technologies de structure apparues après son invention.
        /// Pour les attractions réglées en hauteur (grandes roues, tours), la taille suit les progrès de hauteur.
        /// </summary>
        public static void SizeCaps(CoasterData type, Func<TechnologyData, bool> known, out float maxLength, out float maxHeight)
        {
            bool sizeIsHeight = type.sizeLabel == "Hauteur";
            float heightDone = 0f, heightTotal = 0f, lengthDone = 0f, lengthTotal = 0f;
            foreach (TechnologyData t in GameDatabase.Technologies)
            {
                if (t.heightShare <= 0f && t.lengthShare <= 0f) continue;
                if (t.historicalFirstYear <= type.yearInvented || !t.IsCompatibleWith(type.coasterType)) continue;
                float length = sizeIsHeight ? t.heightShare : t.lengthShare;
                heightTotal += t.heightShare;
                lengthTotal += length;
                if (known(t)) { heightDone += t.heightShare; lengthDone += length; }
            }
            maxLength = Progress(type.maxTrackLength, type.limitTrackLength, lengthDone, lengthTotal);
            maxHeight = type.HasHeight ? Progress(type.maxHeight, type.limitHeight, heightDone, heightTotal) : 0f;
        }

        /// <summary>Vitesse (km/h) d'un train lâché de cette hauteur (m), sans lancement (D64) : v = racine(2 g h)</summary>
        public static float GravitySpeed(float height) => Mathf.Sqrt(2f * GRAVITY * Mathf.Max(0f, height)) * MS_TO_KMH;

        /// <summary>Hauteur (m) nécessaire pour atteindre une vitesse (km/h) sans lancement</summary>
        public static float HeightForSpeed(float speed) => speed / MS_TO_KMH * (speed / MS_TO_KMH) / (2f * GRAVITY);

        /// <summary>Systèmes de lancement utilisables sur un type : le sien s'il en a un d'origine, sinon ceux connus et compatibles</summary>
        public static List<TechnologyData> LaunchSystems(CoasterData type, Func<TechnologyData, bool> known)
        {
            var list = new List<TechnologyData>();
            if (!type.IsCoaster) return list;
            foreach (TechnologyData t in GameDatabase.Technologies)
            {
                if (!t.IsLaunch) continue;
                if (type.HasBuiltInLaunch ? t.id == type.launchTechId : known(t) && t.IsCompatibleWith(type.coasterType)) list.Add(t);
            }
            return list;
        }

        /// <summary>Vitesse que la physique permet à la hauteur donnée avec le meilleur des lancements proposés</summary>
        private static float PhysicalSpeed(float height, List<TechnologyData> launches)
        {
            float speed = GravitySpeed(height);
            foreach (TechnologyData t in launches) speed = Mathf.Max(speed, t.launchSpeed);
            return Mathf.Floor(speed);
        }

        private static float Progress(float origin, float limit, float done, float total) =>
            total > 0f ? Mathf.Round(Mathf.Lerp(origin, Mathf.Max(origin, limit), done / total)) : origin;

        /// <summary>
        /// Raison pour laquelle le joueur ne peut pas concevoir ce contrat (null = possible) :
        /// type non maîtrisé (technologies et brevets du type), ou exigences du client hors de portée
        /// avec les technologies maîtrisées (vitesse, inversions, taille).
        /// </summary>
        public static string ContractBlockReason(Contract contract)
        {
            if (contract == null) return "Contrat introuvable.";
            CoasterData type = GameDatabase.GetCoaster(contract.RideTypeId);
            if (type == null) return "Type d'attraction inconnu.";
            TechnologyManager tm = TechnologyManager.Instance;
            if (tm == null) return null;
            if (!tm.IsRideUnlocked(type.id)) return $"Type non maîtrisé : « {type.coasterName} » (Recherche > Attractions).";

            // Meilleures limites possibles : toutes les technologies maîtrisées compatibles, options comprises
            float speedCap = type.maxSpeed;
            int inversionBonus = 0;
            foreach (TechnologyData t in GameDatabase.Technologies)
            {
                if (!tm.IsUnlocked(t.id) || !t.IsCompatibleWith(type.coasterType) || !type.IsCoaster) continue;
                if (!t.IsLaunch) speedCap += t.speedBonus;
                inversionBonus += t.inversionsBonus;
            }
            SizeCaps(type, t => tm.IsUnlocked(t.id), out float maxLength, out float maxHeight);
            if (type.HasHeight) speedCap = Mathf.Min(speedCap, PhysicalSpeed(maxHeight, LaunchSystems(type, t => tm.IsUnlocked(t.id))));
            int inversionCap = type.IsCoaster ? Mathf.Min(type.maxInversions, inversionBonus) : type.maxInversions;

            ContractRequirements req = contract.requirements;
            if (req.minSpeed > speedCap + 0.01f)
                return $"Vitesse exigée hors de portée ({req.minSpeed:F0} km/h, vous savez faire {speedCap:F0}) : recherchez des technologies.";
            if (req.minInversions > inversionCap)
                return $"{req.minInversions} inversion(s) exigée(s), vous savez en faire {inversionCap} : recherchez des technologies.";
            if (req.minTrackLength > maxLength + 0.01f)
                return $"{type.sizeLabel} : {req.minTrackLength:F0} {type.SizeUnit} exigés, vous savez faire {maxLength:F0} : recherchez des technologies.";
            if (req.minHeight > maxHeight + 0.01f)
                return $"Hauteur : {req.minHeight:F0} m exigés, vous savez faire {maxHeight:F0} : recherchez des technologies.";
            ICollection<string> unlocked = UnlockedIds(tm);
            if (req.minDecorLevel > MaxDecorLevel(unlocked))
                return $"Décors exigés : « {AudienceSystem.DecorLevelName(req.minDecorLevel)} » : recherchez des technologies de décors.";
            if (req.minAutomationLevel > MaxAutomationLevel(unlocked))
                return $"Automatisation exigée : « {AudienceSystem.AutomationLevelName(req.minAutomationLevel)} » : recherchez des technologies de sécurité.";
            return null;
        }

        private static ICollection<string> UnlockedIds(TechnologyManager tm)
        {
            var ids = new HashSet<string>();
            foreach (TechnologyData t in GameDatabase.Technologies) if (tm.IsUnlocked(t.id)) ids.Add(t.id);
            return ids;
        }

        /// <summary>Niveaux de décors et d'automatisation que l'époque sait faire (ce que les clients peuvent exiger, D67)</summary>
        public static void EraLevels(int year, out int decor, out int automation)
        {
            var ids = new HashSet<string>();
            foreach (TechnologyData t in GameDatabase.Technologies) if (t.unlockedAtStart || t.historicalFirstYear <= year) ids.Add(t.id);
            decor = MaxDecorLevel(ids);
            automation = MaxAutomationLevel(ids);
        }

        /// <summary>Coût des niveaux de décors et d'automatisation, en € de l'année</summary>
        public static float LevelsCost(CoasterData type, float decorLevel, float automationLevel, int year) =>
            type.baseProductionCost * type.costMultiplier * Inflation(year)
            * (decorLevel * GameConstants.DECOR_COST_PER_LEVEL + automationLevel * GameConstants.AUTOMATION_COST_PER_LEVEL);

        /// <summary>
        /// Évalue un plan de coaster.
        /// </summary>
        /// <param name="design">Le plan</param>
        /// <param name="unlockedTechIds">Technologies débloquées par le joueur</param>
        /// <param name="year">Année courante (inflation et innovation)</param>
        /// <param name="contract">Contrat visé (facultatif) pour vérifier les exigences et la qualité</param>
        public static CoasterStats Evaluate(CoasterDesign design, ICollection<string> unlockedTechIds, int year, Contract contract = null)
        {
            var stats = new CoasterStats();
            CoasterData type = GameDatabase.GetCoaster(design?.coasterId);

            if (type == null)
            {
                stats.errors.Add("Type d'attraction inconnu.");
                return stats;
            }

            // --- Type maîtrisé ? (recherche du type, onglet Recherche > Attractions) ---
            bool isTest = contract != null && contract.isTest;   // CONTRAT TEST (à supprimer)
            if (!isTest && TechnologyManager.Instance != null && !TechnologyManager.Instance.IsRideUnlocked(type.id))
                stats.errors.Add($"Type non maîtrisé : recherchez « {type.coasterName} » (Recherche > Attractions).");

            // --- Décors et automatisation (D61) : niveaux permis par les technologies ---
            stats.decorCap = MaxDecorLevel(unlockedTechIds);
            stats.automationCap = MaxAutomationLevel(unlockedTechIds);
            if (design.decorLevel < 0 || design.decorLevel > stats.decorCap)
                stats.errors.Add($"Décors « {AudienceSystem.DecorLevelName(design.decorLevel)} » non disponibles : niveau {stats.decorCap} maximum.");
            if (design.automationLevel < 0 || design.automationLevel > stats.automationCap)
                stats.errors.Add($"Automatisation « {AudienceSystem.AutomationLevelName(design.automationLevel)} » non disponible : niveau {stats.automationCap} maximum.");

            // --- Technologies appliquées : passives débloquées + options cochées (+ thématisation dès le thème complet) ---
            var options = new List<string>(design.optionTechIds);
            if (design.decorLevel >= THEMING_DECOR_LEVEL && unlockedTechIds.Contains(THEMING_TECH) && !options.Contains(THEMING_TECH))
                options.Add(THEMING_TECH);
            string launchId = type.HasBuiltInLaunch ? type.launchTechId : type.IsCoaster ? design.launchTechId : "";
            List<TechnologyData> applied = GetAppliedTechnologies(type, options, launchId, unlockedTechIds, stats);
            foreach (var t in applied) stats.appliedTechIds.Add(t.id);

            // --- Limites ---
            stats.speedCap     = type.maxSpeed;
            stats.minLength    = type.minTrackLength;
            SizeCaps(type, t => unlockedTechIds.Contains(t.id), out stats.maxLength, out stats.maxHeight);
            stats.minHeight    = type.minHeight;
            int inversionBonus = 0;
            float capacityBonus = 0f, maintenanceReduction = 0f, pleasureBonus = 0f, productionReduction = 0f;
            float implementationCost = 0f, implementationDays = 0f;

            foreach (var t in applied)
            {
                // Vitesse et inversions apportées par les technologies : coasters seulement
                if (type.IsCoaster)
                {
                    stats.speedCap   += t.speedBonus;
                    inversionBonus   += t.inversionsBonus;
                }
                capacityBonus        += t.capacityBonus;
                maintenanceReduction += t.maintenanceReduction;
                pleasureBonus        += t.pleasureBonus;
                productionReduction  += t.productionTimeReduction;
                if (t.IsLaunch) stats.launchSpeed = t.launchSpeed;
                if (t.id == type.launchTechId) continue;      // lancement d'origine : compris dans le prix et la durée du type
                implementationCost   += t.implementationCost * t.costMultiplier;
                implementationDays   += t.implementationTimeDays;
            }
            stats.inversionCap = type.IsCoaster ? Mathf.Min(type.maxInversions, inversionBonus) : type.maxInversions;

            // --- La hauteur limite la vitesse, sauf avec un système de lancement (D64) ---
            if (type.HasHeight)
                stats.speedCap = Mathf.Min(stats.speedCap, PhysicalSpeed(stats.maxHeight, LaunchSystems(type, t => unlockedTechIds.Contains(t.id))));
            stats.reachableSpeed = type.HasHeight
                ? Mathf.Min(stats.speedCap, Mathf.Max(Mathf.Floor(GravitySpeed(design.height)), stats.launchSpeed)) : stats.speedCap;

            // --- Vérifications des paramètres ---
            if (design.maxSpeed > stats.speedCap + 0.01f)
                stats.errors.Add($"Vitesse trop élevée : {stats.speedCap:F0} km/h maximum.");
            else if (design.maxSpeed > stats.reachableSpeed + 0.01f)
                stats.errors.Add($"À {design.height:F0} m de haut, le train ne dépasse pas {stats.reachableSpeed:F0} km/h : montez plus haut ou ajoutez un système de lancement.");
            float minSpeed = MinSpeed(type);
            if (design.maxSpeed < minSpeed - 0.01f)
                stats.errors.Add($"Vitesse trop faible ({minSpeed:F0} km/h minimum).");
            if (design.trackLength < stats.minLength || design.trackLength > stats.maxLength)
                stats.errors.Add($"{type.sizeLabel} hors limites : {stats.minLength:F0} à {stats.maxLength:F0} {type.SizeUnit}.");
            if (type.HasHeight && (design.height < stats.minHeight - 0.01f || design.height > stats.maxHeight + 0.01f))
                stats.errors.Add($"Hauteur hors limites : {stats.minHeight:F0} à {stats.maxHeight:F0} m.");
            if (design.inversions > stats.inversionCap)
                stats.errors.Add(stats.inversionCap == 0
                    ? "Aucune inversion possible : il faut un élément d'inversion (looping, corkscrew…)."
                    : $"Trop d'inversions : {stats.inversionCap} maximum.");
            if (design.inversions < 0)
                stats.errors.Add("Nombre d'inversions invalide.");

            // --- Coût ---
            float speedRatio = Mathf.Clamp01(design.maxSpeed / Mathf.Max(1f, type.maxSpeed));
            float cost = type.baseProductionCost * type.costMultiplier
                       + design.trackLength * type.costPerMeter
                       + design.inversions * type.costPerInversion
                       + type.baseProductionCost * SPEED_COST_FACTOR * speedRatio * speedRatio
                       + HeightCost(type, design.height)
                       + type.baseProductionCost * type.costMultiplier * (design.decorLevel * GameConstants.DECOR_COST_PER_LEVEL
                                                                        + design.automationLevel * GameConstants.AUTOMATION_COST_PER_LEVEL)
                       + implementationCost;
            stats.cost = Mathf.Round(cost * Inflation(year) / 100f) * 100f;

            // --- Délai de conception (D55) : durée propre au type, selon la taille ; les technologies
            // ne réduisent que la part variable (jamais sous le minimum du type) ---
            float sizeT = type.maxTrackLength > type.minTrackLength
                ? Mathf.InverseLerp(type.minTrackLength, type.maxTrackLength, design.trackLength) : 0f;
            float variable = (type.designMonthsMax - type.designMonthsMin) * sizeT
                           + design.inversions * BUILD_MONTHS_PER_INVERSION
                           + implementationDays / 30f;
            variable *= 1f - Mathf.Min(MAX_PRODUCTION_REDUCTION, productionReduction);
            stats.buildMonths = Mathf.Max(1, Mathf.CeilToInt(type.designMonthsMin + variable));

            // --- Durée du tour et capacité ---
            float avgSpeedMs = Mathf.Max(1f, design.maxSpeed / 3.6f * GameConstants.AVERAGE_SPEED_RATIO);
            stats.durationSeconds = type.trackBased ? design.trackLength / avgSpeedMs : type.rideDuration;
            float cycle = stats.durationSeconds + GameConstants.STATION_CYCLE_SECONDS;
            stats.hourlyCapacity = Mathf.RoundToInt(
                type.numberOfTrains * type.maxCapacityPerTrain * (3600f / cycle) * (1f + capacityBonus));

            // --- Maintenance annuelle ---
            stats.yearlyMaintenance = stats.cost * type.maintenanceRate * (1f - Mathf.Min(0.8f, maintenanceReduction));

            // --- Innovation ---
            float innovation = type.baseInnovation * Freshness(year - type.yearInvented) * TYPE_INNOVATION_WEIGHT;
            foreach (var t in applied)
                innovation += t.innovationBonus * Freshness(year - t.historicalFirstYear);
            stats.innovation = Mathf.Clamp(innovation, 0f, 100f);

            // --- Synergies et plaisir ---
            stats.synergy = type.CalculateSynergyBonus(applied);
            float pleasure = type.CalculatePleasureScore(EquivalentSpeed(type, design.maxSpeed), design.inversions, stats.durationSeconds, stats.innovation);
            pleasure = pleasure * (1f + stats.synergy) + pleasureBonus + (type.HasHeight ? design.height * PLEASURE_PER_HEIGHT_METER : 0f);
            stats.pleasure = Mathf.Clamp(pleasure, 0f, 100f);

            if (stats.synergy > 0.01f) stats.warnings.Add($"Synergie : +{stats.synergy * 100f:F0} % de plaisir.");
            if (stats.synergy < -0.01f) stats.warnings.Add($"Mauvais mélange : {stats.synergy * 100f:F0} % de plaisir.");

            // --- Exigences du contrat et qualité ---
            float expected = EXPECTED_PLEASURE[1];
            if (contract != null)
            {
                expected = EXPECTED_PLEASURE[Mathf.Clamp((int)contract.difficulty, 0, EXPECTED_PLEASURE.Length - 1)];
                var req = contract.requirements;

                if (type.id != contract.RideTypeId)
                { stats.meetsRequirements = false; stats.errors.Add($"Le client veut : {GetTypeName(contract.RideTypeId)}."); }
                if (design.maxSpeed < req.minSpeed)
                { stats.meetsRequirements = false; stats.warnings.Add($"Exigence non tenue : vitesse min. {req.minSpeed:F0} km/h."); }
                if (design.trackLength < req.minTrackLength)
                { stats.meetsRequirements = false; stats.warnings.Add($"Exigence non tenue : {type.sizeLabel.ToLowerInvariant()} min. {req.minTrackLength:F0} {type.SizeUnit}."); }
                if (type.HasHeight && design.height < req.minHeight)
                { stats.meetsRequirements = false; stats.warnings.Add($"Exigence non tenue : hauteur min. {req.minHeight:F0} m."); }
                if (design.inversions < req.minInversions)
                { stats.meetsRequirements = false; stats.warnings.Add($"Exigence non tenue : {req.minInversions} inversion(s) minimum."); }
                if (design.decorLevel < req.minDecorLevel)
                { stats.meetsRequirements = false; stats.warnings.Add($"Exigence non tenue : décors « {AudienceSystem.DecorLevelName(req.minDecorLevel)} » minimum."); }
                if (design.automationLevel < req.minAutomationLevel)
                { stats.meetsRequirements = false; stats.warnings.Add($"Exigence non tenue : automatisation « {AudienceSystem.AutomationLevelName(req.minAutomationLevel)} » minimum."); }
                if (contract.costCap > 0f && stats.cost > contract.costCap)
                { stats.meetsRequirements = false; stats.warnings.Add($"Trop cher pour le client : construction plafonnée à {contract.costCap:N0} €."); }
                int late = contract.ExpectedMonthsLate(stats.buildMonths);
                if (late > 0)
                    stats.warnings.Add($"Livraison en retard de {late} mois : pénalité de {ContractSystem.LatePenaltyRate(late):P0} des honoraires.");
            }
            stats.quality = Mathf.Clamp01(BASE_QUALITY + (stats.pleasure - expected) / QUALITY_PLEASURE_SCALE);

            stats.isValid = stats.errors.Count == 0;
            return stats;
        }

        /// <summary>
        /// Technologies qui s'appliquent à un plan : toutes les technologies passives débloquées
        /// et compatibles, plus les options cochées (si débloquées et compatibles).
        /// </summary>
        private static List<TechnologyData> GetAppliedTechnologies(CoasterData type, List<string> options, string launchId,
                                                                   ICollection<string> unlocked, CoasterStats stats)
        {
            var applied = new List<TechnologyData>();
            foreach (var t in GameDatabase.Technologies)
            {
                if (t.IsLaunch)     // un seul lancement : celui du type, ou celui choisi par le joueur
                {
                    if (t.id == launchId && (t.id == type.launchTechId || (unlocked.Contains(t.id) && t.IsCompatibleWith(type.coasterType)))) applied.Add(t);
                    else if (t.id == launchId) stats?.errors.Add($"Système de lancement indisponible pour ce type : {t.technologyName}.");
                    continue;
                }
                if (!unlocked.Contains(t.id) || !t.IsCompatibleWith(type.coasterType)) continue;
                if (!t.isOptional) { applied.Add(t); continue; }
                if (options != null && options.Contains(t.id)) applied.Add(t);
            }

            // Signaler les options cochées mais inutilisables
            if (options != null && stats != null)
                foreach (string id in options)
                {
                    var t = GameDatabase.GetTechnology(id);
                    if (t == null) continue;
                    if (!unlocked.Contains(id)) stats.errors.Add($"Option non recherchée : {t.technologyName}.");
                    else if (!t.IsCompatibleWith(type.coasterType)) stats.errors.Add($"Option incompatible avec ce type : {t.technologyName}.");
                }
            return applied;
        }

        /// <summary>
        /// Fraîcheur d'une innovation selon son âge (en années depuis sa première apparition réelle).
        /// Négatif = le joueur est en avance sur l'histoire.
        /// </summary>
        private static float Freshness(int ageYears)
        {
            if (ageYears < 0) return AHEAD_OF_HISTORY_FACTOR;
            return Mathf.Max(0.2f, 1f - ageYears / (float)GameConstants.INNOVATION_DECAY_YEARS);
        }

        // ===================================================================
        // NIVEAU TECHNOLOGIQUE D'UNE ÉPOQUE (pour générer des contrats réalistes)
        // ===================================================================

        /// <summary>
        /// Ce que le monde sait construire avec un type de coaster à une année donnée
        /// (technologies apparues historiquement avant cette année).
        /// </summary>
        public static void GetEraCapability(CoasterData type, int year, out float speedCap, out int inversionCap)
        {
            speedCap = type.maxSpeed;
            if (!type.IsCoaster) { inversionCap = type.maxInversions; return; }
            int inversions = 0;
            foreach (var t in GameDatabase.Technologies)
            {
                bool known = t.unlockedAtStart || t.historicalFirstYear <= year;
                if (!known || !t.IsCompatibleWith(type.coasterType)) continue;
                if (!t.IsLaunch) speedCap += t.speedBonus;
                inversions += t.inversionsBonus;
            }
            inversionCap = Mathf.Min(type.maxInversions, inversions);
            // Un client n'exige jamais plus que la physique de l'époque ; un lancement ajouté reste un choix du joueur
            if (type.HasHeight)
            {
                SizeCaps(type, t => t.unlockedAtStart || t.historicalFirstYear <= year, out _, out float maxHeight);
                speedCap = Mathf.Min(speedCap, PhysicalSpeed(maxHeight, LaunchSystems(type, _ => false)));
            }
        }

        /// <summary>
        /// Coût estimé d'un coaster minimal respectant des exigences (sans options), en € de l'année.
        /// Sert à fixer le plafond de construction et les honoraires des contrats.
        /// </summary>
        public static float EstimateCost(CoasterData type, float speed, float length, float height, int inversions, int year)
        {
            if (type.HasHeight && !type.HasBuiltInLaunch) height = Mathf.Max(height, HeightForSpeed(speed));   // hauteur qu'impose la vitesse (D64)
            float speedRatio = Mathf.Clamp01(speed / Mathf.Max(1f, type.maxSpeed));
            float cost = type.baseProductionCost * type.costMultiplier
                       + length * type.costPerMeter
                       + inversions * type.costPerInversion
                       + type.baseProductionCost * SPEED_COST_FACTOR * speedRatio * speedRatio
                       + HeightCost(type, height);
            return cost * Inflation(year);
        }

        private static float HeightCost(CoasterData type, float height) =>
            type.HasHeight ? type.baseProductionCost * HEIGHT_COST_FACTOR * height / type.maxHeight : 0f;

        /// <summary>Délai estimé (mois) d'un coaster minimal respectant des exigences</summary>
        public static int EstimateBuildMonths(CoasterData type, float length, int inversions)
        {
            float sizeT = type.maxTrackLength > type.minTrackLength ? Mathf.InverseLerp(type.minTrackLength, type.maxTrackLength, length) : 0f;
            float months = type.designMonthsMin + (type.designMonthsMax - type.designMonthsMin) * sizeT
                         + inversions * BUILD_MONTHS_PER_INVERSION;
            return Mathf.Max(1, Mathf.CeilToInt(months));
        }

        /// <summary>Vitesse minimale réglable : 20 km/h pour un coaster, un quart du maximum pour les autres attractions</summary>
        public static float MinSpeed(CoasterData type) =>
            type.IsCoaster ? 20f : Mathf.Max(1f, Mathf.Round(type.maxSpeed * 0.25f));

        /// <summary>
        /// Vitesse ressentie pour le plaisir : celle d'un coaster ; pour les autres attractions, la part
        /// de leur vitesse maximale rapportée à leur niveau de sensations (un manège lent peut être intense).
        /// </summary>
        public static float EquivalentSpeed(CoasterData type, float speed) =>
            type.IsCoaster ? speed : speed / Mathf.Max(1f, type.maxSpeed) * type.thrillLevel * 15f;

        /// <summary>Nom affichable d'un type d'attraction</summary>
        public static string GetTypeName(string rideId)
        {
            CoasterData data = GameDatabase.GetCoaster(rideId);
            return data != null ? data.coasterName : "Attraction";
        }

        // ===================================================================
        // TEXTES
        // ===================================================================

        /// <summary>Nom affichable d'une catégorie de coaster</summary>
        public static string GetTypeName(CoasterType type)
        {
            var data = GameDatabase.GetCoaster(type);
            if (data != null) return data.coasterName;
            return type switch
            {
                CoasterType.Wooden   => "Montagne russe en bois",
                CoasterType.Steel    => "Montagne russe en acier",
                CoasterType.Inverted => "Coaster inversé",
                CoasterType.Launched => "Coaster à propulsion",
                CoasterType.Flying   => "Coaster volant",
                CoasterType.Spinning => "Coaster à wagons rotatifs",
                CoasterType.Dive     => "Dive coaster",
                CoasterType.Wing     => "Wing coaster",
                CoasterType.Hybrid   => "Coaster hybride",
                CoasterType.Bobsled  => "Bobsleigh",
                CoasterType.WildMouse => "Souris folle",
                _ => "Attraction"
            };
        }
    }
}
