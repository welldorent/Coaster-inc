using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using CoasterInc.Core;
using CoasterInc.Data;
using CoasterInc.Systems;

namespace CoasterInc.UI
{
    // =======================================================================
    // GRAPHIQUE D'UN AXE DE TRAVAIL (« oscilloscope »)
    // =======================================================================

    /// <summary>
    /// Graphique d'un axe : ligne directrice en pointillés (salariés requis) avec sa zone de tolérance,
    /// et courbe de charge réelle tracée en temps réel de gauche à droite (verte dans la tolérance,
    /// orange en sur-effectif, rouge en sous-effectif). Abscisse = mois théoriques du projet
    /// (fenêtre de PLANNING_WINDOW_MONTHS mois qui suit l'avancement), ordonnée = salariés.
    /// En mode aperçu (Atelier, avant le lancement), seule la ligne directrice des premiers mois est montrée.
    /// </summary>
    public class AxisChart : MonoBehaviour
    {
        public static readonly Color PlotBackground = new Color32(0x16, 0x2A, 0x3A, 0xFF);
        private static readonly Color GridColor = new Color(1f, 1f, 1f, 0.08f);
        private static readonly Color NowColor = new Color(1f, 1f, 1f, 0.45f);
        private const float LEFT_PAD = 34f;      // place des graduations de salariés
        private const float BOTTOM_PAD = 24f;    // place des mois
        private const float TOP_PAD = 10f;
        private const float HISTORY_MONTHS = 1f;     // passé visible à gauche de la position actuelle

        private CoasterProject project;
        private ProductionAxis axis;
        private List<float> previewGuideline;
        private int previewMonths, previewPointsPerMonth;

        private CurveGraphic graphic;
        private RectTransform plot;
        private TextMeshProUGUI status;
        private RectTransform avatarRow;        // avatars des salariés de l'axe (toucher = retirer)
        private string avatarKey = "";
        private RectTransform card;
        private bool wasDone, drawnOnce;
        private static readonly Color GoldGlow = new Color(1f, 0.72f, 0.01f, 0.18f);

        /// <summary>Surbrillance de tout le graphique : compétences adaptées (vert), trop élevées (jaune), trop faibles (rouge)</summary>
        public static readonly Color GoodColor = new Color32(0x2A, 0xB5, 0x6A, 0xFF);
        public static readonly Color OverColor = new Color32(0xF2, 0xC1, 0x00, 0xFF);
        public static readonly Color UnderColor = new Color32(0xE6, 0x39, 0x46, 0xFF);
        private const float GLOW_TINT = 0.16f;          // part de la couleur dans le fond de la carte
        private const float GLOW_SPEED = 6f;            // vitesse du fondu entre deux états
        private Outline glow;
        private Image cardImage;
        private Color glowColor = new Color(0f, 0f, 0f, 0f);
        private Button minus, plus;
        private readonly List<TextMeshProUGUI> monthLabels = new List<TextMeshProUGUI>();
        private readonly List<TextMeshProUGUI> staffTicks = new List<TextMeshProUGUI>();
        private Color color;

        public static Color AxisColor(ProductionAxis axis) => axis switch
        {
            ProductionAxis.Engineering => UIFactory.Engineering,
            ProductionAxis.Theming     => new Color32(0x9B, 0x5D, 0xE5, 0xFF),
            _                          => new Color32(0x2E, 0xC4, 0xB6, 0xFF)
        };

        /// <summary>Graphique interactif d'un projet en production (+ / - pour les salariés)</summary>
        public static AxisChart Create(Transform parent, CoasterProject project, ProductionAxis axis, float height)
        {
            AxisChart c = Build(parent, axis, height, interactive: true);
            c.project = project;
            StaffDropTarget target = c.gameObject.AddComponent<StaffDropTarget>();
            target.projectId = project.id;
            target.axis = (int)axis;
            return c;
        }

