using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using CoasterInc.Core;
using CoasterInc.Data;
using CoasterInc.Systems;

namespace CoasterInc.UI
{
    /// <summary>
    /// Interface du prototype jouable (étapes 1 à 3), entièrement construite en code.
    /// Mobile portrait : barre d'état en haut, contenu défilant, onglets en bas
    /// (Contrats, Atelier, Recherche, Journal).
    ///
    /// Elle désactive l'ancien Canvas de test de la scène et démarre une partie.
    /// À remplacer par la vraie UI (étape 6) : elle ne contient aucune règle de jeu,
    /// uniquement de l'affichage et des appels aux managers.
    /// </summary>
    public class TestGameplayUI : MonoBehaviour
    {
        // ===================================================================
        // RÉGLAGES
        // ===================================================================

        [Header("=== PROTOTYPE ===")]
        [Tooltip("Pour les tests : passer l'accueil et lancer directement une partie")]
        [SerializeField] private bool skipMainMenu = false;

        [Tooltip("Difficulté de la partie lancée automatiquement")]
        [SerializeField] private GameDifficulty difficulty = GameDifficulty.Normal;


        private const int MAX_LOG_LINES = 60;
        private const float TOP_BAR_HEIGHT = 150f;
        // Scène du bureau : en portrait, bandeau au-dessus du tableau de bord (part de la hauteur disponible) ;
        // sur un écran large (paysage, fenêtre Game de l'éditeur), colonne à gauche
        private const float SCENE_SHARE = 0.34f;
        private const float SCENE_MIN_HEIGHT = 420f;
        private const float SCENE_MAX_HEIGHT = 560f;
        private const float WIDE_ASPECT = 0.8f;          // largeur / hauteur au-delà de laquelle l'écran est « large »
        private const float WIDE_SCENE_SHARE = 0.55f;
        private const float TAB_BAR_HEIGHT = 150f;
        // Boutons compacts (sous-onglets, réglages) : pas de boutons géants
        private const float SUB_TAB_HEIGHT = 60f;
        private const float SMALL_BUTTON_HEIGHT = 60f;
        private const float SMALL_BUTTON_FONT = 24f;
        private const float TOAST_SECONDS = 3f;
        private const float MONTH_BAR_HEIGHT = 6f;
        private const float OPTION_HEIGHT = 70f;          // bouton d'option de l'Atelier (deux lignes)
        private const float STEP_BUTTON_WIDTH = 80f;      // boutons -10 / -1 / +1 / +10
        private const float CHART_HEIGHT = 360f;          // graphique d'un axe (écran Production)
        private const float PREVIEW_CHART_HEIGHT = 200f;  // aperçu d'un axe (page Planning)
        private const float BLUEPRINT_HEIGHT = 500f;      // plan de l'attraction
        private const float SPEED_BUTTON_WIDTH = 64f;     // boutons x1 / x2 / x3
        private static readonly Color PauseButton = new Color32(0xE7, 0x6F, 0x51, 0xFF);

        private static readonly Color TopButton = new Color32(0x3B, 0x63, 0x70, 0xFF);

        // ===================================================================
        // ÉTAT INTERNE
        // ===================================================================

        private enum Tab { Office, Contracts, Workshop, Research, Journal }
        private enum WorkshopPage { Track, Elements, Planning, Summary }

        private Canvas canvas;
        private RectTransform safeRoot;
        private Rect lastSafeArea;
        private Vector2 lastLayoutSize;

        private TextMeshProUGUI txtDate, txtMoney, txtReputation;
        private Image playImage;
        private TextMeshProUGUI playLabel;
        private readonly Image[] speedImages = new Image[GameConstants.TIME_SPEEDS.Length];
        private readonly TextMeshProUGUI[] speedLabels = new TextMeshProUGUI[GameConstants.TIME_SPEEDS.Length];
        private RectTransform monthFill;
        private readonly Image[] tabImages = new Image[5];
        private readonly TextMeshProUGUI[] tabLabels = new TextMeshProUGUI[5];

        private RectTransform content;
        private ScrollRect scroll;
        private RectTransform overlay;
        private RectTransform popup;
        private RectTransform fxLayer;
        private OfficeScene scene;
        private IntroPanel intro;
        private MainMenu mainMenu;
        private RectTransform techSheet;
        private string selectedTechId;
        private bool showPatents;
        private bool showCompany;
        private bool showOffers;

        private float lastMoney = float.NaN;

        // Inaugurations à présenter (le résultat du contrat arrive juste après la fin du chantier)
        private readonly Queue<CoasterProject> deliveries = new Queue<CoasterProject>();
        private readonly Dictionary<int, Contract> contractResults = new Dictionary<int, Contract>();
        private bool firstContractTip, firstProjectTip;

        private Tab currentTab = Tab.Office;
        private Tab lastBuiltTab = Tab.Office;
        private RectTransform sceneArea, middle;
        private bool dirty;

        private int workshopContractId = -1;
        private CoasterDesign draft;
        private WorkshopPage workshopPage = WorkshopPage.Track;
        private enum WorkshopView { Design, Production, Team }
        private WorkshopView workshopView = WorkshopView.Design;   // sous-onglet de l'Atelier
        private bool showCandidates;            // Équipe : Recrutement (sinon Mes salariés)
        private int productionProjectId = -1;

        private readonly List<string> logLines = new List<string>();


        // Raccourcis
        private static GameManager GM => GameManager.Instance;
        private static int Year => GameManager.Time != null ? GameManager.Time.CurrentYear : GameConstants.STARTING_YEAR;

        // ===================================================================
        // LIFECYCLE
        // ===================================================================

        private void Start()
        {
            UIFactory.EnsureEventSystem();
            BuildLayout();
            DisableLegacyCanvases();
            Subscribe();
            scene.Bind();

            if (skipMainMenu) GM.StartNewGame(difficulty);
            else ShowMainMenu();

            MarkDirty();
        }

        private void OnDestroy()
        {
            Unsubscribe();
            if (scene != null) scene.Unbind();
        }

        private void Update()
        {
            if (Screen.safeArea != lastSafeArea) ApplySafeArea();
            if (safeRoot != null && safeRoot.rect.size != lastLayoutSize) MarkDirty();
            if (monthFill != null && GM.IsInitialized) monthFill.anchorMax = new Vector2(GM.MonthFraction, 1f);
        }

        private void LateUpdate()
        {
            // Inauguration à présenter (une à la fois, jamais par-dessus la présentation)
            if (deliveries.Count > 0 && popup == null && intro == null && overlay == null && mainMenu == null)
                ShowInauguration(deliveries.Dequeue());

            if (!dirty) return;
            dirty = false;
            Refresh();
        }

        private void MarkDirty() => dirty = true;

        // ===================================================================
        // ABONNEMENTS
        // ===================================================================

        private void Subscribe()
        {
            GameManager gm = GM;
            gm.OnMonthProcessed += HandleMonth;
            gm.OnGamePaused     += MarkDirty;
            gm.OnGameResumed    += MarkDirty;
            gm.OnGameOver       += HandleGameOver;
            gm.OnNewGameStarted += HandleNewGame;
            gm.OnGameLoaded     += HandleGameLoaded;
            gm.OnPlayStateChanged += MarkDirty;

            GameManager.Time.OnYearPassed           += HandleYear;
            GameManager.Time.OnTimeSpeedChanged     += HandleSpeedChanged;
            GameManager.Finance.OnMoneyChanged      += HandleMoney;
            GameManager.Reputation.OnLevelUnlocked  += HandleLevel;

            ContractSystem cs = GameManager.Contracts;
            cs.OnContractAccepted  += HandleContractAccepted;
            cs.OnContractCompleted += HandleContractCompleted;
            cs.OnContractFailed    += HandleContractFailed;
            cs.OnContractExpired   += HandleContractExpired;
            cs.OnContractsGenerated += HandleContractsGenerated;

            TechnologyManager tm = GameManager.Technologies;
            tm.OnResearchStarted   += HandleResearchStarted;
            tm.OnResearchCompleted += HandleResearchCompleted;

            PatentManager pm = GameManager.Patents;
            pm.OnPatentGranted     += HandlePatent;
            pm.OnPatentLost        += HandlePatentLost;
            pm.OnRoyaltiesReceived += HandleRoyalties;

            CoasterManager cm = GameManager.Coasters;
            cm.OnProjectStarted   += HandleProjectStarted;
            cm.OnProjectReady     += HandleProjectReady;
            cm.OnProjectCompleted += HandleProjectCompleted;
            cm.OnProjectCancelled += HandleProjectCancelled;
            cm.OnAxisCompleted    += HandleAxisCompleted;
            GameManager.Staff.OnStaffChanged += MarkDirty;
            GameManager.Staff.OnSkillUp += HandleSkillUp;
        }

        private void Unsubscribe()
        {
            GameManager gm = FindAnyObjectByType<GameManager>();
            if (gm == null) return;

            gm.OnMonthProcessed -= HandleMonth;
            gm.OnGamePaused     -= MarkDirty;
            gm.OnGameResumed    -= MarkDirty;
            gm.OnGameOver       -= HandleGameOver;
            gm.OnNewGameStarted -= HandleNewGame;
            gm.OnGameLoaded     -= HandleGameLoaded;
            gm.OnPlayStateChanged -= MarkDirty;

            if (GameManager.Time != null)
            {
                GameManager.Time.OnYearPassed       -= HandleYear;
                GameManager.Time.OnTimeSpeedChanged -= HandleSpeedChanged;
            }
            if (GameManager.Finance != null)    GameManager.Finance.OnMoneyChanged -= HandleMoney;
            if (GameManager.Reputation != null) GameManager.Reputation.OnLevelUnlocked -= HandleLevel;

            if (GameManager.Contracts != null)
            {
                ContractSystem cs = GameManager.Contracts;
                cs.OnContractAccepted  -= HandleContractAccepted;
                cs.OnContractCompleted -= HandleContractCompleted;
                cs.OnContractFailed    -= HandleContractFailed;
                cs.OnContractExpired   -= HandleContractExpired;
                cs.OnContractsGenerated -= HandleContractsGenerated;
            }
            if (GameManager.Technologies != null)
            {
                TechnologyManager tm = GameManager.Technologies;
                tm.OnResearchStarted   -= HandleResearchStarted;
                tm.OnResearchCompleted -= HandleResearchCompleted;
            }
            if (GameManager.Patents != null)
            {
                PatentManager pm = GameManager.Patents;
                pm.OnPatentGranted     -= HandlePatent;
                pm.OnPatentLost        -= HandlePatentLost;
                pm.OnRoyaltiesReceived -= HandleRoyalties;
            }
            if (GameManager.Coasters != null)
            {
                CoasterManager cm = GameManager.Coasters;
                cm.OnProjectStarted   -= HandleProjectStarted;
                cm.OnProjectReady     -= HandleProjectReady;
                cm.OnProjectCompleted -= HandleProjectCompleted;
                cm.OnProjectCancelled -= HandleProjectCancelled;
                cm.OnAxisCompleted    -= HandleAxisCompleted;
            }
            if (GameManager.Staff != null)
            {
                GameManager.Staff.OnStaffChanged -= MarkDirty;
                GameManager.Staff.OnSkillUp -= HandleSkillUp;
            }
        }

        // ===================================================================
        // CALLBACKS
        // ===================================================================

        private void HandleMonth(int year, int month) => MarkDirty();
        private void HandleMoney(float money)
        {
            // Montant flottant « +12 000 € » / « -2 500 € » au-dessus de la trésorerie
            if (!float.IsNaN(lastMoney) && txtMoney != null)
            {
                float delta = money - lastMoney;
                if (Mathf.Abs(delta) >= 1f)
                {
                    TextMeshProUGUI t = UIFactory.CreateText(fxLayer, (delta > 0 ? "+" : "") + UIFactory.Money(delta), 36f,
                                                             delta > 0 ? UIFactory.Gold : new Color32(0xFF, 0x8A, 0x8A, 0xFF),
                                                             TextAlignmentOptions.Left, true);
                    t.textWrappingMode = TextWrappingModes.NoWrap;
                    t.rectTransform.sizeDelta = new Vector2(400f, 50f);
                    t.rectTransform.pivot = new Vector2(0f, 0.5f);
                    t.rectTransform.position = txtMoney.rectTransform.position
                                             + new Vector3(Random.Range(0f, 80f), 10f, 0f) * canvas.transform.lossyScale.x;
                    UIEffects.FloatUp(t.rectTransform, 80f, 1.6f);
                }
            }
            if (!float.IsNaN(lastMoney) && money - lastMoney >= 1f) AudioManager.Play(Sfx.Coin);
            lastMoney = money;
            MarkDirty();
        }
        private void HandleSpeedChanged(float speed, bool paused) => MarkDirty();
        private void HandleYear(int year) => Log($"<b>Nouvelle année : {year}</b>");
        private void HandleLevel(ReputationLevel level) => Log($"<color={UIFactory.Hex(UIFactory.Accent)}>Nouveau niveau de réputation : {ReputationManager.GetLevelName(level)} !</color>");

        private void HandleNewGame()
        {
            ResetInterface();
            firstContractTip = firstProjectTip = false;
            showOffers = true;                  // aucun contrat au départ : ouvrir sur les offres
            Log($"Votre société ouvre ses portes en {GameManager.Time.FormattedDate}. Acceptez un premier contrat !");

            if (GameSettings.ShowIntro) OpenIntro();
        }

        /// <summary>Partie chargée depuis une sauvegarde : l'interface repart de zéro, sans présentation</summary>
        private void HandleGameLoaded()
        {
            ResetInterface();
            firstContractTip = firstProjectTip = true;
            showOffers = GameManager.Contracts.ActiveContracts.Count == 0;
            Log($"Partie reprise : <b>{GM.CompanyName}</b>, {GameManager.Time.FormattedDate}.");
            Toast("Partie chargée : touchez « Lecture » pour reprendre.", UIFactory.Success);
        }

        private void ResetInterface()
        {
            logLines.Clear();
            workshopContractId = -1;
            draft = null;
            workshopView = WorkshopView.Design;
            productionProjectId = -1;
            HideTechSheet();
            selectedTechId = null;
            HideOverlay();
            HidePopup();
            deliveries.Clear();
            contractResults.Clear();
            lastMoney = GameManager.Finance.CurrentMoney;
            scene.ResetScene();
            currentTab = Tab.Office;
            MarkDirty();
        }

        /// <summary>Un salarié progresse : petit message encourageant</summary>
        private void HandleSkillUp(StaffMember m, int axis)
        {
            string axisName = ProductionModel.AxisName(ProductionModel.Axes[axis]);
            Log($"<color={UIFactory.Hex(UIFactory.Success)}>{m.name} progresse en {axisName.ToLowerInvariant()} : {m.skills[axis]:0.0}</color>");
            Toast($"{m.name} progresse : {axisName} {m.skills[axis]:0.0}", UIFactory.Success);
        }

        /// <summary>Ouvre la présentation du jeu (le temps est arrêté pendant la lecture)</summary>
        private void OpenIntro()
        {
            if (intro != null) return;
            bool wasPaused = GM.IsPaused;
            GM.SetPause(true);
            intro = IntroPanel.Show(canvas.transform, () =>
            {
                intro = null;
                if (!wasPaused) GM.SetPause(false);
                Log($"Bienvenue chez <b>{GM.CompanyName}</b> !");
                MarkDirty();
            });
        }

        private void HandleContractsGenerated(List<Contract> list) => MarkDirty();
        private void HandleContractExpired(Contract c) => MarkDirty();

        private void HandleContractAccepted(Contract c)
        {
            Log($"Contrat accepté : {c.title} ({c.clientName}), {UIFactory.Money(c.fee)} d'honoraires à la livraison.");
            if (!firstContractTip)
            {
                firstContractTip = true;
                Toast("Contrat signé ! Touchez « Concevoir » pour dessiner le coaster dans l'Atelier.", UIFactory.TabColors[2]);
            }
        }

