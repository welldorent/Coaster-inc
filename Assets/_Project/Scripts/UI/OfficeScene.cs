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
    /// Petite mise en scène animée du bureau d'études (esprit Game Dev Tycoon) :
    /// le fondateur travaille à sa table à dessin, une bulle au-dessus de lui montre
    /// les projets en cours (avancement, salariés, bugs), et une pastille rouge s'envole
    /// à chaque bug apparu (D50). Par la fenêtre, on voit
    /// le chantier : le circuit se construit au fil des mois, puis un wagon le parcourt.
    ///
    /// Tout est dessiné en code avec des formes simples (UISprites). Ce composant ne
    /// contient aucune règle de jeu : il lit les managers et anime leurs événements.
    /// </summary>
    public class OfficeScene : MonoBehaviour
    {
        // ===================================================================
        // RÉGLAGES VISUELS
        // ===================================================================

        private const int TRACK_SEGMENTS = 30;
        private const float TRACK_THICKNESS = 7f;
        private const float BUBBLE_SIZE = 58f;

        private const float RESEARCH_BUBBLE_MIN = 0.55f;  // intervalle entre bulles de recherche (s, à vitesse 1)
        private const float RESEARCH_BUBBLE_MAX = 1.0f;
        private const float CART_SPEED = 0.16f;           // tours de circuit par seconde

        // Profil du circuit vu de côté (x, hauteur), de la gare au retour
        private static readonly Vector2[] TRACK_PROFILE =
        {
            new Vector2(0.00f, 0.05f), new Vector2(0.08f, 0.05f), new Vector2(0.25f, 0.95f),
            new Vector2(0.38f, 0.10f), new Vector2(0.52f, 0.65f), new Vector2(0.64f, 0.20f),
            new Vector2(0.76f, 0.50f), new Vector2(0.88f, 0.12f), new Vector2(1.00f, 0.08f)
        };

        private static readonly Color[] WALL_COLORS =
        {
            new Color32(0xE8, 0xD9, 0xC4, 0xFF),   // Inconnu : garage
            new Color32(0xF6, 0xE7, 0xCB, 0xFF),   // Débutant
            new Color32(0xDD, 0xEF, 0xE6, 0xFF),   // Reconnu
            new Color32(0xDC, 0xE8, 0xF7, 0xFF),   // Établi
            new Color32(0xEA, 0xDC, 0xF5, 0xFF),   // Réputé
            new Color32(0xFF, 0xF0, 0xC2, 0xFF)    // Légendaire
        };

        private static readonly Color Wood      = new Color32(0xA8, 0x6B, 0x45, 0xFF);
        private static readonly Color WoodDark  = new Color32(0x8C, 0x5A, 0x3C, 0xFF);
        private static readonly Color Floor     = new Color32(0xC9, 0x92, 0x5F, 0xFF);
        private static readonly Color Skin      = new Color32(0xF1, 0xC2, 0x7D, 0xFF);
        private static readonly Color Hair      = new Color32(0x5C, 0x3A, 0x21, 0xFF);
        private static readonly Color Blueprint = new Color32(0x1D, 0x4E, 0x89, 0xFF);
        private static readonly Color Board     = new Color32(0x2F, 0x48, 0x58, 0xFF);
        private static readonly Color BulbOff   = new Color32(0x6B, 0x7A, 0x80, 0xFF);
        private static readonly Color Steel     = new Color32(0xE6, 0x39, 0x46, 0xFF);
        private static readonly Color Support   = new Color32(0x9A, 0x9A, 0xA0, 0xFF);

        // ===================================================================
        // ÉLÉMENTS DE LA SCÈNE
        // ===================================================================

        private RectTransform root, fx, person, head, arm, bulb, panelContent, trackRoot, cart;
        private Image wall, sky, ground, bulbImage, researchFill, cartImage;
        private TextMeshProUGUI calendarMonth, calendarYear, siteLabel;
        private readonly List<RectTransform> clouds = new List<RectTransform>();
        private readonly List<Image> segments = new List<Image>();
        private readonly List<Image> supports = new List<Image>();
        private Vector2 lastTrackSize;

        // Ligne d'un projet dans la bulle
        private class ProjectView
        {
            public int id;
            public TextMeshProUGUI phase, staff, def;
            public RectTransform defIcon, progressFill;
        }

        private readonly List<ProjectView> views = new List<ProjectView>();
        private RectTransform researchIcon;
        private TextMeshProUGUI researchLabel;
        private string viewSignature = "";

        private float clock;            // temps réel écoulé hors pause
        private float animTime;
        private float nextResearchBubble;
        private float cartPosition;
        private bool bound;

        private static float MonthSeconds => GameManager.Instance.MonthSeconds;
        private float lastTickClock = -100f;

        // ===================================================================
        // CONSTRUCTION
        // ===================================================================

        /// <summary>Construit la scène dans parent (qui doit avoir une taille fixe)</summary>
        public void Build(RectTransform parent)
        {
            root = UIFactory.CreateRect(parent, "OfficeScene");
            UIFactory.Stretch(root);
            root.gameObject.AddComponent<RectMask2D>();

            // --- Pièce ---
            wall = Box(root, "Wall", WALL_COLORS[0], 0f, 0.2f, 1f, 1f).GetComponent<Image>();
            Box(root, "Floor", Floor, 0f, 0f, 1f, 0.2f);
            Box(root, "Plank1", WoodDark, 0f, 0.065f, 1f, 0.07f);
            Box(root, "Plank2", WoodDark, 0f, 0.135f, 1f, 0.14f);
            Box(root, "Baseboard", WoodDark, 0f, 0.195f, 1f, 0.215f);

            BuildWindow();
            BuildCalendar();
            BuildResearchBoard();
            BuildPerson();
            BuildDesk();
            BuildProjectPanel();

            fx = UIFactory.CreateRect(root, "FX");
            UIFactory.Stretch(fx);
        }

        private void BuildWindow()
        {
            Box(root, "WindowSill", Color.white, 0.545f, 0.285f, 0.985f, 0.31f, 6f);
            RectTransform frame = Box(root, "WindowFrame", Color.white, 0.56f, 0.3f, 0.97f, 0.96f, 18f);
            RectTransform inner = Box(frame, "Outside", new Color32(0x8E, 0xCA, 0xE6, 0xFF), 0.035f, 0.04f, 0.965f, 0.96f, 12f);
            inner.gameObject.AddComponent<RectMask2D>();
            sky = inner.GetComponent<Image>();

            Image sun = At(inner, "Sun", UIFactory.Gold, 0.84f, 0.8f, 64f, 64f, circle: true).GetComponent<Image>();
            sun.color = UIFactory.Gold;

            clouds.Add(At(inner, "Cloud1", Color.white, 0.25f, 0.82f, 120f, 38f, radius: 19f));
            clouds.Add(At(inner, "Cloud2", Color.white, 0.62f, 0.68f, 90f, 30f, radius: 15f));

            ground = Box(inner, "Ground", new Color32(0x8A, 0xB1, 0x7D, 0xFF), 0f, 0f, 1f, 0.2f).GetComponent<Image>();

            trackRoot = Box(inner, "Track", Color.clear, 0.05f, 0.14f, 0.95f, 0.8f);
            trackRoot.GetComponent<Image>().enabled = false;

            cart = At(trackRoot, "Cart", UIFactory.Gold, 0.5f, 0.5f, 30f, 18f, radius: 6f);
            cartImage = cart.GetComponent<Image>();
            cart.gameObject.SetActive(false);

            RectTransform labelRect = Box(inner, "SiteLabel", Color.clear, 0.05f, 0.3f, 0.95f, 0.62f);
            labelRect.GetComponent<Image>().enabled = false;
            siteLabel = UIFactory.CreateText(labelRect, "", 24f, UIFactory.TextMain, TextAlignmentOptions.Center, true);
            UIFactory.Stretch(siteLabel.rectTransform);
        }

        private void BuildCalendar()
        {
            RectTransform cal = Box(root, "Calendar", Color.white, 0.02f, 0.66f, 0.13f, 0.95f, 12f);
            RectTransform header = Box(cal, "Header", UIFactory.Danger, 0f, 0.66f, 1f, 1f, 12f);
            calendarMonth = UIFactory.CreateText(header, "", 22f, Color.white, TextAlignmentOptions.Center, true);
            UIFactory.Stretch(calendarMonth.rectTransform);
            RectTransform body = Box(cal, "Body", Color.clear, 0f, 0f, 1f, 0.66f);
            body.GetComponent<Image>().enabled = false;
            calendarYear = UIFactory.CreateText(body, "", 30f, UIFactory.TextMain, TextAlignmentOptions.Center, true);
            UIFactory.Stretch(calendarYear.rectTransform);
        }

        private void BuildResearchBoard()
        {
            RectTransform board = Box(root, "ResearchBoard", Board, 0.02f, 0.25f, 0.13f, 0.62f, 12f);
            TextMeshProUGUI title = UIFactory.CreateText(board, "R&D", 22f, Color.white, TextAlignmentOptions.Center, true);
            title.rectTransform.anchorMin = new Vector2(0f, 0.72f);
            title.rectTransform.anchorMax = new Vector2(1f, 0.98f);
            title.rectTransform.offsetMin = title.rectTransform.offsetMax = Vector2.zero;

            bulb = At(board, "Bulb", BulbOff, 0.5f, 0.5f, 46f, 46f, circle: true);
            bulbImage = bulb.GetComponent<Image>();
            At(board, "BulbBase", Support, 0.5f, 0.36f, 22f, 12f, radius: 4f);

            RectTransform barBg = Box(board, "Bar", new Color(1f, 1f, 1f, 0.2f), 0.14f, 0.1f, 0.86f, 0.18f, 6f);
            RectTransform fill = Box(barBg, "Fill", UIFactory.Research, 0f, 0f, 0f, 1f, 6f);
            researchFill = fill.GetComponent<Image>();
        }

        private void BuildPerson()
        {
            // Chaise
            At(root, "Chair", new Color32(0x3D, 0x40, 0x5B, 0xFF), 0.31f, 0.4f, 140f, 200f, radius: 30f);

            person = UIFactory.CreateRect(root, "Person");
            person.anchorMin = person.anchorMax = new Vector2(0.31f, 0.44f);
            person.sizeDelta = Vector2.zero;

            Offset(person, "Body", UIFactory.Primary, new Vector2(0f, -30f), new Vector2(112f, 120f), radius: 40f);
            head = Offset(person, "Head", Skin, new Vector2(0f, 62f), new Vector2(78f, 78f), circle: true);
            Offset(head, "EyeL", UIFactory.TextMain, new Vector2(-14f, 2f), new Vector2(9f, 9f), circle: true);
            Offset(head, "EyeR", UIFactory.TextMain, new Vector2(14f, 2f), new Vector2(9f, 9f), circle: true);
            Offset(head, "Hair", Hair, new Vector2(0f, 28f), new Vector2(82f, 32f), radius: 16f);

            arm = Offset(person, "Arm", UIFactory.Primary, new Vector2(36f, -14f), new Vector2(78f, 24f), radius: 12f);
            arm.pivot = new Vector2(0f, 0.5f);
            Offset(arm, "Hand", Skin, new Vector2(39f, 0f), new Vector2(24f, 24f), circle: true);
        }

        private void BuildDesk()
        {
            Box(root, "DeskTop", WoodDark, 0.15f, 0.27f, 0.53f, 0.31f, 6f);
            RectTransform front = Box(root, "DeskFront", Wood, 0.17f, 0.07f, 0.51f, 0.27f, 6f);
            At(front, "Handle", WoodDark, 0.5f, 0.6f, 60f, 10f, radius: 5f);

            At(root, "Mug", Color.white, 0.19f, 0.345f, 28f, 32f, radius: 6f);

            // Table à dessin inclinée avec un plan de coaster
            RectTransform plan = At(root, "Blueprint", Blueprint, 0.44f, 0.38f, 160f, 100f, radius: 8f);
            plan.localRotation = Quaternion.Euler(0f, 0f, 10f);
            Line(plan, new Vector2(-60f, -30f), new Vector2(-30f, 30f), 4f, Color.white);
            Line(plan, new Vector2(-30f, 30f), new Vector2(0f, -25f), 4f, Color.white);
            Line(plan, new Vector2(0f, -25f), new Vector2(30f, 10f), 4f, Color.white);
            Line(plan, new Vector2(30f, 10f), new Vector2(60f, -30f), 4f, Color.white);
        }

        private void BuildProjectPanel()
        {
            RectTransform tail = At(root, "BubbleTail", Color.white, 0.29f, 0.625f, 28f, 28f, radius: 4f);
            tail.localRotation = Quaternion.Euler(0f, 0f, 45f);

            RectTransform panel = Box(root, "ProjectBubble", Color.white, 0.15f, 0.63f, 0.545f, 0.985f, 24f);
            var shadow = panel.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.35f, 0.25f, 0.1f, 0.2f);
            shadow.effectDistance = new Vector2(0f, -4f);

            panelContent = UIFactory.CreateRect(panel, "Content");
            UIFactory.Stretch(panelContent, 18f, 18f, 12f, 10f);
            UIFactory.AddVertical(panelContent.gameObject, 4f, new RectOffset(), fitHeight: false);
        }

        // ===================================================================
        // ABONNEMENTS
        // ===================================================================

        public void Bind()
        {
            if (bound) return;
            bound = true;
            GameManager.Coasters.OnBug += HandleBug;
            GameManager.Instance.OnMonthProcessed += HandleMonth;
        }

        public void Unbind()
        {
            if (!bound) return;
            bound = false;
            if (GameManager.Coasters != null) GameManager.Coasters.OnBug -= HandleBug;
            if (GameManager.Instance != null) GameManager.Instance.OnMonthProcessed -= HandleMonth;
        }

        /// <summary>Remet la scène à zéro (nouvelle partie)</summary>
        public void ResetScene()
        {
            views.Clear();
            viewSignature = "#";
            if (fx != null)
                for (int i = fx.childCount - 1; i >= 0; i--) Destroy(fx.GetChild(i).gameObject);
        }

        private void HandleMonth(int year, int month) => lastTickClock = clock;

        /// <summary>Un bug apparaît (pastille rouge « ! ») ou est corrigé pendant les finitions (« OK »)</summary>
        private void HandleBug(CoasterProject project, int axis, bool added)
        {
            if (!isActiveAndEnabled || fx == null) return;
            ProjectView v = views.Find(x => x.id == project.id);
            if (v == null) return;

            if (!added)
            {
                UIEffects.Pulse(v.defIcon, 0.4f);
                RectTransform ok = MakeBubble(UIFactory.Success, "OK", 44f);
                ok.position = v.defIcon.position;
                UIEffects.FloatUp(ok, 70f, 1.1f);
                return;
            }

            RectTransform bubble = MakeBubble(UIFactory.Defect, "!", BUBBLE_SIZE);
            float scale = root.lossyScale.x;
            bubble.position = head.position + new Vector3(Random.Range(-60f, 60f), Random.Range(30f, 70f), 0f) * scale;
            RectTransform target = v.defIcon;
            UIEffects.FlyTo(bubble, target, () =>
            {
                UIEffects.Pulse(target, 0.45f);
                AudioManager.Play(Sfx.Pop);
            });
        }

        // ===================================================================
        // MISE À JOUR
        // ===================================================================

        private void Update()
        {
            if (root == null || GameManager.Instance == null || !GameManager.Instance.IsInitialized) return;

            float dt = Time.unscaledDeltaTime;
            animTime += dt;
            // Horloge de la scène : elle s'arrête avec le temps du jeu
            float gameDt = GameManager.Instance.IsTimeRunning ? dt : 0f;
            clock += gameDt;

            SyncViews();
            UpdateRoom();
            UpdatePanel();
            UpdateResearch(dt);
            UpdatePerson();
            UpdateTrack(dt);
        }

        private void UpdateRoom()
        {
            TimeManager time = GameManager.Time;
            int level = (int)GameManager.Reputation.CurrentLevel;
            wall.color = WALL_COLORS[Mathf.Clamp(level, 0, WALL_COLORS.Length - 1)];

            calendarMonth.text = TimeManager.GetMonthName(time.CurrentMonth).Substring(0, 3).ToUpperInvariant();
            calendarYear.text = time.CurrentYear.ToString();

            switch (time.CurrentSeason)
            {
                case Season.Winter: sky.color = new Color32(0xC9, 0xDD, 0xEA, 0xFF); ground.color = new Color32(0xF1, 0xF5, 0xF8, 0xFF); break;
                case Season.Spring: sky.color = new Color32(0xA8, 0xDA, 0xEC, 0xFF); ground.color = new Color32(0x9C, 0xCC, 0x7F, 0xFF); break;
                case Season.Summer: sky.color = new Color32(0x8E, 0xCA, 0xE6, 0xFF); ground.color = new Color32(0x8A, 0xB1, 0x5D, 0xFF); break;
                default:            sky.color = new Color32(0xF2, 0xC6, 0x9B, 0xFF); ground.color = new Color32(0xB8, 0x8B, 0x4A, 0xFF); break;
            }

            // Nuages qui dérivent
            for (int i = 0; i < clouds.Count; i++)
            {
                RectTransform c = clouds[i];
                float x = Mathf.Repeat(0.25f + i * 0.4f + animTime * (0.012f + i * 0.006f), 1.3f) - 0.15f;
                c.anchorMin = c.anchorMax = new Vector2(x, c.anchorMin.y);
            }
        }

        // ---------------------------------------------------------------
        // Bulle des projets
        // ---------------------------------------------------------------

        private void SyncViews()
        {
            var projects = GameManager.Coasters.Projects;
            ResearchProject research = MainResearch();
            string signature = research != null ? research.kind + research.targetId : "-";
            foreach (CoasterProject p in projects) signature += "|" + p.id;
            if (signature == viewSignature) return;
            viewSignature = signature;

            views.Clear();
            for (int i = panelContent.childCount - 1; i >= 0; i--) Destroy(panelContent.GetChild(i).gameObject);

            if (projects.Count == 0)
            {
                TextMeshProUGUI idle = UIFactory.CreateText(panelContent,
                    "Aucune conception en cours.\n<size=20>Acceptez un contrat, puis planifiez l'attraction dans l'Atelier.</size>",
                    24f, UIFactory.TextMuted, TextAlignmentOptions.Center);
                UIFactory.SetHeight(idle.rectTransform, 120f);
            }

            foreach (CoasterProject p in projects) views.Add(BuildProjectRow(p));

            // Ligne de recherche
            RectTransform row = UIFactory.CreateRow(panelContent, 30f, 8f);
            row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            researchIcon = (RectTransform)UIFactory.CreateCircle(row, UIFactory.Research, 22f).transform;
            researchLabel = UIFactory.CreateText(row, "", 20f, UIFactory.TextMuted, TextAlignmentOptions.MidlineLeft);
            researchLabel.textWrappingMode = TextWrappingModes.NoWrap;
            researchLabel.overflowMode = TextOverflowModes.Ellipsis;
            UIFactory.SetWidth(researchLabel.rectTransform, 300f, 1f);
        }

        private ProjectView BuildProjectRow(CoasterProject p)
        {
            var v = new ProjectView { id = p.id };

            // Ligne 1 : nom + phase
            RectTransform line1 = UIFactory.CreateRow(panelContent, 26f, 8f);
            CoasterData type = GameDatabase.GetCoaster(p.design.coasterId);
            TextMeshProUGUI name = UIFactory.CreateText(line1, type != null ? type.coasterName : p.name, 22f, UIFactory.TextMain, TextAlignmentOptions.MidlineLeft, true);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.overflowMode = TextOverflowModes.Ellipsis;
            UIFactory.SetWidth(name.rectTransform, 200f, 1f);
            v.phase = UIFactory.CreateText(line1, "", 20f, UIFactory.TextMuted, TextAlignmentOptions.MidlineRight, true);
            UIFactory.SetWidth(v.phase.rectTransform, 150f);

            // Ligne 2 : barre de progression
            v.progressFill = UIFactory.CreateProgressBarImage(panelContent, p.Progress, UIFactory.Success, 12f);

            // Ligne 3 : salariés affectés et bugs
            RectTransform line3 = UIFactory.CreateRow(panelContent, 28f, 14f);
            line3.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            v.staff = UIFactory.CreateText(line3, "", 20f, UIFactory.TextMuted, TextAlignmentOptions.MidlineLeft);
            v.staff.textWrappingMode = TextWrappingModes.NoWrap;
            UIFactory.SetWidth(v.staff.rectTransform, 170f);
            v.def = UIFactory.CreateCounter(line3, UIFactory.Defect, "0", out v.defIcon, 24f);
            v.def.fontSize = 22f;
            return v;
        }

        private void UpdatePanel()
        {
            foreach (ProjectView v in views)
            {
                CoasterProject p = FindProject(v.id);
                if (p == null) continue;
                v.def.text = p.defects.ToString();
                int staff = p.TotalStaff;
                v.staff.text = staff > 0 ? $"{staff} salarié(s)" : "<color=#E63946>Personne dessus</color>";

                ProjectPhase phase = p.phase;
                Color phaseColor = phase == ProjectPhase.Design ? UIFactory.Research
                                 : phase == ProjectPhase.Testing ? UIFactory.Success
                                 : phase == ProjectPhase.Finishing ? UIFactory.Gold : UIFactory.Sensation;
                v.phase.text = $"<color={UIFactory.Hex(phaseColor)}>{p.PhaseLabel}</color>";
                v.progressFill.anchorMax = new Vector2(p.Progress, 1f);
            }

            ResearchProject r = MainResearch();
            if (researchLabel != null)
            {
                int left = r != null ? GameManager.Research.MonthsRemaining(r) : 0;
                int others = GameManager.Research.Projects.Count - 1;
                researchLabel.text = r != null
                    ? $"Recherche : <b>{ResearchManager.TargetName(r.kind, r.targetId)}</b> ({(left >= 0 ? $"{left} mois" : "sans chercheur")})" +
                      (others > 0 ? $" +{others}" : "")
                    : "Aucune recherche en cours";
            }
        }

        /// <summary>Recherche la plus avancée (null si aucune)</summary>
        private static ResearchProject MainResearch()
        {
            ResearchProject best = null;
            if (GameManager.Research == null) return null;
            foreach (ResearchProject r in GameManager.Research.Projects)
                if (best == null || r.Progress > best.Progress) best = r;
            return best;
        }

        private static CoasterProject FindProject(int id)
        {
            foreach (CoasterProject p in GameManager.Coasters.Projects) if (p.id == id) return p;
            return null;
        }

        private RectTransform MakeBubble(Color color, string label, float size)
        {
            RectTransform rt = UIFactory.CreateRect(fx, "Bubble");
            rt.sizeDelta = new Vector2(size, size);
            Image img = rt.gameObject.AddComponent<Image>();
            UISprites.MakeCircle(img);
            img.color = color;
            img.raycastTarget = false;
            var outline = rt.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 1f, 1f, 0.9f);
            outline.effectDistance = new Vector2(2f, -2f);

            TextMeshProUGUI t = UIFactory.CreateText(rt, label, size * 0.42f, Color.white, TextAlignmentOptions.Center, true);
            UIFactory.Stretch(t.rectTransform);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            return rt;
        }

        // ---------------------------------------------------------------
        // Recherche
        // ---------------------------------------------------------------

        private void UpdateResearch(float dt)
        {
            ResearchProject r = MainResearch();
            bool researching = r != null;

            float glow = researching ? 0.75f + 0.25f * Mathf.Sin(animTime * 5f) : 0f;
            bulbImage.color = researching ? Color.Lerp(BulbOff, UIFactory.Gold, glow) : BulbOff;

            RectTransform fill = researchFill.rectTransform;
            fill.anchorMax = new Vector2(researching ? r.Progress : 0f, 1f);

            // Bulles de recherche seulement quand un mois vient d'être joué
            bool monthRunning = GameManager.Instance.IsTimeRunning || clock - lastTickClock < MonthSeconds;
            if (!researching || !monthRunning || researchIcon == null) return;
            nextResearchBubble -= dt * 2f;
            if (nextResearchBubble > 0f) return;
            nextResearchBubble = Random.Range(RESEARCH_BUBBLE_MIN, RESEARCH_BUBBLE_MAX);

            RectTransform b = MakeBubble(UIFactory.Research, "R", 40f);
            b.position = bulb.position;
            RectTransform target = researchIcon;
            UIEffects.FlyTo(b, target, () => UIEffects.Pulse(target, 0.5f), 0.3f, 0.6f);
        }

        // ---------------------------------------------------------------
        // Personnage
        // ---------------------------------------------------------------

        private void UpdatePerson()
        {
            bool working = GameManager.Coasters.Projects.Count > 0 || (GameManager.Research != null && GameManager.Research.Projects.Count > 0);
            if (working)
            {
                head.anchoredPosition = new Vector2(0f, 62f + Mathf.Sin(animTime * 7f) * 3f);
                arm.localRotation = Quaternion.Euler(0f, 0f, -10f + Mathf.Sin(animTime * 11f) * 14f);
            }
            else
            {
                head.anchoredPosition = new Vector2(0f, 62f + Mathf.Sin(animTime * 1.5f) * 1.5f);
                arm.localRotation = Quaternion.Euler(0f, 0f, -25f);
            }
        }

        // ---------------------------------------------------------------
        // Chantier vu par la fenêtre
        // ---------------------------------------------------------------

        private void UpdateTrack(float dt)
        {
            Vector2 size = trackRoot.rect.size;
            if (size.x <= 1f) return;
            if (segments.Count == 0 || size != lastTrackSize) BuildTrack(size);

            CoasterManager cm = GameManager.Coasters;
            CoasterProject project = cm.Projects.Count > 0 ? cm.Projects[0] : null;
            BuiltCoaster last = cm.BuiltCoasters.Count > 0 ? cm.BuiltCoasters[cm.BuiltCoasters.Count - 1] : null;

            string coasterId = project != null ? project.design.coasterId : last?.coasterId;
            bool wooden = coasterId == null || coasterId == "wooden";
            float visible = project != null ? project.Progress : last != null ? 1f : 0f;

            Color trackColor = wooden ? WoodDark : Steel;
            Color supportColor = wooden ? Wood : Support;
            for (int i = 0; i < TRACK_SEGMENTS; i++)
            {
                float start = (float)i / TRACK_SEGMENTS;
                float alpha = Mathf.Clamp01((visible - start) * TRACK_SEGMENTS);
                segments[i].color = new Color(trackColor.r, trackColor.g, trackColor.b, alpha);
                supports[i].color = new Color(supportColor.r, supportColor.g, supportColor.b, alpha * 0.8f);
            }

            siteLabel.text = project != null ? "" : last != null ? "" : "Terrain à bâtir";

            // Wagon : sur le dernier coaster livré, quand aucun chantier n'est en cours
            bool showCart = project == null && last != null;
            cart.gameObject.SetActive(showCart);
            if (!showCart) return;

            cartPosition = Mathf.Repeat(cartPosition + dt * CART_SPEED, 1f);
            Vector2 p = TrackPoint(cartPosition, size);
            Vector2 q = TrackPoint(Mathf.Min(1f, cartPosition + 0.01f), size);
            cart.anchorMin = cart.anchorMax = new Vector2(0.5f, 0.5f);
            cart.anchoredPosition = p + new Vector2(0f, TRACK_THICKNESS);
            cart.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(q.y - p.y, q.x - p.x) * Mathf.Rad2Deg);
            cartImage.color = UIFactory.Gold;
        }

        private void BuildTrack(Vector2 size)
        {
            lastTrackSize = size;
            foreach (Image s in segments) Destroy(s.gameObject);
            foreach (Image s in supports) Destroy(s.gameObject);
            segments.Clear();
            supports.Clear();

            for (int i = 0; i < TRACK_SEGMENTS; i++)
            {
                Vector2 a = TrackPoint((float)i / TRACK_SEGMENTS, size);
                Vector2 b = TrackPoint((float)(i + 1) / TRACK_SEGMENTS, size);

                // Pilier sous le milieu du segment
                Vector2 mid = (a + b) / 2f;
                float bottom = -size.y / 2f;
                Image support = Line(trackRoot, new Vector2(mid.x, bottom), mid, 3f, Support);
                supports.Add(support);

                Image seg = Line(trackRoot, a, b, TRACK_THICKNESS, WoodDark);
                segments.Add(seg);
            }
            cart.SetAsLastSibling();
        }

        /// <summary>Point du circuit (u de 0 à 1) en coordonnées locales centrées de trackRoot</summary>
        internal static Vector2 TrackPoint(float u, Vector2 size)
        {
            u = Mathf.Clamp01(u);
            int i = 0;
            while (i < TRACK_PROFILE.Length - 2 && u > TRACK_PROFILE[i + 1].x) i++;
            Vector2 p0 = TRACK_PROFILE[i], p1 = TRACK_PROFILE[i + 1];
            float k = Mathf.InverseLerp(p0.x, p1.x, u);
            float h = Mathf.Lerp(p0.y, p1.y, UIEffects.EaseInOut(k));
            return new Vector2((u - 0.5f) * size.x, (h - 0.5f) * size.y);
        }

        // ===================================================================
        // FORMES
        // ===================================================================

        /// <summary>Rectangle placé par ancres relatives (0 à 1) dans parent</summary>
        private static RectTransform Box(Transform parent, string name, Color color, float x0, float y0, float x1, float y1, float radius = 0f)
        {
            RectTransform rt = UIFactory.CreatePanel(parent, name, color);
            rt.anchorMin = new Vector2(x0, y0);
            rt.anchorMax = new Vector2(x1, y1);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            if (radius > 0f) UISprites.MakeRounded(rt.GetComponent<Image>(), radius);
            return rt;
        }

        /// <summary>Forme de taille fixe centrée sur un point relatif (ax, ay) de parent</summary>
        private static RectTransform At(Transform parent, string name, Color color, float ax, float ay, float w, float h, bool circle = false, float radius = 0f)
        {
            RectTransform rt = UIFactory.CreatePanel(parent, name, color);
            rt.anchorMin = rt.anchorMax = new Vector2(ax, ay);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = Vector2.zero;
            Image img = rt.GetComponent<Image>();
            if (circle) UISprites.MakeCircle(img);
            else if (radius > 0f) UISprites.MakeRounded(img, radius);
            return rt;
        }

        /// <summary>Forme de taille fixe décalée par rapport au centre de parent</summary>
        private static RectTransform Offset(Transform parent, string name, Color color, Vector2 position, Vector2 size, bool circle = false, float radius = 0f)
        {
            RectTransform rt = At(parent, name, color, 0.5f, 0.5f, size.x, size.y, circle, radius);
            rt.anchoredPosition = position;
            return rt;
        }

        /// <summary>Trait entre deux points (coordonnées centrées de parent)</summary>
        internal static Image Line(Transform parent, Vector2 a, Vector2 b, float thickness, Color color)
        {
            RectTransform rt = UIFactory.CreatePanel(parent, "Line", color);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            Vector2 d = b - a;
            rt.sizeDelta = new Vector2(d.magnitude + thickness * 0.5f, thickness);
            rt.anchoredPosition = a;
            rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            return rt.GetComponent<Image>();
        }

        private void OnDestroy() => Unbind();
    }
}
