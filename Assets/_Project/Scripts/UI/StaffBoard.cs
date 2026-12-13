using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using CoasterInc.Core;
using CoasterInc.Systems;

namespace CoasterInc.UI
{
    // =======================================================================
    // TABLEAU DES SALARIÉS (spécialité x occupation)
    // =======================================================================

    /// <summary>
    /// Tous les salariés d'un coup d'œil (D56) : une ligne par spécialité (ingénierie, thématisation,
    /// automatisation, généralistes, chercheurs), deux colonnes (disponibles, occupés).
    /// Sur l'écran de production, les pastilles se glissent jusqu'à un axe ; toucher une pastille disponible
    /// l'envoie sur l'axe qui manque le plus de monde ; lâcher une pastille sur le tableau libère le salarié.
    /// Le tableau se met à jour tout seul quand les affectations changent.
    /// </summary>
    public class StaffBoard : MonoBehaviour
    {
        private const float ROW_HEIGHT = 46f;
        private const float COMPACT_ROW_HEIGHT = 40f;
        private const float HEAD_HEIGHT = 26f;
        private const float AVATAR_SIZE = 40f;
        private const float COMPACT_AVATAR_SIZE = 34f;
        private const int MAX_SHOWN = 9;
        private const int COMPACT_MAX_SHOWN = 5;
        private const float LABEL_WIDTH = 190f;
        private const float COMPACT_LABEL_WIDTH = 150f;

        private static readonly StaffSpecialty[] ALL_ROWS =
            { StaffSpecialty.Engineering, StaffSpecialty.Theming, StaffSpecialty.Automation, StaffSpecialty.Generalist, StaffSpecialty.Researcher };
        /// <summary>Version compacte (Atelier) : sans les chercheurs, qui ne travaillent pas sur les axes</summary>
        private static readonly StaffSpecialty[] DESIGN_ROWS =
            { StaffSpecialty.Engineering, StaffSpecialty.Theming, StaffSpecialty.Automation, StaffSpecialty.Generalist };

        private int projectId;
        private StaffSpecialty[] rows;
        private RectTransform[,] cells;
        private TextMeshProUGUI[] rowLabels;
        private float avatarSize;
        private int maxShown;
        private string signature = "";

        /// <summary>Hauteur fixée du tableau (version compacte), 0 sinon</summary>
        public float Height { get; private set; }

        /// <summary>Crée le tableau. projectId : projet affiché (glisser-déposer actif), -1 = simple consultation</summary>
        public static StaffBoard Create(Transform parent, int projectId, bool compact)
        {
            RectTransform card = UIFactory.CreateCard(parent);
            var layout = card.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 8, 8);
            layout.spacing = 2f;

            StaffBoard board = card.gameObject.AddComponent<StaffBoard>();
            board.projectId = projectId;
            board.rows = compact ? DESIGN_ROWS : ALL_ROWS;
            board.cells = new RectTransform[board.rows.Length, 2];
            board.rowLabels = new TextMeshProUGUI[board.rows.Length];
            board.avatarSize = compact ? COMPACT_AVATAR_SIZE : AVATAR_SIZE;
            board.maxShown = compact ? COMPACT_MAX_SHOWN : MAX_SHOWN;
            float labelWidth = compact ? COMPACT_LABEL_WIDTH : LABEL_WIDTH;
            float rowHeight = compact ? COMPACT_ROW_HEIGHT : ROW_HEIGHT;

            RectTransform head = UIFactory.CreateRow(card, HEAD_HEIGHT, 8f);
            head.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            string hint = compact ? "Équipe" : projectId >= 0 ? "glissez une pastille sur un axe" : "";
            TextMeshProUGUI h0 = UIFactory.CreateText(head, hint, compact ? 19f : 16f, compact ? UIFactory.Accent : UIFactory.TextMuted,
                                                      TextAlignmentOptions.MidlineLeft, compact);
            h0.textWrappingMode = TextWrappingModes.NoWrap;
            UIFactory.SetWidth(h0.rectTransform, labelWidth);
            TextMeshProUGUI h1 = UIFactory.CreateText(head, "Disponibles", 19f, UIFactory.Success, TextAlignmentOptions.MidlineLeft, true);
            UIFactory.SetWidth(h1.rectTransform, 100f, 1f);
            TextMeshProUGUI h2 = UIFactory.CreateText(head, "Occupés", 19f, UIFactory.Warning, TextAlignmentOptions.MidlineLeft, true);
            UIFactory.SetWidth(h2.rectTransform, 100f, 1f);

