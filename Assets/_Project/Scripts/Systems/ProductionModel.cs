using System;
using System.Collections.Generic;
using UnityEngine;
using CoasterInc.Data;

namespace CoasterInc.Systems
{
    /// <summary>
    /// État d'un axe de travail (Ingénierie et structure, Thématisation et décors, Sécurité et automatisation)
    /// pendant la production d'un projet (D50).
    ///
    /// - guideline : ligne directrice = charge requise (en « salariés moyens »), un point tous les 1/pointsPerMonth mois théoriques ;
    /// - staffIds / force : salariés affectés par le joueur et charge fournie (somme de leurs compétences sur l'axe) ;
    /// - progress : mois théoriques accomplis. Il avance à vitesse normale si la charge suit la ligne directrice,
    ///   moins vite en sous-effectif, jamais plus vite en sur-effectif ;
    /// - trace : courbe de charge réelle (mois théorique, charge) dessinée sur le graphique.
    /// </summary>
    [Serializable]
    public class AxisState
    {
        public List<int> staffIds = new List<int>();
        public float force;
        public float progress;

        public int StaffCount => staffIds.Count;

        [Tooltip("Peaufinage : gain de qualité obtenu après l'objectif de l'axe (0 à AXIS_POLISH_MAX)")]
        public float polish;

        /// <summary>Objectif de l'axe atteint (sa durée théorique est accomplie)</summary>
        public bool IsDone(int monthsTotal) => progress >= monthsTotal;
        public List<float> guideline = new List<float>();
        public List<Vector2> trace = new List<Vector2>();

        [Tooltip("Mois théoriques où un bug est apparu (marqueurs du graphique)")]
        public List<float> bugMarks = new List<float>();

        [Tooltip("Somme de la précision (0 à 1) pondérée par le temps passé")]
        public float alignmentSum;
        public float alignmentTime;

        /// <summary>Part du temps passé dans la zone de tolérance (1 = parfait)</summary>
        public float Alignment => alignmentTime > 0f ? alignmentSum / alignmentTime : 1f;
    }

    /// <summary>Planning d'un projet : difficulté technique, durée théorique et lignes directrices des 3 axes</summary>
    public class ProductionPlanning
    {
        public int difficulty;
        public int months;
        public int pointsPerMonth;
        public List<float>[] guidelines = new List<float>[ProductionModel.AXIS_COUNT];
    }

    /// <summary>
    /// Règles de la production à trois axes (classe sans état) : génération du planning,
    /// lecture de la ligne directrice, vitesse et bugs selon l'écart à la ligne directrice.
    /// </summary>
    public static class ProductionModel
    {
        public const int AXIS_COUNT = 3;

        /// <summary>Axes dans l'ordre d'affichage</summary>
        public static readonly ProductionAxis[] Axes = { ProductionAxis.Engineering, ProductionAxis.Theming, ProductionAxis.Safety };

        // Poids des axes (avant profil) et forme du profil dans le temps (u = avancement de 0 à 1)
        private const float DECOR_BASE_WEIGHT = 0.25f;        // thématisation sans décors
        private const float DECOR_WEIGHT_PER_LEVEL = 0.3f;    // par niveau de décors
        private const float AUTOMATION_BASE_WEIGHT = 0.45f;   // automatisation manuelle
        private const float AUTOMATION_WEIGHT_PER_LEVEL = 0.25f;
        private const float OPTION_WEIGHT = 0.1f;             // par option de conception

        public static string AxisName(ProductionAxis axis) => axis switch
        {
            ProductionAxis.Engineering => "Ingénierie & structure",
            ProductionAxis.Theming     => "Thématisation & décors",
            _                          => "Sécurité & automatisation"
        };

        public static string DifficultyName(int difficulty) => difficulty switch
        {
            1 => "simple",
            2 => "modérée",
            3 => "exigeante",
            4 => "difficile",
            _ => "très technique"
        };

        /// <summary>
        /// Difficulté technique (1 à 5), distincte de la durée : vitesse proche du maximum, inversions,
        /// nombre d'options, exigence du client. Elle règle la hauteur de la ligne directrice et la façon
        /// dont elle varie au cours du mois.
        /// </summary>
        public static int ComputeDifficulty(CoasterDesign design, CoasterStats stats, Contract contract)
        {
            float speedRatio = stats.speedCap > 0f ? Mathf.Clamp01(design.maxSpeed / stats.speedCap) : 0f;
            float invRatio = stats.inversionCap > 0 ? Mathf.Clamp01((float)design.inversions / stats.inversionCap) : 0f;
            float score = speedRatio * speedRatio * 1.5f + invRatio * 1.2f + design.optionTechIds.Count * 0.3f
                        + Mathf.Max(0, design.decorLevel - 1) * 0.3f + Mathf.Max(0, design.automationLevel - 1) * 0.3f
                        + (contract != null ? (int)contract.difficulty * 0.5f : 0f);
            return Mathf.Clamp(1 + Mathf.RoundToInt(score), 1, GameConstants.MAX_TECH_DIFFICULTY);
        }

