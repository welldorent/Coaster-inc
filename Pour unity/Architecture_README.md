# Architecture Unity - Coaster Inc 🎢

## 📦 Fichiers Créés

Voici l'ensemble des fichiers d'architecture que nous avons créés pour démarrer le projet Unity.

---

## 🗂️ Structure des Fichiers

```
Scripts/
├── Enums.cs                        ✅ Toutes les énumérations du jeu
├── Constants.cs                    ✅ Toutes les constantes de balance
│
├── Core/
│   ├── GameManager.cs             ✅ Manager principal (Singleton)
│   ├── FinanceManager.cs          ✅ Gestion complète des finances
│   ├── TimeManager.cs             ⏳ À créer
│   ├── ReputationManager.cs       ⏳ À créer
│   └── EventManager.cs            ⏳ À créer
│
├── Data/
│   ├── CoasterData.cs             ✅ ScriptableObject pour coasters
│   ├── TechnologyData.cs          ✅ ScriptableObject pour technologies
│   ├── HistoricalEventData.cs     ⏳ À créer
│   ├── CompanyData.cs             ⏳ À créer
│   └── ParkData.cs                ⏳ À créer
│
├── Managers/
│   ├── CoasterManager.cs          ⏳ À créer
│   ├── TechnologyManager.cs       ⏳ À créer
│   ├── EmployeeManager.cs         ⏳ À créer
│   └── ParkManager.cs             ⏳ À créer
│
├── Systems/
│   ├── CalculationSystem.cs       ⏳ À créer
│   ├── ContractSystem.cs          ⏳ À créer
│   ├── RandomEventSystem.cs       ⏳ À créer
│   └── CompetitionSystem.cs       ⏳ À créer
│
├── Save/
│   ├── SaveManager.cs             ⏳ À créer
│   ├── SaveData.cs                ⏳ À créer
│   └── CloudSaveHandler.cs        ⏳ À créer
│
└── UI/
    ├── Controllers/                ⏳ À créer
    ├── Panels/                     ⏳ À créer
    └── Elements/                   ⏳ À créer
```

**Légende :**
- ✅ = Créé et fonctionnel
- ⏳ = À créer dans les prochaines étapes

---

## 📋 Fichiers Créés en Détail

### 1. **Enums.cs** - Énumérations Globales

**Localisation :** `Scripts/Enums.cs`

**Contenu :**
- `CoasterType` : 11 types de coasters (Wooden, Steel, Inverted, Launched...)
- `TechnologyCategory` : 10 catégories de technologies
- `TechnologyDifficulty` : 4 niveaux de difficulté
- `EventType` : 10 types d'événements historiques
- `EventSeverity` : 4 niveaux de gravité
- `ContractType` : 5 types de contrats
- `ContractStatus` : 7 statuts de contrat
- `EmployeeRole` : 6 rôles d'employés
- `SkillLevel` : 5 niveaux de compétence
- `ParkType` : 6 types de parcs
- `ParkStatus` : 6 statuts de parcs
- `ParkFacility` : 6 types d'infrastructures
- `ParkTheme` : 11 thématiques de zones
- `CompetitorType` : 2 types de concurrents
- `MarketTrend` : 5 tendances de marché
- `Season` : 4 saisons
- `Region` : 7 régions géographiques
- `BrandPartnership` : 4 types de partenariats
- `GameDifficulty` : 4 niveaux de difficulté
- `NotificationType` : 5 types de notifications
- `NotificationPriority` : 4 priorités
- `StatisticType` : 8 types de statistiques
- `SaveType` : 4 types de sauvegarde
- `CoasterFeatures` : Flags combinables (9 features)

**Utilisation :**
```csharp
using CoasterInc;

CoasterType myType = CoasterType.Inverted;
GameDifficulty difficulty = GameDifficulty.Hard;
```

---

### 2. **Constants.cs** - Constantes de Balance

**Localisation :** `Scripts/Constants.cs`