        private void HandleContractCompleted(Contract c)
        {
            contractResults[c.id] = c;
            string details = "";
            if (c.latePenalty > 0f) details += $", retard de {c.monthsLateAtDelivery} mois : -{UIFactory.Money(c.latePenalty)}";
            if (c.qualityBonus > 0f) details += $", prime de qualité : +{UIFactory.Money(c.qualityBonus)}";
            Log($"<color={UIFactory.Hex(UIFactory.Success)}>Contrat livré : {c.title} ! Honoraires versés : {UIFactory.Money(c.finalPayment)} " +
                $"(qualité {c.deliveredQuality:P0}{details}).</color>");
        }

        private void HandleContractFailed(Contract c)
        {
            contractResults[c.id] = c;
            string penalty = c.latePenalty > 0f ? $", indemnité de {UIFactory.Money(c.latePenalty)}" : "";
            Log($"<color={UIFactory.Hex(UIFactory.Danger)}>Contrat perdu : {c.title} ({c.failureReason}{penalty}).</color>");
            Toast($"Contrat perdu : {c.title}", UIFactory.Danger);
            AudioManager.Play(Sfx.Fail);
        }

        private void HandleResearchStarted(TechnologyData t) => Log($"Recherche lancée : {t.technologyName}.");
        private void HandleResearchCompleted(TechnologyData t)
        {
            Log($"<color={UIFactory.Hex(UIFactory.Success)}>Recherche terminée : {t.technologyName} !</color>");
            Toast($"Nouvelle technologie : {t.technologyName} !", UIFactory.Research);
            AudioManager.Play(Sfx.Success);
        }

        private void HandlePatent(PatentData p)
        {
            Log($"<color={UIFactory.Hex(UIFactory.Accent)}>Brevet déposé : {p.patentName} ! Valable {GameConstants.PATENT_DURATION_YEARS} ans : la concurrence vous versera une redevance.</color>");
            Toast($"Brevet déposé : {p.patentName} !", UIFactory.Gold);
            AudioManager.Play(Sfx.Success);
            MarkDirty();
        }

        private void HandlePatentLost(PatentData p)
        {
            Log($"<color={UIFactory.Hex(UIFactory.Danger)}>Course perdue : la concurrence a déposé « {p.patentName} » avant vous.</color>");
            Toast($"Course perdue : « {p.patentName} » déposé par la concurrence", UIFactory.Danger);
            AudioManager.Play(Sfx.Fail);
            MarkDirty();
        }

        private void HandleRoyalties(float amount, List<string> techs)
        {
            Log($"Redevances de brevets : +{UIFactory.Money(amount)} (la concurrence exploite : {string.Join(", ", techs)}).");
            Toast($"Redevances de brevets : +{UIFactory.Money(amount)}", UIFactory.Gold);
        }

        private void HandleProjectStarted(CoasterProject p)
        {
            string payer = p.contractId >= 0 ? "payés par le client" : "à votre charge";
            Log($"Construction lancée : {p.name} ({p.monthsTotal} mois, {UIFactory.Money(p.totalCost)} {payer}).");
            if (!firstProjectTip)
            {
                firstProjectTip = true;
                Toast("Production lancée ! Affectez des salariés à chaque axe avec + et - pour suivre les pointillés.", UIFactory.Sensation);
            }
        }

        private void HandleProjectReady(CoasterProject p)
        {
            Log($"<color={UIFactory.Hex(UIFactory.Success)}>Construction terminée : {p.name}. Livrez-le quand vous voulez : en attendant, l'équipe peaufine (bugs corrigés, petit gain de qualité).</color>");
            Toast($"{p.name} est prêt : touchez « Livrer » quand vous le souhaitez.", UIFactory.Success);
            AudioManager.Play(Sfx.Success);
            MarkDirty();
        }

        /// <summary>Un axe atteint son objectif : les salariés restés dessus peaufinent (D52)</summary>
        private void HandleAxisCompleted(CoasterProject p, int axis)
        {
            if (p.AllAxesDone) return;          // le message « Construction terminée » suit
            string name = ProductionModel.AxisName(ProductionModel.Axes[axis]);
            Log($"<color={UIFactory.Hex(UIFactory.Gold)}>{p.name} : objectif atteint en {name.ToLowerInvariant()}.</color> Laissez du monde dessus pour peaufiner, ou renforcez les autres axes.");
            bool watching = currentTab == Tab.Workshop && workshopView == WorkshopView.Production && productionProjectId == p.id;
            if (!watching)
            {
                Toast($"Objectif atteint : {name}", UIFactory.Gold);
                AudioManager.Play(Sfx.Success);
            }
            MarkDirty();
        }

        /// <summary>Livraison décidée par le joueur</summary>
        private void Deliver(int projectId)
        {
            if (!GameManager.Coasters.DeliverProject(projectId, out string reason))
                Log($"<color={UIFactory.Hex(UIFactory.Danger)}>Livraison impossible : {reason}</color>");
            MarkDirty();
        }

        private void HandleProjectCompleted(CoasterProject p)
        {
            Log($"Coaster terminé : {p.name}, note du public {p.PublicScore:0.0}/10.");
            deliveries.Enqueue(p);
        }
        private void HandleProjectCancelled(CoasterProject p) => Log($"<color={UIFactory.Hex(UIFactory.Warning)}>Construction arrêtée : {p.name}.</color>");

        private void HandleGameOver(string message)
        {
            Log($"<color={UIFactory.Hex(UIFactory.Danger)}><b>{message}</b></color>");
            ShowOverlay(message);
        }

        // ===================================================================
        // JOURNAL
        // ===================================================================

        private void Log(string message)
        {
            string date = GameManager.Time != null ? GameManager.Time.FormattedDate : "";
            logLines.Insert(0, $"<color={UIFactory.Hex(UIFactory.TextMuted)}>{date}</color>  {message}");
            if (logLines.Count > MAX_LOG_LINES) logLines.RemoveAt(logLines.Count - 1);
            MarkDirty();
        }

        // ===================================================================
        // CONSTRUCTION DE LA STRUCTURE
        // ===================================================================

        private void BuildLayout()
        {
            canvas = UIFactory.CreateCanvas("PrototypeCanvas", 10);
            canvas.transform.SetParent(transform, false);

            RectTransform bg = UIFactory.CreatePanel(canvas.transform, "Background", UIFactory.Background, raycast: true);
            UIFactory.Stretch(bg);

            safeRoot = UIFactory.CreateRect(canvas.transform, "SafeArea");
            UIFactory.Stretch(safeRoot);
            ApplySafeArea();

            BuildTopBar();
            BuildTabBar();

            // Mise en scène du bureau, sous la barre du haut
            RectTransform sceneRect = sceneArea = UIFactory.CreateRect(safeRoot, "SceneArea");
            sceneRect.anchorMin = new Vector2(0, 1);
            sceneRect.anchorMax = new Vector2(1, 1);
            sceneRect.pivot = new Vector2(0.5f, 1);
            sceneRect.sizeDelta = new Vector2(0, SCENE_MAX_HEIGHT);
            sceneRect.anchoredPosition = new Vector2(0, -TOP_BAR_HEIGHT);
            scene = sceneRect.gameObject.AddComponent<OfficeScene>();
            scene.Build(sceneRect);

            middle = UIFactory.CreateRect(safeRoot, "Middle");
            UIFactory.Stretch(middle, 0, 0, TOP_BAR_HEIGHT, TAB_BAR_HEIGHT);
            content = UIFactory.CreateScrollView(middle, out scroll);
            UIFactory.Stretch((RectTransform)scroll.transform);

            // Couche des effets (textes flottants, notifications), au-dessus de tout le reste
            fxLayer = UIFactory.CreateRect(safeRoot, "FX");
            UIFactory.Stretch(fxLayer);
        }

        private void ApplySafeArea()
        {
            if (safeRoot == null) return;
            Rect safe = Screen.safeArea;
            lastSafeArea = safe;
            if (Screen.width <= 0 || Screen.height <= 0) return;
            safeRoot.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
            safeRoot.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
            safeRoot.offsetMin = safeRoot.offsetMax = Vector2.zero;
        }

        private void BuildTopBar()
        {
            RectTransform bar = UIFactory.CreatePanel(safeRoot, "TopBar", UIFactory.Ink);
            bar.anchorMin = new Vector2(0, 1);
            bar.anchorMax = new Vector2(1, 1);
            bar.pivot = new Vector2(0.5f, 1);
            bar.sizeDelta = new Vector2(0, TOP_BAR_HEIGHT);
            bar.anchoredPosition = Vector2.zero;
            UIFactory.AddVertical(bar.gameObject, 4f, new RectOffset(18, 24, 10, 8), fitHeight: false);

            // Ligne 1 : bouton Menu, société et date, puis Lecture / Pause et vitesse à droite
            RectTransform row1 = UIFactory.CreateRow(bar, 64f, 8f);
            row1.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;

            Button menu = UIFactory.CreateButton(row1, "Menu", ShowMainMenu, TopButton, 60f, fontSize: 22f);
            UIFactory.SetWidth((RectTransform)menu.transform, 84f);

            txtDate = UIFactory.CreateText(row1, "", 34f, UIFactory.TextOnDark, TextAlignmentOptions.MidlineLeft, true);
            txtDate.textWrappingMode = TextWrappingModes.NoWrap;
            txtDate.overflowMode = TextOverflowModes.Ellipsis;
            UIFactory.SetWidth(txtDate.rectTransform, 300f, 1f);

            // Lecture / Pause et vitesses x1, x2, x3
            Button play = UIFactory.CreateButton(row1, "", () => { GM.TogglePlaying(); MarkDirty(); }, UIFactory.Success, 60f, fontSize: 24f);
            UIFactory.SetWidth((RectTransform)play.transform, 120f);
            playImage = play.GetComponent<Image>();
            playLabel = play.GetComponentInChildren<TextMeshProUGUI>();

            for (int i = 0; i < GameConstants.TIME_SPEEDS.Length; i++)
            {
                int index = i;
                Button speed = UIFactory.CreateButton(row1, $"x{GameConstants.TIME_SPEEDS[i]:0}", () => { GM.SetSpeedIndex(index); MarkDirty(); },
                                                      TopButton, 60f, fontSize: 24f);
                UIFactory.SetWidth((RectTransform)speed.transform, SPEED_BUTTON_WIDTH);
                speedImages[i] = speed.GetComponent<Image>();
                speedLabels[i] = speed.GetComponentInChildren<TextMeshProUGUI>();
            }

            // Ligne 2 : argent + réputation
            RectTransform row2 = UIFactory.CreateRow(bar, 52f, 12f);
            txtMoney = UIFactory.CreateText(row2, "", 38f, UIFactory.TextOnDark, TextAlignmentOptions.MidlineLeft, true);
            txtMoney.textWrappingMode = TextWrappingModes.NoWrap;
            txtReputation = UIFactory.CreateText(row2, "", 22f, UIFactory.TextOnDarkMuted, TextAlignmentOptions.MidlineRight);

            // Fine barre dorée en bas : avancement du mois en cours
            RectTransform track = UIFactory.CreatePanel(bar, "MonthTrack", new Color(1f, 1f, 1f, 0.12f));
            track.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            track.anchorMin = Vector2.zero;
            track.anchorMax = new Vector2(1f, 0f);
            track.pivot = new Vector2(0.5f, 0f);
            track.sizeDelta = new Vector2(0f, MONTH_BAR_HEIGHT);
            track.anchoredPosition = Vector2.zero;
            monthFill = UIFactory.CreatePanel(track, "Fill", UIFactory.Gold);
            monthFill.anchorMin = Vector2.zero;
            monthFill.anchorMax = new Vector2(0f, 1f);
            monthFill.offsetMin = monthFill.offsetMax = Vector2.zero;
        }

        /// <summary>
        /// Ouvre l'accueil. Le temps est arrêté ; « Continuer » n'est proposé que si une partie
        /// est en cours (pas encore de sauvegarde : la partie n'existe que pendant la session).
        /// </summary>
        private void ShowMainMenu()
        {
            if (mainMenu != null) return;
            bool inProgress = GM.IsInitialized && !GM.IsGameOver;
            if (inProgress)
            {
                GM.SetPause(true);
                GM.AutoSave();                  // retour à l'accueil = sauvegarde automatique
            }

            // Sans partie en cours, « Continuer » recharge la sauvegarde la plus récente
            string slot = inProgress ? null : SaveManager.LatestSlot();
            System.Action onContinue = null;
            string detail = null;
            if (inProgress)
            {
                onContinue = () => { mainMenu = null; GM.SetPause(false); MarkDirty(); };
                detail = $"{GM.CompanyName} · {GameManager.Time.FormattedDate}";
            }
            else if (slot != null)
            {
                detail = SaveManager.Describe(slot);
                if (detail != null)
                    onContinue = () =>
                    {
                        mainMenu = null;
                        HideOverlay();
                        if (!GM.LoadGame(slot)) { Toast("Sauvegarde illisible : nouvelle partie.", UIFactory.Danger); GM.StartNewGame(difficulty); }
                    };
            }

            mainMenu = MainMenu.Show(canvas.transform,
                onNewStory: () => { mainMenu = null; HideOverlay(); GM.StartNewGame(difficulty); },
                onContinue: onContinue,
                onOptions: () => OptionsPanel.Show(canvas.transform, MarkDirty),
                continueDetail: detail);
        }

        private void BuildTabBar()
        {
            RectTransform bar = UIFactory.CreatePanel(safeRoot, "TabBar", UIFactory.Surface);
            bar.anchorMin = Vector2.zero;
            bar.anchorMax = new Vector2(1, 0);
            bar.pivot = new Vector2(0.5f, 0);
            bar.sizeDelta = new Vector2(0, TAB_BAR_HEIGHT);
            bar.anchoredPosition = Vector2.zero;
            UIFactory.AddHorizontal(bar.gameObject, 10f, new RectOffset(16, 16, 16, 16));

            string[] labels = { "Bureau", "Contrats", "Atelier", "Recherche", "Journal" };
            for (int i = 0; i < labels.Length; i++)
            {
                Tab tab = (Tab)i;
                Button b = UIFactory.CreateButton(bar, labels[i], () => SwitchTab(tab), UIFactory.SurfaceAlt, 118f, fontSize: 30f);
                tabImages[i] = b.GetComponent<Image>();
                tabLabels[i] = b.GetComponentInChildren<TextMeshProUGUI>();
            }
        }

        /// <summary>Désactive les Canvas posés à la main dans la scène (ancienne UI de test)</summary>
        private void DisableLegacyCanvases()
        {
            foreach (Canvas c in FindObjectsByType<Canvas>())
            {
                if (c == canvas || !c.isRootCanvas) continue;
                c.gameObject.SetActive(false);
                if (GameConstants.DEBUG_MODE)
                    Debug.Log($"[TestGameplayUI] Ancien Canvas désactivé : {c.name} (vous pouvez le supprimer de la scène)");
            }
        }

        private void SwitchTab(Tab tab)
        {
            HideTechSheet();
            currentTab = tab;
            MarkDirty();
        }

        // ===================================================================
        // RAFRAÎCHISSEMENT
        // ===================================================================

