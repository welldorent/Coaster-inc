using UnityEngine;
using System;

namespace CoasterInc.Core
{
    /// <summary>
    /// Manager principal du jeu - Pattern Singleton
    /// Orchestre tous les autres managers et gère l'état global
    /// Point d'entrée central pour accéder aux systèmes du jeu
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
                    _instance = FindFirstObjectByType<GameManager>();
                    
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

        [SerializeField] private CoasterInc.Systems.ContractSystem contractSystem;

        // Accesseurs publics statiques
        public static FinanceManager    Finance    => Instance.financeManager;
        public static TimeManager       Time       => Instance.timeManager;
        public static ReputationManager Reputation => Instance.reputationManager;
        public static CoasterInc.Systems.ContractSystem Contracts => Instance.contractSystem;

        // ===================================================================
        // ÉTAT DU JEU
        // ===================================================================
        
        [Header("=== ÉTAT DU JEU ===")]
        
        [SerializeField] private GameDifficulty gameDifficulty = GameDifficulty.Normal;
        [SerializeField] private bool isPaused = false;
        
        private bool isInitialized = false;
        
        public GameDifficulty Difficulty    => gameDifficulty;
        public bool           IsPaused      => isPaused;
        public bool           IsInitialized => isInitialized;

        // ===================================================================
        // ÉVÉNEMENTS
        // ===================================================================
        
        public event Action OnGamePaused;
        public event Action OnGameResumed;
        public event Action OnNewGameStarted;
        public event Action OnGameLoaded;
        public event Action OnBeforeSave;
        public event Action OnAfterSave;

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
            
            if (GameConstants.DEBUG_MODE)
                Debug.Log("[GameManager] Singleton créé et persistant entre les scènes");
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
                TogglePause();
        }

        private void OnDestroy()
        {
            if (_instance == this)
                _instance = null;
        }

        // ===================================================================
        // INITIALISATION
        // ===================================================================
        
        private void InitializeManagerReferences()
        {
            if (financeManager == null)
                financeManager = GetComponentInChildren<FinanceManager>()
                                 ?? gameObject.AddComponent<FinanceManager>();

            if (timeManager == null)
                timeManager = GetComponentInChildren<TimeManager>()
                              ?? gameObject.AddComponent<TimeManager>();

            if (reputationManager == null)
                reputationManager = GetComponentInChildren<ReputationManager>()
                                    ?? gameObject.AddComponent<ReputationManager>();

            if (contractSystem == null)
                contractSystem = GetComponentInChildren<CoasterInc.Systems.ContractSystem>()
                                 ?? gameObject.AddComponent<CoasterInc.Systems.ContractSystem>();
        }

        private void InitializeAllManagers()
        {
            if (GameConstants.DEBUG_MODE)
                Debug.Log("[GameManager] Initialisation de tous les managers...");

            // Ordre important : Time en premier (les autres s'y abonnent dans OnEnable)
            financeManager?.Initialize();
            timeManager?.Initialize();
            reputationManager?.Initialize();
            contractSystem?.Initialize();
            
            isInitialized = true;
            
            if (GameConstants.DEBUG_MODE)
                Debug.Log("[GameManager] Tous les managers initialisés avec succès");
        }

        // ===================================================================
        // GESTION DE PARTIE
        // ===================================================================
        
        public void StartNewGame(GameDifficulty difficulty = GameDifficulty.Normal)
        {
            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[GameManager] Démarrage d'une nouvelle partie (Difficulté: {difficulty})");
            
            gameDifficulty = difficulty;
            ResetAllManagers();
            InitializeAllManagers();
            ApplyDifficultyModifiers();
            OnNewGameStarted?.Invoke();
            
            if (GameConstants.DEBUG_MODE)
                Debug.Log("[GameManager] Nouvelle partie démarrée avec succès");
        }

        public void LoadGame(string saveSlot)
        {
            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[GameManager] Chargement depuis le slot: {saveSlot}");
            
            // TODO: Implémenter le système de sauvegarde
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
            // TODO: Implémenter le système de sauvegarde
            OnAfterSave?.Invoke();
            
            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[GameManager] Partie sauvegardée dans le slot: {saveSlot}");
        }

        private void ResetAllManagers()
        {
            financeManager?.Reset();
            timeManager?.Reset();
            reputationManager?.Reset();
            contractSystem?.Reset();
            isInitialized = false;
        }

        private void ApplyDifficultyModifiers()
        {
            switch (gameDifficulty)
            {
                case GameDifficulty.Easy:
                    financeManager.AddMoney(GameConstants.STARTING_MONEY * 0.5f);
                    break;
                case GameDifficulty.Hard:
                    financeManager.RemoveMoney(GameConstants.STARTING_MONEY * 0.3f);
                    break;
                case GameDifficulty.Expert:
                    financeManager.RemoveMoney(GameConstants.STARTING_MONEY * 0.5f);
                    break;
            }
        }

        // ===================================================================
        // PAUSE & VITESSE
        // ===================================================================
        
        public void TogglePause() => SetPause(!isPaused);

        public void SetPause(bool pause)
        {
            isPaused = pause;

            // Pause Unity (animations etc.) + pause du TimeManager
            UnityEngine.Time.timeScale = pause ? 0f : 1f;
            timeManager?.SetPaused(pause);

            if (pause) OnGamePaused?.Invoke();
            else       OnGameResumed?.Invoke();

            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[GameManager] {(pause ? "Pause" : "Reprise")}");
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
        private void DebugAddMoney() => financeManager?.AddMoney(100000f);

        [ContextMenu("Avancer de 12 mois")]
        private void DebugAdvanceYear() => timeManager?.AdvanceMonths(12);
#endif
    }
}