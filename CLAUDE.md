# Coaster Inc — instructions pour Claude Code

## Le projet
Jeu Unity de simulation d'entreprise : le joueur dirige une société de conception de montagnes russes.
Chronologie historique de 1950 à 2030, avec conception de coasters puis gestion de parcs.
Cibles : **PC et Android, tous deux en paysage** (D60 ; Android verrouillé en paysage, fenêtre PC redimensionnable). La mise en page portrait existe encore en secours (D59). **Lisibilité sur téléphone à vérifier** (HANDOFF D60). Objectif : passer de l'architecture actuelle à un jeu complet jouable.
Principe du cahier des charges : « une base de données avec une belle interface » (UI épurée, référence Console Tycoon).

## Documentation de référence
- `docs/HANDOFF.md` : historique, décisions, dette technique et feuille de route (**à lire en début de tâche importante** ; § 12 = journal des sessions).
- `Coaster Inc - Cahier des charges.docx` (racine) : vision et spécifications du jeu.
- `docs/GDD_Coaster_Inc_v1.1.md` (source de vérité du GDD), `docs/CHANGELOG.md`, `docs/README_GDD_Workflow.md`.
- `Pour unity\` : notes d'architecture cible de février 2026 (structure de dossiers prévue), non à jour.
- **À la fin de chaque session**, mettre à jour ce fichier (état actuel) et `docs/HANDOFF.md` (§ 12 journal des sessions, décisions, dette).

## Point de reprise (dernière session : 17 décembre 2026)
- **Validé par Arnaud le 17/12** : toute la branche `dev/atelier-points` (D58 à D67), fusionnée dans `main`. Les mentions « à valider » ci-dessous pour D58 à D67 sont donc levées. **Prochaine étape** : rendre la Thématisation ludique (nouvelle branche `dev/<sujet>` depuis `main`), puis l'Automatisation. Restent à essayer : une partie jusqu'à l'inauguration, un vrai téléphone.
- **Session du 16/12**, même branche `dev/atelier-points`, **à valider par Arnaud** : vitesse limitée par la hauteur sauf **système de lancement** payant (D64, GDD § 2.1.8) ; **arbre de recherche** en frise (décennies x domaines, légende des logos, deux pages) ; **glossaire** illustré des 60 types (D65, menu et fiche d'une attraction), photos par décennie.
- **17/12** : huit **clientèles** qui arrivent avec les époques (D66), légende et badge B de l'arbre de recherche retouchés, testé dans Unity. **À valider par Arnaud.** Toutes les attentes cachées sont listées dans `docs/CLIENTELES.md` (à régénérer si les profils changent).
- **17/12 (suite)** : exigences du client au hasard, de « carte blanche » à tout imposé, décors et automatisation compris, pouvant contredire le public ; doubles clientèles cohérentes (D67). Testé dans Unity. **À valider par Arnaud.**
- Glossaire : textes et photos dans `Resources/Data/glossary.json` et `Resources/Photos/` ; toute photo ajoutée doit avoir auteur, licence et adresse, et une ligne dans `docs/CREDITS.md`.
- **Session du 15/12**, même branche `dev/atelier-points` : longueur et vitesse à coulisser (wagon sur rail, `ParamSlider`, D62), exigences à côté des réglages, bandeau réduit au temps et à la clientèle visée (**validé par Arnaud**).
- Même session : **hauteur réglable et limites de longueur / hauteur qui progressent avec les technologies** (D63, `CalculationSystem.SizeCaps`, GDD § 2.1.7), cinq technologies de structure. **À valider par Arnaud.**
- **CONTRAT TEST À SUPPRIMER avant la sortie** (Contrats > Contrat test, `UI/TestGameplayUI.TestContract.cs`, marche à suivre dans HANDOFF § 10) : Planification avec toutes les recherches, pour essayer l'interface.
- **Suite prévue avec Arnaud** : même travail (réglages ludiques, progrès techniques) pour Thématisation puis Automatisation.
- **Session du 13/12**, branche **`dev/atelier-points`** (poussée, **non fusionnée**, à faire valider par Arnaud) : Atelier sans défilement (barre de résumé en haut, équipe au-dessus du plan, hauteurs adaptées à l'écran) et **compétences en points** (D58, 100 points = 1 sur la courbe). Vérifié dans Unity via MCP en paysage.

- Même session : **clientèles cibles et attentes cachées** (D61, GDD § 2.1.6) : contrats à une ou deux clientèles (80/20), attentes par clientèle x type découvertes à 95/100 (Contrats > Clientèles), Planification en 5 pages (Ingénierie, Thématisation, Automatisation, Planning, Bilan) avec niveaux de décors et d'automatisation ; Atelier renommé Planification / Conception. Testé dans Unity via MCP, **à valider par Arnaud**.

- Même session : **surbrillance verte / jaune / rouge** des graphiques de l'Atelier selon les compétences, et **interface PC + Android** (D59) : tout tient sans défilement sur 8 formats testés (téléphones, tablette, PC 16:9, 16:10, 21:9).

### Prochaines actions, dans l'ordre (décidé avec Arnaud le 12/12)
1. ~~Atelier sans défilement~~ : fait le 13/12 (D58), à valider par Arnaud (portrait, téléphone).
1 bis. **À valider par Arnaud au retour** : toute la branche `dev/atelier-points` (D58 à D65 : Atelier sans défilement, surbrillance, PC + Android paysage, Planification / Conception, clientèles et attentes cachées). Pas encore testé par lui : inauguration réelle avec l’accueil de la clientèle, page Contrats > Clientèles, libellés des niveaux de décors et d’automatisation. Après validation : fusionner dans `main`.
2. **Licence d'un brevet** auprès d'un concurrent (droit d'usage : prix, durée, refus possible). Règle d'Arnaud : un contrat n'est acceptable que si toutes les technologies et tous les brevets sont recherchés **ou** si la licence est obtenue. Remplacera la redevance automatique (`PatentManager.PayRideRoyalty`).
3. Équilibrage en jouant (salaires, moral, centres de recherche, coûts et durées des 60 types).
4. Phase de construction sur site (`buildMonths`), puis étape 6 (vraie UI) et 7 (build Android).
- Début de session : démarrer le serveur MCP dans Unity (Window > MCP for Unity) ; Claude Code y est connecté (`unityMCP`, outils `mcp__unityMCP__*`). Tester : arrêter puis relancer le mode Play après une modification (Unity ne recompile pas en Play), `ScreenCapture.CaptureScreenshot` vers le scratchpad pour voir l'écran, fermer `intro` et `mainMenu` par réflexion.

- Session du 12/12, branche **`dev/attractions-recherche-rh`** (créée depuis `dev/etapes-4-5`, poussée, **non fusionnée**) : **60 types d'attractions** à rechercher (D55), contrats 25 % maîtrisés / 75 % existants, durées de conception par type ; **recherche par équipes** (laboratoire interne ou centres externes, D57) ; **RH** (onglet Équipe, moral, formation, augmentation, D56) ; tableau des salariés et glisser-déposer dans l'Atelier. Compile 0/0, testé dans Unity via MCP puis par Arnaud.
- **Validé par Arnaud le 12/12** et fusionné dans `main` (avec `dev/etapes-4-5`). Bouton « Accepter » grisé pour un contrat non concevable (`CalculationSystem.ContractBlockReason`).
- **Prochaines tâches** (HANDOFF § 10, points 22-23) : **Atelier sans défilement** (Production et Planning débordent) ; **licence d'un brevet** auprès d'un concurrent (droit d'usage négocié, remplacera la redevance automatique).
- **Note à ne pas perdre** : la **phase de construction sur site** n'est pas développée ; `buildMonths` est stocké par type (HANDOFF § 10, point 20).
- Session du 10/12, branche **`dev/etapes-4-5`** (poussée, **non fusionnée**) : peaufinage après l'objectif + série parfaite + étoiles (D52), Atelier ludique (avatars, effets, sous-onglet **Équipe**), **étape 5** salariés et recrutement (D53), **étape 4** sauvegarde JSON + « Continuer » (D54). Fusionnée dans `main` le 12/12.
- Ensuite : étape 6 (vraie UI), 7 (build Android) ; équilibrage (salaires, candidats, peaufinage).
- **Validé par Arnaud le 08/12** (« parfait pour le moment ») : production à trois axes et fondateur seul. `dev/etapes-1-3` fusionnée dans `main`.
- Session du 08/12 (suite 3) : Atelier vide corrigé (CanvasRenderer manquant), **fondateur seul salarié** au profil moyen, compétences par axe (D51), symbole % réparé. **Pas encore testé dans Unity.**
- Session du 08/12 (suite 2) : **production à trois axes** (D50, GDD v1.5) qui remplace les bulles de points : Ingénierie & structure, Thématisation & décors, Sécurité & automatisation ; ligne directrice (salariés idéaux) en pointillés et courbe de charge réelle en temps réel ; difficulté technique distincte de la durée théorique ; plan de l'attraction dessiné par paliers de 25 % ; Atelier en sous-onglets Conception / Production. **Pas encore testé dans Unity.**
- Session du 08/12 (suite) : **livraison décidée par le joueur** (bouton Livrer, mois de finitions qui corrigent les défauts et ajoutent quelques points), boutons **x1 / x2 / x3**, bulles étalées sur tout le mois (D49). Contrats et Atelier en sous-onglets validés par Arnaud.
- Session du 08/12 : **contrats à honoraires** (le client paie la construction, plafonnée ; pénalités de retard par palier), **temps en Lecture / Pause** (5 s par mois, x2, pause automatique), **aucun défilement** (Atelier en 4 sous-onglets, Contrats en 2), **capitalisation** recalculée et détaillée dans Mon entreprise.
- Session du 07/12 (suite) : interface « esprit Game Dev Tycoon » demandée par Arnaud : thème clair et coloré, scène animée du bureau, bulles de points Sensations / Ingénierie / défauts pendant la construction, note du public à l'inauguration, présentation du jeu en début de partie (HANDOFF § 12, D27 à D29).
- Session du 07/12 (suite 9) : **base de données historique** (47 entreprises réelles, 46 parcs, 108 attractions, 18 types, 47 sous-types) et **concurrents réels** dans la Gazette (HANDOFF § 12, D42-D43). Compile, validée hors de Unity, **pas encore testée dans Unity**.
- **Règle de design (D44, GDD v1.2 § 2.0)** : concepteur et exploitant sont cumulables. Début en bureau d'études ; production sur fonds propres puis vente clé en main ou exploitation ; la première attraction exploitée ouvre automatiquement le mode exploitant (bureau d'études conservé, modèle groupe Mack) ; achat d'une attraction à un concurrent possible dès le début mais très coûteux. Aucun seuil de déblocage.
- Étapes 1 à 3 de la feuille de route **codées** sur la branche `dev/etapes-1-3` : stabilisation, conception de coaster + livraison de contrat, 5 coasters + 22 technologies + recherche. Compile sans erreur ni avertissement (vérifié avec `dotnet build`), testé par Arnaud le 08/12 (retours traités, à revalider).

## Emplacements
- Projet Unity = **repo Git** : `C:\Users\avxb4\Desktop\Programation\Projets\Unity\Coaster Inc\`, remote `origin` = https://github.com/welldorent/Coaster-inc, branche principale `main`.
- Versionné : `Assets/` (scènes, scripts, `.meta`), `Packages/`, `ProjectSettings/`, `docs/`, `Pour unity/`, `CLAUDE.md`, `README.md`, cahier des charges. Exclu (`.gitignore`) : `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `Build*/`, `.csproj`/`.sln`.
- L'ancienne copie `Git\Coaster-inc\` et ses `sync-*.bat` ont été supprimés le 07/12/2026 (tout leur contenu est dans l'historique du dépôt).

