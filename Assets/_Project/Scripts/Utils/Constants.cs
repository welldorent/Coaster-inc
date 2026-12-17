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

        // --- Exigences du client (D67) ---
        /// <summary>Probabilité qu'un client laisse totalement libre, et probabilité égale qu'il impose tout ; sinon, part au hasard</summary>
        public const float REQUIREMENTS_EXTREME_CHANCE = 0.1f;
        /// <summary>Honoraires d'un contrat sans aucune exigence, et d'un contrat où tout est imposé (multiplicateurs)</summary>
        public const float FEE_FACTOR_FREE = 0.9f;
        public const float FEE_FACTOR_ALL = 1.15f;
        /// <summary>Le budget du client permet toujours un plan idéal pour son public, avec cette marge</summary>
        public const float COST_CAP_IDEAL_MARGIN = 1.15f;

        // --- Clientèles et attentes cachées (D61) ---
        /// <summary>Part de la clientèle principale quand le contrat en a deux</summary>
        public const float AUDIENCE_PRIMARY_SHARE = 0.8f;
        /// <summary>Probabilité qu'un contrat ait une clientèle secondaire</summary>
        public const float AUDIENCE_SECONDARY_CHANCE = 0.33f;
        /// <summary>Qualité finale qui dévoile les attentes d'une clientèle pour ce type d'attraction</summary>
        public const float AUDIENCE_DISCOVERY_QUALITY = 0.95f;
        /// <summary>Honoraires multipliés quand le contrat vise les chasseurs de records (rares et difficiles, D66)</summary>
        public const float RECORD_HUNTERS_FEE = 1.5f;
        /// <summary>Écart toléré entre le plan et une attente (0 à 1) sans perte d'adéquation</summary>
        public const float AUDIENCE_TOLERANCE = 0.1f;
        /// <summary>Perte d'adéquation par point d'écart moyen au-delà de la tolérance</summary>
        public const float AUDIENCE_FIT_SENSITIVITY = 2.2f;
        /// <summary>Qualité du plan = part technique (plaisir) + part adéquation à la clientèle</summary>
        public const float QUALITY_TECH_WEIGHT = 0.3f;
        public const float QUALITY_FIT_WEIGHT = 0.7f;
        /// <summary>Surcoût par niveau de décors et d'automatisation (part du coût de base du type)</summary>
        public const float DECOR_COST_PER_LEVEL = 0.12f;
        public const float AUTOMATION_COST_PER_LEVEL = 0.08f;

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
        // PRODUCTION : TROIS AXES DE TRAVAIL ET LIGNES DIRECTRICES (D50)
        // ===================================================================

        /// <summary>
        /// Compétences en POINTS (D58) : SKILL_POINTS_PER_STAFF points sur un axe = un salarié « plein » sur la courbe
        /// (charge 1) ; 130 points = 1,3. Un débutant a environ 100 points répartis sur les trois axes.
        /// </summary>
        public const float SKILL_POINTS_PER_STAFF = 100f;

        /// <summary>
        /// Compétence du fondateur sur chacun des trois axes (points). Au départ, il est le seul salarié :
        /// il passe d'un axe à l'autre selon les besoins. La charge d'un axe = somme des points des salariés affectés / 100.
        /// </summary>
        public const float FOUNDER_SKILL = 100f;

        /// <summary>Charge requise au sommet du profil d'un axe : GUIDELINE_PEAK_BASE à difficulté 1, + GUIDELINE_PEAK_PER_DIFFICULTY par niveau</summary>
        public const float GUIDELINE_PEAK_BASE = 0.9f;
        public const float GUIDELINE_PEAK_PER_DIFFICULTY = 0.45f;

        /// <summary>Largeur (part du projet) du pic de besoin d'un axe : les axes se chevauchent davantage sur un projet technique</summary>
        public const float GUIDELINE_WIDTH_BASE = 0.13f;
        public const float GUIDELINE_WIDTH_PER_DIFFICULTY = 0.03f;

        /// <summary>En dessous de cette charge, l'axe n'a rien à faire (ligne directrice à zéro)</summary>
        public const float GUIDELINE_IDLE = 0.15f;

        /// <summary>Charge requise maximale sur un axe</summary>
        public const float GUIDELINE_MAX_STAFF = 7f;

        /// <summary>Amplitude des variations de la ligne directrice par niveau de difficulté (±)</summary>
        public const float GUIDELINE_NOISE_PER_DIFFICULTY = 0.12f;

        /// <summary>Écart toléré à la ligne directrice (salariés) : dans cette zone, aucun bug et alignement parfait</summary>
        public const float GUIDELINE_TOLERANCE = 0.6f;

        /// <summary>Niveaux de difficulté technique d'un projet (1 = simple, 5 = très technique)</summary>
        public const int MAX_TECH_DIFFICULTY = 5;

        /// <summary>Mois théoriques affichés d'un coup sur les graphiques (abscisse)</summary>
        public const int PLANNING_WINDOW_MONTHS = 6;

        /// <summary>Bugs générés par mois et par salarié en trop au-delà de la tolérance (sur-effectif : défauts de coordination)</summary>
        public const float BUGS_PER_EXTRA_STAFF_MONTH = 0.5f;

        /// <summary>Bugs générés par mois et par salarié manquant au-delà de la tolérance (sous-effectif)</summary>
        public const float BUGS_PER_MISSING_STAFF_MONTH = 0.8f;

        /// <summary>Réduction des bugs par technologie de sécurité ou de freinage appliquée</summary>
        public const float DEFECT_REDUCTION_PER_SAFETY_TECH = 0.1f;

        /// <summary>Réduction maximale des bugs apportée par les technologies</summary>
        public const float MAX_DEFECT_REDUCTION = 0.6f;

        /// <summary>Finitions (projet terminé, pas encore livré) : bugs corrigés par mois et par salarié resté sur le projet</summary>
        public const float BUGS_FIXED_PER_STAFF_MONTH = 0.8f;

        /// <summary>
        /// Peaufinage (D52) : un axe dont l'objectif est atteint peut encore être amélioré un tout petit peu
        /// en y laissant des salariés. Gain de qualité par mois et par unité de charge, qui ralentit à l'approche
        /// du maximum (rendements décroissants) : environ +1,5 % le premier mois avec un salarié moyen.
        /// </summary>
        public const float AXIS_POLISH_RATE = 0.025f;

        /// <summary>Gain de qualité maximal du peaufinage, par axe (3 axes : +9 % au plus)</summary>
        public const float AXIS_POLISH_MAX = 0.03f;

        /// <summary>Série parfaite : durée (mois) à partir de laquelle elle est mise en avant à l'écran</summary>
        public const float PERFECT_STREAK_SHOW = 0.25f;

        /// <summary>Bonus de qualité de la meilleure série parfaite : par mois de série, plafonné</summary>
        public const float STREAK_QUALITY_PER_MONTH = 0.005f;
        public const float STREAK_QUALITY_MAX = 0.02f;

        // ===================================================================
        // SALARIÉS ET RECRUTEMENT (étape 5, D53)
        // ===================================================================

        /// <summary>Effectif maximal du bureau d'études (fondateur compris)</summary>
        public const int MAX_STAFF = 60;

        /// <summary>
        /// Salaire mensuel (€ de 1950) d'un salarié de 100 points au total (débutant), puis x (total / 100) ^ STAFF_SALARY_EXPONENT.
        /// Un chercheur compte RESEARCHER_SALARY_FACTOR x ses points de recherche.
        /// </summary>
        public const float STAFF_SALARY_BASE = 500f;
        public const float STAFF_SALARY_EXPONENT = 1.3f;
        public const float RESEARCHER_SALARY_FACTOR = 1.5f;

        /// <summary>Frais d'embauche (mois de salaire) et indemnité de licenciement (mois de salaire)</summary>
        public const float HIRE_FEE_MONTHS = 1f;
        public const float SEVERANCE_MONTHS = 2f;

        /// <summary>Candidats proposés à chaque renouvellement (tous les CANDIDATES_REFRESH_MONTHS mois), + 1 tous les 2 niveaux de réputation</summary>
        public const int CANDIDATES_BASE = 3;
        public const int CANDIDATES_MAX = 5;
        public const int CANDIDATES_REFRESH_MONTHS = 3;

        /// <summary>
        /// Points totaux d'un candidat concepteur (trois axes) : débutant entre MIN et MAX, + jusqu'à CANDIDATE_REPUTATION_POINTS
        /// selon la réputation (les meilleurs profils viennent aux entreprises réputées)
        /// </summary>
        public const float CANDIDATE_TOTAL_MIN = 90f;
        public const float CANDIDATE_TOTAL_MAX = 130f;
        public const float CANDIDATE_REPUTATION_POINTS = 150f;

        /// <summary>Part des points d'un spécialiste sur sa spécialité</summary>
        public const float CANDIDATE_SPECIALTY_SHARE_MIN = 0.5f;
        public const float CANDIDATE_SPECIALTY_SHARE_MAX = 0.7f;

        /// <summary>Points de recherche d'un candidat chercheur (débutant), + jusqu'à CANDIDATE_REPUTATION_POINTS / 2</summary>
        public const float CANDIDATE_RESEARCH_MIN = 70f;
        public const float CANDIDATE_RESEARCH_MAX = 110f;

        /// <summary>Progression : points gagnés par mois passé sur un axe, gain qui ralentit jusqu'à STAFF_SKILL_MAX points</summary>
        public const float STAFF_XP_PER_MONTH = 3f;
        public const float STAFF_SKILL_MAX = 150f;

        // ===================================================================
        // RESSOURCES HUMAINES : CHERCHEURS, MORAL, FORMATION (D56)
        // ===================================================================

        /// <summary>Part des candidats chercheurs (les autres sont concepteurs)</summary>
        public const float CANDIDATE_RESEARCHER_SHARE = 0.3f;

        /// <summary>Concepteur classé « généraliste » si l'écart entre ses deux meilleurs axes est inférieur à cette part du meilleur</summary>
        public const float GENERALIST_GAP = 0.25f;

        /// <summary>Moral : valeur de départ, base visée, vitesse de rapprochement mensuelle</summary>
        public const float MORALE_START = 70f;
        public const float MORALE_BASE = 62f;
        public const float MORALE_ADJUST_RATE = 0.3f;

        /// <summary>Moral : points par écart de 10 % entre le salaire et le salaire du marché (bornés)</summary>
        public const float MORALE_PER_PAY_10PCT = 8f;
        public const float MORALE_PAY_MAX = 30f;

        /// <summary>Moral : ennui après MORALE_IDLE_GRACE mois sans travail, puis -MORALE_IDLE_PER_MONTH par mois (borné)</summary>
        public const int MORALE_IDLE_GRACE = 2;
        public const float MORALE_IDLE_PER_MONTH = 4f;
        public const float MORALE_IDLE_MAX = 25f;

        /// <summary>Moral : bonus immédiat d'une augmentation, d'une formation, d'une belle livraison</summary>
        public const float MORALE_RAISE_BONUS = 15f;
        public const float MORALE_TRAINING_BONUS = 10f;
        public const float MORALE_SUCCESS_BONUS = 6f;

        /// <summary>Productivité selon le moral : de PRODUCTIVITY_MIN (moral 0) à PRODUCTIVITY_MAX (moral 100)</summary>
        public const float PRODUCTIVITY_MIN = 0.75f;
        public const float PRODUCTIVITY_MAX = 1.1f;

        /// <summary>Démission possible sous ce moral (probabilité mensuelle)</summary>
        public const float MORALE_QUIT_THRESHOLD = 25f;
        public const float MORALE_QUIT_CHANCE = 0.08f;

        /// <summary>Augmentation proposée (part du salaire)</summary>
        public const float RAISE_RATE = 0.1f;

        /// <summary>Formation : coût (€ de 1950), durée (mois, salarié indisponible), gain de compétence</summary>
        public const float TRAINING_COST = 1500f;
        public const int TRAINING_MONTHS = 2;
        public const float TRAINING_SKILL_GAIN = 20f;

        // ===================================================================
        // RECHERCHE : LABORATOIRE ET CENTRES EXTERNES (D57)
        // ===================================================================

        /// <summary>Les durées des données (mois) correspondent à cette équipe de référence (chercheurs de 100 points)</summary>
        public const float RESEARCH_REFERENCE_TEAM = 2f;

        /// <summary>Laboratoire interne : part du coût de recherche payée (matériel, prototypes ; les salaires sont déjà payés)</summary>
        public const float RESEARCH_INTERNAL_COST_SHARE = 0.5f;

        /// <summary>Gain de compétence d'un chercheur par mois de recherche</summary>
        public const float RESEARCH_XP_PER_MONTH = 2f;

        /// <summary>Redevance par brevet de la concurrence exploité par un type d'attraction (part des honoraires), et plafond</summary>
        public const float RIDE_ROYALTY_RATE = 0.05f;
        public const float RIDE_ROYALTY_MAX = 0.25f;

        /// <summary>Projet sur fonds propres : la redevance porte sur cette part du coût de construction</summary>
        public const float RIDE_ROYALTY_BASE_SHARE = 0.2f;

        // ===================================================================
        // CONTRATS PAR TYPE D'ATTRACTION (D55)
        // ===================================================================

        /// <summary>Part des contrats limités aux types d'attractions déjà maîtrisés par le joueur</summary>
        public const float CONTRACT_UNLOCKED_SHARE = 0.25f;

        // ===================================================================
        // SAUVEGARDE (étape 4, D54)
        // ===================================================================

        /// <summary>Sauvegarde automatique tous les N mois de jeu (et en quittant, en revenant à l'accueil)</summary>
        public const int AUTOSAVE_EVERY_MONTHS = 3;

        /// <summary>Version du format de sauvegarde (à incrémenter si le format change)</summary>
        public const int SAVE_VERSION = 2;

        // ===================================================================
        // PRODUCTION (suite) : QUALITÉ ET PHASES
        // ===================================================================

        /// <summary>Qualité finale = qualité du plan x (ALIGNMENT_QUALITY_FLOOR + (1 - plancher) x alignement) + finitions - bugs</summary>
        public const float ALIGNMENT_QUALITY_FLOOR = 0.6f;

        /// <summary>Perte de qualité par bug restant à la livraison</summary>
        public const float DEFECT_QUALITY_PENALTY = 0.04f;

        /// <summary>Phases affichées selon l'avancement : Plans jusqu'à cette part, Essais à partir de TEST_PHASE_START</summary>
        public const float DESIGN_PHASE_SHARE = 0.25f;
        public const float TEST_PHASE_START = 0.8f;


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
