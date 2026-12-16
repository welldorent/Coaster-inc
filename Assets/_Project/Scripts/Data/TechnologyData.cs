using UnityEngine;
using System.Collections.Generic;

namespace CoasterInc.Data
{
    /// <summary>
    /// ScriptableObject définissant une technologie déblocable
    /// Utilisé pour l'arbre de compétences et le système de R&D
    /// </summary>
    [CreateAssetMenu(fileName = "Tech_New", menuName = "Coaster Inc/Data/Technology", order = 2)]
    public class TechnologyData : ScriptableObject
    {
        [Header("=== INFORMATIONS GÉNÉRALES ===")]

        [Tooltip("Identifiant unique (utilisé par les fichiers JSON et les sauvegardes)")]
        public string id = "";

        [Tooltip("Option à cocher lors de la conception (élément, thème…) ; sinon appliquée automatiquement")]
        public bool isOptional = false;

        [Tooltip("Débloquée gratuitement en début de partie")]
        public bool unlockedAtStart = false;

        [Tooltip("Nombre d'inversions supplémentaires permises par cette technologie")]
        [Range(0, 7)]
        public int inversionsBonus = 0;

        [Tooltip("Part du progrès de hauteur maximale apportée (D63, voir CalculationSystem.SizeCaps)")]
        public float heightShare = 0f;

        [Tooltip("Part du progrès de longueur maximale apportée (D63)")]
        public float lengthShare = 0f;

        [Tooltip("Système de lancement : vitesse (km/h) atteinte sans l'aide de la hauteur (D64) ; 0 = pas un lancement")]
        public float launchSpeed = 0f;

        /// <summary>Système de lancement : à choisir pour une attraction (un seul), jamais appliqué d'office</summary>
        public bool IsLaunch => launchSpeed > 0f;

        [Tooltip("Nom de la technologie")]
        public string technologyName = "Nouvelle Technologie";
        
        [Tooltip("Description détaillée")]
        [TextArea(3, 5)]
        public string description = "";
        
        [Tooltip("Catégorie de technologie")]
        public TechnologyCategory category = TechnologyCategory.Speed;
        
        [Tooltip("Niveau de difficulté")]
        public TechnologyDifficulty difficulty = TechnologyDifficulty.Basic;
        
        [Tooltip("Icône de la technologie")]
        public Sprite icon;

        // ===================================================================
        // DÉBLOCAGE & DISPONIBILITÉ
        // ===================================================================
        
        [Header("=== DÉBLOCAGE ===")]
        
        [Tooltip("Année de disponibilité historique (0 = disponible dès le début)")]
        public int availableFromYear = 1950;
        
        [Tooltip("Technologies prérequises (doivent être débloquées avant)")]
        public List<TechnologyData> prerequisites = new List<TechnologyData>();

        [Tooltip("Brevets (découvertes généralistes) exploités : ils doivent avoir été découverts, par le joueur ou par la concurrence ; si la concurrence les détient encore, la recherche paie une redevance")]
        public List<PatentData> requiredPatents = new List<PatentData>();
        
        [Tooltip("Niveau de réputation minimum requis")]
        [Range(0, 100)]
        public float minimumReputation = 0f;
        
        [Tooltip("Obsolète depuis D37 : les brevets sont des PatentData distincts")]
        public bool isPatent = false;
        
        [Tooltip("Obsolète depuis D37")]
        public int patentDurationYears = 5;

        // ===================================================================
        // COÛTS DE RECHERCHE
        // ===================================================================
        
        [Header("=== RECHERCHE ===")]
        
        [Tooltip("Coût de recherche (€)")]
        public float researchCost = 5000f;
        
        [Tooltip("Temps de recherche de base (jours)")]
        [Range(7, 365)]
        public int researchTimeDays = 30;
        
        [Tooltip("Nombre de chercheurs minimum requis")]
        [Range(1, 10)]
        public int minimumResearchers = 1;
        
        [Tooltip("Bonus de vitesse par chercheur supplémentaire (%)")]
        [Range(0f, 0.5f)]
        public float researchSpeedBonus = 0.15f;

        // ===================================================================
        // COÛTS D'IMPLÉMENTATION
        // ===================================================================
        
        [Header("=== IMPLÉMENTATION ===")]
        
        [Tooltip("Coût d'implémentation sur un coaster (€)")]
        public float implementationCost = 1000f;
        