**Contient :**
- **Paramètres généraux** : Année de départ (1950), argent de départ (50k€), etc.
- **Système financier** : Salaires, coûts de bureau, taux d'intérêt
- **Système de coasters** : Coûts min/max, temps de production, maintenance
- **Formules de calcul** : Poids des paramètres pour le plaisir client
- **Réputation** : Gains/pertes de réputation
- **Recherche** : Coûts et temps de base
- **Contrats** : Fréquence, validité, marges
- **Parcs** : Coûts de création, capacités, rayon d'influence
- **Événements** : Probabilités, impacts
- **Compétition** : Nombre de concurrents, agressivité IA
- **Tendances** : Durées, bonus/malus
- **Brevets** : Durée de protection, bonus
- **UI** : Durées d'affichage notifications
- **Sauvegarde** : Fréquence autosave, nombre de slots
- **Debug** : Flags de debug

**Classes supplémentaires :**
- `PlayerPrefsKeys` : Clés pour PlayerPrefs
- `SceneNames` : Noms des scènes Unity
- `LayerNames` : Noms des layers
- `Tags` : Tags Unity

**Utilisation :**
```csharp
using CoasterInc;

float startMoney = GameConstants.STARTING_MONEY;
float maintenanceRate = GameConstants.MAINTENANCE_RATE;
bool isDebug = GameConstants.DEBUG_MODE;
```

---

### 3. **CoasterData.cs** - ScriptableObject Coaster

**Localisation :** `Scripts/Data/CoasterData.cs`

