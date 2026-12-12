using System;

namespace CoasterInc
{
    /// <summary>Domaine d'un brevet (découverte généraliste)</summary>
    public enum PatentField
    {
        Materials,      // Matériaux
        Mechanics,      // Mécanique
        Electronics,    // Électronique
        Computing,      // Informatique
        Hydraulics      // Hydraulique
    }

    /// <summary>
    /// Type de montagne russe
    /// </summary>
    public enum CoasterType
    {
        Wooden,          // Montagnes russes en bois
        Steel,           // Montagnes russes en acier
        Inverted,        // Inversé (passagers suspendus)
        Launched,        // Propulsion magnétique/hydraulique
        Flying,          // Positions couchées
        Spinning,        // Wagons qui tournent
        Dive,            // Chute verticale
        Wing,            // Passagers sur les côtés
        Hybrid,          // Bois + acier
        Bobsled,         // Type luge
        WildMouse,       // Virages serrés, petits wagons
        Other            // Attraction qui n'est pas un coaster (manège, roue, parcours scénique...) : options de coaster exclues
    }

    /// <summary>
    /// Catégorie de technologie déblocable
    /// </summary>
    public enum TechnologyCategory
    {
        Speed,           // Vitesses autorisées
        Track,           // Types de rails
        Restraint,       // Systèmes d'attache
        Launch,          // Systèmes de propulsion
        Braking,         // Systèmes de freinage
        Element,         // Éléments de circuit (loops, rolls...)
        Train,           // Conception des trains
        Capacity,        // Optimisation capacité
        Safety,          // Sécurité et certification
        Marketing,       // Compétences de vente/marketing
        Structure,       // Charpentes, tours et grandes roues
        Water,           // Canaux, bassins, bateaux
        Show,            // Effets, animatronique, projection
        Control          // Vérins, plates-formes, robots, guidage
    }

    /// <summary>
    /// Niveau de difficulté d'une technologie
    /// </summary>
    public enum TechnologyDifficulty
    {
        Basic,           // Facile à débloquer
        Intermediate,    // Difficulté moyenne
        Advanced,        // Difficile
        Expert           // Très difficile, nécessite prérequis
    }

    /// <summary>
    /// Type d'événement historique
    /// </summary>
    public enum EventType
    {
        TechnologyUnlock,    // Nouvelle technologie disponible
        MarketCrisis,        // Crise économique
        CompetitorAction,    // Action d'un concurrent
        CelebrityVisit,      // Visite de célébrité
        Accident,            // Accident dans l'industrie
        Weather,             // Événement météo extrême
        Regulation,          // Nouvelle réglementation
        ParkOpening,         // Ouverture d'un parc concurrent
        Award,               // Prix de l'industrie
        Patent              // Brevet disponible
    }

    /// <summary>
    /// Gravité d'un événement
    /// </summary>
    public enum EventSeverity
    {
        Positive,        // Bon pour le joueur
        Neutral,         // Ni bon ni mauvais
        Negative,        // Mauvais pour le joueur
        Critical         // Très mauvais, impact majeur
    }

    /// <summary>
    /// Type de contrat disponible
    /// </summary>
    public enum ContractType
    {
        BidContract,         // Appel d'offres (compétition)
        DirectOrder,         // Commande directe
        Partnership,         // Partenariat long terme
        FairPresentation,    // Présentation en fête foraine
        License             // Licence de reproduction
    }

    /// <summary>
    /// Statut d'un contrat
    /// </summary>
    public enum ContractStatus
    {
        Available,       // Disponible à la soumission
        Pending,         // En cours d'évaluation
        Won,             // Remporté par le joueur
        Lost,            // Perdu au profit d'un concurrent
        InProgress,      // En cours de réalisation
        Completed,       // Terminé avec succès
        Failed,          // Échoué
        Expired          // Offre non acceptée à temps
    }

    /// <summary>
    /// Type d'employé
    /// </summary>
    public enum EmployeeRole
    {
        Engineer,            // Ingénieur (conception)
        Researcher,          // Chercheur (R&D)
        Marketer,            // Commercial/Marketing
        ProjectManager,      // Chef de projet
        Accountant,          // Comptable
        Designer            // Designer créatif
    }

    /// <summary>
    /// Niveau de compétence d'un employé
    /// </summary>
    public enum SkillLevel
    {
        Trainee,         // Stagiaire (1-2)
        Junior,          // Junior (3-4)
        Intermediate,    // Intermédiaire (5-6)
        Senior,          // Senior (7-8)
        Expert          // Expert (9-10)
    }

    /// <summary>
    /// Type de parc d'attractions
    /// </summary>
    public enum ParkType
    {
        Small,               // Petit parc local
        Regional,            // Parc régional
        National,            // Parc national
        International,       // Parc international (destination)
        ThemePark,           // Parc thématique
        WaterPark           // Parc aquatique
    }

    /// <summary>
    /// Statut d'un parc
    /// </summary>
    public enum ParkStatus
    {
        Planning,        // En planification
        Construction,    // En construction
        Open,            // Ouvert
        Seasonal,        // Ouvert saisonnièrement
        Renovation,      // En rénovation
        Closed          // Fermé
    }

