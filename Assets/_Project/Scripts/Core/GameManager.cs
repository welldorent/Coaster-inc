using UnityEngine;
using UnityEngine.InputSystem;
using System;
using CoasterInc.Systems;

namespace CoasterInc.Core
{
    /// <summary>
    /// Manager principal du jeu - Pattern Singleton.
    /// Orchestre tous les autres managers et gère l'état global.
    ///
    /// C'est lui qui distribue le tick mensuel du TimeManager à chaque système,
    /// dans un ordre fixe et documenté (voir HandleMonthPassed). Les systèmes
    /// ne s'abonnent donc plus eux-mêmes au temps.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        // ===================================================================
        // SINGLETON
        // ===================================================================

        private static GameManager _instance;
        public static GameManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindAnyObjectByType<GameManager>();

                    if (_instance == null)
                    {
                        GameObject go = new GameObject("GameManager");
                        _instance = go.AddComponent<GameManager>();
                    }
                }
                return _instance;
            }
        }

        // ===================================================================
        // RÉFÉRENCES AUX MANAGERS
        // ===================================================================

        [Header("=== MANAGERS ===")]

        [SerializeField] private FinanceManager    financeManager;
        [SerializeField] private TimeManager       timeManager;
        [SerializeField] private ReputationManager reputationManager;

        [Header("=== SYSTEMS ===")]

        [SerializeField] private ContractSystem    contractSystem;
        [SerializeField] private TechnologyManager technologyManager;
        [SerializeField] private PatentManager     patentManager;
        [SerializeField] private CompetitorManager competitorManager;
        [SerializeField] private CoasterManager    coasterManager;

        // Accesseurs publics statiques
        public static FinanceManager    Finance      => Instance.financeManager;
        public static TimeManager       Time         => Instance.timeManager;   // ⚠️ masque UnityEngine.Time ici
        public static ReputationManager Reputation   => Instance.reputationManager;
        public static ContractSystem    Contracts    => Instance.contractSystem;
        public static TechnologyManager Technologies => Instance.technologyManager;
        public static PatentManager     Patents      => Instance.patentManager;
        public static CompetitorManager Competitors  => Instance.competitorManager;
        public static CoasterManager    Coasters     => Instance.coasterManager;

        // ===================================================================
        // ÉTAT DU JEU
        // ===================================================================

        [Header("=== ÉTAT DU JEU ===")]

        [SerializeField] private GameDifficulty gameDifficulty = GameDifficulty.Normal;
        [SerializeField] private bool isPaused = false;
        [SerializeField] private bool isGameOver = false;

        private bool isInitialized = false;

        public GameDifficulty Difficulty    => gameDifficulty;
        public bool           IsPaused      => isPaused;
        public bool           IsInitialized => isInitialized;
        public bool           IsGameOver    => isGameOver;

        /// <summary>Nom de la société du joueur (choisi au début de la partie)</summary>
        public string CompanyName { get; private set; } = DEFAULT_COMPANY_NAME;
        public const string DEFAULT_COMPANY_NAME = "Coaster Inc";

        /// <summary>Renomme la société (nom vide = nom par défaut)</summary>
        public void SetCompanyName(string name)
        {
            CompanyName = string.IsNullOrWhiteSpace(name) ? DEFAULT_COMPANY_NAME : name.Trim();
        }

        // ===================================================================
        // ÉVÉNEMENTS
        // ===================================================================

        public event Action OnGamePaused;
        public event Action OnGameResumed;
        public event Action OnNewGameStarted;
        public event Action OnGameLoaded;
        public event Action OnBeforeSave;
        public event Action OnAfterSave;

        /// <summary>Déclenché après que TOUS les systèmes ont traité le mois (idéal pour rafraîchir l'UI)</summary>
        public event Action<int, int> OnMonthProcessed;

        /// <summary>Fin de partie (faillite, fin de la chronologie) avec un message</summary>
        public event Action<string> OnGameOver;

        // ===================================================================
        // LIFECYCLE UNITY
        // ===================================================================

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);

            InitializeManagerReferences();
            WireEvents();

            if (GameConstants.DEBUG_MODE)
                Debug.Log("[GameManager] Singleton créé et persistant entre les scènes");
        }

        private void Update()
        {
            // Échap (clavier) ou bouton retour (Android, remonté comme Échap par l'Input System)
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                if (GameConstants.MANUAL_TIME) StopAdvance();   // temps manuel : Échap interrompt l'avance
                else TogglePause();
            }

            UpdateAdvance();
        }

        // ===================================================================
        // AVANCE DU TEMPS À LA DEMANDE DU JOUEUR
        // ===================================================================

        private int monthsToAdvance;
        private float stepTimer;

        /// <summary>Le temps est en train d'avancer (mois restants à jouer)</summary>
        public bool IsAdvancing => monthsToAdvance > 0;
        public int  MonthsToAdvance => monthsToAdvance;

        /// <summary>Déclenché au début, à chaque mois et à la fin d'une avance du temps</summary>
        public event Action OnAdvanceChanged;

        /// <summary>
        /// Fait avancer le temps de N mois, un mois toutes les GameSettings.MonthStepSeconds (réglable dans les options).
        /// Appelé pendant une avance en cours, l'arrête. L'avance s'interrompt d'elle-même
        /// sur les événements importants (coaster terminé, recherche terminée, contrat perdu).
        /// </summary>
        public void AdvanceTime(int months)
        {
            if (IsAdvancing) { StopAdvance(); return; }
            if (!isInitialized || isGameOver || isPaused || months <= 0) return;
            monthsToAdvance = months;
            stepTimer = 0f;                     // le premier mois passe tout de suite
            OnAdvanceChanged?.Invoke();
        }

        /// <summary>Interrompt l'avance du temps en cours</summary>
        public void StopAdvance()
        {
            if (monthsToAdvance == 0) return;
            monthsToAdvance = 0;
            OnAdvanceChanged?.Invoke();
        }

        private void UpdateAdvance()
        {
            if (monthsToAdvance <= 0 || isPaused || isGameOver) return;
            stepTimer -= UnityEngine.Time.unscaledDeltaTime;
            if (stepTimer > 0f) return;

            stepTimer = GameSettings.MonthStepSeconds;
            monthsToAdvance--;
            timeManager.AdvanceMonths(1);
            OnAdvanceChanged?.Invoke();
        }

        private void StopAdvanceOnEvent<T>(T _) => StopAdvance();

        private void OnDestroy()
        {
            if (_instance != this) return;
            UnwireEvents();
            _instance = null;
        }

        // ===================================================================
        // INITIALISATION
        // ===================================================================

        private void InitializeManagerReferences()
        {
            // (pas d'opérateur ??= : il ignore le « faux null » des objets Unity)
            Ensure(ref financeManager);
            Ensure(ref timeManager);
            Ensure(ref reputationManager);
            Ensure(ref contractSystem);
            Ensure(ref technologyManager);
            Ensure(ref patentManager);
            Ensure(ref competitorManager);
            Ensure(ref coasterManager);
        }

        private void Ensure<T>(ref T field) where T : Component
        {
            if (field != null) return;
            field = GetComponentInChildren<T>();
            if (field == null) field = gameObject.AddComponent<T>();
        }

        /// <summary>Abonnements centralisés (une seule fois, sans dépendre de l'ordre d'Awake)</summary>
        private void WireEvents()
        {
            timeManager.OnMonthPassed      += HandleMonthPassed;
            timeManager.OnYearPassed       += HandleYearPassed;
            timeManager.OnTimeSpeedChanged += HandleTimeSpeedChanged;
            financeManager.OnBankruptcy    += HandleBankruptcy;

            // Événements importants : le temps s'arrête pour laisser le joueur réagir
            coasterManager.OnProjectCompleted     += StopAdvanceOnEvent;
            technologyManager.OnResearchCompleted += StopAdvanceOnEvent;
            patentManager.OnPatentGranted         += StopAdvanceOnEvent;
            patentManager.OnPatentLost            += StopAdvanceOnEvent;

            // Gazette et classement : le joueur fait partie de l'industrie
            coasterManager.OnProjectCompleted += competitorManager.RecordPlayerCoaster;
            patentManager.OnPatentGranted     += competitorManager.RecordPlayerPatent;
            financeManager.OnTransactionMade  += competitorManager.RecordPlayerTransaction;
            contractSystem.OnContractFailed       += StopAdvanceOnEvent;
        }

        private void UnwireEvents()
        {
            if (timeManager != null)
            {
                timeManager.OnMonthPassed      -= HandleMonthPassed;
                timeManager.OnYearPassed       -= HandleYearPassed;
                timeManager.OnTimeSpeedChanged -= HandleTimeSpeedChanged;
            }
            if (financeManager != null)
                financeManager.OnBankruptcy -= HandleBankruptcy;
            if (coasterManager != null)    coasterManager.OnProjectCompleted     -= StopAdvanceOnEvent;
            if (technologyManager != null) technologyManager.OnResearchCompleted -= StopAdvanceOnEvent;
            if (patentManager != null)
            {
                patentManager.OnPatentGranted -= StopAdvanceOnEvent;
                patentManager.OnPatentLost    -= StopAdvanceOnEvent;
            }
            if (competitorManager != null)
            {
                if (coasterManager != null) coasterManager.OnProjectCompleted -= competitorManager.RecordPlayerCoaster;
                if (patentManager != null)  patentManager.OnPatentGranted     -= competitorManager.RecordPlayerPatent;
                if (financeManager != null) financeManager.OnTransactionMade  -= competitorManager.RecordPlayerTransaction;
            }
            if (contractSystem != null)    contractSystem.OnContractFailed       -= StopAdvanceOnEvent;
        }

        private void InitializeAllManagers()
        {
            if (GameConstants.DEBUG_MODE)
                Debug.Log("[GameManager] Initialisation de tous les managers...");

            // Ordre : le temps d'abord (date de départ), la technologie avant les contrats
            // (les contrats regardent ce que le joueur sait construire).
            timeManager.Initialize();
            financeManager.Initialize();
            reputationManager.Initialize();
            patentManager.Initialize();
            technologyManager.Initialize();
            coasterManager.Initialize();
            contractSystem.Initialize();
            competitorManager.Initialize();

            isInitialized = true;

            if (GameConstants.DEBUG_MODE)
                Debug.Log("[GameManager] Tous les managers initialisés avec succès");
        }

        // ===================================================================
        // TICKS DE TEMPS (ordre fixe)
        // ===================================================================

        /// <summary>
        /// Tick mensuel distribué dans cet ordre :
        /// 1. Production (les coasters terminés sont livrés AVANT le contrôle des délais)
        /// 2. Recherche, puis brevets (bureau externe, redevances perçues en janvier)
        /// 3. Contrats (expiration, délais, nouvelles offres)
        /// 4. Finances (frais fixes, prêts, agios, faillite)
        /// 5. Réputation (modificateurs temporaires)
        /// </summary>
        private void HandleMonthPassed(int year, int month)
        {
            if (!isInitialized || isGameOver) return;

            coasterManager.OnMonthTick(year, month);
            technologyManager.OnMonthTick(year, month);
            patentManager.OnMonthTick(year, month);
            competitorManager.OnMonthTick(year, month);
            contractSystem.OnMonthTick(year, month);
            financeManager.OnMonthTick(year, month);
            reputationManager.OnMonthTick(year, month);

            OnMonthProcessed?.Invoke(year, month);

            if (year >= GameConstants.ENDING_YEAR && month == 12)
                TriggerGameOver($"Fin de la chronologie : votre carrière s'achève en {GameConstants.ENDING_YEAR}.");
        }

        private void HandleYearPassed(int year)
        {
            if (!isInitialized || isGameOver) return;
            reputationManager.OnYearTick(year);
        }

        private void HandleTimeSpeedChanged(float speed, bool paused)
        {
            // Garde GameManager.IsPaused synchronisé, quelle que soit l'origine de la pause
            if (paused == isPaused) return;
            isPaused = paused;
            if (paused) OnGamePaused?.Invoke();
            else        OnGameResumed?.Invoke();
        }

        private void HandleBankruptcy()
        {
            TriggerGameOver("Faillite : la banque a fermé vos comptes après un découvert prolongé.");
        }

        private void TriggerGameOver(string message)
        {
            if (isGameOver) return;
            isGameOver = true;
            SetPause(true);
            OnGameOver?.Invoke(message);
            Debug.Log($"[GameManager] Fin de partie — {message}");
        }

        // ===================================================================
        // GESTION DE PARTIE
        // ===================================================================

        public void StartNewGame(GameDifficulty difficulty = GameDifficulty.Normal)
        {
            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[GameManager] Démarrage d'une nouvelle partie (Difficulté: {difficulty})");

            monthsToAdvance = 0;
            gameDifficulty = difficulty;
            isGameOver = false;
            CompanyName = DEFAULT_COMPANY_NAME;
            isInitialized = false;
            InitializeAllManagers();
            ApplyDifficultyModifiers();
            SetPause(false);
            OnNewGameStarted?.Invoke();

            if (GameConstants.DEBUG_MODE)
                Debug.Log("[GameManager] Nouvelle partie démarrée avec succès");
        }

        public void LoadGame(string saveSlot)
        {
            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[GameManager] Chargement depuis le slot: {saveSlot}");

            // TODO (étape 4) : SaveManager — agréger les GetSaveData() de chaque manager
            InitializeAllManagers();
            OnGameLoaded?.Invoke();
        }

        public void SaveGame(string saveSlot)
        {
            if (!isInitialized)
            {
                Debug.LogWarning("[GameManager] Impossible de sauvegarder : jeu non initialisé");
                return;
            }

            OnBeforeSave?.Invoke();
            // TODO (étape 4) : SaveManager — écrire les GetSaveData() de chaque manager en JSON
            OnAfterSave?.Invoke();

            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[GameManager] Partie sauvegardée dans le slot: {saveSlot}");
        }

        private void ApplyDifficultyModifiers()
        {
            switch (gameDifficulty)
            {
                case GameDifficulty.Easy:
                    financeManager.AddMoney(GameConstants.STARTING_MONEY * 0.5f, "Bonus de difficulté");
                    break;
                case GameDifficulty.Hard:
                    financeManager.RemoveMoney(GameConstants.STARTING_MONEY * 0.3f, "Malus de difficulté");
                    break;
                case GameDifficulty.Expert:
                    financeManager.RemoveMoney(GameConstants.STARTING_MONEY * 0.5f, "Malus de difficulté");
                    break;
            }
        }

        // ===================================================================
        // PAUSE & VITESSE (point d'entrée unique)
        // ===================================================================

        public void TogglePause() => SetPause(!isPaused);

        /// <summary>
        /// Met le jeu en pause ou le reprend. Seul le temps du jeu s'arrête :
        /// l'interface reste animée et utilisable (Time.timeScale n'est plus modifié).
        /// </summary>
        public void SetPause(bool pause)
        {
            if (pause) StopAdvance();
            if (!pause && isGameOver) return;   // pas de reprise après une fin de partie

            timeManager.SetPaused(pause);       // déclenche HandleTimeSpeedChanged → isPaused + événements

            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[GameManager] {(pause ? "Pause" : "Reprise")}");
        }

        /// <summary>Change la vitesse du temps (1, 2 ou 3) et reprend le jeu</summary>
        public void SetSpeed(float speed)
        {
            timeManager.SetTimeSpeed(speed);
            SetPause(false);
        }

        // ===================================================================
        // UTILITAIRES
        // ===================================================================

        public void QuitGame()
        {
            SaveGame("autosave");
            #if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
            #else
                Application.Quit();
            #endif
        }

        public string GetGameStateInfo()
        {
            return $"=== ÉTAT DU JEU ===\n" +
                   $"Date      : {timeManager?.FormattedDate ?? "N/A"}\n" +
                   $"Argent    : {financeManager?.CurrentMoney ?? 0:N0}€\n" +
                   $"Réputation: {reputationManager?.CurrentReputation ?? 0:F1}/100 " +
                   $"({ReputationManager.GetLevelName(reputationManager?.CurrentLevel ?? ReputationLevel.Unknown)})\n" +
                   $"Difficulté: {gameDifficulty}\n" +
                   $"En pause  : {isPaused}";
        }

#if UNITY_EDITOR
        [ContextMenu("Afficher État du Jeu")]
        private void DebugGameState() => Debug.Log(GetGameStateInfo());

        [ContextMenu("Démarrer Nouvelle Partie (Normal)")]
        private void DebugStartNewGame() => StartNewGame(GameDifficulty.Normal);

        [ContextMenu("Ajouter 100k€")]
        private void DebugAddMoney() => financeManager?.AddMoney(100000f, "Debug");

        [ContextMenu("Avancer de 12 mois")]
        private void DebugAdvanceYear() => timeManager?.AdvanceMonths(12);
#endif
    }
}
