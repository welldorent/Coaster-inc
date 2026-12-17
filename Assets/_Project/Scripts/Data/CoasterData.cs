using UnityEngine;
using System.Collections.Generic;

namespace CoasterInc.Data
{
    /// <summary>
    /// ScriptableObject définissant un type de montagne russe
    /// Contient toutes les données statiques d'un coaster
    /// </summary>
    [CreateAssetMenu(fileName = "Coaster_New", menuName = "Coaster Inc/Data/Coaster", order = 1)]
    public class CoasterData : ScriptableObject
    {
        [Header("=== INFORMATIONS GÉNÉRALES ===")]

        [Tooltip("Identifiant unique (utilisé par les fichiers JSON et les sauvegardes)")]
        public string id = "";

        [Tooltip("Nom du coaster")]
        public string coasterName = "Nouveau Coaster";
        
        [Tooltip("Description du coaster")]
        [TextArea(3, 5)]
        public string description = "";
        
        [Tooltip("Type de coaster")]
        public CoasterType coasterType = CoasterType.Steel;
        
        [Tooltip("Année d'invention/disponibilité de ce type")]
        public int yearInvented = 1950;
        
        [Tooltip("Icône représentant le coaster")]
        public Sprite icon;

        // ===================================================================
        // PARAMÈTRES TECHNIQUES (cachés au public, influencent les coûts)
        // ===================================================================
        
        [Header("=== PARAMÈTRES TECHNIQUES ===")]
        
        [Tooltip("Coût de base de production (€)")]
        public float baseProductionCost = 50000f;
        
        [Tooltip("Temps de conception de base (jours)")]
        [Range(7, 365)]
        public int designTimeDays = 30;
        
        [Tooltip("Temps de production de base (jours)")]
        [Range(30, 730)]
        public int productionTimeDays = 90;
        
        [Tooltip("Coût de maintenance annuel (% du coût de production)")]
        [Range(0.01f, 0.20f)]
        public float maintenanceRate = 0.08f;
        
        [Tooltip("Vitesse maximale de base (km/h)")]
        [Range(20, 200)]
        public float maxSpeed = 80f;
        
        [Tooltip("Longueur minimale du circuit (mètres)")]
        public float minTrackLength = 200f;
        
        [Tooltip("Longueur maximale du circuit (mètres)")]
        public float maxTrackLength = 2000f;
        
        [Tooltip("Nombre minimum d'inversions possibles")]
        [Range(0, 14)]
        public int minInversions = 0;
        
        [Tooltip("Nombre maximum d'inversions possibles")]
        [Range(0, 14)]
        public int maxInversions = 0;
        
        [Tooltip("Capacité minimale (passagers par train)")]
        [Range(2, 40)]
        public int minCapacityPerTrain = 12;
        
        [Tooltip("Capacité maximale (passagers par train)")]
        [Range(2, 40)]
        public int maxCapacityPerTrain = 28;
        
        [Tooltip("Nombre de trains possibles")]
        [Range(1, 5)]
        public int numberOfTrains = 2;

        [Tooltip("Coût par mètre de circuit (€ de 1950)")]
        public float costPerMeter = 30f;

        [Tooltip("Coût par inversion (€ de 1950)")]
        public float costPerInversion = 8000f;

        [Tooltip("Durée de construction de base (mois), avant longueur et options")]
        [Range(1, 24)]
        public float baseBuildMonths = 2f;

        [Tooltip("Part idéale de points Sensations (le reste en Ingénierie). Cachée au joueur jusqu'à son premier coaster de ce type")]
        [Range(0f, 1f)]
        public float idealSensationShare = 0.5f;

        // ===================================================================
        // TYPE D'ATTRACTION (D55) : toutes les attractions d'un parc, pas seulement les coasters
        // ===================================================================

        [Header("=== TYPE D'ATTRACTION ===")]

        [Tooltip("Famille : coaster, flat (manège), tower (roue ou tour), water, dark (parcours scénique, simulateur), transport")]
        public string family = "coaster";

        [Tooltip("Grandeur réglée par le joueur (bornes minTrackLength..maxTrackLength) : Longueur, Hauteur, Diamètre, Places")]
        public string sizeLabel = "Longueur";

        [Tooltip("La durée du tour dépend de la longueur et de la vitesse (sinon : rideDuration)")]
        public bool trackBased = true;

        [Tooltip("Durée de conception (mois) pour la plus petite et la plus grande taille")]
        public int designMonthsMin = 6;
        public int designMonthsMax = 10;

        [Tooltip("Durée moyenne de construction sur site (mois) : pas encore jouée (phase chantier à venir)")]
        public int siteBuildMonths = 8;

        [Tooltip("Maîtrisé dès le début de la partie")]
        public bool unlockedAtStart;

        [Tooltip("Brevets qui doivent être découverts (par le joueur ou la concurrence), en plus de ceux des technologies requises")]
        public List<PatentData> requiredPatents = new List<PatentData>();

