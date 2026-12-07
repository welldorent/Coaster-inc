# Coaster Inc — instructions pour Claude Code

## Le projet
Jeu Unity de simulation d'entreprise : le joueur dirige une société de conception de montagnes russes.
Chronologie historique de 1950 à 2030, avec conception de coasters puis gestion de parcs.
Cible : mobile (Android d'abord), PC plus tard. Objectif : passer de l'architecture actuelle à un jeu complet jouable.
Principe du cahier des charges : « une base de données avec une belle interface » (UI épurée, référence Console Tycoon).

## Documentation de référence
- `docs/HANDOFF.md` : historique, décisions, dette technique et feuille de route (**à lire en début de tâche importante**).
- `Coaster Inc - Cahier des charges.docx` (racine) : vision et spécifications du jeu.
- `docs/GDD_Coaster_Inc_v1.1.md` (source de vérité du GDD), `docs/CHANGELOG.md`, `docs/README_GDD_Workflow.md`.
- `Pour unity\` : notes d'architecture cible de février 2026 (structure de dossiers prévue), non à jour.
- **À la fin de chaque session**, mettre à jour ce fichier (état actuel) et `docs/HANDOFF.md` (§ 12 journal des sessions, décisions, dette).

## Point de reprise (dernière session : 7 décembre 2026)
- Fait : état des lieux, documentation à jour, projet Unity complet versionné sur GitHub (tag `reprise-2026-12-07`). **Aucun code de jeu modifié depuis avril 2026.**
- **Question en attente pour Arnaud : écran mobile en portrait ou en paysage ?** (nécessaire pour le Canvas Scaler et l'UI)
- Autres décisions en attente : règle quand l'argent manque (découvert, dette ou faillite).
- Prochaine étape validée : **étape 1, stabilisation**, puis 2 (conception de coaster + livraison de contrat) et 3 (contenu + recherche). Détail dans `docs/HANDOFF.md` § 12.

## Emplacements
- Projet Unity = **repo Git** (depuis le 7 décembre 2026) : `C:\Users\avxb4\Desktop\Programation\Projets\Unity\Coaster Inc\`, remote `origin` = https://github.com/welldorent/Coaster-inc, branche `main`.
- Versionné : `Assets/` (scènes, scripts, `.meta`), `Packages/`, `ProjectSettings/`, `docs/`, `Pour unity/`, `CLAUDE.md`, `README.md`, cahier des charges. Exclu (`.gitignore`) : `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `Build*/`, `.csproj`/`.sln`.
- L'ancienne copie `Git\Coaster-inc\` et ses `sync-*.bat` ont été supprimés le 07/12/2026 (tout leur contenu est dans l'historique du dépôt).

## Workflow Git (décision D20)
- **Claude Code commite et pousse lui-même** sur `main` **après chaque amélioration validée par Arnaud** (testée dans Unity), sans redemander à chaque fois.
- Ne pas commiter du travail non validé ; ne jamais forcer un push (`--force`) ni réécrire l'historique sans accord explicite.
- Vérifier `git status` avant de commiter : pas de fichiers parasites (builds, `Library/`), toujours le `.meta` avec son fichier.
- Messages : Conventional Commits en français, terminés par la ligne `Co-Authored-By` demandée par Claude Code.

## Environnement
- **Unity 6000.6.8f1** (Unity 6), template **2D URP**. Mis à jour depuis 6000.2.5f1 le 7 décembre 2026.
- Packages notables : Input System 1.20.1, URP 17.6, uGUI 2.6 (TextMeshPro inclus), **MCP for Unity** (`com.coplaydev.unity-mcp` v10) pour piloter l'éditeur depuis Claude Code.
- Active Input Handling = **Both**.

## État actuel du code (vérifié le 7 décembre 2026)
Rien n'a changé dans le code depuis le 7 avril 2026. 10 scripts, ~4 000 lignes, dans `Assets/_Project/Scripts/` :

| Dossier | Script | Namespace |
|---|---|---|
| Core | `GameManager` (orchestrateur, accès `GameManager.Finance/Time/Reputation/Contracts`) | `CoasterInc.Core` |
| Core | `FinanceManager`, `TimeManager`, `ReputationManager` | `CoasterInc.Core` |
| Systems | `ContractSystem` (+ `Contract`, `ContractRequirements`, `ContractDelivery`, `ContractDifficulty`) | `CoasterInc.Systems` |
| Data | `CoasterData`, `TechnologyData` (ScriptableObjects, **aucun asset créé**) | `CoasterInc.Data` |
| UI | `TestGameplayUI` (UI de test) | `CoasterInc.UI` |
| Utils | `Enums`, `Constants` (`GameConstants`…) | `CoasterInc` |

