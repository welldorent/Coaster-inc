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
    /// <summary>
    /// Arbre des recherches : une ligne par niveau (profondeur dans les prérequis), du haut vers le bas.
    /// Traits pleins = prérequis (vert si acquis), traits pointillés dorés = brevet requis.
    /// Les nœuds sont des boutons ; le détail et le lancement se font dans une fenêtre (callback onSelect).
    /// </summary>
    public class ResearchTree : MonoBehaviour
    {
        private const float NODE_HEIGHT = 122f;
        private const float LINK_SPACE = 70f;           // espace vertical pour les liens entre deux niveaux
        private const float LABEL_HEIGHT = 40f;         // titre de chaque niveau
        private const float MAX_NODE_WIDTH = 0.23f;     // en fraction de la largeur
        private const float NODE_FILL = 0.9f;           // part de la case occupée par le nœud
        private const float LINE_THICKNESS = 5f;
        private const float DASH = 14f, GAP = 10f;
        private const int SORT_PASSES = 4;

        public enum NodeState { Mastered, Researching, Available, Locked }

        private class Node
        {
            public TechnologyData tech;
            public int tier;
            public float x;                 // position horizontale (0..1, centre)
            public RectTransform rect;
        }

        private readonly Dictionary<string, Node> nodes = new Dictionary<string, Node>();
        private RectTransform lines;
        private Vector2 builtSize;

        // ===================================================================
        // CONSTRUCTION
        // ===================================================================

        /// <summary>Construit l'arbre dans parent (élément d'une disposition verticale)</summary>
        public static ResearchTree Create(Transform parent, string selectedId, Action<TechnologyData> onSelect)
        {
            RectTransform root = UIFactory.CreateRect(parent, "ResearchTree");
            var tree = root.gameObject.AddComponent<ResearchTree>();
            tree.Build(root, selectedId, onSelect);
            return tree;
        }

        private void Build(RectTransform root, string selectedId, Action<TechnologyData> onSelect)
        {
            List<List<Node>> tiers = ComputeTiers();

            lines = UIFactory.CreateRect(root, "Lines");
            UIFactory.Stretch(lines);

            float y = 0f;
            for (int t = 0; t < tiers.Count; t++)
            {
                TextMeshProUGUI label = UIFactory.CreateText(root, TierName(t), 22f, UIFactory.TextMuted, TextAlignmentOptions.MidlineLeft, true);
                RectTransform lr = label.rectTransform;
                lr.anchorMin = new Vector2(0f, 1f);
                lr.anchorMax = new Vector2(1f, 1f);
                lr.pivot = new Vector2(0.5f, 1f);
                lr.sizeDelta = new Vector2(-16f, LABEL_HEIGHT);
                lr.anchoredPosition = new Vector2(8f, -y);

                List<Node> row = tiers[t];
                float slot = 1f / row.Count;
                float width = Mathf.Min(slot * NODE_FILL, MAX_NODE_WIDTH);
                for (int i = 0; i < row.Count; i++)
                {
                    Node n = row[i];
                    n.x = (i + 0.5f) * slot;
                    n.rect = BuildNode(root, n.tech, n.tech.id == selectedId, onSelect);
                    n.rect.anchorMin = new Vector2(n.x - width / 2f, 1f);
                    n.rect.anchorMax = new Vector2(n.x + width / 2f, 1f);
                    n.rect.pivot = new Vector2(0.5f, 1f);
                    n.rect.sizeDelta = new Vector2(0f, NODE_HEIGHT);
                    n.rect.anchoredPosition = new Vector2(0f, -(y + LABEL_HEIGHT));
                }
                y += LABEL_HEIGHT + NODE_HEIGHT + LINK_SPACE;
            }

            var le = root.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = le.minHeight = y + 10f;
        }

        /// <summary>
        /// Niveaux : les bases acquises au départ (sans descendance) forment la première ligne,
        /// puis chaque technologie est placée un niveau sous son prérequis le plus profond.
        /// L'ordre dans chaque ligne limite les croisements (méthode du barycentre).
        /// </summary>
        private List<List<Node>> ComputeTiers()
        {
            var used = new HashSet<string>();
            foreach (TechnologyData t in GameDatabase.Technologies)
            {
                foreach (TechnologyData p in t.prerequisites) used.Add(p.id);
                foreach (TechnologyData p in t.requiredPatents) used.Add(p.id);
            }

            var depth = new Dictionary<string, int>();
            int Depth(TechnologyData t, int guard)
            {
                if (depth.TryGetValue(t.id, out int d)) return d;
                if (guard > 50) return 0;
                bool isBase = t.unlockedAtStart && t.prerequisites.Count == 0 && !used.Contains(t.id);
                d = isBase ? 0 : 1;
                foreach (TechnologyData p in t.prerequisites) d = Mathf.Max(d, Depth(p, guard + 1) + 1);
                depth[t.id] = d;
                return d;
            }

            var tiers = new List<List<Node>>();
            foreach (TechnologyData t in GameDatabase.Technologies)
            {
                int d = Depth(t, 0);
                while (tiers.Count <= d) tiers.Add(new List<Node>());
                var n = new Node { tech = t, tier = d };
                tiers[d].Add(n);
                nodes[t.id] = n;
            }
            tiers.RemoveAll(r => r.Count == 0);

            // Positions provisoires, puis passes descendantes et montantes du barycentre
            void Place()
            {
                foreach (List<Node> r in tiers)
                    for (int i = 0; i < r.Count; i++) r[i].x = (i + 0.5f) / r.Count;
            }
            Place();
            for (int pass = 0; pass < SORT_PASSES; pass++)
            {
                bool down = pass % 2 == 0;
                for (int k = 0; k < tiers.Count; k++)
                {
                    List<Node> r = tiers[down ? k : tiers.Count - 1 - k];
                    var keys = new Dictionary<Node, float>();
                    foreach (Node n in r) keys[n] = Barycenter(n, down);
                    r.Sort((a, b) => keys[a].CompareTo(keys[b]));
                    for (int i = 0; i < r.Count; i++) r[i].x = (i + 0.5f) / r.Count;
                }
            }
            return tiers;
        }

        /// <summary>Position moyenne des voisins (parents en descendant, enfants en remontant)</summary>
        private float Barycenter(Node n, bool fromParents)
        {
            float sum = 0f; int count = 0;
            if (fromParents)
            {
                foreach (TechnologyData p in n.tech.prerequisites)
                    if (nodes.TryGetValue(p.id, out Node pn)) { sum += pn.x; count++; }
            }
            else
            {
                foreach (Node other in nodes.Values)
                    if (other.tech.prerequisites.Contains(n.tech)) { sum += other.x; count++; }
            }
            return count > 0 ? sum / count : n.x;
        }

        private static string TierName(int tier)
        {
            if (tier == 0) return "Acquis de départ";
            return $"Niveau {tier}";
        }

        // ===================================================================
        // NŒUDS
        // ===================================================================

        public static NodeState GetState(TechnologyData t)
        {
            TechnologyManager tm = GameManager.Technologies;
            if (tm.IsUnlocked(t.id)) return NodeState.Mastered;
            if (tm.IsResearching && tm.CurrentResearch == t) return NodeState.Researching;
            return ConditionsMet(t) ? NodeState.Available : NodeState.Locked;
        }

        /// <summary>Toutes les conditions d'accès sont remplies (date, prérequis, brevets, réputation) ; l'argent n'en fait pas partie</summary>
        public static bool ConditionsMet(TechnologyData t)
        {
            TechnologyManager tm = GameManager.Technologies;
            int year = GameManager.Time.CurrentYear;
            if (year < t.availableFromYear) return false;
            foreach (TechnologyData p in t.prerequisites) if (!tm.IsUnlocked(p.id)) return false;
            foreach (TechnologyData p in t.requiredPatents) if (!tm.IsPatentAvailable(p)) return false;
            return GameManager.Reputation.CurrentReputation >= t.minimumReputation;
        }

        public static Color StateColor(NodeState s) => s switch
        {
            NodeState.Mastered    => UIFactory.Success,
            NodeState.Researching => UIFactory.Research,
            NodeState.Available   => UIFactory.Surface,
            _                     => UIFactory.Disabled
        };

        /// <summary>Texte court sous le nom : état, coût ou première condition manquante</summary>
        private static string ShortStatus(TechnologyData t, NodeState s)
        {
            TechnologyManager tm = GameManager.Technologies;
            switch (s)
            {
                case NodeState.Mastered:    return tm.OwnsPatent(t.id) ? "Brevetée" : "Maîtrisée";
                case NodeState.Researching: return $"En cours {tm.ResearchProgress * 100f:F0} %";
                case NodeState.Available:   return UIFactory.Money(tm.GetResearchCost(t));
            }
            int year = GameManager.Time.CurrentYear;
            if (year < t.availableFromYear) return $"Dès {t.availableFromYear}";
            foreach (TechnologyData p in t.prerequisites) if (!tm.IsUnlocked(p.id)) return "Prérequis";
            foreach (TechnologyData p in t.requiredPatents) if (!tm.IsPatentAvailable(p)) return "Brevet requis";
            return $"Réputation {t.minimumReputation:F0}";
        }

        private static RectTransform BuildNode(Transform parent, TechnologyData t, bool selected, Action<TechnologyData> onSelect)
        {
            NodeState s = GetState(t);
            Color bg = StateColor(s);
            RectTransform rt = UIFactory.CreatePanel(parent, "Node_" + t.id, bg, raycast: true);
            UISprites.MakeRounded(rt.GetComponent<Image>(), 18f);

            // Contour : doré si sélectionné, bleu si disponible
            if (selected || s == NodeState.Available)
            {
                var outline = rt.gameObject.AddComponent<Outline>();
                outline.effectColor = selected ? UIFactory.Gold : UIFactory.Primary;
                outline.effectDistance = selected ? new Vector2(5f, -5f) : new Vector2(3f, -3f);
            }
            var shadow = rt.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.35f, 0.25f, 0.1f, 0.18f);
            shadow.effectDistance = new Vector2(0f, -4f);

            var button = rt.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            button.colors = colors;
            button.onClick.AddListener(() => { AudioManager.Play(Sfx.Click); onSelect?.Invoke(t); });

            // Bande de catégorie en haut du nœud
            RectTransform band = UIFactory.CreatePanel(rt, "Category", CategoryColor(t.category));
            band.anchorMin = new Vector2(0.12f, 1f);
            band.anchorMax = new Vector2(0.88f, 1f);
            band.pivot = new Vector2(0.5f, 1f);
            band.sizeDelta = new Vector2(0f, 7f);
            band.anchoredPosition = new Vector2(0f, -6f);
            UISprites.MakeRounded(band.GetComponent<Image>(), 3f);

            Color text = s == NodeState.Locked ? UIFactory.TextMuted : UIFactory.ContrastText(bg);
            TextMeshProUGUI name = UIFactory.CreateText(rt, t.technologyName, 22f, text, TextAlignmentOptions.Center, true);
            name.rectTransform.anchorMin = new Vector2(0f, 0.34f);
            name.rectTransform.anchorMax = new Vector2(1f, 0.92f);
            name.rectTransform.offsetMin = new Vector2(6f, 0f);
            name.rectTransform.offsetMax = new Vector2(-6f, 0f);
            name.enableAutoSizing = true;
            name.fontSizeMin = 15f;
            name.fontSizeMax = 22f;
            name.raycastTarget = false;

            TextMeshProUGUI status = UIFactory.CreateText(rt, ShortStatus(t, s), 18f, text, TextAlignmentOptions.Center);
            status.rectTransform.anchorMin = new Vector2(0f, 0.04f);
            status.rectTransform.anchorMax = new Vector2(1f, 0.34f);
            status.rectTransform.offsetMin = new Vector2(4f, 0f);
            status.rectTransform.offsetMax = new Vector2(-4f, 0f);
            status.enableAutoSizing = true;
            status.fontSizeMin = 13f;
            status.fontSizeMax = 18f;
            status.textWrappingMode = TextWrappingModes.NoWrap;
            status.raycastTarget = false;

            // Petite barre de progression pour la recherche en cours
            if (s == NodeState.Researching)
            {
                RectTransform barBg = UIFactory.CreatePanel(rt, "Progress", new Color(1f, 1f, 1f, 0.3f));
                barBg.anchorMin = new Vector2(0.1f, 0f);
                barBg.anchorMax = new Vector2(0.9f, 0f);
                barBg.pivot = new Vector2(0.5f, 0f);
                barBg.sizeDelta = new Vector2(0f, 6f);
                barBg.anchoredPosition = new Vector2(0f, 6f);
                RectTransform fill = UIFactory.CreatePanel(barBg, "Fill", UIFactory.Gold);
                fill.anchorMin = Vector2.zero;
                fill.anchorMax = new Vector2(GameManager.Technologies.ResearchProgress, 1f);
                fill.offsetMin = fill.offsetMax = Vector2.zero;
            }
            return rt;
        }

        public static Color CategoryColor(TechnologyCategory c) => c switch
        {
            TechnologyCategory.Track     => UIFactory.Engineering,
            TechnologyCategory.Train     => UIFactory.Primary,
            TechnologyCategory.Restraint => UIFactory.Warning,
            TechnologyCategory.Safety    => UIFactory.Danger,
            TechnologyCategory.Braking   => UIFactory.Ink,
            TechnologyCategory.Launch    => UIFactory.Research,
            TechnologyCategory.Element   => UIFactory.Sensation,
            TechnologyCategory.Marketing => UIFactory.Gold,
            _                            => UIFactory.TextMuted
        };

        // ===================================================================
        // LIENS (tracés quand la taille est connue)
        // ===================================================================

        private void LateUpdate()
        {
            if (lines == null) return;
            Vector2 size = ((RectTransform)transform).rect.size;
            if (size.x <= 1f || size == builtSize) return;
            builtSize = size;
            DrawLinks();
        }

        private void DrawLinks()
        {
            for (int i = lines.childCount - 1; i >= 0; i--) Destroy(lines.GetChild(i).gameObject);

            TechnologyManager tm = GameManager.Technologies;
            Color pending = new Color32(0xC9, 0xBF, 0xB0, 0xFF);
            foreach (Node child in nodes.Values)
            {
                Vector2 top = Top(child.rect);
                foreach (TechnologyData p in child.tech.prerequisites)
                    if (nodes.TryGetValue(p.id, out Node parent))
                        OfficeScene.Line(lines, Bottom(parent.rect), top, LINE_THICKNESS, tm.IsUnlocked(p.id) ? UIFactory.Success : pending);

                foreach (TechnologyData p in child.tech.requiredPatents)
                    if (nodes.TryGetValue(p.id, out Node parent))
                        Dashed(Bottom(parent.rect), top, tm.IsPatentAvailable(p) ? UIFactory.Gold : new Color(1f, 0.72f, 0.01f, 0.45f));
            }
        }

        private void Dashed(Vector2 a, Vector2 b, Color color)
        {
            float length = Vector2.Distance(a, b);
            Vector2 dir = (b - a) / Mathf.Max(length, 0.01f);
            for (float d = 0f; d < length; d += DASH + GAP)
                OfficeScene.Line(lines, a + dir * d, a + dir * Mathf.Min(d + DASH, length), LINE_THICKNESS - 1f, color);
        }

        // Coordonnées par rapport au centre de l'arbre (pivot 0,5 ; mêmes coordonnées que « lines »)
        private static Vector2 Top(RectTransform r) => (Vector2)r.localPosition + new Vector2(0f, r.rect.height * (1f - r.pivot.y));
        private static Vector2 Bottom(RectTransform r) => (Vector2)r.localPosition - new Vector2(0f, r.rect.height * r.pivot.y);
    }
}
