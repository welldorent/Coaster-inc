using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using CoasterInc.Core;
using CoasterInc.Systems;

namespace CoasterInc.UI
{
    // =======================================================================
    // BARRE DE RÉSUMÉ D'UN PROJET (qualité en étoiles, avancement, bugs, livraison)
    // =======================================================================

    /// <summary>
    /// Barre compacte en haut de l'écran Production, mise à jour à chaque image : qualité estimée
    /// (étoiles sur 5 et pourcentage), avancement (barre et mois), bugs, et bouton Livrer quand c'est prêt.
    /// </summary>
    public class ProductionSummary : MonoBehaviour
    {
        public const float BAR_HEIGHT = 64f;
        private static readonly Color StarOff = new Color32(0xDD, 0xD7, 0xCE, 0xFF);
        private const float STAR_RADIUS = 13f;
        private const float STARS_WIDTH = STAR_RADIUS * 2.2f * 5f;

        private CoasterProject project;
        private TextMeshProUGUI qualityText, progressText, bugsText;
        private RectTransform progressFill;
        private CurveGraphic stars;
        private RectTransform starsBox, bugsBox;
        private GameObject deliverButton;
        private float lastStars = -1f;
        private int lastBugs = -1;

        public static ProductionSummary Create(Transform parent, CoasterProject project, Action onDeliver)
        {
            RectTransform bar = UIFactory.CreateCard(parent);
            UIFactory.SetHeight(bar, BAR_HEIGHT);
            DestroyImmediate(bar.GetComponent<VerticalLayoutGroup>());
            var h = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.padding = new RectOffset(16, 10, 6, 6);
            h.spacing = 18f;
            h.childAlignment = TextAnchor.MiddleLeft;
            h.childControlWidth = h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = true;

            ProductionSummary s = bar.gameObject.AddComponent<ProductionSummary>();
            s.project = project;

            // Qualité : étoiles + pourcentage
            s.starsBox = UIFactory.CreateRect(bar, "Stars");
            UIFactory.SetWidth(s.starsBox, STARS_WIDTH + 4f);
            s.stars = CurveGraphic.Create(s.starsBox);
            s.qualityText = Label(bar, 150f, 0f);

            // Avancement : texte + barre fine
            RectTransform progress = UIFactory.CreateRect(bar, "Progress");
            UIFactory.AddVertical(progress.gameObject, 2f, new RectOffset(0, 0, 4, 6), fitHeight: false);
            progress.GetComponent<VerticalLayoutGroup>().childForceExpandHeight = false;
            UIFactory.SetWidth(progress, 220f, 1f);
            s.progressText = UIFactory.CreateText(progress, "", 20f, UIFactory.TextMain, TextAlignmentOptions.MidlineLeft);
            s.progressText.textWrappingMode = TextWrappingModes.NoWrap;
            s.progressText.overflowMode = TextOverflowModes.Ellipsis;
            s.progressFill = UIFactory.CreateProgressBarImage(progress, 0f, UIFactory.Success, 10f);

            // Bugs
            s.bugsText = Label(bar, 120f, 0f);
            s.bugsBox = s.bugsText.rectTransform;

            Button b = UIFactory.CreateButton(bar, "Livrer", () => onDeliver?.Invoke(), UIFactory.Success, BAR_HEIGHT - 12f, fontSize: 24f);
            UIFactory.SetWidth((RectTransform)b.transform, 140f);
            s.deliverButton = b.gameObject;
            s.deliverButton.SetActive(project.IsReady);
            return s;
        }

        private static TextMeshProUGUI Label(Transform parent, float width, float flex)
        {
            TextMeshProUGUI t = UIFactory.CreateText(parent, "", 20f, UIFactory.TextMain, TextAlignmentOptions.MidlineLeft);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            UIFactory.SetWidth(t.rectTransform, width, flex);
            return t;
        }

        private void Update()
        {
            if (project == null || qualityText == null) return;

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
            qualityText.text = $"Qualité <b>{project.EstimatedQuality * 100f:F0} %</b>";

            progressText.text = project.IsReady
                ? $"<color=#2A9D8F><b>Prêt à livrer !</b></color> <size=80%>{project.monthsElapsed}/{project.monthsTotal} mois</size>"
                : $"Avancement <b>{project.Progress * 100f:F0} %</b> <size=80%><color=#7A7F91>{project.monthsElapsed}/{project.monthsTotal} mois</color></size>";
            progressFill.anchorMax = new Vector2(Mathf.Clamp01(project.Progress), 1f);

            if (project.defects != lastBugs)
            {
                if (lastBugs >= 0 && project.defects > lastBugs) UIEffects.Pulse(bugsBox, 0.2f);
                lastBugs = project.defects;
            }
            bugsText.text = project.defects > 0 ? $"<color=#E63946>Bugs <b>{project.defects}</b></color>" : "<color=#2A9D8F>Bugs <b>0</b></color>";
            deliverButton.SetActive(project.IsReady);
        }
    }
}
