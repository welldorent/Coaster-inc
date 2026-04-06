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
        
        [SerializeField] private FinanceManager financeManager;

        // Accesseurs publics pour les managers
        public static FinanceManager Finance => Instance.financeManager;


        // Accesseurs publics pour les TimeManagers
        [SerializeField] private TimeManager timeManager;
        public static TimeManager Time => Instance.timeManager;

        // Accesseurs publics pour les ReputationManagers
        [SerializeField] private ReputationManager reputationManager;
        public static ReputationManager Reputation => Instance.reputationManager;

        // ===================================================================
        // ÉTAT DU JEU
        // ===================================================================
        
        [Header("=== ÉTAT DU JEU ===")]
        
        [SerializeField] private GameDifficulty gameDifficulty = GameDifficulty.Normal;
        [SerializeField] private bool isPaused = false;
        
        private bool isInitialized = false;
        
        // Propriétés publiques
        public GameDifficulty Difficulty => gameDifficulty;
        public bool IsPaused => isPaused;
        public bool IsInitialized => isInitialized;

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
            // Implémentation du Singleton
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            
            _instance = this;
            DontDestroyOnLoad(gameObject);
            
            // Initialisation des références aux managers
            InitializeManagerReferences();
            
            if (GameConstants.DEBUG_MODE)
                Debug.Log("[GameManager] Singleton créé et persistant entre les scènes");
        }

        private void Start()
        {
            // Initialisation du jeu au démarrage
            // Note: Pour une vraie partie, utilisez StartNewGame() ou LoadGame()
        }

        private void Update()
        {
            // Gestion de la pause avec ESC (ou bouton retour sur mobile)
            // Désactivé pour éviter les conflits avec Input System
            // Utilisez le nouveau Input System ou activez "Both" dans Player Settings
            
            #if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                TogglePause();
            }
            #endif
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }

        // ===================================================================
        // INITIALISATION
        // ===================================================================
        
        /// <summary>
        /// Initialise les références aux managers
        /// </summary>
        private void InitializeManagerReferences()
        {
            // Récupérer le FinanceManager s'il n'est pas assigné dans l'inspecteur
            if (financeManager == null)
                financeManager = GetComponentInChildren<FinanceManager>() ?? gameObject.AddComponent<FinanceManager>();
            if (timeManager == null)
                timeManager = GetComponentInChildren<TimeManager>() ?? gameObject.AddComponent<TimeManager>();
            if (reputationManager == null)
                reputationManager = GetComponentInChildren<ReputationManager>() 
                        ?? gameObject.AddComponent<ReputationManager>();
        }

        /// <summary>
        /// Initialise tous les managers du jeu
        /// </summary>
        private void InitializeAllManagers()
        {
            if (GameConstants.DEBUG_MODE)
                Debug.Log("[GameManager] Initialisation de tous les managers...");
            
            financeManager?.Initialize();
            
            isInitialized = true;
            
            if (GameConstants.DEBUG_MODE)
                Debug.Log("[GameManager] Tous les managers initialisés avec succès");
        
        timeManager?.Initialize();
        reputationManager?.Initialize();
        }

        // ===================================================================
        // GESTION DE PARTIE
        // ===================================================================
        
        /// <summary>
        /// Démarre une nouvelle partie
        /// </summary>
        public void StartNewGame(GameDifficulty difficulty = GameDifficulty.Normal)
        {
            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[GameManager] Démarrage d'une nouvelle partie (Difficulté: {difficulty})");
            
            gameDifficulty = difficulty;
            
            // Réinitialiser tous les managers
            ResetAllManagers();
            
            // Initialiser avec les valeurs de départ
            InitializeAllManagers();
            
            // Appliquer les modificateurs de difficulté
            ApplyDifficultyModifiers();
            
            // Déclencher l'événement
            OnNewGameStarted?.Invoke();
            
            if (GameConstants.DEBUG_MODE)
                Debug.Log("[GameManager] Nouvelle partie démarrée avec succès");
        }

        /// <summary>
        /// Charge une partie sauvegardée
        /// </summary>
        public void LoadGame(string saveSlot)
        {
            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[GameManager] Chargement de la partie depuis le slot: {saveSlot}");
            
            // TODO: Implémenter le système de sauvegarde
            // SaveManager.LoadGame(saveSlot);
            
            InitializeAllManagers();
            
            OnGameLoaded?.Invoke();
            
            if (GameConstants.DEBUG_MODE)
                Debug.Log("[GameManager] Partie chargée avec succès");
        }

        /// <summary>
        /// Sauvegarde la partie en cours
        /// </summary>
        public void SaveGame(string saveSlot)
        {
            if (!isInitialized)
            {
                Debug.LogWarning("[GameManager] Impossible de sauvegarder : jeu non initialisé");
                return;
            }
            
            if (GameConstants.DEBUG_MODE)
                Debug.Log($"[GameManager] Sauvegarde de la partie dans le slot: {saveSlot}");
            
            OnBeforeSave?.Invoke();
            
            // TODO: Implémenter le système de sauvegarde
            // SaveManager.SaveGame(saveSlot);
            
            OnAfterSave?.Invoke();
            
            if (GameConstants.DEBUG_MODE)
                Debug.Log("[GameManager] Partie sauvegardée avec succès");
        }

        /// <summary>
        /// Réinitialise tous les managers à leur état par défaut
        /// </summary>
        private void ResetAllManagers()
        {
            financeManager?.Reset();
            
            isInitialized = false;
        }

        /// <summary>
        /// Applique les modificateurs de difficulté
        /// </summary>
        private void ApplyDifficultyModifiers()
        {
            switch (gameDifficulty)
            {
                case GameDifficulty.Easy:
                    financeManager.AddMoney(GameConstants.STARTING_MONEY * 0.5f); // +50% d'argent
                    break;
                
                case GameDifficulty.Normal:
                    // Pas de modificateurs
                    break;
                
                case GameDifficulty.Hard:
                    financeManager.RemoveMoney(GameConstants.STARTING_MONEY * 0.3f); // -30% d'argent
                    break;
                
                case GameDifficulty.Expert:
                    financeManager.RemoveMoney(GameConstants.STARTING_MONEY * 0.5f); // -50% d'argent
                    break;
            }
        }

        // ===================================================================
        // PAUSE & VITESSE
        // ===================================================================
        
        /// <summary>
        /// Met le jeu en pause ou le reprend
        /// </summary>
        public void TogglePause()
        {
            SetPause(!isPaused);
        }

        /// <summary>
        /// Définit l'état de pause
        /// </summary>
        public void SetPause(bool pause)
        {
            isPaused = pause;
            UnityEngine.Time.timeScale = pause ? 0f : 1f;
            
            if (pause)
            {
                OnGamePaused?.Invoke();
                if (GameConstants.DEBUG_MODE)
                    Debug.Log("[GameManager] Jeu mis en pause");
            }
            else
            {
                OnGameResumed?.Invoke();
                if (GameConstants.DEBUG_MODE)
                    Debug.Log("[GameManager] Jeu repris");
            }
        }

        /// <summary>
        /// Change la vitesse du temps (1x, 2x, 3x)
        /// </summary>
        public void SetTimeSpeed(float speed)
        {
            if (!isPaused)
            {
                UnityEngine.Time.timeScale = speed;
                
                if (GameConstants.DEBUG_MODE)
                    Debug.Log($"[GameManager] Vitesse du temps changée à {speed}x");
            }
        }

        // ===================================================================
        // UTILITAIRES
        // ===================================================================
        
        /// <summary>
        /// Quitte le jeu (retour au menu principal ou fermeture)
        /// </summary>
        public void QuitGame()
        {
            if (GameConstants.DEBUG_MODE)
                Debug.Log("[GameManager] Quitter le jeu");
            
            // Sauvegarder automatiquement avant de quitter
            SaveGame("autosave");
            
            #if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
            #else
                Application.Quit();
            #endif
        }

        /// <summary>
        /// Retourne une chaîne formatée avec l'état actuel du jeu
        /// </summary>
        public string GetGameStateInfo()
        {
            return $"=== ÉTAT DU JEU ===\n" +
                   $"Argent: {financeManager?.CurrentMoney ?? 0:N0}€\n" +
                   $"Difficulté: {gameDifficulty}\n" +
                   $"En pause: {isPaused}";
        }

#if UNITY_EDITOR
        /// <summary>
        /// Menu contextuel pour tester les fonctions en mode Editor
        /// </summary>
        [ContextMenu("Afficher État du Jeu")]
        private void DebugGameState()
        {
            Debug.Log(GetGameStateInfo());
        }

        [ContextMenu("Démarrer Nouvelle Partie (Normal)")]
        private void DebugStartNewGame()
        {
            StartNewGame(GameDifficulty.Normal);
        }

        [ContextMenu("Ajouter 100k€")]
        private void DebugAddMoney()
        {
            financeManager?.AddMoney(100000f);
        }
#endif
    }
}


