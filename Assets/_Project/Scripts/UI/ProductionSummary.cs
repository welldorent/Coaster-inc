using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using CoasterInc.Core;
using CoasterInc.Systems;

namespace CoasterInc.UI
{
    // =======================================================================
    // RÉSUMÉ EN DIRECT D'UN PROJET (étoiles de qualité, série parfaite, bugs, livraison)
    // =======================================================================

    /// <summary>
    /// Résumé ludique d'un projet, mis à jour à chaque image : étoiles de qualité estimée (sur 5),
    /// série parfaite en cours (tous les axes alignés, sans bug), chiffres clés, et bouton Livrer quand c'est prêt.
    /// </summary>
    public class ProductionSummary : MonoBehaviour
    {
        private static readonly Color StarOff = new Color32(0xDD, 0xD7, 0xCE, 0xFF);
        private const float STAR_RADIUS = 17f;

        private CoasterProject project;
        private TextMeshProUGUI starsLabel, streakText, text;
        private CurveGraphic stars;
        private RectTransform starsBox;
        private GameObject deliverButton;
        private float lastStars = -1f;
        private int lastStreakStep;

        public static ProductionSummary Create(Transform parent, CoasterProject project, Action onDeliver)
        {
            RectTransform box = UIFactory.CreateCard(parent);
            var layout = box.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 10, 10);
            layout.spacing = 6f;
            ProductionSummary s = box.gameObject.AddComponent<ProductionSummary>();
            s.project = project;

            // Étoiles de qualité estimée
            s.starsLabel = UIFactory.CreateText(box, "Qualité estimée", 18f, UIFactory.TextMuted);
            s.starsBox = UIFactory.CreateRect(box, "Stars");
            UIFactory.SetHeight(s.starsBox, STAR_RADIUS * 2f + 6f);
            s.stars = CurveGraphic.Create(s.starsBox);

            // Série parfaite
            s.streakText = UIFactory.CreateText(box, "", 20f, UIFactory.TextMain, bold: true);
            s.streakText.textWrappingMode = TextWrappingModes.NoWrap;

            s.text = UIFactory.CreateText(box, "", 18f, UIFactory.TextMain);
            Button b = UIFactory.CreateButton(box, "Livrer", () => onDeliver?.Invoke(), UIFactory.Success, 60f, fontSize: 24f);
            s.deliverButton = b.gameObject;
            return s;
        }

        private void Update()
        {
            if (project == null || text == null) return;
            CoasterManager cm = GameManager.Coasters;

            // Étoiles (redessinées seulement si la note change)
            float value = project.Stars;
            if (!Mathf.Approximately(value, lastStars) && starsBox.rect.width > 10f)
            {
                if (lastStars >= 0f && value > lastStars) UIEffects.Pulse(starsBox, 0.12f);
                lastStars = value;
                stars.Clear();
                stars.Stars(new Vector2(2f, starsBox.rect.height * 0.5f), STAR_RADIUS, value, UIFactory.Gold, StarOff);
                stars.Commit();
            }
            starsLabel.text = $"Qualité estimée : <b>{project.EstimatedQuality * 100f:F0} %</b>";

            // Série parfaite : une petite fête à chaque mois complet
            if (project.IsReady)
                streakText.text = project.bestStreak >= GameConstants.PERFECT_STREAK_SHOW
                    ? $"<color=#E09F00>Meilleure série : {project.bestStreak:0.0} mois</color>" : "";
            else if (project.streak >= GameConstants.PERFECT_STREAK_SHOW)
                streakText.text = $"<color=#E09F00>Série parfaite : {project.streak:0.0} mois !</color>";
            else
                streakText.text = project.bestStreak >= GameConstants.PERFECT_STREAK_SHOW
                    ? $"<color=#7A7F91>Record de série : {project.bestStreak:0.0} mois</color>" : "<color=#7A7F91>Série parfaite : alignez tout, sans bug</color>";
            int step = Mathf.FloorToInt(project.streak);
            if (step > lastStreakStep && step >= 1)
            {
                UIEffects.Pulse(streakText.rectTransform, 0.2f);
                AudioManager.Play(Sfx.Coin);
            }
            lastStreakStep = step;

            string polish = project.Polish > 0.0005f ? $" · peaufinage <color=#E09F00>+{project.Polish * 100f:0.0} %</color>" : "";
            text.text =
                $"Salariés libres : <b>{cm.FreeStaff}</b> / {cm.TotalStaff}\n" +
                $"Avancement <b>{project.Progress * 100f:F0} %</b> · {project.monthsElapsed}/{project.monthsTotal} mois\n" +
                $"Alignement <b>{project.Alignment * 100f:F0} %</b>{polish}\n" +
                $"<color=#E63946>Bugs : <b>{project.defects}</b></color>" + (project.defectsFixed > 0 ? $" · {project.defectsFixed} corrigé(s)" : "") +
                (project.IsReady ? "\n<color=#2A9D8F><b>Prêt à livrer !</b></color>" : "");
            deliverButton.SetActive(project.IsReady);
        }
    }
}
