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
    /// - guideline : ligne directrice = salariés requis, un point tous les 1/pointsPerMonth mois théoriques ;
    /// - staff : salariés affectés par le joueur ;
    /// - progress : mois théoriques accomplis. Il avance à vitesse normale si l'effectif atteint la ligne
    ///   directrice, proportionnellement moins vite en sous-effectif (moitié des salariés = moitié de la vitesse),
    ///   jamais plus vite en sur-effectif ;
    /// - trace : courbe de charge réelle (mois théorique, salariés) dessinée sur le graphique.
    /// </summary>
    [Serializable]
    public class AxisState
    {
        public int staff;
        public float progress;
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
        private const float THEMING_OPTION_WEIGHT = 0.8f;     // la thématisation est cochée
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
                foreach (string id in design.optionTechIds) h = h * 31 + id.GetHashCode();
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
            float scale = GameConstants.GUIDELINE_BASE_STAFF + GameConstants.GUIDELINE_STAFF_PER_DIFFICULTY * plan.difficulty;
            float noise = GameConstants.GUIDELINE_NOISE_PER_DIFFICULTY * plan.difficulty;

            float speedRatio = stats.speedCap > 0f ? Mathf.Clamp01(design.maxSpeed / stats.speedCap) : 0f;
            float invRatio = stats.inversionCap > 0 ? Mathf.Clamp01((float)design.inversions / stats.inversionCap) : 0f;
            float lengthRatio = stats.maxLength > stats.minLength ? Mathf.InverseLerp(stats.minLength, stats.maxLength, design.trackLength) : 0.5f;
            bool themed = design.optionTechIds.Contains("theming");

            float[] weights =
            {
                0.9f + 0.4f * speedRatio + 0.3f * lengthRatio,                                       // ingénierie
                0.5f + (themed ? THEMING_OPTION_WEIGHT : 0f) + OPTION_WEIGHT * design.optionTechIds.Count, // thématisation
                0.6f + 0.5f * invRatio + 0.3f * speedRatio                                            // sécurité
            };

            int count = plan.months * plan.pointsPerMonth + 1;
            for (int a = 0; a < AXIS_COUNT; a++)
            {
                var points = new List<float>(count);
                for (int i = 0; i < count; i++)
                {
                    float u = count > 1 ? (float)i / (count - 1) : 0f;
                    float jitter = ((float)rng.NextDouble() * 2f - 1f) * noise;
                    float value = scale * weights[a] * Profile(Axes[a], u) + jitter;
                    points.Add(Mathf.Clamp(value, GameConstants.GUIDELINE_MIN_STAFF, GameConstants.GUIDELINE_MAX_STAFF));
                }
                plan.guidelines[a] = points;
            }
            return plan;
        }

        /// <summary>Forme du besoin dans le temps : l'ingénierie d'abord, la thématisation au milieu, la sécurité à la fin</summary>
        private static float Profile(ProductionAxis axis, float u) => axis switch
        {
            ProductionAxis.Engineering => 1f - 0.6f * u,
            ProductionAxis.Theming     => 0.35f + 0.65f * Mathf.Exp(-Mathf.Pow((u - 0.6f) / 0.25f, 2f)),
            _                          => 0.3f + 0.7f * u
        };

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

        /// <summary>Vitesse d'avancement (0 à 1) : normale si l'effectif suffit, proportionnelle au déficit sinon</summary>
        public static float Speed(int staff, float target) =>
            target <= 0f ? 1f : Mathf.Clamp01(staff / target);

        /// <summary>Précision (0 à 1) d'un effectif par rapport à la ligne directrice</summary>
        public static float Accuracy(int staff, float target)
        {
            float gap = Mathf.Abs(staff - target) - GameConstants.GUIDELINE_TOLERANCE;
            return gap <= 0f ? 1f : Mathf.Clamp01(1f - gap / Mathf.Max(1f, target));
        }

        /// <summary>Bugs générés par mois pour un écart à la ligne directrice (hors tolérance)</summary>
        public static float BugRate(int staff, float target)
        {
            float diff = staff - target;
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