## Workflow Git (décision D20, précisée le 07/12/2026)
- Le travail en cours se fait sur une branche `dev/<sujet>` (commits de sauvegarde autorisés, poussés sur GitHub).
- **Après validation par Arnaud** (testé dans Unity), Claude Code fusionne dans `main` et pousse lui-même, sans redemander.
- Ne jamais forcer un push (`--force`) ni réécrire l'historique sans accord explicite.
- Vérifier `git status` avant de commiter : pas de fichiers parasites (builds, `Library/`), toujours le `.meta` avec son fichier. Les `.meta` des nouveaux fichiers n'existent qu'après qu'Unity les a importés : les commiter ensuite.
- Messages : Conventional Commits en français, terminés par la ligne `Co-Authored-By` demandée par Claude Code.

## Environnement
- **Unity 6000.6.8f1** (Unity 6), template **2D URP**.
- Packages notables : Input System 1.20.1, URP 17.6, uGUI 2.6 (TextMeshPro inclus), **MCP for Unity** (`com.coplaydev.unity-mcp` v10) : serveur HTTP `http://localhost:8080/mcp` (à démarrer dans Unity, Window > MCP for Unity), enregistré dans Claude Code le 12/12/2026 (`claude mcp add --transport http --scope local unityMCP http://localhost:8080/mcp`). Permet de compiler, lire la Console, lancer le mode Play et exécuter du C# (`execute_code`). Pour faire avancer les images sans le focus : `Application.runInBackground = true`. La capture d'écran par caméra ignore l'UI en surcouche ; elle écrit dans `Assets/Screenshots` (à supprimer, ne pas commiter).
- Active Input Handling = **Both** (le code n'utilise plus l'ancien `Input`).
- **Vérifier la compilation sans Unity** : le SDK .NET 9 est installé. Copier `Assembly-CSharp.csproj` en remplaçant les `<Compile Include>` par `Assets/_Project/Scripts/**/*.cs` (chemins absolus en `/`), puis `dotnet build`. Le `.csproj` d'origine ne liste que les fichiers connus d'Unity.

