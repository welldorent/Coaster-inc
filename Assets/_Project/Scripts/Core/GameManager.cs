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
        [SerializeField] private StaffManager      staffManager;
        [SerializeField] private ResearchManager   researchManager;

        // Accesseurs publics statiques
        public static FinanceManager    Finance      => Instance.financeManager;
        public static TimeManager       Time         => Instance.timeManager;   // ⚠️ masque UnityEngine.Time ici
        public static ReputationManager Reputation   => Instance.reputationManager;
        public static ContractSystem    Contracts    => Instance.contractSystem;
        public static TechnologyManager Technologies => Instance.technologyManager;
        public static PatentManager     Patents      => Instance.patentManager;
        public static CompetitorManager Competitors  => Instance.competitorManager;
        public static CoasterManager    Coasters     => Instance.coasterManager;
        public static StaffManager      Staff        => Instance.staffManager;
        public static ResearchManager   Research     => Instance.researchManager;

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

        /// <summary>
        /// La culture française de Mono formate les pourcentages (« :P0 ») avec le signe arabe U+066A,
        /// absent de la police LiberationSans (carré à l'écran) : on impose le « % » ordinaire.
        /// </summary>
        private static void FixPercentSymbol()
        {
            var culture = (System.Globalization.CultureInfo)System.Globalization.CultureInfo.CurrentCulture.Clone();
            culture.NumberFormat.PercentSymbol = "%";
            System.Globalization.CultureInfo.CurrentCulture = culture;
            System.Globalization.CultureInfo.DefaultThreadCurrentCulture = culture;
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);

            FixPercentSymbol();
            InitializeManagerReferences();
            WireEvents();

            if (GameConstants.DEBUG_MODE)
                Debug.Log("[GameManager] Singleton créé et persistant entre les scènes");
        }

        private void Update()
        {
            // Échap (clavier) ou bouton retour (Android, remonté comme Échap) : lecture / pause
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                TogglePlaying();

            UpdateTime();
        }

        // ===================================================================
        // LECTURE / PAUSE DU JOUEUR
        // ===================================================================

        // Deux notions distinctes :
        // - isPlaying : choix du joueur (boutons Lecture / Pause de la barre du haut) ;
        // - isPaused  : pause imposée par une fenêtre (accueil, présentation, inauguration...).
        // Le temps avance seulement si le joueur est en lecture ET qu'aucune fenêtre ne l'arrête.

        private bool isPlaying;
        private int speedIndex;
        private float monthElapsed;
        private int monthsSinceAutosave;

        /// <summary>Le joueur a lancé la lecture (le temps peut être suspendu par une fenêtre)</summary>
        public bool IsPlaying => isPlaying;

        /// <summary>Le temps avance réellement en ce moment</summary>
        public bool IsTimeRunning => isPlaying && !isPaused && !isGameOver && isInitialized;

        /// <summary>Multiplicateur de vitesse courant (×1, ×2)</summary>
        public float TimeSpeed => GameConstants.TIME_SPEEDS[speedIndex];

        /// <summary>Durée réelle d'un mois à la vitesse courante (secondes)</summary>
        public float MonthSeconds => GameConstants.MONTH_SECONDS / TimeSpeed;

        /// <summary>Avancement du mois en cours (0 à 1), pour l'affichage</summary>
        public float MonthFraction => Mathf.Clamp01(monthElapsed / GameConstants.MONTH_SECONDS);

        /// <summary>Déclenché quand le joueur passe en lecture ou en pause, ou change de vitesse</summary>
        public event Action OnPlayStateChanged;

        /// <summary>Lance ou arrête l'écoulement du temps (choix du joueur)</summary>
        public void SetPlaying(bool play)
        {
            if (play && (!isInitialized || isGameOver)) return;
            if (isPlaying == play) return;
            isPlaying = play;
            OnPlayStateChanged?.Invoke();
        }

        public void TogglePlaying() => SetPlaying(!isPlaying);

        /// <summary>Indice de la vitesse choisie dans GameConstants.TIME_SPEEDS (0 = x1)</summary>
        public int SpeedIndex => speedIndex;

        /// <summary>Choisit la vitesse (boutons x1, x2, x3)</summary>
        public void SetSpeedIndex(int index)
        {
            index = Mathf.Clamp(index, 0, GameConstants.TIME_SPEEDS.Length - 1);
            if (index == speedIndex) return;
            speedIndex = index;
            OnPlayStateChanged?.Invoke();
        }

        private void UpdateTime()
        {
            if (!IsTimeRunning) return;
            float dt = UnityEngine.Time.unscaledDeltaTime * TimeSpeed;
            monthElapsed += dt;

            // Production en continu (courbes de charge tracées en temps réel)
            coasterManager.Simulate(dt / GameConstants.MONTH_SECONDS);

            if (monthElapsed < GameConstants.MONTH_SECONDS) return;
            monthElapsed -= GameConstants.MONTH_SECONDS;
            timeManager.AdvanceMonths(1);
        }

        /// <summary>Événement important : le temps s'arrête si le joueur a activé la pause automatique</summary>
        private void AutoPauseOnEvent<T>(T _)
        {
            if (GameSettings.AutoPause) SetPlaying(false);
        }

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
            Ensure(ref staffManager);
            Ensure(ref researchManager);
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
            coasterManager.OnProjectReady         += AutoPauseOnEvent;
            technologyManager.OnResearchCompleted += AutoPauseOnEvent;
            technologyManager.OnRideUnlocked      += AutoPauseOnEvent;
            patentManager.OnPatentGranted         += AutoPauseOnEvent;
            patentManager.OnPatentLost            += AutoPauseOnEvent;

            // Gazette et classement : le joueur fait partie de l'industrie
            coasterManager.OnProjectCompleted += competitorManager.RecordPlayerCoaster;
            patentManager.OnPatentGranted     += competitorManager.RecordPlayerPatent;
            financeManager.OnTransactionMade  += competitorManager.RecordPlayerTransaction;
            contractSystem.OnContractFailed       += AutoPauseOnEvent;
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
            if (coasterManager != null)    coasterManager.OnProjectReady         -= AutoPauseOnEvent;
            if (technologyManager != null)
            {
                technologyManager.OnResearchCompleted -= AutoPauseOnEvent;
                technologyManager.OnRideUnlocked      -= AutoPauseOnEvent;
            }
            if (patentManager != null)
            {
                patentManager.OnPatentGranted -= AutoPauseOnEvent;
                patentManager.OnPatentLost    -= AutoPauseOnEvent;
            }
            if (competitorManager != null)
            {
                if (coasterManager != null) coasterManager.OnProjectCompleted -= competitorManager.RecordPlayerCoaster;
                if (patentManager != null)  patentManager.OnPatentGranted     -= competitorManager.RecordPlayerPatent;
                if (financeManager != null) financeManager.OnTransactionMade  -= competitorManager.RecordPlayerTransaction;
            }
            if (contractSystem != null)    contractSystem.OnContractFailed       -= AutoPauseOnEvent;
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
            researchManager.Initialize();
            staffManager.Initialize();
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
        /// 2. Recherche (laboratoire et centres externes), salariés (progression, moral), brevets (course perdue, redevances en janvier)
        /// 3. Contrats (expiration, délais, nouvelles offres)
        /// 4. Finances (frais fixes, prêts, agios, faillite)
        /// 5. Réputation (modificateurs temporaires)
        /// </summary>
        private void HandleMonthPassed(int year, int month)
        {
            if (!isInitialized || isGameOver) return;

            coasterManager.OnMonthTick(year, month);
            researchManager.OnMonthTick(year, month);
            staffManager.OnMonthTick(year, month);
            patentManager.OnMonthTick(year, month);
            competitorManager.OnMonthTick(year, month);
            contractSystem.OnMonthTick(year, month);
            financeManager.OnMonthTick(year, month);
            reputationManager.OnMonthTick(year, month);

            OnMonthProcessed?.Invoke(year, month);

            if (++monthsSinceAutosave >= GameConstants.AUTOSAVE_EVERY_MONTHS)
            {
                monthsSinceAutosave = 0;
                AutoSave();
            }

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
            SaveManager.Delete(SaveManager.AUTO);   // « Continuer » ne doit pas ramener juste avant la faillite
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

            isPlaying = false;              // chaque partie commence en pause
            monthElapsed = 0f;
            monthsSinceAutosave = 0;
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

        /// <summary>
        /// Charge une sauvegarde (SaveManager) : les managers sont réinitialisés, puis chacun recharge ses données.
        /// La partie reprend en pause. Retourne false si la sauvegarde est absente ou illisible.
        /// </summary>
        public bool LoadGame(string saveSlot)
        {
            GameSaveData data = SaveManager.Read(saveSlot);
            if (data == null)
            {
                Debug.LogWarning($"[GameManager] Aucune sauvegarde lisible : {saveSlot}");
                return false;
            }

            isInitialized = false;
            InitializeAllManagers();

            timeManager.LoadFromSaveData(data.time);
            if (data.finance != null)      financeManager.LoadFromSaveData(data.finance);
            if (data.reputation != null)   reputationManager.LoadFromSaveData(data.reputation);
            if (data.technologies != null) technologyManager.LoadFromSaveData(data.technologies);
            if (data.patents != null)      patentManager.LoadFromSaveData(data.patents);
            researchManager.LoadFromSaveData(data.research);
            if (data.contracts != null)    contractSystem.LoadFromSaveData(data.contracts);
            if (data.competitors != null)  competitorManager.LoadFromSaveData(data.competitors);
            staffManager.LoadFromSaveData(data.staff);
            if (data.coasters != null)     coasterManager.LoadFromSaveData(data.coasters);

            CompanyName = string.IsNullOrWhiteSpace(data.companyName) ? DEFAULT_COMPANY_NAME : data.companyName;
            gameDifficulty = (GameDifficulty)data.difficulty;
            speedIndex = Mathf.Clamp(data.speedIndex, 0, GameConstants.TIME_SPEEDS.Length - 1);
            monthElapsed = Mathf.Clamp(data.monthElapsed, 0f, GameConstants.MONTH_SECONDS);
            isPlaying = false;                  // reprise en pause
            isGameOver = false;
            monthsSinceAutosave = 0;
            SetPause(false);
            OnGameLoaded?.Invoke();

            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[GameManager] Partie chargée ({saveSlot}) : {CompanyName}, {timeManager.FormattedDate}");
            return true;
        }

        /// <summary>Sauvegarde la partie en cours (rien si aucune partie, ou si elle est terminée)</summary>
        public bool SaveGame(string saveSlot)
        {
            if (!isInitialized || isGameOver) return false;

            OnBeforeSave?.Invoke();
            var data = new GameSaveData
            {
                version = GameConstants.SAVE_VERSION,
                savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
                companyName = CompanyName,
                difficulty = (int)gameDifficulty,
                speedIndex = speedIndex,
                monthElapsed = monthElapsed,
                time = timeManager.GetSaveData(),
                finance = financeManager.GetSaveData(),
                reputation = reputationManager.GetSaveData(),
                contracts = contractSystem.GetSaveData(),
                technologies = technologyManager.GetSaveData(),
                patents = patentManager.GetSaveData(),
                competitors = competitorManager.GetSaveData(),
                staff = staffManager.GetSaveData(),
                research = researchManager.GetSaveData(),
                coasters = coasterManager.GetSaveData()
            };
            bool ok = SaveManager.Write(saveSlot, data);
            OnAfterSave?.Invoke();

            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[GameManager] Partie sauvegardée ({saveSlot}) : {(ok ? "OK" : "échec")}");
            return ok;
        }

        /// <summary>Sauvegarde automatique (tous les AUTOSAVE_EVERY_MONTHS mois, en quittant, à l'accueil)</summary>
        public void AutoSave() => SaveGame(SaveManager.AUTO);

        /// <summary>Mobile : l'application passe en arrière-plan (elle peut être fermée sans prévenir)</summary>
        private void OnApplicationPause(bool paused)
        {
            if (paused) AutoSave();
        }

        private void OnApplicationQuit() => AutoSave();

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
        /// Pause imposée par une fenêtre (accueil, présentation, inauguration), indépendante du choix
        /// Lecture / Pause du joueur (SetPlaying). Seul le temps du jeu s'arrête :
        /// l'interface reste animée et utilisable (Time.timeScale n'est plus modifié).
        /// </summary>
        public void SetPause(bool pause)
        {
            if (!pause && isGameOver) return;   // pas de reprise après une fin de partie

            timeManager.SetPaused(pause);       // déclenche HandleTimeSpeedChanged → isPaused + événements

            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[GameManager] {(pause ? "Pause" : "Reprise")}");
        }

        // ===================================================================
        // UTILITAIRES
        // ===================================================================

        public void QuitGame()
        {
            AutoSave();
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