            for (int r = 0; r < board.rows.Length; r++)
            {
                RectTransform row = UIFactory.CreateRow(card, rowHeight, 8f);
                row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
                Color c = StaffWidgets.SpecialtyColor(board.rows[r]);
                board.rowLabels[r] = UIFactory.CreateText(row, StaffWidgets.SpecialtyName(board.rows[r]), compact ? 16f : 19f, c, TextAlignmentOptions.MidlineLeft, true);
                board.rowLabels[r].overflowMode = TextOverflowModes.Ellipsis;
                board.rowLabels[r].textWrappingMode = TextWrappingModes.NoWrap;
                UIFactory.SetWidth(board.rowLabels[r].rectTransform, labelWidth);
                for (int col = 0; col < 2; col++)
                {
                    RectTransform cell = UIFactory.CreatePanel(row, "Cell", col == 0 ? new Color(0.16f, 0.62f, 0.56f, 0.08f) : new Color(0.9f, 0.44f, 0.32f, 0.08f));
                    UISprites.MakeRounded(cell.GetComponent<Image>(), 10f);
                    var hl = cell.gameObject.AddComponent<HorizontalLayoutGroup>();
                    hl.spacing = -8f;
                    hl.padding = new RectOffset(6, 6, 3, 3);
                    hl.childAlignment = TextAnchor.MiddleLeft;
                    hl.childControlWidth = hl.childControlHeight = true;
                    hl.childForceExpandWidth = hl.childForceExpandHeight = false;
                    UIFactory.SetWidth(cell, 100f, 1f);
                    board.cells[r, col] = cell;
                }
            }

            // Lâcher une pastille sur le tableau : le salarié quitte son axe
            if (projectId >= 0)
            {
                StaffDropTarget target = card.gameObject.AddComponent<StaffDropTarget>();
                target.projectId = projectId;
                target.axis = -1;
            }
            if (compact)
            {
                board.Height = layout.padding.vertical + HEAD_HEIGHT + board.rows.Length * (rowHeight + layout.spacing) + 4f;
                UIFactory.SetHeight(card, board.Height);
            }
            board.Fill();
            return board;
        }

        private void Update()
        {
            if (GameManager.Staff == null) return;
            if (ComputeSignature() != signature) Fill();
        }

        private string ComputeSignature()
        {
            var sb = new StringBuilder();
            bool lab = GameManager.Research != null && GameManager.Research.LabProject != null;
            sb.Append(lab ? 'L' : '-');
            foreach (StaffMember m in GameManager.Staff.Staff)
                sb.Append(m.id).Append(':').Append(m.projectId).Append(':').Append(m.axis).Append(':').Append(m.trainingMonthsLeft)
                  .Append(':').Append((int)StaffManager.Specialty(m)).Append(';');
            return sb.ToString();
        }

        private void Fill()
        {
            signature = ComputeSignature();
            var counts = new int[rows.Length, 2];
            for (int r = 0; r < rows.Length; r++)
                for (int c = 0; c < 2; c++)
                {
                    RectTransform cell = cells[r, c];
                    for (int i = cell.childCount - 1; i >= 0; i--)
                    {
                        GameObject child = cell.GetChild(i).gameObject;
                        child.SetActive(false);
                        Destroy(child);
                    }
                }

            foreach (StaffMember m in GameManager.Staff.Staff)
            {
                int r = System.Array.IndexOf(rows, StaffManager.Specialty(m));
                if (r < 0) continue;
                int c = StaffWidgets.IsBusy(m) ? 1 : 0;
                counts[r, c]++;
                if (counts[r, c] > maxShown) continue;
                bool draggable = projectId >= 0 && !m.IsResearcher && !m.InTraining;
                StaffMember member = m;
                System.Action click = projectId >= 0 && m.IsFree ? () => SendToNeediestAxis(member) : (System.Action)null;
                StaffWidgets.DraggableAvatar(cells[r, c], m, avatarSize, click, draggable);
            }

            for (int r = 0; r < rows.Length; r++)
            {
                int total = counts[r, 0] + counts[r, 1];
                rowLabels[r].text = $"{StaffWidgets.SpecialtyName(rows[r])} <size=80%>({total})</size>";
                for (int c = 0; c < 2; c++)
                {
                    if (counts[r, c] > maxShown)
                    {
                        TextMeshProUGUI more = UIFactory.CreateText(cells[r, c], $"+{counts[r, c] - maxShown}", 18f, UIFactory.TextMain, TextAlignmentOptions.Center, true);
                        more.textWrappingMode = TextWrappingModes.NoWrap;
                        UIFactory.SetWidth(more.rectTransform, 44f);
                    }
                    else if (counts[r, c] == 0)
                    {
                        TextMeshProUGUI none = UIFactory.CreateText(cells[r, c], "-", 18f, UIFactory.TextMuted, TextAlignmentOptions.MidlineLeft);
                        UIFactory.SetWidth(none.rectTransform, 30f);
                    }
                }
            }
        }