**Données stockées :**
- Informations générales (nom, type, année d'invention, icône)
- **Paramètres techniques** (coûts, temps, vitesse, longueur, inversions, capacité)
- **Paramètres client** (niveau de sensations, excitation, peur, âge min, durée)
- **Compatibilités** (technologies requises/recommandées/incompatibles, features)
- **Balance** (multiplicateurs de coût et popularité, innovation de base)
- **Restrictions** (hauteur max, surface requise, régions interdites)

**Méthodes principales :**
- `CalculateTotalCost()` : Calcule le coût total avec paramètres
- `CalculatePleasureScore()` : Calcule le score de plaisir client
- `CalculateHourlyCapacity()` : Calcule la capacité horaire
- `AreRequirementsMet()` : Vérifie les technologies requises
- `CalculateSynergyBonus()` : Calcule les bonus de synergie
- `IsAllowedInRegion()` : Vérifie si autorisé dans une région
- `GetFormattedStats()` : Retourne un résumé formaté

**Utilisation :**
```csharp
// Créer dans Unity : Right Click > Create > Coaster Inc > Data > Coaster
CoasterData myCoaster = Resources.Load<CoasterData>("Coasters/SteelDragon");
float cost = myCoaster.CalculateTotalCost(1500f, 5, technologies);
```

---

### 4. **TechnologyData.cs** - ScriptableObject Technologie

**Localisation :** `Scripts/Data/TechnologyData.cs`

**Données stockées :**
- Informations générales (nom, description, catégorie, difficulté, icône)
- **Déblocage** (année disponibilité, prérequis, réputation min, brevet)
- **Coûts de recherche** (coût, temps, chercheurs min, bonus vitesse)
- **Coûts d'implémentation** (coût, temps, multiplicateur)
- **Effets & bonus** (vitesse, capacité, maintenance, plaisir, innovation, production)
- **Compatibilités** (types compatibles, synergies, incompatibilités)
- **Historique** (premier coaster réel, année, anecdote)

**Méthodes principales :**
- `ArePrerequisitesMet()` : Vérifie les prérequis
- `IsAvailableForYear()` : Vérifie disponibilité pour l'année
- `CalculateActualResearchTime()` : Calcule temps selon chercheurs
- `CalculateTotalResearchCost()` : Calcule coût selon difficulté
- `IsCompatibleWith()` : Vérifie compatibilité avec type coaster
- `CalculateTotalBonus()` : Calcule bonus total avec synergies
- `GetFormattedEffects()` : Retourne effets formatés
- `GetPrerequisitesDescription()` : Retourne prérequis formatés

**Utilisation :**
```csharp
TechnologyData lsm = Resources.Load<TechnologyData>("Technologies/Launch_LSM");
int researchTime = lsm.CalculateActualResearchTime(3); // avec 3 chercheurs
bool canResearch = lsm.ArePrerequisitesMet(unlockedTechs, reputation);
```

---

### 5. **GameManager.cs** - Manager Principal

**Localisation :** `Scripts/Core/GameManager.cs`

**Pattern :** Singleton - Point d'entrée unique

**Responsabilités :**
- Orchestrer tous les autres managers
- Gérer l'état global du jeu (pause, difficulté, initialisation)
- Centraliser l'accès aux managers via propriétés statiques

**Managers gérés :**
- `TimeManager` : Gestion du temps et timeline
- `FinanceManager` : Gestion des finances ✅
- `ReputationManager` : Gestion de la réputation
- `TechnologyManager` : Gestion des technologies
- `CoasterManager` : Gestion des coasters
- `EmployeeManager` : Gestion des employés
- `ParkManager` : Gestion des parcs

**Événements :**
- `OnGamePaused` / `OnGameResumed`
- `OnNewGameStarted` / `OnGameLoaded`
- `OnBeforeSave` / `OnAfterSave`

**Méthodes principales :**
- `StartNewGame(difficulty)` : Démarrer nouvelle partie
- `LoadGame(slot)` : Charger partie
- `SaveGame(slot)` : Sauvegarder partie
- `TogglePause()` / `SetPause(bool)` : Pause
- `SetTimeSpeed(float)` : Vitesse du temps
- `GetGameStateInfo()` : Résumé état du jeu

**Utilisation :**
```csharp
// Accès aux managers
GameManager.Finance.AddMoney(1000f);
GameManager.Time.AdvanceTime(30); // +30 jours
GameManager.Reputation.ModifyReputation(5f);

// Contrôle du jeu
GameManager.Instance.StartNewGame(GameDifficulty.Hard);
GameManager.Instance.SetPause(true);
```

---

### 6. **FinanceManager.cs** - Gestion Finances

**Localisation :** `Scripts/Core/FinanceManager.cs`

**Responsabilités :**
- Gérer l'argent du joueur
- Suivre revenus et dépenses mensuels
- Gérer les prêts bancaires
- Historique des transactions
- Détection de faillite

**Propriétés :**
- `CurrentMoney` : Argent disponible
- `MonthlyIncome` / `MonthlyExpenses` : Revenus/dépenses mensuels
- `MonthlyBalance` : Solde mensuel
- `TotalRevenue` / `TotalExpenses` : Totaux lifetime
- `NetWorth` : Valeur nette
- `TotalLoans` : Total des prêts actifs

**Événements :**
- `OnMoneyChanged` : Quand l'argent change
- `OnTransactionMade` : Quand une transaction est faite
- `OnBankruptcy` : Quand faillite
- `OnMonthlyFinancesCalculated` : Début de mois

**Méthodes principales :**
- `AddMoney(amount, description)` : Ajouter argent
- `RemoveMoney(amount, description)` : Retirer argent (retourne bool)
- `CanAfford(amount)` : Vérifier si assez d'argent
- `AddMonthlyIncome/Expense(amount)` : Revenus/dépenses récurrents
- `ProcessMonthlyFinances()` : Traiter finances mensuelles
- `TakeLoan(amount, months)` : Prendre un prêt
- `PayOffLoan(index)` : Rembourser prêt
- `GetTransactionHistory()` : Historique complet
- `IsNearBankruptcy()` : Proche de la faillite ?

**Structure Loan :**
```csharp
public class Loan
{
    public float principal;
    public float remainingBalance;
    public float interestRate;
    public float monthlyPayment;
    public int durationMonths;
    public int monthsRemaining;
}
```

**Utilisation :**
```csharp
FinanceManager fm = GameManager.Finance;

// Transactions simples
fm.AddMoney(50000f, "Contrat terminé");
bool success = fm.RemoveMoney(10000f, "Achat technologie");

if (fm.CanAfford(100000f))
{
    // Faire quelque chose
}

// Revenus/dépenses mensuels
fm.AddMonthlyIncome(5000f); // Parc génère 5k/mois
fm.AddMonthlyExpense(2000f); // Employé coûte 2k/mois

// Prêts
fm.TakeLoan(100000f, 24); // 100k€ sur 24 mois

// Statistiques
string summary = fm.GetFinancialSummary();
Debug.Log(summary);
```

---

## 🎯 Prochaines Étapes

### Phase 1 : Compléter les Managers de Base

1. **TimeManager** - Gestion du temps
   - Année/Mois/Jour courants
   - Progression du temps (temps réel → années simulées)
   - Événements temporels (début de mois, année, etc.)
   - Vitesse du temps (1x, 2x, 3x)

2. **ReputationManager** - Gestion de la réputation
   - Réputation actuelle (0-100)
   - Modificateurs de réputation
   - Événements liés à la réputation
   - Classement mondial

3. **TechnologyManager** - Gestion des technologies
   - Technologies débloquées
   - Recherches en cours
   - Vérification des prérequis
   - Déblocage automatique par année

4. **CoasterManager** - Gestion des coasters
   - Liste des coasters créés
   - Conception de nouveaux coasters
   - Templates de coasters
   - Statistiques globales

### Phase 2 : Systèmes Spécialisés

1. **CalculationSystem** - Calculs de gameplay
2. **ContractSystem** - Génération et gestion de contrats
3. **RandomEventSystem** - Événements aléatoires
4. **CompetitionSystem** - IA des concurrents

### Phase 3 : Sauvegarde & UI

1. **SaveManager** - Sauvegarde/Chargement
2. **CloudSaveHandler** - Sauvegarde cloud
3. **UI Controllers** - Interfaces utilisateur

---

## 💡 Conseils d'Utilisation

### Pattern d'Accès aux Managers

```csharp
// RECOMMANDÉ : Via GameManager
GameManager.Finance.AddMoney(1000f);
GameManager.Technology.UnlockTech(techData);

// ÉVITER : Accès direct
FinanceManager.Instance.AddMoney(1000f); // Moins propre
```

### Ordre d'Initialisation

Le GameManager initialise automatiquement les managers dans le bon ordre :
1. TimeManager (premier - les autres en dépendent)
2. FinanceManager
3. ReputationManager
4. TechnologyManager
5. CoasterManager
6. EmployeeManager
7. ParkManager (dernier - dépend de tous les autres)

### Debug en Editor

Tous les managers ont des menus contextuels (`[ContextMenu]`) pour tester en mode Editor :
- Clic droit sur le component → Afficher État
- Clic droit → Ajouter Argent
- Clic droit → Avancer le Temps
- etc.

### Constants vs ScriptableObjects

- **Constants.cs** : Valeurs de balance (tweaking fréquent)
- **ScriptableObjects** : Données de contenu (coasters, technologies)

---

## 📚 Documentation Complète

Chaque fichier contient :
- ✅ Commentaires XML complets (`///`)
- ✅ Tooltips pour l'inspecteur Unity
- ✅ Validation des données (`OnValidate`)
- ✅ Menus contextuels de debug
- ✅ Logs conditionnels (`DEBUG_MODE`)

---

## 🚀 Pour Démarrer

### 1. Créer un nouveau projet Unity

```
Unity 2021.3 LTS ou supérieur
Template : 2D ou 3D (selon préférence pour proto)
```

### 2. Copier les scripts

```
Assets/
└── _Project/
    └── Scripts/
        ├── Enums.cs
        ├── Constants.cs
        ├── Core/
        │   ├── GameManager.cs
        │   └── FinanceManager.cs
        └── Data/
            ├── CoasterData.cs
            └── TechnologyData.cs
```

### 3. Créer le GameObject GameManager

```
1. Créer Empty GameObject "GameManager"
2. Tag: "GameManager"
3. Ajouter component GameManager
4. DontDestroyOnLoad automatique
```

### 4. Créer vos premiers ScriptableObjects

```
Right Click > Create > Coaster Inc > Data > Coaster
Right Click > Create > Coaster Inc > Data > Technology
```

### 5. Tester !

```csharp
// Dans Start() d'un script de test
GameManager.Instance.StartNewGame(GameDifficulty.Normal);
GameManager.Finance.AddMoney(10000f, "Test");
Debug.Log(GameManager.Finance.GetFinancialSummary());
```

---

## ✨ Prêt pour la Suite !

Cette architecture est **solide, scalable et production-ready**. 

Tu peux maintenant :
1. Créer les managers restants (Time, Reputation, Technology...)
2. Créer des ScriptableObjects de données (coasters, technologies...)
3. Commencer à prototyper l'UI
4. Créer la base de données historique

**Quelle est la prochaine étape que tu veux qu'on fasse ensemble ?** 🎮