        private void Refresh()
        {
            if (!GM.IsInitialized) return;

            RefreshTopBar();

            ApplyLayout();

            for (int i = 0; i < tabImages.Length; i++)
            {
                bool selected = (int)currentTab == i;
                tabImages[i].color = selected ? UIFactory.TabColors[i] : UIFactory.SurfaceAlt;
                tabLabels[i].color = selected ? UIFactory.TextOnDark : UIFactory.TabColors[i];
            }

            // Conserver la position de défilement si l'on reste sur le même onglet
            Vector2 previousPos = content.anchoredPosition;
            bool sameTab = currentTab == lastBuiltTab;

            ClearContent();
            switch (currentTab)
            {
                case Tab.Office:    BuildOfficeTab();    break;
                case Tab.Contracts: BuildContractsTab(); break;
                case Tab.Workshop:  BuildWorkshopTab();  break;
                case Tab.Research:  BuildResearchTab();  break;
                case Tab.Journal:   BuildJournalTab();   break;
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            content.anchoredPosition = sameTab ? previousPos : Vector2.zero;
            lastBuiltTab = currentTab;
        }

        /// <summary>
        /// Place la scène du bureau et la zone de contenu selon l'onglet et la forme de l'écran.
        /// Hors Bureau, la scène est masquée et le contenu prend toute la place.
        /// </summary>
        private void ApplyLayout()
        {
            Rect r = safeRoot.rect;
            lastLayoutSize = r.size;
            bool office = currentTab == Tab.Office;
            sceneArea.gameObject.SetActive(office);

            if (!office)
            {
                UIFactory.Stretch(middle, 0f, 0f, TOP_BAR_HEIGHT, TAB_BAR_HEIGHT);
                return;
            }

            if (r.width > r.height * WIDE_ASPECT)
            {
                float width = Mathf.Round(r.width * WIDE_SCENE_SHARE);
                sceneArea.anchorMin = Vector2.zero;
                sceneArea.anchorMax = new Vector2(0f, 1f);
                sceneArea.pivot = new Vector2(0f, 1f);
                sceneArea.offsetMin = new Vector2(0f, TAB_BAR_HEIGHT);
                sceneArea.offsetMax = new Vector2(width, -TOP_BAR_HEIGHT);
                UIFactory.Stretch(middle, width, 0f, TOP_BAR_HEIGHT, TAB_BAR_HEIGHT);
            }
            else
            {
                float available = r.height - TOP_BAR_HEIGHT - TAB_BAR_HEIGHT;
                float height = Mathf.Round(Mathf.Clamp(available * SCENE_SHARE, SCENE_MIN_HEIGHT, SCENE_MAX_HEIGHT));
                sceneArea.anchorMin = new Vector2(0f, 1f);
                sceneArea.anchorMax = Vector2.one;
                sceneArea.pivot = new Vector2(0.5f, 1f);
                sceneArea.sizeDelta = new Vector2(0f, height);
                sceneArea.anchoredPosition = new Vector2(0f, -TOP_BAR_HEIGHT);
                UIFactory.Stretch(middle, 0f, 0f, TOP_BAR_HEIGHT + height, TAB_BAR_HEIGHT);
            }
        }

        private void ClearContent()
        {
            for (int i = content.childCount - 1; i >= 0; i--)
            {
                GameObject child = content.GetChild(i).gameObject;
                child.SetActive(false);       // sort tout de suite de la mise en page
                Destroy(child);
            }
        }

        private void RefreshTopBar()
        {
            txtDate.text = $"<size=20><color={UIFactory.Hex(UIFactory.Gold)}>{GM.CompanyName.ToUpperInvariant()}</color></size>\n{GameManager.Time.FormattedDate}";

            FinanceManager f = GameManager.Finance;
            string money = UIFactory.Money(f.CurrentMoney);
            txtMoney.text = f.IsInDebt
                ? $"<color=#FF8A8A>{money}</color> <size=24>découvert {f.MonthsInDebt}/{GameConstants.BANKRUPTCY_MONTHS_IN_DEBT} mois</size>"
                : money;

            ReputationManager r = GameManager.Reputation;
            txtReputation.text = $"Réputation <b>{r.CurrentReputation:F0}</b> · {ReputationManager.GetLevelName(r.CurrentLevel)}\n" +
                                 $"<size=22>Frais fixes {UIFactory.Money(f.MonthlyExpenses)}/mois</size>";

            // Bouton vert « Lecture » quand le temps est arrêté, orange « Pause » quand il tourne
            bool playing = GM.IsPlaying;
            playImage.color = playing ? PauseButton : UIFactory.Success;
            playLabel.text = playing ? "Pause" : "Lecture";
            // Vitesse choisie en doré
            for (int i = 0; i < speedImages.Length; i++)
            {
                bool selected = GM.SpeedIndex == i;
                speedImages[i].color = selected ? UIFactory.Gold : TopButton;
                speedLabels[i].color = selected ? UIFactory.TextMain : UIFactory.TextOnDark;
            }
        }

        // ===================================================================
        // ONGLET BUREAU (scène animée + tableau de bord)
        // ===================================================================

        private void BuildOfficeTab()
        {
            ContractSystem cs = GameManager.Contracts;
            CoasterManager cm = GameManager.Coasters;
            TechnologyManager tm = GameManager.Technologies;

            // --- Chiffres clés, sur une ligne ---
            int activePatents = 0;
            PatentManager pm = GameManager.Patents;
            foreach (OwnedPatent o in pm.Owned) if (o.expiryYear > Year) activePatents++;
            RectTransform stats = UIFactory.CreateStatRow(content, 84f);
            stats.GetComponent<HorizontalLayoutGroup>().spacing = 8f;
            UIFactory.CreateStatTile(stats, "Contrats", $"{cs.ActiveContracts.Count}/{GameConstants.MAX_ACTIVE_CONTRACTS}", compact: true);
            UIFactory.CreateStatTile(stats, "Offres", $"{cs.AvailableContracts.Count}", cs.AvailableContracts.Count > 0 ? UIFactory.Sensation : UIFactory.TextMain, compact: true);
            UIFactory.CreateStatTile(stats, "Chantiers", $"{cm.Projects.Count}/{GameConstants.MAX_CONCURRENT_PROJECTS}", compact: true);
            UIFactory.CreateStatTile(stats, "Livrés", $"{cm.BuiltCoasters.Count}", UIFactory.Success, compact: true);
            UIFactory.CreateStatTile(stats, "Brevets", $"{activePatents}", UIFactory.Accent, compact: true);

            // --- À faire : une ligne compacte par action ---
            SmallSection("À faire");
            bool any = false;

            // Coasters terminés : au joueur de choisir le moment de la livraison
            foreach (CoasterProject p in cm.Projects)
            {
                if (!p.IsReady) continue;
                any = true;
                int projectId = p.id;
                Contract pc = null;
                foreach (Contract c in cs.ActiveContracts) if (c.id == p.contractId) pc = c;
                string sub = $"{p.PhaseLabel} · {p.defects} bug(s)" + (pc != null ? $" · {DeadlineText(pc)}" : "");
                ActionRow(UIFactory.Success, $"Prêt à livrer : {p.name}", sub, pc != null ? DeadlineColor(pc, UIFactory.TextMuted) : UIFactory.TextMuted,
                          "Livrer", UIFactory.Success, () => Deliver(projectId));
            }

            // Projets dont un axe en cours n'a aucun salarié : il n'avance pas
            foreach (CoasterProject p in cm.Projects)
            {
                if (p.IsReady) continue;
                int idle = 0;
                foreach (AxisState a in p.axes)
                    if (a.progress < p.monthsTotal && ProductionModel.IsStalled(a.force, ProductionModel.Target(a.guideline, p.pointsPerMonth, a.progress))) idle++;
                if (idle == 0) continue;
                any = true;
                int projectId = p.id;
                ActionRow(UIFactory.Danger, $"Équipe à affecter : {p.name}", $"{idle} axe(s) bloqué(s) faute de salarié · {cm.FreeStaff} libre(s) sur {cm.TotalStaff}",
                          UIFactory.Danger, "Équipe", UIFactory.TabColors[(int)Tab.Workshop], () => OpenProduction(projectId));
            }

            foreach (Contract c in cs.ActiveContracts)
            {
                if (cm.GetProjectForContract(c.id) != null) continue;
                any = true;
                int id = c.id;
                string lockReason = TypeLockReason(c.coasterType);
                string sub = lockReason ?? $"{c.clientName} · {DeadlineText(c)}";
                Color subColor = lockReason != null ? UIFactory.Warning : DeadlineColor(c, UIFactory.TextMuted);
                if (lockReason != null)
                    ActionRow(UIFactory.TabColors[(int)Tab.Workshop], $"Concevoir : {c.title}", sub, subColor,
                              "Recherche", UIFactory.TabColors[(int)Tab.Research], () => SwitchTab(Tab.Research));
                else
                    ActionRow(UIFactory.TabColors[(int)Tab.Workshop], $"Concevoir : {c.title}", sub, subColor,
                              "Atelier", UIFactory.TabColors[(int)Tab.Workshop], () => OpenWorkshop(id));
            }

            if (cs.CanAcceptMore && cs.AvailableContracts.Count > 0)
            {
                any = true;
                ActionRow(UIFactory.TabColors[(int)Tab.Contracts],
                          cs.ActiveContracts.Count == 0 ? "Trouvez votre prochain client" : "Nouvelles offres de contrat",
                          $"{cs.AvailableContracts.Count} offre(s) en attente", UIFactory.TextMuted,
                          "Contrats", UIFactory.TabColors[(int)Tab.Contracts], () => { showOffers = true; SwitchTab(Tab.Contracts); });
            }

            if (!tm.IsResearching)
            {
                any = true;
                ActionRow(UIFactory.Research, "Laboratoire R&D inactif", "Choisissez la prochaine recherche dans l'arbre", UIFactory.TextMuted,
                          "Recherche", UIFactory.TabColors[(int)Tab.Research], () => SwitchTab(Tab.Research));
            }

            // Découverte à portée au bureau de recherche externe
            if (!pm.IsFunding)
            {
                PatentData next = null;
                foreach (PatentData p in GameDatabase.Patents)
                    if (pm.GetStatus(p) == PatentStatus.Available && (next == null || p.historicalYear < next.historicalYear)) next = p;
                if (next != null)
                {
                    any = true;
                    ActionRow(UIFactory.Gold, $"Brevet à prendre : {next.patentName}", $"La concurrence le déposera en {next.historicalYear}", UIFactory.Warning,
                              "Brevets", UIFactory.Gold, () => { showPatents = true; SwitchTab(Tab.Research); });
                }
            }

            if (!any)
                Muted("Tout est en route ! Touchez « Lecture » en haut à droite pour faire avancer le temps.");

            // --- Chantiers : une carte, une ligne par projet ---
            if (cm.Projects.Count > 0)
            {
                SmallSection("Chantiers");
                RectTransform card = CompactCard();
                bool first = true;
                foreach (CoasterProject p in cm.Projects)
                {
                    if (!first) UIFactory.CreateSpacer(card, 4f);
                    first = false;

                    RectTransform head = UIFactory.CreateRow(card, 38f, 10f);
                    head.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
                    TextMeshProUGUI name = UIFactory.CreateText(head, p.name, 28f, UIFactory.TextMain, TextAlignmentOptions.MidlineLeft, true);
                    name.textWrappingMode = TextWrappingModes.NoWrap;
                    name.overflowMode = TextOverflowModes.Ellipsis;
                    UIFactory.SetWidth(name.rectTransform, 200f, 1f);
                    TextMeshProUGUI phase = UIFactory.CreateText(head, $"{p.PhaseLabel}",
                                                                 22f, UIFactory.TextMuted, TextAlignmentOptions.MidlineRight);
                    phase.textWrappingMode = TextWrappingModes.NoWrap;
                    UIFactory.SetWidth(phase.rectTransform, 280f);

                    UIFactory.CreateProgressBar(card, p.Progress, UIFactory.Success, 12f);
                    RectTransform line = UIFactory.CreateRow(card, SMALL_BUTTON_HEIGHT, 10f);
                    line.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
                    TextMeshProUGUI detail = UIFactory.CreateText(line,
                        $"<b>{p.TotalStaff}</b> salarié(s) · planning suivi à <b>{p.Alignment * 100f:F0} %</b> · " +
                        $"<color={UIFactory.Hex(UIFactory.Defect)}><b>{p.defects}</b> bug(s)</color> · difficulté {p.difficulty}/{GameConstants.MAX_TECH_DIFFICULTY}",
                        22f, UIFactory.TextMain, TextAlignmentOptions.MidlineLeft);
                    UIFactory.SetWidth(detail.rectTransform, 300f, 1f);
                    int pid = p.id;
                    Button manage = UIFactory.CreateButton(line, "Équipe", () => OpenProduction(pid), UIFactory.TabColors[(int)Tab.Workshop],
                                                           SMALL_BUTTON_HEIGHT, fontSize: SMALL_BUTTON_FONT);
                    UIFactory.SetWidth((RectTransform)manage.transform, 140f);
                }
            }

            // --- Laboratoire ---
            if (tm.IsResearching)
            {
                SmallSection("Laboratoire");
                RectTransform card = CompactCard();
                UIFactory.CreateText(card, $"<b>{tm.CurrentResearch.technologyName}</b> · encore {tm.ResearchMonthsRemaining} mois", 26f, UIFactory.Research);
                UIFactory.CreateProgressBar(card, tm.ResearchProgress, UIFactory.Research, 12f);
            }
            if (pm.IsFunding)
            {
                SmallSection("Bureau de recherche externe");
                RectTransform card = CompactCard();
                UIFactory.CreateText(card, $"<b>{pm.CurrentFunding.patentName}</b> · encore {pm.FundingMonthsRemaining} mois · concurrence en {pm.CurrentFunding.historicalYear}", 24f, UIFactory.TextMain);
                UIFactory.CreateProgressBar(card, pm.FundingProgress, UIFactory.Gold, 12f);
            }

            // --- Dernier coaster livré ---
            if (cm.BuiltCoasters.Count > 0)
            {
                BuiltCoaster b = cm.BuiltCoasters[cm.BuiltCoasters.Count - 1];
                SmallSection("Dernière inauguration");
                RectTransform card = CompactCard();
                UIFactory.CreateText(card, $"<b>{b.name}</b> ({b.year}) · note du public <b>{b.quality * 10f:F1}/10</b>", 24f, UIFactory.TextMain);
            }
        }

        /// <summary>Petit titre de section (onglet Bureau)</summary>
        private void SmallSection(string title)
        {
            UIFactory.CreateSpacer(content, 2f);
            UIFactory.CreateText(content, title, 30f, UIFactory.Accent, bold: true);
        }

        /// <summary>Carte aux marges réduites</summary>
        private RectTransform CompactCard()
        {
            RectTransform card = UIFactory.CreateCard(content);
            var layout = card.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(22, 22, 14, 14);
            layout.spacing = 6f;
            return card;
        }

        /// <summary>Action du tableau de bord sur une ligne : bande de couleur, titre et détail, bouton à droite</summary>
        private void ActionRow(Color accent, string title, string sub, Color subColor, string buttonLabel, Color buttonColor, System.Action action)
        {
            RectTransform card = UIFactory.CreateCard(content);
            card.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(14, 14, 10, 10);
            RectTransform row = UIFactory.CreateRow(card, 72f, 14f);
            row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;

            RectTransform band = UIFactory.CreatePanel(row, "Accent", accent);
            UISprites.MakeRounded(band.GetComponent<Image>(), 5f);
            UIFactory.SetWidth(band, 10f);

            RectTransform texts = UIFactory.CreateRect(row, "Texts");
            UIFactory.AddVertical(texts.gameObject, 0f, new RectOffset(), fitHeight: false);
            texts.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
            UIFactory.SetWidth(texts, 300f, 1f);
            TextMeshProUGUI t = UIFactory.CreateText(texts, title, 27f, UIFactory.TextMain, TextAlignmentOptions.MidlineLeft, true);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Ellipsis;
            TextMeshProUGUI s = UIFactory.CreateText(texts, sub, 22f, subColor, TextAlignmentOptions.MidlineLeft);
            s.textWrappingMode = TextWrappingModes.NoWrap;
            s.overflowMode = TextOverflowModes.Ellipsis;

            Button b = UIFactory.CreateButton(row, buttonLabel, action, buttonColor, SMALL_BUTTON_HEIGHT, fontSize: SMALL_BUTTON_FONT);
            UIFactory.SetWidth((RectTransform)b.transform, 180f);
        }

        // ===================================================================
        // ONGLET CONTRATS
        // ===================================================================

        private void BuildContractsTab()
        {
            ContractSystem cs = GameManager.Contracts;
            CoasterManager cm = GameManager.Coasters;

            // --- Sous-onglets : tout tient à l'écran sans défilement ---
            RectTransform tabs = UIFactory.CreateRow(content, SUB_TAB_HEIGHT, 10f);
            Color tabColor = UIFactory.TabColors[(int)Tab.Contracts];
            SubTab(tabs, $"Mes contrats ({cs.ActiveContracts.Count}/{GameConstants.MAX_ACTIVE_CONTRACTS})", !showOffers, tabColor, () => { showOffers = false; MarkDirty(); });
            SubTab(tabs, $"Offres ({cs.AvailableContracts.Count})", showOffers, tabColor, () => { showOffers = true; MarkDirty(); });

            // --- Rappel du principe (bureau d'études, GDD § 2.0) ---
            UIFactory.CreateText(content,
                "<b>Bureau d'études</b> : le client paie la construction, vous n'avancez rien. " +
                $"Vos <b>honoraires</b> sont versés à la livraison (+{GameConstants.QUALITY_BONUS_RATE:P0} si la qualité atteint {GameConstants.QUALITY_BONUS_THRESHOLD:P0}). " +
                "Vos seules dépenses : frais fixes (salaires, loyer) et recherche.",
                20f, UIFactory.TextMuted);

            if (!showOffers)
            {
                if (cs.ActiveContracts.Count == 0)
                {
                    Muted("Aucun contrat en cours.");
                    if (cs.AvailableContracts.Count > 0)
                        UIFactory.CreateButton(content, "Voir les offres", () => { showOffers = true; MarkDirty(); }, tabColor, SMALL_BUTTON_HEIGHT, fontSize: SMALL_BUTTON_FONT);
                }

                foreach (Contract c in cs.ActiveContracts)
                {
                    RectTransform card = ContractCard(c, active: true);
                    CoasterProject project = cm.GetProjectForContract(c.id);
                    if (project != null && project.IsReady)
                    {
                        UIFactory.CreateText(card, $"Construction terminée · {project.PhaseLabel.ToLowerInvariant()} · {project.defects} bug(s) restant(s)",
                                             22f, UIFactory.Success, bold: true);
                        RectTransform readyRow = UIFactory.CreateRow(card, SMALL_BUTTON_HEIGHT, 10f);
                        readyRow.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
                        ActionNote(readyRow, FinishingHint(c), UIFactory.TextMuted);
                        int projectId = project.id;
                        Button deliver = UIFactory.CreateButton(readyRow, "Livrer", () => Deliver(projectId), UIFactory.Success,
                                                                SMALL_BUTTON_HEIGHT, fontSize: SMALL_BUTTON_FONT);
                        UIFactory.SetWidth((RectTransform)deliver.transform, 170f);
                        continue;
                    }
                    if (project != null)
                    {
                        UIFactory.CreateText(card, $"En construction : {project.PhaseLabel}",
                                             22f, UIFactory.Success, bold: true);
                        UIFactory.CreateProgressBar(card, project.Progress, UIFactory.Success, 12f);
                        UIFactory.CreateText(card, PenaltyText(c), 20f, UIFactory.TextMuted);
                        continue;
                    }

                    int id = c.id;
                    string lockReason = TypeLockReason(c.coasterType);
                    RectTransform row = UIFactory.CreateRow(card, SMALL_BUTTON_HEIGHT, 10f);
                    row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
                    ActionNote(row, lockReason ?? PenaltyText(c), lockReason != null ? UIFactory.Warning : UIFactory.TextMuted);
                    if (lockReason == null)
                    {
                        Button design = UIFactory.CreateButton(row, "Concevoir", () => OpenWorkshop(id), UIFactory.TabColors[(int)Tab.Workshop],
                                                               SMALL_BUTTON_HEIGHT, fontSize: SMALL_BUTTON_FONT);
                        UIFactory.SetWidth((RectTransform)design.transform, 170f);
                    }
                    Button abandon = UIFactory.CreateButton(row, "Abandonner", () => { GameManager.Contracts.AbandonContract(id); MarkDirty(); },
                                                            UIFactory.SurfaceAlt, SMALL_BUTTON_HEIGHT, fontSize: SMALL_BUTTON_FONT);
                    UIFactory.SetWidth((RectTransform)abandon.transform, 170f);
                }
                return;
            }

            if (cs.AvailableContracts.Count == 0)
                Muted("Aucune offre pour le moment. De nouvelles arrivent chaque mois.");

            foreach (Contract c in cs.AvailableContracts)
            {
                RectTransform card = ContractCard(c, active: false);

                int id = c.id;
                string lockReason = TypeLockReason(c.coasterType);
                RectTransform row = UIFactory.CreateRow(card, SMALL_BUTTON_HEIGHT, 10f);
                row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
                ActionNote(row, lockReason ?? PenaltyText(c), lockReason != null ? UIFactory.Warning : UIFactory.TextMuted);
                bool canAccept = cs.CanAcceptMore;
                Button accept = UIFactory.CreateButton(row, canAccept ? "Accepter" : "Complet", () =>
                {
                    if (GameManager.Contracts.AcceptContract(id)) { showOffers = false; MarkDirty(); }
                }, UIFactory.Success, SMALL_BUTTON_HEIGHT, canAccept, SMALL_BUTTON_FONT);
                UIFactory.SetWidth((RectTransform)accept.transform, 170f);
            }
        }

        /// <summary>
        /// Carte de contrat compacte :
        /// ligne 1 = difficulté + titre, ligne 2 = client, type et validité,
        /// ligne 3 = cinq pavés (vitesse, longueur, honoraires, délai, réputation).
        /// L'appelant ajoute la ligne d'actions (pénalités de retard à gauche, boutons à droite).
        /// </summary>
        private RectTransform ContractCard(Contract c, bool active)
        {
            RectTransform card = UIFactory.CreateCard(content);
            var layout = card.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(20, 20, 12, 12);
            layout.spacing = 6f;

            // Ligne 1 : pastille de difficulté + titre
            RectTransform header = UIFactory.CreateRow(card, 40f, 12f);
            header.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            Color diffColor = DifficultyColor(c.difficulty);
            RectTransform pill = UIFactory.CreatePanel(header, "Pill", diffColor);
            UISprites.MakeRounded(pill.GetComponent<Image>(), 20f);
            UIFactory.SetWidth(pill, 130f);
            TextMeshProUGUI pillText = UIFactory.CreateText(pill, ContractSystem.GetDifficultyName(c.difficulty), 22f,
                                                            UIFactory.ContrastText(diffColor), TextAlignmentOptions.Center, true);
            UIFactory.Stretch(pillText.rectTransform);
            TextMeshProUGUI title = UIFactory.CreateText(header, c.title, 28f, UIFactory.TextMain, TextAlignmentOptions.MidlineLeft, true);
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.overflowMode = TextOverflowModes.Ellipsis;
            UIFactory.SetWidth(title.rectTransform, 300f, 1f);

            // Ligne 2 : client, type, inversions, validité de l'offre
            var r = c.requirements;
            string inversions = r.minInversions > 0 ? $" · {r.minInversions} inversion(s) min." : "";
            string validity = active ? "" : $" · offre valable jusqu'en {TimeManager.GetMonthName(c.expiryMonth).ToLowerInvariant()} {c.expiryYear}";
            TextMeshProUGUI info = UIFactory.CreateText(card,
                $"{c.clientName} · <b>{CalculationSystem.GetTypeName(c.coasterType)}</b>{inversions}{validity}", 22f, UIFactory.TextMuted);
            info.textWrappingMode = TextWrappingModes.NoWrap;
            info.overflowMode = TextOverflowModes.Ellipsis;

            // Ligne 3 : chiffres clés
            RectTransform stats = UIFactory.CreateStatRow(card, 76f);
            stats.GetComponent<HorizontalLayoutGroup>().spacing = 8f;
            UIFactory.CreateStatTile(stats, "Vitesse min.", $"{r.minSpeed:F0} km/h", compact: true);
            UIFactory.CreateStatTile(stats, "Longueur min.", $"{r.minTrackLength:F0} m", compact: true);
            UIFactory.CreateStatTile(stats, "Honoraires", UIFactory.Money(c.fee), UIFactory.Success, compact: true);
            if (active)
                UIFactory.CreateStatTile(stats, c.MonthsLate > 0 ? "Retard" : c.monthsRemaining == 0 ? "Échéance" : "Reste",
                                         c.MonthsLate > 0 ? $"{c.MonthsLate} mois" : c.monthsRemaining == 0 ? "ce mois" : $"{c.monthsRemaining} mois",
                                         DeadlineColor(c, UIFactory.TextMain), compact: true);
            else
                UIFactory.CreateStatTile(stats, "Délai", $"{c.durationMonths} mois", compact: true);
            UIFactory.CreateStatTile(stats, "Réputation", $"+{c.reputationReward:F0}", UIFactory.Accent, compact: true);
            return card;
        }

        /// <summary>Ce que coûte un retard, sur deux lignes (à gauche des boutons d'une carte de contrat)</summary>
        private static string PenaltyText(Contract c)
        {
            float shortPenalty = Mathf.Round(c.fee * GameConstants.CONTRACT_LATE_SHORT_PENALTY);
            float longPenalty = Mathf.Round(c.fee * GameConstants.CONTRACT_LATE_LONG_PENALTY);
            return $"<size=20>Retard 1 à {GameConstants.CONTRACT_LATE_SHORT_MONTHS} mois : <color={UIFactory.Hex(UIFactory.Warning)}>-{UIFactory.Money(shortPenalty)}</color>" +
                   $" · jusqu'à 1 an : <color={UIFactory.Hex(UIFactory.Danger)}>-{UIFactory.Money(longPenalty)}</color>\n" +
                   $"Plus d'1 an ou abandon : contrat perdu, indemnité <color={UIFactory.Hex(UIFactory.Danger)}>{UIFactory.Money(ContractSystem.CancelPenalty(c))}</color></size>";
        }

        /// <summary>« reste 4 mois », « échéance ce mois-ci » ou « en retard de 2 mois »</summary>
        private static string DeadlineText(Contract c) =>
            c.MonthsLate > 0 ? $"en retard de {c.MonthsLate} mois"
          : c.monthsRemaining == 0 ? "échéance ce mois-ci"
          : $"reste {c.monthsRemaining} mois";

        /// <summary>Ce que coûte un mois de finitions de plus (à gauche du bouton Livrer)</summary>
        private static string FinishingHint(Contract c)
        {
            int nextLate = c.MonthsLate + 1;
            string cost = nextLate <= 0 ? "" : $" · attendre un mois de plus : retard de {nextLate} mois, -{ContractSystem.LatePenaltyRate(nextLate):P0} des honoraires";
            if (c.monthsRemaining > 0) cost = $" · encore {c.monthsRemaining} mois sans pénalité";
            return $"<size=20>Chaque mois d'attente corrige des défauts et ajoute quelques points{cost}</size>";
        }

        /// <summary>Rouge en retard ou à 2 mois de l'échéance, orange à 3 mois</summary>
        private static Color DeadlineColor(Contract c, Color normal) =>
            c.MonthsLate > 0 || c.monthsRemaining <= 2 ? UIFactory.Danger : c.monthsRemaining <= 3 ? UIFactory.Warning : normal;

        /// <summary>Texte d'information placé à gauche des boutons d'une ligne d'actions</summary>
        private static void ActionNote(Transform row, string text, Color color)
        {
            TextMeshProUGUI t = UIFactory.CreateText(row, text, 24f, color, TextAlignmentOptions.MidlineLeft);
            UIFactory.SetWidth(t.rectTransform, 300f, 1f);
        }

        // ===================================================================
        // ONGLET ATELIER (conception)
        // ===================================================================

        private void OpenWorkshop(int contractId)
        {
            workshopContractId = contractId;
            draft = null;
            workshopPage = WorkshopPage.Track;
            workshopView = WorkshopView.Design;
            SwitchTab(Tab.Workshop);
        }

        private Contract GetWorkshopContract()
        {
            foreach (Contract c in GameManager.Contracts.ActiveContracts)
                if (c.id == workshopContractId && GameManager.Coasters.GetProjectForContract(c.id) == null)
                    return c;
            return null;
        }

        /// <summary>
        /// Atelier de conception, découpé en sous-onglets pour tout afficher sans défilement :
        /// Tracé (réglages chiffrés), Éléments (options de technologies), Planning (lignes directrices), Bilan (détail).
        /// Le résumé (qualité, délai, coût, difficulté) et les boutons restent visibles sous chaque page.
        /// Les futurs réglages débloqués par la recherche s'ajoutent comme lignes de la page Tracé.
        /// Au-dessus, deux sous-onglets : Conception (plans) et Production (projets lancés, D50).
        /// </summary>
        private void BuildWorkshopTab()
        {
            Contract contract = GetWorkshopContract();
            CoasterManager cm = GameManager.Coasters;
            Color tabColor = UIFactory.TabColors[(int)Tab.Workshop];

            RectTransform modes = UIFactory.CreateRow(content, SUB_TAB_HEIGHT, 8f);
            SubTab(modes, "Conception", workshopView == WorkshopView.Design, tabColor, () => { workshopView = WorkshopView.Design; MarkDirty(); });
            SubTab(modes, $"Production ({cm.Projects.Count})", workshopView == WorkshopView.Production, tabColor, () => { workshopView = WorkshopView.Production; MarkDirty(); });
            SubTab(modes, $"Équipe ({cm.TotalStaff})", workshopView == WorkshopView.Team, tabColor, () => { workshopView = WorkshopView.Team; MarkDirty(); });
            if (workshopView == WorkshopView.Production)
            {
                BuildProductionView();
                return;
            }
            if (workshopView == WorkshopView.Team)
            {
                BuildTeamView();
                return;
            }

            if (contract == null)
            {
                workshopContractId = -1;
                SmallSection("Atelier de conception");
                Muted("Choisissez un contrat en cours à concevoir :");

                bool any = false;
                foreach (Contract c in GameManager.Contracts.ActiveContracts)
                {
                    if (cm.GetProjectForContract(c.id) != null) continue;
                    any = true;
                    int id = c.id;
                    ActionRow(UIFactory.TabColors[(int)Tab.Workshop], c.title, $"{c.clientName} · {DeadlineText(c)}", DeadlineColor(c, UIFactory.TextMuted),
                              "Concevoir", UIFactory.TabColors[(int)Tab.Workshop], () => OpenWorkshop(id));
                }
                if (!any) Muted("Aucun contrat à concevoir. Acceptez une offre dans l'onglet Contrats.");

                SmallSection("Types de coasters maîtrisés");
                RectTransform types = CompactCard();
                foreach (CoasterData t in cm.GetUnlockedCoasterTypes())
                    UIFactory.CreateText(types, $"• {t.coasterName} : {t.maxSpeed:F0} km/h de base, {t.minTrackLength:F0} à {t.maxTrackLength:F0} m", 22f);
                return;
            }

            CoasterData type = GameDatabase.GetCoaster(contract.coasterType);

            // --- Rappel du contrat ---
            RectTransform info = CompactCard();
            info.GetComponent<Image>().color = UIFactory.SurfaceAlt;
            UIFactory.CreateText(info, contract.title, 26f, UIFactory.TextMain, bold: true);
            UIFactory.CreateText(info, $"{contract.clientName} · honoraires <b>{UIFactory.Money(contract.fee)}</b> · " +
                                       $"<color={UIFactory.Hex(DeadlineColor(contract, UIFactory.TextMuted))}>{DeadlineText(contract)}</color>", 22f, UIFactory.TextMuted);
            UIFactory.CreateText(info, $"Exigences : {RequirementsText(contract)}", 22f);

            string lockReason = TypeLockReason(contract.coasterType);
            if (type == null || lockReason != null)
            {
                Muted(lockReason ?? "Ce type de coaster n'existe pas encore dans le jeu.");
                UIFactory.CreateButton(content, "Aller à la recherche", () => SwitchTab(Tab.Research), UIFactory.Primary, SMALL_BUTTON_HEIGHT, fontSize: SMALL_BUTTON_FONT);
                return;
            }

            if (draft == null || draft.coasterId != type.id)
                draft = DraftFromRequirements(type, contract);

            CoasterStats stats = cm.Evaluate(draft, contract);

            // --- Sous-onglets ---
            RectTransform tabs = UIFactory.CreateRow(content, SUB_TAB_HEIGHT, 8f);
            string[] pageNames = { "Tracé", "Éléments", "Planning", "Bilan" };
            for (int i = 0; i < pageNames.Length; i++)
            {
                WorkshopPage page = (WorkshopPage)i;
                SubTab(tabs, pageNames[i], workshopPage == page, UIFactory.TabColors[(int)Tab.Workshop], () => { workshopPage = page; MarkDirty(); });
            }

            RectTransform card = CompactCard();
            switch (workshopPage)
            {
                case WorkshopPage.Track:    BuildTrackPage(card, type, stats);          break;
                case WorkshopPage.Elements: BuildElementsPage(card, type, contract);     break;
                case WorkshopPage.Planning: BuildPlanningPage(card, contract);          break;
                default:                    BuildSummaryPage(card, contract, stats);     break;
            }

            // --- Résumé toujours visible ---
            int late = contract.ExpectedMonthsLate(stats.buildMonths);
            bool tooLate = late > GameConstants.CONTRACT_LATE_MAX_MONTHS;
            bool tooExpensive = contract.costCap > 0f && stats.cost > contract.costCap;
            int difficulty = ProductionModel.ComputeDifficulty(draft, stats, contract);

            RectTransform summary = UIFactory.CreateStatRow(content, 76f);
            summary.GetComponent<HorizontalLayoutGroup>().spacing = 8f;
            UIFactory.CreateStatTile(summary, "Qualité du plan", $"{stats.quality:P0}", QualityColor(stats.quality), compact: true);
            UIFactory.CreateStatTile(summary, late > 0 ? $"Retard {late} mois" : "Délai",
                                     $"{stats.buildMonths} mois", tooLate ? UIFactory.Danger : late > 0 ? UIFactory.Warning : UIFactory.TextMain, compact: true);
            UIFactory.CreateStatTile(summary, "Construction", UIFactory.Money(stats.cost), tooExpensive ? UIFactory.Danger : UIFactory.TextMain, compact: true);
            UIFactory.CreateStatTile(summary, "Difficulté", $"{difficulty}/{GameConstants.MAX_TECH_DIFFICULTY}", DifficultyColor(difficulty), compact: true);

            // Raison du blocage, sur une ligne
            bool canLaunch = stats.isValid && stats.meetsRequirements && !tooLate && cm.CanStartNewProject;
            string blocker = !stats.isValid ? stats.errors[0]
                           : tooExpensive ? $"Trop cher : le client plafonne la construction à {UIFactory.Money(contract.costCap)}."
                           : !stats.meetsRequirements ? "Le plan ne respecte pas les exigences du client (voir Bilan)."
                           : tooLate ? "Livraison à plus d'un an de retard : le client résilierait."
                           : !cm.CanStartNewProject ? $"Atelier complet : {GameConstants.MAX_CONCURRENT_PROJECTS} constructions au maximum en même temps."
                           : late > 0 ? $"Livraison en retard de {late} mois : {ContractSystem.LatePenaltyRate(late):P0} des honoraires retenus."
                           : "Plan conforme : prêt à lancer.";
            TextMeshProUGUI status = UIFactory.CreateText(content, blocker, 22f, canLaunch ? (late > 0 ? UIFactory.Warning : UIFactory.Success) : UIFactory.Danger);
            status.textWrappingMode = TextWrappingModes.NoWrap;
            status.overflowMode = TextOverflowModes.Ellipsis;

            // --- Actions ---
            RectTransform actions = UIFactory.CreateRow(content, SMALL_BUTTON_HEIGHT, 10f);
            UIFactory.CreateButton(actions, "Revenir aux exigences", () =>
            {
                draft = DraftFromRequirements(type, contract);
                MarkDirty();
            }, UIFactory.SurfaceAlt, SMALL_BUTTON_HEIGHT, fontSize: SMALL_BUTTON_FONT);
            UIFactory.CreateButton(actions, "Lancer la construction", () => LaunchProject(contract), UIFactory.Success, SMALL_BUTTON_HEIGHT, canLaunch, SMALL_BUTTON_FONT);
        }

        /// <summary>Page Tracé : une ligne compacte par réglage chiffré</summary>
        private void BuildTrackPage(RectTransform card, CoasterData type, CoasterStats stats)
        {
            UIFactory.CreateText(card, $"Plan : {type.coasterName}", 26f, UIFactory.TextMain, bold: true);
            ParamRow(card, "Longueur", $"{draft.trackLength:F0} m", new[] { -100f, -25f, 25f, 100f },
                     d => draft.trackLength = Mathf.Clamp(draft.trackLength + d, stats.minLength, stats.maxLength));
            ParamRow(card, "Vitesse max.", $"{draft.maxSpeed:F0} km/h", new[] { -10f, -1f, 1f, 10f },
                     d => draft.maxSpeed = Mathf.Clamp(draft.maxSpeed + d, 20f, Mathf.Max(20f, stats.speedCap)));
            ParamRow(card, "Inversions", $"{draft.inversions}", new[] { -1f, 1f },
                     d => draft.inversions = Mathf.Clamp(draft.inversions + (int)d, 0, stats.inversionCap));
            UIFactory.CreateText(card, $"Limites : {stats.speedCap:F0} km/h · {stats.minLength:F0} à {stats.maxLength:F0} m · {stats.inversionCap} inversion(s) " +
                                       "(les recherches les repoussent)", 22f, UIFactory.TextMuted);
            UIFactory.CreateText(card, "D'autres réglages (hauteur, trains, capacité...) apparaîtront ici au fil de vos recherches.", 20f, UIFactory.TextMuted);
        }

        /// <summary>Page Éléments : options de conception sur deux colonnes de boutons compacts</summary>
        private void BuildElementsPage(RectTransform card, CoasterData type, Contract contract)
        {
            UIFactory.CreateText(card, "Éléments et options", 26f, UIFactory.TextMain, bold: true);
            var options = new List<TechnologyData>();
            foreach (TechnologyData t in GameDatabase.Technologies)
                if (t.isOptional && GameManager.Technologies.IsUnlocked(t.id) && t.IsCompatibleWith(type.coasterType)) options.Add(t);

            if (options.Count == 0)
            {
                Muted("Aucune option disponible pour ce type. Recherchez des éléments (airtime, thématisation, looping...).", card);
                return;
            }

            RectTransform row = null;
            for (int i = 0; i < options.Count; i++)
            {
                if (i % 2 == 0) row = UIFactory.CreateRow(card, OPTION_HEIGHT, 8f);
                TechnologyData t = options[i];
                bool on = draft.optionTechIds.Contains(t.id);
                Color tagColor = on ? UIFactory.TextOnDark : UIFactory.Accent;
                string tag = type.recommendedTechnologies.Contains(t) ? $" <color={UIFactory.Hex(tagColor)}>(synergie)</color>"
                           : type.incompatibleTechnologies.Contains(t) ? $" <color={UIFactory.Hex(UIFactory.Danger)}>(mauvais mélange)</color>" : "";
                string label = $"{(on ? "[x]" : "[  ]")} {t.technologyName}{tag}\n<size=18>+{t.pleasureBonus:F0} plaisir" +
                               (t.inversionsBonus > 0 ? $", {t.inversionsBonus} inversion(s)" : "") +
                               $", +{UIFactory.Money(t.implementationCost * CalculationSystem.Inflation(Year))}</size>";
                string id = t.id;
                Button b = UIFactory.CreateButton(row, label, () =>
                {
                    if (!draft.optionTechIds.Remove(id)) draft.optionTechIds.Add(id);
                    ClampDraft(contract);
                    MarkDirty();
                }, on ? UIFactory.Success : UIFactory.SurfaceAlt, OPTION_HEIGHT, fontSize: 22f);
                TextMeshProUGUI text = b.GetComponentInChildren<TextMeshProUGUI>();
                text.textWrappingMode = TextWrappingModes.NoWrap;
                text.overflowMode = TextOverflowModes.Ellipsis;
            }
            // Dernière ligne incomplète : un vide garde la largeur des colonnes
            if (options.Count % 2 == 1) UIFactory.SetWidth(UIFactory.CreateRect(row, "Empty"), 0f, 1f);
        }

        /// <summary>
        /// Page Planning : difficulté technique, durée théorique et aperçu des lignes directrices
        /// (salariés requis) des trois axes sur les premiers mois. C'est le planning exact du projet une fois lancé.
        /// </summary>
        private void BuildPlanningPage(RectTransform card, Contract contract)
        {
            ProductionPlanning plan = GameManager.Coasters.PreviewPlanning(draft, contract);
            CoasterManager cm = GameManager.Coasters;
            UIFactory.CreateText(card,
                $"Planning · difficulté <color={UIFactory.Hex(DifficultyColor(plan.difficulty))}><b>{plan.difficulty}/{GameConstants.MAX_TECH_DIFFICULTY}</b> " +
                $"({ProductionModel.DifficultyName(plan.difficulty)})</color> · <b>{plan.months} mois</b> théoriques", 24f, UIFactory.TextMain);
            UIFactory.CreateText(card,
                $"Salariés requis sur les {Mathf.Min(GameConstants.PLANNING_WINDOW_MONTHS, plan.months)} premiers mois (pointillés) · " +
                $"équipe : {cm.FreeStaff} libre(s) sur {cm.TotalStaff}", 20f, UIFactory.TextMuted);
            foreach (ProductionAxis axis in ProductionModel.Axes)
                AxisChart.CreatePreview(card, plan, axis, PREVIEW_CHART_HEIGHT);
        }

        // ===================================================================
        // ATELIER : PRODUCTION (trois axes, plan de l'attraction)
        // ===================================================================

        private void OpenProduction(int projectId)
        {
            workshopView = WorkshopView.Production;
            productionProjectId = projectId;
            SwitchTab(Tab.Workshop);
        }

        /// <summary>
        /// Écran de production : à gauche, un graphique par axe (ligne directrice en pointillés, courbe de
        /// charge réelle, boutons - / +) ; à droite, le plan de l'attraction qui se complète par paliers
        /// et l'état du projet (bugs, alignement, qualité estimée, bouton Livrer). Tout tient sans défilement ;
        /// les graphiques se redessinent eux-mêmes à chaque image.
        /// </summary>
        private void BuildProductionView()
        {
            CoasterManager cm = GameManager.Coasters;
            if (cm.Projects.Count == 0)
            {
                Muted("Aucun projet en production. Concevez un coaster (sous-onglet Conception) puis lancez sa construction.");
                return;
            }

            CoasterProject p = cm.GetProject(productionProjectId);
            if (p == null) { p = cm.Projects[0]; productionProjectId = p.id; }

            // Choix du projet (s'il y en a plusieurs)
            if (cm.Projects.Count > 1)
            {
                RectTransform selector = UIFactory.CreateRow(content, SUB_TAB_HEIGHT, 8f);
                foreach (CoasterProject q in cm.Projects)
                {
                    int id = q.id;
                    CoasterData qt = GameDatabase.GetCoaster(q.design.coasterId);
                    string label = $"{(qt != null ? qt.coasterName : q.name)} · {q.Progress * 100f:F0} %";
                    SubTab(selector, label, q.id == p.id, UIFactory.Accent, () => { productionProjectId = id; MarkDirty(); });
                }
            }

            TextMeshProUGUI title = UIFactory.CreateText(content, $"<b>{p.name}</b>", 26f, UIFactory.TextMain);
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.overflowMode = TextOverflowModes.Ellipsis;

            RectTransform row = UIFactory.CreateRow(content, 3 * CHART_HEIGHT + 2 * 10f, 12f);
            row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperLeft;

            RectTransform left = UIFactory.CreateRect(row, "Charts");
            UIFactory.AddVertical(left.gameObject, 10f, new RectOffset(), fitHeight: false);
            UIFactory.SetWidth(left, 0f, 1.45f);
            foreach (ProductionAxis axis in ProductionModel.Axes)
                AxisChart.Create(left, p, axis, CHART_HEIGHT);

            RectTransform right = UIFactory.CreateRect(row, "Plan");
            UIFactory.AddVertical(right.gameObject, 10f, new RectOffset(), fitHeight: false);
            UIFactory.SetWidth(right, 0f, 1f);
            BlueprintView.Create(right, p, BLUEPRINT_HEIGHT);
            int projectId = p.id;
            ProductionSummary.Create(right, p, () => Deliver(projectId));

            // Légende des graphiques
            string Dot(Color c, string label) => $"<color={UIFactory.Hex(c)}><b>|||</b></color> {label}";
            UIFactory.CreateText(content,
                $"<color=#7A7F91>- - -</color> objectif   {Dot(UIFactory.Success, "aligné")}   {Dot(UIFactory.Warning, "trop de monde (bugs)")}   " +
                $"{Dot(UIFactory.Danger, "pas assez (lent, bugs)")}   {Dot(UIFactory.Gold, "peaufinage")}\n" +
                "Touchez un avatar pour retirer ce salarié de l'axe. Objectif atteint : ceux qui restent peaufinent et corrigent les bugs.",
                19f, UIFactory.TextMuted);
        }

        // ===================================================================
        // ATELIER : ÉQUIPE (salariés et recrutement, étape 5)
        // ===================================================================

        private const float STAFF_CARD_HEIGHT = 212f;
        private int confirmFireId = -1;         // licenciement à confirmer (deuxième appui)

        private void BuildTeamView()
        {
            StaffManager sm = GameManager.Staff;
            Color tabColor = UIFactory.TabColors[(int)Tab.Workshop];

            RectTransform tabs = UIFactory.CreateRow(content, SUB_TAB_HEIGHT, 8f);
            SubTab(tabs, $"Mes salariés ({sm.TotalStaff}/{GameConstants.MAX_STAFF})", !showCandidates, UIFactory.Accent,
                   () => { showCandidates = false; confirmFireId = -1; MarkDirty(); });
            SubTab(tabs, $"Recrutement ({sm.Candidates.Count})", showCandidates, UIFactory.Accent,
                   () => { showCandidates = true; confirmFireId = -1; MarkDirty(); });

            if (showCandidates)
            {
                UIFactory.CreateText(content,
                    $"Nouveaux candidats dans {sm.MonthsUntilRefresh} mois · une meilleure réputation attire plus de talents. " +
                    "Frais d'embauche : un mois de salaire.", 20f, UIFactory.TextMuted);
                if (sm.Candidates.Count == 0) { Muted("Aucun candidat pour le moment."); return; }
                StaffGrid(sm.Candidates, candidate: true);
            }
            else
            {
                UIFactory.CreateText(content,
                    $"Masse salariale : <b>{UIFactory.Money(sm.MonthlyPayroll)}</b> par mois · " +
                    "chaque mois passé sur un axe fait progresser le salarié sur cet axe.", 20f, UIFactory.TextMuted);
                StaffGrid(sm.Staff, candidate: false);
            }
        }

        /// <summary>Cartes de salariés sur deux colonnes (tient à l'écran jusqu'à MAX_STAFF personnes)</summary>
        private void StaffGrid(IReadOnlyList<StaffMember> people, bool candidate)
        {
            for (int i = 0; i < people.Count; i += 2)
            {
                RectTransform row = UIFactory.CreateRow(content, STAFF_CARD_HEIGHT, 12f);
                StaffCard(row, people[i], candidate);
                if (i + 1 < people.Count) StaffCard(row, people[i + 1], candidate);
                else UIFactory.CreateRect(row, "Vide");
            }
        }

        private void StaffCard(Transform parent, StaffMember m, bool candidate)
        {
            StaffManager sm = GameManager.Staff;
            RectTransform card = UIFactory.CreateCard(parent);
            var v = card.GetComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(16, 16, 12, 12);
            v.spacing = 4f;

            // En-tête : avatar + nom + profil
            RectTransform head = UIFactory.CreateRow(card, 64f, 12f);
            head.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            StaffWidgets.Avatar(head, m, 60f);
            RectTransform names = UIFactory.CreateRect(head, "Nom");
            UIFactory.AddVertical(names.gameObject, 0f, new RectOffset(), fitHeight: false);
            names.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
            UIFactory.SetWidth(names, 100f, 1f);
            TextMeshProUGUI n = UIFactory.CreateText(names, m.name, 24f, UIFactory.TextMain, TextAlignmentOptions.MidlineLeft, true);
            n.textWrappingMode = TextWrappingModes.NoWrap;
            n.overflowMode = TextOverflowModes.Ellipsis;
            TextMeshProUGUI pr = UIFactory.CreateText(names, StaffWidgets.ProfileName(m), 18f,
                                                      m.isFounder ? UIFactory.Warning : UIFactory.TextMuted, TextAlignmentOptions.MidlineLeft);
            pr.textWrappingMode = TextWrappingModes.NoWrap;

            StaffWidgets.SkillBars(card, m);

            // Pied : affectation / salaire + bouton
            RectTransform foot = UIFactory.CreateRow(card, 48f, 8f);
            foot.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            string info;
            if (candidate) info = $"{UIFactory.Money(m.salary)}/mois";
            else if (m.IsFree) info = $"<color={UIFactory.Hex(UIFactory.Warning)}>Libre</color>" + (m.isFounder ? "" : $" · {UIFactory.Money(m.salary)}/mois");
            else
            {
                CoasterProject p = GameManager.Coasters.GetProject(m.projectId);
                string axis = ProductionModel.AxisName(ProductionModel.Axes[Mathf.Clamp(m.axis, 0, ProductionModel.AXIS_COUNT - 1)]);
                info = $"<color={UIFactory.Hex(UIFactory.Success)}>{axis}</color>" + (m.isFounder || p == null ? "" : $" · {UIFactory.Money(m.salary)}");
            }
            TextMeshProUGUI t = UIFactory.CreateText(foot, info, 19f, UIFactory.TextMain, TextAlignmentOptions.MidlineLeft);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Ellipsis;
            UIFactory.SetWidth(t.rectTransform, 80f, 1f);

            int id = m.id;
            if (candidate)
            {
                float fee = StaffManager.HireFee(m);
                bool can = !sm.IsFull && GameManager.Finance.CurrentMoney >= fee;
                Button b = UIFactory.CreateButton(foot, "Embaucher", () =>
                {
                    if (GameManager.Staff.Hire(id, out string reason))
                    {
                        AudioManager.Play(Sfx.Success);
                        Toast($"Bienvenue à {m.name} !", UIFactory.Success);
                        Log($"<color={UIFactory.Hex(UIFactory.Success)}>Embauche : {m.name} ({StaffWidgets.ProfileName(m)}, {UIFactory.Money(m.salary)}/mois)</color>");
                    }
                    else Toast(reason, UIFactory.Danger);
                    MarkDirty();
                }, UIFactory.Success, 48f, can, 20f);
                UIFactory.SetWidth((RectTransform)b.transform, 150f);
            }
            else if (!m.isFounder)
            {
                bool confirm = confirmFireId == id;
                string label = confirm ? $"Confirmer (-{UIFactory.Money(StaffManager.Severance(m))})" : "Licencier";
                Button b = UIFactory.CreateButton(foot, label, () =>
                {
                    if (confirmFireId != id) { confirmFireId = id; MarkDirty(); return; }
                    confirmFireId = -1;
                    if (GameManager.Staff.Fire(id, out string reason))
                        Log($"{m.name} quitte l'entreprise (indemnité {UIFactory.Money(StaffManager.Severance(m))}).");
                    else Toast(reason, UIFactory.Danger);
                    MarkDirty();
                }, confirm ? UIFactory.Danger : UIFactory.SurfaceAlt, 48f, fontSize: 20f);
                UIFactory.SetWidth((RectTransform)b.transform, confirm ? 220f : 130f);
            }
        }

        /// <summary>Page Bilan : détail chiffré du plan et alertes</summary>
        private void BuildSummaryPage(RectTransform card, Contract contract, CoasterStats stats)
        {
            UIFactory.CreateText(card, "Bilan du plan", 26f, UIFactory.TextMain, bold: true);
            int late = contract.ExpectedMonthsLate(stats.buildMonths);
            float penalty = Mathf.Round(contract.fee * ContractSystem.LatePenaltyRate(late));
            float bonus = Mathf.Round(contract.fee * GameConstants.QUALITY_BONUS_RATE);

            var sb = new StringBuilder();
            sb.AppendLine($"Construction : <b>{UIFactory.Money(stats.cost)}</b>, payée par le client (plafond {UIFactory.Money(contract.costCap)})");
            sb.AppendLine($"Durée : {stats.buildMonths} mois pour {Mathf.Max(0, contract.monthsRemaining)} restant(s)" +
                          (late > 0 ? $" : <color={UIFactory.Hex(UIFactory.Warning)}>retard de {late} mois</color>" : ""));
            sb.AppendLine($"Honoraires : <b>{UIFactory.Money(contract.fee)}</b>" +
                          (penalty > 0f ? $" <color={UIFactory.Hex(UIFactory.Danger)}>- {UIFactory.Money(penalty)} de retard</color>" : "") +
                          $" · prime +{UIFactory.Money(bonus)} si qualité finale de {GameConstants.QUALITY_BONUS_THRESHOLD:P0} ou plus");
            sb.AppendLine($"Plaisir {stats.pleasure:F0}/100 · Innovation {stats.innovation:F0}/100 · Qualité du plan {stats.quality:P0}");
            sb.Append($"Durée du tour {stats.durationSeconds:F0} s · {stats.hourlyCapacity} pers./h");
            UIFactory.CreateText(card, sb.ToString(), 22f);

            foreach (string e in stats.errors)
                UIFactory.CreateText(card, e, 22f, UIFactory.Danger);
            foreach (string w in stats.warnings)
                UIFactory.CreateText(card, w, 22f, w.StartsWith("Synergie") ? UIFactory.Success : UIFactory.Warning);
            UIFactory.CreateText(card, "La qualité finale dépendra aussi du suivi du planning (salariés sur chaque axe) et des bugs restants.", 20f, UIFactory.TextMuted);
        }

        private static Color QualityColor(float q) =>
            q >= GameConstants.QUALITY_BONUS_THRESHOLD ? UIFactory.Success : q >= 0.5f ? UIFactory.TextMain : UIFactory.Warning;

        private static Color DifficultyColor(int difficulty) =>
            difficulty <= 2 ? UIFactory.Success : difficulty <= 3 ? UIFactory.TextMain : difficulty <= 4 ? UIFactory.Warning : UIFactory.Danger;

        private CoasterDesign DraftFromRequirements(CoasterData type, Contract contract)
        {
            draft = new CoasterDesign
            {
                coasterId = type.id,
                trackLength = Mathf.Clamp(contract.requirements.minTrackLength, type.minTrackLength, type.maxTrackLength),
                maxSpeed = Mathf.Max(20f, contract.requirements.minSpeed),
                inversions = contract.requirements.minInversions
            };

            // Cocher automatiquement le minimum d'éléments nécessaires aux inversions exigées
            if (draft.inversions > 0)
            {
                int capacity = 0;
                foreach (TechnologyData t in GameDatabase.Technologies)
                {
                    if (capacity >= draft.inversions) break;
                    if (t.isOptional && t.inversionsBonus > 0 && GameManager.Technologies.IsUnlocked(t.id) && t.IsCompatibleWith(type.coasterType))
                    {
                        draft.optionTechIds.Add(t.id);
                        capacity += t.inversionsBonus;
                    }
                }
            }
            return draft;
        }

        /// <summary>Ramène le plan dans les limites après un changement d'options</summary>
        private void ClampDraft(Contract contract)
        {
            CoasterStats stats = GameManager.Coasters.Evaluate(draft, contract);
            draft.maxSpeed = Mathf.Clamp(draft.maxSpeed, 20f, Mathf.Max(20f, stats.speedCap));
            draft.inversions = Mathf.Clamp(draft.inversions, 0, stats.inversionCap);
        }

        private void LaunchProject(Contract contract)
        {
            if (GameManager.Coasters.StartProject(draft, contract.id, out string reason))
            {
                CoasterProject project = GameManager.Coasters.GetProjectForContract(contract.id);
                workshopContractId = -1;
                draft = null;
                OpenProduction(project != null ? project.id : -1);   // affecter tout de suite les salariés
            }
            else
            {
                Log($"<color={UIFactory.Hex(UIFactory.Danger)}>Construction impossible : {reason}</color>");
            }
        }

        /// <summary>
        /// Réglage sur une seule ligne compacte : « libellé   valeur   [-10][-1][+1][+10] ».
        /// Toute nouvelle caractéristique (débloquée par la recherche) se règle avec cette même ligne.
        /// </summary>
        private void ParamRow(Transform parent, string label, string value, float[] steps, System.Action<float> apply)
        {
            RectTransform row = UIFactory.CreateRow(parent, SMALL_BUTTON_HEIGHT, 8f);
            row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;

            TextMeshProUGUI l = UIFactory.CreateText(row, label, 24f, UIFactory.TextMain, TextAlignmentOptions.MidlineLeft);
            l.textWrappingMode = TextWrappingModes.NoWrap;
            UIFactory.SetWidth(l.rectTransform, 170f, 1f);
            TextMeshProUGUI v = UIFactory.CreateText(row, value, 26f, UIFactory.TextMain, TextAlignmentOptions.MidlineRight, true);
            v.textWrappingMode = TextWrappingModes.NoWrap;
            UIFactory.SetWidth(v.rectTransform, 150f);

            foreach (float step in steps)
            {
                float s = step;
                string text = (s > 0 ? "+" : "") + s.ToString("0");
                Button b = UIFactory.CreateButton(row, text, () => { apply(s); MarkDirty(); }, UIFactory.SurfaceAlt, SMALL_BUTTON_HEIGHT, fontSize: SMALL_BUTTON_FONT);
                UIFactory.SetWidth((RectTransform)b.transform, STEP_BUTTON_WIDTH);
            }
        }

        // ===================================================================
        // ONGLET RECHERCHE
        // ===================================================================

        private void BuildResearchTab()
        {
            // --- Sous-onglets : Technologies | Brevets ---
            PatentManager pm = GameManager.Patents;
            int available = 0;
            foreach (PatentData p in GameDatabase.Patents) if (pm.GetStatus(p) == PatentStatus.Available) available++;

            RectTransform tabs = UIFactory.CreateRow(content, SUB_TAB_HEIGHT, 10f);
            SubTab(tabs, "Technologies", !showPatents, UIFactory.Research, () => { showPatents = false; MarkDirty(); });
            SubTab(tabs, available > 0 ? $"Brevets <size=18>({available} à financer)</size>" : "Brevets", showPatents, UIFactory.Gold, () => { showPatents = true; MarkDirty(); });

            if (showPatents) BuildPatentsView();
            else BuildTechnologiesView();
        }

        private void BuildTechnologiesView()
        {
            TechnologyManager tm = GameManager.Technologies;

            // --- Laboratoire : recherche en cours ---
            RectTransform current = CompactCard();
            current.GetComponent<Image>().color = UIFactory.SurfaceAlt;
            if (tm.IsResearching)
            {
                UIFactory.CreateText(current, $"En cours : <b>{tm.CurrentResearch.technologyName}</b> · {tm.ResearchMonthsRemaining} mois restants",
                                     24f, UIFactory.Research);
                UIFactory.CreateProgressBar(current, tm.ResearchProgress, UIFactory.Research, 12f);
            }
            else
                UIFactory.CreateText(current, "<b>Laboratoire inactif.</b> Touchez une case bordée de bleu.", 24f, UIFactory.TextMain);

            // --- Légende ---
            RectTransform legend = UIFactory.CreateRow(content, 34f, 8f);
            LegendChip(legend, "Maîtrisée", ResearchTree.StateColor(ResearchTree.NodeState.Mastered));
            LegendChip(legend, "En cours", ResearchTree.StateColor(ResearchTree.NodeState.Researching));
            LegendChip(legend, "Disponible", UIFactory.Primary);
            LegendChip(legend, "Verrouillée", UIFactory.Disabled);
            LegendChip(legend, "B = brevet", UIFactory.Gold);

            // --- Arbre ---
            ResearchTree.Create(content, selectedTechId, ShowTechSheet);
        }

        private static void LegendChip(Transform row, string label, Color color)
        {
            bool available = color == UIFactory.Primary;
            Color bg = available ? UIFactory.Surface : color;
            RectTransform chip = UIFactory.CreatePanel(row, "Chip", bg);
            UISprites.MakeRounded(chip.GetComponent<Image>(), 12f);
            if (available)
            {
                var o = chip.gameObject.AddComponent<Outline>();
                o.effectColor = UIFactory.Primary;
                o.effectDistance = new Vector2(2f, -2f);
            }
            TextMeshProUGUI t = UIFactory.CreateText(chip, label, 17f, bg == UIFactory.Disabled ? UIFactory.TextMuted : UIFactory.ContrastText(bg),
                                                     TextAlignmentOptions.Center, true);
            UIFactory.Stretch(t.rectTransform);
            t.textWrappingMode = TextWrappingModes.NoWrap;
        }

        // ===================================================================
        // SOUS-ONGLET BREVETS
        // ===================================================================

        private void BuildPatentsView()
        {
            PatentManager pm = GameManager.Patents;

            // --- Règle du jeu, en bref ---
            RectTransform intro = CompactCard();
            intro.GetComponent<Image>().color = UIFactory.SurfaceAlt;
            UIFactory.CreateText(intro,
                "Un brevet est une <b>découverte générale</b> (matériau, électronique...) dont dépendent certaines technologies. " +
                $"Il ne bloque personne : qui l'exploite sans le détenir paie <b>{GameConstants.PATENT_ROYALTY_RATE:P0}</b> du coût de chaque recherche qui l'utilise, " +
                $"pendant <b>{GameConstants.PATENT_DURATION_YEARS} ans</b>. Soyez le premier à le déposer, et c'est la concurrence qui vous paiera.",
                22f, UIFactory.TextMain);

            // --- Bureau de recherche externe ---
            SmallSection("Bureau de recherche externe");
            RectTransform office = CompactCard();
            if (pm.IsFunding)
            {
                PatentData f = pm.CurrentFunding;
                UIFactory.CreateText(office, $"Découverte en cours : <b>{f.patentName}</b> · encore {pm.FundingMonthsRemaining} mois", 24f, UIFactory.TextMain);
                UIFactory.CreateProgressBar(office, pm.FundingProgress, UIFactory.Gold, 12f);
                UIFactory.CreateText(office, $"Course contre la montre : la concurrence le déposera en {f.historicalYear}.", 21f, UIFactory.Warning);
            }
            else
                UIFactory.CreateText(office, "Libre : financez une découverte ci-dessous (une à la fois, payée à la commande).", 22f, UIFactory.TextMuted);
            UIFactory.CreateText(office, "Votre propre laboratoire de scientifiques : bientôt (recrutement).", 20f, UIFactory.TextMuted);

            // --- Chiffres ---
            int owned = 0;
            foreach (OwnedPatent o in pm.Owned) if (o.expiryYear > Year) owned++;
            RectTransform stats = UIFactory.CreateStatRow(content, 84f);
            stats.GetComponent<HorizontalLayoutGroup>().spacing = 8f;
            UIFactory.CreateStatTile(stats, "Brevets valides", $"{owned}", UIFactory.Gold, compact: true);
            UIFactory.CreateStatTile(stats, "Redevances reçues", UIFactory.Money(pm.RoyaltiesEarned), UIFactory.Success, compact: true);
            UIFactory.CreateStatTile(stats, "Redevances payées", UIFactory.Money(pm.RoyaltiesPaid), UIFactory.Danger, compact: true);

            // --- Liste par situation ---
            PatentGroup("À financer", PatentStatus.Available);
            PatentGroup("Vos brevets", PatentStatus.Owned, PatentStatus.OwnedExpired);
            PatentGroup("Détenus par la concurrence", PatentStatus.Competitor);
            PatentGroup("À venir", PatentStatus.Upcoming);
            PatentGroup("Domaine public", PatentStatus.PublicDomain);
        }

        private void PatentGroup(string title, params PatentStatus[] statuses)
        {
            PatentManager pm = GameManager.Patents;
            var list = new List<PatentData>();
            foreach (PatentData p in GameDatabase.Patents)
                if (System.Array.IndexOf(statuses, pm.GetStatus(p)) >= 0) list.Add(p);
            if (list.Count == 0) return;

            SmallSection($"{title} ({list.Count})");
            foreach (PatentData p in list) PatentCard(p);
        }

        /// <summary>Carte compacte : logo, nom, situation, technologies qui l'exploitent, bouton Financer</summary>
        private void PatentCard(PatentData p)
        {
            PatentManager pm = GameManager.Patents;
            PatentStatus s = pm.GetStatus(p);

            RectTransform card = UIFactory.CreateCard(content);
            var layout = card.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 12, 12);
            layout.spacing = 4f;

            RectTransform row = UIFactory.CreateRow(card, 76f, 14f);
            row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;

            bool dim = s == PatentStatus.Upcoming || s == PatentStatus.PublicDomain || s == PatentStatus.OwnedExpired;
            RectTransform iconSlot = UIFactory.CreateRect(row, "IconSlot");
            UIFactory.SetWidth(iconSlot, 60f);
            RectTransform icon = UIIcons.Create(iconSlot, UIIcons.ForField(p.field), 60f, dim ? UIFactory.TextMuted : FieldColor(p.field), Color.white);
            icon.anchorMin = icon.anchorMax = new Vector2(0.5f, 0.5f);

            RectTransform texts = UIFactory.CreateRect(row, "Texts");
            UIFactory.AddVertical(texts.gameObject, 0f, new RectOffset(), fitHeight: false);
            texts.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
            UIFactory.SetWidth(texts, 300f, 1f);
            TextMeshProUGUI name = UIFactory.CreateText(texts, p.patentName, 26f, UIFactory.TextMain, TextAlignmentOptions.MidlineLeft, true);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.overflowMode = TextOverflowModes.Ellipsis;
            TextMeshProUGUI status = UIFactory.CreateText(texts, $"{FieldName(p.field)} · {PatentStatusText(p, s)}", 20f, PatentStatusColor(s), TextAlignmentOptions.MidlineLeft);
            status.textWrappingMode = TextWrappingModes.NoWrap;
            status.overflowMode = TextOverflowModes.Ellipsis;

            if (s == PatentStatus.Available)
            {
                bool can = pm.CanFund(p, out string reason);
                string id = p.id;
                string label = can ? $"Financer\n<size=20>{UIFactory.Money(pm.GetFundingCost(p))} · {pm.GetFundingMonths(p)} mois</size>"
                                   : $"<size=20>{reason}</size>";
                Button b = UIFactory.CreateButton(row, label, () =>
                {
                    if (GameManager.Patents.StartFunding(id)) Toast($"Bureau externe : découverte « {GameDatabase.GetPatent(id).patentName} » lancée", UIFactory.Gold);
                    MarkDirty();
                }, UIFactory.Gold, 76f, can, 26f);
                UIFactory.SetWidth((RectTransform)b.transform, 230f);
            }

            // Technologies qui l'exploitent directement
            var users = new List<string>();
            foreach (TechnologyData t in GameDatabase.Technologies)
                if (t.requiredPatents.Contains(p)) users.Add(t.technologyName);
            string usedBy = users.Count > 0 ? $"Exploité par : {string.Join(", ", users)}" : "";
            UIFactory.CreateText(card, $"{p.description} <color={UIFactory.Hex(UIFactory.Primary)}>{usedBy}</color>", 19f, UIFactory.TextMuted);
        }