        /// <summary>Points de ligne directrice par mois : 1 (ligne calme) à 4 (elle bouge en cours de mois)</summary>
        public static int PointsPerMonth(int difficulty) => Mathf.Clamp(difficulty - 1, 1, 4);

        /// <summary>Graine déterministe : l'aperçu de l'Atelier et le projet lancé ont le même planning</summary>
        public static int Seed(CoasterDesign design, int contractId)
        {
            unchecked
            {
                int h = 17;
                h = h * 31 + contractId;
                h = h * 31 + (design.coasterId ?? "").GetHashCode();
                h = h * 31 + Mathf.RoundToInt(design.trackLength);
                h = h * 31 + Mathf.RoundToInt(design.maxSpeed);
                h = h * 31 + design.inversions;
                h = h * 31 + Mathf.RoundToInt(design.height);
                foreach (string id in design.optionTechIds) h = h * 31 + id.GetHashCode();
                h = h * 31 + design.decorLevel;
                h = h * 31 + design.automationLevel;
                return h;
            }
        }

        /// <summary>Génère le planning complet d'un plan</summary>
        public static ProductionPlanning BuildPlanning(CoasterDesign design, CoasterStats stats, Contract contract)
        {
            var plan = new ProductionPlanning
            {
                difficulty = ComputeDifficulty(design, stats, contract),
                months = Mathf.Max(1, stats.buildMonths)
            };
            plan.pointsPerMonth = PointsPerMonth(plan.difficulty);

            var rng = new System.Random(Seed(design, contract != null ? contract.id : -1));
            float peak = GameConstants.GUIDELINE_PEAK_BASE + GameConstants.GUIDELINE_PEAK_PER_DIFFICULTY * (plan.difficulty - 1);
            float width = GameConstants.GUIDELINE_WIDTH_BASE + GameConstants.GUIDELINE_WIDTH_PER_DIFFICULTY * plan.difficulty;
            float noise = GameConstants.GUIDELINE_NOISE_PER_DIFFICULTY * plan.difficulty;

            float speedRatio = stats.speedCap > 0f ? Mathf.Clamp01(design.maxSpeed / stats.speedCap) : 0f;
            float invRatio = stats.inversionCap > 0 ? Mathf.Clamp01((float)design.inversions / stats.inversionCap) : 0f;
            float lengthRatio = stats.maxLength > stats.minLength ? Mathf.InverseLerp(stats.minLength, stats.maxLength, design.trackLength) : 0.5f;
            float heightRatio = stats.maxHeight > stats.minHeight ? Mathf.InverseLerp(stats.minHeight, stats.maxHeight, design.height) : 0f;
            // Charge de chaque compétence selon les réglages de la Planification (D61) : plus un réglage est
            // ambitieux, plus il faut de compétences cumulées sur l'axe correspondant
            float[] weights =
            {
                0.7f + 0.35f * speedRatio + 0.25f * lengthRatio + 0.15f * heightRatio + 0.3f * invRatio + OPTION_WEIGHT * design.optionTechIds.Count, // ingénierie
                DECOR_BASE_WEIGHT + DECOR_WEIGHT_PER_LEVEL * design.decorLevel,                                                // thématisation
                AUTOMATION_BASE_WEIGHT + AUTOMATION_WEIGHT_PER_LEVEL * design.automationLevel + 0.15f * invRatio              // automatisation
            };

            // Profil du type d'attraction : un parcours scénique demande surtout de la thématisation (D55)
            CoasterData type = GameDatabase.GetCoaster(design.coasterId);
            if (type != null && type.axisWeights != null && type.axisWeights.Length == AXIS_COUNT)
                for (int a = 0; a < AXIS_COUNT; a++) weights[a] *= type.axisWeights[a];

            int count = plan.months * plan.pointsPerMonth + 1;
            for (int a = 0; a < AXIS_COUNT; a++)
            {
                var points = new List<float>(count);
                for (int i = 0; i < count; i++)
                {
                    float u = count > 1 ? (float)i / (count - 1) : 0f;
                    float jitter = ((float)rng.NextDouble() * 2f - 1f) * noise;
                    float value = peak * weights[a] * Profile(Axes[a], u, width);
                    value = value < GameConstants.GUIDELINE_IDLE ? 0f : Mathf.Max(GameConstants.GUIDELINE_IDLE, value + jitter);
                    points.Add(Mathf.Min(value, GameConstants.GUIDELINE_MAX_STAFF));
                }
                plan.guidelines[a] = points;
            }
            return plan;
        }