        /// <summary>Aperçu de la ligne directrice (Atelier) : premiers mois, sans boutons</summary>
        public static AxisChart CreatePreview(Transform parent, ProductionPlanning plan, ProductionAxis axis, float height)
        {
            AxisChart c = Build(parent, axis, height, interactive: false);
            c.previewGuideline = plan.guidelines[(int)axis];
            c.previewMonths = plan.months;
            c.previewPointsPerMonth = plan.pointsPerMonth;
            c.status.text = $"besoin max <b>{ProductionModel.PeakStaff(c.previewGuideline):0.0}</b> (x100 pts)";
            return c;
        }

        private static AxisChart Build(Transform parent, ProductionAxis axis, float height, bool interactive)
        {
            RectTransform card = UIFactory.CreateCard(parent);
            var layout = card.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 8, 10);
            layout.spacing = 6f;
            UIFactory.SetHeight(card, height);

            AxisChart c = card.gameObject.AddComponent<AxisChart>();
            c.axis = axis;
            c.color = AxisColor(axis);
            c.card = card;

            // En-tête : nom + état à gauche, effectif et boutons à droite
            float headerHeight = interactive ? 60f : 34f;
            RectTransform header = UIFactory.CreateRow(card, headerHeight, 8f);
            header.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            RectTransform texts = UIFactory.CreateRect(header, "Texts");
            UIFactory.AddVertical(texts.gameObject, 0f, new RectOffset(), fitHeight: false);
            texts.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
            UIFactory.SetWidth(texts, 200f, 1f);
            TextMeshProUGUI title = UIFactory.CreateText(texts, ProductionModel.AxisName(axis), 22f, c.color, TextAlignmentOptions.MidlineLeft, true);
            title.textWrappingMode = TextWrappingModes.NoWrap;
            c.status = UIFactory.CreateText(texts, "", 18f, UIFactory.TextMuted, TextAlignmentOptions.MidlineLeft);
            c.status.textWrappingMode = TextWrappingModes.NoWrap;
            c.status.overflowMode = TextOverflowModes.Ellipsis;

            if (interactive)
            {
                c.avatarRow = UIFactory.CreateRect(header, "Avatars");
                var h = c.avatarRow.gameObject.AddComponent<HorizontalLayoutGroup>();
                h.spacing = -8f;                                        // avatars qui se chevauchent
                h.childAlignment = TextAnchor.MiddleRight;
                h.childControlWidth = h.childControlHeight = true;
                h.childForceExpandWidth = h.childForceExpandHeight = false;
                UIFactory.SetWidth(c.avatarRow, 130f);
                c.minus = UIFactory.CreateButton(header, "-", () => c.ChangeStaff(-1), UIFactory.SurfaceAlt, 60f, fontSize: 30f);
                UIFactory.SetWidth((RectTransform)c.minus.transform, 60f);
                c.plus = UIFactory.CreateButton(header, "+", () => c.ChangeStaff(1), c.color, 60f, fontSize: 30f);
                UIFactory.SetWidth((RectTransform)c.plus.transform, 60f);
            }

            // Zone de tracé
            c.plot = UIFactory.CreatePanel(card, "Plot", PlotBackground);
            UISprites.MakeRounded(c.plot.GetComponent<Image>(), 10f);
            UIFactory.SetHeight(c.plot, Mathf.Max(60f, height - headerHeight - 26f));
            c.plot.gameObject.AddComponent<RectMask2D>();
            c.graphic = CurveGraphic.Create(c.plot);
            return c;
        }

        /// <summary>Change la hauteur du graphique (carte et zone de tracé), par exemple pour tenir sur l'écran</summary>
        public void Resize(float height)
        {
            float headerHeight = minus != null ? 60f : 34f;
            UIFactory.SetHeight(card, height);
            UIFactory.SetHeight(plot, Mathf.Max(40f, height - headerHeight - 26f));
        }

        private void ChangeStaff(int delta)
        {
            if (project == null) return;
            CoasterManager cm = GameManager.Coasters;
            bool changed = delta > 0 ? cm.AddStaff(project.id, axis) : cm.RemoveStaff(project.id, axis);
            if (changed) AudioManager.Play(Sfx.Pop);
        }

        private void Update()
        {
            if (plot == null) return;
            Vector2 size = plot.rect.size;
            if (size.x < 10f || size.y < 10f) return;
            if (project != null) UpdateGlow();

            if (project != null) RedrawProject(size);
            else RedrawPreview(size);
        }