        private string PatentStatusText(PatentData p, PatentStatus s)
        {
            PatentManager pm = GameManager.Patents;
            OwnedPatent o = pm.GetOwned(p.id);
            switch (s)
            {
                case PatentStatus.Available:    return $"la concurrence le déposera en {p.historicalYear}";
                case PatentStatus.Funding:      return $"découverte en cours ({pm.FundingMonthsRemaining} mois)";
                case PatentStatus.Owned:        return $"à vous jusqu'en {o.expiryYear} · {UIFactory.Money(o.royaltiesEarned)} reçus";
                case PatentStatus.OwnedExpired: return $"expiré en {o.expiryYear} · {UIFactory.Money(o.royaltiesEarned)} reçus";
                case PatentStatus.Competitor:   return $"{HolderName(p)} jusqu'en {PatentManager.CompetitorExpiryYear(p)} : redevance {GameConstants.PATENT_ROYALTY_RATE:P0}";
                case PatentStatus.PublicDomain: return "libre de droits";
                default:                        return $"découvrable dès {PatentManager.EarliestYear(p)}";
            }
        }

        /// <summary>Entreprise qui détient le brevet historique (« la concurrence » si inconnue)</summary>
        private static string HolderName(PatentData p)
        {
            string holder = GameManager.Competitors != null ? GameManager.Competitors.GetPatentHolder(p.id) : null;
            return string.IsNullOrEmpty(holder) ? "concurrence" : holder;
        }