- Dossiers vides : `Scripts/Managers`, `Scripts/Save`, `_Project/Scenes`, `_Project/Prefabs`, `_Project/ScriptableObjects`, `_Project/StreamingAssets`.
- **Scène de test = `Assets/Scenes/SampleScene.unity`** (seule scène du build) : GameObject `GameManager`, Canvas (TextDate, TextMoney, TextReputation, TextRepLevel, TextLog, ContractList, BtnPause, BtnSpeed1/2/3), GameObject `UI` avec `TestGameplayUI`, qui lance `StartNewGame(Normal)` dans `Start()`.
- Boucle actuelle : le temps avance (5 s réelles par mois), la réputation évolue, les contrats se génèrent et s'acceptent (avance de 30 %). **Aucun contrat ne peut réussir** : rien n'appelle `ContractSystem.DeliverContract`.
- Lacunes principales (détail dans HANDOFF § 10) : `FinanceManager` et `ContractSystem` sans `GetSaveData/LoadFromSaveData` ; `ProcessMonthlyFinances()` jamais appelé ; transactions datées avec `DateTime.Now` ; `Input.GetKeyDown` legacy dans `GameManager.Update` ; deux pauses non synchronisées (Échap → `GameManager.SetPause`, bouton → `TimeManager.TogglePause`) ; `ContractList` sans Layout Group ; Canvas Scaler en taille de pixel constante (800×600), pas adapté au mobile.

## Conventions de code
- Namespaces : `CoasterInc.Core` (managers centraux), `CoasterInc.Systems` (systèmes de gameplay), `CoasterInc.Data` (ScriptableObjects), `CoasterInc.UI` (interface), `CoasterInc` (enums et constantes globales).
- Tous les managers et systèmes sont des singletons avec `Initialize()`, `Reset()`, `GetSaveData()`, `LoadFromSaveData()` (+ classe `[Serializable] XData` dans le même fichier). Ils sont créés par `GameManager` sur son GameObject.
- Communication par `event Action<…>` ; `TimeManager.OnMonthPassed` est le tick de gameplay principal.
- Architecture de type MVC : données (ScriptableObjects), logique (Managers/Systems), UI (couche séparée).
- Équilibrage : aucune valeur magique dans la logique, tout dans `GameConstants`.
- Logs : `if (GameConstants.DEBUG_MODE) Debug.Log("[NomDuScript] …")` ; outils de test via `[ContextMenu]` sous `#if UNITY_EDITOR`.
- TextMeshPro partout : toujours `TMPro.TMP_Text`, jamais `UnityEngine.UI.Text`.
- `FindFirstObjectByType`, jamais `FindObjectOfType`. Dans `GameManager`, écrire `UnityEngine.Time` (car `GameManager.Time` = `TimeManager`).
- Nouveau code : Input System (`UnityEngine.InputSystem`), pas l'API `Input.*`.
- Commentaires, logs et textes en **français** ; identifiants en anglais.
- Commits : Conventional Commits en français (`feat(contracts): …`, `fix(…)`, `docs(…)`).
- Développer les systèmes un par un et les valider dans la scène de test avant de passer au suivant.

## Travailler avec Arnaud
- Tout en français. Proposer une prochaine étape claire et justifiée, puis agir.
- Indiquer le chemin exact de chaque fichier, s'il remplace l'ancien, et **toutes les manipulations à faire dans l'éditeur Unity, pas à pas** (sauf si faites via MCP for Unity).
- Commandes PowerShell avec les vrais chemins, entre guillemets (le dossier contient un espace).
- Une fois l'étape validée par Arnaud : commit + push par Claude Code (voir Workflow Git).

## Pièges connus
- `Input.GetKeyDown(...)` (ancien Input) en conflit avec le package Input System : Project Settings → Player → Other Settings → Active Input Handling → **Both** (déjà réglé localement). Correctif durable : migrer vers Input System.
- Fins de ligne : `.gitattributes` normalise (`text=auto`) ; les avertissements « LF will be replaced by CRLF » sont sans gravité.
- Fermer un `.docx` dans Word avant de commiter (sinon un fichier temporaire `~$…` existe ; il est ignoré).
- Boutons UI non cliquables si un Panel est dessiné par-dessus : dans la Hierarchy, plus bas = au-dessus.
