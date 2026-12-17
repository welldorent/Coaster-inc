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
    public partial class TestGameplayUI : MonoBehaviour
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
        private const float WIDE_SCENE_SHARE = 0.32f;    // le tableau de bord, à droite, passe sur deux colonnes si besoin
        private const float TAB_BAR_HEIGHT = 150f;           // portrait (téléphone) : gros onglets pour le pouce
        private const float TAB_BAR_HEIGHT_LANDSCAPE = 92f;  // paysage (PC, souris) : onglets compacts, plus de place pour le contenu
        private const int TAB_BAR_PADDING = 16;
        private const int TAB_BAR_PADDING_LANDSCAPE = 10;
        private float TabBarHeight => UIFactory.IsLandscape ? TAB_BAR_HEIGHT_LANDSCAPE : TAB_BAR_HEIGHT;
        private RectTransform tabBar;
        private CanvasScaler scaler;
        private Vector2Int lastScreenSize;
        // Boutons compacts (sous-onglets, réglages) : pas de boutons géants
        private const float SUB_TAB_HEIGHT = 60f;
        private const float SMALL_BUTTON_HEIGHT = 60f;
        private const float SMALL_BUTTON_FONT = 24f;
        private const float TOAST_SECONDS = 3f;
        private const float MONTH_BAR_HEIGHT = 6f;
        private const float OPTION_HEIGHT = 70f;          // bouton d'option de l'Atelier (deux lignes)
        private const float STEP_BUTTON_WIDTH = 80f;      // boutons -1 / +1
        private const float LAUNCH_HINT_WIDTH = 290f;     // explication de la vitesse, à gauche des systèmes de lancement
        private const float SLIDER_LABEL_WIDTH = 400f;    // libellé et exigence, à gauche d'un réglage à coulisser
        private const float CHART_HEIGHT = 420f;          // graphique d'un axe (écran Production), au plus
        private const float MIN_CHART_HEIGHT = 170f;      // en dessous, le graphique devient illisible
        private const float CHART_SPACING = 8f;
        private const float PREVIEW_CHART_HEIGHT = 190f;  // aperçu d'un axe (page Planning, trois côte à côte), au plus
        private const float MIN_PREVIEW_CHART_HEIGHT = 120f;
        private const float MIN_ENGRAVING_HEIGHT = 110f;
        private const float COLUMN_GAP = 24f;
        private const float FIT_MARGIN = 6f;              // marge de sécurité quand un élément est réduit pour tenir
        private const float MIN_TREE_HEIGHT = 300f;       // arbre des technologies : hauteur minimale visée             // écart entre deux colonnes (écran large)
        private const float COLUMN_BREAK_PENALTY = 60f;   // coût d'une coupure de colonne ailleurs qu'avant un titre    // gravure de la Gazette réduite au plus à cette hauteur
        private const float CONTENT_SPACING = 20f;        // espacement vertical des écrans (UIFactory.CreateScrollView)
        private const float WORKSHOP_SPACING = 12f;       // Atelier : plus serré
        private RectTransform planningCharts;             // aperçus de la page Planning (hauteur ajustée à l'écran)
        private const float SPEED_BUTTON_WIDTH = 64f;     // boutons x1 / x2 / x3
        private static readonly Color PauseButton = new Color32(0xE7, 0x6F, 0x51, 0xFF);

        private static readonly Color TopButton = new Color32(0x3B, 0x63, 0x70, 0xFF);

        // ===================================================================
        // ÉTAT INTERNE
        // ===================================================================

        private enum Tab { Office, Contracts, Workshop, Research, Staff, Journal }
        private enum WorkshopPage { Engineering, Theming, Automation, Planning, Summary }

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
        private readonly Image[] tabImages = new Image[6];
        private readonly TextMeshProUGUI[] tabLabels = new TextMeshProUGUI[6];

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
        private bool showCompany;
        private bool showOffers;
        private int offerPage;                            // au-delà de 3 offres, un second onglet (aucun défilement)
        private const int OFFERS_PER_PAGE = 3;

        private float lastMoney = float.NaN;

        // Inaugurations à présenter (le résultat du contrat arrive juste après la fin du chantier)
        private readonly Queue<CoasterProject> deliveries = new Queue<CoasterProject>();
        private readonly Dictionary<int, Contract> contractResults = new Dictionary<int, Contract>();
        private bool firstContractTip, firstProjectTip;

        private Tab currentTab = Tab.Office;
        private Tab lastBuiltTab = Tab.Office;
        private RectTransform sceneArea, middle;
        private bool dirty;
        private RectTransform workshopFooter;                // résumé et boutons de la Planification

        private int workshopContractId = -1;
        private CoasterDesign draft;
        private WorkshopPage workshopPage = WorkshopPage.Engineering;
        private enum WorkshopView { Design, Production }
        private WorkshopView workshopView = WorkshopView.Design;   // sous-onglet de l'Atelier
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
            if (Screen.width != lastScreenSize.x || Screen.height != lastScreenSize.y) ApplyScreenProfile();
            if (safeRoot != null && safeRoot.rect.size != lastLayoutSize) MarkDirty();
            if (monthFill != null && GM.IsInitialized) monthFill.anchorMax = new Vector2(GM.MonthFraction, 1f);
        }

        private void LateUpdate()
        {
            // Inauguration à présenter (une à la fois, jamais par-dessus la présentation)
            if (deliveries.Count > 0 && popup == null && intro == null && overlay == null && mainMenu == null)
                ShowInauguration(deliveries.Dequeue());

            if (!dirty || ParamSlider.IsDragging) return;   // ne pas détruire le wagon tenu par le joueur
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
            cs.OnAudienceDiscovered += HandleAudienceDiscovered;
            cs.OnAudienceArrived += HandleAudienceArrived;
            cs.OnContractFailed    += HandleContractFailed;
            cs.OnContractExpired   += HandleContractExpired;
            cs.OnContractsGenerated += HandleContractsGenerated;

            TechnologyManager tm = GameManager.Technologies;
            tm.OnResearchCompleted += HandleResearchCompleted;
            tm.OnRideUnlocked      += HandleRideUnlocked;
            GameManager.Research.OnResearchStarted += HandleResearchStarted;
            GameManager.Research.OnResearchSetback += HandleResearchSetback;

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
            GameManager.Staff.OnResigned += HandleResigned;
            GameManager.Staff.OnTrainingDone += HandleTrainingDone;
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
                cs.OnAudienceDiscovered -= HandleAudienceDiscovered;
                cs.OnAudienceArrived -= HandleAudienceArrived;
                cs.OnContractFailed    -= HandleContractFailed;
                cs.OnContractExpired   -= HandleContractExpired;
                cs.OnContractsGenerated -= HandleContractsGenerated;
            }
            if (GameManager.Technologies != null)
            {
                TechnologyManager tm = GameManager.Technologies;
                tm.OnResearchCompleted -= HandleResearchCompleted;
                tm.OnRideUnlocked      -= HandleRideUnlocked;
            }
            if (GameManager.Research != null)
            {
                GameManager.Research.OnResearchStarted -= HandleResearchStarted;
                GameManager.Research.OnResearchSetback -= HandleResearchSetback;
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
                GameManager.Staff.OnResigned -= HandleResigned;
                GameManager.Staff.OnTrainingDone -= HandleTrainingDone;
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
            bool research = axis == StaffMember.AXIS_RESEARCH;
            string axisName = research ? "Recherche" : ProductionModel.AxisName(ProductionModel.Axes[axis]);
            float value = research ? m.research : m.skills[axis];
            Log($"<color={UIFactory.Hex(UIFactory.Success)}>{m.name} progresse en {axisName.ToLowerInvariant()} : {value:0} points</color>");
            Toast($"{m.name} progresse : {axisName} {value:0} pts", UIFactory.Success);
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
            Log($"Conception lancée : {p.name} ({p.monthsTotal} mois, {UIFactory.Money(p.totalCost)} {payer}).");
            if (!firstProjectTip)
            {
                firstProjectTip = true;
                Toast("Conception lancée ! Affectez des salariés à chaque axe avec + et - pour suivre les pointillés.", UIFactory.Sensation);
            }
        }

        private void HandleProjectReady(CoasterProject p)
        {
            Log($"<color={UIFactory.Hex(UIFactory.Success)}>Conception terminée : {p.name}. Livrez-le quand vous voulez : en attendant, l'équipe peaufine (bugs corrigés, petit gain de qualité).</color>");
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
        private void HandleProjectCancelled(CoasterProject p) => Log($"<color={UIFactory.Hex(UIFactory.Warning)}>Conception arrêtée : {p.name}.</color>");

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
            scaler = canvas.GetComponent<CanvasScaler>();

            RectTransform bg = UIFactory.CreatePanel(canvas.transform, "Background", UIFactory.Background, raycast: true);
            UIFactory.Stretch(bg);

            safeRoot = UIFactory.CreateRect(canvas.transform, "SafeArea");
            UIFactory.Stretch(safeRoot);
            ApplySafeArea();

            BuildTopBar();
            BuildTabBar();
            ApplyScreenProfile();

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
            UIFactory.Stretch(middle, 0, 0, TOP_BAR_HEIGHT, TabBarHeight);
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
                onGlossary: () => GlossaryPanel.Show(canvas.transform, null, inProgress ? Year : 0),
                continueDetail: detail);
        }

        private void BuildTabBar()
        {
            RectTransform bar = tabBar = UIFactory.CreatePanel(safeRoot, "TabBar", UIFactory.Surface);
            bar.anchorMin = Vector2.zero;
            bar.anchorMax = new Vector2(1, 0);
            bar.pivot = new Vector2(0.5f, 0);
            bar.sizeDelta = new Vector2(0, TabBarHeight);
            bar.anchoredPosition = Vector2.zero;
            UIFactory.AddHorizontal(bar.gameObject, 10f, new RectOffset(TAB_BAR_PADDING, TAB_BAR_PADDING, TAB_BAR_PADDING, TAB_BAR_PADDING));

            string[] labels = { "Bureau", "Contrats", "Atelier", "Recherche", "Équipe", "Journal" };
            for (int i = 0; i < labels.Length; i++)
            {
                Tab tab = (Tab)i;
                Button b = UIFactory.CreateButton(bar, labels[i], () => SwitchTab(tab), UIFactory.SurfaceAlt, 118f, fontSize: 26f);
                tabImages[i] = b.GetComponent<Image>();
                tabLabels[i] = b.GetComponentInChildren<TextMeshProUGUI>();
            }
        }

        /// <summary>
        /// Adapte l'interface à l'écran : échelle (portrait téléphone ou paysage PC) et hauteur de la barre d'onglets.
        /// Appelé à la construction et à chaque changement de taille (fenêtre PC redimensionnée, rotation).
        /// </summary>
        private void ApplyScreenProfile()
        {
            lastScreenSize = new Vector2Int(Screen.width, Screen.height);
            if (scaler != null) UIFactory.ApplyScreenProfile(scaler);
            if (tabBar != null)
            {
                float height = TabBarHeight;
                int pad = UIFactory.IsLandscape ? TAB_BAR_PADDING_LANDSCAPE : TAB_BAR_PADDING;
                tabBar.sizeDelta = new Vector2(0f, height);
                tabBar.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(pad, pad, pad, pad);
                for (int i = 0; i < tabBar.childCount; i++)
                    UIFactory.SetHeight((RectTransform)tabBar.GetChild(i), height - 2 * pad);
            }
            MarkDirty();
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
            // Atelier : espacement resserré pour que les pages tiennent sans défilement
            content.GetComponent<VerticalLayoutGroup>().spacing = currentTab == Tab.Workshop ? WORKSHOP_SPACING : CONTENT_SPACING;
            switch (currentTab)
            {
                case Tab.Office:    BuildOfficeTab(); ReflowColumns(1); break;
                case Tab.Contracts: BuildContractsTab(); break;
                case Tab.Workshop:  BuildWorkshopTab();  break;
                case Tab.Research:  BuildResearchTab();  break;
                case Tab.Staff:     BuildStaffTab();     break;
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
                UIFactory.Stretch(middle, 0f, 0f, TOP_BAR_HEIGHT, TabBarHeight);
                return;
            }

            if (r.width > r.height * WIDE_ASPECT)
            {
                float width = Mathf.Round(r.width * WIDE_SCENE_SHARE);
                sceneArea.anchorMin = Vector2.zero;
                sceneArea.anchorMax = new Vector2(0f, 1f);
                sceneArea.pivot = new Vector2(0f, 1f);
                sceneArea.offsetMin = new Vector2(0f, TabBarHeight);
                sceneArea.offsetMax = new Vector2(width, -TOP_BAR_HEIGHT);
                UIFactory.Stretch(middle, width, 0f, TOP_BAR_HEIGHT, TabBarHeight);
            }
            else
            {
                float available = r.height - TOP_BAR_HEIGHT - TabBarHeight;
                float height = Mathf.Round(Mathf.Clamp(available * SCENE_SHARE, SCENE_MIN_HEIGHT, SCENE_MAX_HEIGHT));
                sceneArea.anchorMin = new Vector2(0f, 1f);
                sceneArea.anchorMax = Vector2.one;
                sceneArea.pivot = new Vector2(0.5f, 1f);
                sceneArea.sizeDelta = new Vector2(0f, height);
                sceneArea.anchoredPosition = new Vector2(0f, -TOP_BAR_HEIGHT);
                UIFactory.Stretch(middle, 0f, 0f, TOP_BAR_HEIGHT + height, TabBarHeight);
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
            UIFactory.CreateStatTile(stats, "Conceptions", $"{cm.Projects.Count}/{GameConstants.MAX_CONCURRENT_PROJECTS}", compact: true);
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
                string lockReason = TypeLockReason(c.RideTypeId);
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

            ResearchManager rm = GameManager.Research;
            if (rm.LabProject == null && GameManager.Staff.ResearcherCount > 0)
            {
                any = true;
                ActionRow(UIFactory.Research, "Laboratoire inactif", $"{GameManager.Staff.ResearcherCount} chercheur(s) attendent un sujet", UIFactory.Warning,
                          "Recherche", UIFactory.TabColors[(int)Tab.Research], () => SwitchTab(Tab.Research));
            }
            else if (rm.Projects.Count == 0)
            {
                any = true;
                ActionRow(UIFactory.Research, "Aucune recherche en cours", "Confiez une recherche à un centre externe ou recrutez des chercheurs", UIFactory.TextMuted,
                          "Recherche", UIFactory.TabColors[(int)Tab.Research], () => SwitchTab(Tab.Research));
            }

            // Découverte à portée
            if (rm.GetProjects(ResearchKind.Patent).Count == 0)
            {
                PatentData next = null;
                foreach (PatentData p in GameDatabase.Patents)
                    if (pm.GetStatus(p) == PatentStatus.Available && (next == null || p.historicalYear < next.historicalYear)) next = p;
                if (next != null)
                {
                    any = true;
                    ActionRow(UIFactory.Gold, $"Brevet à prendre : {next.patentName}", $"La concurrence le déposera en {next.historicalYear}", UIFactory.Warning,
                              "Brevets", UIFactory.Gold, () => { researchView = ResearchView.Patents; SwitchTab(Tab.Research); });
                }
            }

            if (!any)
                Muted("Tout est en route ! Touchez « Lecture » en haut à droite pour faire avancer le temps.");

            // --- Chantiers : une carte, une ligne par projet ---
            if (cm.Projects.Count > 0)
            {
                SmallSection("En conception");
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

            // --- Recherches en cours ---
            if (rm.Projects.Count > 0)
            {
                SmallSection("Recherches en cours");
                RectTransform card = CompactCard();
                foreach (ResearchProject r in rm.Projects) ResearchLine(card, r);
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
            content.GetChild(content.childCount - 1).name = UIFactory.SECTION_BREAK;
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
            SubTab(tabs, $"Mes contrats ({cs.ActiveContracts.Count}/{GameConstants.MAX_ACTIVE_CONTRACTS})", !showOffers && !showAudiences, tabColor,
                   () => { showOffers = false; showAudiences = false; MarkDirty(); });
            int offers = cs.AvailableContracts.Count;
            int offerPages = Mathf.Max(1, Mathf.CeilToInt(offers / (float)OFFERS_PER_PAGE));
            offerPage = Mathf.Clamp(offerPage, 0, offerPages - 1);
            for (int i = 0; i < offerPages; i++)
            {
                int page = i, first = i * OFFERS_PER_PAGE + 1, last = Mathf.Min(offers, (i + 1) * OFFERS_PER_PAGE);
                string label = offerPages == 1 ? $"Offres ({offers})" : first == last ? $"Offre {first}" : $"Offres {first} à {last}";
                SubTab(tabs, label, showOffers && !showAudiences && offerPage == i, tabColor,
                       () => { showOffers = true; showAudiences = false; offerPage = page; MarkDirty(); });
            }
            SubTab(tabs, "Clientèles", showAudiences, tabColor, () => { showAudiences = true; MarkDirty(); });
            SubTab(tabs, "Contrat test", false, tabColor, OpenTestContract);   // CONTRAT TEST (à supprimer)
            if (showAudiences) { BuildAudiencesView(); return; }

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
                        UIFactory.CreateText(card, $"Conception terminée · {project.PhaseLabel.ToLowerInvariant()} · {project.defects} bug(s) restant(s)",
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
                        UIFactory.CreateText(card, $"En conception : {project.PhaseLabel}",
                                             22f, UIFactory.Success, bold: true);
                        UIFactory.CreateProgressBar(card, project.Progress, UIFactory.Success, 12f);
                        UIFactory.CreateText(card, PenaltyText(c), 20f, UIFactory.TextMuted);
                        continue;
                    }

                    int id = c.id;
                    string lockReason = TypeLockReason(c.RideTypeId);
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

            for (int i = offerPage * OFFERS_PER_PAGE; i < Mathf.Min(offers, (offerPage + 1) * OFFERS_PER_PAGE); i++)
            {
                Contract c = cs.AvailableContracts[i];
                RectTransform card = ContractCard(c, active: false);

                int id = c.id;
                string lockReason = TypeLockReason(c.RideTypeId) ?? CalculationSystem.ContractBlockReason(c);
                RectTransform row = UIFactory.CreateRow(card, SMALL_BUTTON_HEIGHT, 10f);
                row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
                ActionNote(row, lockReason ?? PenaltyText(c), lockReason != null ? UIFactory.Warning : UIFactory.TextMuted);
                bool canAccept = cs.CanAcceptMore && lockReason == null;
                Button accept = UIFactory.CreateButton(row, !cs.CanAcceptMore ? "Complet" : lockReason != null ? "Non maîtrisé" : "Accepter", () =>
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
            layout.padding = new RectOffset(20, 20, 9, 9);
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
            string validity = active ? "" : $" · offre valable jusqu'en {TimeManager.GetMonthName(c.expiryMonth).ToLowerInvariant()} {c.expiryYear}";
            TextMeshProUGUI info = UIFactory.CreateText(card,
                $"{c.clientName} · <b>{CalculationSystem.GetTypeName(c.RideTypeId)}</b> · clientèle <b>{AudienceSystem.AudienceText(c)}</b>{validity}", 22f, UIFactory.TextMuted);
            info.textWrappingMode = TextWrappingModes.NoWrap;
            info.overflowMode = TextOverflowModes.Ellipsis;

            // Ligne 3 : exigences du client (de zéro à six, D67), puis chiffres clés
            RectTransform stats = UIFactory.CreateStatRow(card, 76f);
            stats.GetComponent<HorizontalLayoutGroup>().spacing = 8f;
            List<(string label, string value)> demands = Demands(c);
            foreach ((string label, string value) in demands) UIFactory.CreateStatTile(stats, $"{label} min.", value, compact: true);
            if (demands.Count == 0) UIFactory.CreateStatTile(stats, "Exigences du client", "Aucune : carte blanche", UIFactory.Primary, compact: true);
            UIFactory.CreateStatTile(stats, "Honoraires à la livraison", UIFactory.Money(c.fee), UIFactory.Success, compact: true);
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
            workshopPage = WorkshopPage.Engineering;
            workshopView = WorkshopView.Design;
            SwitchTab(Tab.Workshop);
        }

        private Contract GetWorkshopContract()
        {
            foreach (Contract c in GameManager.Contracts.ActiveContracts)
                if (c.id == workshopContractId && GameManager.Coasters.GetProjectForContract(c.id) == null)
                    return c;
            return workshopContractId == TEST_CONTRACT_ID ? testContract : null;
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
            planningCharts = null;

            RectTransform modes = UIFactory.CreateRow(content, SUB_TAB_HEIGHT, 8f);
            SubTab(modes, "Planification", workshopView == WorkshopView.Design, tabColor, () => { workshopView = WorkshopView.Design; MarkDirty(); });
            SubTab(modes, $"Conception ({cm.Projects.Count})", workshopView == WorkshopView.Production, tabColor, () => { workshopView = WorkshopView.Production; MarkDirty(); });
            if (workshopView == WorkshopView.Production)
            {
                BuildProductionView();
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

                SmallSection("Vos salariés");
                StaffBoard.Create(content, -1, compact: false);

                var names = new List<string>();
                foreach (CoasterData t in cm.GetUnlockedCoasterTypes()) names.Add(t.coasterName);
                SmallSection($"Types d'attractions maîtrisés ({names.Count})");
                RectTransform types = CompactCard();
                UIFactory.CreateText(types, string.Join(" · ", names), 21f, UIFactory.TextMain);
                return;
            }

            CoasterData type = GameDatabase.GetCoaster(contract.RideTypeId);

            // --- Rappel du contrat ---
            RectTransform info = CompactCard();
            info.GetComponent<Image>().color = UIFactory.SurfaceAlt;
            UIFactory.CreateText(info, contract.title, 26f, UIFactory.TextMain, bold: true);
            string audienceLabel = contract.secondaryAudience == Audience.None ? "Clientèle visée" : "Clientèles visées";
            UIFactory.CreateText(info, $"Temps : <color={UIFactory.Hex(DeadlineColor(contract, UIFactory.TextMain))}><b>{DeadlineText(contract)}</b></color>  ·  " +
                                       $"{audienceLabel} : <b>{AudienceSystem.AudienceText(contract)}</b>", 22f);

            if (contract.isTest) TestContractBar(modes);   // CONTRAT TEST (à supprimer)
            string lockReason = contract.isTest ? null : TypeLockReason(contract.RideTypeId);
            if (type == null || lockReason != null)
            {
                Muted(lockReason ?? "Ce type d'attraction n'existe pas encore dans le jeu.");
                UIFactory.CreateButton(content, "Aller à la recherche", () => { researchView = ResearchView.Rides; SwitchTab(Tab.Research); },
                                       UIFactory.Primary, SMALL_BUTTON_HEIGHT, fontSize: SMALL_BUTTON_FONT);
                return;
            }

            if (draft == null || draft.coasterId != type.id)
                draft = DraftFromRequirements(type, contract);

            CoasterStats stats = cm.Evaluate(draft, contract);

            // --- Sous-onglets ---
            RectTransform tabs = UIFactory.CreateRow(content, SUB_TAB_HEIGHT, 8f);
            string[] pageNames = { "Ingénierie", "Thématisation", "Automatisation", "Planning", "Bilan" };
            for (int i = 0; i < pageNames.Length; i++)
            {
                WorkshopPage page = (WorkshopPage)i;
                SubTab(tabs, pageNames[i], workshopPage == page, UIFactory.TabColors[(int)Tab.Workshop], () => { workshopPage = page; MarkDirty(); });
            }

            RectTransform card = CompactCard();
            switch (workshopPage)
            {
                case WorkshopPage.Engineering: BuildTrackPage(card, type, stats, contract); break;
                case WorkshopPage.Theming:     BuildThemingPage(card, contract, stats);    break;
                case WorkshopPage.Automation:  BuildAutomationPage(card, contract, stats); break;
                case WorkshopPage.Planning: BuildPlanningPage(card, contract);          break;
                default:                    BuildSummaryPage(card, contract, stats);     break;
            }

            // --- Résumé et actions toujours visibles (recalculés pendant le glissement d'un réglage) ---
            workshopFooter = UIFactory.CreateRect(content, "WorkshopFooter");
            UIFactory.AddVertical(workshopFooter.gameObject, WORKSHOP_SPACING, new RectOffset(), fitHeight: false);
            BuildWorkshopFooter(type, contract, stats);
            FitPlanningCharts();
        }

        /// <summary>Bas de la Planification : qualité, délai, coût, difficulté, raison du blocage et boutons</summary>
        private void BuildWorkshopFooter(CoasterData type, Contract contract, CoasterStats stats)
        {
            CoasterManager cm = GameManager.Coasters;
            for (int i = workshopFooter.childCount - 1; i >= 0; i--)
            {
                GameObject child = workshopFooter.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }

            int late = contract.ExpectedMonthsLate(stats.buildMonths);
            bool tooLate = late > GameConstants.CONTRACT_LATE_MAX_MONTHS;
            bool tooExpensive = contract.costCap > 0f && stats.cost > contract.costCap;
            int difficulty = ProductionModel.ComputeDifficulty(draft, stats, contract);

            RectTransform summary = UIFactory.CreateStatRow(workshopFooter, 76f);
            summary.GetComponent<HorizontalLayoutGroup>().spacing = 8f;
            UIFactory.CreateStatTile(summary, "Qualité technique", $"{stats.quality:P0}", QualityColor(stats.quality), compact: true);
            UIFactory.CreateStatTile(summary, late > 0 ? $"Retard {late} mois" : "Délai",
                                     $"{stats.buildMonths} mois", tooLate ? UIFactory.Danger : late > 0 ? UIFactory.Warning : UIFactory.TextMain, compact: true);
            UIFactory.CreateStatTile(summary, "Construction", UIFactory.Money(stats.cost), tooExpensive ? UIFactory.Danger : UIFactory.TextMain, compact: true);
            UIFactory.CreateStatTile(summary, "Difficulté", $"{difficulty}/{GameConstants.MAX_TECH_DIFFICULTY}", DifficultyColor(difficulty), compact: true);

            // Raison du blocage, sur une ligne
            bool canLaunch = !contract.isTest && stats.isValid && stats.meetsRequirements && !tooLate && cm.CanStartNewProject;
            string blocker = contract.isTest && stats.isValid ? "Contrat test : sert à essayer les réglages, la conception ne peut pas être lancée."
                           : !stats.isValid ? stats.errors[0]
                           : tooExpensive ? $"Trop cher : le client plafonne la construction à {UIFactory.Money(contract.costCap)}."
                           : !stats.meetsRequirements ? "Le plan ne respecte pas les exigences du client (voir Bilan)."
                           : tooLate ? "Livraison à plus d'un an de retard : le client résilierait."
                           : !cm.CanStartNewProject ? $"Atelier complet : {GameConstants.MAX_CONCURRENT_PROJECTS} conceptions au maximum en même temps."
                           : late > 0 ? $"Livraison en retard de {late} mois : {ContractSystem.LatePenaltyRate(late):P0} des honoraires retenus."
                           : "Plan conforme : prêt à lancer.";
            TextMeshProUGUI status = UIFactory.CreateText(workshopFooter, blocker, 22f, canLaunch ? (late > 0 ? UIFactory.Warning : UIFactory.Success) : UIFactory.Danger);
            status.textWrappingMode = TextWrappingModes.NoWrap;
            status.overflowMode = TextOverflowModes.Ellipsis;

            // --- Actions ---
            RectTransform actions = UIFactory.CreateRow(workshopFooter, SMALL_BUTTON_HEIGHT, 10f);
            UIFactory.CreateButton(actions, "Revenir aux exigences", () =>
            {
                draft = DraftFromRequirements(type, contract);
                MarkDirty();
            }, UIFactory.SurfaceAlt, SMALL_BUTTON_HEIGHT, fontSize: SMALL_BUTTON_FONT);
            UIFactory.CreateButton(actions, "Lancer la conception", () => LaunchProject(contract), UIFactory.Success, SMALL_BUTTON_HEIGHT, canLaunch, SMALL_BUTTON_FONT);
        }

        /// <summary>Page Planning : réduit les aperçus de courbes pour que la page tienne sans défilement</summary>
        private void FitPlanningCharts()
        {
            if (planningCharts == null || middle == null || middle.rect.height < 100f) return;
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            float overflow = LayoutUtility.GetPreferredHeight(content) - middle.rect.height;
            if (overflow <= 0f) return;
            float height = Mathf.Max(MIN_PREVIEW_CHART_HEIGHT, PREVIEW_CHART_HEIGHT - overflow);
            UIFactory.SetHeight(planningCharts, height);
            foreach (AxisChart chart in planningCharts.GetComponentsInChildren<AxisChart>()) chart.Resize(height);
        }

        /// <summary>
        /// Écran large (PC) : si la page dépasse de l'écran, répartit ses éléments (après les keep premiers, laissés
        /// en pleine largeur) sur deux colonnes de hauteurs voisines, en coupant de préférence avant un titre de section.
        /// Exploite la largeur au lieu de faire défiler.
        /// </summary>
        private void ReflowColumns(int keep)
        {
            if (!UIFactory.IsLandscape || middle == null || middle.rect.height < 100f) return;
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            if (LayoutUtility.GetPreferredHeight(content) <= middle.rect.height) return;

            float spacing = content.GetComponent<VerticalLayoutGroup>().spacing;
            var items = new List<RectTransform>();
            for (int i = keep; i < content.childCount; i++)
            {
                var rt = (RectTransform)content.GetChild(i);
                if (rt.gameObject.activeSelf) items.Add(rt);
            }
            if (items.Count < 2) return;

            float total = 0f;
            var heights = new float[items.Count];
            for (int i = 0; i < items.Count; i++) { heights[i] = LayoutUtility.GetPreferredHeight(items[i]); total += heights[i] + spacing; }
            int best = -1;
            float bestCost = float.MaxValue, left = 0f;
            for (int b = 1; b < items.Count; b++)
            {
                left += heights[b - 1] + spacing;
                float cost = Mathf.Max(left, total - left);
                if (items[b].name != UIFactory.SECTION_BREAK) cost += COLUMN_BREAK_PENALTY;
                if (items[b - 1].name == UIFactory.SECTION_BREAK) cost += COLUMN_BREAK_PENALTY * 4f;   // espaceur orphelin
                if (cost < bestCost) { bestCost = cost; best = b; }
            }

            RectTransform row = UIFactory.CreateRect(content, "Columns");
            HorizontalLayoutGroup h = UIFactory.AddHorizontal(row.gameObject, COLUMN_GAP);
            h.childForceExpandHeight = false;
            h.childAlignment = TextAnchor.UpperLeft;
            RectTransform colA = UIFactory.CreateRect(row, "ColumnA"), colB = UIFactory.CreateRect(row, "ColumnB");
            foreach (RectTransform col in new[] { colA, colB })
            {
                UIFactory.AddVertical(col.gameObject, spacing, new RectOffset(), fitHeight: false);
                var le = col.gameObject.AddComponent<LayoutElement>();
                le.flexibleWidth = 1f;
                le.preferredWidth = 100f;
            }
            for (int i = 0; i < items.Count; i++) items[i].SetParent(i < best ? colA : colB, false);
            row.SetSiblingIndex(keep);
        }

        /// <summary>
        /// Gazette : si la page dépasse de l'écran (petit téléphone, fenêtre PC basse), réduit la gravure de la Une,
        /// seul élément dont la hauteur n'est pas indispensable, pour éviter tout défilement
        /// </summary>
        private void FitEngravings()
        {
            if (middle == null || middle.rect.height < 100f) return;
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            float overflow = LayoutUtility.GetPreferredHeight(content) - middle.rect.height;
            if (overflow <= 0f) return;
            overflow += FIT_MARGIN;
            foreach (Engraving e in content.GetComponentsInChildren<Engraving>())
            {
                var rt = (RectTransform)e.transform;
                float h = LayoutUtility.GetPreferredHeight(rt);
                float shrunk = Mathf.Max(MIN_ENGRAVING_HEIGHT, h - overflow);
                UIFactory.SetHeight(rt, shrunk);
                overflow -= h - shrunk;
                if (overflow <= 0f) break;
            }
        }

        /// <summary>Page Ingénierie : tracé (une ligne compacte par réglage chiffré) puis éléments</summary>
        private void BuildTrackPage(RectTransform card, CoasterData type, CoasterStats stats, Contract contract)
        {
            UIFactory.CreateText(card, $"Ingénierie : {type.coasterName} <size=20><color={UIFactory.Hex(UIFactory.TextMuted)}>({CoasterData.FamilyName(type.family)})</color></size>",
                                 26f, UIFactory.TextMain, bold: true);
            // Écran large : réglages à gauche, éléments à droite, pour tenir sans défilement avec toutes les recherches
            RectTransform left = card, right = card;
            if (UIFactory.IsLandscape && AvailableElements(type, contract).Count > 0)
            {
                RectTransform columns = UIFactory.CreateRect(card, "Columns");
                HorizontalLayoutGroup h = UIFactory.AddHorizontal(columns.gameObject, COLUMN_GAP);
                h.childForceExpandHeight = false;
                h.childAlignment = TextAnchor.UpperLeft;
                left = TrackColumn(columns, 1.5f);
                right = TrackColumn(columns, 1f);
            }
            float range = stats.maxLength - stats.minLength;
            float lengthStep = range >= 1000f ? 25f : range >= 200f ? 10f : 1f;
            ContractRequirements req = contract.requirements;
            System.Action live = () => BuildWorkshopFooter(type, contract, GameManager.Coasters.Evaluate(draft, contract));
            SliderRow(left, type.sizeLabel, type.SizeUnit, draft.trackLength, stats.minLength, stats.maxLength, lengthStep, req.minTrackLength,
                      v => { draft.trackLength = v; live(); });
            ParamSlider speed = null;
            System.Action<float> showSpeed = null;
            TextMeshProUGUI speedHint = null;
            // La hauteur limite la vitesse (D64) : le wagon de la vitesse est repoussé pendant qu'on baisse la hauteur
            System.Action limitSpeed = () =>
            {
                CoasterStats s = GameManager.Coasters.Evaluate(draft, contract);
                draft.maxSpeed = speed.SetLimit(Mathf.Max(CalculationSystem.MinSpeed(type), s.reachableSpeed));
                showSpeed(draft.maxSpeed);
                if (speedHint != null) speedHint.text = SpeedHint(s, draft.height);
            };
            if (type.HasHeight)
                SliderRow(left, "Hauteur", "m", draft.height, stats.minHeight, stats.maxHeight, 1f, req.minHeight,
                          v => { draft.height = v; limitSpeed(); live(); });
            float minSpeed = CalculationSystem.MinSpeed(type);
            speed = SliderRow(left, "Vitesse max.", "km/h", draft.maxSpeed, minSpeed, Mathf.Max(minSpeed, stats.speedCap), 1f, req.minSpeed,
                              v => { draft.maxSpeed = v; live(); }, out showSpeed);
            if (type.HasHeight)
            {
                speedHint = LaunchRow(left, type, contract);
                limitSpeed();
            }
            if (type.maxInversions > 0)
                ParamRow(left, "Inversions" + RequirementTag(req.minInversions > 0 ? $"{req.minInversions} min." : "aucune"), $"{draft.inversions}", new[] { -1f, 1f },
                         d => draft.inversions = Mathf.Clamp(draft.inversions + (int)d, 0, stats.inversionCap));
            BuildElementsPage(right, type, contract);
            AudienceHint(card, contract, stats, ProductionAxis.Engineering);
        }

        private static string SpeedHint(CoasterStats s, float height)
        {
            if (s.launchSpeed > 0f && s.launchSpeed >= CalculationSystem.GravitySpeed(height))
                return $"Lancé : <b>{s.reachableSpeed:F0} km/h</b> au plus, quelle que soit la hauteur.";
            return $"{height:F0} m de haut : <b>{s.reachableSpeed:F0} km/h</b> au plus" + (s.reachableSpeed < s.speedCap ? ". Plus haut ou lancé, il irait plus vite." : ".");
        }

        /// <summary>
        /// Choix du système de lancement (D64) : lift classique, ou une technologie de lancement maîtrisée, avec son prix.
        /// Retourne le texte qui explique la vitesse permise (à remplir par SpeedHint).
        /// </summary>
        private TextMeshProUGUI LaunchRow(Transform parent, CoasterData type, Contract contract)
        {
            List<TechnologyData> systems = CalculationSystem.LaunchSystems(type, t => contract.isTest || GameManager.Technologies.IsUnlocked(t.id));
            if (systems.Count == 0) return UIFactory.CreateText(parent, "", 19f, UIFactory.TextMuted);
            if (type.HasBuiltInLaunch)
            {
                UIFactory.CreateText(parent, $"Lancement : <b>{systems[0].technologyName}</b> (compris dans ce type)", 22f, UIFactory.TextMain);
                return UIFactory.CreateText(parent, "", 19f, UIFactory.TextMuted);
            }
            RectTransform row = UIFactory.CreateRow(parent, SMALL_BUTTON_HEIGHT, 8f);
            row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            TextMeshProUGUI hint = UIFactory.CreateText(row, "", 18f, UIFactory.TextMuted, TextAlignmentOptions.MidlineLeft);
            hint.enableAutoSizing = true;
            hint.fontSizeMin = 13f;
            hint.fontSizeMax = 18f;
            UIFactory.SetWidth(hint.rectTransform, LAUNCH_HINT_WIDTH);
            LaunchButton(row, "", "Lift classique", "compris", contract);
            foreach (TechnologyData t in systems)
                LaunchButton(row, t.id, t.technologyName, $"{t.launchSpeed:F0} km/h, +{UIFactory.Money(t.implementationCost * CalculationSystem.Inflation(Year))}", contract);
            return hint;
        }

        private void LaunchButton(Transform row, string id, string name, string detail, Contract contract)
        {
            bool on = (draft.launchTechId ?? "") == id;
            Button b = UIFactory.CreateButton(row, $"{name}\n<size=17>{detail}</size>", () =>
            {
                draft.launchTechId = id;
                ClampDraft(contract);
                MarkDirty();
            }, on ? UIFactory.Success : UIFactory.SurfaceAlt, SMALL_BUTTON_HEIGHT, fontSize: 20f);
            TextMeshProUGUI text = b.GetComponentInChildren<TextMeshProUGUI>();
            text.enableAutoSizing = true;
            text.fontSizeMin = 14f;
            text.fontSizeMax = 20f;
            UIFactory.SetWidth((RectTransform)b.transform, 0f, 1f);
        }

        private static RectTransform TrackColumn(Transform parent, float share)
        {
            RectTransform col = UIFactory.CreateRect(parent, "Column");
            UIFactory.AddVertical(col.gameObject, 6f, new RectOffset(), fitHeight: false);
            UIFactory.SetWidth(col, 0f, share);
            return col;
        }

        /// <summary>Éléments à cocher pour ce type (la thématisation se règle par les décors)</summary>
        private static List<TechnologyData> AvailableElements(CoasterData type, Contract contract)
        {
            var options = new List<TechnologyData>();
            foreach (TechnologyData t in GameDatabase.Technologies)
                if (t.isOptional && t.id != CalculationSystem.THEMING_TECH && (contract.isTest || GameManager.Technologies.IsUnlocked(t.id)) && t.IsCompatibleWith(type.coasterType))
                    options.Add(t);
            return options;
        }

        /// <summary>Page Éléments : options de conception sur deux colonnes de boutons compacts</summary>
        private void BuildElementsPage(RectTransform card, CoasterData type, Contract contract)
        {
            List<TechnologyData> options = AvailableElements(type, contract);

            if (options.Count == 0)
            {
                UIFactory.CreateText(card, "Éléments : aucun disponible pour ce type (recherchez airtime, looping...).", 20f, UIFactory.TextMuted);
                return;
            }

            const int columns = 2;
            RectTransform row = null;
            for (int i = 0; i < options.Count; i++)
            {
                if (i % columns == 0) row = UIFactory.CreateRow(card, OPTION_HEIGHT, 8f);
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
            for (int i = options.Count % columns; i > 0 && i < columns; i++) UIFactory.SetWidth(UIFactory.CreateRect(row, "Empty"), 0f, 1f);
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
                $"({ProductionModel.DifficultyName(plan.difficulty)})</color> · <b>{plan.months} mois</b> théoriques " +
                $"<size=80%><color={UIFactory.Hex(UIFactory.TextMuted)}>· charge requise en pointillés (1 = 100 points) · " +
                $"{cm.FreeStaff} libre(s) sur {cm.TotalStaff}</color></size>", 22f, UIFactory.TextMain);
            // Les trois axes côte à côte, puis l'équipe : la page tient sans défilement
            RectTransform charts = UIFactory.CreateRow(card, PREVIEW_CHART_HEIGHT, 10f);
            planningCharts = charts;
            charts.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperLeft;
            foreach (ProductionAxis axis in ProductionModel.Axes)
                AxisChart.CreatePreview(charts, plan, axis, PREVIEW_CHART_HEIGHT);
            StaffBoard.Create(card, -1, compact: true);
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
                Muted("Aucune conception en cours. Planifiez une attraction (sous-onglet Planification) puis lancez sa conception.");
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

            // Barre de résumé (qualité en étoiles, avancement, bugs, Livrer), puis le titre du projet
            int projectId = p.id;
            ProductionSummary.Create(content, p, () => Deliver(projectId));
            TextMeshProUGUI title = UIFactory.CreateText(content, $"<b>{p.name}</b>", 24f, UIFactory.TextMain);
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.overflowMode = TextOverflowModes.Ellipsis;

            // Hauteur restante : tout doit tenir sans défilement (graphiques et plan s'adaptent)
            const float LEGEND_HEIGHT = 30f;
            float spacing = content.GetComponent<VerticalLayoutGroup>().spacing;
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            float used = LayoutUtility.GetPreferredHeight(content);
            float area = (middle != null && middle.rect.height > 100f ? middle.rect.height : 1600f) - used - 2f * spacing - LEGEND_HEIGHT;
            area = Mathf.Max(3f * MIN_CHART_HEIGHT + 2f * CHART_SPACING, area);
            float chartHeight = Mathf.Min(CHART_HEIGHT, (area - 2f * CHART_SPACING) / 3f);
            float columnHeight = 3f * chartHeight + 2f * CHART_SPACING;

            RectTransform row = UIFactory.CreateRow(content, columnHeight, 12f);
            row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperLeft;

            RectTransform left = UIFactory.CreateRect(row, "Charts");
            UIFactory.AddVertical(left.gameObject, CHART_SPACING, new RectOffset(), fitHeight: false);
            UIFactory.SetWidth(left, 0f, 1.3f);
            foreach (ProductionAxis axis in ProductionModel.Axes)
                AxisChart.Create(left, p, axis, chartHeight);

            // À droite : tableau des salariés (on y attrape les pastilles) au-dessus du plan de l'attraction
            RectTransform right = UIFactory.CreateRect(row, "Plan");
            UIFactory.AddVertical(right.gameObject, CHART_SPACING, new RectOffset(), fitHeight: false);
            UIFactory.SetWidth(right, 0f, 1f);
            StaffBoard board = StaffBoard.Create(right, p.id, compact: true);
            float boardHeight = board.Height;
            BlueprintView.Create(right, p, Mathf.Max(100f, columnHeight - boardHeight - CHART_SPACING - BlueprintView.EXTRA_HEIGHT));

            // Légende des graphiques (une ligne)
            string Dot(Color c, string label) => $"<color={UIFactory.Hex(c)}><b>|||</b></color> {label}";
            TextMeshProUGUI legend = UIFactory.CreateText(content,
                $"<color=#7A7F91>- - -</color> objectif  {Dot(AxisChart.GoodColor, "adapté")}  {Dot(AxisChart.OverColor, "trop de compétences")}  " +
                $"{Dot(AxisChart.UnderColor, "pas assez")}  {Dot(UIFactory.Gold, "peaufinage")}  · glissez une pastille sur un axe, touchez-la pour la retirer",
                18f, UIFactory.TextMuted);
            legend.textWrappingMode = TextWrappingModes.NoWrap;
            legend.overflowMode = TextOverflowModes.Ellipsis;
            UIFactory.SetHeight(legend.rectTransform, LEGEND_HEIGHT);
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
            sb.AppendLine($"Plaisir {stats.pleasure:F0}/100 · Innovation {stats.innovation:F0}/100 · Qualité technique {stats.quality:P0}");
            sb.Append($"Durée du tour {stats.durationSeconds:F0} s · {stats.hourlyCapacity} pers./h");
            UIFactory.CreateText(card, sb.ToString(), 22f);

            foreach (string e in stats.errors)
                UIFactory.CreateText(card, e, 22f, UIFactory.Danger);
            foreach (string w in stats.warnings)
                UIFactory.CreateText(card, w, 22f, w.StartsWith("Synergie") ? UIFactory.Success : UIFactory.Warning);
            UIFactory.CreateText(card, "La qualité finale dépendra surtout de l'accueil de la clientèle cible (ses attentes ne sont pas affichées), puis du suivi du planning et des bugs restants.", 20f, UIFactory.TextMuted);
        }

        private static Color QualityColor(float q) =>
            q >= GameConstants.QUALITY_BONUS_THRESHOLD ? UIFactory.Success : q >= 0.5f ? UIFactory.TextMain : UIFactory.Warning;

        private static Color DifficultyColor(int difficulty) =>
            difficulty <= 2 ? UIFactory.Success : difficulty <= 3 ? UIFactory.TextMain : difficulty <= 4 ? UIFactory.Warning : UIFactory.Danger;

        private const float DRAFT_FREE_SHARE = 0.3f;   // réglage laissé libre par le client : 30 % de la plage au départ

        private CoasterDesign DraftFromRequirements(CoasterData type, Contract contract)
        {
            // Point de départ : les exigences du client ; ce qu'il laisse libre démarre à une valeur moyenne
            ContractRequirements req = contract.requirements;
            CoasterStats limits = GameManager.Coasters.Evaluate(new CoasterDesign { coasterId = type.id }, contract);
            float minSpeed = CalculationSystem.MinSpeed(type);
            draft = new CoasterDesign
            {
                coasterId = type.id,                                   // ramené dans les limites par ClampDraft
                trackLength = req.minTrackLength > 0f ? req.minTrackLength : Mathf.Round(Mathf.Lerp(limits.minLength, limits.maxLength, DRAFT_FREE_SHARE)),
                maxSpeed = req.minSpeed > 0f ? req.minSpeed : Mathf.Round(Mathf.Lerp(minSpeed, Mathf.Max(minSpeed, limits.speedCap), DRAFT_FREE_SHARE)),
                height = req.minHeight > 0f ? req.minHeight : Mathf.Round(Mathf.Lerp(limits.minHeight, limits.maxHeight, DRAFT_FREE_SHARE)),
                inversions = req.minInversions,
                decorLevel = Mathf.Max(1, req.minDecorLevel),
                automationLevel = Mathf.Max(1, req.minAutomationLevel)
            };
            // Assez haut pour tenir la vitesse exigée sans lancement (D64)
            if (type.HasHeight && !type.HasBuiltInLaunch)
                draft.height = Mathf.Max(draft.height, Mathf.Ceil(CalculationSystem.HeightForSpeed(draft.maxSpeed)));

            // Cocher automatiquement le minimum d'éléments nécessaires aux inversions exigées (coasters)
            if (draft.inversions > 0 && type.IsCoaster)
            {
                int capacity = 0;
                foreach (TechnologyData t in GameDatabase.Technologies)
                {
                    if (capacity >= draft.inversions) break;
                    if (t.isOptional && t.inversionsBonus > 0 && (contract.isTest || GameManager.Technologies.IsUnlocked(t.id)) && t.IsCompatibleWith(type.coasterType))
                    {
                        draft.optionTechIds.Add(t.id);
                        capacity += t.inversionsBonus;
                    }
                }
            }
            ClampDraft(contract);
            return draft;
        }

        /// <summary>Ramène le plan dans les limites après un changement d'options</summary>
        private void ClampDraft(Contract contract)
        {
            CoasterStats stats = GameManager.Coasters.Evaluate(draft, contract);
            CoasterData type = GameDatabase.GetCoaster(draft.coasterId);
            float minSpeed = type != null ? CalculationSystem.MinSpeed(type) : 20f;
            draft.trackLength = Mathf.Clamp(draft.trackLength, stats.minLength, stats.maxLength);
            draft.height = Mathf.Clamp(draft.height, stats.minHeight, stats.maxHeight);
            stats = GameManager.Coasters.Evaluate(draft, contract);      // la vitesse permise dépend de la hauteur (D64)
            draft.maxSpeed = Mathf.Clamp(draft.maxSpeed, minSpeed, Mathf.Max(minSpeed, stats.reachableSpeed));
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
                Log($"<color={UIFactory.Hex(UIFactory.Danger)}>Conception impossible : {reason}</color>");
            }
        }

        private static string RequirementTag(string requirement) =>
            $" <size=20><color={UIFactory.Hex(UIFactory.TextMuted)}>(exigence : {requirement})</color></size>";

        /// <summary>
        /// Réglage à coulisser : « libellé (exigence)   valeur   [-] wagon sur son rail [+] ».
        /// Les boutons - / + avancent d'un cran, pour les réglages précis.
        /// </summary>
        private ParamSlider SliderRow(Transform parent, string label, string unit, float value, float min, float max, float step, float required,
                                      System.Action<float> apply) =>
            SliderRow(parent, label, unit, value, min, max, step, required, apply, out _);

        /// <param name="showValue">met à jour la valeur affichée sans déplacer le wagon</param>
        private ParamSlider SliderRow(Transform parent, string label, string unit, float value, float min, float max, float step, float required,
                                      System.Action<float> apply, out System.Action<float> showValue)
        {
            RectTransform row = UIFactory.CreateRow(parent, SMALL_BUTTON_HEIGHT, 8f);
            row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;

            TextMeshProUGUI l = UIFactory.CreateText(row, label + RequirementTag(required > 0f ? $"{required:0.#} {unit} min." : "aucune"), 24f, UIFactory.TextMain, TextAlignmentOptions.MidlineLeft);
            l.textWrappingMode = TextWrappingModes.NoWrap;
            l.overflowMode = TextOverflowModes.Ellipsis;
            UIFactory.SetWidth(l.rectTransform, SLIDER_LABEL_WIDTH);
            TextMeshProUGUI v = UIFactory.CreateText(row, "", 26f, UIFactory.TextMain, TextAlignmentOptions.MidlineRight, true);
            v.textWrappingMode = TextWrappingModes.NoWrap;
            UIFactory.SetWidth(v.rectTransform, 130f);
            System.Action<float> show = x =>
            {
                v.text = $"{x:0.#} {unit}";
                v.color = x >= required - 0.01f ? UIFactory.Success : UIFactory.Warning;
            };
            show(value);
            showValue = show;

            ParamSlider slider = null;
            System.Action<int> nudge = dir => { apply(slider.Snap(slider.Value + dir * step)); MarkDirty(); };
            Button minus = UIFactory.CreateButton(row, "-", () => nudge(-1), UIFactory.SurfaceAlt, SMALL_BUTTON_HEIGHT, value > min, SMALL_BUTTON_FONT);
            UIFactory.SetWidth((RectTransform)minus.transform, SMALL_BUTTON_HEIGHT);
            slider = ParamSlider.Create(row, value, min, max, step, required, UIFactory.TabColors[(int)Tab.Workshop],
                                        x => { show(x); apply(x); }, MarkDirty);
            UIFactory.SetWidth((RectTransform)slider.transform, 200f, 1f);
            Button plus = UIFactory.CreateButton(row, "+", () => nudge(1), UIFactory.SurfaceAlt, SMALL_BUTTON_HEIGHT, value < max, SMALL_BUTTON_FONT);
            UIFactory.SetWidth((RectTransform)plus.transform, SMALL_BUTTON_HEIGHT);
            return slider;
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

        private string PatentStatusText(PatentData p, PatentStatus s)
        {
            PatentManager pm = GameManager.Patents;
            OwnedPatent o = pm.GetOwned(p.id);
            switch (s)
            {
                case PatentStatus.Available:    return $"la concurrence le déposera en {p.historicalYear}";
                case PatentStatus.Funding:      return "découverte en cours";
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
                UIFactory.CreateButton(row, can ? $"Rechercher · {tm.GetResearchMonths(t)} mois (équipe de référence)" : reason, () =>
                {
                    HideTechSheet();
                    ShowTeamPicker(ResearchKind.Technology, id);
                }, UIFactory.Research, 96f, can, 28f);
            }
            else if (missingPatent)
                UIFactory.CreateButton(row, "Voir les brevets", () => { HideTechSheet(); researchView = ResearchView.Patents; MarkDirty(); }, UIFactory.Gold, 96f, fontSize: 28f);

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

            if (showCompany) { BuildCompanyView(); ReflowColumns(1); }
            else
            {
                GazettePage.Build(content, GM.CompanyName);
                FitEngravings();
            }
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
        private static void SubTab(Transform row, string label, bool selected, Color color, System.Action action) =>
            SubTabButton(row, label, selected, color, action);

        private static Button SubTabButton(Transform row, string label, bool selected, Color color, System.Action action) =>
            UIFactory.CreateButton(row, label, action, selected ? color : UIFactory.SurfaceAlt, SUB_TAB_HEIGHT, fontSize: SMALL_BUTTON_FONT);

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
            if (p.audienceFit >= 0f)
                UIFactory.CreateCounter(counters, UIFactory.Accent, $"Accueil de la clientèle {p.audienceFit * 100f:F0} %", out _);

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
            t.anchoredPosition = new Vector2(0f, TabBarHeight + 20f);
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
            content.GetChild(content.childCount - 1).name = UIFactory.SECTION_BREAK;
            UIFactory.CreateText(content, title, UIFactory.FONT_TITLE - 6f, UIFactory.Accent, bold: true);
        }

        private void Muted(string text, Transform parent = null)
        {
            UIFactory.CreateText(parent != null ? parent : content, text, UIFactory.FONT_SMALL, UIFactory.TextMuted);
        }

        private static string RequirementsText(Contract c)
        {
            var parts = new List<string> { CalculationSystem.GetTypeName(c.RideTypeId) };
            foreach ((string label, string value) in Demands(c)) parts.Add($"{label.ToLowerInvariant()} {value} min.");
            if (parts.Count == 1) parts.Add("aucune exigence");
            return string.Join(" · ", parts);
        }

        /// <summary>Ce que le client impose (libellé, valeur) ; liste vide = carte blanche (D67)</summary>
        private static List<(string label, string value)> Demands(Contract c)
        {
            ContractRequirements r = c.requirements;
            CoasterData type = GameDatabase.GetCoaster(c.RideTypeId);
            var list = new List<(string, string)>();
            if (r.minSpeed > 0f) list.Add(("Vitesse", $"{r.minSpeed:F0} km/h"));
            if (r.minTrackLength > 0f) list.Add((type != null ? type.sizeLabel : "Longueur", $"{r.minTrackLength:F0} {(type != null ? type.SizeUnit : "m")}"));
            if (r.minHeight > 0f) list.Add(("Hauteur", $"{r.minHeight:F0} m"));
            if (r.minInversions > 0) list.Add(("Inversions", $"{r.minInversions}"));
            if (r.minDecorLevel > 0) list.Add(("Décors", AudienceSystem.DecorLevelName(r.minDecorLevel)));
            if (r.minAutomationLevel > 0) list.Add(("Automatisation", AudienceSystem.AutomationLevelName(r.minAutomationLevel)));
            return list;
        }

        /// <summary>Message si le joueur ne sait pas encore concevoir ce type (null sinon)</summary>
        private static string TypeLockReason(string rideId)
        {
            CoasterData data = GameDatabase.GetCoaster(rideId);
            if (data == null) return "Type d'attraction inconnu.";
            if (GameManager.Technologies.IsRideUnlocked(rideId)) return null;
            if (GameManager.Research.IsInResearch(ResearchKind.Ride, rideId)) return "Type en cours de recherche.";
            return GameManager.Technologies.CanResearchRide(data, out string reason)
                ? "Type non maîtrisé : lancez sa recherche (Recherche > Attractions)."
                : $"Type non maîtrisé. {reason}";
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
            if (t.IsLaunch) parts.Add($"lance le train à {t.launchSpeed:F0} km/h, quelle que soit la hauteur");
            if (t.speedBonus > 0) parts.Add($"+{t.speedBonus:F0} km/h");
            if (t.heightShare > 0) parts.Add("hauteur maximale accrue");
            if (t.lengthShare > 0) parts.Add("longueur maximale accrue");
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

        public static string CategoryName(TechnologyCategory c) => c switch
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
            TechnologyCategory.Marketing => "Décors",
            TechnologyCategory.Structure => "Structure",
            TechnologyCategory.Water     => "Eau",
            TechnologyCategory.Show      => "Spectacle",
            TechnologyCategory.Control   => "Mécanismes",
            _                            => c.ToString()
        };
    }
}