        /// <summary>
        /// Forme du besoin dans le temps (u de 0 à 1) : l'ingénierie d'abord, la thématisation au milieu,
        /// la sécurité à la fin. Sur un projet simple, les pics se suivent (un seul salarié peut passer
        /// d'un axe à l'autre) ; sur un projet technique, ils s'élargissent et se chevauchent.
        /// </summary>
        private static float Profile(ProductionAxis axis, float u, float width)
        {
            switch (axis)
            {
                case ProductionAxis.Engineering: return u <= 0.25f ? 1f : Bell(u, 0.25f, width);
                case ProductionAxis.Theming:     return Bell(u, 0.55f, width);
                default:                         return u >= 0.8f ? 1f : Bell(u, 0.8f, width);
            }
        }

        private static float Bell(float u, float center, float width) => Mathf.Exp(-Mathf.Pow((u - center) / width, 2f));

        /// <summary>Salariés requis au mois théorique « month » (interpolation douce entre les points)</summary>
        public static float Target(List<float> guideline, int pointsPerMonth, float month)
        {
            if (guideline == null || guideline.Count == 0) return 0f;
            float x = Mathf.Max(0f, month * pointsPerMonth);
            int i = Mathf.Min(Mathf.FloorToInt(x), guideline.Count - 1);
            int j = Mathf.Min(i + 1, guideline.Count - 1);
            float t = x - i;
            t = (1f - Mathf.Cos(t * Mathf.PI)) * 0.5f;
            return Mathf.Lerp(guideline[i], guideline[j], t);
        }

        /// <summary>L'axe est bloqué : personne dessus alors que la ligne directrice demande du monde (hors tolérance)</summary>
        public static bool IsStalled(float force, float target) =>
            force <= 0f && target > GameConstants.GUIDELINE_TOLERANCE;

        /// <summary>
        /// Vitesse d'avancement (0 à 1) : normale dans la tolérance et en sur-effectif ; en sous-effectif,
        /// proportionnelle à la charge fournie (tolérance comprise, pour rester continue) ; 0 si l'axe est bloqué.
        /// </summary>
        public static float Speed(float force, float target)
        {
            if (IsStalled(force, target)) return 0f;
            if (target <= 0f || force + GameConstants.GUIDELINE_TOLERANCE >= target) return 1f;
            return Mathf.Clamp01((force + GameConstants.GUIDELINE_TOLERANCE) / target);
        }

        /// <summary>Précision (0 à 1) d'une charge par rapport à la ligne directrice</summary>
        public static float Accuracy(float force, float target)
        {
            float gap = Mathf.Abs(force - target) - GameConstants.GUIDELINE_TOLERANCE;
            return gap <= 0f ? 1f : Mathf.Clamp01(1f - gap / Mathf.Max(1f, target));
        }

        /// <summary>Bugs générés par mois pour un écart à la ligne directrice (hors tolérance)</summary>
        public static float BugRate(float force, float target)
        {
            if (IsStalled(force, target)) return 0f;      // personne ne travaille : pas de bug, seulement du retard
            float diff = force - target;
            float gap = Mathf.Abs(diff) - GameConstants.GUIDELINE_TOLERANCE;
            if (gap <= 0f) return 0f;
            return gap * (diff > 0f ? GameConstants.BUGS_PER_EXTRA_STAFF_MONTH : GameConstants.BUGS_PER_MISSING_STAFF_MONTH);
        }

        /// <summary>Réduction des bugs apportée par les technologies de sécurité et de freinage du plan (0 à MAX_DEFECT_REDUCTION)</summary>
        public static float Reliability(IEnumerable<string> appliedTechIds)
        {
            float reliability = 0f;
            foreach (string id in appliedTechIds)
            {
                TechnologyData t = GameDatabase.GetTechnology(id);
                if (t == null) continue;
                if (t.category == TechnologyCategory.Safety || t.category == TechnologyCategory.Braking)
                    reliability += GameConstants.DEFECT_REDUCTION_PER_SAFETY_TECH;
                reliability += t.maintenanceReduction;
            }
            return Mathf.Min(reliability, GameConstants.MAX_DEFECT_REDUCTION);
        }

        /// <summary>Effectif maximal demandé par un axe sur tout le projet (échelle des graphiques)</summary>
        public static float PeakStaff(List<float> guideline)
        {
            float max = 0f;
            if (guideline != null) foreach (float v in guideline) max = Mathf.Max(max, v);
            return max;
        }
    }
}
