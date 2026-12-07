# Structure de Dossiers - Coaster Inc (Unity)

## 📁 Organisation Recommandée

```
Assets/
├── _Project/                           # Tous les assets du projet
│   │
│   ├── Scripts/
│   │   ├── Core/                       # Scripts fondamentaux
│   │   │   ├── GameManager.cs
│   │   │   ├── TimeManager.cs
│   │   │   └── EventManager.cs
│   │   │
│   │   ├── Data/                       # ScriptableObjects
│   │   │   ├── Coasters/
│   │   │   │   ├── CoasterData.cs
│   │   │   │   └── CoasterTypeData.cs
│   │   │   ├── Technologies/
│   │   │   │   └── TechnologyData.cs
│   │   │   ├── Events/
│   │   │   │   └── HistoricalEventData.cs
│   │   │   ├── Parks/
│   │   │   │   └── ParkData.cs
│   │   │   └── Companies/
│   │   │       └── CompanyData.cs
│   │   │
│   │   ├── Managers/                   # Logique métier
│   │   │   ├── CoasterManager.cs
│   │   │   ├── TechnologyManager.cs
│   │   │   ├── FinanceManager.cs
│   │   │   ├── ReputationManager.cs
│   │   │   ├── EmployeeManager.cs
│   │   │   └── ParkManager.cs
│   │   │
│   │   ├── Systems/                    # Systèmes spécialisés
│   │   │   ├── CalculationSystem.cs
│   │   │   ├── ContractSystem.cs
│   │   │   ├── RandomEventSystem.cs
│   │   │   ├── CompetitionSystem.cs
│   │   │   └── MarketTrendSystem.cs
│   │   │
│   │   ├── UI/                         # Contrôleurs UI
│   │   │   ├── Controllers/
│   │   │   │   ├── DashboardController.cs
│   │   │   │   ├── CoasterDesignController.cs
│   │   │   │   ├── TechTreeController.cs
│   │   │   │   └── ParkManagementController.cs
│   │   │   ├── Panels/
│   │   │   │   └── BasePanel.cs
│   │   │   └── Elements/
│   │   │       └── UIElement.cs
│   │   │
│   │   ├── Save/                       # Système de sauvegarde
│   │   │   ├── SaveManager.cs
│   │   │   ├── SaveData.cs
│   │   │   └── CloudSaveHandler.cs
│   │   │
│   │   └── Utils/                      # Utilitaires
│   │       ├── Enums.cs
│   │       ├── Constants.cs
│   │       └── Extensions.cs
│   │
│   ├── ScriptableObjects/              # Instances de données
│   │   ├── Coasters/
│   │   │   ├── Wooden/
│   │   │   ├── Steel/
│   │   │   ├── Inverted/
│   │   │   └── Launched/
│   │   ├── Technologies/
│   │   │   ├── 1950s/
│   │   │   ├── 1960s/
│   │   │   └── ...
│   │   ├── Events/
│   │   │   └── Historical/
│   │   └── Companies/
│   │       └── Competitors/
│   │
│   ├── Prefabs/                        # Prefabs Unity
│   │   ├── UI/
│   │   └── Managers/
│   │
│   ├── Scenes/                         # Scènes Unity
│   │   ├── _Boot.unity                 # Scene de démarrage
│   │   ├── MainMenu.unity
│   │   ├── Gameplay.unity
│   │   └── Test/                       # Scènes de test
│   │
│   ├── Resources/                      # Assets chargés dynamiquement
│   │   └── Data/
│   │
│   ├── StreamingAssets/                # Fichiers JSON/CSV
│   │   ├── Database/
│   │   │   ├── coasters.json
│   │   │   ├── technologies.json
│   │   │   ├── events.json
│   │   │   └── timeline.json
│   │   └── Localization/
│   │
│   └── Art/                            # Assets visuels
│       ├── UI/
│       │   ├── Icons/
│       │   ├── Backgrounds/
│       │   └── Sprites/
│       └── Fonts/
│
├── Plugins/                            # Plugins tiers
└── Settings/                           # Paramètres Unity

```

## 🎯 Conventions de Nommage

### Scripts
- **Managers** : `[Nom]Manager.cs` (ex: `CoasterManager.cs`)
- **Systems** : `[Nom]System.cs` (ex: `CalculationSystem.cs`)
- **Data** : `[Nom]Data.cs` (ex: `CoasterData.cs`)
- **Controllers** : `[Nom]Controller.cs` (ex: `DashboardController.cs`)
- **UI Panels** : `[Nom]Panel.cs` (ex: `CoasterDesignPanel.cs`)

### ScriptableObjects (Instances)
- **Coasters** : `Coaster_[Type]_[Nom].asset` (ex: `Coaster_Wooden_Classic.asset`)
- **Technologies** : `Tech_[Catégorie]_[Nom].asset` (ex: `Tech_Launch_LSM.asset`)
- **Events** : `Event_[Année]_[Nom].asset` (ex: `Event_1955_DisneylandOpening.asset`)

### Scenes
- **Main scenes** : PascalCase (ex: `MainMenu.unity`)
- **Test scenes** : `Test_[Feature].unity` (ex: `Test_CoasterDesign.unity`)

## 📝 Notes Importantes

### Data vs Resources vs StreamingAssets

- **ScriptableObjects/** : Données éditées dans Unity Editor (types, templates)
- **Resources/** : Assets chargés dynamiquement via `Resources.Load()`
- **StreamingAssets/** : Fichiers JSON/CSV bruts (timeline historique, localization)

### Architecture Pattern

Nous utilisons une architecture **MVC-like** adaptée à Unity :
- **Model** = ScriptableObjects (Data)
- **Controller** = Managers + Systems (Logic)
- **View** = UI Controllers (Presentation)

### Singleton Pattern

Les Managers utilisent le pattern Singleton pour un accès global :
```csharp
public class CoasterManager : MonoBehaviour
{
    public static CoasterManager Instance { get; private set; }
    
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }
}
```

## 🚀 Prochaine Étape

Créer les scripts de base en suivant cette structure !