        // ------------------------------------------------------------------
        // Projet en production
        // ------------------------------------------------------------------

        private void RedrawProject(Vector2 size)
        {
            AxisState s = project.axes[(int)axis];
            int months = project.monthsTotal;
            // Fenêtre : un mois de passé à gauche, puis jusqu'aux 6 prochains mois théoriques
            float window = Mathf.Min(GameConstants.PLANNING_WINDOW_MONTHS + HISTORY_MONTHS, months);
            float start = Mathf.Clamp(s.progress - HISTORY_MONTHS, 0f, Mathf.Max(0f, months - window));
            float yMax = ScaleMax(s.guideline, s.force, s.trace);

            graphic.Clear();
            DrawGrid(size, start, window, yMax);
            DrawGuideline(size, s.guideline, project.pointsPerMonth, months, start, window, yMax);

            // Fin du projet
            if (months <= start + window)
            {
                float xEnd = X(months, start, window, size);
                graphic.Line(new Vector2(xEnd, BOTTOM_PAD), new Vector2(xEnd, size.y - TOP_PAD), 2f, new Color(1f, 1f, 1f, 0.3f));
            }

            // Courbe réelle, colorée selon l'écart à la ligne directrice
            for (int i = 1; i < s.trace.Count; i++)
            {
                Vector2 a = s.trace[i - 1], b = s.trace[i];
                if (b.x < start || a.x > start + window) continue;
                float mid = (a.x + b.x) * 0.5f;
                float target = ProductionModel.Target(s.guideline, project.pointsPerMonth, mid);
                Color c = SegmentColor(a.y, target);
                if (Mathf.Approximately(a.x, b.x)) c = new Color(c.r, c.g, c.b, 0.7f);    // palier (changement d'effectif)
                graphic.Line(P(a, start, window, yMax, size), P(b, start, window, yMax, size), 4f, c);
            }

            // Bugs apparus
            foreach (float m in s.bugMarks)
            {
                if (m < start || m > start + window) continue;
                Vector2 p = new Vector2(X(m, start, window, size), size.y - TOP_PAD - 6f);
                graphic.Disc(p, 5f, UIFactory.Danger, 8);
            }

            // Position actuelle
            bool done = s.progress >= months;
            float xNow = X(s.progress, start, window, size);
            if (!done) graphic.Line(new Vector2(xNow, BOTTOM_PAD), new Vector2(xNow, size.y - TOP_PAD), 1.5f, NowColor);
            Vector2 head = P(new Vector2(s.progress, s.force), start, window, yMax, size);
            graphic.Disc(head, 7f, Color.white);
            graphic.Disc(head, 4.5f, color);
            // Objectif atteint : bande dorée + jauge de peaufinage
            if (done)
            {
                graphic.Rect(new Rect(LEFT_PAD, BOTTOM_PAD, size.x - LEFT_PAD, size.y - BOTTOM_PAD - TOP_PAD), GoldGlow);
                float k = s.polish / GameConstants.AXIS_POLISH_MAX;
                float w = (size.x - LEFT_PAD - 12f) * k;
                graphic.Rect(new Rect(LEFT_PAD + 6f, size.y - TOP_PAD - 10f, size.x - LEFT_PAD - 12f, 6f), new Color(1f, 1f, 1f, 0.15f));
                if (w > 0.5f) graphic.Rect(new Rect(LEFT_PAD + 6f, size.y - TOP_PAD - 10f, w, 6f), UIFactory.Gold);
            }
            graphic.Commit();

            // Textes et boutons
            float targetNow = ProductionModel.Target(s.guideline, project.pointsPerMonth, s.progress);
            status.text = done ? DoneText(s) : StatusText(s.force, targetNow);
            minus.interactable = s.StaffCount > 0;
            plus.interactable = GameManager.Coasters.FreeStaff > 0;
            RefreshAvatars(s);
            UpdateLabels(size, start, window, yMax);

            // Célébration quand l'objectif de l'axe est atteint sous les yeux du joueur
            if (drawnOnce && done && !wasDone) Celebrate("Objectif atteint !", UIFactory.Gold, Sfx.Success);
            wasDone = done;
            drawnOnce = true;
        }

