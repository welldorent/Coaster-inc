# Coaster Inc — Document de passation pour Claude Code

> **À lire en premier.** Ce document est la seule source de contexte sur le projet. Il rassemble le cahier des charges, le GDD, les deux sessions de travail menées dans le Projet claude.ai « Coaster Inc » (1er février 2026 et 5–6 avril 2026), le code produit, les décisions et les problèmes rencontrés.
>
> Rédigé le 7 décembre 2026. **Attention : aucune session n'a eu lieu entre le 6 avril et le 7 décembre 2026.** Arnaud a pu modifier le projet seul pendant ces huit mois. Avant toute modification, **vérifie l'état réel du code** dans le projet Unity et dans le repo Git (voir § 9, tâche P0-1).
>
> Les éléments marqués **[À VÉRIFIER]** n'ont pas pu être confirmés à partir des conversations.
>
> **Mise à jour du 7 décembre 2026 (première session Claude Code)** : l'état des lieux P0-1 a été fait. Le code n'a **pas changé depuis le 7 avril 2026**. Les points vérifiés sont marqués **[VÉRIFIÉ 07/12]** ; le détail et les nouvelles trouvailles sont au **§ 12**. Ce paragraphe et le § 12 priment sur le reste du document en cas de contradiction.

---

## Sommaire

