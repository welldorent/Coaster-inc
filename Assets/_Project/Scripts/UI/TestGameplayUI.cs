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
        [Tooltip("Démarrer automatiquement une partie au lancement de la scène")]
        [SerializeField] private bool autoStartGame = true;

        [Tooltip("Difficulté de la partie lancée automatiquement")]
        [SerializeField] private GameDifficulty difficulty = GameDifficulty.Normal;

        private const int MAX_LOG_LINES = 60;
        private const float TOP_BAR_HEIGHT = 330f;
        private const float TAB_BAR_HEIGHT = 150f;

        // ===================================================================
        // ÉTAT INTERNE
        // ===================================================================

        private enum Tab { Contracts, Workshop, Research, Journal }

        private Canvas canvas;
        private RectTransform safeRoot;
        private Rect lastSafeArea;

        private TextMeshProUGUI txtDate, txtMoney, txtReputation, txtStatus;
        private Image pauseImage;
        private TextMeshProUGUI pauseLabel;
        private readonly Image[] speedImages = new Image[3];
        private readonly Image[] tabImages = new Image[4];

        private RectTransform content;
        private ScrollRect scroll;
        private RectTransform overlay;

        private Tab currentTab = Tab.Contracts;
        private Tab lastBuiltTab = Tab.Contracts;
        private bool dirty;

        private int workshopContractId = -1;
        private CoasterDesign draft;

        private readonly List<string> logLines = new List<string>();

        private static readonly float[] SPEEDS = { 1f, 2f, 3f };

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

            if (autoStartGame)
                GM.StartNewGame(difficulty);

            MarkDirty();
        }

        private void OnDestroy() => Unsubscribe();

        private void Update()
        {
            if (Screen.safeArea != lastSafeArea) ApplySafeArea();
        }

        private void LateUpdate()
        {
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
            tm.OnPatentGranted     += HandlePatent;

            CoasterManager cm = GameManager.Coasters;
            cm.OnProjectStarted   += HandleProjectStarted;
            cm.OnProjectCompleted += HandleProjectCompleted;
            cm.OnProjectCancelled += HandleProjectCancelled;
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
                tm.OnPatentGranted     -= HandlePatent;
            }
            if (GameManager.Coasters != null)
            {
                CoasterManager cm = GameManager.Coasters;
                cm.OnProjectStarted   -= HandleProjectStarted;
                cm.OnProjectCompleted -= HandleProjectCompleted;
                cm.OnProjectCancelled -= HandleProjectCancelled;
            }
        }

        // ===================================================================
        // CALLBACKS
        // ===================================================================

        private void HandleMonth(int year, int month) => MarkDirty();
        private void HandleMoney(float money) => MarkDirty();
        private void HandleSpeedChanged(float speed, bool paused) => MarkDirty();
        private void HandleYear(int year) => Log($"<b>Nouvelle année : {year}</b>");
        private void HandleLevel(ReputationLevel level) => Log($"<color={UIFactory.Hex(UIFactory.Accent)}>Nouveau niveau de réputation : {ReputationManager.GetLevelName(level)} !</color>");

        private void HandleNewGame()
        {
            logLines.Clear();
            workshopContractId = -1;
            draft = null;
            HideOverlay();
            currentTab = Tab.Contracts;
            Log($"Votre société ouvre ses portes en {GameManager.Time.FormattedDate}. Acceptez un premier contrat !");
        }

        private void HandleContractsGenerated(List<Contract> list) => MarkDirty();
        private void HandleContractAccepted(Contract c) => Log($"Contrat accepté : {c.title} ({c.clientName}), avance de {UIFactory.Money(c.advancePayment)}.");
        private void HandleContractExpired(Contract c) => MarkDirty();

        private void HandleContractCompleted(Contract c)
        {
            Log($"<color={UIFactory.Hex(UIFactory.Success)}>Contrat réussi : {c.title} ! Solde versé : {UIFactory.Money(c.finalPayment)} (qualité {c.deliveredQuality:P0}).</color>");
        }

        private void HandleContractFailed(Contract c)
        {
            Log($"<color={UIFactory.Hex(UIFactory.Danger)}>Contrat échoué : {c.title} ({c.failureReason}).</color>");
        }

        private void HandleResearchStarted(TechnologyData t) => Log($"Recherche lancée : {t.technologyName}.");
        private void HandleResearchCompleted(TechnologyData t) => Log($"<color={UIFactory.Hex(UIFactory.Success)}>Recherche terminée : {t.technologyName} !</color>");
        private void HandlePatent(TechnologyData t) => Log($"<color={UIFactory.Hex(UIFactory.Accent)}>Brevet obtenu : {t.technologyName}, avant l'histoire réelle ({t.historicalFirstYear}) !</color>");

        private void HandleProjectStarted(CoasterProject p) => Log($"Construction lancée : {p.name} ({p.monthsTotal} mois, {UIFactory.Money(p.totalCost)}).");
        private void HandleProjectCompleted(CoasterProject p) => Log($"Coaster terminé : {p.name}.");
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

            RectTransform middle = UIFactory.CreateRect(safeRoot, "Middle");
            UIFactory.Stretch(middle, 0, 0, TOP_BAR_HEIGHT, TAB_BAR_HEIGHT);
            content = UIFactory.CreateScrollView(middle, out scroll);
            UIFactory.Stretch((RectTransform)scroll.transform);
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
            RectTransform bar = UIFactory.CreatePanel(safeRoot, "TopBar", UIFactory.Surface);
            bar.anchorMin = new Vector2(0, 1);
            bar.anchorMax = new Vector2(1, 1);
            bar.pivot = new Vector2(0.5f, 1);
            bar.sizeDelta = new Vector2(0, TOP_BAR_HEIGHT);
            bar.anchoredPosition = Vector2.zero;
            UIFactory.AddVertical(bar.gameObject, 10f, new RectOffset(28, 28, 20, 16), fitHeight: false);

            // Ligne 1 : date + contrôle du temps
            RectTransform row1 = UIFactory.CreateRow(bar, 110f, 12f);
            txtDate = UIFactory.CreateText(row1, "", UIFactory.FONT_TITLE, bold: true, align: TextAlignmentOptions.MidlineLeft);
            UIFactory.SetWidth(txtDate.rectTransform, 380f, 1f);

            Button pause = UIFactory.CreateButton(row1, "II", () => GM.TogglePause(), UIFactory.SurfaceAlt, 100f);
            UIFactory.SetWidth((RectTransform)pause.transform, 120f);
            pauseImage = pause.GetComponent<Image>();
            pauseLabel = pause.GetComponentInChildren<TextMeshProUGUI>();

            for (int i = 0; i < SPEEDS.Length; i++)
            {
                float s = SPEEDS[i];
                Button b = UIFactory.CreateButton(row1, $"x{s:F0}", () => GM.SetSpeed(s), UIFactory.SurfaceAlt, 100f);
                UIFactory.SetWidth((RectTransform)b.transform, 110f);
                speedImages[i] = b.GetComponent<Image>();
            }

            // Ligne 2 : argent + réputation
            RectTransform row2 = UIFactory.CreateRow(bar, 60f, 12f);
            txtMoney = UIFactory.CreateText(row2, "", 40f, bold: true, align: TextAlignmentOptions.MidlineLeft);
            txtReputation = UIFactory.CreateText(row2, "", UIFactory.FONT_SMALL, UIFactory.TextMuted, TextAlignmentOptions.MidlineRight);

            // Ligne 3 : état (recherche, atelier, pause)
            txtStatus = UIFactory.CreateText(bar, "", UIFactory.FONT_SMALL, UIFactory.TextMuted);
            UIFactory.SetHeight(txtStatus.rectTransform, 90f);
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

            string[] labels = { "Contrats", "Atelier", "Recherche", "Journal" };
            for (int i = 0; i < labels.Length; i++)
            {
                Tab tab = (Tab)i;
                Button b = UIFactory.CreateButton(bar, labels[i], () => SwitchTab(tab), UIFactory.SurfaceAlt, 118f, fontSize: 32f);
                tabImages[i] = b.GetComponent<Image>();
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

            for (int i = 0; i < tabImages.Length; i++)
                tabImages[i].color = (int)currentTab == i ? UIFactory.Primary : UIFactory.SurfaceAlt;

            // Conserver la position de défilement si l'on reste sur le même onglet
            Vector2 previousPos = content.anchoredPosition;
            bool sameTab = currentTab == lastBuiltTab;

            ClearContent();
            switch (currentTab)
            {
                case Tab.Contracts: BuildContractsTab(); break;
                case Tab.Workshop:  BuildWorkshopTab();  break;
                case Tab.Research:  BuildResearchTab();  break;
                case Tab.Journal:   BuildJournalTab();   break;
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            content.anchoredPosition = sameTab ? previousPos : Vector2.zero;
            lastBuiltTab = currentTab;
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
            txtDate.text = GameManager.Time.FormattedDate;

            FinanceManager f = GameManager.Finance;
            string money = UIFactory.Money(f.CurrentMoney);
            txtMoney.text = f.IsInDebt
                ? $"<color={UIFactory.Hex(UIFactory.Danger)}>{money}</color> <size=26>découvert {f.MonthsInDebt}/{GameConstants.BANKRUPTCY_MONTHS_IN_DEBT} mois</size>"
                : money;

            ReputationManager r = GameManager.Reputation;
            txtReputation.text = $"Réputation {r.CurrentReputation:F1} · {ReputationManager.GetLevelName(r.CurrentLevel)}";

            var status = new StringBuilder();
            if (GM.IsPaused) status.Append($"<color={UIFactory.Hex(UIFactory.Warning)}>EN PAUSE</color>   ");
            TechnologyManager tm = GameManager.Technologies;
            status.Append(tm.IsResearching
                ? $"Recherche : {tm.CurrentResearch.technologyName} ({tm.ResearchMonthsRemaining} mois)"
                : "Aucune recherche en cours");
            status.Append($"\nAtelier : {GameManager.Coasters.Projects.Count}/{GameConstants.MAX_CONCURRENT_PROJECTS} projets · Frais fixes {UIFactory.Money(f.MonthlyExpenses)}/mois");
            txtStatus.text = status.ToString();

            pauseImage.color = GM.IsPaused ? UIFactory.Warning : UIFactory.SurfaceAlt;
            pauseLabel.text = GM.IsPaused ? ">" : "II";
            for (int i = 0; i < SPEEDS.Length; i++)
                speedImages[i].color = !GM.IsPaused && Mathf.Approximately(GameManager.Time.TimeSpeed, SPEEDS[i])
                    ? UIFactory.Primary : UIFactory.SurfaceAlt;
        }

        // ===================================================================
        // ONGLET CONTRATS
        // ===================================================================

        private void BuildContractsTab()
        {
            ContractSystem cs = GameManager.Contracts;
            CoasterManager cm = GameManager.Coasters;

            // --- Atelier ---
            if (cm.Projects.Count > 0)
            {
                Section($"En construction ({cm.Projects.Count}/{GameConstants.MAX_CONCURRENT_PROJECTS})");
                foreach (CoasterProject p in cm.Projects)
                {
                    RectTransform card = UIFactory.CreateCard(content);
                    UIFactory.CreateText(card, p.name, UIFactory.FONT_BODY, bold: true);
                    UIFactory.CreateText(card, $"{p.monthsDone}/{p.monthsTotal} mois · {UIFactory.Money(p.totalCost)} (payé {UIFactory.Money(p.paidSoFar)}) · qualité prévue {p.quality:P0}",
                                         UIFactory.FONT_SMALL, UIFactory.TextMuted);
                    UIFactory.CreateProgressBar(card, p.Progress, UIFactory.Success);
                }
            }

            // --- Contrats en cours ---
            Section($"Contrats en cours ({cs.ActiveContracts.Count}/{GameConstants.MAX_ACTIVE_CONTRACTS})");
            if (cs.ActiveContracts.Count == 0)
                Muted("Aucun contrat en cours. Acceptez une offre ci-dessous, puis concevez le coaster dans l'Atelier.");

            foreach (Contract c in cs.ActiveContracts)
            {
                RectTransform card = UIFactory.CreateCard(content);
                UIFactory.CreateText(card, $"{c.title}", UIFactory.FONT_BODY, bold: true);
                UIFactory.CreateText(card, $"{c.clientName} · {ContractSystem.GetDifficultyName(c.difficulty)} · budget {UIFactory.Money(c.budget)}", UIFactory.FONT_SMALL, UIFactory.TextMuted);
                UIFactory.CreateText(card, RequirementsText(c), UIFactory.FONT_SMALL);

                Color deadlineColor = c.monthsRemaining <= 2 ? UIFactory.Danger : UIFactory.TextMain;
                UIFactory.CreateText(card, $"Date limite dans {c.monthsRemaining} mois", UIFactory.FONT_SMALL, deadlineColor);

                CoasterProject project = cm.GetProjectForContract(c.id);
                if (project != null)
                {
                    UIFactory.CreateText(card, $"En construction : {project.monthsDone}/{project.monthsTotal} mois", UIFactory.FONT_SMALL, UIFactory.Success);
                    UIFactory.CreateProgressBar(card, project.Progress, UIFactory.Success);
                    continue;
                }

                string lockReason = TypeLockReason(c.coasterType);
                if (lockReason != null)
                    UIFactory.CreateText(card, lockReason, UIFactory.FONT_SMALL, UIFactory.Warning);

                int id = c.id;
                RectTransform row = UIFactory.CreateRow(card, 100f);
                UIFactory.CreateButton(row, "Concevoir", () => OpenWorkshop(id), UIFactory.Primary, 100f, lockReason == null);
                Button abandon = UIFactory.CreateButton(row, "Abandonner", () => { GameManager.Contracts.AbandonContract(id); MarkDirty(); }, UIFactory.Danger, 100f);
                UIFactory.SetWidth((RectTransform)abandon.transform, 300f);
            }

            // --- Offres ---
            Section($"Offres disponibles ({cs.AvailableContracts.Count})");
            if (cs.AvailableContracts.Count == 0)
                Muted("Aucune offre pour le moment. De nouvelles arrivent chaque mois.");

            foreach (Contract c in cs.AvailableContracts)
            {
                RectTransform card = UIFactory.CreateCard(content);
                UIFactory.CreateText(card, $"<color={UIFactory.Hex(DifficultyColor(c.difficulty))}>[{ContractSystem.GetDifficultyName(c.difficulty)}]</color> {c.title}", UIFactory.FONT_BODY, bold: true);
                UIFactory.CreateText(card, $"{c.clientName} — {c.description}", UIFactory.FONT_SMALL, UIFactory.TextMuted);
                UIFactory.CreateText(card, RequirementsText(c), UIFactory.FONT_SMALL);
                UIFactory.CreateText(card, $"Budget {UIFactory.Money(c.budget)} (avance {UIFactory.Money(c.advancePayment)}) · délai {c.durationMonths} mois · réputation +{c.reputationReward:F0}", UIFactory.FONT_SMALL);
                UIFactory.CreateText(card, $"Offre valable jusqu'en {TimeManager.GetMonthName(c.expiryMonth)} {c.expiryYear}", UIFactory.FONT_SMALL, UIFactory.TextMuted);

                string lockReason = TypeLockReason(c.coasterType);
                if (lockReason != null)
                    UIFactory.CreateText(card, lockReason, UIFactory.FONT_SMALL, UIFactory.Warning);

                int id = c.id;
                bool canAccept = cs.CanAcceptMore;
                UIFactory.CreateButton(card, canAccept ? "Accepter" : "Trop de contrats en cours", () =>
                {
                    if (GameManager.Contracts.AcceptContract(id)) MarkDirty();
                }, UIFactory.Success, 100f, canAccept);
            }
        }

        // ===================================================================
        // ONGLET ATELIER (conception)
        // ===================================================================

        private void OpenWorkshop(int contractId)
        {
            workshopContractId = contractId;
            draft = null;
            SwitchTab(Tab.Workshop);
        }

        private Contract GetWorkshopContract()
        {
            foreach (Contract c in GameManager.Contracts.ActiveContracts)
                if (c.id == workshopContractId && GameManager.Coasters.GetProjectForContract(c.id) == null)
                    return c;
            return null;
        }

        private void BuildWorkshopTab()
        {
            Contract contract = GetWorkshopContract();
            CoasterManager cm = GameManager.Coasters;

            if (contract == null)
            {
                workshopContractId = -1;
                Section("Atelier de conception");
                Muted("Choisissez un contrat en cours à concevoir :");

                bool any = false;
                foreach (Contract c in GameManager.Contracts.ActiveContracts)
                {
                    if (cm.GetProjectForContract(c.id) != null) continue;
                    any = true;
                    int id = c.id;
                    UIFactory.CreateButton(content, $"{c.title}\n<size=26>{c.clientName} · {c.monthsRemaining} mois restants</size>", () => OpenWorkshop(id), UIFactory.SurfaceAlt, 130f);
                }
                if (!any) Muted("Aucun contrat à concevoir. Acceptez une offre dans l'onglet Contrats.");

                Section("Types de coasters maîtrisés");
                foreach (CoasterData t in cm.GetUnlockedCoasterTypes())
                    UIFactory.CreateText(content, $"• {t.coasterName} : {t.maxSpeed:F0} km/h de base, {t.minTrackLength:F0} à {t.maxTrackLength:F0} m", UIFactory.FONT_SMALL);
                return;
            }

            CoasterData type = GameDatabase.GetCoaster(contract.coasterType);

            // --- Rappel du contrat ---
            RectTransform info = UIFactory.CreateCard(content, UIFactory.SurfaceAlt);
            UIFactory.CreateText(info, contract.title, UIFactory.FONT_BODY, bold: true);
            UIFactory.CreateText(info, $"{contract.clientName} · budget {UIFactory.Money(contract.budget)} · {contract.monthsRemaining} mois restants", UIFactory.FONT_SMALL, UIFactory.TextMuted);
            UIFactory.CreateText(info, RequirementsText(contract), UIFactory.FONT_SMALL);

            string lockReason = TypeLockReason(contract.coasterType);
            if (type == null || lockReason != null)
            {
                Muted(lockReason ?? "Ce type de coaster n'existe pas encore dans le jeu.");
                UIFactory.CreateButton(content, "Aller à la recherche", () => SwitchTab(Tab.Research), UIFactory.Primary);
                return;
            }

            if (draft == null || draft.coasterId != type.id)
                draft = DraftFromRequirements(type, contract);

            CoasterStats stats = cm.Evaluate(draft, contract);

            // --- Paramètres ---
            RectTransform paramsCard = UIFactory.CreateCard(content);
            UIFactory.CreateText(paramsCard, $"Plan : {type.coasterName}", UIFactory.FONT_BODY, bold: true);
            Stepper(paramsCard, "Longueur", $"{draft.trackLength:F0} m", new[] { -100f, -25f, 25f, 100f },
                    d => draft.trackLength = Mathf.Clamp(draft.trackLength + d, stats.minLength, stats.maxLength));
            Stepper(paramsCard, "Vitesse max.", $"{draft.maxSpeed:F0} km/h", new[] { -10f, -1f, 1f, 10f },
                    d => draft.maxSpeed = Mathf.Clamp(draft.maxSpeed + d, 20f, Mathf.Max(20f, stats.speedCap)));
            Stepper(paramsCard, "Inversions", $"{draft.inversions}", new[] { -1f, 1f },
                    d => draft.inversions = Mathf.Clamp(draft.inversions + (int)d, 0, stats.inversionCap));
            UIFactory.CreateText(paramsCard, $"Limites : {stats.speedCap:F0} km/h · {stats.minLength:F0} à {stats.maxLength:F0} m · {stats.inversionCap} inversion(s)",
                                 UIFactory.FONT_SMALL, UIFactory.TextMuted);

            // --- Options ---
            RectTransform optionsCard = UIFactory.CreateCard(content);
            UIFactory.CreateText(optionsCard, "Options de conception", UIFactory.FONT_BODY, bold: true);
            bool anyOption = false;
            foreach (TechnologyData t in GameDatabase.Technologies)
            {
                if (!t.isOptional || !GameManager.Technologies.IsUnlocked(t.id) || !t.IsCompatibleWith(type.coasterType)) continue;
                anyOption = true;
                bool on = draft.optionTechIds.Contains(t.id);
                string tag = type.recommendedTechnologies.Contains(t) ? "  <color=#F2C94C>(synergie)</color>"
                           : type.incompatibleTechnologies.Contains(t) ? "  <color=#EB5757>(mauvais mélange)</color>" : "";
                string label = $"{(on ? "[x]" : "[  ]")} {t.technologyName}{tag}\n<size=24>+{t.pleasureBonus:F0} plaisir" +
                               (t.inversionsBonus > 0 ? $", jusqu'à {t.inversionsBonus} inversion(s)" : "") +
                               $", +{UIFactory.Money(t.implementationCost * CalculationSystem.Inflation(Year))}</size>";
                string id = t.id;
                UIFactory.CreateButton(optionsCard, label, () =>
                {
                    if (!draft.optionTechIds.Remove(id)) draft.optionTechIds.Add(id);
                    ClampDraft(contract);
                    MarkDirty();
                }, on ? UIFactory.Success : UIFactory.SurfaceAlt, 120f, fontSize: 30f);
            }
            if (!anyOption)
                Muted("Aucune option disponible pour ce type. Recherchez des éléments (airtime, thématisation, looping…).", optionsCard);

            // --- Résultat ---
            RectTransform result = UIFactory.CreateCard(content);
            UIFactory.CreateText(result, "Résultat", UIFactory.FONT_BODY, bold: true);
            float margin = contract.budget - stats.cost;
            Color marginColor = margin >= 0f ? UIFactory.Success : UIFactory.Danger;
            Color delayColor = stats.buildMonths <= contract.monthsRemaining ? UIFactory.TextMain : UIFactory.Danger;
            Color qualityColor = stats.quality >= GameConstants.QUALITY_BONUS_THRESHOLD ? UIFactory.Success
                               : stats.quality >= 0.5f ? UIFactory.TextMain : UIFactory.Warning;

            var sb = new StringBuilder();
            sb.AppendLine($"Coût : <b>{UIFactory.Money(stats.cost)}</b> (payé sur {stats.buildMonths} mois)");
            sb.AppendLine($"Marge prévue : <color={UIFactory.Hex(marginColor)}><b>{UIFactory.Money(margin)}</b></color>");
            sb.AppendLine($"Construction : <color={UIFactory.Hex(delayColor)}>{stats.buildMonths} mois</color> pour {contract.monthsRemaining} restant(s)");
            sb.AppendLine($"Plaisir {stats.pleasure:F0}/100 · Innovation {stats.innovation:F0}/100");
            sb.AppendLine($"Qualité : <color={UIFactory.Hex(qualityColor)}><b>{stats.quality:P0}</b></color>" +
                          (stats.quality >= GameConstants.QUALITY_BONUS_THRESHOLD ? $" → prime de {GameConstants.QUALITY_BONUS_RATE:P0}" : $" (prime à partir de {GameConstants.QUALITY_BONUS_THRESHOLD:P0})"));
            sb.Append($"Durée du tour {stats.durationSeconds:F0} s · {stats.hourlyCapacity} pers./h");
            UIFactory.CreateText(result, sb.ToString(), UIFactory.FONT_SMALL);

            foreach (string e in stats.errors)
                UIFactory.CreateText(result, e, UIFactory.FONT_SMALL, UIFactory.Danger);
            foreach (string w in stats.warnings)
                UIFactory.CreateText(result, w, UIFactory.FONT_SMALL, w.StartsWith("Synergie") ? UIFactory.Success : UIFactory.Warning);

            // --- Actions ---
            bool canLaunch = stats.isValid && stats.meetsRequirements && stats.buildMonths <= contract.monthsRemaining && cm.CanStartNewProject;
            if (!cm.CanStartNewProject)
                Muted($"Atelier complet : {GameConstants.MAX_CONCURRENT_PROJECTS} constructions au maximum en même temps.");

            RectTransform actions = UIFactory.CreateRow(content, 120f);
            UIFactory.CreateButton(actions, "Aux exigences", () => { draft = DraftFromRequirements(type, contract); MarkDirty(); }, UIFactory.SurfaceAlt, 120f);
            UIFactory.CreateButton(actions, "Lancer la construction", () => LaunchProject(contract), UIFactory.Success, 120f, canLaunch);
        }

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
                workshopContractId = -1;
                draft = null;
                SwitchTab(Tab.Contracts);
            }
            else
            {
                Log($"<color={UIFactory.Hex(UIFactory.Danger)}>Construction impossible : {reason}</color>");
            }
        }

        /// <summary>Ligne « libellé  [-][-] valeur [+][+] »</summary>
        private void Stepper(Transform parent, string label, string value, float[] steps, System.Action<float> apply)
        {
            UIFactory.CreateText(parent, $"{label} : <b>{value}</b>", UIFactory.FONT_SMALL);
            RectTransform row = UIFactory.CreateRow(parent, 90f, 10f);
            foreach (float step in steps)
            {
                float s = step;
                string text = (s > 0 ? "+" : "") + s.ToString("0");
                UIFactory.CreateButton(row, text, () => { apply(s); MarkDirty(); }, UIFactory.SurfaceAlt, 90f, fontSize: 30f);
            }
        }

        // ===================================================================
        // ONGLET RECHERCHE
        // ===================================================================

        private void BuildResearchTab()
        {
            TechnologyManager tm = GameManager.Technologies;

            // --- Recherche en cours ---
            RectTransform current = UIFactory.CreateCard(content, UIFactory.SurfaceAlt);
            if (tm.IsResearching)
            {
                UIFactory.CreateText(current, $"Recherche : {tm.CurrentResearch.technologyName}", UIFactory.FONT_BODY, bold: true);
                UIFactory.CreateText(current, $"{tm.ResearchMonthsRemaining} mois restants", UIFactory.FONT_SMALL, UIFactory.TextMuted);
                UIFactory.CreateProgressBar(current, tm.ResearchProgress, UIFactory.Primary);
            }
            else
            {
                UIFactory.CreateText(current, "Aucune recherche en cours", UIFactory.FONT_BODY, bold: true);
                UIFactory.CreateText(current, "Lancez une recherche : une seule à la fois, payée au lancement.", UIFactory.FONT_SMALL, UIFactory.TextMuted);
            }

            // --- Brevets ---
            if (tm.Patents.Count > 0)
            {
                Section("Brevets");
                foreach (Patent p in tm.Patents)
                {
                    TechnologyData t = GameDatabase.GetTechnology(p.techId);
                    bool active = p.expiryYear > Year;
                    UIFactory.CreateText(content, $"• {t?.technologyName} — {(active ? $"actif jusqu'en {p.expiryYear} (+{GameConstants.PATENT_REVENUE_BONUS:P0} sur les contrats qui l'utilisent)" : "expiré")}",
                                         UIFactory.FONT_SMALL, active ? UIFactory.Accent : UIFactory.TextMuted);
                }
            }

            // --- Classement des technologies ---
            var available = new List<TechnologyData>();
            var locked = new List<TechnologyData>();
            var known = new List<string>();
            foreach (TechnologyData t in GameDatabase.Technologies)
            {
                if (tm.IsUnlocked(t.id)) known.Add(t.technologyName);
                else if (IsTechReachable(t)) available.Add(t);
                else locked.Add(t);
            }

            Section($"Disponibles ({available.Count})");
            if (available.Count == 0) Muted("Rien à rechercher pour l'instant.");
            foreach (TechnologyData t in available)
            {
                RectTransform card = UIFactory.CreateCard(content);
                UIFactory.CreateText(card, $"{t.technologyName}  <size=26><color={UIFactory.Hex(UIFactory.TextMuted)}>{CategoryName(t.category)}</color></size>", UIFactory.FONT_BODY, bold: true);
                UIFactory.CreateText(card, t.description, UIFactory.FONT_SMALL, UIFactory.TextMuted);
                string effects = EffectsText(t);
                if (effects.Length > 0) UIFactory.CreateText(card, effects, UIFactory.FONT_SMALL, UIFactory.Success);

                int ahead = tm.YearsAheadOfHistory(t);
                string history = !string.IsNullOrEmpty(t.historicalFirstCoaster) ? $"{t.historicalFirstYear}, {t.historicalFirstCoaster}" : $"{t.historicalFirstYear}";
                if (ahead > 0)
                    UIFactory.CreateText(card, $"En avance de {ahead} an(s) sur l'histoire ({history})" + (t.isPatent ? " : brevet possible !" : ""),
                                         UIFactory.FONT_SMALL, UIFactory.Accent);
                else if (t.historicalFirstYear > GameConstants.STARTING_YEAR)
                    UIFactory.CreateText(card, $"Historique : {history}", UIFactory.FONT_SMALL, UIFactory.TextMuted);

                bool can = tm.CanResearch(t, out string reason);
                string id = t.id;
                string label = can
                    ? $"Rechercher · {UIFactory.Money(tm.GetResearchCost(t))} · {tm.GetResearchMonths(t)} mois"
                    : $"{reason}  ({UIFactory.Money(tm.GetResearchCost(t))} · {tm.GetResearchMonths(t)} mois)";
                UIFactory.CreateButton(card, label, () => { GameManager.Technologies.StartResearch(id); MarkDirty(); }, UIFactory.Primary, 100f, can, 30f);
            }

            Section($"Verrouillées ({locked.Count})");
            foreach (TechnologyData t in locked)
            {
                tm.CanResearch(t, out string reason);
                UIFactory.CreateText(content, $"• <b>{t.technologyName}</b> — <color={UIFactory.Hex(UIFactory.TextMuted)}>{reason}</color>", UIFactory.FONT_SMALL);
            }

            Section($"Maîtrisées ({known.Count})");
            UIFactory.CreateText(content, string.Join(", ", known), UIFactory.FONT_SMALL, UIFactory.TextMuted);
        }

        /// <summary>La technologie pourrait être recherchée (date, prérequis, réputation OK)</summary>
        private static bool IsTechReachable(TechnologyData t)
        {
            if (Year < t.availableFromYear) return false;
            foreach (TechnologyData p in t.prerequisites)
                if (!GameManager.Technologies.IsUnlocked(p.id)) return false;
            return GameManager.Reputation.CurrentReputation >= t.minimumReputation;
        }

        // ===================================================================
        // ONGLET JOURNAL
        // ===================================================================

        private void BuildJournalTab()
        {
            FinanceManager f = GameManager.Finance;
            ContractSystem cs = GameManager.Contracts;

            RectTransform card = UIFactory.CreateCard(content);
            UIFactory.CreateText(card, "Entreprise", UIFactory.FONT_BODY, bold: true);
            UIFactory.CreateText(card,
                $"Trésorerie : {UIFactory.Money(f.CurrentMoney)}\n" +
                $"Frais fixes : {UIFactory.Money(f.MonthlyExpenses)} / mois (bureau)\n" +
                $"Mois à découvert : {f.MonthsInDebt}/{GameConstants.BANKRUPTCY_MONTHS_IN_DEBT} (faillite au-delà)\n" +
                $"Revenus cumulés : {UIFactory.Money(f.TotalRevenue)} · Dépenses cumulées : {UIFactory.Money(f.TotalExpenses)}\n" +
                $"Coasters livrés : {GameManager.Coasters.BuiltCoasters.Count} · Contrats réussis : {cs.TotalContractsWon} · échoués : {cs.TotalContractsFailed}",
                UIFactory.FONT_SMALL);

            Section("Journal");
            if (logLines.Count == 0) Muted("Rien à signaler.");
            foreach (string line in logLines)
                UIFactory.CreateText(content, line, UIFactory.FONT_SMALL);

            UIFactory.CreateSpacer(content, 30f);
            UIFactory.CreateButton(content, "Recommencer une partie", () => GM.StartNewGame(difficulty), UIFactory.Danger, 100f);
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
            UIFactory.CreateButton(box, "Nouvelle partie", () => GM.StartNewGame(difficulty), UIFactory.Primary, 120f);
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