        [Tooltip("Temps d'implémentation supplémentaire (jours)")]
        [Range(0, 60)]
        public int implementationTimeDays = 7;
        
        [Tooltip("Multiplicateur de coût d'implémentation (1.0 = normal)")]
        [Range(0.5f, 5.0f)]
        public float costMultiplier = 1.0f;

        // ===================================================================
        // EFFETS & BONUS
        // ===================================================================
        
        [Header("=== EFFETS ===")]
        
        [Tooltip("Bonus de vitesse max (km/h) si applicable")]
        public float speedBonus = 0f;
        
        [Tooltip("Bonus de capacité horaire (%)")]
        [Range(0f, 1.0f)]
        public float capacityBonus = 0f;
        
        [Tooltip("Réduction de maintenance (%)")]
        [Range(0f, 0.5f)]
        public float maintenanceReduction = 0f;
        
        [Tooltip("Bonus de plaisir client (0-10 points)")]
        [Range(0f, 10f)]
        public float pleasureBonus = 0f;
        
        [Tooltip("Bonus d'innovation (0-20 points)")]
        [Range(0f, 20f)]
        public float innovationBonus = 5f;
        
        [Tooltip("Réduction du temps de production (%)")]
        [Range(0f, 0.5f)]
        public float productionTimeReduction = 0f;

        // ===================================================================
        // COMPATIBILITÉS
        // ===================================================================
        
        [Header("=== COMPATIBILITÉS ===")]
        
        [Tooltip("Types de coasters compatibles (vide = tous)")]
        public List<CoasterType> compatibleCoasterTypes = new List<CoasterType>();
        
        [Tooltip("Technologies synergiques (bonus si utilisées ensemble)")]
        public List<TechnologyData> synergyTechnologies = new List<TechnologyData>();
        
        [Tooltip("Technologies incompatibles (malus si utilisées ensemble)")]
        public List<TechnologyData> incompatibleTechnologies = new List<TechnologyData>();
        
        [Tooltip("Bonus de synergie (%) si technologie synergique utilisée")]
        [Range(0f, 0.5f)]
        public float synergyBonus = 0.1f;

        // ===================================================================
        // HISTORIQUE & CONTEXTE
        // ===================================================================
        
        [Header("=== HISTORIQUE ===")]
        
        [Tooltip("Nom du premier coaster réel ayant utilisé cette technologie")]
        public string historicalFirstCoaster = "";
        
        [Tooltip("Année de la première utilisation réelle")]
        public int historicalFirstYear = 0;
        
        [Tooltip("Anecdote ou contexte historique")]
        [TextArea(2, 4)]
        public string historicalNote = "";

        // ===================================================================
        // MÉTHODES UTILITAIRES
        // ===================================================================
        
        /// <summary>
        /// Vérifie si tous les prérequis sont débloqués
        /// </summary>
        public bool ArePrerequisitesMet(List<TechnologyData> unlockedTechnologies, float currentReputation)
        {
            // Vérifier la réputation
            if (currentReputation < minimumReputation)
                return false;
            
            // Vérifier les prérequis technologiques
            foreach (var prereq in prerequisites)
            {
                if (prereq != null && !unlockedTechnologies.Contains(prereq))
                    return false;
            }
            
            return true;
        }

        /// <summary>
        /// Vérifie si cette technologie est disponible pour l'année en cours
        /// </summary>
        public bool IsAvailableForYear(int currentYear)
        {
            return currentYear >= availableFromYear;
        }

        /// <summary>
        /// Calcule le temps de recherche réel en fonction du nombre de chercheurs
        /// </summary>
        public int CalculateActualResearchTime(int numberOfResearchers)
        {
            if (numberOfResearchers < minimumResearchers)
                return int.MaxValue; // Impossible sans chercheurs minimum
            
            int extraResearchers = numberOfResearchers - minimumResearchers;
            float speedBonus = extraResearchers * researchSpeedBonus;
            float timeReduction = 1f - Mathf.Clamp(speedBonus, 0f, 0.75f); // Max 75% de réduction
            
            return Mathf.CeilToInt(researchTimeDays * timeReduction);
        }

