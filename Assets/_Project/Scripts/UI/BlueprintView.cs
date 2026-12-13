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
    // PLAN TECHNIQUE DE L'ATTRACTION (se dessine par paliers)
    // =======================================================================

    /// <summary>
    /// Plan unique de l'attraction, vu de dessus, qui se complète en place selon l'avancement global :
    /// 0-25 % ingénierie et tracés (axe en pointillés), 25-50 % structure et rails (rails, traverses, loopings),
    /// 50-75 % décors et thème (arbres, rochers, bassin), 75-100 % sécurité et automates (gare, freins, capteurs).
    /// Le tracé est tiré d'une graine propre au projet : il ne change pas d'une image à l'autre.
    /// </summary>
    public class BlueprintView : MonoBehaviour
    {
        private static readonly Color Paper = new Color32(0x14, 0x3A, 0x66, 0xFF);
        private static readonly Color Ink = new Color(0.86f, 0.93f, 1f, 0.95f);
        private static readonly Color Faint = new Color(1f, 1f, 1f, 0.07f);
        private static readonly string[] LAYER_NAMES = { "Ingénierie & tracés", "Structure & rails", "Décors & thème", "Sécurité & automates" };
        private const int CONTROL_POINTS = 9;
        private const int SAMPLES = 140;

        private CoasterProject project;
        private CurveGraphic graphic;
        private RectTransform area;
        private readonly TextMeshProUGUI[] layerLabels = new TextMeshProUGUI[4];
        private List<Vector2> path;                         // circuit normalisé (0 à 1)
        private readonly List<Vector3> decor = new List<Vector3>();      // (x, y, type)
        private readonly List<float> loops = new List<float>();         // positions des inversions sur le circuit
        private Vector2 lastSize;

        /// <summary>Hauteur ajoutée au dessin : titre, quatre paliers et marges</summary>
        public const float EXTRA_HEIGHT = 4 * 26f + 46f;

        public static BlueprintView Create(Transform parent, CoasterProject project, float planHeight)
        {
            RectTransform box = UIFactory.CreatePanel(parent, "Blueprint", Paper);
            UISprites.MakeRounded(box.GetComponent<Image>(), 12f);
            UIFactory.AddVertical(box.gameObject, 4f, new RectOffset(10, 10, 8, 10), fitHeight: false);
            UIFactory.SetHeight(box, planHeight + EXTRA_HEIGHT);

            BlueprintView v = box.gameObject.AddComponent<BlueprintView>();
            v.project = project;
            UIFactory.CreateText(box, "PLAN DE L'ATTRACTION", 20f, Ink, TextAlignmentOptions.Center, true);
            v.area = UIFactory.CreateRect(box, "Plan");
            UIFactory.SetHeight(v.area, planHeight);
            v.area.gameObject.AddComponent<RectMask2D>();
            v.graphic = CurveGraphic.Create(v.area);
            for (int i = 0; i < 4; i++)
            {
                v.layerLabels[i] = UIFactory.CreateText(box, "", 17f, Ink, TextAlignmentOptions.MidlineLeft);
                v.layerLabels[i].textWrappingMode = TextWrappingModes.NoWrap;
                v.layerLabels[i].overflowMode = TextOverflowModes.Ellipsis;
            }
            v.Generate();
            return v;
        }

        /// <summary>Tracé fermé (spline de Catmull-Rom autour d'une ellipse irrégulière), décor et inversions</summary>
        private void Generate()
        {
            var rng = new System.Random(project.id * 7919 + ProductionModel.Seed(project.design, project.contractId));
            var ctrl = new List<Vector2>();
            for (int i = 0; i < CONTROL_POINTS; i++)
            {
                float a = i * Mathf.PI * 2f / CONTROL_POINTS + (float)(rng.NextDouble() - 0.5) * 0.35f;
                float r = 0.75f + (float)rng.NextDouble() * 0.45f;
                ctrl.Add(new Vector2(0.5f + Mathf.Cos(a) * 0.34f * r, 0.52f + Mathf.Sin(a) * 0.30f * r));
            }
            path = new List<Vector2>(SAMPLES + 1);
            for (int s = 0; s <= SAMPLES; s++)
            {
                float t = (float)s / SAMPLES * CONTROL_POINTS;
                int i = Mathf.FloorToInt(t) % CONTROL_POINTS;
                float u = t - Mathf.Floor(t);
                path.Add(CatmullRom(ctrl[(i + CONTROL_POINTS - 1) % CONTROL_POINTS], ctrl[i],
                                    ctrl[(i + 1) % CONTROL_POINTS], ctrl[(i + 2) % CONTROL_POINTS], u));
            }

            int inversions = Mathf.Clamp(project.design.inversions, 0, 6);
            for (int k = 0; k < inversions; k++) loops.Add(0.25f + 0.6f * (k + 0.5f) / inversions);

            bool themed = project.design.decorLevel >= 2 || project.design.optionTechIds.Contains(CalculationSystem.THEMING_TECH);
            int count = themed ? 26 : 14;
            for (int k = 0; k < count; k++)
            {
                // Décor à l'intérieur et autour du circuit, hors du tracé
                Vector2 p = new Vector2(0.06f + (float)rng.NextDouble() * 0.88f, 0.06f + (float)rng.NextDouble() * 0.88f);
                if (DistanceToPath(p) < 0.05f) continue;
                int type = k == 0 ? 2 : (rng.NextDouble() < 0.7 ? 0 : 1);     // 0 arbre, 1 rocher, 2 bassin
                decor.Add(new Vector3(p.x, p.y, type));
            }
        }

        private void Update()
        {
            if (area == null || project == null) return;
            Vector2 size = area.rect.size;
            if (size.x < 10f) return;

            float progress = project.IsReady ? 1f : project.Progress;
            Redraw(size, progress);
            for (int i = 0; i < 4; i++)
            {
                float f = Layer(progress, i);
                string state = f >= 1f ? "<color=#7BE0B0>fait</color>" : f > 0f ? $"<color=#FFD166>{f * 100f:F0} %</color>" : "<color=#8FA8C0>à venir</color>";
                layerLabels[i].text = $"<b>{(i + 1) * 25} %</b>  {LAYER_NAMES[i]} · {state}";
            }
        }

        private static float Layer(float progress, int index) => Mathf.Clamp01((progress - 0.25f * index) / 0.25f);

        private void Redraw(Vector2 size, float progress)
        {
            float side = Mathf.Min(size.x, size.y);
            Vector2 offset = new Vector2((size.x - side) * 0.5f, (size.y - side) * 0.5f);
            Vector2 Map(Vector2 n) => offset + n * side;

            graphic.Clear();

            // Quadrillage du papier
            for (int k = 0; k <= 10; k++)
            {
                float t = k / 10f;
                graphic.Line(Map(new Vector2(t, 0f)), Map(new Vector2(t, 1f)), 1f, Faint);
                graphic.Line(Map(new Vector2(0f, t)), Map(new Vector2(1f, t)), 1f, Faint);
            }

            var pts = new List<Vector2>(path.Count);
            foreach (Vector2 n in path) pts.Add(Map(n));

            // 1. Ingénierie et tracés : axe du circuit en pointillés
            float l1 = Layer(progress, 0);
            graphic.Partial(pts, l1, 2f, new Color(Ink.r, Ink.g, Ink.b, 0.6f), dashed: true);

            // 2. Structure et rails : deux rails, traverses, loopings
            float l2 = Layer(progress, 1);
            if (l2 > 0f)
            {
                graphic.Partial(Offset(pts, 4.5f), l2, 2.5f, Ink);
                graphic.Partial(Offset(pts, -4.5f), l2, 2.5f, Ink);
                int ties = Mathf.FloorToInt(l2 * (pts.Count - 1));
                for (int i = 0; i < ties; i += 4)
                {
                    Vector2 n = Normal(pts, i) * 7f;
                    graphic.Line(pts[i] - n, pts[i] + n, 1.5f, new Color(Ink.r, Ink.g, Ink.b, 0.55f));
                }
                foreach (float at in loops)
                {
                    if (at > l2) continue;
                    int i = Mathf.Clamp(Mathf.RoundToInt(at * (pts.Count - 1)), 0, pts.Count - 1);
                    graphic.Ring(pts[i] + Normal(pts, i) * side * 0.035f, side * 0.035f, 2.5f, Ink);
                }
            }

            // 3. Décors et thème
            float l3 = Layer(progress, 2);
            int shown = Mathf.FloorToInt(l3 * decor.Count);
            for (int k = 0; k < shown; k++)
            {
                Vector3 d = decor[k];
                Vector2 p = Map(new Vector2(d.x, d.y));
                switch ((int)d.z)
                {
                    case 0: graphic.Disc(p, side * 0.022f, new Color32(0x52, 0xB7, 0x88, 0xE6)); graphic.Ring(p, side * 0.022f, 1.5f, new Color(1f, 1f, 1f, 0.35f), 10); break;
                    case 1: graphic.Disc(p, side * 0.016f, new Color32(0xA8, 0xB4, 0xC0, 0xE6), 6); break;
                    default: graphic.Disc(p, side * 0.06f, new Color32(0x4E, 0xA8, 0xDE, 0x99), 18); break;
                }
            }

            // 4. Sécurité et automates : gare, zones de freinage, capteurs
            float l4 = Layer(progress, 3);
            if (l4 > 0f)
            {
                Vector2 station = pts[0];
                float w = side * 0.12f * Mathf.Min(1f, l4 * 3f), h = side * 0.045f;
                graphic.Rect(new Rect(station.x - w * 0.5f, station.y - h * 0.5f, w, h), new Color32(0xFF, 0xD1, 0x66, 0xE6));
                if (l4 > 0.3f) graphic.Partial(pts.GetRange(pts.Count - 12, 12), (l4 - 0.3f) / 0.4f, 6f, new Color32(0xE7, 0x6F, 0x51, 0xFF));
                int sensors = Mathf.FloorToInt(Mathf.Clamp01((l4 - 0.5f) / 0.5f) * 8);
                for (int k = 0; k < sensors; k++)
                {
                    int i = (k + 1) * (pts.Count - 1) / 9;
                    graphic.Disc(pts[i] + Normal(pts, i) * 12f, 4f, new Color32(0xFF, 0xF3, 0x8A, 0xFF), 8);
                }
            }
            graphic.Commit();
        }

        private static Vector2 CatmullRom(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        private static Vector2 Normal(List<Vector2> pts, int i)
        {
            Vector2 a = pts[Mathf.Max(0, i - 1)], b = pts[Mathf.Min(pts.Count - 1, i + 1)];
            Vector2 d = (b - a).normalized;
            return new Vector2(-d.y, d.x);
        }

        private static List<Vector2> Offset(List<Vector2> pts, float distance)
        {
            var list = new List<Vector2>(pts.Count);
            for (int i = 0; i < pts.Count; i++) list.Add(pts[i] + Normal(pts, i) * distance);
            return list;
        }

        private float DistanceToPath(Vector2 p)
        {
            float best = float.MaxValue;
            foreach (Vector2 q in path) best = Mathf.Min(best, Vector2.Distance(p, q));
            return best;
        }
    }
}