        [Tooltip("Coût de la recherche de ce type (€ de 1950, laboratoire de référence)")]
        public float researchCost;

        [Tooltip("Durée de la recherche avec l'équipe de référence (mois)")]
        public int researchMonths = 6;

        [Tooltip("Poids de chaque axe de production (ingénierie, thématisation, sécurité)")]
        public float[] axisWeights = { 1f, 1f, 1f };

        public bool IsCoaster => family == "coaster";

        /// <summary>Unité de la grandeur réglée</summary>
        public string SizeUnit => sizeLabel == "Places" ? "places" : "m";

        /// <summary>Nom français d'une famille d'attractions</summary>
        public static string FamilyName(string family) => family switch
        {
            "coaster"   => "Montagnes russes",
            "flat"      => "Manèges",
            "tower"     => "Roues et tours",
            "water"     => "Aquatiques",
            "dark"      => "Scéniques",
            "transport" => "Transport",
            _           => "Autres"
        };

        /// <summary>Familles dans l'ordre d'affichage</summary>
        public static readonly string[] Families = { "coaster", "flat", "tower", "water", "dark", "transport" };

        // ===================================================================
        // PARAMÈTRES CLIENT (visibles au public, marketing)
        // ===================================================================
        
        [Header("=== PARAMÈTRES CLIENT ===")]
        
        [Tooltip("Niveau de sensations (1-10)")]
        [Range(1, 10)]
        public int thrillLevel = 5;
        
        [Tooltip("Niveau d'excitation/fun (1-10)")]
        [Range(1, 10)]
        public int excitementLevel = 5;
        
        [Tooltip("Niveau de peur (1-10)")]
        [Range(1, 10)]
        public int fearLevel = 3;
        
        [Tooltip("Public cible (âge minimum recommandé)")]
        [Range(0, 18)]
        public int minimumAge = 8;
        
        [Tooltip("Durée moyenne de l'expérience (secondes)")]
        [Range(30, 300)]
        public float rideDuration = 120f;

        // ===================================================================
        // COMPATIBILITÉS & SYNERGIES
        // ===================================================================
        
        [Header("=== COMPATIBILITÉS ===")]
        
        [Tooltip("Technologies requises pour débloquer ce coaster")]
        public List<TechnologyData> requiredTechnologies = new List<TechnologyData>();
        
        [Tooltip("Technologies recommandées (bonus de synergie)")]
        public List<TechnologyData> recommendedTechnologies = new List<TechnologyData>();
        
        [Tooltip("Technologies incompatibles (malus si utilisées)")]
        public List<TechnologyData> incompatibleTechnologies = new List<TechnologyData>();
        
        [Tooltip("Features spéciales de ce coaster (flags combinables)")]
        public CoasterFeatures features = CoasterFeatures.None;

        // ===================================================================
        // BALANCE & FORMULES
        // ===================================================================
        
        [Header("=== BALANCE ===")]
        
        [Tooltip("Multiplicateur de coût pour ce type (1.0 = normal)")]
        [Range(0.5f, 3.0f)]
        public float costMultiplier = 1.0f;
        
        [Tooltip("Multiplicateur de popularité (1.0 = normal)")]
        [Range(0.5f, 2.0f)]
        public float popularityMultiplier = 1.0f;
        
        [Tooltip("Niveau d'innovation de base (0-100)")]
        [Range(0, 100)]
        public float baseInnovation = 50f;

        // ===================================================================
        // RESTRICTIONS GÉOGRAPHIQUES
        // ===================================================================
        
        [Header("=== RESTRICTIONS ===")]
        
        [Tooltip("Hauteur minimale (m)")]
        public float minHeight = 0f;

        [Tooltip("Hauteur maximale (m) à l'invention du type, sans technologie postérieure (D63) ; 0 = pas de réglage de hauteur")]
        public float maxHeight = 0f;

        [Tooltip("Hauteur maximale (m) avec toutes les technologies de structure")]
        public float limitHeight = 0f;

        [Tooltip("Longueur (ou taille) maximale avec toutes les technologies ; maxTrackLength = à l'invention du type")]
        public float limitTrackLength = 0f;

        [Tooltip("Système de lancement d'origine du type (compris dans son prix), vide = lift classique (D64)")]
        public string launchTechId = "";

        /// <summary>Le type est lancé par nature : son système de lancement est imposé et compris</summary>
        public bool HasBuiltInLaunch => !string.IsNullOrEmpty(launchTechId);

        /// <summary>La hauteur se règle dans la Planification (montagnes russes, D63)</summary>
        public bool HasHeight => maxHeight > 0f;
        
        [Tooltip("Surface au sol requise (m²)")]
        public float requiredFootprint = 5000f;
        
        [Tooltip("Régions où ce coaster est interdit (réglementations)")]
        public List<Region> bannedRegions = new List<Region>();