        /// <summary>Axe terminé : peaufinage en cours (ou invitation à le faire)</summary>
        private static string DoneText(AxisState s)
        {
            string gain = $"+{s.polish * 100f:0.0} %";
            if (s.polish >= GameConstants.AXIS_POLISH_MAX * 0.98f) return $"<color=#E09F00><b>Peaufiné au maximum</b></color> · {gain}";
            if (s.force > 0f) return $"<color=#E09F00><b>Peaufinage</b></color> {gain} · bugs corrigés";
            return s.polish > 0f ? $"<color=#2A9D8F>Objectif atteint</color> · peaufinage {gain}"
                                 : "<color=#2A9D8F>Objectif atteint</color> · + pour peaufiner";
        }

        /// <summary>Avatars des salariés de l'axe ; toucher un avatar le retire de l'axe</summary>
        private void RefreshAvatars(AxisState s)
        {
            if (avatarRow == null) return;
            string key = string.Join(",", s.staffIds);
            if (key == avatarKey) return;
            avatarKey = key;
            for (int i = avatarRow.childCount - 1; i >= 0; i--) Destroy(avatarRow.GetChild(i).gameObject);

            CoasterManager cm = GameManager.Coasters;
            const int SHOWN = 3;
            for (int i = 0; i < s.staffIds.Count && i < SHOWN; i++)
            {
                StaffMember m = cm.GetStaff(s.staffIds[i]);
                if (m == null) continue;
                StaffWidgets.DraggableAvatar(avatarRow, m, 46f, () =>
                {
                    GameManager.Coasters.Unassign(m);
                    AudioManager.Play(Sfx.Pop);
                }, draggable: true);
            }
            if (s.staffIds.Count > SHOWN)
            {
                TextMeshProUGUI more = UIFactory.CreateText(avatarRow, $"+{s.staffIds.Count - SHOWN}", 20f, UIFactory.TextMain, TextAlignmentOptions.Center, true);
                more.textWrappingMode = TextWrappingModes.NoWrap;
                UIFactory.SetWidth(more.rectTransform, 40f);
            }
            if (s.staffIds.Count == 0)
            {
                TextMeshProUGUI none = UIFactory.CreateText(avatarRow, "personne", 18f, UIFactory.TextMuted, TextAlignmentOptions.MidlineRight);
                none.textWrappingMode = TextWrappingModes.NoWrap;
                UIFactory.SetWidth(none.rectTransform, 110f);
            }
        }

        // ------------------------------------------------------------------
        // Effets (bug, objectif atteint)
        // ------------------------------------------------------------------

        private void OnEnable()
        {
            if (GameManager.Coasters != null) GameManager.Coasters.OnBug += HandleBug;
        }

        private void OnDisable()
        {
            if (GameManager.Coasters != null) GameManager.Coasters.OnBug -= HandleBug;
        }

        private void HandleBug(CoasterProject p, int axisIndex, bool added)
        {
            if (project == null || p != project || axisIndex != (int)axis || !added) return;
            Celebrate("Bug !", UIFactory.Danger, Sfx.Fail);
        }

        /// <summary>Texte flottant au-dessus du tracé + petit rebond de la carte</summary>
        private void Celebrate(string message, Color c, Sfx sound)
        {
            if (plot == null) return;
            UIEffects.Pulse(card, 0.04f);
            AudioManager.Play(sound);
            TextMeshProUGUI t = UIFactory.CreateText(plot, message, 30f, c, TextAlignmentOptions.Center, true);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.outlineWidth = 0.2f;
            t.outlineColor = new Color32(0, 0, 0, 200);
            t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(0.55f, 0.45f);
            t.rectTransform.sizeDelta = new Vector2(320f, 40f);
            UIEffects.FloatUp(t.rectTransform, 70f, 1.3f);
        }

