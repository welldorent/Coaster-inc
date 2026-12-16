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
    /// Frise des technologies (D64) : une bande par domaine, une colonne par décennie historique. L'en-tête de
    /// chaque bande montre ses logos avec leur nom : c'est la légende. Les liens partent de la droite d'une
    /// technologie et entrent par la gauche de celles qu'elle permet, en passant entre les cases
    /// (verts : prérequis acquis ; dorés : liens de la technologie sélectionnée).
    /// Deux pages pour rester lisible : montagnes russes, puis structures, décors et mécanismes.
    /// </summary>
    public class ResearchTree : MonoBehaviour
    {
        public enum NodeState { Mastered, Researching, Available, Locked }

        public static readonly string[] PageNames = { "Montagnes russes", "Structures, décors et mécanismes" };

        private class Lane
        {
            public string name;
            public TechnologyCategory[] categories;
            public Lane(string name, params TechnologyCategory[] categories) { this.name = name; this.categories = categories; }
        }

        private static readonly Lane[][] Pages =
        {
            new[]
            {
                new Lane("Rails", TechnologyCategory.Track),
                new Lane("Trains et maintien", TechnologyCategory.Train, TechnologyCategory.Restraint),
                new Lane("Sécurité et freinage", TechnologyCategory.Safety, TechnologyCategory.Braking),
                new Lane("Lancement", TechnologyCategory.Launch),
                new Lane("Éléments", TechnologyCategory.Element)
            },
            new[]
            {
                new Lane("Structures", TechnologyCategory.Structure),
                new Lane("Décors et spectacle", TechnologyCategory.Marketing, TechnologyCategory.Show),
                new Lane("Mécanismes et eau", TechnologyCategory.Control, TechnologyCategory.Water)
            }
        };

        // Colonnes : première année de chaque période
        private static readonly int[] EraStart = { 0, 1951, 1960, 1970, 1980, 1990, 2000, 2010 };
        private static readonly string[] EraNames = { "1950", "Années 50", "Années 60", "Années 70", "Années 80", "Années 90", "Années 2000", "Après 2010" };

        private const float LANE_HEADER_WIDTH = 190f;
        private const float ERA_HEADER_HEIGHT = 28f;
        private const float GUTTER = 38f;               // couloir vertical entre deux colonnes (liens)
        private const float ROW_GAP = 18f;              // couloir horizontal entre deux lignes (liens)
        private const float LANE_GAP = 6f;
        private const float MAX_NODE_HEIGHT = 84f;
        private const float MIN_NODE_HEIGHT = 46f;
        private const float ICON_SIZE = 34f;
        private const float BADGE_SIZE = 28f;
        private const float LINE_THICKNESS = 4f;        // acquis ou sélection
        private const float PENDING_THICKNESS = 2.5f;
        private const float ARROW_SIZE = 8f;
        private const float LINK_OFFSET = 6f;           // écart entre les liens de parents différents dans un couloir

        private class Node
        {
            public TechnologyData tech;
            public int column, row;         // row : numéro de ligne sur toute la page
            public float top;               // distance au haut de la frise
            public float linkShift;
            public RectTransform rect;
        }

        private readonly Dictionary<string, Node> nodes = new Dictionary<string, Node>();
        private RectTransform lines;
        private Vector2 builtSize;
        private string selectedId;
        private float nodeHeight;
        private float thickness = LINE_THICKNESS;

        /// <summary>Couleurs du badge « B » : brevet exploité encore inconnu, ou déjà découvert</summary>
        public static readonly Color PatentMissing = UIFactory.Danger, PatentFound = new Color32(0x8C, 0xFF, 0x5A, 0xFF);   // rouge, vert clair fluo

        private static readonly Color PendingLink = new Color32(0xDD, 0xD3, 0xC3, 0xFF);
        private static readonly Color LaneTint = new Color32(0xFF, 0xFB, 0xF3, 0xFF);

        // ===================================================================
        // CONSTRUCTION
        // ===================================================================

        /// <summary>Construit une page de la frise dans parent (élément d'une disposition verticale), sur la hauteur donnée</summary>
        public static ResearchTree Create(Transform parent, int page, string selectedId, Action<TechnologyData> onSelect, float height)
        {
            RectTransform root = UIFactory.CreateRect(parent, "ResearchTree");
            var tree = root.gameObject.AddComponent<ResearchTree>();
            tree.selectedId = selectedId;
            tree.Build(root, Pages[Mathf.Clamp(page, 0, Pages.Length - 1)], onSelect, height);
            return tree;
        }

        /// <summary>Page où se trouve une technologie</summary>
        public static int PageOf(TechnologyData t)
        {
            for (int p = 0; p < Pages.Length; p++)
                foreach (Lane lane in Pages[p])
                    if (Array.IndexOf(lane.categories, t.category) >= 0) return p;
            return 0;
        }

        private static int EraOf(int year)
        {
            int e = 0;
            for (int i = 0; i < EraStart.Length; i++) if (year >= EraStart[i]) e = i;
            return e;
        }

        private void Build(RectTransform root, Lane[] lanes, Action<TechnologyData> onSelect, float height)
        {
            // 1. Place de chaque technologie : colonne = décennie, ligne = première libre de la bande
            var laneRows = new int[lanes.Length];
            int totalRows = 0;
            for (int l = 0; l < lanes.Length; l++)
            {
                laneRows[l] = PlaceLane(lanes[l], totalRows);
                totalRows += laneRows[l];
            }

            float usable = height - ERA_HEADER_HEIGHT - lanes.Length * LANE_GAP;
            nodeHeight = Mathf.Clamp(usable / Mathf.Max(1, totalRows) - ROW_GAP, MIN_NODE_HEIGHT, MAX_NODE_HEIGHT);
            float rowHeight = nodeHeight + ROW_GAP;

            // 2. Fonds : décennie en cours, bandes, en-têtes
            int currentEra = EraOf(GameManager.Time.CurrentYear);
            float y = ERA_HEADER_HEIGHT;
            int firstRow = 0;
            for (int l = 0; l < lanes.Length; l++)
            {
                y += LANE_GAP;
                float laneHeight = laneRows[l] * rowHeight;
                BuildLane(root, lanes[l], y, laneHeight);
                foreach (Node n in nodes.Values)
                    if (n.row >= firstRow && n.row < firstRow + laneRows[l]) n.top = y + (n.row - firstRow) * rowHeight + ROW_GAP / 2f;
                firstRow += laneRows[l];
                y += laneHeight;
            }
            BuildEras(root, currentEra);

            lines = UIFactory.CreateRect(root, "Lines");
            UIFactory.Stretch(lines);

            foreach (Node n in nodes.Values)
            {
                n.rect = BuildNode(root, n.tech, n.tech.id == selectedId, onSelect);
                InColumn(n.rect, n.column, GUTTER / 2f);
                n.rect.offsetMax = new Vector2(n.rect.offsetMax.x, -n.top);
                n.rect.offsetMin = new Vector2(n.rect.offsetMin.x, -n.top - nodeHeight);
            }

            var le = root.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = le.minHeight = y;
        }

        /// <summary>Range les technologies d'une bande ; retourne son nombre de lignes</summary>
        private int PlaceLane(Lane lane, int firstRow)
        {
            var techs = new List<TechnologyData>();
            foreach (TechnologyData t in GameDatabase.Technologies)
                if (Array.IndexOf(lane.categories, t.category) >= 0) techs.Add(t);
            techs.Sort((a, b) => a.historicalFirstYear.CompareTo(b.historicalFirstYear));

            var taken = new HashSet<int>();     // ligne x 100 + colonne
            int rows = 1;
            foreach (TechnologyData t in techs)
            {
                int column = EraOf(t.historicalFirstYear);
                // De préférence sur la ligne d'un prérequis de la bande : lien droit
                int row = -1;
                foreach (TechnologyData p in t.prerequisites)
                    if (nodes.TryGetValue(p.id, out Node pn) && pn.row >= firstRow && !taken.Contains((pn.row - firstRow) * 100 + column)) { row = pn.row - firstRow; break; }
                if (row < 0) { row = 0; while (taken.Contains(row * 100 + column)) row++; }
                taken.Add(row * 100 + column);
                rows = Mathf.Max(rows, row + 1);
                nodes[t.id] = new Node { tech = t, column = column, row = firstRow + row };
            }
            return rows;
        }

        /// <summary>Ancre un rectangle sur une colonne de la frise (à droite des en-têtes de bande)</summary>
        private static void InColumn(RectTransform rt, int column, float margin)
        {
            float a = column / (float)EraStart.Length, b = (column + 1) / (float)EraStart.Length;
            rt.anchorMin = new Vector2(a, 1f);
            rt.anchorMax = new Vector2(b, 1f);
            rt.offsetMin = new Vector2(LANE_HEADER_WIDTH * (1f - a) + margin, rt.offsetMin.y);
            rt.offsetMax = new Vector2(LANE_HEADER_WIDTH * (1f - b) - margin, rt.offsetMax.y);
        }

        private static void BuildEras(RectTransform root, int currentEra)
        {
            for (int i = 0; i < EraStart.Length; i++)
            {
                bool now = i == currentEra;
                RectTransform head = UIFactory.CreatePanel(root, "Era", now ? UIFactory.Gold : UIFactory.SurfaceAlt);
                UISprites.MakeRounded(head.GetComponent<Image>(), 10f);
                InColumn(head, i, 3f);
                head.offsetMax = new Vector2(head.offsetMax.x, 0f);
                head.offsetMin = new Vector2(head.offsetMin.x, -ERA_HEADER_HEIGHT);
                TextMeshProUGUI t = UIFactory.CreateText(head, EraNames[i], 18f, now ? UIFactory.TextMain : UIFactory.TextMuted, TextAlignmentOptions.Center, true);
                UIFactory.Stretch(t.rectTransform);
                t.textWrappingMode = TextWrappingModes.NoWrap;
            }
        }

        /// <summary>Fond d'une bande et son en-tête : chaque logo avec le nom de sa catégorie (légende)</summary>
        private static void BuildLane(RectTransform root, Lane lane, float top, float height)
        {
            RectTransform band = UIFactory.CreatePanel(root, "Lane_" + lane.name, LaneTint);
            UISprites.MakeRounded(band.GetComponent<Image>(), 14f);
            band.anchorMin = new Vector2(0f, 1f);
            band.anchorMax = Vector2.one;
            band.offsetMin = new Vector2(0f, -top - height);
            band.offsetMax = new Vector2(0f, -top);

            RectTransform head = UIFactory.CreatePanel(band, "Head", UIFactory.Surface);
            UISprites.MakeRounded(head.GetComponent<Image>(), 14f);
            head.anchorMin = Vector2.zero;
            head.anchorMax = new Vector2(0f, 1f);
            head.offsetMin = Vector2.zero;
            head.offsetMax = new Vector2(LANE_HEADER_WIDTH - 8f, 0f);

            int count = lane.categories.Length;
            float line = Mathf.Min(44f, height / count);
            float size = Mathf.Min(ICON_SIZE, line - 4f);
            for (int i = 0; i < count; i++)
            {
                TechnologyCategory c = lane.categories[i];
                float y = ((count - 1) / 2f - i) * line;
                RectTransform icon = UIIcons.Create(head, UIIcons.ForCategory(c), size, CategoryColor(c), Color.white);
                icon.anchorMin = icon.anchorMax = new Vector2(0f, 0.5f);
                icon.anchoredPosition = new Vector2(10f + size / 2f, y);
                TextMeshProUGUI label = UIFactory.CreateText(head, TestGameplayUI.CategoryName(c), 20f, UIFactory.TextMain, TextAlignmentOptions.MidlineLeft, true);
                label.rectTransform.anchorMin = new Vector2(0f, 0.5f);
                label.rectTransform.anchorMax = new Vector2(1f, 0.5f);
                label.rectTransform.offsetMin = new Vector2(size + 20f, y - line / 2f);
                label.rectTransform.offsetMax = new Vector2(-4f, y + line / 2f);
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.overflowMode = TextOverflowModes.Ellipsis;
            }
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
            foreach (TechnologyData p in t.prerequisites) if (!tm.IsUnlocked(p.id)) return $"Après : {p.technologyName}";
            if (!PatentsDiscovered(t)) return "Brevet manquant";
            return $"Réputation {t.minimumReputation:F0}";
        }

        // ===================================================================
        // CASES
        // ===================================================================

        private static RectTransform BuildNode(Transform parent, TechnologyData t, bool selected, Action<TechnologyData> onSelect)
        {
            NodeState s = GetState(t);
            bool locked = s == NodeState.Locked;
            Color bg = StateColor(s);
            RectTransform rt = UIFactory.CreatePanel(parent, "Node_" + t.id, bg, raycast: true);
            UISprites.MakeRounded(rt.GetComponent<Image>(), 14f);

            // Contour : doré si sélectionné, bleu si disponible
            if (selected || s == NodeState.Available)
            {
                var outline = rt.gameObject.AddComponent<Outline>();
                outline.effectColor = selected ? UIFactory.Gold : UIFactory.Primary;
                outline.effectDistance = selected ? new Vector2(4f, -4f) : new Vector2(3f, -3f);
            }

            var button = rt.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            button.colors = colors;
            button.onClick.AddListener(() => { AudioManager.Play(Sfx.Click); onSelect?.Invoke(t); });

            // Logo de catégorie : garde sa couleur (pâlie) quand la technologie est verrouillée
            Color iconBg = CategoryColor(t.category);
            if (locked) iconBg = Color.Lerp(iconBg, UIFactory.Disabled, 0.45f);
            RectTransform icon = UIIcons.Create(rt, UIIcons.ForCategory(t.category), ICON_SIZE, iconBg, Color.white);
            icon.anchorMin = icon.anchorMax = new Vector2(0f, 0.5f);
            icon.anchoredPosition = new Vector2(7f + ICON_SIZE / 2f, 0f);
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
                Image badge = UIFactory.CreateCircle(rt, discovered ? PatentFound : PatentMissing, BADGE_SIZE);
                var halo = badge.gameObject.AddComponent<Outline>();       // liseré blanc : le badge se détache de la case
                halo.effectColor = Color.white;
                halo.effectDistance = new Vector2(2f, -2f);
                RectTransform br = badge.rectTransform;
                br.anchorMin = br.anchorMax = new Vector2(1f, 1f);
                br.anchoredPosition = new Vector2(-4f, -4f);
                TextMeshProUGUI b = UIFactory.CreateText(br, "B", 18f, discovered ? UIFactory.TextMain : Color.white, TextAlignmentOptions.Center, true);
                UIFactory.Stretch(b.rectTransform);
                b.raycastTarget = false;
            }

            Color text = locked ? UIFactory.TextMain : UIFactory.ContrastText(bg);
            const float left = ICON_SIZE + 13f;
            TextMeshProUGUI name = UIFactory.CreateText(rt, t.technologyName, 17f, text, TextAlignmentOptions.MidlineLeft, true);
            name.rectTransform.anchorMin = Vector2.zero;
            name.rectTransform.anchorMax = Vector2.one;
            name.rectTransform.offsetMin = new Vector2(left, 18f);
            name.rectTransform.offsetMax = new Vector2(-6f, -2f);
            name.enableAutoSizing = true;
            name.fontSizeMin = 12f;
            name.fontSizeMax = 17f;
            name.textWrappingMode = TextWrappingModes.Normal;
            name.raycastTarget = false;

            TextMeshProUGUI status = UIFactory.CreateText(rt, ShortStatus(t, s), 14f, locked ? UIFactory.TextMuted : text, TextAlignmentOptions.MidlineLeft);
            status.rectTransform.anchorMin = Vector2.zero;
            status.rectTransform.anchorMax = new Vector2(1f, 0f);
            status.rectTransform.offsetMin = new Vector2(left, 2f);
            status.rectTransform.offsetMax = new Vector2(-4f, 19f);
            status.textWrappingMode = TextWrappingModes.NoWrap;
            status.overflowMode = TextOverflowModes.Ellipsis;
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
            SpreadLinks();

            // Du moins important au plus important : en attente, acquis, sélection
            TechnologyManager tm = GameManager.Technologies;
            for (int pass = 0; pass < 3; pass++)
                foreach (Node child in nodes.Values)
                    foreach (TechnologyData p in child.tech.prerequisites)
                    {
                        if (!nodes.TryGetValue(p.id, out Node parent)) continue;
                        bool chosen = child.tech.id == selectedId || p.id == selectedId;
                        int rank = chosen ? 2 : tm.IsUnlocked(p.id) ? 1 : 0;
                        if (rank == pass) DrawLink(parent, child, rank == 2 ? UIFactory.Gold : rank == 1 ? UIFactory.Success : PendingLink);
                    }
        }

        /// <summary>Décale les liens des technologies d'une même colonne pour qu'ils ne se confondent pas dans le couloir</summary>
        private void SpreadLinks()
        {
            for (int c = 0; c < EraStart.Length; c++)
            {
                var parents = new List<Node>();
                foreach (Node n in nodes.Values)
                {
                    if (n.column != c) continue;
                    foreach (Node other in nodes.Values) if (other.tech.prerequisites.Contains(n.tech)) { parents.Add(n); break; }
                }
                parents.Sort((a, b) => a.row.CompareTo(b.row));
                float step = Mathf.Min(LINK_OFFSET, (GUTTER - 14f) / Mathf.Max(1, parents.Count));
                for (int i = 0; i < parents.Count; i++) parents[i].linkShift = (i - (parents.Count - 1) / 2f) * step;
            }
        }

        private void DrawLink(Node parent, Node child, Color c)
        {
            thickness = c == PendingLink ? PENDING_THICKNESS : LINE_THICKNESS;
            Vector2 from = Edge(parent.rect, right: true);
            Vector2 to = Edge(child.rect, right: false);
            float exit = from.x + GUTTER / 2f + parent.linkShift;

            if (child.column == parent.column)
            {
                // Même décennie : contour par la droite
                Vector2 side = Edge(child.rect, right: true);
                Path(c, from, new Vector2(exit, from.y), new Vector2(exit, side.y), side);
                Arrow(side, 1f, c);
                return;
            }
            if (child.row == parent.row && !Blocked(parent, child)) Path(c, from, to);
            else if (child.column == parent.column + 1) Path(c, from, new Vector2(exit, from.y), new Vector2(exit, to.y), to);
            else
            {
                // Plusieurs colonnes à franchir : passage entre deux lignes, du côté du parent
                float corridor = to.y + (child.row > parent.row ? 1f : -1f) * (nodeHeight + ROW_GAP) / 2f + parent.linkShift * 0.4f;
                float entry = to.x - GUTTER / 2f + parent.linkShift;
                Path(c, from, new Vector2(exit, from.y), new Vector2(exit, corridor), new Vector2(entry, corridor), new Vector2(entry, to.y), to);
            }
            Arrow(to, -1f, c);
        }

        private bool Blocked(Node parent, Node child)
        {
            foreach (Node n in nodes.Values)
                if (n.row == parent.row && n.column > parent.column && n.column < child.column) return true;
            return false;
        }

        private void Path(Color c, params Vector2[] points)
        {
            for (int i = 1; i < points.Length; i++)
            {
                Vector2 a = points[i - 1], b = points[i];
                if ((b - a).sqrMagnitude < 0.5f) continue;
                Vector2 half = (b - a).normalized * (thickness / 2f);      // angles bien fermés
                OfficeScene.Line(lines, a - half, i < points.Length - 1 ? b + half : b, thickness, c).raycastTarget = false;
            }
        }

        private void Arrow(Vector2 tip, float side, Color c)
        {
            OfficeScene.Line(lines, tip + new Vector2(side * ARROW_SIZE, ARROW_SIZE), tip, thickness, c).raycastTarget = false;
            OfficeScene.Line(lines, tip + new Vector2(side * ARROW_SIZE, -ARROW_SIZE), tip, thickness, c).raycastTarget = false;
        }

        /// <summary>Milieu du bord gauche ou droit, par rapport au centre de la frise (comme « lines »)</summary>
        private static Vector2 Edge(RectTransform r, bool right) =>
            (Vector2)r.localPosition + new Vector2(r.rect.width * ((right ? 1f : 0f) - r.pivot.x), r.rect.height * (0.5f - r.pivot.y));
    }
}