    /// <summary>
    /// Type d'infrastructure de parc
    /// </summary>
    public enum ParkFacility
    {
        Parking,         // Parking
        Hotel,           // Hôtel
        Restaurant,      // Restaurant
        Shop,            // Boutique
        Entertainment,   // Spectacle/Animation
        Transport       // Transport interne
    }

    /// <summary>
    /// Thématique de zone dans un parc
    /// </summary>
    public enum ParkTheme
    {
        None,            // Pas de thème
        Western,         // Far West
        SciFi,           // Science-fiction
        Fantasy,         // Fantastique
        Historical,      // Historique
        Adventure,       // Aventure
        Cartoon,         // Dessins animés
        Horror,          // Horreur
        Nature,          // Nature/Animaux
        Medieval,        // Médiéval
        Futuristic      // Futuriste
    }

    /// <summary>
    /// Type de concurrent (entreprise rivale)
    /// </summary>
    public enum CompetitorType
    {
        Manufacturer,    // Fabricant de coasters (Vekoma, B&M...)
        ParkOperator    // Opérateur de parcs (Disney, Universal...)
    }

    /// <summary>
    /// Tendance du marché
    /// </summary>
    public enum MarketTrend
    {
        Rising,          // En hausse
        Stable,          // Stable
        Declining,       // En baisse
        Boom,            // Explosion de popularité
        Crash           // Effondrement
    }

    /// <summary>
    /// Saison (pour événements et parcs)
    /// </summary>
    public enum Season
    {
        Spring,          // Printemps
        Summer,          // Été
        Autumn,          // Automne
        Winter          // Hiver
    }

    /// <summary>
    /// Région géographique
    /// </summary>
    public enum Region
    {
        NorthAmerica,        // Amérique du Nord
        SouthAmerica,        // Amérique du Sud
        Europe,              // Europe
        Asia,                // Asie
        Africa,              // Afrique
        Oceania,             // Océanie
        MiddleEast          // Moyen-Orient
    }

    /// <summary>
    /// Type de partenariat avec une marque
    /// </summary>
    public enum BrandPartnership
    {
        None,            // Pas de partenariat
        Licensed,        // Licence (ex: Marvel)
        Sponsored,       // Sponsorisé
        CoMarketing     // Co-marketing
    }

    /// <summary>
    /// Difficulté du jeu
    /// </summary>
    public enum GameDifficulty
    {
        Easy,            // Facile (plus d'argent, moins de concurrence)
        Normal,          // Normal (équilibré)
        Hard,            // Difficile (moins d'argent, plus de concurrence)
        Expert          // Expert (mode réaliste, très difficile)
    }

    /// <summary>
    /// Type de notification
    /// </summary>
    public enum NotificationType
    {
        Info,            // Information
        Success,         // Succès
        Warning,         // Avertissement
        Error,           // Erreur
        Achievement     // Déblocage d'achievement
    }

    /// <summary>
    /// Priorité d'une notification
    /// </summary>
    public enum NotificationPriority
    {
        Low,             // Basse (toast simple)
        Medium,          // Moyenne (notification standard)
        High,            // Haute (popup)
        Critical        // Critique (bloque le jeu)
    }

    /// <summary>
    /// Type de statistique trackée
    /// </summary>
    public enum StatisticType
    {
        CoastersBuilt,           // Nombre de coasters construits
        TotalRevenue,            // Revenus totaux
        ParksOpened,             // Parcs ouverts
        TechnologiesUnlocked,    // Technologies débloquées
        ContractsWon,            // Contrats remportés
        EmployeesHired,          // Employés embauchés
        AwardsWon,               // Prix remportés
        YearsPlayed             // Années jouées
    }

    /// <summary>
    /// Type de sauvegarde
    /// </summary>
    public enum SaveType
    {
        AutoSave,        // Sauvegarde automatique
        Manual,          // Sauvegarde manuelle
        QuickSave,       // Sauvegarde rapide
        Cloud           // Sauvegarde cloud
    }

    /// <summary>
    /// Flags de paramètres de coaster (combinables)
    /// </summary>
    [Flags]
    public enum CoasterFeatures
    {
        None = 0,
        Inversions = 1 << 0,         // A des inversions (1)
        Water = 1 << 1,              // Effets d'eau (2)
        Dark = 1 << 2,               // Circuit dans le noir (4)
        VR = 1 << 3,                 // Compatible VR (8)
        Interactive = 1 << 4,        // Éléments interactifs (16)
        Themed = 1 << 5,             // Fortement thématisé (32)
        Launched = 1 << 6,           // Propulsion launch (64)
        HighSpeed = 1 << 7,          // Très grande vitesse (128)
        Extreme = 1 << 8            // Sensations extrêmes (256)
    }

    /// <summary>Phase d'un projet de construction</summary>
    public enum ProjectPhase
    {
        Design,         // bureau d'études : plans
        Construction,   // chantier
        Testing,        // essais et réglages : les défauts sont corrigés
        Finishing       // construction terminée, en attente de livraison : finitions (défauts corrigés, quelques points)
    }

    /// <summary>Axe de travail d'un projet : chacun a sa ligne directrice (salariés requis) et ses salariés affectés</summary>
    public enum ProductionAxis
    {
        Engineering,    // Ingénierie et structure
        Theming,        // Thématisation et décors
        Safety          // Sécurité et automatisation
    }
}