        /// <summary>État de l'axe : charge fournie comparée à la charge requise (en salariés moyens)</summary>
        private string StatusText(float force, float target)
        {
            string need = $"besoin {target:0.0}";
            if (ProductionModel.IsStalled(force, target)) return $"<color=#E63946>Bloqué : personne</color> · {need}";
            if (force <= 0f && target < GameConstants.GUIDELINE_IDLE) return "Rien à faire pour l'instant";
            float gap = force - target;
            if (Mathf.Abs(gap) <= GameConstants.GUIDELINE_TOLERANCE)
                return $"<color=#2A9D8F>Aligné</color> · {need}";
            if (gap > 0f)
                return $"<color=#E76F51>Sur-effectif</color> · {need}";
            float speed = ProductionModel.Speed(force, target);
            return $"<color=#E63946>Sous-effectif</color> · vitesse {speed * 100f:F0} %";
        }

        private Color SegmentColor(float staff, float target)
        {
            float gap = staff - target;
            if (Mathf.Abs(gap) <= GameConstants.GUIDELINE_TOLERANCE) return color;
            return gap > 0f ? OverColor : UnderColor;
        }

        /// <summary>
        /// Surbrillance globale de la carte selon les compétences cumulées sur l'axe, comparées au besoin actuel :
        /// vert = adaptées (dans la tolérance), jaune = trop élevées, rouge = trop faibles ; rien si l'axe n'a rien à faire
        /// ou s'il est terminé (bande dorée). Fondu progressif entre deux états.
        /// </summary>
        private void UpdateGlow()
        {
            if (cardImage == null)
            {
                cardImage = card.GetComponent<Image>();
                glow = card.gameObject.AddComponent<Outline>();
                glow.effectDistance = new Vector2(5f, -5f);
                glow.useGraphicAlpha = false;
            }
            AxisState s = project.axes[(int)axis];
            Color wanted = new Color(0f, 0f, 0f, 0f);
            if (s.progress < project.monthsTotal)
            {
                float target = ProductionModel.Target(s.guideline, project.pointsPerMonth, s.progress);
                float gap = s.force - target;
                bool idle = target < GameConstants.GUIDELINE_IDLE && s.force <= 0.001f;
                if (!idle)
                    wanted = Mathf.Abs(gap) <= GameConstants.GUIDELINE_TOLERANCE ? GoodColor : gap > 0f ? OverColor : UnderColor;
            }
            glowColor = Color.Lerp(glowColor, wanted, Mathf.Clamp01(UnityEngine.Time.unscaledDeltaTime * GLOW_SPEED));
            glow.effectColor = new Color(glowColor.r, glowColor.g, glowColor.b, glowColor.a * 0.9f);
            cardImage.color = Color.Lerp(UIFactory.Surface, new Color(glowColor.r, glowColor.g, glowColor.b, 1f), GLOW_TINT * glowColor.a);
        }

        // ------------------------------------------------------------------
        // Aperçu (Atelier)
        // ------------------------------------------------------------------

        private void RedrawPreview(Vector2 size)
        {
            float window = Mathf.Min(GameConstants.PLANNING_WINDOW_MONTHS, previewMonths);
            float yMax = ScaleMax(previewGuideline, 0, null);
            graphic.Clear();
            DrawGrid(size, 0f, window, yMax);
            DrawGuideline(size, previewGuideline, previewPointsPerMonth, previewMonths, 0f, window, yMax);
            graphic.Commit();
            UpdateLabels(size, 0f, window, yMax);
        }

        // ------------------------------------------------------------------
        // Éléments communs
        // ------------------------------------------------------------------

        private static float ScaleMax(List<float> guideline, float staff, List<Vector2> trace)
        {
            float max = Mathf.Max(2f, ProductionModel.PeakStaff(guideline) + GameConstants.GUIDELINE_TOLERANCE, staff);
            if (trace != null) foreach (Vector2 p in trace) max = Mathf.Max(max, p.y);
            return Mathf.Ceil(max + 0.5f);
        }