        private static Color PatentStatusColor(PatentStatus s) => s switch
        {
            PatentStatus.Available  => UIFactory.Warning,
            PatentStatus.Funding    => UIFactory.Accent,
            PatentStatus.Owned      => UIFactory.Success,
            PatentStatus.Competitor => UIFactory.Danger,
            _                       => UIFactory.TextMuted
        };

        private static Color FieldColor(PatentField f) => f switch
        {
            PatentField.Materials   => UIFactory.Engineering,
            PatentField.Mechanics   => UIFactory.Warning,
            PatentField.Electronics => UIFactory.Research,
            PatentField.Computing   => UIFactory.Primary,
            _                       => UIFactory.Success
        };

        private static string FieldName(PatentField f) => f switch
        {
            PatentField.Materials   => "Matériaux",
            PatentField.Mechanics   => "Mécanique",
            PatentField.Electronics => "Électronique",
            PatentField.Computing   => "Informatique",
            _                       => "Hydraulique"
        };

        // ===================================================================
        // FICHE D'UNE TECHNOLOGIE (fenêtre en bas de l'écran)
        // ===================================================================

        private void ShowTechSheet(TechnologyData t)
        {
            HideTechSheet();
            selectedTechId = t.id;
            MarkDirty();

            TechnologyManager tm = GameManager.Technologies;
            PatentManager pm = GameManager.Patents;
            ResearchTree.NodeState state = ResearchTree.GetState(t);

            techSheet = UIFactory.CreateRect(canvas.transform, "TechSheet");
            UIFactory.Stretch(techSheet);
            // Fond cliquable (ferme la fiche) ; la fiche est un objet frère pour que ses clics n'y remontent pas
            RectTransform backdrop = UIFactory.CreatePanel(techSheet, "Backdrop", new Color(0.1f, 0.12f, 0.2f, 0.55f), raycast: true);
            UIFactory.Stretch(backdrop);
            Button dismiss = backdrop.gameObject.AddComponent<Button>();
            dismiss.transition = Selectable.Transition.None;
            dismiss.onClick.AddListener(HideTechSheet);

            RectTransform card = UIFactory.CreateCard(techSheet);
            card.anchorMin = new Vector2(0.03f, 0f);
            card.anchorMax = new Vector2(0.97f, 0f);
            card.pivot = new Vector2(0.5f, 0f);
            card.anchoredPosition = new Vector2(0f, 24f);
            card.GetComponent<Image>().raycastTarget = true;
            var fitter = card.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            card.GetComponent<VerticalLayoutGroup>().spacing = 8f;

            // En-tête : logo, nom, catégorie
            RectTransform head = UIFactory.CreateRow(card, 70f, 16f);
            head.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            RectTransform slot = UIFactory.CreateRect(head, "IconSlot");
            UIFactory.SetWidth(slot, 64f);
            RectTransform icon = UIIcons.Create(slot, UIIcons.ForCategory(t.category), 64f, ResearchTree.CategoryColor(t.category), Color.white);
            icon.anchorMin = icon.anchorMax = new Vector2(0.5f, 0.5f);
            TextMeshProUGUI title = UIFactory.CreateText(head, $"{t.technologyName}\n<size=24><color={UIFactory.Hex(UIFactory.TextMuted)}>{CategoryName(t.category)}</color></size>",
                                                         36f, UIFactory.TextMain, TextAlignmentOptions.MidlineLeft, true);
            UIFactory.SetWidth(title.rectTransform, 300f, 1f);

            UIFactory.CreateText(card, t.description, 24f, UIFactory.TextMuted);
            string effects = EffectsText(t);
            if (effects.Length > 0) UIFactory.CreateText(card, effects, 24f, UIFactory.Success, bold: true);

            string history = !string.IsNullOrEmpty(t.historicalFirstCoaster) ? $"{t.historicalFirstYear}, {t.historicalFirstCoaster}" : $"{t.historicalFirstYear}";
            int ahead = tm.YearsAheadOfHistory(t);
            if (state == ResearchTree.NodeState.Mastered)
                UIFactory.CreateText(card, "Maîtrisée.", 24f, UIFactory.Success, bold: true);
            else
                UIFactory.CreateText(card, $"Dans l'histoire : {history}." + (ahead > 0 ? $" Vous auriez {ahead} an(s) d'avance (coût majoré)." : ""),
                                     22f, ahead > 0 ? UIFactory.Accent : UIFactory.TextMuted);

            bool missingPatent = false;
            if (state != ResearchTree.NodeState.Mastered)
            {
                UIFactory.CreateText(card, "Conditions", 28f, UIFactory.Accent, bold: true);
                Condition(card, Year >= t.availableFromYear, $"Année {t.availableFromYear} atteinte");
                foreach (TechnologyData p in t.prerequisites)
                    Condition(card, tm.IsUnlocked(p.id), $"Maîtriser « {p.technologyName} »");
                foreach (PatentData p in t.requiredPatents)
                {
                    bool ok = pm.IsDiscovered(p);
                    if (!ok) missingPatent = true;
                    Condition(card, ok, $"Brevet « {p.patentName} » : {PatentStatusText(p, pm.GetStatus(p))}");
                }
                if (t.minimumReputation > 0)
                    Condition(card, GameManager.Reputation.CurrentReputation >= t.minimumReputation, $"Réputation {t.minimumReputation:F0}");

                // Redevances : brevets de la concurrence exploités ici ou par un prérequis
                List<PatentData> royalties = pm.GetRoyaltyPatents(t);
                if (royalties.Count > 0)
                {
                    var names = new List<string>();
                    foreach (PatentData p in royalties) names.Add(p.patentName);
                    UIFactory.CreateText(card, $"Redevance à la concurrence : {GameConstants.PATENT_ROYALTY_RATE * royalties.Count:P0} ({string.Join(", ", names)}), " +
                                               $"soit {UIFactory.Money(tm.GetRoyaltyCost(t))}", 22f, UIFactory.Danger);
                }
            }

            // Actions
            RectTransform row = UIFactory.CreateRow(card, 96f, 14f);
            if (state == ResearchTree.NodeState.Available)
            {
                bool can = tm.CanResearch(t, out string reason);
                string id = t.id;
                string label = can
                    ? $"Rechercher · {UIFactory.Money(tm.GetResearchCost(t))} · {tm.GetResearchMonths(t)} mois"
                    : $"{reason} ({UIFactory.Money(tm.GetResearchCost(t))})";
                UIFactory.CreateButton(row, label, () =>
                {
                    if (GameManager.Technologies.StartResearch(id)) HideTechSheet();
                    MarkDirty();
                }, UIFactory.Research, 96f, can, 28f);
            }
            else if (missingPatent)
                UIFactory.CreateButton(row, "Voir les brevets", () => { HideTechSheet(); showPatents = true; MarkDirty(); }, UIFactory.Gold, 96f, fontSize: 28f);

            Button close = UIFactory.CreateButton(row, "Fermer", HideTechSheet, UIFactory.SurfaceAlt, 96f, fontSize: 28f);
            if (row.childCount > 1) UIFactory.SetWidth((RectTransform)close.transform, 200f);
        }