1. [Qui est Arnaud et comment travailler avec lui](#1-qui-est-arnaud-et-comment-travailler-avec-lui)
2. [Vision du jeu et objectifs](#2-vision-du-jeu-et-objectifs)
3. [Environnement technique et organisation des dossiers](#3-environnement-technique-et-organisation-des-dossiers)
4. [Architecture du code](#4-architecture-du-code)
5. [Rôle détaillé de chaque script](#5-rôle-détaillé-de-chaque-script)
6. [Conventions de code](#6-conventions-de-code)
7. [Décisions prises et pourquoi](#7-décisions-prises-et-pourquoi)
8. [Problèmes rencontrés et solutions](#8-problèmes-rencontrés-et-solutions)
9. [Ce qui reste à faire, par ordre de priorité](#9-ce-qui-reste-à-faire-par-ordre-de-priorité)
10. [Dette technique et bugs connus dans le code](#10-dette-technique-et-bugs-connus-dans-le-code)
11. [Annexes : constantes, enums, formules, données historiques](#11-annexes)
12. [Journal des sessions Claude Code et état vérifié](#12-journal-des-sessions-claude-code-et-état-vérifié)

---

## 1. Qui est Arnaud et comment travailler avec lui

### Profil
- Ingénieur aéronautique, solide niveau en programmation, ancien entrepreneur.
- Travaille beaucoup avec **Unity 3D**, **Android (Java)** et **VS Code**.
- Sous Windows, avec **PowerShell**. Il utilise désormais **Claude Code sur son PC**, qui a un accès direct à Unity et à son **téléphone Android** pour tester. Il l'a déjà utilisé sur un autre projet (Paper Fly! V2, simulation de pliage d'avions en papier sous Unity). Jusqu'ici, Coaster Inc était travaillé uniquement dans le Projet claude.ai web.

### Préférences de travail (observées et exprimées)
- **Tout en français** : réponses, commentaires de code, documentation.
- **Il aime être guidé sur les priorités.** Il a dit : « Je te laisserai me guider sur quoi reprendre en premier. » Propose une prochaine étape claire, justifie-la en une ou deux phrases, puis passe à l'action.
- **Il veut tester vite.** Il a demandé : « …puis ensuite je veux pouvoir tester le gameplay rapidement. » Chaque nouveau système doit pouvoir être validé dans une scène de test (logs, UI de debug, `[ContextMenu]`).
- **Développement séquentiel.** On développe un système à la fois et on le valide avant de passer au suivant.
- **Il sauvegarde dans Git avant de continuer.** Il a dit : « Avant de passer à la suite je veux sauvegarder ces rajouts dans GitHub. » Propose un commit à la fin de chaque étape qui fonctionne.
- **Il préfère la solution durable** quand on lui présente des options. Il a choisi TextMeshPro plutôt que le Text legacy, l'intégration Git plutôt que l'upload de fichiers, et le GDD en Markdown versionné.
- **Il veut automatiser le répétitif**, mais **ne veut pas se perdre dans l'outillage**. Après avoir réglé Git, il a dit : « On revient au développement du jeu. » La configuration des VS Code Tasks a été proposée deux fois et reportée deux fois (« Peut-être plus tard »).
- **Il a besoin d'instructions explicites** :
  - le chemin exact où placer chaque fichier ;
  - si un fichier **remplace entièrement** l'ancien ou s'il faut fusionner (il l'a demandé pour `GameManager.cs`) ;
  - si un extrait de code est **à copier** ou n'est **qu'un exemple** (il l'a demandé pour les appels `Reputation.OnContractCompleted()`) ;
  - les manipulations dans l'éditeur Unity pas à pas (Hierarchy, Inspector, glisser-déposer), car elles ont été source de friction ;
  - des commandes PowerShell **avec les vrais chemins**, jamais de chemins génériques comme `cd chemin/vers/ton/projet` (il les a collés tels quels).
- **Il oublie les correctifs d'une session à l'autre.** Le correctif de l'Input System a dû être réexpliqué. Documente les décisions dans le repo.
- Il ne lit pas tout le code : il le dépose et teste. Signale clairement tout ce qu'il doit **faire lui-même** dans l'éditeur.

### Instructions permanentes du Projet (à respecter)
- C# moderne compatible **Unity 2021+** (en pratique, le projet utilise une version récente d'Unity, voir § 3).
- **ScriptableObjects pour toutes les données de jeu.**
- **Code commenté en français.**
- Nommage : `[Nom]Manager`, `[Nom]Data`, `[Nom]Controller`, `[Nom]System`.
- Séparation claire **Data / Logic / UI**.
- **Mobile-first** : performance et UI tactile.
- UI **épurée**, intuitive, inspirée de **Console Tycoon**, sans surcharge d'informations, priorité à l'expérience utilisateur.
- Formats de livraison préférés : code C# en fichiers `.cs` commentés ; données en **JSON ou CSV** ; documentation en **Markdown** ou DOCX.
- Réponses toujours structurées clairement.

---

## 2. Vision du jeu et objectifs

### Pitch
**Coaster Inc** est un jeu mobile de gestion de type tycoon. Le joueur incarne un concepteur de montagnes russes et vit toute sa carrière. Il commence par de petits projets (petits coasters, manèges) et finit à la tête de la meilleure entreprise du secteur. À partir d'un certain stade, il peut aussi ouvrir et gérer ses propres parcs d'attractions dans le monde entier, face à des concurrents parfois déjà implantés.

### Plateformes et rendu
- **Mobile d'abord** (Android, puis iOS), **version PC** envisagée plus tard.
- Interface **épurée** et **visuellement évidente**. La référence d'Arnaud est **Console Tycoon**.
- Principe technique central du cahier des charges : *« le jeu n'est qu'une base de données avec une belle interface »*. Toutes les mécaniques sont des modifications de données, habillées de beaux boutons, d'effets et de représentations.

### Timeline historique
- Le jeu démarre en **1950**, cinq ans avant Disneyland (1955). La borne de fin actuelle dans le code est **2030**.
- Le joueur voit l'histoire réelle se dérouler : manèges, coasters, parcs, mais aussi crises (pétrolière, COVID).
- Il peut **réécrire l'histoire** : ouvrir un parc avant Disneyland, réaliser le premier looping avant 1976, etc.
- Être le premier à découvrir une technologie donne un **brevet** : un avantage léger et temporaire.

### Partie 1 : Concepteur de montagnes russes
- Il répond à des **appels d'offres** ou conçoit des attractions **sur fonds propres** pour les vendre.
- **Arbre de compétences et de recherche** (inspiré de Console Tycoon) : looping, vitesse 100 km/h, cobra roll, airtime niveaux 1/2/3, systèmes de lancement et de freinage, capacité à gérer des employés…
- **Employés** ayant leurs propres compétences ; l'entreprise grandit en taille, en chiffre d'affaires et en reconnaissance.
- **Prix** décernés régulièrement aux meilleures nouvelles attractions.
- Concurrents réels : **Vekoma, Gerstlauer**, B&M, Intamin, Mack, Arrow, RMC…
- Un coaster est un **ensemble de paramètres** qui déterminent ses coûts (production, conception, transport, maintenance) et ses délais. Deux familles :
  - **paramètres client** (à la RollerCoaster Tycoon / Planet Coaster) : design, plaisir ressenti, durée, innovation, capacité horaire ;
  - **paramètres techniques** : type de coaster, système d'attache, propulsion, nombre et type d'inversions, vitesse, nombre de wagons, longueur, freinage.
- Les technologies se combinent plus ou moins bien avec les familles de coasters. Le joueur doit **trouver les bons mélanges**, comme dans Game Dev Tycoon.

### Partie 2 : Gestion de parcs
Cette partie se superpose à la première pendant la seconde moitié du jeu.
- Débloquée à partir d'un seuil d'argent ou de progression : d'abord les **fêtes foraines**, puis l'ouverture de **parcs** (comme Europa-Park l'a fait dans la réalité).
- Le joueur installe ses propres attractions ou **achète celles des concurrents**.
- Gestion du parc : prix d'entrée, localisation, parkings, hôtels, thématisation, employés, marketing, spectacles, restauration, finances.
- **Rachat ou vente de parts** de ses parcs ou de parcs concurrents (ajouté au GDD v1.1).
- **Localisation et concurrence** fondées sur des données démographiques préenregistrées et les transports. Exemple : Disneyland Paris rayonne jusqu'à environ 500 km.
- **Restrictions par pays ou région** : hauteur maximale, surface maximale, fiscalité, météo.
- Concurrence de franchises réelles (Disneyland, Universal…).

### Systèmes transverses
- **Événements aléatoires** : accidents (impact sur la sécurité et la réputation), météo, visites de célébrités.
- **Tendances** : certains types de coasters deviennent populaires, puis passent de mode.
- **Partenariats de marques** (exemple : une attraction Spider-Man), qui apportent un gain de visibilité permanent.
- **Sources de revenus** : contrats remportés, ventes sur fonds propres, entrées de fêtes foraines, revenus des parcs, licences et royalties.
- **Dépenses** : salaires, conception, financement des parcs, recherche.

### Idées bonus (non prioritaires)
- Storylines alternatives **générées procéduralement** pour la rejouabilité. Exemple : une franchise « Dreamland » installée à New York, Pékin et Dakar dans les années 80, ou un coaster à trois loopings en fête foraine dès les années 60.
- Vue **2D isométrique** simpliste des coasters et des parcs (vraiment pas prioritaire).
- **Sauvegarde cloud** cross-platform, à prévoir dès le départ.
- **Templates** des coasters les plus réussis.
- **Galerie communautaire** de créations (statistiques uniquement).

### Game Design Document (GDD)
- Le GDD v1.0 a été créé le 1er février 2026, puis mis à jour en **v1.1** le même jour.
- Il existe en Markdown (**source de vérité**, versionné dans Git sous `docs/`) et en DOCX (généré, ignoré par Git).
- Fichiers dans `docs/` : `GDD_Coaster_Inc_v1.1.md`, `CHANGELOG.md`, `README_GDD_Workflow.md`.
- Changements de la v1.1 :
  - § 1.2, pilier COMPÉTITION : rivaliser aussi sur les franchises de parcs réelles (Disneyland, Universal…) ;
  - § 2.2.2, Finances : rachat et vente de parts de son parc ou de parcs concurrents.
- Workflow convenu pour le GDD : Arnaud décrit les modifications, Claude régénère le `.md` (et le `.docx` si demandé), incrémente la version et met à jour le `CHANGELOG.md`.
- **Roadmap du GDD :**
  - **Alpha (MVP)** : conception de coaster avec 5 types de base, arbre de 20 technologies, système d'appels d'offres (10 contrats génériques), calculs de coûts et de plaisir, sauvegarde locale.
  - **Beta** : plus de 15 types de coasters, plus de 100 technologies, timeline historique avec événements, réputation et IA concurrente, un parc jouable, événements aléatoires.
  - **Release** : jusqu'à 10 parcs, localisation mondiale avec démographie, partenariats de marques, galerie communautaire, sauvegarde cloud, tutoriel, localisation multilingue, finition UI.
  - **Post-launch** : scénarios procéduraux, vue isométrique, version PC, classements et succès, contenu saisonnier.
- **Monétisation, non tranchée** : soit un achat unique premium (4,99 € à 6,99 €), soit un free-to-play éthique (phase 2 à débloquer, aucun pay-to-win). Les licences de marques sont à repousser après le lancement.

---

## 3. Environnement technique et organisation des dossiers

### Outils
- **Unity**, version récente. Le code utilise `FindFirstObjectByType`, `FindObjectOfType` est signalé comme obsolète, et TextMeshPro est le texte UI par défaut. **[VÉRIFIÉ 07/12]** : **Unity 6000.6.8f1**, template **2D URP** (passage depuis 6000.2.5f1 le 7 décembre 2026). Package **MCP for Unity** (`com.coplaydev.unity-mcp` v10) installé pour piloter l'éditeur depuis Claude Code.
- Le package **Input System** est installé, ce qui cause un conflit avec `Input.GetKeyDown`. Voir § 8.
- **TextMeshPro** est utilisé partout pour l'UI.
- **VS Code**, avec un dossier `.vscode` à la racine Unity.
- Git et GitHub. Le repo est **github.com/welldorent/Coaster-inc**, branche `main`. Il a été proposé de le rendre public ; **[À VÉRIFIER : visibilité actuelle]**.

### Structure sur disque (Windows) : deux dossiers séparés

```
C:\Users\avxb4\Desktop\Programation\Projets\Unity\Coaster Inc\        ← PROJET UNITY (pas un repo Git)
├── .vscode\
├── Assets\
│   └── _Project\
│       ├── Scripts\
│       │   ├── Core\        GameManager, FinanceManager, TimeManager, ReputationManager
│       │   ├── Data\        CoasterData, TechnologyData
│       │   ├── Managers\    (vide)
│       │   ├── Systems\     ContractSystem
│       │   ├── UI\          TestGameplayUI
│       │   ├── Save\        (vide)
│       │   ├── Utils\       Enums, Constants
│       │   (pas de dossier Test\ : TestGameManager et DebugUI n'existent plus) [VÉRIFIÉ 07/12]
│       ├── ScriptableObjects\   (vide : aucun asset) [VÉRIFIÉ 07/12]
│       ├── Scenes\              (vide) — la scène de test est Assets\Scenes\SampleScene.unity [VÉRIFIÉ 07/12]
│       ├── Prefabs\
│       └── StreamingAssets\
├── Git\
│   └── Coaster-inc\         ← REPO GIT (clone de GitHub)
├── Library\  Logs\  Packages\  ProjectSettings\  Temp\  UserSettings\
├── Pour unity\               Architecture_README.md + Unity_Folder_Structure.md (notes d'architecture cible, février 2026) [VÉRIFIÉ 07/12]
├── docs\                     HANDOFF.md (ce document)
├── Coaster Inc.sln + CoasterInc.sln   (deux .sln : doublon probable)
└── Coaster Inc - Cahier des charges.docx
```

Le nom du dossier contient un **espace** (« Coaster Inc ») : mets toujours les chemins entre guillemets dans PowerShell.

### Structure du repo Git (`...\Coaster Inc\Git\Coaster-inc\`)

```
Coaster-inc/
├── docs/                  GDD_Coaster_Inc_v1.1.md, CHANGELOG.md, README_GDD_Workflow.md
├── scripts/               copie de Assets/_Project/Scripts (fichiers .cs et .meta)
├── config/
│   ├── ProjectSettings/   copie de ProjectSettings/
│   └── Packages/manifest.json
├── README.md              (décrit encore un dossier « unity/ » qui n'existe pas : obsolète)
├── .gitignore             (version minimaliste ; *.docx et *.pdf sont ignorés)
├── sync-to-git.bat        Unity → Git, puis commit et push interactifs
└── sync-from-git.bat      Git → Unity
```

### Scripts de synchronisation
- **`sync-to-git.bat`** fait trois choses :
  1. Il copie `Assets\_Project\Scripts` vers `scripts\` (`*.cs *.meta`, avec **`/PURGE`**), `ProjectSettings` vers `config\ProjectSettings` (avec **`/PURGE`**), et `Packages\manifest.json`.
  2. Il lance `git status`.
  3. Il demande un message de commit, puis fait `git add .`, `commit` et `push origin main`.
  - Il se lance depuis la racine Unity avec `& ".\Git\Coaster-inc\sync-to-git.bat"`.
  - ⚠️ **`/PURGE` supprime côté Git tout script absent côté Unity.** Un fichier créé seulement dans le repo serait effacé au prochain sync-to-git.
- **`sync-from-git.bat`** copie `scripts\` vers `Assets\_Project\Scripts` (`*.cs`, sans purge). Il se lance depuis le dossier du repo avec `.\sync-from-git.bat`.

### Workflow utilisé jusqu'ici, avec claude.ai web
1. Claude ne pouvait pas lire GitHub : `web_fetch` était bloqué sur les sous-dossiers et sur `raw.githubusercontent`. Arnaud téléchargeait donc le **ZIP** du repo et l'uploadait.
2. Claude générait des fichiers `.cs` à télécharger.
3. Arnaud les déposait, parfois dans le repo Git (ce qui a créé de la confusion), puis lançait `sync-from-git.bat` vers Unity.
4. Il testait dans Unity, puis faisait `sync-to-git.bat`, commit et push.
5. Il a aussi été conseillé d'ouvrir `Git\Coaster-inc` dans VS Code et d'utiliser le panneau Source Control pour committer sans terminal.

### Ce qui change avec Claude Code
Claude Code a un accès direct aux fichiers. Le ZIP n'est donc plus nécessaire. Ce qu'il faut retenir :
- **Travaille directement dans `Assets\_Project\Scripts\`** du projet Unity : c'est la vraie source.
- Ensuite, synchronise vers Git avec `sync-to-git.bat`, ou une commande équivalente, et ne crée jamais un script uniquement dans le repo, à cause de `/PURGE`.
- **Décision à soumettre à Arnaud :** simplifier en faisant de la racine du projet Unity un repo Git, avec un `.gitignore` Unity standard (`Library/`, `Temp/`, `Logs/`, `UserSettings/`, `Obj/`, `Build/`…). Les deux tentatives de février ont échoué parce que **tout** le dossier, `Library/` compris, avait été copié. Avec un bon `.gitignore`, le problème disparaît. Cela supprimerait les scripts de sync et la double arborescence. **Ne le fais pas sans son accord.** Le repo actuel a un historique et une structure (`scripts/`, `config/`) différents.

---

## 4. Architecture du code

### Principes
- **Architecture de type MVC** :
  - Model : ScriptableObjects et classes de données sérialisables ;
  - Controller : Managers et Systems (logique) ;
  - View : scripts UI (pour l'instant seulement des UI de test).
- **Singletons** pour les Managers et Systems : `_instance` privé, propriété `Instance` avec repli sur `FindFirstObjectByType<T>()`, destruction des doublons dans `Awake()`.
- **`GameManager` est l'orchestrateur.** Il est persistant (`DontDestroyOnLoad`), crée ou récupère les autres managers sur son propre GameObject (`GetComponentInChildren<T>() ?? gameObject.AddComponent<T>()`) et expose des **accesseurs statiques** :
  ```csharp
  GameManager.Finance     // FinanceManager
  GameManager.Time        // TimeManager  (⚠️ masque UnityEngine.Time dans GameManager : utiliser UnityEngine.Time explicitement)
  GameManager.Reputation  // ReputationManager
  GameManager.Contracts   // CoasterInc.Systems.ContractSystem
  ```
- **Cycle de vie standard de chaque manager :**
  - `Initialize()` : valeurs de départ d'une nouvelle partie ;
  - `Reset()` : appelle `Initialize()` ;
  - `GetSaveData()` : renvoie une classe `[Serializable]` ;
  - `LoadFromSaveData(data)` : recharge l'état.
  - ⚠️ `FinanceManager` **n'a pas encore** `GetSaveData()` ni `LoadFromSaveData()` (code de février). **[VÉRIFIÉ 07/12]** — et **`ContractSystem` non plus**.
- **Architecture événementielle par `event Action<…>` C#.** Le `TimeManager` est le cœur battant : son **`OnMonthPassed` est le tick de gameplay principal**. Les autres systèmes s'y abonnent dans `OnEnable()` et s'en désabonnent dans `OnDisable()`.
- **Constantes d'équilibrage centralisées** dans `GameConstants` (`Constants.cs`).
- **Logs conditionnels** : `if (GameConstants.DEBUG_MODE) Debug.Log("[NomDuManager] …")`. `DEBUG_MODE` vaut `true` dans l'éditeur et `false` en build.
- **Outils de debug dans l'éditeur** : méthodes `[ContextMenu("…")]` dans des blocs `#if UNITY_EDITOR`, par exemple pour avancer d'un mois, d'un an, ajouter de l'argent ou simuler un accident.

### Flux d'une partie (état d'avril 2026)
```
Scène Gameplay : GameObject "GameManager" (composant GameManager) + Canvas + GameObject "UI" (TestGameplayUI)
  GameManager.Awake  → singleton, DontDestroyOnLoad, InitializeManagerReferences()
                       (AddComponent Finance, Time, Reputation, ContractSystem)
  TestGameplayUI.Start → GameManager.StartNewGame(Normal) [VÉRIFIÉ 07/12 : c'est bien lui, seul lanceur]
       → ResetAllManagers → InitializeAllManagers (Finance, Time, Reputation, Contracts)
       → ApplyDifficultyModifiers → OnNewGameStarted
  TimeManager.Update : accumule Time.deltaTime × vitesse ; toutes les 5 s (60 s/an ÷ 12) → AdvanceOneMonth()
       → OnYearPassed (si janvier) → OnMonthPassed → OnDayPassed → OnSeasonChanged (si changement)
  ReputationManager : chaque mois, modificateurs temporaires ; chaque année, décroissance de 2 %
  ContractSystem : chaque mois, expire les contrats disponibles → décrémente les actifs (échec si délai à 0) → génère de nouveaux contrats
```

### Namespaces réels (hétérogènes)
| Namespace | Contenu |
|---|---|
| `CoasterInc` | `Enums.cs` (toutes les enums globales), `Constants.cs` (`GameConstants`, `PlayerPrefsKeys`, `SceneNames`, `LayerNames`, `Tags`) |
| `CoasterInc.Data` | `CoasterData`, `TechnologyData` |
| `CoasterInc.Core` | `GameManager`, `FinanceManager`, `TimeManager` (+ `TimeData`), `ReputationManager` (+ `ReputationLevel`, `ReputationModifier`, `ReputationData`) |
| `CoasterInc.Systems` | `ContractSystem` (+ `ContractDifficulty`, `Contract`, `ContractRequirements`, `ContractDelivery`) |
| `CoasterInc.UI` | `TestGameplayUI` [VÉRIFIÉ 07/12] |
| ~~`CoasterInc.Test`~~ | ~~`TestGameManager`, `DebugUI`~~ : n'existent plus dans le projet [VÉRIFIÉ 07/12] |

---

## 5. Rôle détaillé de chaque script

> Les signatures ci-dessous viennent des versions livrées en février et avril 2026. Relis le code réel avant de t'y fier.

### `Utils/Enums.cs` (namespace `CoasterInc`)
Il contient 24 énumérations globales, listées en annexe § 11.2 :
- `CoasterType` (11 types) ;
- `TechnologyCategory`, `TechnologyDifficulty` ;
- `EventType`, `EventSeverity` ;
- `ContractType`, `ContractStatus` ;
- `EmployeeRole`, `SkillLevel` ;
- `ParkType`, `ParkStatus`, `ParkFacility`, `ParkTheme` ;
- `CompetitorType`, `MarketTrend`, `Season`, `Region`, `BrandPartnership` ;
- `GameDifficulty`, `NotificationType`, `NotificationPriority`, `StatisticType`, `SaveType` ;
- `CoasterFeatures` (`[Flags]`).

### `Utils/Constants.cs` (namespace `CoasterInc`)
- `GameConstants` regroupe **toutes les valeurs d'équilibrage**, détaillées en § 11.1.
- `PlayerPrefsKeys`, `SceneNames` (`_Boot`, `MainMenu`, `Gameplay`, `Loading`), `LayerNames` et `Tags` (`GameManager`, `MainCamera`) complètent le fichier.

### `Data/CoasterData.cs` : ScriptableObject
- Menu de création : `Create > Coaster Inc > Data > Coaster`. Nommage des assets : `Coaster_[Type]_[Nom].asset`.
- Il définit un **type ou modèle** de coaster.
- **Champs :**
  - **Général** : `coasterName`, `description`, `coasterType`, `yearInvented`, `icon`.
  - **Technique** : `baseProductionCost` (50 000), `designTimeDays` (30), `productionTimeDays` (90), `maintenanceRate` (0,08), `maxSpeed` (80), `minTrackLength`/`maxTrackLength` (200/2000), `minInversions`/`maxInversions`, `minCapacityPerTrain`/`maxCapacityPerTrain` (12/28), `numberOfTrains` (2).
  - **Client** : `thrillLevel`, `excitementLevel`, `fearLevel`, `minimumAge`, `rideDuration` (120 s).
  - **Compatibilités** : `requiredTechnologies`, `recommendedTechnologies`, `incompatibleTechnologies` (de type `List<TechnologyData>`), `features` (`CoasterFeatures`).
  - **Équilibrage** : `costMultiplier`, `popularityMultiplier`, `baseInnovation` (50).
  - **Restrictions** : `maxHeight`, `requiredFootprint` (5000), `bannedRegions`.
- **Méthodes :**
  - `CalculateTotalCost(trackLength, inversions, technologies)` ;
  - `CalculatePleasureScore(speed, inversions, duration, innovation)` ;
  - `CalculateHourlyCapacity(passengersPerTrain, cycleDuration)` ;
  - `AreRequirementsMet(unlockedTechs)` ;
  - `CalculateSynergyBonus(usedTechs)` ;
  - `IsAllowedInRegion(region)` ;
  - `GetFormattedStats()`.

### `Data/TechnologyData.cs` : ScriptableObject
- Menu de création : `Create > Coaster Inc > Data > Technology`. Nommage des assets : `Tech_[Catégorie]_[Nom].asset`.
- **Champs :**
  - **Général** : `technologyName`, `description`, `category`, `difficulty`, `icon`.
  - **Déblocage** : `availableFromYear`, prérequis (liste), `minimumReputation`, `isPatent`, `patentDurationYears` (5).
  - **Recherche** : `researchCost` (5000), `researchTimeDays` (30), `minimumResearchers`, `researchSpeedBonus` (0,15).
  - **Implémentation** : `implementationCost`, `implementationTimeDays`, `costMultiplier`.
  - **Effets** : `speedBonus`, `capacityBonus`, `maintenanceReduction`, `pleasureBonus`, `innovationBonus` (5), `productionTimeReduction`.
  - **Compatibilités** : types de coasters compatibles, synergies, incompatibilités, `synergyBonus` (0,1).
  - **Historique** : `historicalFirstCoaster`, `historicalFirstYear`, `historicalNote`.
- **Méthodes :**
  - `ArePrerequisitesMet(unlocked, reputation)` ;
  - `IsAvailableForYear(year)` ;
  - `CalculateActualResearchTime(nbResearchers)` ;
  - `CalculateTotalResearchCost()` ;
  - `IsCompatibleWith(CoasterType)` ;
  - `CalculateTotalBonus(others)` ;
  - `GetFormattedEffects()` ;
  - `GetPrerequisitesDescription()`.
- **Aucun asset de technologie n'a encore été créé.**

### `Core/GameManager.cs` : orchestrateur singleton
- **Singleton** : il crée un GameObject `GameManager` s'il n'en trouve pas. `DontDestroyOnLoad` impose qu'il soit à la **racine** de la Hierarchy.
- **Références** sérialisées : `financeManager`, `timeManager`, `reputationManager`, `contractSystem`. Il les ajoute lui-même s'ils sont absents.
- **État** : `gameDifficulty`, `isPaused`, `isInitialized`, avec les propriétés `Difficulty`, `IsPaused` et `IsInitialized`.
- **Événements** : `OnGamePaused`, `OnGameResumed`, `OnNewGameStarted`, `OnGameLoaded`, `OnBeforeSave`, `OnAfterSave`.
- **API :**
  - `StartNewGame(difficulty)` enchaîne Reset, Initialize et les modificateurs de difficulté : Easy +50 % d'argent, Hard −30 %, Expert −50 % ;
  - `LoadGame(slot)` et `SaveGame(slot)` sont **des TODO** : ils déclenchent seulement les événements ;
  - `TogglePause()`, `SetPause(bool)` : `UnityEngine.Time.timeScale = 0` et `timeManager.SetPaused` ;
  - `QuitGame()` : autosave (vide), puis arrêt ;
  - `GetGameStateInfo()`.
  - `SetTimeSpeed` : **[VÉRIFIÉ 07/12]** n'existe plus dans `GameManager` ; la vitesse est gérée seulement par `TimeManager.SetTimeSpeed`, qui ne touche pas `timeScale`.
- **`Update()`** : `Input.GetKeyDown(KeyCode.Escape)` déclenche `TogglePause()`. C'est **la source de l'erreur Input System** (§ 8).
- **ContextMenus** : état du jeu, nouvelle partie, +100 k€, avancer de 12 mois.

### `Core/FinanceManager.cs` : finances
- **État** : `CurrentMoney` (départ 50 000 €), `MonthlyIncome`, `MonthlyExpenses`, `MonthlyBalance`, totaux cumulés, historique des transactions (`Queue`, 100 maximum), prêts (`List<Loan>`).
- **Types imbriqués** : la structure `FinanceTransaction` ; l'enum `TransactionType` (`Income`, `Expense`, `Investment`, `Loan`, `LoanPayment`) ; la classe `Loan`.
- **Événements** : `OnMoneyChanged(float)`, `OnTransactionMade(FinanceTransaction)`, `OnBankruptcy`, `OnMonthlyFinancesCalculated`.
- **API :**
  - `AddMoney(amount, desc)` ;
  - `RemoveMoney(amount, desc)` renvoie un **bool** et **refuse si les fonds sont insuffisants** ;
  - `CanAfford`, `SetMoney` ;
  - `Add/RemoveMonthlyIncome`, `Add/RemoveMonthlyExpense` ;
  - `ProcessMonthlyFinances()` ;
  - `TakeLoan(amount, durationMonths = 24)` (taux de 5 %, plafond de 500 k€), `PayOffLoan(index)` ;
  - `GetTransactionHistory()`, `GetRecentTransactions(n)`, `IsNearBankruptcy()`, `GetFinancialSummary()`.
- `Initialize()` fixe `monthlyExpenses = OFFICE_MONTHLY_COST`, soit 5 000 €.
- ⚠️ **`ProcessMonthlyFinances()` n'est appelé par personne.** Son commentaire dit « appelé par le TimeManager chaque début de mois », mais l'abonnement n'a jamais été fait.
- ⚠️ **`RecordTransaction` utilise `System.DateTime.Now`** (contournement de février, quand `TimeManager` n'existait pas encore). Il faut le remplacer par la date de jeu.

### `Core/TimeManager.cs` : temps et timeline
- **Singleton.** Date : `CurrentYear` (1950), `CurrentMonth`, `CurrentDay` (toujours 1).
- **Propriétés calculées** : `CurrentSeason` (hémisphère nord), `YearsElapsed`, `TotalMonthsElapsed`, `FormattedDate` (par exemple « Mars 1952 », mois en français).
- **Rythme** : `secondsPerGameMonth = YEAR_DURATION_SECONDS / 12`, soit **5 s réelles par mois**. `Update()` accumule `Time.deltaTime × timeSpeed`.
- **Vitesses** : `AVAILABLE_SPEEDS = {1, 2, 3}`. `SetTimeSpeed` refuse les autres valeurs. `SetPaused`, `TogglePause`.
- **Événements** :
  - `OnDayPassed(y, m, d)`, déclenché **une fois par mois** seulement ;
  - **`OnMonthPassed(y, m)`**, le tick principal ;
  - `OnYearPassed(y)`, `OnSeasonChanged(Season)`, `OnTimeSpeedChanged(speed, paused)`.
- **Fin de partie** : au-delà de `ENDING_YEAR` (2030), il met le jeu en pause et log la fin.
- **Utilitaires** : `AdvanceMonths(n)`, `HasDatePassed(year, month)`, `IsInEra(start, end)`, `GetDaysInMonth`, `IsLeapYear`, `GetMonthName`, `GetSeasonName`.
- **Sauvegarde** : `TimeData { year, month, day, timeSpeed }`.
- **ContextMenus** : +1 mois, +1 an, +5 ans, afficher la date.

### `Core/ReputationManager.cs` : réputation
- **État** : `CurrentReputation`, de 0 à 100, départ à **10**. `PeakReputation`, `CurrentLevel`, `ReputationNormalized`.
- **Niveaux** (`ReputationLevel`, défini **dans ce fichier**) :

  | Niveau | Seuil |
  |---|---|
  | Unknown (« Inconnu ») | 0 |
  | Beginner (« Débutant ») | 15 |
  | Known (« Reconnu ») | 35 |
  | Established (« Établi ») | 55 |
  | Renowned (« Réputé ») | 75 |
  | Legendary (« Légendaire ») | 90 |

- **Événements** : `OnReputationChanged(old, new)`, `OnLevelChanged(old, new)`, `OnLevelUnlocked(level)`.
- **API** : `AddReputation(amount, reason)`, `RemoveReputation(amount, reason)` (bornées à [0, 100]).
- **Raccourcis de gameplay :**

  | Méthode | Effet |
  |---|---|
  | `OnContractCompleted(isExceptional)` | +2, ou +4 si exceptionnel |
  | `OnContractFailed()` | −5 |
  | `OnAwardWon(name)` | +10 |
  | `OnAccidentOccurred(isMajor)` | −15, ou −30 si majeur |
  | `OnPatentDiscovered()` | +15 |
  | `OnInnovativeCoasterBuilt(score 0–1)` | de +0,5 à +5 |

- **Modificateurs temporaires** : `AddTemporaryModifier(name, valuePerMonth, durationMonths)`, appliqués chaque mois.
- **Décroissance** : −2 % de la réputation actuelle par an (seulement si la perte dépasse 0,1).
- **Utilitaires** : `GetReputationLevel`, `GetLevelName` (en français), `ReputationToNextLevel()`, `HasMinimumReputation(x)`.
- **Sauvegarde** : `ReputationData { currentReputation, peakReputation, activeModifiers }`.
- Il s'abonne au `TimeManager` dans `OnEnable`.

### `Systems/ContractSystem.cs` : appels d'offres (premier vrai gameplay)
- **Singleton**, namespace `CoasterInc.Systems`.
- **Listes** : `availableContracts` (6 au maximum), `activeContracts` (**3 au maximum**), `completedContracts`, `nextContractId`.
- **Événements** : `OnContractsGenerated(List<Contract>)`, `OnContractAccepted`, `OnContractCompleted`, `OnContractFailed`, `OnContractExpired`.
- `Initialize()` génère immédiatement un premier lot de contrats.
- **Tick mensuel** : `ExpireOldContracts`, puis `AdvanceActiveContracts` (délai à 0 : échec « Délai dépassé »), puis `GenerateMonthlyContracts`.
- **Génération** (de 2 à 4 contrats par mois, `CONTRACTS_PER_MONTH_AVG ± VARIANCE`) :
  - **Difficulté** pondérée par la réputation, dans l'ordre Easy / Medium / Hard / Expert :

    | Réputation | Easy | Medium | Hard | Expert |
    |---|---|---|---|---|
    | < 35 | 70 % | 30 % | 0 % | 0 % |
    | ≥ 35 | 40 % | 40 % | 20 % | 0 % |
    | ≥ 55 | 20 % | 40 % | 30 % | 10 % |
    | ≥ 75 | 10 % | 20 % | 40 % | 30 % |

  - **Type de contrat** : si la réputation est inférieure à 35, 70 % de `BidContract` et 30 % de `DirectOrder` ; sinon, tirage au hasard parmi les trois premiers types (Bid, Direct, Partnership).
  - **Type de coaster selon l'année** : Wooden et Steel dès 1950 ; Spinning en 1959 ; Bobsled en 1966 ; Inverted en 1975 ; Launched en 1990 ; Flying en 1993 ; Dive en 1996 ; Wing en 2002 ; Hybrid en 2010. Ces dates sont à valider historiquement.
  - **Budget** :

    | Difficulté | Budget |
    |---|---|
    | Easy | 20 k€ à 80 k€ |
    | Medium | 80 k€ à 300 k€ |
    | Hard | 300 k€ à 1 M€ |
    | Expert | 1 M€ à 5 M€ |

    On applique ensuite une inflation de ×1,02 par année depuis 1950, et un arrondi au millier.
  - **Durée** : Easy 3 à 5 mois, Medium 6 à 11, Hard 12 à 23, Expert 24 à 47.
  - **Exigences** (`ContractRequirements`) :

    | Difficulté | Vitesse min (km/h) | Longueur min (m) | Inversions min |
    |---|---|---|---|
    | Easy | 40–70 | 200–500 | 0 |
    | Medium | 70–100 | 500–1000 | 0–2 |
    | Hard | 100–130 | 1000–1500 | 2–5 |
    | Expert | 130–160 | 1500–2500 | 5–9 |

  - **Validité** : une offre disponible expire **2 mois** après sa création.
  - **Avance** : **30 %** du budget à la signature.
  - **Récompense de réputation** : Easy ×1, Medium ×2, Hard ×4, Expert ×8 la valeur `REPUTATION_GAIN_CONTRACT`, mais ce champ n'est **pas utilisé** (§ 10).
  - **Textes procéduraux** :
    - clients : petits parcs (« Parc des Lilas », « Fun Valley », « Wonder Land », « Star Park », « Happy Gardens »), grands groupes après 1970 (« Euroland Entertainment », « Pacific Parks Inc. », « Global Thrills Corp. », « Atlantic Leisure Group ») et fêtes foraines (« Fête Foraine de Lyon », « Grand Cirque Mobile », « Carnival Express », « Foire du Midi ») ;
    - titres et descriptions selon la difficulté.
- **Actions du joueur :**
  - `AcceptContract(id)` vérifie le maximum de 3 actifs, passe le statut à `InProgress` et verse l'avance via `GameManager.Finance.AddMoney`.
  - `DeliverContract(id, ContractDelivery)` évalue la vitesse, la longueur et les inversions par rapport aux exigences, puis termine le contrat (réussite ou échec).
- **Réussite** : versement du solde (budget moins l'avance), puis `Reputation.OnContractCompleted(qualityScore ≥ 0,9)`.
- **Échec** : pénalité de 50 % de l'avance (`CONTRACT_FAILURE_PENALTY`) via `RemoveMoney`, puis `Reputation.OnContractFailed()`.
- **Expiration** : statut `Lost`, puis `OnContractExpired`.
- **Types de données** : `ContractDifficulty`, `Contract` (id, client, titre, description, type, coasterType, difficulté, statut, budget, avance, durée, mois restants, date d'expiration, exigences, reputationReward, date de création), `ContractRequirements`, `ContractDelivery` (maxSpeed, trackLength, inversions, qualityScore).
- **ContextMenus** : générer, accepter le premier, afficher les contrats.
- ⚠️ **Rien dans le jeu n'appelle encore `DeliverContract`.** Tout contrat accepté finit donc en échec au bout du délai (§ 10).

### `UI/TestGameplayUI.cs` : UI de test temporaire (avril 2026)
- **Champs `TMP_Text`** (convertis depuis le Text legacy) : `textDate`, `textMoney`, `textReputation`, `textRepLevel`, `textLog`.
- **Autres champs** : `contractListParent` (Transform), `contractButtonPrefab` (laissé vide : des boutons par défaut sont créés en code, avec `TextMeshProUGUI`), `btnPause`, `btnSpeed1`, `btnSpeed2`, `btnSpeed3`.
- Il s'abonne aux événements du temps, des contrats et de la réputation, rafraîchit les statistiques et la liste, et tient un log.
- Cliquer sur un contrat l'accepte.
- **Scène montée par Arnaud** (**[VÉRIFIÉ 07/12]** : c'est `Assets/Scenes/SampleScene.unity`, pas une scène « Gameplay ») : un GameObject `GameManager`, un Canvas contenant `TextDate`, `TextMoney`, `TextReputation`, `TextRepLevel`, `TextLog`, `BtnPause`, `BtnSpeed1/2/3` et `ContractList` (Panel), et un GameObject `UI` portant `TestGameplayUI`.
- **Résultat du test du 6 avril** :
  - fonctionne : « Janvier 1950 », 50 000 €, réputation 10/100, contrats générés, clic sur un contrat avec avance de 30 % encaissée, log ;
  - ne fonctionne pas : **boutons de vitesse et de pause non cliquables** (le Panel `ContractList` passe au-dessus) et log **mal lisible**.

### `Test/TestGameManager.cs` et `Test/DebugUI.cs` (février 2026, namespace `CoasterInc.Test`)
- `TestGameManager` : test en console du `GameManager` et du `FinanceManager` (nouvelle partie, +10 k€, −5 k€, résumé financier).
- `DebugUI` : petite UI TMP pour l'argent, le statut et les boutons +10 k€, −5 k€, nouvelle partie. Elle appelle `StartNewGame` si le jeu n'est pas initialisé.
- **[VÉRIFIÉ 07/12]** Ces scripts **n'existent plus**, ni dans Unity ni dans le repo Git. Pas de doublon de démarrage.

### Scripts prévus mais pas encore créés
Ils viennent de la structure cible de février :
- **Core** : `EventManager`.
- **Managers** : `CoasterManager`, `TechnologyManager`, `EmployeeManager`, `ParkManager`.
- **Systems** : `CalculationSystem`, `RandomEventSystem`, `CompetitionSystem`, `MarketTrendSystem`.
- **UI** : `DashboardController`, `CoasterDesignController`, `TechTreeController`, `ParkManagementController`, `BasePanel`, `UIElement`.
- **Save** : `SaveManager`, `SaveData`, `CloudSaveHandler`.
- **Utils** : `Extensions`.
- **Data** : `CoasterTypeData`, `HistoricalEventData`, `ParkData`, `CompanyData`.

`GameManager` les référençait dans sa première version. Ces références ont été retirées, car le code ne compilait pas. Il faudra les réajouter au fur et à mesure.

---

## 6. Conventions de code

- **Langue** : commentaires, logs, noms affichés et documentation en **français**. Les identifiants C# sont en **anglais**.
- **Commentaires XML** `/// <summary>` sur les classes et toutes les méthodes publiques. `[Tooltip("…")]` sur les champs sérialisés.
- **Sections séparées par des bannières :**
  ```csharp
  // ===================================================================
  // NOM DE SECTION
  // ===================================================================
  ```
  Ordre habituel : SINGLETON, ÉTAT, ÉVÉNEMENTS, DONNÉES INTERNES, LIFECYCLE UNITY, INITIALISATION, logique métier, ABONNEMENTS, UTILITAIRES, SÉRIALISATION, DEBUG.
- **Inspector** : `[Header("=== TITRE ===")]`.
- **Champs** : `[SerializeField] private` en camelCase, exposés par des propriétés PascalCase en lecture seule (`public int CurrentYear => currentYear;`).
- **Nommage des fichiers** : `[Nom]Manager.cs`, `[Nom]System.cs`, `[Nom]Data.cs`, `[Nom]Controller.cs`, `[Nom]Panel.cs`.
- **Nommage des assets** : `Coaster_[Type]_[Nom].asset`, `Tech_[Catégorie]_[Nom].asset`, `Event_[Année]_[Nom].asset`.
- **Nommage des scènes** : PascalCase. Les scènes de test s'appellent `Test_[Feature].unity`.
- **Singleton :**
  ```csharp
  private static XManager _instance;
  public static XManager Instance { get { if (_instance == null) _instance = FindFirstObjectByType<XManager>(); return _instance; } }
  private void Awake() { if (_instance != null && _instance != this) { Destroy(gameObject); return; } _instance = this; }
  ```
- **Chaque manager expose** `Initialize()`, `Reset()`, `GetSaveData()` et `LoadFromSaveData(XData)`, avec une classe `[Serializable] XData` dans le même fichier.
- **Événements** : `public event Action<…> OnXxx;` invoqués avec `?.Invoke(...)`. Abonnement dans `OnEnable`, désabonnement dans `OnDisable`.
- **Valeurs d'équilibrage** : jamais de nombre magique dans la logique, tout passe par `GameConstants` (§ 10 recense les exceptions existantes).
- **Logs** : préfixe `[NomDuScript]`, sous condition `GameConstants.DEBUG_MODE`.
- **APIs Unity** : `FindFirstObjectByType` (pas `FindObjectOfType`, obsolète). `UnityEngine.Time` doit être explicite dans `GameManager`, car `GameManager.Time` désigne le `TimeManager`.
- **UI** : **toujours `TMPro.TMP_Text` / `TextMeshProUGUI`**, jamais `UnityEngine.UI.Text`.
- **Input** : ne pas utiliser l'API legacy `Input.*`. Voir § 8 et la tâche P0.
- **Commits** : Conventional Commits en français, par exemple `feat(time): ajout TimeManager - progression historique 1950-2030`, `fix(...)`, `docs(gdd): ...`, `refactor`, `chore`. Les versions du GDD sont annoncées dans le message (`v1.2: …`).
- **Livraison à Arnaud** : indiquer le chemin exact (`Assets/_Project/Scripts/Core/…`), préciser si le fichier remplace l'ancien, lister les manipulations Unity à faire, puis proposer le test et le commit.

---

## 7. Décisions prises et pourquoi

| # | Décision | Raison |
|---|---|---|
| D1 | GDD en **Markdown versionné** (source de vérité), DOCX généré à la demande | Suivi Git des modifications ; le `.docx` est un livrable de présentation |
| D2 | Jeu **data-driven** : ScriptableObjects pour les données, Managers et Systems pour la logique, UI séparée (type MVC) | Cahier des charges (« une base de données avec une belle interface ») ; facilite l'ajout de contenu |
| D3 | **GameManager orchestrateur** + accesseurs statiques + managers singletons sur le même GameObject | Point d'entrée unique, accès simple (`GameManager.Finance`) |
| D4 | **Communication par événements C#**, `TimeManager.OnMonthPassed` comme tick principal | Découplage : les systèmes réagissent au temps sans dépendances croisées |
| D5 | **Ordre de développement : Time → Reputation → Contracts → UI de test** | Le temps « fait tourner » tout le reste ; la réputation conditionne les contrats ; les contrats sont le premier gameplay concret |
| D6 | **1 an = 60 s réelles** (5 s par mois), vitesses ×1/×2/×3, fin en 2030 avec mise en pause | Rythme de test rapide ; valeurs à rééquilibrer plus tard |
| D7 | Réputation sur 0–100, 6 niveaux, décroissance annuelle de 2 %, modificateurs temporaires | Pousse le joueur à rester actif ; seuils qui débloquent la difficulté des contrats |
| D8 | Contrats procéduraux : difficulté pondérée par la réputation, types de coasters débloqués par année, avance de 30 %, échec = −50 % de l'avance et −5 de réputation, maximum 3 actifs | Premier gameplay jouable ; ancrage historique |
| D9 | **GitHub ne contient que `scripts/`, `config/` et `docs/`**, pas le projet Unity complet | Les deux tentatives d'ajout du projet entier ont échoué (taille, `Library/`, chemins trop longs) |
| D10 | Deux dossiers séparés (Unity et `Git\Coaster-inc`) + scripts `.bat` de synchronisation | Conséquence de D9 ; **à reconsidérer** avec Claude Code (§ 3) |
| D11 | Accès de Claude au code par **upload du ZIP du repo** | GitHub bloquait `web_fetch` (sous-dossiers et raw) ; **obsolète avec Claude Code** |
| D12 | **TextMeshPro** au lieu du Text legacy (« option B » choisie par Arnaud) | Standard moderne, meilleur pour une vraie UI mobile |
| D13 | Input : **« Active Input Handling = Both »** dans Player Settings | Correctif rapide du conflit avec `Input.GetKeyDown`. En février, « Input Manager (Old) » avait été recommandé. **La cible à long terme est de migrer vers le nouveau Input System** (mobile, bouton retour Android) |
| D14 | `FindFirstObjectByType` partout | `FindObjectOfType` est obsolète dans la version Unity utilisée |
| D15 | UI de test minimale, sans prefab de bouton de contrat (boutons générés en code) | Valider le gameplay avant d'investir dans la vraie UI |
| D16 | VS Code Tasks pour la synchronisation : **reporté** | Arnaud préfère avancer sur le jeu |
| D17 | Monétisation : **non tranchée** (premium ou F2P éthique sans pay-to-win) | À décider plus tard |
| D18 | `CLAUDE.md` + `docs/HANDOFF.md` mis à jour **à chaque fin de session** (journal au § 12) — 07/12/2026 | Arnaud oublie les correctifs d'une session à l'autre ; garder une source de contexte fiable |
| D19 | Environnement : Unity 6000.6.8f1 + MCP for Unity piloté par Claude Code — 07/12/2026 | Accès direct à l'éditeur, moins de manipulations manuelles |
| D20 | **La racine du projet Unity devient le repo Git** (même dépôt GitHub, historique conservé), `.gitignore` Unity standard + `.gitattributes`. **Claude Code commite et pousse lui-même après chaque amélioration validée.** Remplace D9, D10 et les `.bat` — 07/12/2026 | Scènes et assets enfin versionnés, plus de double arborescence ni de synchronisation manuelle |
| D21 | **Mobile en portrait**, UI de référence 1080×1920 (CanvasScaler *Scale With Screen Size*, match 0,5, zone sûre respectée) — choix de Claude, Arnaud l'ayant laissé libre, 07/12/2026 | Usage à une main, listes longues (contrats, recherche) ; réversible tant que la vraie UI n'existe pas |
| D22 | **Argent manquant = découvert** pour les dépenses obligatoires (bureau, construction, pénalités), agios 1 %/mois ; **faillite** après 6 mois d'affilée à découvert ou sous −100 k€ (inflatés). Les dépenses volontaires (recherche) exigent les fonds — 07/12/2026 | Pas de blocage silencieux (ancien bug § 10-6), tension financière sans mort subite |
| D23 | **Données en JSON** (`Assets/_Project/Resources/Data/`), converties en ScriptableObjects au démarrage par `GameDatabase` ; références par identifiant texte — 07/12/2026 | Format préféré d'Arnaud, éditable sans l'éditeur Unity, prêt pour la base historique (P3) ; les ScriptableObjects restent le modèle en mémoire |
| D24 | **`GameManager` distribue le tick mensuel** dans un ordre fixe (production → recherche → contrats → finances → réputation) ; les systèmes n'écoutent plus le `TimeManager` — 07/12/2026 | Corrige les abonnements fragiles (§ 10-10) et garantit qu'un coaster terminé est livré avant le contrôle du délai |
| D25 | *Budget et avance remplacés par les honoraires (D45).* **Contrats réalistes** : exigences calées sur la technologie historique de l'époque, budget = coût estimé × marge, type de coaster imposé par le client ; recherche possible avant la date historique (plus chère) avec **brevet** (+15 réputation, +20 % sur les contrats qui l'utilisent pendant 5 ans) — 07/12/2026 | Contrats toujours réalisables et rentables pour qui a les bonnes technologies ; met en jeu le « réécrire l'histoire » du cahier des charges |
| D26 | UI prototype **construite entièrement en code** (`UIFactory`, `TestGameplayUI`), sans prefab ni câblage dans l'éditeur ; pause = temps du jeu seulement (`Time.timeScale` n'est plus touché) — 07/12/2026 | Testable sans manipulation Unity ; jetable quand la vraie UI (étape 6) arrivera |
| D27 | **Mécanique de points façon Game Dev Tycoon** pour la construction : points Sensations (orange) et Ingénierie (bleu), défauts (rouge) corrigés pendant les essais ; priorité de l'équipe (Sensations, Équilibré, Fiabilité) ; chaque type de coaster a un **profil idéal caché**, révélé après en avoir livré un ; note du public sur 10 à l'inauguration — 07/12/2026 | Demande d'Arnaud (aspect dynamique). Les points sont calculés au début de chaque mois par `CoasterManager` et seulement animés par l'UI : la logique reste testable et sauvegardable |
| D28 | **Thème clair et coloré** et **scène du bureau** dessinée en code (formes générées, pas d'images) : le décor évolue avec la réputation (couleur des murs) et les saisons, le chantier se construit dans la fenêtre — 07/12/2026 | Ludique sans attendre de graphiste ; remplaçable par de vrais sprites plus tard |
| D29 | **Présentation du mode de jeu** en 8 pages au début de chaque partie (nom de la société, contrats, Atelier, chantier, inauguration, recherche, argent), jeu en pause pendant la lecture, revisible depuis le Journal ; conseils ponctuels en bandeau — 07/12/2026 | Demande d'Arnaud |
| D30 | **Onglet Bureau = écran d'accueil** (scène animée + tableau de bord « À faire ») ; les autres onglets masquent la scène et occupent toute la hauteur ; contrats présentés en **pavés de chiffres clés** ; barre de défilement visible — 07/12/2026 | Retour d'Arnaud : contrats difficiles à lire dans la petite zone sous la scène |
| D31 | *Remplacée par D46.* **Temps au tour par tour** : le temps n'avance que quand le joueur le décide, avec 4 petits boutons en haut à gauche (+1 mois, +3, +6, +1 an). Les mois défilent un par un (0,7 s chacun, pour les animations) et l'avance s'arrête d'elle-même sur les événements importants ; un nouveau clic ou Échap l'interrompt. Remplace la pause et les vitesses ×1/×2/×3 — 07/12/2026 | Demande d'Arnaud : garder le contrôle du rythme (jeu de gestion « base de données ») |
| D32 | **Cartes de contrat compactes** (environ 300 px : difficulté + titre, client et type, 5 pavés de chiffres, ligne d'actions) pour voir au moins 2 contrats par écran ; barre du haut réduite à 150 px — 07/12/2026 | Retour d'Arnaud : trop d'espace vide, difficile de comparer les offres |
| D33 | **Écran d'accueil** au lancement : Histoire (mode actuel), Continuer l'histoire (si une partie est en cours dans la session), Bac à sable (grisé, à venir), Options, Quitter. Bouton « Menu » dans la barre du haut ; boutons de temps déplacés **à droite** — 07/12/2026 | Demande d'Arnaud ; prépare les futurs modes de jeu |
| D34 | *Option de défilement remplacée par la pause automatique (D46).* **Options** enregistrées hors sauvegarde (`GameSettings`, PlayerPrefs) : musique, effets sonores, volume, présentation au début, défilement des mois (Lent 1,2 s / Normal 0,7 s / Rapide 0,3 s). **Effets sonores synthétisés en code** (clic, pop, pièce, succès, échec) ; musique jouée si un fichier `music` est déposé dans `Resources/Audio/` — 07/12/2026 | Pas d'asset audio pour l'instant ; le réglage de la musique fonctionne déjà |
| D35 | **Arbre de recherche** : niveaux calculés depuis les prérequis, nœuds colorés par état (maîtrisée, en cours, disponible, verrouillée), fiche détaillée au toucher. Nouvelle condition **brevet requis** (`requiredPatents` dans `technologies.json`) : remplie si le joueur a déposé ce brevet, sinon quand le brevet de la concurrence expire (année historique + `PATENT_DURATION_YEARS`) — 07/12/2026 | Demande d'Arnaud ; rend les brevets stratégiques |
| D36 | **Bureau adaptatif** : en portrait, scène = 34 % de la hauteur disponible (420 à 560 px) ; sur écran large (largeur > 0,8 × hauteur, ex. fenêtre Game en paysage), scène à gauche (55 %) et tableau de bord à droite. Tableau de bord compact : chiffres clés sur une ligne, actions sur une ligne avec bouton, chantiers et laboratoire résumés — 07/12/2026 | L'affichage « écrasé » vient probablement d'une fenêtre Game en paysage (1080 px de haut une fois mis à l'échelle) |
| D37 | **Brevets distincts des technologies** : un brevet est une découverte généraliste (`PatentData`, `patents.json` : 10 brevets de 1956 à 1993), une technologie applicative l'exploite (`requiredPatents`). Découverte financée auprès d'un **bureau de recherche externe** (une à la fois, payée à la commande ; scientifiques maison plus tard). Mode Histoire : découvrable au plus tôt à `availableFromYear` et jamais plus de `PATENT_MAX_YEARS_AHEAD` (4) ans avant la date historique ; si la concurrence dépose avant la fin, l'argent est perdu. Un brevet ne bloque personne : redevance `PATENT_ROYALTY_RATE` (15 %) par brevet sur chaque recherche qui l'exploite directement ou via ses prérequis, pendant `PATENT_DURATION_YEARS` (10 ans). Le joueur paie à la concurrence ; il perçoit chaque janvier 15 % × coût × `ROYALTY_COMPETITOR_USERS` (3) pour chaque technologie apparaissant cette année-là et exploitant un de ses brevets. Supprimés : brevet obtenu en recherchant une technologie en avance, prime de 20 % sur les contrats — 07/12/2026 | Demande d'Arnaud |
| D38 | **Arbre compact** : cases de 100 px avec logo de catégorie dessiné en code (`UIIcons`), liens orthogonaux (parent → couloir au-dessus de l'enfant → flèche), badge « B » si la technologie exploite un brevet. Recherche découpée en sous-onglets Technologies / Brevets — 07/12/2026 | Lisibilité, voir plus de l'arbre d'un coup |
| D39 | **Journal = La Gazette des Manèges** (Une façon journal) + **Mon entreprise** (statistiques). Polices libres OFL (UnifrakturMaguntia pour le titre, Old Standard TT pour le texte) converties en polices TextMeshPro à l'exécution ; papier journal ambientCG Paper002 (CC0) teinté, bords jaunis et pli générés en code ; gravure procédurale de l'attraction (profil selon le type, loopings). Crédits : `docs/CREDITS.md` — 07/12/2026 | Demande d'Arnaud |
| D40 | *Formule de la valeur du joueur remplacée par D48 ; concurrents fictifs remplacés par D43.* **Concurrence simplifiée** (`CompetitorManager`, 10 entreprises fictives de 1950 à 2005) pour la Gazette et le classement : valeur mensuelle, inaugurations, dépôt des brevets historiques. **Valeur du joueur** = trésorerie nette + 1,5 × chiffre d'affaires des 12 derniers mois + 2 000 € (1950) par point de réputation + 3 × coût de ses brevets valides. Base d'un futur système de bourse — 07/12/2026 | Pas de concurrent simulé jusqu'ici ; modèle volontairement simple, à équilibrer |
| D41 | **Boutons compacts** : sous-onglets et réglages à 60 px, police 24 (`SUB_TAB_HEIGHT`, `SMALL_BUTTON_*`) — 07/12/2026 | « Arrête de créer des boutons gigantesques » |
| D42 | **Base de données historique** (`Assets/_Project/Resources/Data/History/` : `companies.json`, `parks.json`, `attractions.json`, `attraction_types.json`, `reference.json`), à compléter à la main. Les sous-types sont classés comme sur RCDB. Conventions : -1 ou "" = inconnu, `estimate` = estimation du jeu, `approx` = la source dit « environ », `partial` = fiche minimale. Lecture par `HistoryDatabase` (JsonUtility), vérification par `HistoryValidator` (C# pur, aussi exécutable hors de Unity), consultation dans l'éditeur par **Coaster Inc > Base de données** — 07/12/2026 | Demande d'Arnaud : vraie BDD, contrôle des doublons |
| D43 | **Concurrents réels** en mode Histoire, remplaçant les entreprises fictives de D40. Les entreprises entrent, changent de nom, fusionnent et disparaissent aux dates réelles (`activeFrom`/`activeTo`/`names`/`events`). Leur **valeur** est leur chiffre d'affaires réel, interpolé et converti (CPI des États-Unis → $ de 1950 × `HISTORY_MONEY_SCALE` 0,08 × inflation du jeu), multiplié par 1,2 (constructeurs) ou 2,5 (exploitants), avec un aléa rappelé vers la tendance. Le **classement est filtré par le rôle du joueur** (`PlayerRole` : bureau d'études par défaut, exploitant plus tard), avec au moins 5 concurrents par an et par rôle de 1950 à 2030 (vérifié). Les vraies montagnes russes de la base sont inaugurées dans la Gazette à leur date réelle, sous le nom d'époque de leur constructeur ; des coasters fictifs complètent (`fictionalCoastersPerYear`). Nouvelle rubrique « Vie des affaires » — 07/12/2026 | Demande d'Arnaud |
| D44 | **Concepteur ET exploitant, cumulables** (GDD v1.2 § 2.0). Pas de choix de mode : l'entreprise commence bureau d'études, peut **produire sur fonds propres** puis **vendre clé en main** ou **exploiter** l'attraction ; la première attraction exploitée ouvre **automatiquement** le mode exploitant, sans perdre le bureau d'études (modèle : groupe Mack / Europa-Park). Raccourci possible dès le début : **acheter** une attraction au catalogue d'un concurrent, très cher à l'achat et en charges mensuelles, donc difficile à rentabiliser. Aucun seuil de déblocage : la barrière est financière. Code : `CompetitorManager.PlayerIsOperator` (ne repasse jamais à faux) ; la Gazette montre le classement des bureaux d'études, et en plus celui des exploitants dès que le joueur exploite — 07/12/2026 | Demande d'Arnaud ; remplace le « rôle unique » de D43 |
| D45 | **Contrats à honoraires** (remplace le « budget » de D25 et l'avance de 30 %) : le client paie la construction, plafonnée (`Contract.costCap` = coût estimé × 1,35 à 2 ; un plan plus cher est refusé) ; le joueur touche `Contract.fee` à la livraison (35 à 100 % du coût estimé selon la difficulté), +10 % si qualité >= 80 %. **Retard** : la date limite ne fait plus échouer le contrat ; 1 à 3 mois = 20 % retenus et moitié de la réputation, 4 à 12 mois = 50 % retenus et aucune réputation, plus de 12 mois = résiliation avec indemnité de 25 % des honoraires (comme un abandon). Un chantier sur contrat ne coûte rien au joueur ; seuls les projets sans contrat (fonds propres, P1-14) sont payés au mois — 08/12/2026 | Arnaud : « un bureau d'études ne fait que concevoir, il n'achète pas de matériel » ; gains et pertes doivent être lisibles |
| D46 | *Bouton x1 / x2 remplacé par trois boutons x1, x2, x3 (D49).* **Temps en Lecture / Pause** (remplace D31 et l'option de défilement de D34) : bouton Lecture / Pause et bouton x1 / x2 dans la barre du haut, un mois = `MONTH_SECONDS` 5 s à x1, fine barre dorée d'avancement du mois. Chaque partie commence en pause. **Pause automatique** sur les événements importants (coaster terminé, recherche aboutie, brevet gagné ou perdu, contrat perdu), désactivable dans les Options. Échap = Lecture / Pause. `GameManager.IsPlaying` (choix du joueur) est distinct de `IsPaused` (fenêtre ouverte) — 08/12/2026 | Demande d'Arnaud ; il hésitait entre « lecture par défaut » et « pause par défaut » : départ en pause + pause automatique réglable combine les deux |
| D47 | **Aucun défilement** : chaque écran tient en entier, l'excès d'informations va dans des **sous-onglets**. Atelier : Tracé / Éléments / Équipe / Bilan, avec résumé (qualité, délai, coût, défauts) et boutons toujours visibles ; un réglage = une ligne compacte (`ParamRow`), pour ajouter facilement ceux que débloquera la recherche. Contrats : Mes contrats / Offres (5 offres au maximum) — 08/12/2026 | Arnaud : « que tout s'affiche à l'écran, plusieurs écrans plutôt que glisser » ; boutons de réglage trop gros |
| D48 | **Capitalisation recalculée et expliquée** (corrige D40) : trésorerie - prêts + chiffre d'affaires des 12 derniers mois x 1,2 (même multiple que les bureaux d'études concurrents) + 300 € de 1950 par point de réputation + 3 x coût des brevets valides. Détail ligne par ligne dans Journal > Mon entreprise (`CompetitorManager.GetPlayerValueBreakdown`) — 08/12/2026 | Arnaud voyait 200 000 € de valeur pour 52 300 € en caisse : la réputation (2 000 € par point) pesait environ 100 000 € |
| D49 | **Livraison décidée par le joueur** (façon Game Dev Tycoon) : à la fin du chantier, le projet passe en phase **Finitions** (`ProjectPhase.Finishing`, `CoasterProject.IsReady`) et l'événement `OnProjectReady` met le temps en pause. Le joueur touche **Livrer** (tableau de bord « À faire » ou carte du contrat) → `CoasterManager.DeliverProject` → qualité finale, inauguration, honoraires. Chaque mois d'attente corrige des défauts (comme les essais) et ajoute des points (`FINISHING_POINTS_SHARE` 4 % des points prévus, puis x `FINISHING_POINTS_DECAY` 0,6 par mois). Le retard se compte désormais au moment de la livraison (`Contract.MonthsLate` = max(0, -mois restants)). Vitesses : **trois boutons x1, x2, x3** (`TIME_SPEEDS`, `GameManager.SetSpeedIndex`) — 08/12/2026 | Demande d'Arnaud : « attendre un peu permet de réparer les bugs et d'aller gratter des points » |
| D50 | **Production à trois axes** (remplace les points Sensations / Ingénierie, la priorité de l'équipe et le profil idéal de D27-D29 et D49) : chaque projet a une difficulté technique (1 à 5) et une durée théorique ; trois axes (Ingénierie & structure, Thématisation & décors, Sécurité & automatisation) ont chacun une ligne directrice (salariés requis, générée de façon déterministe par `ProductionModel.BuildPlanning`, identique en aperçu et en production). Simulation **continue** (`CoasterManager.Simulate`, appelée à chaque image par `GameManager.UpdateTime`) : vitesse = min(1, effectif / requis), bugs hors tolérance (0,6 salarié), 0 salarié = arrêt. Qualité = plan x (0,6 + 0,4 x alignement) + finitions - bugs. Finitions : les salariés restés dessus corrigent les bugs. 6 salariés fixes (`STARTING_STAFF`) en attendant l'embauche. UI : Atelier > Production (3 graphiques `AxisChart` à gauche, plan `BlueprintView` par paliers de 25 % à droite), page Planning (aperçu), tableau de bord « Équipe à affecter » — 08/12/2026 | Arnaud : « retravailler complètement le système de bulles pour ne pas copier », système de courbes façon oscilloscope |
| D51 | **Salariés individuels, le fondateur seul au départ** (corrige D50, qui supposait 6 salariés) : `StaffMember` (compétence par axe, 1 = moyen), le fondateur a 1 partout ; + affecte le salarié libre le plus compétent sur l'axe, - retire le moins compétent ; charge d'un axe (`AxisState.force`) = somme des compétences. Lignes directrices en pics successifs (ingénierie, thématisation, sécurité) qui s'élargissent et se chevauchent avec la difficulté (`GUIDELINE_PEAK_*`, `GUIDELINE_WIDTH_*`), à zéro sous `GUIDELINE_IDLE`. Vitesse en sous-effectif = (charge + tolérance) / besoin ; axe **bloqué** si personne et besoin > tolérance — 08/12/2026 | Arnaud : « au début du jeu il n'y a que le personnage initial… il peut travailler sur un axe un mois puis changer pour un autre ; chaque salarié aura des capacités variables selon l'axe » |
| D52 | **Peaufinage après l'objectif et série parfaite** : sur un axe terminé, la charge restante corrige les bugs et ajoute `AxisState.polish` (taux `AXIS_POLISH_RATE` x charge x (1 - polish / `AXIS_POLISH_MAX`), plafond 3 % par axe), y compris pendant la production des autres axes ; remplace `FINISHING_POLISH_*`. Série parfaite (`CoasterProject.streak` / `bestStreak`) : tous les axes en cours alignés, sans bug ; bonus `bestStreak` x `STREAK_QUALITY_PER_MONTH`, plafond `STREAK_QUALITY_MAX`. Qualité = plan x alignement + peaufinage + série - bugs. Événement `OnAxisCompleted`. UI : étoiles dessinées (`CurveGraphic.Star`), « Objectif atteint ! » doré, rebond et « Bug ! » rouge, avatars sur les axes, légende — 10/12/2026 | Arnaud : « améliorer un tout petit peu encore son projet même après avoir atteint l'objectif » ; interface « la plus ludique possible » |
| D53 | **Salariés et recrutement (étape 5)** : `StaffManager` (singleton, tick après la production) possède les salariés (déplacés de `CoasterManager`, qui garde l'affectation : `AddStaff`, `RemoveStaff`, `AssignStaff`, `Unassign`, `RefreshForces`). Candidats tous les `CANDIDATES_REFRESH_MONTHS`, salaire = `STAFF_SALARY_BASE` x moyenne^`STAFF_SALARY_EXPONENT` x inflation, ajouté aux dépenses mensuelles de `FinanceManager` ; embauche = 1 mois, licenciement = 2 mois ; progression `STAFF_XP_PER_MONTH` sur l'axe travaillé, plafond `STAFF_SKILL_MAX`. UI : Atelier > Équipe (Mes salariés / Recrutement), grille 2 colonnes sans défilement — 10/12/2026 | Feuille de route, étape 5 |
| D54 | **Sauvegarde JSON (étape 4)** : `SaveManager` (statique) écrit `GameSaveData` (tous les `GetSaveData`) dans `persistentDataPath/{autosave,sauvegarde}.json` via un fichier temporaire. `GameManager.SaveGame/LoadGame/AutoSave` ; autosave tous les `AUTOSAVE_EVERY_MONTHS`, à l'accueil, à la sortie, sur `OnApplicationPause(true)` ; supprimée à la faillite. Chargement en pause. Accueil : « Continuer » recharge la plus récente ; Mon entreprise : bouton Sauvegarder — 10/12/2026 | Feuille de route, étape 4 |
| D55 | **Types d'attractions (60)** : `coasters.json` décrit désormais tous les types (familles coaster, flat, tower, water, dark, transport ; la classe reste `CoasterData`), avec technologies et brevets requis, coût et durée de recherche, `designMonthsMin/Max` (conception), `buildMonths` (construction sur site, **non utilisé**), poids des trois axes. Déblocage par `ResearchManager` (`TechnologyManager.CanResearchRide`, `UnlockRide`) ; brevets d'autrui = redevance au lancement du projet (`PatentManager.PayRideRoyalty`, `RIDE_ROYALTY_*`). Contrats : `CONTRACT_UNLOCKED_SHARE` 25 % de types maîtrisés, sinon types existants (`yearInvented` atteint ou maîtrisés) dont la lignée de brevets est découverte (`ContractSystem.PickRideType`). Les 108 attractions de la base historique ont un `rideTypeId`. Durées : estimations recoupées (coaster101.com, manufacturing-today.com sur GCI, licensinginternational.org, zprollercoaster.com) ; bois 6 à 10 mois de conception — 12/12/2026 | Arnaud : « tout type d'attraction que l'on trouve dans un parc », « je n'y crois pas du tout à la conception d'une attraction en 3 mois » |
| D56 | **Ressources humaines** : deux métiers (`StaffMember.job` : concepteur, chercheur ; 30 % des candidats sont chercheurs), spécialité (`StaffManager.Specialty`, généraliste si écart < `GENERALIST_GAP` 25 %), moral (`MORALE_*` : cible = base + écart de salaire au marché - ennui ; productivité `PRODUCTIVITY_MIN/MAX` ; démission sous `MORALE_QUIT_THRESHOLD`), augmentation (`RAISE_RATE`), formation (`TRAINING_*`, absent de l'Atelier pendant la formation), `MAX_STAFF` 60. UI : onglet **Équipe** (synthèse, filtres, tri par colonne, pages au lieu du défilement, fiche du salarié, recrutement) ; `StaffBoard` (spécialité x disponibles / occupés) dans l'Atelier avec glisser-déposer (`StaffDrag`, `StaffDropTarget`) — 12/12/2026 | Arnaud : « voir tous mes salariés en un clin d'œil », « partie RH… plusieurs dizaines de salariés » |
| D57 | **Recherche par équipes** : `ResearchManager` gère tous les projets (technologies, types, brevets). Laboratoire interne = un projet, puissance = somme des compétences de recherche x productivité, coût = `RESEARCH_INTERNAL_COST_SHARE` 50 % ; quatre centres externes (`ResearchManager.Centers`, ouverts en 1950, 1950, 1965, 1985 ; 2 à 10 chercheurs ; marge 20 % à 110 % ; retard 25 % à 3 % par mois), un projet chacun. Travail = mois de référence x `RESEARCH_REFERENCE_TEAM`. La course aux brevets reste : un brevet en recherche est perdu (argent compris) quand la date historique arrive — 12/12/2026 | Arnaud : « le temps de recherche dépend du nombre de chercheurs salariés ou d'un centre extérieur qui facture une marge » |
| D58 | **Compétences en points et Atelier sans défilement** : compétences de 0 à `STAFF_SKILL_MAX` (150) points par axe ; charge sur la courbe = points / `SKILL_POINTS_PER_STAFF` (100 points = 1, 130 = 1,3) ; un débutant a environ 100 points répartis sur les trois axes (`CANDIDATE_TOTAL_MIN/MAX`, + jusqu'à `CANDIDATE_REPUTATION_POINTS` selon la réputation) ; le fondateur a 100 partout ; salaire = `STAFF_SALARY_BASE` x (total / 100)^`STAFF_SALARY_EXPONENT` ; anciennes sauvegardes converties (x100). Écran Production : barre de résumé en haut (étoiles et qualité, avancement, bugs, Livrer), titre, graphiques à gauche dont la hauteur s'adapte à l'écran, tableau de l'équipe au-dessus du plan à droite. Page Planning : aperçus côte à côte, réduits si besoin (`FitPlanningCharts`). Espacement resserré dans l'Atelier — 13/12/2026 | Arnaud : « compétences quantifiées en points… 100 points = la courbe à 1 », « tableau des salariés au-dessus du plan », « tout doit rentrer sur un écran » |
| D59 | **Deux plateformes : Android (portrait) et PC (paysage)**. Échelle de l'interface selon l'orientation (`UIFactory.ApplyScreenProfile`, CanvasScaler en mode *Expand*) : portrait = au moins 1080 x 1920 unités, paysage = au moins 1920 x 1200 (16:9 : 2133 x 1200) ; recalculée quand la fenêtre change de taille. Paysage : barre d'onglets compacte (92 au lieu de 150), Bureau avec scène réduite (32 % de la largeur) et tableau de bord sur deux colonnes, `ReflowColumns` (Bureau, Mon entreprise), Gazette en double page, arbre des technologies resserré (`ResearchTree` maxHeight, nœuds compacts), grilles Attractions et Brevets de 3 à 8 colonnes selon la place. Android verrouillé en portrait ; PC : fenêtre redimensionnable, plein écran fenêtré — 13/12/2026 | Arnaud : « sortir le jeu en version PC et en version téléphone Android, adapte les dimensions d'interface » |
| D67 | **Exigences au hasard et publics cohérents** (Arnaud, 17/12 ; GDD § 2.1.6) : `ContractRequirements` à 0 = rien d'imposé, `minDecorLevel` et `minAutomationLevel` ajoutés, tirage `ContractSystem.KeepSome`. Les exigences **peuvent contredire le public visé** (voulu par Arnaud : ne pas les borner par les attentes). Budget et délai sur le cahier des charges complet (`IdealCost`). Paires de publics : `AudienceSystem.PAIRS` |
| D66 | **Huit clientèles** (GDD § 2.1.6, accord d'Arnaud, 17/12) : Tout-petits, Seniors, Touristes, Chasseurs de records, arrivée par époque (`AudienceSystem.ArrivalYear`, événement `ContractSystem.OnAudienceArrived`), critère indifférent (`Cares`, poids dans `Fit`), honoraires `RECORD_HUNTERS_FEE`. L'énumération `Audience` est sauvegardée en nombre : toujours ajouter à la fin |
| D65 | **Glossaire illustré** (GDD § 2.1.9, demande d'Arnaud, 16/12) : `Resources/Data/glossary.json` (présentation, dates clés, exemplaires, photos par décennie des 60 types), lu par `GlossaryDatabase` ; `GlossaryPanel` (accueil et fiche d'une attraction), `RidePhotoView` (photo, légende, crédit). Photos Wikimedia Commons recadrées en 800 x 500 dans `Resources/Photos` ; crédit obligatoire affiché et repris dans `docs/CREDITS.md` |
| D64 | **La hauteur limite la vitesse, sauf lancement** (GDD § 2.1.8, demande d'Arnaud, 16/12) : `CalculationSystem.GravitySpeed` / `HeightForSpeed` / `LaunchSystems`, `CoasterDesign.launchTechId` ; systèmes payants portés par les technologies (`TechnologyData.launchSpeed`), compris dans le prix des types lancés par nature (`CoasterData.launchTechId`). Même session : arbre de recherche refait en frise (décennies x domaines, deux pages) |
| D63 | **Dimensions qui progressent avec les technologies** (GDD § 2.1.7, demande d'Arnaud, 15/12) : `CalculationSystem.SizeCaps` interpole entre l'origine du type (`maxTrackLength`, `maxHeight`) et sa limite (`limitTrackLength`, `limitHeight`) au prorata des `heightShare` / `lengthShare` des technologies maîtrisées apparues après l'invention du type. Réglage et exigence de **hauteur** pour les montagnes russes. Cinq nouvelles technologies. Vitesse et hauteur restent indépendantes (pas de lien physique) |
| D62 | **Réglages à coulisser** dans Planification > Ingénierie (demande d'Arnaud, 15/12) : longueur et vitesse se règlent en faisant glisser un wagon sur un rail (`ParamSlider`), drapeau à l'exigence du client, rail vert si elle est tenue, orange sinon, résumé recalculé en direct, boutons - / + pour un cran. Exigences affichées à côté de chaque réglage et non plus dans le bandeau, qui ne garde que le temps restant et la clientèle visée (honoraires retirés) |
| D61 | **Clientèles et attentes cachées** (GDD § 2.1.6) : chaque contrat vise une ou deux clientèles (80 / 20 %) ; attentes cachées par clientèle x type sur cinq paramètres concrets (vitesse, taille, inversions, décors, automatisation) ; qualité du plan = 30 % technique + 70 % adéquation ; attentes dévoilées à 95/100, pour ce couple seulement, consultables dans Contrats > Clientèles. Paramètres concrets par compétence, sans curseur abstrait ; plus ils sont élevés, plus l'axe demande de compétences. Renommages : Planification / Conception — 13/12/2026 | Arnaud : « attentes cachées d'un client à différencier des exigences minimales énoncées » ; « Paramètres concrets seuls » |
| D60 | **Téléphone en paysage uniquement** (remplace le portrait de D59 pour Android) : orientation automatique limitée aux deux sens paysage. Le jeu est donc en paysage sur PC et sur téléphone ; la mise en page portrait reste en secours (fenêtre PC plus haute que large). **Point ouvert** : lisibilité sur téléphone. En paysage, l'interface fait 1 200 unités de haut ; sur un téléphone de 1 080 pixels (environ 400 ppp), un texte de 24 unités mesure environ 22 pixels, soit nettement moins que le corps conseillé sur Android (14 sp, environ 37 pixels). À vérifier sur le téléphone d'Arnaud ; si c'est trop petit, prévoir un profil « téléphone » (`Application.isMobilePlatform`) avec une interface plus grande et davantage de sous-onglets — 13/12/2026 | Arnaud : « il serait mieux que le jeu soit uniquement en mode paysage pour le téléphone » |

---

## 8. Problèmes rencontrés et solutions

| Problème | Cause | Solution appliquée / recommandée |
|---|---|---|
| `error CS0579: Duplicate 'Tooltip' attribute` (GameManager, février) | Attributs `[Tooltip]` en double | Fichier corrigé. Le GameManager a été réduit au seul FinanceManager à ce moment-là |
| `'GameManager' does not contain a definition for 'Time'` (FinanceManager) | Références à des managers pas encore créés | `RecordTransaction` utilise temporairement `System.DateTime.Now` ⚠️ **jamais remis sur la date de jeu** |
| Warning `FindObjectOfType` obsolète | API Unity récente | Remplacé par `FindFirstObjectByType` |
| **`InvalidOperationException: You are trying to read Input using the UnityEngine.Input class, but you have switched active Input handling to Input System package`** (`GameManager.Update`, `Input.GetKeyDown(KeyCode.Escape)`) | Le package Input System est actif et le code utilise l'API legacy | Rapide : *Edit → Project Settings → Player → Other Settings → Active Input Handling → **Both*** (redémarrage d'Unity). Une version de février protégeait la ligne par `#if ENABLE_LEGACY_INPUT_MANAGER`, mais **l'erreur est réapparue en avril**, donc ce garde n'était plus dans le code. Arnaud **ne se souvenait pas** du correctif. **[VÉRIFIÉ 07/12]** « Both » est appliqué localement (`activeInputHandler: 2`) ; la copie `config/` du repo Git est encore à 1 (Input System seul). **Correctif durable recommandé** : migrer vers `UnityEngine.InputSystem` (`Keyboard.current.escapeKey.wasPressedThisFrame`, retour Android) |
| Écran bleu au Play, aucun log | Aucune UI (normal) et aucun GameObject GameManager ni script de test dans la scène | Créer la scène, le GameObject `GameManager` et le script de test. Le bleu est la caméra par défaut |
| `git commit` → « no changes added to commit » | `git add` oublié ; fichier `gitignore` sans le point | `git add .` ; renommer en `.gitignore` |
| Projet Unity « trop lourd » pour GitHub ; `Filename too long` dans `unity/Library/PackageCache/...` | Tout le projet copié, `Library/` compris | Suppression de `unity/` ; seuls `scripts/` et `config/` sont poussés (D9). En option : `git config --global core.longpaths true` |
| Warnings `LF will be replaced by CRLF` | Fins de ligne Windows / Unity | Sans gravité. Un `.gitattributes` a été proposé, **pas fait** |
| PowerShell : `cd chemin/vers/ton/projet` introuvable ; `fatal: not a git repository` | Chemin d'exemple collé tel quel ; le projet Unity n'est pas un repo (le repo est dans `Git\Coaster-inc`) | Utiliser les vrais chemins entre guillemets ; lancer git depuis `Git\Coaster-inc` |
| `.\Git\sync-to-git.bat` non reconnu | Le `.bat` est dans `Git\Coaster-inc\` | `& ".\Git\Coaster-inc\sync-to-git.bat"` depuis la racine Unity |
| `TimeManager.cs` absent de `git status` | Unity et le repo sont deux dossiers distincts | Lancer `sync-to-git.bat` |
| `TestGameplayUI` introuvable dans *Add Component* | Fichier déposé dans le repo Git, pas dans `Assets` | Création de `sync-from-git.bat` (Git → Unity) ; attendre la recompilation (*Assets → Refresh* / Ctrl+R) |
| Impossible de glisser les textes dans l'Inspector de `TestGameplayUI` | *UI → Text* crée du **TextMeshPro**, le script attendait `UnityEngine.UI.Text` | Script converti en `TMP_Text` / `TextMeshProUGUI` (D12) |
| Boutons Pause / 1x / 2x / 3x non cliquables | Le Panel `ContractList` est rendu par-dessus et intercepte les clics | Placer les boutons **sous** le Panel dans la Hierarchy (plus bas = dessiné au-dessus) ou désactiver *Raycast Target* sur l'image du Panel. **[VÉRIFIÉ 07/12]** Dans la scène, les boutons sont désormais **sous** `ContractList` dans la Hierarchy : probablement corrigé, à confirmer en Play |
| Log de l'UI de test illisible | UI de test sommaire | Non traité : à revoir avec la vraie UI |
| Claude ne peut pas lire GitHub (sous-dossiers, raw) | Blocage côté GitHub pour les requêtes non authentifiées | ZIP uploadé (obsolète avec Claude Code) |

---

## 9. Ce qui reste à faire, par ordre de priorité

### P0 : Reprise et stabilisation (à faire en premier)
1. ✅ **Fait le 7 décembre 2026, voir § 12.** **Faire l'état des lieux réel.** Comparer `Assets\_Project\Scripts` (Unity) et `Git\Coaster-inc\scripts` : fichiers présents, différences, scripts de test, scènes existantes (`Assets/_Project/Scenes`), réglage *Active Input Handling*, version d'Unity. Montrer le résultat à Arnaud. Lui demander ce qu'il a fait depuis avril.
2. **Mettre en place le workflow Git pour Claude Code.** Proposer à Arnaud de passer la racine Unity en repo Git (§ 3) ou de garder les `.bat`. Ajouter un `.gitattributes`. Mettre à jour le `README.md` du repo, qui décrit encore `unity/`. Commiter l'état de départ.
3. **Corriger durablement l'Input System** : migrer `GameManager.Update()` vers le nouveau package, en gérant aussi le bouton retour Android. À défaut, garder un `#if ENABLE_LEGACY_INPUT_MANAGER` et vérifier « Both ».
4. **Brancher les finances sur le temps** : abonner `FinanceManager.ProcessMonthlyFinances()` à `TimeManager.OnMonthPassed` (salaires, bureau à 5 000 €/mois, remboursements de prêts) et dater les transactions avec la date de jeu au lieu de `DateTime.Now`.
5. **Ajouter `GetSaveData()` et `LoadFromSaveData()` à `FinanceManager`** pour respecter le pattern.
6. **Fiabiliser les abonnements aux événements.** Dans `OnEnable`, si `TimeManager.Instance` n'existe pas encore, l'abonnement est silencieusement perdu (dépendance à l'ordre d'ajout des composants). Il faut s'abonner dans `Initialize()` ou `Start()`, ou bien faire brancher les abonnements par le GameManager, avec protection contre le double abonnement.
7. **Réparer l'UI de test** : boutons cliquables, log lisible. Vérifier que la vitesse ×2/×3 et la pause marchent. Vérifier la cohérence entre `GameManager.SetPause` (`timeScale = 0`) et `TimeManager.SetPaused`.
8. **Tester sur le téléphone Android** (build de développement) dès que la boucle tourne.

### P1 : Boucle de gameplay de la Partie 1 (MVP Alpha du GDD)
9. **Conception de coaster minimale** (`CoasterManager` + `CalculationSystem`). Le joueur choisit un type (`CoasterData`), des paramètres (vitesse, longueur, inversions, trains) et des technologies. Le système calcule le coût, le délai, le plaisir, la capacité et les synergies, avec les méthodes déjà présentes dans `CoasterData` et `TechnologyData`. **Il permet enfin de livrer un contrat** via `ContractSystem.DeliverContract`. **C'est le chaînon manquant : aujourd'hui, tout contrat accepté échoue.**
10. **Corriger les incohérences de `ContractSystem`** (§ 10) : `reputationReward` inutilisé, types `FairPresentation` et `License` jamais générés, statut `Lost` réutilisé pour l'expiration, nombres magiques, pénalité ignorée si l'argent manque.
11. **`TechnologyManager` + arbre de recherche** : recherche en cours, coût et durée, prérequis, disponibilité par année, **brevets** (premier découvreur : bonus de 20 % de revenus et +15 de réputation pendant 5 ans).
12. **Premier contenu en ScriptableObjects** : environ 5 types de coasters et 20 technologies datées historiquement (1950→). Créer aussi un outil d'import JSON/CSV vers les ScriptableObjects si c'est utile (format préféré pour les données).
13. **`EmployeeManager`** : embauche, rôles (`EmployeeRole`), niveaux (`SkillLevel`), salaires (2 000 € × 1,2 par niveau), plafond de 3 employés au départ. Effets sur la recherche (+15 % par chercheur) et sur la conception.
14. **Production sur fonds propres** (GDD § 2.0, D44) : construire une attraction sans client, puis la **vendre clé en main** (marge plus forte, risque d'invendu) ou **l'exploiter** (billetterie, charges mensuelles). La première exploitation met `CompetitorManager.PlayerIsOperator` à vrai : mode exploitant ouvert, bureau d'études conservé. Prévoir aussi l'**achat d'une attraction au catalogue d'un concurrent** dès le début (prix très élevé + charges mensuelles lourdes).

### P2 : Sauvegarde, vraie UI, notifications
15. **`SaveManager`** : sauvegarde JSON locale (10 slots, autosave toutes les 5 min), qui agrège les `GetSaveData()` de tous les managers. Le concevoir **prêt pour le cloud** (cross-platform : PlayFab ou Firebase envisagés).
16. **Vraie UI mobile-first façon Console Tycoon** : dashboard (trésorerie, revenus et dépenses mensuels, réputation et classement, notifications, accès rapides Conception / Recherche / Parcs / Employés / Statistiques), atelier de conception, arbre de recherche, navigation par onglets en bas. Prefabs, TMP, Canvas Scaler. Remplacer `TestGameplayUI`.
17. **Système de notifications** (`NotificationType`/`NotificationPriority`, toast 3 s, popup 5 s, 5 au maximum) et `EventManager` si nécessaire.
18. **Rééquilibrage du rythme** : 60 s par an est un réglage de test.

### P3 : Monde vivant
19. **Base historique** en JSON dans `StreamingAssets/Database/` (`coasters.json`, `technologies.json`, `events.json`, `timeline.json`) + `HistoricalEventData`. Événements : Disneyland en 1955, crise pétrolière de 1973 à 1979, premier looping moderne en 1976, Euro Disney en 1992, premiers lancements LIM, ère des méga-coasters, COVID en 2020… **Vérifier les faits et dates sur RCDB.**
20. **`RandomEventSystem`** : 15 % de chance par mois, 5 % d'événements critiques. Accidents, météo, célébrités.
21. **`MarketTrendSystem`** : tendances de 3 ± 1 ans, +30 % / −15 % de popularité.
22. **`CompetitionSystem`** : 8 fabricants (Vekoma, B&M, Intamin, Gerstlauer, Mack, Arrow, RMC…) et 12 opérateurs de parcs IA. Agressivité de 0,6, une action tous les 90 jours. Classement mondial.
23. **Prix annuels** (type Golden Ticket ou IAAPA) et `ReputationManager.OnAwardWon`.

### P4 : Partie 2, les parcs
24. Fêtes foraines (premiers revenus d'exploitation).
25. `ParkManager` / `ParkData` (ouvert automatiquement à la première attraction exploitée, sans seuil : D44) : création (petit parc 1 M€, régional 5 M€, national 20 M€), billetterie de 10 € à 150 €, infrastructures, thèmes, employés, marketing, spectacles, restauration, capacité (5 k, 15 k, 50 k visiteurs par jour), 10 parcs au maximum.
26. Localisation et démographie (rayon de 500 km), concurrence, restrictions régionales (`bannedRegions`, hauteur maximale, fiscalité, météo).
27. Achat d'attractions concurrentes ; **rachat et vente de parts** de parcs.
28. Partenariats de marques (`BrandPartnership`).

### P5 : Bonus et long terme
29. Sauvegarde cloud, templates de coasters, galerie communautaire (statistiques), storylines procédurales, vue 2D isométrique, version PC, succès et classements, localisation.
30. **Outillage** (quand Arnaud le demandera) : VS Code Tasks (`Ctrl+Shift+B`), éventuellement une CI GitHub Actions.
31. **Mettre à jour le GDD** (`docs/GDD_Coaster_Inc_v1.1.md` + `CHANGELOG.md`) à chaque décision de design.

---

## 10. Dette technique et bugs connus dans le code

1. **Les contrats ne peuvent pas réussir.** Aucun appel à `DeliverContract` dans le jeu : chaque contrat accepté échoue au délai, avec −50 % de l'avance et −5 de réputation. C'est la priorité P1-9.
2. **`Contract.reputationReward` est calculé** (×1, ×2, ×4, ×8 selon la difficulté) **mais jamais utilisé.** `CompleteContract` appelle `OnContractCompleted()`, qui donne un gain fixe de +2 (+4 si exceptionnel).
3. **`GetRandomContractType`** : `Random.Range(0, 3)` ne produit jamais `FairPresentation` ni `License`.
4. **L'expiration d'une offre** prend le statut `ContractStatus.Lost`, sémantiquement destiné à « perdu face à un concurrent ».
5. **Nombres magiques dans `ContractSystem`** : 6 contrats disponibles au maximum, 3 actifs, avance de 30 %, validité de 2 mois. La constante `CONTRACT_VALIDITY_DAYS` (60) n'est pas utilisée. Les budgets, durées, exigences et pondérations sont codés en dur.
6. **Pénalité d'échec** : `FinanceManager.RemoveMoney` **refuse silencieusement** quand les fonds sont insuffisants. La pénalité n'est alors pas appliquée. Il faut décider de la règle : dette, découvert, faillite ?
7. **`FinanceManager.ProcessMonthlyFinances()` n'est jamais appelé.** Aucune dépense mensuelle n'est prélevée.
8. **`FinanceManager.RecordTransaction`** utilise `System.DateTime.Now` au lieu de la date de jeu.
9. **`FinanceManager` n'a pas de `GetSaveData()` ni de `LoadFromSaveData()`.** `GameManager.SaveGame` et `LoadGame` sont vides. Aucun `SaveManager`.
10. **Abonnements dans `OnEnable`** dépendants de l'existence préalable de `TimeManager.Instance` : un risque d'abonnement manqué en silence. Aucune protection contre le double abonnement si `OnEnable` se répète.
11. **`TimeManager.OnDayPassed`** se déclenche une fois par mois seulement (`currentDay` vaut toujours 1). C'est trompeur. Les constantes exprimées en jours (`*_DAYS`) supposent une granularité qui n'existe pas.
12. **`Input.GetKeyDown`** dans `GameManager.Update` (conflit avec l'Input System).
13. **Pause en double** : `GameManager.SetPause` agit sur `Time.timeScale` **et** sur `TimeManager`. Il faut vérifier `SetTimeSpeed` (la version de février jouait aussi sur `timeScale`, ce qui multiplierait les vitesses).
14. **Namespaces et emplacements hétérogènes** :
    - les enums sont dans `CoasterInc`, mais `ReputationLevel` est dans `ReputationManager.cs` et `ContractDifficulty` dans `ContractSystem.cs` ;
    - les managers sont dans `Core/` alors qu'un dossier `Managers/` existe (vide) ;
    - `TestGameplayUI` est dans `UI/` au lieu de `Test/`.
    - À harmoniser avec l'accord d'Arnaud, sans casser les `.meta` ni les références de scène.
15. **`GameManager.Time`** masque `UnityEngine.Time` dans `GameManager` (piège de lisibilité).
16. **Doublon possible de démarrage de partie** si `TestGameManager`, `DebugUI` et `TestGameplayUI` sont présents ensemble.
17. **`README.md` du repo obsolète** (décrit un dossier `unity/`, des placeholders `TON_USERNAME`, une liste « En cours » dépassée).
18. **Deux `.sln`** à la racine Unity (`Coaster Inc.sln` et `CoasterInc.sln`) : probablement un doublon.
19. **Données historiques non vérifiées** : les années de déblocage des types de coasters dans `ContractSystem`, et le tableau du GDD (Flight of Fear et premier LIM, par exemple) sont à recouper sur RCDB.

---

20. **Phase de construction sur site non développée** (D55) : chaque type a sa durée `buildMonths` (`CoasterData.siteBuildMonths`), affichée mais sans effet. À intégrer avec le mode exploitant (chantier, coût de construction, inauguration différée).
22. **À FAIRE : droit d'usage d'un brevet (licence)** (demande d'Arnaud du 12/12) : un contrat ne doit être acceptable que si le joueur a recherché toutes les technologies et tous les brevets nécessaires, **ou** a obtenu auprès du concurrent titulaire le droit d'usage du brevet (négociation, prix, durée, refus possible). En attendant, la redevance automatique (`PatentManager.PayRideRoyalty`, D55) tient lieu de licence : un type dont un brevet appartient à un concurrent reste recherchable.
23. **FAIT le 13/12 (D58) — Atelier sans défilement** (demande d'Arnaud du 12/12) : l'écran Production (3 graphiques + plan + tableau des salariés) et la page Planning obligent à faire coulisser l'écran. Revoir la mise en page (graphiques plus compacts, tableau des salariés repliable ou en sous-onglet, plan plus petit) pour que tout tienne, y compris dans un Game view paysage.
24. **À SUPPRIMER avant la sortie : le CONTRAT TEST** (onglet Contrats > Contrat test) : Planification avec toutes les recherches faites, pour essayer l'interface ; jamais sauvegardé ni lançable. Supprimer `Assets/_Project/Scripts/UI/TestGameplayUI.TestContract.cs`, puis chercher « CONTRAT TEST », `isTest` et `TEST_CONTRACT_ID` dans le code.
25. **Équilibrage vu avec le contrat test** : la qualité technique atteint vite 100 % avec toutes les technologies ; les bonus de vitesse s'additionnent trop (strata jusqu'à 283 km/h).
21. **Durées et coûts des 60 types = estimations** (`estimate: true`) : à affiner en jouant et avec de meilleures sources.

## 11. Annexes

### 11.1 Constantes d'équilibrage (`GameConstants`, état de février 2026)

| Domaine | Constante | Valeur |
|---|---|---|
| Général | `STARTING_YEAR` / `ENDING_YEAR` | 1950 / 2030 |
| | `STARTING_MONEY` | 50 000 (€) |
| | `STARTING_REPUTATION` | 10 |
| | `STARTING_MAX_EMPLOYEES` | 3 |
| | `YEAR_DURATION_SECONDS` | 60 (1 min réelle = 1 an) |
| | `DAYS_PER_YEAR` | 365 |
| Finances | `EMPLOYEE_BASE_SALARY` | 2 000 / mois |
| | `SALARY_SKILL_MULTIPLIER` | 1,2 (+20 % par niveau) |
| | `OFFICE_MONTHLY_COST` | 5 000 |
| | `OFFICE_EXPANSION_MULTIPLIER` | 1,5 |
| | `LOAN_INTEREST_RATE` / `MAX_LOAN_AMOUNT` | 0,05 / 500 000 |
| Coasters | `MIN_/MAX_COASTER_BASE_COST` | 10 000 / 5 000 000 |
| | `MIN_/MAX_DESIGN_TIME_DAYS` | 7 / 365 |
| | `MIN_/MAX_PRODUCTION_TIME_DAYS` | 30 / 730 |
| | `MAINTENANCE_RATE` / `WEAR_FACTOR_PER_YEAR` | 0,08 / 1,05 |
| | `PLEASURE_WEIGHT_SPEED / INVERSIONS / DURATION / INNOVATION` | 0,3 / 0,25 / 0,15 / 0,3 |
| | `COST_PER_METER` | 1 000 |
| | `MAX_INVERSIONS` | 14 (record The Smiler) |
| Réputation | `MIN_/MAX_REPUTATION` | 0 / 100 |
| | `REPUTATION_GAIN_CONTRACT` / `_AWARD` | 2 / 10 |
| | `REPUTATION_LOSS_FAILED_CONTRACT` / `_ACCIDENT` | 5 / 15 |
| | `REPUTATION_DECAY_RATE` | 0,02 par an |
| Recherche | `TECH_BASE_COST` / `TECH_BASE_TIME_DAYS` | 5 000 / 30 |
| | `MAX_CONCURRENT_RESEARCH` / `RESEARCHER_SPEED_BONUS` | 1 / 0,15 |
| Contrats | `CONTRACTS_PER_MONTH_AVG` ± `CONTRACTS_VARIANCE` | 3 ± 1 |
| | `CONTRACT_VALIDITY_DAYS` | 60 (non utilisé) |
| | `CONTRACT_PROFIT_MARGIN` | 0,25 |
| | `CONTRACT_FAILURE_PENALTY` | 0,5 (de l'avance) |
| Parcs | `SMALL_/REGIONAL_/NATIONAL_PARK_BASE_COST` | 1 M / 5 M / 20 M |
| | `MAX_OWNED_PARKS` | 10 |
| | `MIN_/MAX_TICKET_PRICE` | 10 / 150 |
| | `PARK_INFLUENCE_RADIUS_KM` | 500 |
| | `*_PARK_DAILY_CAPACITY` | 5 000 / 15 000 / 50 000 |
| Événements | `RANDOM_EVENT_PROBABILITY` / `CRITICAL_EVENT_PROBABILITY` | 0,15 / 0,05 par mois |
| | `ECONOMIC_CRISIS_IMPACT` / `CRISIS_DURATION_YEARS` | −0,3 / 2 |
| Compétition | `NUM_COMPETITOR_MANUFACTURERS` / `_PARKS` | 8 / 12 |
| | `AI_AGGRESSIVENESS` / `COMPETITOR_ACTION_FREQUENCY_DAYS` | 0,6 / 90 |
| Tendances | `TREND_DURATION_YEARS` ± `TREND_VARIANCE_YEARS` | 3 ± 1 |
| | `TREND_POPULARITY_BONUS` / `_PENALTY` | +0,3 / −0,15 |
| Brevets | `PATENT_DURATION_YEARS` / `PATENT_REVENUE_BONUS` / `PATENT_REPUTATION_BONUS` | 5 / 0,2 / 15 |
| UI | `NOTIFICATION_TOAST_DURATION` / `_POPUP_DURATION` / `MAX_NOTIFICATIONS_DISPLAYED` | 3 s / 5 s / 5 |
| Sauvegarde | `AUTOSAVE_FREQUENCY_MINUTES` / `MAX_SAVE_SLOTS` / `DEFAULT_SAVE_FILENAME` | 5 / 10 / `CoasterInc_Save` |
| Debug | `DEBUG_MODE` | `true` dans l'éditeur, `false` en build |
| | `TIME_SPEED_MULTIPLIER` / `DEBUG_INFINITE_MONEY` | 1 / false |

### 11.2 Énumérations (`Enums.cs`)
- `CoasterType` : Wooden, Steel, Inverted, Launched, Flying, Spinning, Dive, Wing, Hybrid, Bobsled, WildMouse
- `TechnologyCategory` : Speed, Track, Restraint, Launch, Braking, Element, Train, Capacity, Safety, Marketing
- `TechnologyDifficulty` : Basic, Intermediate, Advanced, Expert
- `EventType` : TechnologyUnlock, MarketCrisis, CompetitorAction, CelebrityVisit, Accident, Weather, Regulation, ParkOpening, Award, Patent
- `EventSeverity` : Positive, Neutral, Negative, Critical
- `ContractType` : BidContract, DirectOrder, Partnership, FairPresentation, License
- `ContractStatus` : Available, Pending, Won, Lost, InProgress, Completed, Failed
- `EmployeeRole` : Engineer, Researcher, Marketer, ProjectManager, Accountant, Designer
- `SkillLevel` : Trainee, Junior, Intermediate, Senior, Expert
- `ParkType` : Small, Regional, National, International, ThemePark, WaterPark
- `ParkStatus` : Planning, Construction, Open, Seasonal, Renovation, Closed
- `ParkFacility` : Parking, Hotel, Restaurant, Shop, Entertainment, Transport
- `ParkTheme` : None, Western, SciFi, Fantasy, Historical, Adventure, Cartoon, Horror, Nature, Medieval, Futuristic
- `CompetitorType` : Manufacturer, ParkOperator
- `MarketTrend` : Rising, Stable, Declining, Boom, Crash
- `Season` : Spring, Summer, Autumn, Winter
- `Region` : NorthAmerica, SouthAmerica, Europe, Asia, Africa, Oceania, MiddleEast
- `BrandPartnership` : None, Licensed, Sponsored, CoMarketing
- `GameDifficulty` : Easy, Normal, Hard, Expert
- `NotificationType` : Info, Success, Warning, Error, Achievement
- `NotificationPriority` : Low, Medium, High, Critical
- `StatisticType` : CoastersBuilt, TotalRevenue, ParksOpened, TechnologiesUnlocked, ContractsWon, EmployeesHired, AwardsWon, YearsPlayed
- `SaveType` : AutoSave, Manual, QuickSave, Cloud
- `CoasterFeatures` (`[Flags]`) : None, Inversions, Water, Dark, VR, Interactive, Themed, Launched, HighSpeed, Extreme

### 11.3 Formules du GDD (§ 4.3)
```
PLAISIR CLIENT     = Vitesse×0,3 + Inversions×0,25 + Durée×0,15 + Innovation×0,3
COÛT TOTAL         = CoûtBase × MultiplicateurTechnologies × (1 + Longueur/1000)
MAINTENANCE / AN   = CoûtProduction × 0,08 × FacteurUsure
CAPACITÉ HORAIRE   = (NbTrains × PassagersParTrain × 3600) / DuréeCycleSecondes
```
**Synergies prévues :**
- Wooden + Air Time Hills : +15 % de plaisir.
- Inverted + Cobra Roll : +20 % d'excitation.
- Launched + LSM : −10 % de maintenance.
- Steel + inversions multiples : neutre.
- **Malus** : Wooden + inversions donne −30 % de sécurité et +50 % de maintenance.

### 11.4 Progression technologique envisagée (GDD § 2.1.2)
- **Vitesses** : 40 → 60 → 80 → 100 → 120 → 150+ km/h.
- **Rails** : bois → acier simple → acier tubulaire → hybride.
- **Freinage** : friction → magnétique → pneumatique.
- **Éléments** : vertical loop (Revolution, Six Flags Magic Mountain, 1976), cobra roll, corkscrew, air time hills niveaux 1/2/3, dive loop, zero-G roll.
- **Lancement** : chaîne (lift hill), catapulte hydraulique, LIM/LSM, air comprimé.
- **Gestion** : employés 3/5/10/20/50, négociation, optimisation de production (−5/−10/−15 %), marketing (+10/+20/+30 %).

### 11.5 Événements historiques clés (GDD § 3.2, dates à revérifier)
1955 Disneyland ; 1973–79 crise pétrolière ; 1976 premier looping moderne (Revolution) ; 1992 Euro Disney ; 1996–97 premier lancement LIM (Flight of Fear) ; années 2000 méga-coasters ; 2020 COVID-19.

### 11.6 Inspirations
- **Gameplay** : Console Tycoon (mobile, référence UI), Game Dev Tycoon, Mad Games Tycoon, City Game Studio.
- **Gestion** : RollerCoaster Tycoon, Planet Coaster.
- **Données réelles** : RCDB, IAAPA.
- **Fabricants réels** : B&M, Intamin, Vekoma, Gerstlauer, Mack Rides, Arrow Dynamics, RMC.

### 11.7 Historique des sessions
- **1er février 2026**, « Création du projet et démarrage du GDD » :
  - GDD v1.0, puis v1.1 (MD et DOCX), CHANGELOG, .gitignore ;
  - création du repo GitHub ;
  - architecture C# (Enums, Constants, CoasterData, TechnologyData, GameManager, FinanceManager), guide d'import Unity ;
  - correctifs de compilation (Tooltip, `GameManager.Time`, `FindObjectOfType`) ;
  - échecs de push du projet complet, puis décision « scripts + config uniquement » ;
  - `sync-to-git.bat` ;
  - écran bleu, puis TestGameManager et DebugUI ;
  - conflit d'Input System.
- **5–6 avril 2026**, « Reprendre le fil du projet » :
  - lecture du repo par ZIP (Managers, Systems, UI et Save vides) ;
  - TimeManager, ReputationManager, ContractSystem, GameManager mis à jour, TestGameplayUI (passé en TMP) ;
  - aide Git et PowerShell, `sync-from-git.bat` ;
  - scène Gameplay montée et **premier test jouable réussi** ;
  - problèmes restants : boutons non cliquables, log illisible, Input System.
  - La session s'est arrêtée sur une question laissée sans réponse : « continuer le développement (prochain système) ou améliorer l'UI de test ? »

---

## 12. Journal des sessions Claude Code et état vérifié

> Section vivante : **ajouter une entrée à la fin de chaque session** (date, ce qui a été fait, décisions, état, prochaine étape), et mettre à jour `CLAUDE.md` en conséquence.

### Session du 7 décembre 2026 : reprise du projet dans Claude Code

**Contexte.** Première session dans Claude Code. Le même jour, avant la session : passage d'Unity 6000.2.5f1 à **6000.6.8f1**, installation de **MCP for Unity** (`com.coplaydev.unity-mcp` v10), réglage *Active Input Handling* sur **Both**, rédaction de ce HANDOFF et d'un premier `CLAUDE.md`.

**Ce qui a été fait.**
- Lecture de `CLAUDE.md`, de ce document et du cahier des charges (`.docx`).
- Inventaire de `Assets/`, de la scène, des ProjectSettings, du manifest et de la copie Git (`diff` Unity ↔ `Git\Coaster-inc\scripts`, `git log`).
- `CLAUDE.md` réécrit (état vérifié, namespaces réels, scène de test, environnement, pièges) ; ce document annoté (`[VÉRIFIÉ 07/12]`).
- **Aucun fichier de code modifié.**

**État réel constaté.**
- **Code identique à celui du 7 avril 2026** (dernier commit `61908e3`, « a »). Git est propre (`git status` vide). 10 scripts, ~4 000 lignes.
- Les seules différences Unity ↔ Git : les `.meta` de `ReputationManager`, `ContractSystem` et `TestGameplayUI` **ne sont pas dans le repo** (le `sync-to-git.bat` n'a pas été relancé après leur création à 00:11 le 7 avril ; le dernier commit a été fait autrement).
- Scène de test : `Assets/Scenes/SampleScene.unity` (seule scène du build). Elle contient GameManager, Canvas + textes et boutons, EventSystem avec `InputSystemUIInputModule`, GameObject `UI` (`TestGameplayUI`).
- Aucun ScriptableObject, prefab, ni fichier dans `StreamingAssets`.

**Écarts entre la documentation et la réalité.**

| # | Documentation | Réalité |
|---|---|---|
| E1 | `CLAUDE.md` : namespaces `CoasterInc.Core` ou `CoasterInc.Systems` | Aussi `CoasterInc` (Enums, Constants), `CoasterInc.Data`, `CoasterInc.UI` |
| E2 | Tous les managers ont `GetSaveData()/LoadFromSaveData()` | Seuls `TimeManager` et `ReputationManager` les ont ; **pas `FinanceManager` ni `ContractSystem`** |
| E3 | Scène « Gameplay » / `_Project/Scenes` | La scène est `Assets/Scenes/SampleScene.unity` ; `_Project/Scenes` est vide |
| E4 | Scripts `Test/TestGameManager` et `DebugUI` possiblement présents | Absents (ni Unity ni Git) |
| E5 | `sync-*.bat` sous-entendus à la racine | Ils sont dans `Git\Coaster-inc\` |
| E6 | `docs/` contient GDD, CHANGELOG, README_GDD_Workflow | Côté Unity, `docs/` ne contient que `HANDOFF.md` ; le GDD n'est que dans `Git\Coaster-inc\docs\` |
| E7 | `*.docx` ignoré par Git | Le fichier s'appelle `gitignore` (sans point) : **aucune règle n'est appliquée**, `Coaster_Inc_GDD_v1.1.docx` est commité |
| E8 | Données en ScriptableObjects | Les classes existent, **aucun asset** n'a été créé |
| E9 | `CLAUDE.md` : « écran bleu au premier lancement : normal » | Plus d'actualité : la scène contient l'UI de test |
| E10 | Version Unity et réglage Input à vérifier | 6000.6.8f1, 2D URP, Input = Both (la copie `config/` Git dit encore 6000.2.5f1 et Input System seul) |

**Nouveaux points de dette (complètent le § 10).**
20. **Scènes et assets non versionnés** : `SampleScene.unity` (UI câblée à la main) n'existe que sur ce PC. Une perte de disque = scène à refaire.
21. **Deux pauses non synchronisées** : Échap → `GameManager.SetPause` (`timeScale = 0` + `TimeManager`), bouton Pause → `TimeManager.TogglePause` seul. `GameManager.IsPaused` peut être faux alors que le temps est arrêté, et inversement.
22. **`ContractList` sans Layout Group** : les boutons de contrats générés en code (400×90) se superposent au même endroit.
23. **Canvas Scaler en *Constant Pixel Size*** (référence 800×600) : inadapté au mobile ; passer en *Scale With Screen Size* (portrait, par exemple 1080×1920).
24. **`ContractSystem` sans sauvegarde** (`GetSaveData/LoadFromSaveData` absents).
25. `TestGameplayUI` s'abonne après `StartNewGame` : il rate le premier `OnContractsGenerated` (compensé par `RefreshAllUI`, sans gravité).

**Décisions prises aujourd'hui.**
- **D18** : `CLAUDE.md` (instructions courtes, état actuel) + `docs/HANDOFF.md` (historique, décisions, feuille de route) sont les deux documents de référence ; **ils sont mis à jour à la fin de chaque session** (§ 12 = journal).
- **D19** : Unity 6000.6.8f1 + MCP for Unity est l'environnement de travail ; Claude Code peut agir dans l'éditeur via MCP, sinon il donne les manipulations pas à pas.

**Mise en place du Git (même session, D20).**
- `git init` à la racine Unity, remote `origin` = github.com/welldorent/Coaster-inc, rattaché à `origin/main` (`61908e3`) **sans réécrire l'historique** (pas de force push).
- Commit de restructuration : `scripts/` → `Assets/_Project/Scripts/`, `config/` → `Packages/` et `ProjectSettings/` (déplacements reconnus par Git, historique des scripts conservé), GDD et CHANGELOG → `docs/`, ajout de la scène, des assets, des `.meta` manquants, du cahier des charges, de `CLAUDE.md` ; suppression des `sync-*.bat` et de l'ancien `gitignore`.
- Nouveaux fichiers : `.gitignore` (Unity standard, exclut aussi `Git/`), `.gitattributes`, `README.md` réécrit.
- `Git\Coaster-inc\` : vérifié sans travail non poussé (statut propre, aucun commit local, pas de stash), puis **supprimé** à la demande d'Arnaud ; entrée retirée du `.gitignore`.
- Points résolus par ce commit : dette § 10-17 (README obsolète), § 12-20 (scène non versionnée), écart E7 (`gitignore` sans point), écart E6 (GDD absent de `docs/`).

**Décisions en attente (à soumettre à Arnaud).**
- Règle quand l'argent manque (pénalité, dépenses mensuelles) : découvert, dette ou faillite.
- Format d'écran mobile : portrait ou paysage (impacte le Canvas Scaler et toute la future UI).

**Prochaines étapes proposées (ordre recommandé).**
1. **Stabiliser et sécuriser (P0-3 à P0-7)** : ~~décision Git + premier commit complet~~ (fait, D20) ; migration Échap vers Input System (+ retour Android) ; une seule pause (via `GameManager`) ; `ProcessMonthlyFinances` branché sur `OnMonthPassed` avec la date de jeu ; `GetSaveData/LoadFromSaveData` pour Finance et Contracts ; UI de test : `VerticalLayoutGroup` + `ScrollRect` sur `ContractList`, Canvas Scaler mobile.
2. **Fermer la boucle contrat (P1-9)** : `CoasterManager` + `CalculationSystem` minimal (type, vitesse, longueur, inversions → coût, délai, plaisir) et livraison via `DeliverContract`, avec un panneau de conception dans l'UI de test. Corriger au passage `reputationReward` inutilisé (P1-10).
3. **Premier contenu et recherche (P1-11/12)** : 5 `CoasterData` + ~20 `TechnologyData` datés historiquement (import JSON/CSV) et `TechnologyManager` qui débloque les technologies utilisées par la conception.

Ensuite : `SaveManager` JSON local (P2-15), puis premier build Android de test (P0-8).

**Fin de session (point de reprise).**
- État sauvegardé sur GitHub et marqué par le tag **`reprise-2026-12-07`** (`git checkout reprise-2026-12-07` pour revoir cet état exact).
- Feuille de route rappelée à Arnaud et acceptée dans son principe : 1 stabilisation → 2 conception de coaster + livraison de contrat → 3 contenu (5 coasters, ~20 technologies) + `TechnologyManager` → 4 sauvegarde JSON → 5 employés → 6 vraie UI mobile → 7 build Android → 8 histoire et événements → 9 concurrence et prix → 10 parcs.
- **À la reprise** : demander d'abord à Arnaud « portrait ou paysage ? », puis commencer l'étape 1 par la migration de la touche Échap vers l'Input System et l'unification de la pause.

### Session du 7 décembre 2026 (suite) : étapes 1 à 3 codées

> **⚠ Vérification à faire (en attente, 07/12/2026)** : Arnaud n'a pas encore pu tester dans Unity. Suivre la « Procédure de test » ci-dessous avant toute fusion dans `main`. Penser à commiter les `.meta` générés par Unity au premier import.

**Demande d'Arnaud.** « Lance les 3 premières étapes, jusqu'au premier contenu et arbre de recherche. Je te laisse libre des choix. » Décisions prises par Claude en conséquence : D21 à D26 (§ 7).

**Branche.** Tout est sur `dev/etapes-1-3` (pas encore dans `main`, en attente du test d'Arnaud). Compilation vérifiée avec `dotnet build` : 0 erreur, 0 avertissement. JSON vérifiés : 22 technologies, 5 coasters, aucune référence cassée, toutes atteignables. **Pas encore lancé dans Unity** (les outils MCP for Unity n'étaient pas connectés à la session).

**Étape 1 — Stabilisation (fait).**
- `GameManager` : Échap via `Keyboard.current` (le bouton retour Android arrive comme Échap), pause unique (`SetPause`, synchronisée par `OnTimeSpeedChanged`), `SetSpeed`, tick mensuel orchestré (D24), fin de partie (faillite ou décembre 2030) avec `OnGameOver`, création de `TechnologyManager` et `CoasterManager`.
- `FinanceManager` : frais de bureau prélevés chaque mois (2 500 € de 1950, inflatés), découvert et faillite (D22), transactions datées avec la date du jeu, `GetSaveData/LoadFromSaveData`.
- `ReputationManager` : plus d'abonnement dans `OnEnable` ; `OnMonthTick/OnYearTick` ; gain de réputation propre à chaque contrat.
- `ContractSystem` : constantes au lieu des nombres magiques, statut `Expired` (nouveau dans `ContractStatus`), `reputationReward` enfin utilisé, pénalité appliquée même sans fonds, `AbandonContract`, sauvegarde.
- `FindFirstObjectByType` (obsolète en Unity 6.6) remplacé par `FindAnyObjectByType`.
- UI : `TestGameplayUI` réécrite en code (D26), portrait (D21), liste défilante, boutons fonctionnels.
- Dette § 10 résolue : 1, 2, 3, 4, 5, 6, 7, 8, 9 (en partie : il manque le `SaveManager`), 10, 12, 13, 16 ; § 12 : 21, 22, 23, 24.

**Étape 2 — Conception et livraison (fait).**
- `CalculationSystem` : coût (base + longueur + inversions + vitesse + options, inflaté), délai, durée du tour, capacité, maintenance, innovation (fraîcheur selon l'âge de la technologie, bonus si en avance sur l'histoire), plaisir (formule de `CoasterData` + synergies + bonus), qualité (plaisir comparé à l'attente selon la difficulté).
- `CoasterManager` : projet lancé depuis l'Atelier, payé chaque mois, livré automatiquement au client à la fin. Primes : +10 % du budget si qualité ≥ 80 %, +20 % si une technologie brevetée active est utilisée. Un contrat échoué arrête son projet.
- Contraintes : 2 constructions en parallèle, 3 contrats acceptés au maximum, le type de coaster est imposé par le client.

**Étape 3 — Contenu et recherche (fait).**
- `Resources/Data/coasters.json` : bois (1950), souris folle (1958), acier tubulaire (1959), inversé (1992), propulsion (1996).
- `Resources/Data/technologies.json` : 22 technologies (3 de départ), de la barre ventrale au lancement hydraulique, avec premières réelles (Matterhorn Bobsleds 1959, Corkscrew 1975, Revolution 1976, Magnum XL-200 1989, Batman: The Ride 1992, Flight of Fear 1996, Millennium Force 2000, Xcelerator 2002). Les dates marquées « [à vérifier] » restent à recouper sur RCDB.
- `TechnologyManager` : une recherche à la fois, payée au lancement ; recherche possible avant la date historique (`availableFromYear`) avec +10 % de coût par année d'avance ; brevet si terminée avant la date réelle.

**Procédure de test pour Arnaud (à faire à la reprise).**
1. Revenir sur Unity et attendre la fin de l'import (barre de progression en bas à droite).
2. Ouvrir `Assets/Scenes/SampleScene.unity` et passer la vue **Game** en résolution portrait (menu déroulant en haut de la vue Game, par exemple 1080×1920).
3. Lancer **Play**. L'ancien Canvas se désactive tout seul (un log l'indique ; il peut être supprimé de la Hierarchy).
4. Boucle à tester : onglet Contrats → *Accepter* une offre [Facile] → *Concevoir* → dans l'Atelier, ajuster longueur, vitesse et options → *Lancer la construction* → attendre (×3) → le contrat passe en « réussi » dans le Journal.
5. Onglet Recherche : lancer « Barre de maintien ventrale », puis « Collines d'airtime », et vérifier que l'option apparaît dans l'Atelier (avec « (synergie) » sur le bois).
6. Tenter « Rails en acier compacts » avant 1958 pour obtenir un brevet.
7. Pause (bouton II ou Échap), vitesses ×1/×2/×3, et la console ne doit afficher aucune erreur rouge.
8. Rapporter à Claude : erreurs de la console, problèmes d'affichage, impressions sur l'équilibrage (trop facile, trop dur).

**Points d'équilibrage à surveiller.** Qualité d'un coaster en bois « nu » en 1950 : environ 60 % (pas de prime) ; avec barre ventrale + airtime + thématisation, proche de 100 % (sans doute trop généreux, à rééquilibrer après le test). Marge d'un contrat facile : environ 35 à 70 % du coût. Frais fixes : 2 500 €/mois en 1950. Rentrer dans ses frais demande environ un contrat facile tous les 2 mois.

**Décisions en attente.** Aucune bloquante. Monétisation toujours non tranchée (D17).

**Prochaine étape.** Validation du test → fusion dans `main` → étape 4 (`SaveManager` JSON local, 10 emplacements, sauvegarde automatique), puis 5 (employés).

### Session du 7 décembre 2026 (suite 2) : interface ludique « esprit Game Dev Tycoon »

**Retour d'Arnaud.** L'interface des étapes 1 à 3 s'affiche bien dans Unity. Il demande une interface plus ludique et colorée, une petite mise en scène adaptée au jeu, un aspect dynamique comme les bulles de points de Game Dev Tycoon, et une présentation du mode de jeu en début de partie.

**Recherche sur Game Dev Tycoon** (avis et guides de joueurs, pas de source officielle sur les formules) : pendant le développement, l'équipe produit des points de *Design* et de *Technologie*, affichés en bulles qui volent vers le jeu en cours ; des *bugs* apparaissent et pèsent sur la qualité ; l'équilibre Design / Technologie idéal dépend du genre, sans que le jeu le dise ; la note de la presse est relative aux jeux précédents. Transposition retenue : décisions D27 à D29 (§ 7).

**Fait (branche `dev/etapes-1-3`, compile sans erreur ni avertissement).**
- `CoasterManager` : 3 phases (Plans, Chantier, Essais), production mensuelle de points et de défauts calculée au **début** de chaque mois (`OnProjectMonthReport`), correction des défauts pendant les essais, qualité finale, avis du public (`feedback`), note sur 10 (`PublicScore`), profil idéal connu après une livraison (`IsProfileKnown`).
- Données : `idealSensationShare` par type de coaster (bois 0,7 ; souris folle 0,65 ; acier 0,5 ; inversé 0,4 ; propulsion 0,3), `focus` dans `CoasterDesign`, constantes « CONSTRUCTION : POINTS ET DÉFAUTS » dans `GameConstants`.
- `GameManager.CompanyName` (choisi dans la présentation, pas encore sauvegardé : étape 4).
- UI : `UIEffects.cs` (formes arrondies générées, animations : vol de bulles, textes flottants, pulsation, bandeaux), `OfficeScene.cs` (scène animée), `IntroPanel.cs` (présentation), `TestGameplayUI` (thème clair, scène sous la barre du haut, montants flottants sur la trésorerie, fenêtre d'inauguration, conseils ponctuels, choix de la priorité, profil et risque de défauts dans l'Atelier).

**À tester par Arnaud (en plus de la procédure de la session précédente).**
1. Au lancement : la présentation s'affiche, le jeu est en pause. Saisir un nom de société, puis le retrouver en haut de l'écran.
2. Lancer une construction : des bulles orange (Sensations) et bleues (Ingénierie) sortent de la tête du personnage et volent vers les compteurs ; des bulles rouges (défauts) apparaissent ; pendant les essais, des pastilles vertes « OK » les font baisser. Le circuit se construit dans la fenêtre.
3. À la fin : fenêtre « Inauguration ! » avec la note sur 10, le bilan des points, l'avis du public et le paiement.
4. Relancer un coaster du même type : l'Atelier affiche maintenant son profil idéal.
5. Vérifier les montants flottants près de la trésorerie, l'ampoule R&D et les bulles violettes pendant une recherche, les saisons dans la fenêtre.
6. Remonter tout ce qui déborde ou se chevauche (la mise en page n'a été vérifiée que par le calcul, sans écran).

**Équilibrage à surveiller.** Un coaster en bois « nu » à vitesse maximale en priorité Équilibré devrait obtenir environ 5/10 (profil idéal plutôt Sensations, quelques défauts restants). Avec les options et la bonne priorité, 8 à 9/10. La prime de qualité (80 %) est donc plus difficile à obtenir qu'avant.

### Session du 7 décembre 2026 (suite 3) : lisibilité de l'interface

**Retour d'Arnaud.** Les idées de la mise en scène sont bonnes, mais l'ergonomie ne va pas : dans l'onglet Contrats, il faut faire défiler une petite bande blanche en bas de l'écran pour lire une offre. Il laisse Claude libre de la solution.

**Cause.** La scène du bureau (600 px) restait affichée en permanence sous la barre du haut : le contenu des onglets n'avait qu'environ 940 px sur 1 920.

**Fait (décision D30).**
- Nouvel onglet **Bureau**, ouvert par défaut : la scène animée et, en dessous, un tableau de bord « À faire » (contrats à concevoir avec accès direct à l'Atelier, nouvelles offres, laboratoire inactif) et les chantiers en cours.
- Dans les onglets **Contrats, Atelier, Recherche et Journal**, la scène est masquée et le contenu occupe toute la hauteur (environ 1 540 px). Les points produits pendant ce temps sont comptés sans animation.
- Après « Lancer la construction », retour automatique au Bureau pour voir le chantier démarrer.
- **Cartes de contrat refaites** : pastille de difficulté colorée + client, titre en gros, puis deux lignes de pavés (type, vitesse, longueur, inversions ; budget, avance ou reste à toucher, délai ou temps restant, réputation).
- **Barre de défilement** visible à droite, molette plus rapide.

**À tester par Arnaud.** Lisibilité des cartes de contrat dans l'onglet Contrats, tableau de bord du Bureau, passage d'un onglet à l'autre.

### Session du 7 décembre 2026 (suite 4) : contrats compacts et temps au tour par tour

**Retour d'Arnaud.**
- Les contrats restent difficiles à lire : trop d'espace vide. Il veut voir au moins 2 contrats par écran.
- Il ne veut plus que le temps s'écoule tout seul : c'est le joueur qui avance le temps, de 1 mois, 3 mois, 6 mois ou 1 an. Les boutons doivent être de petits logos en haut à gauche, qui prennent très peu de place.

**Fait (décisions D31, D32).**
- `GameConstants.MANUAL_TIME`, `MONTH_STEP_SECONDS` (0,7 s) et `TIME_STEPS` (1, 3, 6, 12).
- `TimeManager.Update` n'avance plus en temps manuel.
- `GameManager.AdvanceTime(mois)`, `StopAdvance()`, `IsAdvancing`, `MonthsToAdvance`, `OnAdvanceChanged`. L'avance s'arrête sur `OnProjectCompleted`, `OnResearchCompleted` et `OnContractFailed`. Une pause (présentation, inauguration) l'arrête aussi. Échap l'interrompt.
- Barre du haut (150 px) : 4 boutons de 74×60 px en haut à gauche. Le bouton en cours devient doré et affiche les mois restants. À droite : société et date ; dessous : trésorerie et réputation.
- `OfficeScene` : les bulles d'un mois s'envolent dans les 0,7 s qui suivent le clic. La barre de progression et le chantier rejoignent la progression réelle en douceur. Les bulles de recherche ne sortent que quand un mois vient d'être joué.
- Cartes de contrat d'environ 300 px :
  - ligne 1 : pastille de difficulté et titre sur une ligne ;
  - ligne 2 : client, type, inversions et validité ;
  - ligne 3 : 5 pavés compacts (vitesse, longueur, budget, délai ou temps restant, réputation) ;
  - ligne 4 : actions, avec l'avance ou la raison du blocage à gauche.
  
  La description du client n'est plus affichée.
- Textes de la présentation et du tableau de bord adaptés au temps manuel.

**À tester par Arnaud.**
- Nombre de contrats visibles par écran (environ 4 attendus en 1080×1920).
- Clic sur +1m, +3m, +6m, +1an : le temps défile puis s'arrête.
- Arrêt automatique à la fin d'un chantier (inauguration).
- Nouveau clic pendant une avance : elle s'interrompt.

### Session du 7 décembre 2026 (suite 5) : accueil, options et son

**Retour d'Arnaud.**
- C'est mieux, mais les boutons de durée doivent être tout à droite.
- Il veut un menu principal « Accueil », avec un bouton Histoire qui lance le mode actuel et un bouton Options (activer ou désactiver la musique, etc.).

**Fait (décisions D33, D34).**
- `Core/GameSettings.cs` : réglages du joueur dans PlayerPrefs. La constante `MONTH_STEP_SECONDS` est remplacée par `GameSettings.MonthStepSeconds`.
- `Core/AudioManager.cs` : effets synthétisés en code et musique facultative.
  - Clic sur chaque bouton (`UIFactory.CreateButton`).
  - Pop à l'arrivée d'une bulle (au maximum un toutes les 0,06 s).
  - Pièce quand de l'argent arrive.
  - Succès ou échec à l'inauguration, succès pour une recherche terminée, échec pour un contrat perdu.
- `UI/MainMenu.cs` : titre, soleil, collines, circuit animé avec un wagon. Si une partie est en cours, « Nouvelle histoire » demande une confirmation par un second clic.
- `UI/OptionsPanel.cs` : rubriques Son et Partie, bouton « Par défaut ».
- `TestGameplayUI` :
  - l'accueil s'affiche au lancement (champ `skipMainMenu` pour les tests) ;
  - barre du haut = [Menu] société et date, puis [+1m +3m +6m +1an] à droite ;
  - boutons Accueil et Options dans le Journal, bouton Accueil sur l'écran de fin de partie.

**Limite connue.** « Continuer l'histoire » ne fonctionne que pendant la session : la sauvegarde (étape 4) n'existe pas encore.

**Pour ajouter une musique.**
1. Créer le dossier `Assets/_Project/Resources/Audio/`.
2. Y glisser un fichier audio (mp3, ogg ou wav) et le renommer `music`.
3. Unity l'importe ; la musique est jouée en boucle si l'option est activée.

### Session du 7 décembre 2026 (suite 6) : arbre de recherche et Bureau

**Retour d'Arnaud.** Les onglets Contrats et Atelier lui conviennent. Il demande deux choses :
- la Recherche sous forme d'arbre d'améliorations avec des conditions : des améliorations inférieures requises, ou la découverte d'un brevet ;
- un onglet Bureau entièrement retravaillé : l'affichage était écrasé en bas, avec trop peu de hauteur.

**Fait (décisions D35, D36).**
- Données : champ `requiredPatents`.
  - Il est ajouté à `TechnologyData`, au JSON de `GameDatabase` et à `technologies.json`.
  - Cinq liens « brevet requis » : steel_compact → block_system, corkscrew → cobra_roll et inverted_train, magnetic_brakes → airtime_3, cable_lift → hydraulic_launch.
- `TechnologyManager` :
  - nouvelles méthodes `IsPatentAvailable`, `OwnsPatent`, `PatentPublicYear` ;
  - `CanResearch` vérifie maintenant les brevets requis.
- `UI/ResearchTree.cs` :
  - nœuds placés par niveau, ordonnés par barycentre pour limiter les croisements ;
  - traits verts ou gris pour les prérequis, pointillés dorés pour les brevets ;
  - bande de couleur par catégorie.
- Onglet Recherche :
  - en haut : le laboratoire et une légende ;
  - au centre : l'arbre ;
  - en bas : les brevets détenus ;
  - toucher un nœud ouvre une fiche (description, effets, histoire, conditions OK/--, bouton Rechercher).
- Bureau :
  - `ApplyLayout()` place la scène et le tableau de bord selon la forme de l'écran ;
  - le tableau de bord est réécrit (chiffres clés, actions sur une ligne, chantiers avec points et défauts, laboratoire, dernière inauguration).

**À vérifier dans Unity.**
1. Régler la fenêtre Game en portrait 1080×1920 (menu déroulant des résolutions, en haut de la fenêtre Game).
2. Tester aussi en paysage : la scène doit passer à gauche.
3. Dans l'arbre, vérifier que les liens tombent bien entre les nœuds et que la fiche ne se ferme pas quand on la touche.

### Session du 7 décembre 2026 (suite 7) : brevets et arbre compact

**Demande d'Arnaud.**
- Des liens plus orthogonaux, et des cases plus petites avec un logo, pour voir plus de l'arbre d'un coup.
- Un onglet Brevets séparé. Les brevets sont des découvertes générales (ex. « découverte du carbone »), distinctes des technologies applicatives (ex. « rails en carbone »).
- Découverte : par un bureau de recherche externe, puis plus tard par les scientifiques du joueur. Jamais très en avance sur l'histoire : l'automate programmable, pas avant les années 70.
- Un brevet ne bloque pas : celui qui l'exploite paie 15 % (modifiable) sur chaque recherche, et ses recherches filles, qui l'utilisent, pendant 10 ans au maximum.

**Fait (décisions D37, D38).**
- Données :
  - nouveaux `Data/PatentData.cs`, `PatentField` (Enums) et `Resources/Data/patents.json` (10 brevets) ;
  - `TechnologyData.requiredPatents` est désormais une liste de `PatentData` ;
  - `isPatent` est retiré du JSON (le champ reste, marqué obsolète).
- `Managers/PatentManager.cs` (créé par `GameManager`, tick juste après la recherche) :
  - situation de chaque brevet, financement, course perdue ;
  - lignée des brevets d'une technologie (prérequis compris) ;
  - redevances payées et perçues.
- `TechnologyManager` :
  - coût = base + redevance (débitée sur une ligne séparée « Redevance ») ;
  - l'ancien système de brevet par technologie est retiré.
- La prime de contrat liée aux brevets est retirée (`CoasterManager`, `ContractSystem`).
- UI :
  - `UIIcons` (logos procéduraux) et un sprite anneau ;
  - arbre réécrit ;
  - sous-onglets Technologies / Brevets ;
  - fiche technologie avec l'état des brevets et la redevance ;
  - Bureau : action « Brevet à prendre » et suivi du bureau externe ;
  - présentation mise à jour.

**À équilibrer après test.**
- Coûts des brevets (10 000 à 35 000 € de 1950).
- `ROYALTY_COMPETITOR_USERS`.
- Fenêtre de 4 ans avant la date historique.

### Session du 7 décembre 2026 (suite 8) : la Gazette

**Demande d'Arnaud.**
- Des boutons plus petits.
- Un sous-onglet de statistiques de l'entreprise.
- Une Une façon journal, avec :
  - les derniers brevets ;
  - une image et une synthèse de l'attraction la plus chère des 6 derniers mois ;
  - le classement des entreprises par valeur totale, avec notre position (une bourse viendra peut-être plus tard).
- Un fond et des polices soignés, avec des ressources libres de droits.

**Fait (décisions D39 à D41).**
- Ressources : polices OFL (Google Fonts) et texture CC0 (ambientCG), dans `Resources/Fonts` et `Resources/Textures` ; crédits dans `docs/CREDITS.md`.
- `Data/CompetitorData.cs` et `competitors.json` (10 entreprises fictives) ; `Managers/CompetitorManager.cs`, branché dans `GameManager` (tick après les brevets).
  - Le manager enregistre les coasters, les brevets et le chiffre d'affaires du joueur.
- `UI/Gazette.cs` :
  - `NewsFonts` : polices TextMeshPro dynamiques ;
  - `GazettePage` : la Une ;
  - `Engraving` : la gravure procédurale.
- Journal :
  - sous-onglets La Gazette / Mon entreprise (chiffres clés compacts, registre, réglages en petits boutons) ;
  - les sous-onglets de Recherche sont alignés sur la même taille compacte.
- Onglet Brevets : le détenteur concurrent est nommé.

**À vérifier dans Unity.**
1. Les polices s'affichent (sinon : avertissement `[NewsFonts]` dans la console, et repli sur la police par défaut).
2. Les accents s'affichent dans le titre gothique.
3. Le papier s'affiche avec son grain.
4. La gravure est bien dessinée.
5. Le classement évolue de mois en mois.

### Session du 7 décembre 2026 (suite 9) : base de données historique et concurrents réels

**Demande d'Arnaud.**
- En mode Histoire, des concurrents aux noms réels, qui apparaissent, fusionnent et disparaissent comme dans la réalité.
- Les concurrents dépendent du mode du joueur : bureaux d'études, ou propriétaires d'attractions et de parcs.
- Au moins 5 concurrents à toute époque.
- À l'époque actuelle :
  - côté constructeurs : Intamin, Mack Rides, B&M, Vekoma, Zamperla ;
  - côté parcs : Disney, Universal, Compagnie des Alpes, Six Flags, Chimelong, Merlin, groupe Mack.
- Une base de données à compléter plus tard, d'au moins 50 attractions, 15 types, 20 sous-types et 20 parcs, consultable pour contrôler les doublons.

**Fait (décisions D42, D43).**
- Données (`Resources/Data/History/`) :
  - 47 entreprises : 25 constructeurs et 22 exploitants, avec leurs noms successifs, événements et chiffres d'affaires sourcés ou estimés ;
  - 46 parcs ;
  - 108 attractions, dont 30 fiches minimales ;
  - 18 types et 47 sous-types ;
  - les repères CPI et les taux de change.
  - Les sources sont des URL Wikipédia ou de rapports annuels, dans chaque fiche.
- Code :
  - `Scripts/Data/History/` : `HistoryModels`, `HistoryEconomics` (conversions, coût estimé, valeur), `HistoryValidator`, `HistoryDatabase` ;
  - `Scripts/Editor/HistoryDatabaseWindow.cs` ;
  - `CompetitorManager` réécrit ;
  - Gazette : Une avec le parc des vraies attractions, rubrique « Vie des affaires », classement selon le rôle (10 premiers + le joueur).
- Vérification hors de Unity (même validateur) : 0 erreur ; une seule alerte, deux « Big Dipper » dans deux parcs différents, ce qui est normal.
- Compilation : 0 erreur et 0 avertissement, fenêtre de l'éditeur comprise.

**À vérifier dans Unity.**
1. Menu **Coaster Inc > Base de données** : les onglets s'affichent et la vérification est verte.
2. Gazette en 1950 : classement Allan Herschell, NAD, PTC, Mack, TOGO, Zierer, Arrow.
3. Au fil des années :
   - les nouvelles entrées apparaissent (Schwarzkopf 1957, Intamin 1967, Vekoma 1979, B&M 1988…) ;
   - les sorties aussi (faillite d'Arrow en 2001, etc.) ;
   - les vraies inaugurations sortent à leur date (Matterhorn en juin 1959, Revolution en mai 1976…).
4. L'échelle des valeurs face au joueur (50 000 € au départ) est à équilibrer (`HISTORY_MONEY_SCALE`, multiples).

**Dette.**
- `competitors.json` et `CompetitorData` (fictifs) ne sont plus utilisés par le jeu : à garder pour un futur mode Bac à sable, ou à supprimer.
- Le rôle « exploitant » n'est pas encore sélectionnable (pas de mode parc).
- Les dates de changement de nom non documentées sont marquées `approx`.

**Ajout (même session) : double activité concepteur et exploitant (D44, GDD v1.2 § 2.0).**
- Mécaniques notées dans le GDD, le CHANGELOG et la feuille de route (P1-14 et P4-25) :
  - début en bureau d'études ;
  - production sur fonds propres, puis vente clé en main ou exploitation ;
  - passage automatique en exploitant, sans perdre le bureau d'études ;
  - achat d'une attraction à un concurrent possible dès le début, mais coûteux.
- Code : le rôle unique `PlayerRole` est remplacé par `PlayerIsOperator` (cumulatif). `GetRanking(nom, rôle)` ; la Gazette ajoute le classement des exploitants quand le joueur exploite. Rien ne met encore ce drapeau à vrai : l'exploitation n'existe pas encore.

### Session du 8 décembre 2026 : retours du premier test d'Arnaud dans Unity

**Retour d'Arnaud.**
- Accueil, Recherche, Journal et base de données : conviennent.
- Atelier : boutons de réglage trop gros, tout sur une page ; il faut de la place pour les futurs réglages, et aucun défilement.
- Temps : il veut Lecture / Pause, un mois d'environ 5 s et x2.
- Contrats : le « budget » n'est pas clair ; un bureau d'études n'a rien à financer.
- Capitalisation : 200 000 € affichés pour 52 300 € en caisse, sans explication.

**Fait (D45 à D48).**
- Contrats à honoraires :
  - le client paie la construction, avec un plafond ;
  - pénalités de retard par palier et résiliation au-delà d'un an ;
  - le chantier ne coûte plus rien au joueur ;
  - cartes : pavé « Honoraires » et pénalités en euros.
- Temps :
  - boutons Lecture / Pause et x1 / x2, barre d'avancement du mois ;
  - départ en pause, pause automatique réglable dans les Options ;
  - les anciens boutons +1 m / +3 m / +6 m / +1 an et l'option de défilement sont supprimés ;
  - la scène du bureau (bulles, chantier) s'arrête avec le temps.
- Atelier en 4 sous-onglets, résumé et boutons toujours visibles, boutons de 60 px.
- Contrats en 2 sous-onglets (Mes contrats, Offres) ; une phrase rappelle le principe du bureau d'études.
- Capitalisation : nouvelle formule, détail dans Mon entreprise, renvoi depuis la Gazette.
- Présentation (IntroPanel) réécrite en conséquence.
- Compilation : 0 erreur, 0 avertissement.

**À vérifier dans Unity.**
1. La partie démarre en pause ; Lecture fait défiler un mois toutes les 5 s (2,5 s en x2) ; la barre dorée avance.
2. Contrats : accepter une offre bascule sur « Mes contrats » ; honoraires et pénalités sont affichés.
3. Atelier : les 4 sous-onglets tiennent à l'écran sans défilement, y compris avec plusieurs options.
4. Livraison à l'heure : honoraires versés. Avec un retard : montant retenu affiché à l'inauguration.
5. Mon entreprise : le détail de la capitalisation est cohérent avec la trésorerie.

**Dette.**
- Équilibrage des honoraires (`FEE_RATE` dans `ContractSystem`) à confirmer en jouant : plus d'avance à la signature, donc la trésorerie de départ doit tenir jusqu'à la première livraison.
- `TimeManager` garde des restes de son ancien temps réel (`timeSpeed`, `AVAILABLE_SPEEDS`, `SetTimeSpeed`) : la vitesse est désormais gérée par `GameManager`.

**Deuxième test d'Arnaud (même jour).**
- Contrats et Atelier en sous-onglets : validés (« pour le moment, j'aime bien » ; design global à revoir plus tard).
- Demandes, traitées (D49) :
  - bulles étalées sur tout le mois : créneaux répartis avec décalage aléatoire (`OfficeScene.Schedule`) ;
  - livraison au choix du joueur, avec mois de finitions ;
  - trois boutons x1, x2, x3.
- Compilation : 0 erreur, 0 avertissement.

**À vérifier dans Unity.**
1. En lecture, les bulles apparaissent au début, au milieu et à la fin du mois.
2. À la fin du chantier : pause automatique, message « prêt à livrer », bouton **Livrer** dans le Bureau et dans Mes contrats ; le chantier affiche « Finitions, N mois ».
3. Attendre un ou deux mois : défauts corrigés, quelques points de plus ; après l'échéance, le retard s'affiche et la pénalité s'applique à la livraison.
4. Les boutons x1, x2, x3 : celui choisi est doré.

### Session du 8 décembre 2026 (suite) : production à trois axes (D50)

**Demande d'Arnaud.** Remplacer les bulles de points (trop proches de Game Dev Tycoon) par des courbes : trois axes de travail, une ligne directrice (salariés idéaux) par axe, une courbe de charge réelle tracée en temps réel, un plan unique de l'attraction qui se dessine par paliers.

**Architecture.**
- Modèle (`Systems/ProductionModel.cs`, C# sans état) :
  - `AxisState` : salariés, progression (mois théoriques), ligne directrice (points), courbe réelle (`trace`), marques de bugs, alignement cumulé ;
  - `ProductionPlanning` : difficulté, durée, points par mois, trois lignes directrices ;
  - `BuildPlanning` : graine déterministe (contrat + plan), profils dans le temps (ingénierie au début, thématisation au milieu, sécurité à la fin), poids selon le plan, bruit proportionnel à la difficulté ;
  - `Target` (interpolation cosinus), `Speed`, `Accuracy`, `BugRate`, `Reliability`.
- Simulation (`CoasterManager.Simulate(dtMois)`) appelée à chaque image quand le temps tourne ; le tick mensuel reste pour les finances et les contrats.
- `CoasterProject` : `difficulty`, `pointsPerMonth`, `monthsElapsed`, `axes`, `defects` (bugs), `polish`, `ready`, `Alignment`, `EstimatedQuality`. `SetStaff` limite au nombre de salariés libres.
- UI (`UI/CurveGraphic.cs`, `AxisChart.cs`, `BlueprintView.cs`, `ProductionSummary.cs`) :
  - `CurveGraphic` (MaskableGraphic, traits, pointillés et disques dans un seul maillage) ;
  - `AxisChart` (graphique d'un axe, redessiné à chaque image, mode aperçu) ;
  - `BlueprintView` (plan vu de dessus, spline fermée, 4 calques) ;
  - `ProductionSummary` (état et bouton Livrer).
- Atelier : sous-onglets **Conception** / **Production (n)** ; la page Équipe devient **Planning** ; lancer une construction ouvre la Production.
- Bureau : la bulle de la scène affiche salariés et bugs, une pastille rouge par bug ; tableau de bord « Équipe à affecter » ; carte Chantiers avec bouton Équipe.
- Supprimés : `ProjectFocus`, `OnProjectMonthReport`, points Sensations / Ingénierie, profil idéal, constantes `POINTS_*`, `FOCUS_*`, `DEFECTS_*`, `FINISHING_POINTS_*`, `PROFILE_*`.
- Compilation : 0 erreur, 0 avertissement.

**À vérifier dans Unity.**
1. Atelier > Conception > Planning : difficulté, durée et trois aperçus en pointillés.
2. Lancer la construction : l'écran Production s'ouvre, tout tient sans défilement (3 graphiques à gauche, plan à droite).
3. En lecture, avec des salariés sur un axe, la courbe se trace de gauche à droite ; verte (couleur de l'axe) si alignée, orange au-dessus, rouge en dessous ; points rouges = bugs.
4. Le plan se complète : pointillés, puis rails et loopings, puis décors, puis gare, freins et capteurs.
5. Fin des trois axes : pause automatique, bouton Livrer ; les salariés restés corrigent les bugs.

**Dette.**
- Équilibrage à faire en jouant : hauteur des lignes (`GUIDELINE_*`), taux de bugs, 6 salariés pour 2 projets simultanés.
- `CoasterData.idealSensationShare` n'est plus utilisé.
- Performance des graphiques : maillage recalculé à chaque image (acceptable pour 3 graphiques, à optimiser si besoin).

### Session du 8 décembre 2026 (suite 3) : correctif de l'Atelier et fondateur seul (D51)

**Retour d'Arnaud.** « Rien ne s'affiche dans l'Atelier. » Au départ, seul le fondateur travaille (profil moyen) ; il change d'axe selon les besoins ; les futurs salariés auront des capacités variables selon l'axe.

**Cause du bug** (trouvée dans `Logs/Editor.log`) : `MissingComponentException: There is no 'CanvasRenderer' attached to the "Curves" game object`, 1 429 fois. Le `CurveGraphic` était créé sans `CanvasRenderer` ; l'exception, levée pendant le rendu du canevas, bloquait tout l'affichage. Correctif : `CurveGraphic.Create` ajoute le `CanvasRenderer` avant le Graphic.

**Autres changements.**
- Modèle des salariés et des lignes directrices : voir D51.
- Pointillés : pas minimal de 0,5 px (évite une boucle de micro-tirets).
- Le signe « % » des formats `:P0` sortait en U+066A (carré, 1 845 avertissements TextMeshPro) avec la culture française de Mono : `GameManager.FixPercentSymbol` impose « % ».
- Compilation : 0 erreur, 0 avertissement.

**À vérifier dans Unity.** L'Atelier s'affiche ; en Production, le fondateur se place avec + et se retire avec - ; un axe sans personne affiche « Bloqué » quand la ligne monte ; les pourcentages s'affichent avec « % ».

**Dette.** Équilibrage : avec le seul fondateur, un projet de difficulté 2 ou plus finit après sa durée théorique (axes bloqués à tour de rôle) ; à ajuster en jouant (`GUIDELINE_*`, délais des contrats).

**Validation (08/12/2026).** Arnaud : « Parfait pour le moment. » `dev/etapes-1-3` fusionnée dans `main`. Pause.

**Demandes pour la suite.**
1. Après avoir atteint l'objectif sur chaque axe, pouvoir **améliorer encore un tout petit peu** le projet avant de livrer (petit gain de qualité en gardant des salariés dessus, rendements décroissants), en plus de la correction des bugs.
2. **Améliorer un peu l'interface de l'Atelier.**

### Session du 10 décembre 2026 : peaufinage, Atelier ludique, salariés et sauvegarde (D52 à D54)

Branche `dev/etapes-4-5` (depuis `main`). Demande d'Arnaud : « Fais toute l'étape 1 [peaufinage + Atelier] … interface la plus ludique possible … pour l'étape 2, va jusqu'à la phase 5 incluse. »

**Fait.**
- Peaufinage par axe après l'objectif, série parfaite, étoiles de qualité (D52).
- Atelier : sous-onglets Conception / Production / **Équipe** ; avatars des salariés sur chaque graphique (toucher = retirer) ; « Objectif atteint ! » et « Bug ! » animés ; jauge dorée de peaufinage ; plan plus grand ; légende des couleurs.
- Étape 5 : `StaffManager`, recrutement, salaires, licenciement (confirmation en deux appuis), progression (D53).
- Étape 4 : `SaveManager`, sauvegardes auto et manuelle, « Continuer l'histoire » (D54).
- Compilation : 0 erreur, 0 avertissement. **Pas encore testé dans Unity.**

**À vérifier dans Unity.**
1. Atelier > Équipe > Recrutement : embaucher un candidat (frais débités, « Frais fixes » augmentent) ; licencier (deux appuis).
2. Production : avatars sur les axes ; un axe terminé devient doré, « Objectif atteint ! » ; garder quelqu'un dessus fait monter « peaufinage » ; étoiles et série parfaite dans le résumé.
3. Journal > Mon entreprise > Sauvegarder, puis Accueil, quitter le mode Play, relancer : « Continuer l'histoire » reprend la partie (date, argent, projets, salariés).

**Dette.**
- Équilibrage à faire en jouant : salaires, fréquence des candidats, peaufinage, bonus de série.
- Les sauvegardes n'ont pas de migration de version (`SAVE_VERSION` = 1) : une sauvegarde d'une ancienne version pourrait se charger avec des champs vides.
- La partie chargée ne restaure pas l'historique du journal (messages) ni la vitesse affichée avant la première lecture.

### Session du 12 décembre 2026 : types d'attractions, recherche par équipes, RH (D55 à D57)

Branche `dev/attractions-recherche-rh` (depuis `dev/etapes-4-5`, elle-même pas encore validée). Demande d'Arnaud du 10/12 (tous les types d'attractions, onglet Attractions dans Recherche, chercheurs salariés ou centres externes, contrats 25/75, durées de conception réalistes, tableau des salariés, glisser-déposer, partie RH).

**Fait.**
- Données : 60 types (`coasters.json`), 12 technologies et 6 brevets ajoutés, `rideTypeId` sur les 108 attractions historiques.
- `ResearchManager` (nouveau), `TechnologyManager` et `PatentManager` simplifiés (plus d'état de recherche propre), `StaffManager` étendu (métiers, moral, formation, augmentation, démission).
- Calculs adaptés aux types non coasters (taille, vitesse minimale, durée de conception par type) ; redevance de brevet au lancement d'un projet.
- UI : Recherche en trois sous-onglets (Technologies / Attractions / Brevets) et fenêtre de choix de l'équipe ; onglet **Équipe** ; `StaffBoard` avec glisser-déposer dans l'Atelier (Planning, Production, accueil de l'Atelier). Fichiers partiels `TestGameplayUI.Research.cs` et `TestGameplayUI.Staff.cs`.
- Sauvegarde : `research` ajouté à `GameSaveData`, `SAVE_VERSION` = 2.
- Compilation : 0 erreur, 0 avertissement. **Pas encore testé dans Unity.**

**À vérifier dans Unity.**
1. Recherche > Attractions : familles, cases colorées, fiche d'un type, « Rechercher » ouvre le choix de l'équipe ; lancer chez un centre externe ; retards annoncés dans le journal.
2. Équipe > Recrutement : embaucher un chercheur ; Recherche : le laboratoire interne devient disponible, sa durée baisse avec le nombre de chercheurs.
3. Contrats > Offres : des types variés apparaissent (pas seulement des coasters en bois), dont des types non maîtrisés.
4. Atelier > Production : glisser une pastille du tableau vers un axe (souris et doigt), la lâcher sur le tableau la libère ; toucher une pastille disponible l'envoie sur l'axe qui manque de monde.
5. Équipe : filtres, tri en touchant les en-têtes, fiche (augmentation, formation, licenciement en deux appuis).
6. Une sauvegarde faite avec la version précédente se charge sans erreur (moral remis à 70).

**Test automatique dans Unity (12/12, via MCP for Unity).** Serveur MCP enregistré dans Claude Code (`claude mcp add --transport http --scope local unityMCP http://localhost:8080/mcp`). Correction trouvée : `ResearchManager.Start(...)` renommée `StartResearch` (Unity réserve `Start`). Vérifié sans erreur en mode Play : nouvelle partie, les 6 onglets, les 3 sous-onglets de Recherche et les 6 familles, 60 fiches d'attraction, 16 fiches de brevet, choix de l'équipe, recherche lancée chez un centre, embauches, filtres et tris de l'onglet Équipe, fiches salariés, contrat accepté puis projet lancé, dépôt d'un salarié sur un axe (`StaffDropTarget.Drop`), sauvegarde puis chargement (salariés, moral, recherche en cours). Simulation de 50 ans : les types modernes n'apparaissent qu'à leur époque (looping 1970, hyper et lancé 1990). Écran Production : 1 520 px de contenu, tient en portrait 1080 x 1920 (environ 1 620 px utiles) mais pas dans un Game view paysage. Pas de capture d'écran possible (Unity ne rend pas le Game view sans le focus). L'autosave de test a été supprimée.

**Retours d'Arnaud (12/12).** Validé (« pour le reste c'est bon ») : fusion dans `main`. Corrigé : le bouton « Accepter » d'une offre est grisé (« Non maîtrisé ») si le type n'est pas maîtrisé ou si les exigences dépassent les technologies maîtrisées (`CalculationSystem.ContractBlockReason`, contrôlé aussi dans `ContractSystem.AcceptContract`). Notés pour plus tard : licences de brevets (§ 10, point 22) et Atelier sans défilement (§ 10, point 23).

**Dette.** Voir § 10, points 20 à 23. Équilibrage du moral, des centres et des coûts de recherche à faire en jouant. Hauteur de la page Planning à vérifier sur écran réel (graphiques + tableau des salariés).

**Fin de session (12/12).** Pause demandée par Arnaud. Tout est dans `main` (poussé). Prochaines actions dans l'ordre : Atelier sans défilement (§ 10, point 23), licence de brevet (§ 10, point 22), équilibrage, phase de construction (§ 10, point 20). Liste détaillée en tête de `CLAUDE.md`.

### Session du 13 décembre 2026 : Atelier sans défilement, compétences en points (D58)

Branche `dev/atelier-points` (depuis `main`). Demande d'Arnaud : tableau des salariés au-dessus du plan, résumé (qualité en étoiles, avancement, bugs) en barre en haut, graphiques réduits mais complets, aucun défilement ; compétences en points (100 points = 1 sur la courbe, débutant = environ 100 points répartis).

**Fait.**
- `StaffManager`, `CoasterManager`, `Constants` : compétences en points (D58), migration des anciennes sauvegardes.
- `ProductionSummary` réécrit en barre ; `TestGameplayUI.BuildProductionView` : hauteurs calculées sur la place restante ; `StaffBoard` compact (sans chercheurs, libellés courts) ; `BlueprintView.EXTRA_HEIGHT` ; `AxisChart.Resize` ; page Planning à aperçus côte à côte ; affichage des points (tableau RH, fiche, barres).
- Vérifié dans Unity via MCP (Game view paysage 1725 x 1287) : Production, Tracé, Éléments, Planning et Bilan tiennent (contenu au plus égal à la zone visible) ; courbes qui montent selon les points ; captures d'écran contrôlées. 0 erreur dans la Console.

**Ajout (même session).** Surbrillance globale de chaque graphique de l'Atelier selon les compétences cumulées sur l'axe, comparées au besoin du moment : **vert** = adaptées (dans la tolérance), **jaune** = trop élevées, **rouge** = trop faibles ; aucune couleur si l'axe n'a rien à faire ou s'il est terminé (bande dorée). Contour et fond teinté, fondu progressif (`AxisChart.UpdateGlow`). Les segments de courbe utilisent les mêmes couleurs. Vérifié dans Unity (les trois états).

**À vérifier par Arnaud.** Rendu en portrait (1080 x 1920) et sur téléphone ; lisibilité des aperçus réduits de la page Planning ; équilibrage (avec des débutants à environ 100 points, il faut plus de monde qu'avant pour suivre les pointillés).

**Ajout (même session) : PC et Android (D59).** Interface adaptée aux deux plateformes. Vérifié dans Unity via MCP en changeant la taille de la fenêtre Game par réflexion (`GameViewSizes`) : **tous les écrans tiennent sans défilement** en 1080 x 1920, 1080 x 2400, 720 x 1280, 1536 x 2048 (tablette), 1920 x 1080, 1366 x 768, 1280 x 800 et 2560 x 1080. Réglages du lecteur : Android portrait uniquement, fenêtre PC redimensionnable. Réserve : en paysage, les titres longs du tableau de bord du Bureau sont tronqués (points de suspension).

**Ajout (même session) : téléphone en paysage (D60).** Android limité au paysage (deux sens). Tailles nommées ajoutées dans la fenêtre Game de l'éditeur (PC 1920x1080, PC 1366x768, PC 2560x1080, Telephone 2400x1080, Telephone 1920x1080, Telephone 1600x720, Tablette 2048x1536). À faire : vérifier la lisibilité sur un vrai téléphone (Unity Remote 5 ou build Android).

**Ajout (même session) : renommages et clientèles (D61).** Atelier : sous-onglets « Planification » et « Conception (n) », bouton « Lancer la conception ». Clientèles cibles et attentes cachées : `Systems/AudienceSystem.cs` (attentes, adéquation, qualité combinée, tirage des clientèles), `Contract.primaryAudience/secondaryAudience`, `CoasterDesign.decorLevel/automationLevel` (niveaux plafonnés par les technologies : `CalculationSystem.MaxDecorLevel/MaxAutomationLevel`), poids des axes dans `ProductionModel` selon ces réglages, `CoasterProject.technicalQuality/audienceFit`, découvertes `ContractSystem.knownAudiences` (sauvegardées, événement `OnAudienceDiscovered`), UI `TestGameplayUI.Audience.cs` (pages Thématisation et Automatisation, rappel des attentes connues, Contrats > Clientèles). La case « Thématisation » des éléments disparaît (décors « Thème complet »). Vérifié dans Unity via MCP en 2400 x 1080 : pages Ingénierie, Thématisation, Clientèles (captures), lancement d'une conception, découverte sauvegardée à 96 %. Équilibrage mesuré sur 5 contrats de 1950 (recherche exhaustive des réglages) : plan par défaut = adéquation 0,67 à 0,87 ; meilleur plan = qualité 0,82 à 0,92 avant peaufinage, donc 95/100 atteignable seulement avec un plan bien ciblé et un planning parfaitement suivi. Anciennes sauvegardes : clientèles tirées au chargement.

**À vérifier par Arnaud.** Ressenti de la difficulté (la note à l'inauguration baisse si le plan ne vise pas la clientèle) ; libellés des niveaux de décors et d'automatisation ; page Contrats > Clientèles (proposition).

### Session du 15 décembre 2026 : réglages à coulisser (D62)

Bandeau du contrat allégé dans Planification ; nouveau composant `Assets/_Project/Scripts/UI/ParamSlider.cs` et `SliderRow` dans `TestGameplayUI.cs`. L'interface n'est pas reconstruite tant qu'un wagon est tenu (`ParamSlider.IsDragging`) ; seul le bas de page (`BuildWorkshopFooter`) est recalculé. Vérifié dans Unity via MCP en 1920x1080 (glissement simulé). Non testé au doigt sur téléphone ni sur les autres formats.

**Ajout (même session) : dimensions et contrat test (D63).** Hauteur réglable, limites par technologies, page Ingénierie en deux colonnes en paysage (réglages à gauche, éléments à droite), ligne « Limites » retirée, « Honoraires à la livraison » sur les cartes de contrat. Vérifié via MCP en 1920x1080 : les 60 types tiennent sans défilement avec toutes les recherches (890 unités au plus sur 958). Non testés : autres formats d'écran, conception complète d'un coaster avec hauteur.

### Session du 16 décembre 2026 : lancements, arbre de recherche, glossaire (D64, D65)

Branche `dev/atelier-points`. Fait : vitesse limitée par la hauteur et systèmes de lancement ; arbre de recherche en frise avec légende des logos ; fiche d'attraction avec photo d'époque et présentation ; glossaire des 60 types (menu et fiche).

**Vérifié dans Unity (MCP, 2400x1080)** : les 60 types du contrat test sont valides et tiennent sans défilement (Ingénierie) ; les 60 pages du glossaire tiennent sur cinq formats paysage (2400x1080, 1920x1080, 1366x768, 2048x1536, 1600x720) ; menu, liste, page, fiche d’attraction et les deux pages de l’arbre vus à l’écran en 2400x1080. Non testé : Android réel, portrait.

**À savoir** : les textes ont été rédigés par Claude ; seules les années des exemplaires ont été comparées à Wikipédia (quand une fiche existait). Les dates signalées « date approchée » ne sont pas sourcées. Avant une sortie commerciale : faire relire les textes, vérifier l'usage des noms de marques et de parcs, garder les crédits CC BY / CC BY-SA. Quelques types n’ont que deux photos (tasses, scrambler, hydraulique, hybride...) : la première sert pour les décennies antérieures.

**Suite (17 décembre 2026) : retouches de l'arbre et clientèles (D66).** Légende de l'arbre sur sa propre ligne sous le choix de la page ; badge B agrandi, rouge (brevet à découvrir) ou vert fluo (découvert). Huit clientèles.
- Équipes de recherche sur deux colonnes en paysage, pour que la frise tienne sans défilement malgré la ligne de légende.
- **`docs/CLIENTELES.md`** : toutes les attentes cachées (profils de base et valeurs exactes par clientèle et type), à régénérer si `AudienceSystem` change.
- Testé dans Unity (5 formats paysage) : aucune clientèle avant son arrivée, arbre et page Clientèles sans défilement, Console vide. Non testé : téléphone réel, portrait, inauguration avec une nouvelle clientèle.
- Constat : une réputation faible ne donne jamais de contrat difficile, et les types non brevetés sont exclus ; les Chasseurs de records sont donc très rares (équilibrage à voir en jouant).

**Suite (17 décembre 2026) : exigences au hasard (D67).** Testé dans Unity sur 5 formats paysage : 24 % des tirages sans exigence, paires de publics toujours cohérentes, 93 % des contrats acceptables en début de partie, aucun plan de départ refusé, livraison refusée si les décors exigés manquent. Au-delà de 3 offres, un second sous-onglet (« Offres 4 à 5 ») évite le défilement. Non testé : une partie complète jusqu'à la livraison, téléphone réel, portrait. À équilibrer en jouant : environ 45 % des tirages contredisent le public sur la vitesse ou les décors.

**Validation (17 décembre 2026).** Arnaud valide `dev/atelier-points` (D58 à D67) : branche fusionnée dans `main`.
