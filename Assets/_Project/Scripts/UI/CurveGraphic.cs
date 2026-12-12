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
    // DESSIN VECTORIEL SIMPLE (traits, pointillés, quadrilatères, disques)
    // =======================================================================

    /// <summary>
    /// Graphique UI qui dessine des traits et des formes pleines dans un seul maillage.
    /// Coordonnées en pixels depuis le coin inférieur gauche du rectangle.
    /// On vide (Clear), on ajoute les formes, puis Commit() redemande le maillage.
    /// </summary>
    public class CurveGraphic : MaskableGraphic
    {
        private struct Quad { public Vector2 a, b, c, d; public Color32 color; }
        private readonly List<Quad> quads = new List<Quad>();

        public Vector2 Size => rectTransform.rect.size;

        public void Clear() => quads.Clear();

        public void Commit() => SetVerticesDirty();

        public void Fill(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color) =>
            quads.Add(new Quad { a = a, b = b, c = c, d = d, color = color });

        public void Rect(Rect r, Color color) =>
            Fill(new Vector2(r.xMin, r.yMin), new Vector2(r.xMin, r.yMax), new Vector2(r.xMax, r.yMax), new Vector2(r.xMax, r.yMin), color);

        public void Line(Vector2 a, Vector2 b, float width, Color color)
        {
            Vector2 d = b - a;
            if (d.sqrMagnitude < 0.0001f) return;
            Vector2 n = new Vector2(-d.y, d.x).normalized * (width * 0.5f);
            Vector2 e = d.normalized * (width * 0.25f);       // léger recouvrement aux jonctions
            Fill(a - n - e, a + n - e, b + n + e, b - n + e, color);
        }

        public void Polyline(IList<Vector2> pts, float width, Color color)
        {
            for (int i = 1; i < pts.Count; i++) Line(pts[i - 1], pts[i], width, color);
        }

        /// <summary>Ligne en pointillés (tirets de dash px séparés de gap px)</summary>
        public void Dashed(IList<Vector2> pts, float width, Color color, float dash, float gap)
        {
            float period = dash + gap, walked = 0f;
            for (int i = 1; i < pts.Count; i++)
            {
                Vector2 a = pts[i - 1], b = pts[i];
                float len = Vector2.Distance(a, b);
                float t = 0f;
                while (t < len)
                {
                    float phase = (walked + t) % period;
                    // Pas d'au moins 0,5 px : évite des milliers de micro-tirets dus aux arrondis
                    float step = Mathf.Min(Mathf.Max(phase < dash ? dash - phase : period - phase, 0.5f), len - t);
                    if (phase < dash) Line(Vector2.Lerp(a, b, t / len), Vector2.Lerp(a, b, (t + step) / len), width, color);
                    t += Mathf.Max(step, 0.5f);
                }
                walked += len;
            }
        }

        /// <summary>Début d'une polyligne, sur une part (0 à 1) de sa longueur totale</summary>
        public void Partial(IList<Vector2> pts, float fraction, float width, Color color, bool dashed = false)
        {
            if (fraction <= 0f || pts.Count < 2) return;
            float total = 0f;
            for (int i = 1; i < pts.Count; i++) total += Vector2.Distance(pts[i - 1], pts[i]);
            float limit = total * Mathf.Clamp01(fraction), walked = 0f;
            var part = new List<Vector2> { pts[0] };
            for (int i = 1; i < pts.Count && walked < limit; i++)
            {
                float len = Vector2.Distance(pts[i - 1], pts[i]);
                if (walked + len <= limit) part.Add(pts[i]);
                else part.Add(Vector2.Lerp(pts[i - 1], pts[i], (limit - walked) / len));
                walked += len;
            }
            if (dashed) Dashed(part, width, color, 10f, 7f);
            else Polyline(part, width, color);
        }

        public void Disc(Vector2 center, float radius, Color color, int segments = 14)
        {
            for (int i = 0; i < segments; i += 2)
            {
                Vector2 p0 = center + Dir(i, segments) * radius;
                Vector2 p1 = center + Dir(i + 1, segments) * radius;
                Vector2 p2 = center + Dir(i + 2, segments) * radius;
                Fill(center, p0, p1, p2, color);
            }
        }

        public void Ring(Vector2 center, float radius, float width, Color color, int segments = 20)
        {
            for (int i = 0; i < segments; i++)
                Line(center + Dir(i, segments) * radius, center + Dir(i + 1, segments) * radius, width, color);
        }

        /// <summary>
        /// Étoile à cinq branches (pointe en haut). halfOnly : seulement la moitié gauche (demi-étoile).
        /// Dessinée en code car le glyphe « étoile » manque à la police LiberationSans.
        /// </summary>
        public void Star(Vector2 center, float radius, Color color, bool halfOnly = false)
        {
            float inner = radius * 0.45f;
            for (int k = 0; k < 5; k++)
            {
                float a = Mathf.PI * 0.5f + k * Mathf.PI * 2f / 5f;
                float step = Mathf.PI / 5f;
                Vector2 outer = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
                Vector2 left = center + new Vector2(Mathf.Cos(a + step), Mathf.Sin(a + step)) * inner;
                Vector2 right = center + new Vector2(Mathf.Cos(a - step), Mathf.Sin(a - step)) * inner;
                if (halfOnly)
                {
                    outer.x = Mathf.Min(outer.x, center.x);
                    left.x = Mathf.Min(left.x, center.x);
                    right.x = Mathf.Min(right.x, center.x);
                }
                Fill(center, right, outer, left, color);
            }
        }

        /// <summary>Rangée de cinq étoiles notant value sur 5 (par demi-étoile), de gauche à droite à partir de origin</summary>
        public void Stars(Vector2 origin, float radius, float value, Color on, Color off)
        {
            for (int i = 0; i < 5; i++)
            {
                Vector2 c = origin + new Vector2(radius + i * radius * 2.2f, 0f);
                Star(c, radius, off);
                float v = value - i;
                if (v >= 0.75f) Star(c, radius, on);
                else if (v >= 0.25f) Star(c, radius, on, halfOnly: true);
            }
        }

        private static Vector2 Dir(int i, int n)
        {
            float a = i * Mathf.PI * 2f / n;
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            Vector2 o = new Vector2(r.xMin, r.yMin);
            UIVertex v = UIVertex.simpleVert;
            foreach (Quad q in quads)
            {
                int start = vh.currentVertCount;
                v.color = q.color;
                v.position = q.a + o; vh.AddVert(v);
                v.position = q.b + o; vh.AddVert(v);
                v.position = q.c + o; vh.AddVert(v);
                v.position = q.d + o; vh.AddVert(v);
                vh.AddTriangle(start, start + 1, start + 2);
                vh.AddTriangle(start + 2, start + 3, start);
            }
        }

        /// <summary>Crée un CurveGraphic qui remplit parent</summary>
        public static CurveGraphic Create(Transform parent, string name = "Curves")
        {
            RectTransform rt = UIFactory.CreateRect(parent, name);
            UIFactory.Stretch(rt);
            // Le CanvasRenderer doit exister avant le Graphic (sinon erreur à chaque image et canevas bloqué)
            if (rt.GetComponent<CanvasRenderer>() == null) rt.gameObject.AddComponent<CanvasRenderer>();
            var g = rt.gameObject.AddComponent<CurveGraphic>();
            g.raycastTarget = false;
            return g;
        }
    }
}