        /// <summary>Toucher une pastille disponible : direction l'axe qui manque le plus de monde (sinon son meilleur axe)</summary>
        private void SendToNeediestAxis(StaffMember m)
        {
            CoasterProject p = GameManager.Coasters.GetProject(projectId);
            if (p == null) return;
            int best = -1;
            float bestNeed = 0.05f;
            for (int a = 0; a < p.axes.Count; a++)
            {
                AxisState s = p.axes[a];
                if (s.IsDone(p.monthsTotal)) continue;
                float need = ProductionModel.Target(s.guideline, p.pointsPerMonth, s.progress) - s.force;
                if (need > bestNeed) { bestNeed = need; best = a; }
            }
            if (best < 0) best = StaffManager.BestAxis(m);
            if (GameManager.Coasters.AssignStaff(p.id, m.id, ProductionModel.Axes[best])) AudioManager.Play(Sfx.Pop);
        }
    }

    // =======================================================================
    // GLISSER-DÉPOSER D'UN SALARIÉ
    // =======================================================================

    /// <summary>Zone où lâcher une pastille : un axe d'un projet, ou le tableau (axis = -1 : libérer)</summary>
    public class StaffDropTarget : MonoBehaviour
    {
        public static readonly List<StaffDropTarget> All = new List<StaffDropTarget>();

        public int projectId = -1;
        public int axis = -1;
        private Outline glow;

        private void OnEnable() => All.Add(this);
        private void OnDisable() { All.Remove(this); SetHover(false); }

        public bool Accepts(StaffMember m) => axis < 0 ? m.IsAssigned : !m.IsResearcher && !m.InTraining;

        public void SetHover(bool on)
        {
            if (glow == null)
            {
                if (!on) return;
                glow = gameObject.AddComponent<Outline>();
                glow.effectColor = UIFactory.Gold;
                glow.effectDistance = new Vector2(5f, -5f);
            }
            glow.enabled = on;
        }

        public bool Drop(StaffMember m)
        {
            if (!Accepts(m)) return false;
            if (axis < 0) { GameManager.Coasters.Unassign(m); return true; }
            return GameManager.Coasters.AssignStaff(projectId, m.id, ProductionModel.Axes[axis]);
        }

        /// <summary>Zone sous un point de l'écran (la plus petite, pour qu'un axe l'emporte sur le fond)</summary>
        public static StaffDropTarget Find(Vector2 screen, Camera cam)
        {
            StaffDropTarget best = null;
            float bestArea = float.MaxValue;
            foreach (StaffDropTarget t in All)
            {
                var rt = (RectTransform)t.transform;
                if (!RectTransformUtility.RectangleContainsScreenPoint(rt, screen, cam)) continue;
                float area = rt.rect.width * rt.rect.height;
                if (area < bestArea) { bestArea = area; best = t; }
            }
            return best;
        }
    }

    /// <summary>Pastille de salarié que l'on peut attraper au doigt ou à la souris et lâcher sur un axe</summary>
    public class StaffDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public int staffId;
        private RectTransform ghost;
        private StaffDropTarget hovered;
        private CanvasGroup group;

        public void OnBeginDrag(PointerEventData e)
        {
            StaffMember m = GameManager.Staff.GetStaff(staffId);
            if (m == null) return;
            Canvas canvas = GetComponentInParent<Canvas>().rootCanvas;
            ghost = StaffWidgets.Avatar(canvas.transform, m, 64f);
            ghost.SetAsLastSibling();
            var cg = ghost.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            cg.alpha = 0.9f;
            group = gameObject.GetComponent<CanvasGroup>();
            if (group == null) group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0.35f;
            ghost.position = e.position;
            AudioManager.Play(Sfx.Click);
        }

        public void OnDrag(PointerEventData e)
        {
            if (ghost == null) return;
            ghost.position = e.position;
            StaffDropTarget t = StaffDropTarget.Find(e.position, e.pressEventCamera);
            if (t != hovered)
            {
                if (hovered != null) hovered.SetHover(false);
                hovered = t;
                StaffMember m = GameManager.Staff.GetStaff(staffId);
                if (hovered != null && m != null && hovered.Accepts(m)) hovered.SetHover(true);
            }
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (hovered != null) hovered.SetHover(false);
            hovered = null;
            if (group != null) group.alpha = 1f;
            if (ghost == null) return;
            Destroy(ghost.gameObject);
            ghost = null;

            StaffMember m = GameManager.Staff.GetStaff(staffId);
            StaffDropTarget target = StaffDropTarget.Find(e.position, e.pressEventCamera);
            if (m == null || target == null) return;
            if (target.Drop(m))
            {
                AudioManager.Play(Sfx.Pop);
                UIEffects.Pulse((RectTransform)target.transform, 0.06f);
            }
        }

        private void OnDisable()
        {
            if (ghost != null) Destroy(ghost.gameObject);
            if (hovered != null) hovered.SetHover(false);
        }
    }
}
