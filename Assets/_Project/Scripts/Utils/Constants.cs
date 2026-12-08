namespace CoasterInc
{
    /// <summary>
    /// Constantes globales du jeu Coaster Inc
    /// Toutes les valeurs de balance sont centralisées ici pour faciliter l'équilibrage
    /// </summary>
    public static class GameConstants
    {
        // ===================================================================
        // PARAMÈTRES GÉNÉRAUX DU JEU
        // ===================================================================
        
        /// <summary>Année de démarrage du jeu</summary>
        public const int STARTING_YEAR = 1950;
        
        /// <summary>Année de fin du jeu (optionnel, peut être infini)</summary>
        public const int ENDING_YEAR = 2030;
        
        /// <summary>Argent de départ du joueur (en milliers)</summary>
        public const float STARTING_MONEY = 50000f; // 50k€
        
        /// <summary>Réputation de départ (0-100)</summary>
        public const float STARTING_REPUTATION = 10f;
        
        /// <summary>Nombre maximum d'employés au démarrage</summary>
        public const int STARTING_MAX_EMPLOYEES = 3;
        
        /// <summary>Durée d'une année en secondes (temps réel)</summary>
        public const float YEAR_DURATION_SECONDS = 60f; // 1 minute = 1 année
        
        /// <summary>Nombre de jours simulés par an</summary>
        public const int DAYS_PER_YEAR = 365;

        // ===================================================================
        // SYSTÈME FINANCIER
        // ===================================================================
        
        /// <summary>Coût mensuel de base par employé</summary>
        public const float EMPLOYEE_BASE_SALARY = 2000f;
        
        /// <summary>Multiplicateur de salaire par niveau de compétence</summary>
        public const float SALARY_SKILL_MULTIPLIER = 1.2f; // +20% par niveau
        
        /// <summary>Coût mensuel d'entretien d'un bureau (fixe)</summary>
        public const float OFFICE_MONTHLY_COST = 5000f;
        
        /// <summary>Multiplicateur de coût pour expansion de bureau</summary>
        public const float OFFICE_EXPANSION_MULTIPLIER = 1.5f;
        
        /// <summary>Taux d'intérêt des prêts bancaires (%)</summary>
        public const float LOAN_INTEREST_RATE = 0.05f; // 5%
        
        /// <summary>Montant maximum d'un prêt bancaire</summary>
        public const float MAX_LOAN_AMOUNT = 500000f;

        // ===================================================================
        // SYSTÈME DE COASTERS
        // ===================================================================
        
        /// <summary>Coût de base minimum pour un coaster</summary>
        public const float MIN_COASTER_BASE_COST = 10000f;
        
        /// <summary>Coût de base maximum pour un coaster</summary>
        public const float MAX_COASTER_BASE_COST = 5000000f;
        
        /// <summary>Temps de conception minimum (en jours)</summary>
        public const int MIN_DESIGN_TIME_DAYS = 7;
        
        /// <summary>Temps de conception maximum (en jours)</summary>
        public const int MAX_DESIGN_TIME_DAYS = 365;
        
        /// <summary>Temps de production minimum (en jours)</summary>
        public const int MIN_PRODUCTION_TIME_DAYS = 30;
        
        /// <summary>Temps de production maximum (en jours)</summary>
        public const int MAX_PRODUCTION_TIME_DAYS = 730; // 2 ans
        
        /// <summary>Taux de maintenance annuel (% du coût de production)</summary>
        public const float MAINTENANCE_RATE = 0.08f; // 8%
        
        /// <summary>Facteur d'usure par an (multiplicateur de maintenance)</summary>
        public const float WEAR_FACTOR_PER_YEAR = 1.05f; // +5% par an

        // ===================================================================
        // FORMULES DE CALCUL - POIDS DES PARAMÈTRES
        // ===================================================================
        
        /// <summary>Poids de la vitesse dans le calcul du plaisir client</summary>
        public const float PLEASURE_WEIGHT_SPEED = 0.3f;
        
        /// <summary>Poids des inversions dans le calcul du plaisir client</summary>
        public const float PLEASURE_WEIGHT_INVERSIONS = 0.25f;
        
        /// <summary>Poids de la durée dans le calcul du plaisir client</summary>
        public const float PLEASURE_WEIGHT_DURATION = 0.15f;
        
        /// <summary>Poids de l'innovation dans le calcul du plaisir client</summary>
        public const float PLEASURE_WEIGHT_INNOVATION = 0.3f;
        
        /// <summary>Facteur de coût par mètre de longueur de circuit</summary>
        public const float COST_PER_METER = 1000f;
        
        /// <summary>Nombre maximum d'inversions possibles</summary>
        public const int MAX_INVERSIONS = 14; // Record réel: The Smiler (14)

        // ===================================================================
        // SYSTÈME DE RÉPUTATION
        // ===================================================================
        
        /// <summary>Réputation minimum (0-100)</summary>
        public const float MIN_REPUTATION = 0f;
        
        /// <summary>Réputation maximum (0-100)</summary>
        public const float MAX_REPUTATION = 100f;
        
        /// <summary>Gain de réputation pour contrat réussi (base)</summary>
        public const float REPUTATION_GAIN_CONTRACT = 2f;
        
        /// <summary>Gain de réputation pour prix remporté</summary>
        public const float REPUTATION_GAIN_AWARD = 10f;
        
        /// <summary>Perte de réputation pour contrat raté</summary>
        public const float REPUTATION_LOSS_FAILED_CONTRACT = 5f;
        
        /// <summary>Perte de réputation pour accident majeur</summary>
        public const float REPUTATION_LOSS_ACCIDENT = 15f;
        
        /// <summary>Décroissance naturelle de réputation par an (%)</summary>
        public const float REPUTATION_DECAY_RATE = 0.02f; // -2% par an

        // ===================================================================
        // SYSTÈME DE RECHERCHE
        // ===================================================================
        
        /// <summary>Coût de base pour recherche technologie simple</summary>
        public const float TECH_BASE_COST = 5000f;
        
        /// <summary>Temps de base pour recherche (en jours)</summary>
        public const int TECH_BASE_TIME_DAYS = 30;
        
        /// <summary>Nombre maximum de recherches simultanées (base)</summary>
        public const int MAX_CONCURRENT_RESEARCH = 1;
        
        /// <summary>Bonus de vitesse de recherche par chercheur supplémentaire (%)</summary>
        public const float RESEARCHER_SPEED_BONUS = 0.15f; // +15%

        // ===================================================================
        // SYSTÈME DE CONTRATS
        // ===================================================================
        
        /// <summary>Nombre de nouveaux contrats par mois (moyenne)</summary>
        public const int CONTRACTS_PER_MONTH_AVG = 3;
        
        /// <summary>Variance du nombre de contrats (+/-)</summary>
        public const int CONTRACTS_VARIANCE = 1;
        
        // ===================================================================
        // SYSTÈME DE PARCS
        // ===================================================================
        
        /// <summary>Coût de base pour créer un petit parc</summary>
        public const float SMALL_PARK_BASE_COST = 1000000f; // 1M€
        
        /// <summary>Coût de base pour créer un parc régional</summary>
        public const float REGIONAL_PARK_BASE_COST = 5000000f; // 5M€
        
        /// <summary>Coût de base pour créer un parc national</summary>
        public const float NATIONAL_PARK_BASE_COST = 20000000f; // 20M€
        
        /// <summary>Nombre maximum de parcs possédés simultanément</summary>
        public const int MAX_OWNED_PARKS = 10;
        
        /// <summary>Prix d'entrée minimum d'un parc</summary>
        public const float MIN_TICKET_PRICE = 10f;
        
        /// <summary>Prix d'entrée maximum d'un parc</summary>
        public const float MAX_TICKET_PRICE = 150f;
        
        /// <summary>Rayon d'influence d'un parc (en km)</summary>
        public const float PARK_INFLUENCE_RADIUS_KM = 500f;
        
        /// <summary>Capacité visiteurs/jour pour petit parc</summary>
        public const int SMALL_PARK_DAILY_CAPACITY = 5000;
        
        /// <summary>Capacité visiteurs/jour pour parc régional</summary>
        public const int REGIONAL_PARK_DAILY_CAPACITY = 15000;
        
        /// <summary>Capacité visiteurs/jour pour parc national</summary>
        public const int NATIONAL_PARK_DAILY_CAPACITY = 50000;

        // ===================================================================
        // SYSTÈME D'ÉVÉNEMENTS
        // ===================================================================
        
        /// <summary>Probabilité d'événement aléatoire par mois (%)</summary>
        public const float RANDOM_EVENT_PROBABILITY = 0.15f; // 15%
        
        /// <summary>Probabilité d'événement critique (%)</summary>
        public const float CRITICAL_EVENT_PROBABILITY = 0.05f; // 5%
        
        /// <summary>Impact financier d'une crise économique (%)</summary>
        public const float ECONOMIC_CRISIS_IMPACT = -0.3f; // -30% revenus
        
        /// <summary>Durée moyenne d'une crise (en années)</summary>
        public const float CRISIS_DURATION_YEARS = 2f;

        // ===================================================================
        // SYSTÈME DE COMPÉTITION
        // ===================================================================
        
        /// <summary>Nombre de concurrents actifs (fabricants)</summary>
        public const int NUM_COMPETITOR_MANUFACTURERS = 8;
        
        /// <summary>Nombre de concurrents actifs (parcs)</summary>
        public const int NUM_COMPETITOR_PARKS = 12;
        
        /// <summary>Agressivité AI des concurrents (0-1)</summary>
        public const float AI_AGGRESSIVENESS = 0.6f;
        
        /// <summary>Fréquence d'actions concurrentes (jours)</summary>
        public const int COMPETITOR_ACTION_FREQUENCY_DAYS = 90; // 3 mois

        // ===================================================================
        // SYSTÈME DE TENDANCES
        // ===================================================================
        
        /// <summary>Durée d'une tendance de marché (années)</summary>
        public const float TREND_DURATION_YEARS = 3f;
        
        /// <summary>Variance de durée de tendance (+/- années)</summary>
        public const float TREND_VARIANCE_YEARS = 1f;
        
        /// <summary>Bonus de popularité pour coaster tendance (%)</summary>
        public const float TREND_POPULARITY_BONUS = 0.3f; // +30%
        
        /// <summary>Malus de popularité pour coaster hors tendance (%)</summary>
        public const float TREND_POPULARITY_PENALTY = -0.15f; // -15%

        // ===================================================================
        // SYSTÈME DE BREVETS
        // ===================================================================
        
        // Un brevet ne bloque personne : qui l'exploite sans le détenir paie une redevance au détenteur,
        // sur chaque recherche qui l'utilise (directement ou via ses prérequis), pendant sa validité.

        /// <summary>Durée de validité maximale d'un brevet (années)</summary>
        public const int PATENT_DURATION_YEARS = 10;

        /// <summary>Redevance due au détenteur, en part du coût de la recherche (par brevet)</summary>
        public const float PATENT_ROYALTY_RATE = 0.15f;

        /// <summary>Mode Histoire : avance maximale sur la date historique d'un brevet (années)</summary>
        public const int PATENT_MAX_YEARS_AHEAD = 4;

        /// <summary>Nombre de concurrents qui exploitent une technologie l'année de son apparition (redevances perçues)</summary>
        public const int ROYALTY_COMPETITOR_USERS = 3;
        
        /// <summary>Bonus de réputation pour premier brevet</summary>
        public const float PATENT_REPUTATION_BONUS = 15f;

        // ===================================================================
        // CONCURRENCE ET VALORISATION (Gazette, classement)
        // ===================================================================

        /// <summary>
        /// Conversion des montants réels (base historique) en monnaie du jeu : € du jeu par dollar de 1950.
        /// Calée pour que les vrais coasters coûtent l'ordre de grandeur des coasters du joueur.
        /// </summary>
        public const float HISTORY_MONEY_SCALE = 0.08f;

        /// <summary>Valeur d'une entreprise réelle = multiple de son chiffre d'affaires (constructeurs / exploitants)</summary>
        public const float MANUFACTURER_VALUE_MULTIPLE = 1.2f;
        public const float OPERATOR_VALUE_MULTIPLE = 2.5f;

        /// <summary>Croissance réelle annuelle supposée avant le premier et après le dernier chiffre connu</summary>
        public const float HISTORY_GROWTH_BEFORE = 0.04f;
        public const float HISTORY_GROWTH_AFTER = 0.02f;

        /// <summary>Aléas de valeur des concurrents : écart type mensuel et rappel vers la tendance</summary>
        public const float COMPETITOR_VALUE_NOISE = 0.025f;
        public const float COMPETITOR_NOISE_REVERSION = 0.1f;

        /// <summary>Nombre minimal de concurrents actifs à toute époque (vérifié par le validateur)</summary>
        public const int MIN_ACTIVE_COMPETITORS = 5;

        /// <summary>Mois d'inauguration affiché quand la base ne connaît que l'année (début de saison)</summary>
        public const int HISTORY_DEFAULT_OPENING_MONTH = 5;

        /// <summary>Valeur du joueur : multiple du chiffre d'affaires des 12 derniers mois (le même que pour les bureaux d'études concurrents)</summary>
        public const float PLAYER_VALUE_REVENUE_MULTIPLE = MANUFACTURER_VALUE_MULTIPLE;

        /// <summary>Valeur du joueur : € de 1950 par point de réputation (notoriété de la marque)</summary>
        public const float PLAYER_VALUE_PER_REPUTATION = 300f;

        /// <summary>Valeur du joueur : multiple du coût de découverte de chaque brevet valide</summary>
        public const float PLAYER_VALUE_PATENT_MULTIPLE = 3f;

        /// <summary>La Gazette met à la Une l'attraction la plus chère de cette période (mois)</summary>
        public const int NEWS_PERIOD_MONTHS = 6;

        /// <summary>Nombre d'inaugurations et de brevets gardés en mémoire pour la Gazette</summary>
        public const int NEWS_HISTORY_SIZE = 60;

        // ===================================================================
        // ÉQUILIBRAGE DU PROTOTYPE (étapes 1 à 3, décembre 2026)
        // ===================================================================

        /// <summary>Inflation annuelle appliquée aux prix (budgets, coûts, salaires)</summary>
        public const float ANNUAL_INFLATION = 0.02f;

        /// <summary>Frais de bureau mensuels de départ (€ de 1950, inflatés ensuite)</summary>
        public const float OFFICE_BASE_MONTHLY_COST = 2500f;

        /// <summary>Taux d'agios mensuels appliqués quand la trésorerie est négative</summary>
        public const float OVERDRAFT_MONTHLY_RATE = 0.01f;

        /// <summary>Nombre de mois consécutifs à découvert avant la faillite</summary>
        public const int BANKRUPTCY_MONTHS_IN_DEBT = 6;

        /// <summary>Découvert maximal (€ de 1950) : en dessous, faillite immédiate</summary>
        public const float BANKRUPTCY_DEBT_LIMIT = 100000f;

        /// <summary>Nombre maximum de contrats proposés simultanément</summary>
        public const int MAX_AVAILABLE_CONTRACTS = 5;

        /// <summary>Nombre maximum de contrats acceptés simultanément</summary>
        public const int MAX_ACTIVE_CONTRACTS = 3;

        /// <summary>
        /// Bureau d'études (GDD § 2.0) : le client paie la construction, le joueur touche des honoraires
        /// à la livraison. Retard de 1 à CONTRACT_LATE_SHORT_MONTHS mois : cette part des honoraires est retenue.
        /// </summary>
        public const float CONTRACT_LATE_SHORT_PENALTY = 0.2f;

        /// <summary>Seuil (mois) du petit retard</summary>
        public const int CONTRACT_LATE_SHORT_MONTHS = 3;

        /// <summary>Retard de plus de CONTRACT_LATE_SHORT_MONTHS mois et jusqu'à CONTRACT_LATE_MAX_MONTHS : part des honoraires retenue</summary>
        public const float CONTRACT_LATE_LONG_PENALTY = 0.5f;

        /// <summary>Au-delà de ce retard (mois), le client résilie le contrat</summary>
        public const int CONTRACT_LATE_MAX_MONTHS = 12;

        /// <summary>Résiliation (plus d'un an de retard) ou abandon : indemnité payée au client, en part des honoraires</summary>
        public const float CONTRACT_CANCEL_PENALTY = 0.25f;

        /// <summary>Part de la réputation promise conservée en cas de petit retard (aucune au-delà)</summary>
        public const float CONTRACT_LATE_REPUTATION_SHARE = 0.5f;

        /// <summary>Durée de validité d'une offre non acceptée (mois)</summary>
        public const int CONTRACT_VALIDITY_MONTHS = 2;

        /// <summary>Qualité à partir de laquelle le client verse une prime</summary>
        public const float QUALITY_BONUS_THRESHOLD = 0.8f;

        /// <summary>Prime versée en cas de qualité élevée (% des honoraires)</summary>
        public const float QUALITY_BONUS_RATE = 0.1f;

        /// <summary>Qualité à partir de laquelle une livraison est « exceptionnelle »</summary>
        public const float QUALITY_EXCEPTIONAL_THRESHOLD = 0.9f;

        /// <summary>Nombre de projets de construction menés en parallèle</summary>
        public const int MAX_CONCURRENT_PROJECTS = 2;

        /// <summary>Vitesse moyenne d'un tour, en part de la vitesse maximale</summary>
        public const float AVERAGE_SPEED_RATIO = 0.55f;

        /// <summary>Temps fixe d'un cycle hors circuit (gare, lift) en secondes</summary>
        public const float STATION_CYCLE_SECONDS = 45f;

        /// <summary>Surcoût de recherche par année d'avance sur l'histoire</summary>
        public const float EARLY_RESEARCH_COST_PER_YEAR = 0.1f;

        /// <summary>Nombre d'années après lesquelles une innovation n'en est plus une</summary>
        public const int INNOVATION_DECAY_YEARS = 15;

        /// <summary>Durée réelle d'un mois de jeu en lecture à vitesse ×1 (secondes)</summary>
        public const float MONTH_SECONDS = 5f;

        /// <summary>Vitesses proposées par les boutons de la barre du haut (x1, x2, x3)</summary>
        public static readonly float[] TIME_SPEEDS = { 1f, 2f, 3f };

        // ===================================================================
        // CONSTRUCTION : POINTS ET DÉFAUTS (inspiré de Game Dev Tycoon)
        // ===================================================================

        /// <summary>Points attendus pour tout le projet = plaisir × ce facteur + innovation × POINTS_PER_INNOVATION</summary>
        public const float POINTS_PER_PLEASURE = 1.5f;
        public const float POINTS_PER_INNOVATION = 0.5f;

        /// <summary>Variation aléatoire des points produits chaque mois (±)</summary>
        public const float POINTS_MONTHLY_VARIATION = 0.25f;

        /// <summary>Part des points en Sensations selon la priorité (Sensations, Équilibré, Fiabilité)</summary>
        public static readonly float[] FOCUS_SENSATION_SHARE = { 0.7f, 0.5f, 0.3f };

        /// <summary>Multiplicateur de défauts selon la priorité (Sensations, Équilibré, Fiabilité)</summary>
        public static readonly float[] FOCUS_DEFECT_MULTIPLIER = { 1.5f, 1f, 0.6f };

        /// <summary>Défauts attendus sur un projet « moyen » (avant ambition et fiabilité)</summary>
        public const float DEFECTS_BASE_TOTAL = 4f;

        /// <summary>Réduction de défauts par technologie de sécurité ou de freinage appliquée</summary>
        public const float DEFECT_REDUCTION_PER_SAFETY_TECH = 0.1f;

        /// <summary>Réduction maximale des défauts apportée par les technologies</summary>
        public const float MAX_DEFECT_REDUCTION = 0.6f;

        /// <summary>Défauts corrigés par mois d'essais (avant bonus d'ingénierie)</summary>
        public const int DEFECTS_FIXED_PER_TEST_MONTH = 2;

        /// <summary>Défauts corrigés en plus par mois d'essais, à 100 % d'Ingénierie</summary>
        public const int DEFECTS_FIXED_ENGINEERING_BONUS = 3;

        /// <summary>Finitions (coaster terminé mais pas encore livré) : part des points prévus gagnée le premier mois</summary>
        public const float FINISHING_POINTS_SHARE = 0.04f;

        /// <summary>Finitions : chaque mois supplémentaire rapporte cette fraction des points du mois précédent</summary>
        public const float FINISHING_POINTS_DECAY = 0.6f;

        /// <summary>Perte de qualité par défaut restant à la livraison</summary>
        public const float DEFECT_QUALITY_PENALTY = 0.04f;

        /// <summary>Perte de qualité par point d'écart au profil idéal (0,2 d'écart = -10 %)</summary>
        public const float PROFILE_MISMATCH_PENALTY = 0.5f;

        /// <summary>Écart au profil idéal toléré sans commentaire du public</summary>
        public const float PROFILE_TOLERANCE = 0.1f;

        /// <summary>Part finale de la construction consacrée aux essais (projets de 3 mois et plus)</summary>
        public const float TEST_PHASE_SHARE = 0.34f;

        /// <summary>Part initiale de la construction consacrée aux plans</summary>
        public const float DESIGN_PHASE_SHARE = 0.25f;

        // ===================================================================
        // UI & FEEDBACK
        // ===================================================================
        
        /// <summary>Durée d'affichage des notifications toast (secondes)</summary>
        public const float NOTIFICATION_TOAST_DURATION = 3f;
        
        /// <summary>Durée d'affichage des popups importantes (secondes)</summary>
        public const float NOTIFICATION_POPUP_DURATION = 5f;
        
        /// <summary>Nombre maximum de notifications affichées simultanément</summary>
        public const int MAX_NOTIFICATIONS_DISPLAYED = 5;

        // ===================================================================
        // SAUVEGARDE
        // ===================================================================
        
        /// <summary>Fréquence d'autosave (en minutes de jeu réel)</summary>
        public const float AUTOSAVE_FREQUENCY_MINUTES = 5f;
        
        /// <summary>Nombre maximum de slots de sauvegarde manuelle</summary>
        public const int MAX_SAVE_SLOTS = 10;
        
        /// <summary>Nom du fichier de sauvegarde par défaut</summary>
        public const string DEFAULT_SAVE_FILENAME = "CoasterInc_Save";

        // ===================================================================
        // DEBUG & BALANCING
        // ===================================================================
        
        /// <summary>Mode debug activé (affiche logs détaillés)</summary>
        #if UNITY_EDITOR
        public const bool DEBUG_MODE = true;
        #else
        public const bool DEBUG_MODE = false;
        #endif
        
        /// <summary>Multiplicateur de vitesse du temps (pour tests)</summary>
        public const float TIME_SPEED_MULTIPLIER = 1f; // 1x = normal
        
        /// <summary>Argent infini en mode debug</summary>
        public const bool DEBUG_INFINITE_MONEY = false;
    }

    /// <summary>
    /// Noms des PlayerPrefs keys utilisées dans le jeu
    /// </summary>
    public static class PlayerPrefsKeys
    {
        public const string MUSIC_VOLUME = "MusicVolume";
        public const string SFX_VOLUME = "SFXVolume";
        public const string LANGUAGE = "Language";
        public const string GRAPHICS_QUALITY = "GraphicsQuality";
        public const string LAST_SAVE_SLOT = "LastSaveSlot";
        public const string TUTORIAL_COMPLETED = "TutorialCompleted";
        public const string FIRST_LAUNCH = "FirstLaunch";
    }

    /// <summary>
    /// Noms des scènes Unity
    /// </summary>
    public static class SceneNames
    {
        public const string BOOT = "_Boot";
        public const string MAIN_MENU = "MainMenu";
        public const string GAMEPLAY = "Gameplay";
        public const string LOADING = "Loading";
    }

    /// <summary>
    /// Noms des layers Unity
    /// </summary>
    public static class LayerNames
    {
        public const string DEFAULT = "Default";
        public const string UI = "UI";
    }

    /// <summary>
    /// Tags Unity utilisés
    /// </summary>
    public static class Tags
    {
        public const string GAME_MANAGER = "GameManager";
        public const string MAIN_CAMERA = "MainCamera";
    }
}