        private void DrawGrid(Vector2 size, float start, float window, float yMax)
        {
            for (int k = Mathf.CeilToInt(start); k <= start + window + 0.001f; k++)
            {
                float x = X(k, start, window, size);
                graphic.Line(new Vector2(x, BOTTOM_PAD), new Vector2(x, size.y - TOP_PAD), 1f, GridColor);
            }
            for (int v = 1; v <= yMax; v++)
            {
                float y = Y(v, yMax, size);
                graphic.Line(new Vector2(LEFT_PAD, y), new Vector2(size.x, y), 1f, GridColor);
            }
            graphic.Line(new Vector2(LEFT_PAD, BOTTOM_PAD), new Vector2(size.x, BOTTOM_PAD), 1.5f, new Color(1f, 1f, 1f, 0.25f));
        }

        private void DrawGuideline(Vector2 size, List<float> guideline, int ppm, int months, float start, float window, float yMax)
        {
            const float STEP = 0.1f;
            var line = new List<Vector2>();
            Vector2 prevLow = Vector2.zero, prevHigh = Vector2.zero;
            Color band = new Color(color.r, color.g, color.b, 0.13f);
            float end = Mathf.Min(start + window, months);
            for (float m = start; m <= end + 0.0001f; m += STEP)
            {
                float t = ProductionModel.Target(guideline, ppm, m);
                float x = X(m, start, window, size);
                Vector2 low = new Vector2(x, Y(Mathf.Max(0f, t - GameConstants.GUIDELINE_TOLERANCE), yMax, size));
                Vector2 high = new Vector2(x, Y(t + GameConstants.GUIDELINE_TOLERANCE, yMax, size));
                if (line.Count > 0) graphic.Fill(prevLow, prevHigh, high, low, band);
                prevLow = low; prevHigh = high;
                line.Add(new Vector2(x, Y(t, yMax, size)));
            }
            graphic.Dashed(line, 3f, new Color(color.r, color.g, color.b, 0.95f), 9f, 6f);
        }

        private void UpdateLabels(Vector2 size, float start, float window, float yMax)
        {
            // Mois en bas
            int first = Mathf.CeilToInt(start);
            int count = 0;
            for (int k = first; k < start + window - 0.2f; k++, count++)
            {
                TextMeshProUGUI t = Label(monthLabels, count);
                t.text = $"M{k + 1}";
                Place(t, new Vector2(X(k + 0.5f, start, window, size), BOTTOM_PAD * 0.5f));
            }
            for (int i = count; i < monthLabels.Count; i++) monthLabels[i].gameObject.SetActive(false);

            // Salariés à gauche
            int ticks = 0;
            int stepValue = yMax > 6f ? 2 : 1;
            for (int v = 0; v <= yMax; v += stepValue, ticks++)
            {
                TextMeshProUGUI t = Label(staffTicks, ticks);
                t.text = v.ToString();
                Place(t, new Vector2(LEFT_PAD * 0.5f, Y(v, yMax, size)));
            }
            for (int i = ticks; i < staffTicks.Count; i++) staffTicks[i].gameObject.SetActive(false);
        }

        private TextMeshProUGUI Label(List<TextMeshProUGUI> pool, int index)
        {
            while (pool.Count <= index)
            {
                TextMeshProUGUI t = UIFactory.CreateText(plot, "", 15f, new Color(1f, 1f, 1f, 0.55f), TextAlignmentOptions.Center);
                t.textWrappingMode = TextWrappingModes.NoWrap;
                t.raycastTarget = false;
                t.rectTransform.anchorMin = t.rectTransform.anchorMax = Vector2.zero;
                t.rectTransform.sizeDelta = new Vector2(44f, 20f);
                pool.Add(t);
            }
            pool[index].gameObject.SetActive(true);
            return pool[index];
        }

        private static void Place(TextMeshProUGUI t, Vector2 pos) => t.rectTransform.anchoredPosition = pos;

        private static float X(float month, float start, float window, Vector2 size) =>
            LEFT_PAD + (month - start) / Mathf.Max(0.01f, window) * (size.x - LEFT_PAD - 6f);

        private static float Y(float staff, float yMax, Vector2 size) =>
            BOTTOM_PAD + staff / Mathf.Max(0.01f, yMax) * (size.y - BOTTOM_PAD - TOP_PAD);

        private static Vector2 P(Vector2 point, float start, float window, float yMax, Vector2 size) =>
            new Vector2(X(point.x, start, window, size), Y(point.y, yMax, size));
    }
}