        private static void Condition(Transform parent, bool ok, string text)
        {
            string mark = ok ? $"<color={UIFactory.Hex(UIFactory.Success)}><b>OK</b></color>" : $"<color={UIFactory.Hex(UIFactory.Danger)}><b>--</b></color>";
            UIFactory.CreateText(parent, $"{mark}   {text}", 23f, ok ? UIFactory.TextMuted : UIFactory.TextMain);
        }

        private void HideTechSheet()
        {
            if (techSheet != null) Destroy(techSheet.gameObject);
            techSheet = null;
        }

        // ===================================================================
        // ONGLET JOURNAL
        // ===================================================================

        private void BuildJournalTab()
        {
            RectTransform tabs = UIFactory.CreateRow(content, SUB_TAB_HEIGHT, 10f);
            SubTab(tabs, "La Gazette", !showCompany, UIFactory.Ink, () => { showCompany = false; MarkDirty(); });
            SubTab(tabs, "Mon entreprise", showCompany, UIFactory.TabColors[(int)Tab.Journal], () => { showCompany = true; MarkDirty(); });

            if (showCompany) BuildCompanyView();
            else GazettePage.Build(content, GM.CompanyName);
        }

        /// <summary>Statistiques de l'entreprise, registre des événements et réglages</summary>
        private void BuildCompanyView()
        {
            FinanceManager f = GameManager.Finance;
            ContractSystem cs = GameManager.Contracts;
            PatentManager pm = GameManager.Patents;
            CompetitorManager comp = GameManager.Competitors;

            List<RankingEntry> ranking = comp.GetRanking(GM.CompanyName);
            int rank = ranking.FindIndex(r => r.isPlayer) + 1;
            int patents = 0;
            foreach (OwnedPatent o in pm.Owned) if (o.expiryYear > Year) patents++;

            PlayerValueBreakdown v = comp.GetPlayerValueBreakdown();
            SmallSection("Capitalisation");
            StatLine(("Valeur estimée", UIFactory.Money(v.total), UIFactory.Accent),
                     ("Rang", $"{rank} / {ranking.Count}", UIFactory.TextMain),
                     ("Sur un an", $"{comp.PlayerYearChange * 100f:+0.0;-0.0;0} %", comp.PlayerYearChange >= 0f ? UIFactory.Success : UIFactory.Danger));

            // Détail du calcul : ce qu'un acheteur paierait pour la société
            RectTransform calc = CompactCard();
            UIFactory.CreateText(calc, "Comment elle est calculée (ce qu'un acheteur paierait pour votre société) :", 22f, UIFactory.TextMuted);
            ValueLine(calc, "Trésorerie", v.cash);
            if (v.loans > 0f) ValueLine(calc, "Prêts à rembourser", -v.loans);
            ValueLine(calc, $"Activité : chiffre d'affaires des 12 derniers mois ({UIFactory.Money(v.revenue12Months)}) x {GameConstants.PLAYER_VALUE_REVENUE_MULTIPLE:0.0#}", v.revenuePart);
            ValueLine(calc, $"Notoriété : réputation {v.reputation:F0}", v.reputationPart);
            ValueLine(calc, $"Brevets valides ({v.patents})", v.patentsPart);
            UIFactory.CreateText(calc, $"<b>Total : {UIFactory.Money(v.total)}</b>  <size=20><color={UIFactory.Hex(UIFactory.TextMuted)}>" +
                                       $"(les concurrents sont évalués de la même façon, sur leur chiffre d'affaires réel)</color></size>", 24f, UIFactory.Accent);

            SmallSection("Finances");
            StatLine(("Trésorerie", UIFactory.Money(f.CurrentMoney), f.IsInDebt ? UIFactory.Danger : UIFactory.TextMain),
                     ("Frais fixes / mois", UIFactory.Money(f.MonthlyExpenses), UIFactory.TextMain),
                     ("Découvert", $"{f.MonthsInDebt}/{GameConstants.BANKRUPTCY_MONTHS_IN_DEBT} mois", f.MonthsInDebt > 0 ? UIFactory.Danger : UIFactory.TextMain));
            StatLine(("Revenus cumulés", UIFactory.Money(f.TotalRevenue), UIFactory.Success),
                     ("Dépenses cumulées", UIFactory.Money(f.TotalExpenses), UIFactory.Danger),
                     ("Prêts", UIFactory.Money(f.TotalLoans), UIFactory.TextMain));

            SmallSection("Activité");
            StatLine(("Coasters livrés", $"{GameManager.Coasters.BuiltCoasters.Count}", UIFactory.Success),
                     ("Contrats réussis", $"{cs.TotalContractsWon}", UIFactory.Success),
                     ("Contrats échoués", $"{cs.TotalContractsFailed}", cs.TotalContractsFailed > 0 ? UIFactory.Danger : UIFactory.TextMain));
            StatLine(("Brevets valides", $"{patents}", UIFactory.Gold),
                     ("Redevances reçues", UIFactory.Money(pm.RoyaltiesEarned), UIFactory.Success),
                     ("Redevances payées", UIFactory.Money(pm.RoyaltiesPaid), UIFactory.Danger));

            SmallSection("Registre");
            RectTransform log = CompactCard();
            if (logLines.Count == 0) UIFactory.CreateText(log, "Rien à signaler.", 22f, UIFactory.TextMuted);
            foreach (string line in logLines)
                UIFactory.CreateText(log, line, 22f);

            // Réglages : petits boutons
            UIFactory.CreateSpacer(content, 10f);
            RectTransform menuRow = UIFactory.CreateRow(content, SMALL_BUTTON_HEIGHT, 10f);
            UIFactory.CreateButton(menuRow, "Accueil", ShowMainMenu, UIFactory.Ink, SMALL_BUTTON_HEIGHT, fontSize: SMALL_BUTTON_FONT);
            UIFactory.CreateButton(menuRow, "Sauvegarder", () =>
            {
                bool ok = GM.SaveGame(SaveManager.MANUAL);
                Toast(ok ? "Partie sauvegardée." : "Sauvegarde impossible.", ok ? UIFactory.Success : UIFactory.Danger);
                if (ok) AudioManager.Play(Sfx.Success);
            }, UIFactory.Success, SMALL_BUTTON_HEIGHT, fontSize: SMALL_BUTTON_FONT);
            UIFactory.CreateButton(menuRow, "Options", () => OptionsPanel.Show(canvas.transform, MarkDirty), UIFactory.Primary, SMALL_BUTTON_HEIGHT, fontSize: SMALL_BUTTON_FONT);
            UIFactory.CreateButton(menuRow, "Présentation", OpenIntro, UIFactory.SurfaceAlt, SMALL_BUTTON_HEIGHT, fontSize: SMALL_BUTTON_FONT);
            UIFactory.CreateButton(menuRow, "Recommencer", () => GM.StartNewGame(difficulty), UIFactory.Danger, SMALL_BUTTON_HEIGHT, fontSize: SMALL_BUTTON_FONT);
        }