        // ===================================================================
        // MÉTHODES UTILITAIRES
        // ===================================================================
        
        /// <summary>
        /// Calcule le coût total de production avec les paramètres donnés
        /// </summary>
        public float CalculateTotalCost(float trackLength, int inversions, List<TechnologyData> technologies)
        {
            float cost = baseProductionCost * costMultiplier;
            
            // Ajout du coût de la longueur
            cost += trackLength * GameConstants.COST_PER_METER;
            
            // Ajout du coût des inversions
            cost += inversions * 10000f;
            
            // Ajout du coût des technologies
            foreach (var tech in technologies)
            {
                if (tech != null)
                {
                    cost += tech.implementationCost;
                    
                    // Bonus si technologie recommandée
                    if (recommendedTechnologies.Contains(tech))
                    {
                        cost *= 0.9f; // -10% de coût
                    }
                    
                    // Malus si technologie incompatible
                    if (incompatibleTechnologies.Contains(tech))
                    {
                        cost *= 1.5f; // +50% de coût
                    }
                }
            }
            
            return cost;
        }

        /// <summary>
        /// Calcule le score de plaisir client (0-100)
        /// </summary>
        public float CalculatePleasureScore(float speed, int inversions, float duration, float innovation)
        {
            float speedScore = Mathf.Clamp01(speed / 150f) * 100f;
            float inversionScore = Mathf.Clamp01(inversions / 10f) * 100f;
            float durationScore = Mathf.Clamp01(duration / 180f) * 100f;
            float innovationScore = innovation;
            
            float totalScore = 
                speedScore * GameConstants.PLEASURE_WEIGHT_SPEED +
                inversionScore * GameConstants.PLEASURE_WEIGHT_INVERSIONS +
                durationScore * GameConstants.PLEASURE_WEIGHT_DURATION +
                innovationScore * GameConstants.PLEASURE_WEIGHT_INNOVATION;
            
            return Mathf.Clamp(totalScore, 0f, 100f);
        }

        /// <summary>
        /// Calcule la capacité horaire théorique
        /// </summary>
        public int CalculateHourlyCapacity(int passengersPerTrain, float cycleDuration)
        {
            if (cycleDuration <= 0) return 0;
            
            int cyclesPerHour = Mathf.FloorToInt(3600f / cycleDuration);
            return numberOfTrains * passengersPerTrain * cyclesPerHour;
        }

        /// <summary>
        /// Vérifie si toutes les technologies requises sont disponibles
        /// </summary>
        public bool AreRequirementsMet(List<TechnologyData> unlockedTechnologies)
        {
            foreach (var requiredTech in requiredTechnologies)
            {
                if (requiredTech != null && !unlockedTechnologies.Contains(requiredTech))
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// Calcule le bonus de synergie avec les technologies utilisées
        /// </summary>
        public float CalculateSynergyBonus(List<TechnologyData> usedTechnologies)
        {
            float bonus = 0f;
            
            foreach (var tech in usedTechnologies)
            {
                if (recommendedTechnologies.Contains(tech))
                {
                    bonus += 0.15f; // +15% par technologie recommandée
                }
                
                if (incompatibleTechnologies.Contains(tech))
                {
                    bonus -= 0.30f; // -30% par technologie incompatible
                }
            }
            
            return Mathf.Clamp(bonus, -0.5f, 1.0f); // Entre -50% et +100%
        }

        /// <summary>
        /// Vérifie si ce coaster peut être construit dans une région donnée
        /// </summary>
        public bool IsAllowedInRegion(Region region)
        {
            return !bannedRegions.Contains(region);
        }

        /// <summary>
        /// Retourne une description formatée des stats du coaster
        /// </summary>
        public string GetFormattedStats()
        {
            return $"{coasterName}\n" +
                   $"Type: {coasterType}\n" +
                   $"Sensations: {thrillLevel}/10\n" +
                   $"Excitation: {excitementLevel}/10\n" +
                   $"Vitesse max: {maxSpeed} km/h\n" +
                   $"Durée: {rideDuration}s\n" +
                   $"Coût de base: {baseProductionCost:N0}€";
        }

#if UNITY_EDITOR
        /// <summary>
        /// Validation des données dans l'éditeur
        /// </summary>
        private void OnValidate()
        {
            // S'assurer que les valeurs min ne dépassent pas les max
            if (minTrackLength > maxTrackLength)
                maxTrackLength = minTrackLength;
            
            if (minInversions > maxInversions)
                maxInversions = minInversions;
            
            if (minCapacityPerTrain > maxCapacityPerTrain)
                maxCapacityPerTrain = minCapacityPerTrain;
            
            // S'assurer que le nom n'est pas vide
            if (string.IsNullOrEmpty(coasterName))
                coasterName = "Unnamed Coaster";
        }
#endif
    }
}