## État actuel du code (12 décembre 2026, branche `dev/attractions-recherche-rh`)
`Assets/_Project/Scripts/` :

| Dossier | Script | Rôle |
|---|---|---|
| Core | `GameManager` | Orchestrateur. Crée les managers, **distribue le tick mensuel dans un ordre fixe**, **fait avancer le temps** : `IsPlaying` (Lecture / Pause du joueur, Échap) distinct de `IsPaused` (fenêtre ouverte), `SetSpeedIndex` x1 / x2 / x3, un mois = `MONTH_SECONDS` (5 s), pause automatique sur les événements importants si `GameSettings.AutoPause`, fin de partie (`OnGameOver`). Accès `GameManager.Finance/Time/Reputation/Contracts/Technologies/Coasters` |
| Core | `TimeManager` | Date 1950–2030 ; n'avance que par `GameManager` (`AdvanceMonths`), plus de boucle temps réel propre |
| Core | `FinanceManager` | Frais de bureau mensuels, découvert + agios, faillite, prêts, transactions à la date du jeu, sauvegarde |
| Core | `ReputationManager` | 0–100, six niveaux, décroissance annuelle |
| Core | `GameSettings` (statique), `AudioManager` | Réglages du joueur (PlayerPrefs : musique, effets, volume, présentation, pause automatique) ; son : effets synthétisés en code, musique facultative (`Resources/Audio/music`) |
| Systems | `ContractSystem` | Contrats calés sur la technologie réelle de l'époque ; **honoraires** (`fee`) versés à la livraison, construction payée par le client dans la limite de `costCap` ; pénalités de retard par palier, résiliation après 12 mois de retard (D45) ; sauvegarde |
| Systems | `CalculationSystem` (statique) + `CoasterDesign`, `CoasterStats` | Formules : coût, délai, plaisir, innovation, qualité, capacité ; niveau technologique d'une époque |
| Managers | `TechnologyManager` | Technologies et **types d'attractions maîtrisés** (`IsRideUnlocked`, `CanResearchRide`, `UnlockRide`) ; plus d'état de recherche propre (D57), surcoût si en avance sur l'histoire, brevets ; `requiredPatents` = brevets (PatentData) qui doivent être découverts ; coût = base + redevances |
| Managers | `CompetitorManager` | **Concurrents réels** (base historique) : entrées, changements de nom, fusions, faillites aux dates réelles ; valeur = chiffre d'affaires réel converti × multiple + aléa ; vraies montagnes russes inaugurées à leur date + coasters fictifs ; brevets historiques non pris par le joueur ; rubrique « Vie des affaires » ; classements par rôle : bureaux d'études toujours, exploitants en plus si `PlayerIsOperator` (GDD § 2.0, D44) ; **valeur estimée du joueur** (trésorerie nette + 1,2 × CA 12 mois + réputation + brevets, détail par `GetPlayerValueBreakdown`, D48) |
| Managers | `PatentManager` | **Brevets** = découvertes généralistes (`PatentData`, `patents.json`), distinctes des technologies : recherchés via `ResearchManager`, course contre la date historique, valables 10 ans ; redevance de 15 % payée par qui exploite un brevet d'autrui (recherche et recherches filles), perçue chaque janvier par le joueur sur ses brevets |
| Systems | `AudienceSystem` (statique) | **Clientèles** (D61) : attentes cachées par clientèle x type, adéquation du plan, qualité combinée (30 % technique + 70 % adéquation), tirage des clientèles d'un contrat |
| Systems | `ProductionModel` (statique) + `AxisState`, `ProductionPlanning` | **Production à trois axes** (D50) : difficulté technique, planning déterministe (lignes directrices = salariés requis), vitesse proportionnelle, précision, taux de bugs |
| Managers | `CoasterManager` | Projets de construction (gratuits pour un contrat, payés au mois sur fonds propres) : 3 axes, **affectation** des salariés (`AddStaff`, `RemoveStaff`, `AssignStaff`, `Unassign`, `RefreshForces`), **simulation continue** `Simulate(dtMois)` appelée à chaque image par `GameManager` ; bugs hors tolérance ; **peaufinage** des axes terminés et **série parfaite** (D52) ; qualité = plan × alignement + peaufinage + série − bugs ; **livraison au choix du joueur** (`DeliverProject`, D49) |
| Managers | `StaffManager` | **Salariés** (`StaffMember`, compétence par axe **en points**, 100 = 1 sur la courbe, D58 ; fondateur seul au départ) : candidats tous les 3 mois, embauche, salaires (dépenses mensuelles), licenciement, progression par axe (D53) ; **métiers** concepteur / chercheur, spécialité (`Specialty`, généraliste), **moral** et productivité, augmentation, formation, démission (D56) |
| Managers | `ResearchManager` | **Toutes les recherches** (technologies, types d'attractions, brevets ; `ResearchKind`) : laboratoire interne (chercheurs salariés, un projet) et centres externes (`ResearchCenter`, marge, retard, un projet chacun) ; devis `QuoteInternal` / `QuoteCenter`, `Start`, tick avant `StaffManager` (D57) |
| Core | `SaveManager` (statique) + `GameSaveData` | **Sauvegarde JSON** (D54) : emplacements `autosave` et `sauvegarde` dans `persistentDataPath`, écriture atomique, `LatestSlot`, `Describe` |
| Data | `CoasterData` (= **type d'attraction**, 60 dans `coasters.json`, familles, technologies et brevets requis, durées de conception et de construction, D55), `TechnologyData`, `PatentData`, `CompetitorData` (fictifs, inutilisés depuis D43) (ScriptableObjects), `GameDatabase` (statique) | `GameDatabase` lit `Assets/_Project/Resources/Data/coasters.json` et `technologies.json` et crée les ScriptableObjects en mémoire |
| Data/History | `HistoryModels`, `HistoryEconomics`, `HistoryValidator` (C# purs), `HistoryDatabase` | **Base de données historique** `Resources/Data/History/*.json` (entreprises, parcs, attractions, types/sous-types, CPI et changes) : chargement, conversions monétaires, coût estimé d'une attraction, valeur d'une entreprise, vérification (doublons, références, ≥ 5 concurrents par an et par rôle) |
| Editor | `HistoryDatabaseWindow` | Menu **Coaster Inc > Base de données** : tableaux filtrables, concurrents par année, rapport de vérification ; doublons surlignés |
| UI | `UIFactory`, `UIEffects` (+ `UISprites`), `OfficeScene`, `IntroPanel`, `MainMenu`, `OptionsPanel`, `ResearchTree`, `UIIcons`, `Gazette` (+ `NewsFonts`, `Engraving`), `CurveGraphic`, `AxisChart`, `BlueprintView`, `ParamSlider` (réglage à coulisser, D62), `ProductionSummary` (écran Production, étoiles, série parfaite), `StaffWidgets` (avatars, barres de compétence, spécialités, moral), `StaffBoard` (tableau spécialité x occupation, glisser-déposer `StaffDrag` / `StaffDropTarget`), `TestGameplayUI` (classe partielle : + `TestGameplayUI.Research.cs`, `TestGameplayUI.Staff.cs`), `GlossaryPanel` et `RidePhotoView` (glossaire, D65) | **Atelier** = sous-onglets Conception (Tracé / Éléments / Planning / Bilan) et Production (3 graphiques d'axes à gauche, plan de l'attraction par paliers à droite) ; **Journal** = sous-onglets La Gazette (Une façon journal : papier texturé, polices libres, gravure de l'attraction la plus chère du semestre, brevets récents, classement par valeur) et Mon entreprise (statistiques, registre, réglages) ; **Recherche** = sous-onglets Technologies (arbre compact, logos dessinés en code, liens orthogonaux, badge B) et Brevets (bureau externe, cartes par situation) ; Bureau adaptatif (scène au-dessus en portrait, à gauche sur écran large) ; **Accueil** (Histoire, Bac à sable à venir, Options, Quitter), puis UI prototype construite en code (portrait 1080×1920, thème clair) : barre du haut, **scène animée du bureau** (projets, salariés, pastille par bug, chantier vu par la fenêtre), onglets Bureau (scène + tableau de bord « À faire ») / Contrats / Atelier / Recherche / Journal (hors Bureau, la scène est masquée et le contenu prend toute la hauteur), présentation en début de partie, fenêtre d'inauguration (note sur 10), bandeaux de notification ; désactive l'ancien Canvas de la scène |
| Utils | `Enums`, `Constants` | `GameConstants` (section « Équilibrage du prototype ») |

- Namespaces : `CoasterInc.Core` (Core), `CoasterInc.Systems` (Systems **et** Managers), `CoasterInc.Data` (+ `CoasterInc.Data.History`), `CoasterInc.UI`, `CoasterInc.EditorTools` (Editor), `CoasterInc` (Utils).
- **Ordre du tick mensuel** (`GameManager.HandleMonthPassed`) : production → recherche (`ResearchManager`) → salariés → brevets → concurrents → contrats → finances → réputation, puis `OnMonthProcessed` (rafraîchissement UI). Les systèmes ne s'abonnent plus eux-mêmes au temps.
- Scène de test : `Assets/Scenes/SampleScene.unity` (GameObject `GameManager` + GameObject `UI` avec `TestGameplayUI`). L'ancien Canvas posé à la main est désactivé au lancement ; il peut être supprimé.
- Sauvegarde : `SaveManager` (statique, `Core`) + `GameManager.SaveGame/LoadGame/AutoSave` (D54). Tout nouveau manager doit ajouter ses données à `GameSaveData` et au chargement dans `GameManager.LoadGame`.

## Conventions de code
- Tous les managers et systèmes sont des singletons avec `Initialize()`, `Reset()`, `GetSaveData()`, `LoadFromSaveData()` (+ classe `[Serializable] XData` dans le même fichier). Ils sont créés par `GameManager` sur son GameObject ; un doublon détruit le composant (`Destroy(this)`), pas le GameObject.
- Temps : exposer `OnMonthTick(year, month)` (et `OnYearTick` si besoin), appelés par `GameManager`. Pas d'abonnement direct au `TimeManager` dans les systèmes.
- Communication par `event Action<…>`. Les singletons utilisent `FindAnyObjectByType` (`FindFirstObjectByType` est obsolète dans Unity 6.6).
- Données de jeu : JSON dans `Resources/Data/` (identifiants texte, références par `id`), converties en ScriptableObjects par `GameDatabase`. Ajouter un champ = l'ajouter au ScriptableObject, à la classe JSON de `GameDatabase` et à la conversion.
- Base historique (`Resources/Data/History/`) : classes C# pures lues par JsonUtility (pas de ScriptableObject). Inconnu = -1 ou "" ; `estimate` = estimation du jeu ; `approx` = « environ » selon la source ; `partial` = fiche à compléter ; une ou plusieurs URL dans `sources`. Après une modification, ouvrir **Coaster Inc > Base de données** et vérifier qu'il n'y a aucune erreur.
- Prix en « € de 1950 » dans les données, multipliés par `CalculationSystem.Inflation(year)` (2 %/an).
- Équilibrage : pas de valeur magique dans la logique, tout dans `GameConstants` (les paramètres de formules propres à un système sont des `const` nommées en tête de fichier).
- Logs : `if (GameConstants.DEBUG_MODE) Debug.Log("[NomDuScript] …")` ; outils de test via `[ContextMenu]` sous `#if UNITY_EDITOR`.
- TextMeshPro partout (`TMP_Text` / `TextMeshProUGUI`). Éviter les symboles absents de la police par défaut LiberationSans (≥, ✓, emojis…).
- Dans `GameManager`, écrire `UnityEngine.Time` (car `GameManager.Time` = `TimeManager`). Ne pas utiliser `??` / `??=` sur des objets Unity (faux null).
- Input : `UnityEngine.InputSystem` uniquement.
- Commentaires, logs et textes en **français** ; identifiants en anglais.

## Travailler avec Arnaud
- Tout en français. Proposer une prochaine étape claire et justifiée, puis agir. Il laisse Claude libre des choix techniques mais veut un résultat jouable vite.
- Indiquer le chemin exact de chaque fichier, s'il remplace l'ancien, et **toutes les manipulations à faire dans l'éditeur Unity, pas à pas**.
- Commandes PowerShell avec les vrais chemins, entre guillemets (le dossier contient un espace).
- Il a activé la dictée vocale de Claude Code : ses messages peuvent contenir des erreurs de transcription.

## Ressources tierces
- Polices (OFL) et texture de papier (CC0) dans `Assets/_Project/Resources/Fonts` et `Textures` ; crédits et licences : `docs/CREDITS.md`. Les polices TextMeshPro sont créées à l'exécution (`NewsFonts`), sans manipulation dans l'éditeur.
- Données historiques : faits tirés de Wikipédia (CC BY-SA) et de rapports annuels, sources dans chaque fiche (voir `docs/CREDITS.md`).
- **Interface : boutons compacts** (environ 60 px, police 24), jamais de boutons géants (demande d'Arnaud du 07/12/2026).
- **Paysage d'abord** (D59-D60) : tester chaque écran avec les tailles nommées de la fenêtre Game (PC 1920x1080, Telephone 2400x1080, Telephone 1600x720…) ; en paysage la hauteur utile n'est que d'environ 960 unités : exploiter la largeur (`ReflowColumns`, colonnes, double page) plutôt que la hauteur. `UIFactory.IsLandscape` pour adapter une mise en page.
- **Aucun défilement** : chaque écran tient en entier ; trop d'informations = sous-onglets (Atelier : Conception [Tracé / Éléments / Planning / Bilan] et Production ; Contrats : Mes contrats / Offres). Demande d'Arnaud du 08/12/2026 (D47).

## Pièges connus
- Fins de ligne : `.gitattributes` normalise (`text=auto`) ; les avertissements « LF will be replaced by CRLF » sont sans gravité.
- Fermer un `.docx` dans Word avant de commiter (sinon un fichier temporaire `~$…` existe ; il est ignoré).
- Les fichiers ajoutés hors de l'éditeur ne sont importés (et leurs `.meta` créés) qu'au retour du focus sur Unity.