        /// <summary>Ligne « libellé ........ montant » du détail de la capitalisation</summary>
        private static void ValueLine(Transform parent, string label, float amount)
        {
            RectTransform row = UIFactory.CreateRow(parent, 34f, 8f);
            row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            TextMeshProUGUI l = UIFactory.CreateText(row, label, 22f, UIFactory.TextMain, TextAlignmentOptions.MidlineLeft);
            l.textWrappingMode = TextWrappingModes.NoWrap;
            l.overflowMode = TextOverflowModes.Ellipsis;
            UIFactory.SetWidth(l.rectTransform, 300f, 1f);
            TextMeshProUGUI a = UIFactory.CreateText(row, (amount > 0f ? "+" : "") + UIFactory.Money(amount), 22f,
                                                     amount < 0f ? UIFactory.Danger : UIFactory.TextMain, TextAlignmentOptions.MidlineRight, true);
            a.textWrappingMode = TextWrappingModes.NoWrap;
            UIFactory.SetWidth(a.rectTransform, 200f);
        }

        /// <summary>Ligne de trois chiffres clés compacts</summary>
        private void StatLine(params (string label, string value, Color color)[] stats)
        {
            RectTransform row = UIFactory.CreateStatRow(content, 80f);
            row.GetComponent<HorizontalLayoutGroup>().spacing = 8f;
            foreach (var s in stats) UIFactory.CreateStatTile(row, s.label, s.value, s.color, compact: true);
        }

