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
    /// Arbre des technologies : une ligne par niveau (profondeur dans les prérequis), du haut vers le bas.
    /// Cases compactes avec un logo de catégorie ; liens orthogonaux terminés par une flèche
    /// (verts si le prérequis est acquis). Un badge « B » signale une technologie qui exploite un brevet
    /// (doré : brevet découvert, gris : pas encore). Le détail s'ouvre au toucher (callback onSelect).
    /// </summary>
    public class ResearchTree : MonoBehaviour
    {
        private const float NODE_HEIGHT = 100f;
        private const float LINK_SPACE = 52f;           // espace vertical entre deux niveaux (liens)
        private const float TOP_MARGIN = 6f;
        private const float MAX_NODE_WIDTH = 0.19f;     // en fraction de la largeur
        private const float NODE_FILL = 0.88f;          // part de la case occupée par le nœud
        private const float ICON_SIZE = 38f;
        // Arbre compact (écran trop bas, PC en paysage) : logo à gauche du nom, niveaux resserrés
        private const float COMPACT_THRESHOLD = 90f;    // en dessous de cette hauteur de nœud, disposition compacte
        private const float MIN_NODE_HEIGHT = 52f;
        private const float MIN_LINK_SPACE = 20f;
        private const float COMPACT_ICON_SIZE = 32f;
        private float nodeHeight = NODE_HEIGHT, linkSpace = LINK_SPACE;
        private const float BADGE_SIZE = 24f;
        private const float LINE_THICKNESS = 4f;
        private const float ARROW_SIZE = 9f;
        private const int SORT_PASSES = 4;

        public enum NodeState { Mastered, Researching, Available, Locked }

        private class Node
        {
            public TechnologyData tech;
            public float x;                 // position horizontale (0..1, centre)
            public RectTransform rect;
        }

        private readonly Dictionary<string, Node> nodes = new Dictionary<string, Node>();
        private RectTransform lines;
        private Vector2 builtSize;

        private static readonly Color PendingLink = new Color32(0xC9, 0xBF, 0xB0, 0xFF);

        // ===================================================================
        // CONSTRUCTION
        // ===================================================================

        /// <summary>Construit l'arbre dans parent (élément d'une disposition verticale)</summary>
        /// <param name="maxHeight">hauteur disponible (0 = libre) : au-delà, l'arbre se resserre pour tenir sans défilement</param>
        public static ResearchTree Create(Transform parent, string selectedId, Action<TechnologyData> onSelect, float maxHeight = 0f)
        {
            RectTransform root = UIFactory.CreateRect(parent, "ResearchTree");
            var tree = root.gameObject.AddComponent<ResearchTree>();
            tree.maxHeight = maxHeight;
            tree.Build(root, selectedId, onSelect);
            return tree;
        }

        private void Build(RectTransform root, string selectedId, Action<TechnologyData> onSelect)
        {
            List<List<Node>> tiers = ComputeTiers();
            FitToHeight(tiers.Count);
            bool compact = nodeHeight < COMPACT_THRESHOLD;

            lines = UIFactory.CreateRect(root, "Lines");
            UIFactory.Stretch(lines);

            float y = TOP_MARGIN;
            foreach (List<Node> row in tiers)
            {
                float slot = 1f / row.Count;
                float width = Mathf.Min(slot * NODE_FILL, MAX_NODE_WIDTH);
                for (int i = 0; i < row.Count; i++)
                {
                    Node n = row[i];
                    n.x = (i + 0.5f) * slot;
                    n.rect = BuildNode(root, n.tech, n.tech.id == selectedId, onSelect, compact);
                    n.rect.anchorMin = new Vector2(n.x - width / 2f, 1f);
                    n.rect.anchorMax = new Vector2(n.x + width / 2f, 1f);
                    n.rect.pivot = new Vector2(0.5f, 1f);
                    n.rect.sizeDelta = new Vector2(0f, nodeHeight);
                    n.rect.anchoredPosition = new Vector2(0f, -y);
                }
                y += nodeHeight + linkSpace;
            }

            var le = root.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = le.minHeight = y - linkSpace + TOP_MARGIN;
        }

        private float maxHeight;

        /// <summary>Réduit d'abord l'espace des liens, puis la hauteur des nœuds, pour que l'arbre tienne dans maxHeight</summary>
        private void FitToHeight(int tierCount)
        {
            if (maxHeight <= 0f || tierCount == 0) return;
            float natural = tierCount * (NODE_HEIGHT + LINK_SPACE) - LINK_SPACE + 2f * TOP_MARGIN;
            if (natural <= maxHeight) return;
            float usable = maxHeight - 2f * TOP_MARGIN;
            float ratio = usable / (natural - 2f * TOP_MARGIN);
            linkSpace = Mathf.Max(MIN_LINK_SPACE, LINK_SPACE * ratio);
            nodeHeight = Mathf.Clamp((usable + linkSpace) / tierCount - linkSpace, MIN_NODE_HEIGHT, NODE_HEIGHT);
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
                foreach (TechnologyData p in t.prerequisites) used.Add(p.id);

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
                var n = new Node { tech = t };
                tiers[d].Add(n);
                nodes[t.id] = n;
            }
            tiers.RemoveAll(r => r.Count == 0);

            foreach (List<Node> r in tiers)
                for (int i = 0; i < r.Count; i++) r[i].x = (i + 0.5f) / r.Count;

            // Passes descendantes et montantes du barycentre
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

        // ===================================================================
        // ÉTAT D'UNE TECHNOLOGIE
        // ===================================================================

        public static NodeState GetState(TechnologyData t)
        {
            TechnologyManager tm = GameManager.Technologies;
            if (tm.IsUnlocked(t.id)) return NodeState.Mastered;
            if (tm.IsResearchingTech(t.id)) return NodeState.Researching;
            return ConditionsMet(t) ? NodeState.Available : NodeState.Locked;
        }

        /// <summary>Toutes les conditions d'accès sont remplies (date, prérequis, brevets découverts, réputation) ; l'argent n'en fait pas partie</summary>
        public static bool ConditionsMet(TechnologyData t)
        {
            TechnologyManager tm = GameManager.Technologies;
            if (GameManager.Time.CurrentYear < t.availableFromYear) return false;
            foreach (TechnologyData p in t.prerequisites) if (!tm.IsUnlocked(p.id)) return false;
            if (!PatentsDiscovered(t)) return false;
            return GameManager.Reputation.CurrentReputation >= t.minimumReputation;
        }

        public static bool PatentsDiscovered(TechnologyData t)
        {
            foreach (PatentData p in t.requiredPatents) if (!GameManager.Patents.IsDiscovered(p)) return false;
            return true;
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
                case NodeState.Mastered:    return "Maîtrisée";
                case NodeState.Researching: return $"{(GameManager.Research.GetProject(ResearchKind.Technology, t.id)?.Progress ?? 0f) * 100f:F0} %";
                case NodeState.Available:   return $"{tm.GetResearchMonths(t)} mois réf.";
            }
            if (GameManager.Time.CurrentYear < t.availableFromYear) return $"Dès {t.availableFromYear}";
            foreach (TechnologyData p in t.prerequisites) if (!tm.IsUnlocked(p.id)) return "Prérequis";
            if (!PatentsDiscovered(t)) return "Brevet manquant";
            return $"Réputation {t.minimumReputation:F0}";
        }

        // ===================================================================
        // NŒUDS
        // ===================================================================

        private static RectTransform BuildNode(Transform parent, TechnologyData t, bool selected, Action<TechnologyData> onSelect, bool compact)
        {
            NodeState s = GetState(t);
            Color bg = StateColor(s);
            RectTransform rt = UIFactory.CreatePanel(parent, "Node_" + t.id, bg, raycast: true);
            UISprites.MakeRounded(rt.GetComponent<Image>(), 16f);

            // Contour : doré si sélectionné, bleu si disponible
            if (selected || s == NodeState.Available)
            {
                var outline = rt.gameObject.AddComponent<Outline>();
                outline.effectColor = selected ? UIFactory.Gold : UIFactory.Primary;
                outline.effectDistance = selected ? new Vector2(4f, -4f) : new Vector2(3f, -3f);
            }
            var shadow = rt.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.35f, 0.25f, 0.1f, 0.18f);
            shadow.effectDistance = new Vector2(0f, -3f);

            var button = rt.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            button.colors = colors;
            button.onClick.AddListener(() => { AudioManager.Play(Sfx.Click); onSelect?.Invoke(t); });

            // Logo de catégorie (grisé si verrouillée)
            bool locked = s == NodeState.Locked;
            Color iconBg = locked ? UIFactory.TextMuted : CategoryColor(t.category);
            float iconSize = compact ? COMPACT_ICON_SIZE : ICON_SIZE;
            RectTransform icon = UIIcons.Create(rt, UIIcons.ForCategory(t.category), iconSize, iconBg, Color.white);
            if (compact)
            {
                icon.anchorMin = icon.anchorMax = new Vector2(0f, 0.5f);
                icon.anchoredPosition = new Vector2(8f + iconSize / 2f, 0f);
            }
            else
            {
                icon.anchorMin = icon.anchorMax = new Vector2(0.5f, 1f);
                icon.anchoredPosition = new Vector2(0f, -6f - iconSize / 2f);
            }
            if (s == NodeState.Mastered || s == NodeState.Researching)
            {
                var ring = icon.gameObject.AddComponent<Outline>();
                ring.effectColor = Color.white;
                ring.effectDistance = new Vector2(2f, -2f);
            }

            // Badge « B » : la technologie exploite un brevet
            if (t.requiredPatents.Count > 0)
            {
                bool discovered = PatentsDiscovered(t);
                Image badge = UIFactory.CreateCircle(rt, discovered ? UIFactory.Gold : UIFactory.TextMuted, BADGE_SIZE);
                RectTransform br = badge.rectTransform;
                br.anchorMin = br.anchorMax = new Vector2(1f, 1f);
                br.anchoredPosition = new Vector2(-BADGE_SIZE / 2f - 3f, -BADGE_SIZE / 2f - 3f);
                TextMeshProUGUI b = UIFactory.CreateText(br, "B", 15f, discovered ? UIFactory.TextMain : Color.white, TextAlignmentOptions.Center, true);
                UIFactory.Stretch(b.rectTransform);
                b.raycastTarget = false;
            }

            Color text = locked ? UIFactory.TextMuted : UIFactory.ContrastText(bg);
            TextMeshProUGUI name = UIFactory.CreateText(rt, t.technologyName, 17f, text, TextAlignmentOptions.Center, true);
            name.rectTransform.anchorMin = new Vector2(0f, 0f);
            name.rectTransform.anchorMax = new Vector2(1f, 1f);
            name.rectTransform.offsetMin = compact ? new Vector2(iconSize + 14f, 17f) : new Vector2(4f, 20f);
            name.rectTransform.offsetMax = compact ? new Vector2(-(BADGE_SIZE + 4f), -2f) : new Vector2(-4f, -(ICON_SIZE + 8f));
            if (compact) name.alignment = TextAlignmentOptions.MidlineLeft;
            name.enableAutoSizing = true;
            name.fontSizeMin = 12f;
            name.fontSizeMax = 17f;
            name.textWrappingMode = TextWrappingModes.Normal;
            name.raycastTarget = false;

            TextMeshProUGUI status = UIFactory.CreateText(rt, ShortStatus(t, s), 14f, text, TextAlignmentOptions.Center);
            status.rectTransform.anchorMin = Vector2.zero;
            status.rectTransform.anchorMax = new Vector2(1f, 0f);
            status.rectTransform.pivot = new Vector2(0.5f, 0f);
            status.rectTransform.sizeDelta = new Vector2(-8f, 18f);
            status.rectTransform.anchoredPosition = new Vector2(0f, 3f);
            if (compact)
            {
                status.alignment = TextAlignmentOptions.Left;
                status.rectTransform.offsetMin = new Vector2(iconSize + 14f, status.rectTransform.offsetMin.y);
            }
            status.enableAutoSizing = true;
            status.fontSizeMin = 11f;
            status.fontSizeMax = 14f;
            status.textWrappingMode = TextWrappingModes.NoWrap;
            status.raycastTarget = false;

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
            TechnologyCategory.Structure => UIFactory.Engineering,
            TechnologyCategory.Water     => UIFactory.Primary,
            TechnologyCategory.Show      => UIFactory.Sensation,
            TechnologyCategory.Control   => UIFactory.Research,
            _                            => UIFactory.TextMuted
        };

        // ===================================================================
        // LIENS ORTHOGONAUX (tracés quand la taille est connue)
        // ===================================================================

        private void LateUpdate()
        {
            if (lines == null) return;
            Vector2 size = ((RectTransform)transform).rect.size;
            if (size.x <= 1f || size == builtSize) return;
            builtSize = size;
            DrawLinks();
        }

        /// <summary>
        /// Chaque lien descend du bas du parent jusqu'au « couloir » situé au-dessus de l'enfant,
        /// le suit horizontalement, puis descend dans l'enfant (flèche). Les liens en attente
        /// sont tracés d'abord, les liens acquis (verts) par-dessus.
        /// </summary>
        private void DrawLinks()
        {
            for (int i = lines.childCount - 1; i >= 0; i--) Destroy(lines.GetChild(i).gameObject);

            TechnologyManager tm = GameManager.Technologies;
            for (int pass = 0; pass < 2; pass++)
            {
                bool drawDone = pass == 1;
                foreach (Node child in nodes.Values)
                {
                    Vector2 top = Top(child.rect);
                    float corridor = top.y + linkSpace / 2f;
                    foreach (TechnologyData p in child.tech.prerequisites)
                    {
                        if (!nodes.TryGetValue(p.id, out Node parent)) continue;
                        bool done = tm.IsUnlocked(p.id);
                        if (done != drawDone) continue;
                        Color c = done ? UIFactory.Success : PendingLink;

                        Vector2 bottom = Bottom(parent.rect);
                        Segment(bottom, new Vector2(bottom.x, corridor), c);
                        Segment(new Vector2(bottom.x, corridor), new Vector2(top.x, corridor), c);
                        Segment(new Vector2(top.x, corridor), top + new Vector2(0f, 2f), c);
                        Arrow(top, c);
                    }
                }
            }
        }

        private void Segment(Vector2 a, Vector2 b, Color c)
        {
            if ((b - a).sqrMagnitude < 0.5f) return;
            // Prolongé d'une demi-épaisseur aux deux bouts : angles bien fermés
            Vector2 dir = (b - a).normalized * (LINE_THICKNESS / 2f);
            OfficeScene.Line(lines, a - dir, b, LINE_THICKNESS, c).raycastTarget = false;
        }

        private void Arrow(Vector2 tip, Color c)
        {
            OfficeScene.Line(lines, tip + new Vector2(-ARROW_SIZE, ARROW_SIZE), tip, LINE_THICKNESS, c).raycastTarget = false;
            OfficeScene.Line(lines, tip + new Vector2(ARROW_SIZE, ARROW_SIZE), tip, LINE_THICKNESS, c).raycastTarget = false;
        }

        // Coordonnées par rapport au centre de l'arbre (pivot 0,5 ; mêmes coordonnées que « lines »)
        private static Vector2 Top(RectTransform r) => (Vector2)r.localPosition + new Vector2(0f, r.rect.height * (1f - r.pivot.y));
        private static Vector2 Bottom(RectTransform r) => (Vector2)r.localPosition - new Vector2(0f, r.rect.height * r.pivot.y);
    }
}