        /// <summary>
        /// Calcule le coût total de recherche (peut être modifié par difficulté)
        /// </summary>
        public float CalculateTotalResearchCost()
        {
            float cost = researchCost;
            
            // Ajustement selon la difficulté
            switch (difficulty)
            {
                case TechnologyDifficulty.Basic:
                    cost *= 1.0f;
                    break;
                case TechnologyDifficulty.Intermediate:
                    cost *= 1.5f;
                    break;
                case TechnologyDifficulty.Advanced:
                    cost *= 2.5f;
                    break;
                case TechnologyDifficulty.Expert:
                    cost *= 4.0f;
                    break;
            }
            
            return cost;
        }

        /// <summary>
        /// Vérifie si cette technologie est compatible avec un type de coaster
        /// </summary>
        public bool IsCompatibleWith(CoasterType coasterType)
        {
            // Si la liste est vide, compatible avec tous
            if (compatibleCoasterTypes == null || compatibleCoasterTypes.Count == 0)
                return true;
            
            return compatibleCoasterTypes.Contains(coasterType);
        }

        /// <summary>
        /// Calcule le bonus total apporté par cette technologie
        /// </summary>
        public float CalculateTotalBonus(List<TechnologyData> otherTechnologies = null)
        {
            float totalBonus = innovationBonus;
            
            // Ajouter le bonus de plaisir
            totalBonus += pleasureBonus;
            
            // Vérifier les synergies si d'autres technologies sont fournies
            if (otherTechnologies != null)
            {
                foreach (var tech in otherTechnologies)
                {
                    if (synergyTechnologies.Contains(tech))
                    {
                        totalBonus *= (1f + synergyBonus); // Appliquer le bonus de synergie
                    }
                    
                    if (incompatibleTechnologies.Contains(tech))
                    {
                        totalBonus *= 0.7f; // -30% si incompatible
                    }
                }
            }
            
            return totalBonus;
        }

        /// <summary>
        /// Retourne une chaîne formatée des effets de la technologie
        /// </summary>
        public string GetFormattedEffects()
        {
            var effects = new System.Text.StringBuilder();
            effects.AppendLine($"<b>{technologyName}</b>");
            effects.AppendLine($"Catégorie: {category}");
            
            if (speedBonus > 0)
                effects.AppendLine($"• Vitesse +{speedBonus} km/h");
            
            if (capacityBonus > 0)
                effects.AppendLine($"• Capacité +{capacityBonus * 100:F0}%");
            
            if (maintenanceReduction > 0)
                effects.AppendLine($"• Maintenance -{maintenanceReduction * 100:F0}%");
            
            if (pleasureBonus > 0)
                effects.AppendLine($"• Plaisir +{pleasureBonus:F1}");
            
            if (innovationBonus > 0)
                effects.AppendLine($"• Innovation +{innovationBonus:F1}");
            
            if (productionTimeReduction > 0)
                effects.AppendLine($"• Production -{productionTimeReduction * 100:F0}%");
            
            return effects.ToString();
        }

        /// <summary>
        /// Retourne une description des prérequis
        /// </summary>
        public string GetPrerequisitesDescription()
        {
            if (prerequisites.Count == 0 && minimumReputation <= 0)
                return "Aucun prérequis";
            
            var desc = new System.Text.StringBuilder();
            
            if (minimumReputation > 0)
                desc.AppendLine($"• Réputation minimum: {minimumReputation:F0}");
            
            if (prerequisites.Count > 0)
            {
                desc.AppendLine("• Technologies requises:");
                foreach (var prereq in prerequisites)
                {
                    if (prereq != null)
                        desc.AppendLine($"  - {prereq.technologyName}");
                }
            }
            
            return desc.ToString();
        }

#if UNITY_EDITOR
        /// <summary>
        /// Validation des données dans l'éditeur
        /// </summary>
        private void OnValidate()
        {
            // S'assurer que le nom n'est pas vide
            if (string.IsNullOrEmpty(technologyName))
                technologyName = "Unnamed Technology";
            
            // S'assurer que les coûts sont positifs
            if (researchCost < 0)
                researchCost = 0;
            
            if (implementationCost < 0)
                implementationCost = 0;
            
            // Vérifier les références circulaires dans les prérequis
            if (prerequisites.Contains(this))
            {
                Debug.LogWarning($"Technologie {technologyName}: référence circulaire détectée dans les prérequis!");
                prerequisites.Remove(this);
            }
        }
#endif
    }
}