        /// <summary>Bouton de sous-onglet compact (coloré si sélectionné)</summary>
        private static void SubTab(Transform row, string label, bool selected, Color color, System.Action action)
        {
            UIFactory.CreateButton(row, label, action, selected ? color : UIFactory.SurfaceAlt, SUB_TAB_HEIGHT, fontSize: SMALL_BUTTON_FONT);
        }

        // ===================================================================
        // INAUGURATION (note du public)
        // ===================================================================

        private void ShowInauguration(CoasterProject p)
        {
            bool wasPaused = GM.IsPaused;
            GM.SetPause(true);

            popup = UIFactory.CreatePanel(canvas.transform, "Inauguration", new Color(0.1f, 0.12f, 0.2f, 0.7f), raycast: true);
            UIFactory.Stretch(popup);

            RectTransform box = UIFactory.CreateCard(popup);
            box.anchorMin = new Vector2(0.06f, 0.16f);
            box.anchorMax = new Vector2(0.94f, 0.84f);
            box.offsetMin = box.offsetMax = Vector2.zero;
            var layout = box.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(44, 44, 40, 36);
            layout.spacing = 18f;
            layout.childAlignment = TextAnchor.UpperCenter;

            float score = p.PublicScore;
            Color scoreColor = score >= 8f ? UIFactory.Success : score >= 5f ? UIFactory.Gold : UIFactory.Danger;
            string verdict = score >= 9f ? "Triomphe ! La file d'attente fait le tour du parc."
                           : score >= 8f ? "Un grand succès, le public en redemande."
                           : score >= 6.5f ? "Le public est conquis."
                           : score >= 5f ? "Un accueil correct, sans plus."
                           : "Déception : les visiteurs boudent le manège.";

            UIFactory.CreateText(box, "Inauguration !", 56f, UIFactory.Sensation, TextAlignmentOptions.Center, true);
            UIFactory.CreateText(box, p.name, UIFactory.FONT_BODY, UIFactory.TextMuted, TextAlignmentOptions.Center);

            // Note du public dans un grand disque
            RectTransform scoreRow = UIFactory.CreateRow(box, 220f);
            scoreRow.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            Image disc = UIFactory.CreateCircle(scoreRow, scoreColor, 210f);
            TextMeshProUGUI scoreText = UIFactory.CreateText(disc.transform, $"{score:0.0}<size=40>/10</size>", 84f,
                                                             UIFactory.ContrastText(scoreColor), TextAlignmentOptions.Center, true);
            UIFactory.Stretch(scoreText.rectTransform);
            scoreText.textWrappingMode = TextWrappingModes.NoWrap;
            UIEffects.Pulse((RectTransform)disc.transform, 0.3f);
            AudioManager.Play(score >= 5f ? Sfx.Success : Sfx.Fail);

            UIFactory.CreateText(box, verdict, UIFactory.FONT_BODY, UIFactory.TextMain, TextAlignmentOptions.Center, true);

            // Bilan de la production
            RectTransform counters = UIFactory.CreateRow(box, 50f, 30f);
            var ch = counters.GetComponent<HorizontalLayoutGroup>();
            ch.childForceExpandWidth = false;
            ch.childAlignment = TextAnchor.MiddleCenter;
            UIFactory.CreateCounter(counters, UIFactory.Engineering, $"Planning suivi à {p.Alignment * 100f:F0} %", out _);
            UIFactory.CreateCounter(counters, UIFactory.Defect, $"{p.defects} bug(s)", out _);

            UIFactory.CreateText(box, p.feedback, UIFactory.FONT_SMALL, UIFactory.Accent, TextAlignmentOptions.Center);

            // Résultat du contrat
            if (contractResults.TryGetValue(p.contractId, out Contract c))
            {
                string result = c.status == ContractStatus.Completed
                    ? $"Le client vous verse vos honoraires : <b>{UIFactory.Money(c.finalPayment)}</b>" +
                      (c.qualityBonus > 0f ? " (prime de qualité comprise)" : "") +
                      (c.latePenalty > 0f ? $"\n<color={UIFactory.Hex(UIFactory.Warning)}>Retard de {c.monthsLateAtDelivery} mois : {UIFactory.Money(c.latePenalty)} retenus</color>" : "")
                    : $"<color={UIFactory.Hex(UIFactory.Danger)}>Le client refuse le coaster : {c.failureReason}</color>";
                UIFactory.CreateText(box, result, UIFactory.FONT_SMALL, UIFactory.TextMain, TextAlignmentOptions.Center);
            }

            RectTransform flex = UIFactory.CreateRect(box, "Flex");
            flex.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;

            UIFactory.CreateButton(box, "Continuer", () =>
            {
                HidePopup();
                if (!wasPaused && !GM.IsGameOver) GM.SetPause(false);
            }, UIFactory.Success, 120f);
        }

        private void HidePopup()
        {
            if (popup != null) Destroy(popup.gameObject);
            popup = null;
        }

        // ===================================================================
        // NOTIFICATIONS
        // ===================================================================

        /// <summary>Bandeau coloré temporaire au-dessus des onglets</summary>
        private void Toast(string message, Color color)
        {
            if (fxLayer == null) return;
            RectTransform t = UIFactory.CreatePanel(fxLayer, "Toast", color);
            UISprites.MakeRounded(t.GetComponent<Image>(), UIFactory.BUTTON_RADIUS);
            t.anchorMin = new Vector2(0.04f, 0f);
            t.anchorMax = new Vector2(0.96f, 0f);
            t.pivot = new Vector2(0.5f, 0f);
            t.sizeDelta = new Vector2(0f, 110f);
            t.anchoredPosition = new Vector2(0f, TAB_BAR_HEIGHT + 20f);
            TextMeshProUGUI label = UIFactory.CreateText(t, message, 30f, UIFactory.ContrastText(color), TextAlignmentOptions.Center, true);
            UIFactory.Stretch(label.rectTransform, 24f, 24f, 8f, 8f);
            label.enableAutoSizing = true;
            label.fontSizeMin = 20f;
            label.fontSizeMax = 30f;

            // Un seul bandeau à la fois
            for (int i = fxLayer.childCount - 1; i >= 0; i--)
            {
                Transform child = fxLayer.GetChild(i);
                if (child != t && child.name == "Toast") Destroy(child.gameObject);
            }
            UIEffects.Toast(t, TOAST_SECONDS);
        }

        // ===================================================================
        // FIN DE PARTIE
        // ===================================================================

        private void ShowOverlay(string message)
        {
            HideOverlay();
            overlay = UIFactory.CreatePanel(canvas.transform, "GameOver", new Color(0, 0, 0, 0.85f), raycast: true);
            UIFactory.Stretch(overlay);

            RectTransform box = UIFactory.CreateCard(overlay);
            box.anchorMin = new Vector2(0.08f, 0.35f);
            box.anchorMax = new Vector2(0.92f, 0.65f);
            box.offsetMin = box.offsetMax = Vector2.zero;

            UIFactory.CreateText(box, "Fin de partie", UIFactory.FONT_TITLE, UIFactory.Danger, TextAlignmentOptions.Center, true);
            UIFactory.CreateText(box, message, UIFactory.FONT_BODY, align: TextAlignmentOptions.Center);
            UIFactory.CreateText(box, $"{GameManager.Coasters.BuiltCoasters.Count} coasters livrés · réputation {GameManager.Reputation.CurrentReputation:F0}",
                                 UIFactory.FONT_SMALL, UIFactory.TextMuted, TextAlignmentOptions.Center);
            RectTransform endRow = UIFactory.CreateRow(box, 120f, 16f);
            UIFactory.CreateButton(endRow, "Accueil", () => { HideOverlay(); ShowMainMenu(); }, UIFactory.Ink, 120f);
            UIFactory.CreateButton(endRow, "Nouvelle partie", () => GM.StartNewGame(difficulty), UIFactory.Primary, 120f);
        }

        private void HideOverlay()
        {
            if (overlay != null) Destroy(overlay.gameObject);
            overlay = null;
        }

        // ===================================================================
        // PETITS AIDES D'AFFICHAGE
        // ===================================================================

        private void Section(string title)
        {
            UIFactory.CreateSpacer(content, 8f);
            UIFactory.CreateText(content, title, UIFactory.FONT_TITLE - 6f, UIFactory.Accent, bold: true);
        }

        private void Muted(string text, Transform parent = null)
        {
            UIFactory.CreateText(parent != null ? parent : content, text, UIFactory.FONT_SMALL, UIFactory.TextMuted);
        }

        private static string RequirementsText(Contract c)
        {
            var r = c.requirements;
            string inv = r.minInversions > 0 ? $" · {r.minInversions} inversion(s) min." : "";
            return $"{CalculationSystem.GetTypeName(c.coasterType)} · {r.minSpeed:F0} km/h min. · {r.minTrackLength:F0} m min.{inv}";
        }

        /// <summary>Message si le joueur ne sait pas encore construire ce type (null sinon)</summary>
        private static string TypeLockReason(CoasterType type)
        {
            CoasterData data = GameDatabase.GetCoaster(type);
            if (data == null) return "Type de coaster inconnu.";
            foreach (TechnologyData req in data.requiredTechnologies)
                if (!GameManager.Technologies.IsUnlocked(req.id))
                    return $"Type non maîtrisé : recherchez « {req.technologyName} ».";
            return null;
        }

        private static Color DifficultyColor(ContractDifficulty d) => d switch
        {
            ContractDifficulty.Easy   => UIFactory.Success,
            ContractDifficulty.Medium => UIFactory.Primary,
            ContractDifficulty.Hard   => UIFactory.Warning,
            _                         => UIFactory.Danger
        };

        private static string EffectsText(TechnologyData t)
        {
            var parts = new List<string>();
            if (t.isOptional) parts.Add("option de conception");
            if (t.speedBonus > 0) parts.Add($"+{t.speedBonus:F0} km/h");
            if (t.inversionsBonus > 0) parts.Add($"jusqu'à {t.inversionsBonus} inversion(s)");
            if (t.pleasureBonus > 0) parts.Add($"+{t.pleasureBonus:F0} plaisir");
            if (t.capacityBonus > 0) parts.Add($"+{t.capacityBonus * 100f:F0} % capacité");
            if (t.maintenanceReduction > 0) parts.Add($"-{t.maintenanceReduction * 100f:F0} % maintenance");
            if (t.productionTimeReduction > 0) parts.Add($"-{t.productionTimeReduction * 100f:F0} % délais");
            foreach (CoasterData c in GameDatabase.Coasters)
                foreach (TechnologyData req in c.requiredTechnologies)
                    if (req == t) parts.Add($"débloque : {c.coasterName}");
            return string.Join(" · ", parts);
        }

        private static string CategoryName(TechnologyCategory c) => c switch
        {
            TechnologyCategory.Speed     => "Vitesse",
            TechnologyCategory.Track     => "Rails",
            TechnologyCategory.Restraint => "Maintien",
            TechnologyCategory.Launch    => "Lancement",
            TechnologyCategory.Braking   => "Freinage",
            TechnologyCategory.Element   => "Élément",
            TechnologyCategory.Train     => "Train",
            TechnologyCategory.Capacity  => "Capacité",
            TechnologyCategory.Safety    => "Sécurité",
            TechnologyCategory.Marketing => "Marketing",
            _                            => c.ToString()
        };
    }
}
