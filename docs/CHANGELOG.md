# Changelog - GDD Coaster Inc

Toutes les modifications notables du Game Design Document seront documentées dans ce fichier.

Le format est basé sur [Keep a Changelog](https://keepachangelog.com/fr/1.0.0/),
et ce projet adhère au [Semantic Versioning](https://semver.org/lang/fr/).

## [1.13] - 2026-12-17

Demandes d'Arnaud : publics cohérents, exigences variables qui touchent aussi les décors et l'automatisation.

### Modifié
- **Section 2.1.6** : associations de clientèles possibles, un contrat sur trois à deux publics ; exigences de zéro à six paramètres, au hasard, pouvant contredire le public ; honoraires selon la part imposée

## [1.12] - 2026-12-17

Demande d'Arnaud : davantage de clientèles cibles.

### Ajouté
- **Section 2.1.6** : Tout-petits, Seniors, Touristes, Chasseurs de records ; année d'arrivée par clientèle ; critère indifférent

### Modifié
- Passionnés à partir de 1970 ; Novices un peu plus ouverts à la vitesse et moins exigeants sur les décors (pour les distinguer des Seniors)

## [1.11] - 2026-12-16

Demande d'Arnaud : vitesse limitée par la hauteur sauf lancement, arbre de recherche plus clair, photos et glossaire.

### Ajouté
- **Section 2.1.8** : vitesse limitée par la hauteur ; systèmes de lancement payants, chacun lié à une technologie (nouvelle : catapulte à contrepoids)
- **Section 2.1.9** : glossaire illustré des 60 types d'attractions

### Modifié
- Arbre de recherche : frise par décennie, une bande par domaine avec la légende des logos, deux pages

## [1.10] - 2026-12-15

Demande d'Arnaud : un même type de montagnes russes doit progresser avec les époques et les technologies.

### Ajouté
- **Section 2.1.7** : longueur et hauteur maximales qui progressent avec les technologies, limite absolue par type, réglage de la hauteur (montagnes russes)
- Cinq technologies : traitement du bois amélioré, calcul au vent et fondations profondes, structures en acier à haute résistance, rails en bois préfabriqués, simulation dynamique du tracé

### Modifié
- Éléments d'inversion compatibles avec les Dive, Flying, Wing et hybrides (ils n'en avaient aucun) ; airtime compatible avec les hybrides

## [1.9] - 2026-12-13

Demande d'Arnaud : attentes cachées des clients, distinctes des exigences minimales visibles.

### Ajouté
- **Section 2.1.6** : clientèle cible de chaque contrat (une à 100 %, ou deux à 80 / 20 %) parmi Familles, Jeunes, Passionnés, Novices ; attentes cachées par clientèle x type d'attraction (vitesse, taille, inversions, décors, automatisation)
- Qualité du plan = 30 % technique + 70 % adéquation ; découverte des attentes à 95/100 de qualité, pour ce couple seulement ; page Contrats > Clientèles
- Planification par compétence : niveaux de décors et d'automatisation débloqués par les technologies ; plus ils sont élevés, plus l'axe demande de compétences

### Modifié
- Atelier : « Planification » (anciennement Conception) et « Conception » (anciennement Production) ; bouton « Lancer la conception »
- La thématisation n'est plus une case à cocher : elle s'applique dès le niveau de décors « Thème complet »

## [1.8] - 2026-12-13

Demande d'Arnaud : Atelier utilisable sans défilement, compétences quantifiées en points.

### Modifié
- **Section 2.1.5** : compétences en points (0 à 150 par axe), 100 points sur un axe = charge 1 sur la courbe ; débutant à environ 100 points répartis ; salaire selon le total des points
- Atelier > Production : qualité (étoiles), avancement et bugs en barre en haut ; équipe au-dessus du plan ; graphiques adaptés à la hauteur de l'écran
- Atelier > Planning : aperçus des trois axes côte à côte

## [1.7] - 2026-12-12

Demandes d'Arnaud du 10/12 : tous les types d'attractions, recherche par équipes, ressources humaines.

### Ajouté
- **Section 2.1.5** : 60 types d'attractions débloqués par la recherche (technologies + brevets du joueur ou des concurrents), redevance par projet quand un brevet appartient à un concurrent
- Durées de conception et de construction propres à chaque type (la construction sur site reste à développer)
- Contrats : 25 % de types maîtrisés, 75 % de types existants dont les brevets sont découverts
- Recherche par le laboratoire interne (chercheurs salariés) ou par quatre centres externes (marge, risque de retard, nombre de chercheurs)
- Ressources humaines : métiers (concepteur, chercheur), spécialités et généralistes, moral, formation, augmentation, démission ; tableau paginé
- Atelier : tableau des salariés par spécialité et occupation, glisser-déposer des salariés sur les axes

### Modifié
- Les brevets se recherchent comme les autres recherches (laboratoire ou centre externe)
- L'équipe quitte l'Atelier pour son propre onglet, Équipe

## [1.6] - 2026-12-10

Demandes d'Arnaud du 08/12 : améliorer encore un peu un projet après l'objectif, Atelier plus ludique ; étapes 4 (sauvegarde) et 5 (salariés) de la feuille de route.

### Ajouté
- **Section 2.1.1** : peaufinage après l'objectif de chaque axe (jusqu'à +3 % par axe, rendements décroissants, bugs corrigés) ; série parfaite (bonus de qualité jusqu'à 2 %) ; qualité estimée en étoiles
- **Section 2.1.1 (Salariés et recrutement)** : candidats tous les 3 mois, spécialistes ou polyvalents, salaires, frais d'embauche, indemnité de licenciement, progression par axe, 8 personnes au plus
- **Section 4.0 (Sauvegarde)** : automatique (3 mois, accueil, sortie, arrière-plan) et manuelle ; « Continuer l'histoire »

### Modifié
- Les finitions ne donnent plus de points fixes décroissants : le gain vient du peaufinage axe par axe

## [1.5] - 2026-12-08

Demande d'Arnaud : remplacer les bulles de points (trop proches de Game Dev Tycoon) par un système de courbes.

### Modifié
- **Section 2.1.1 (Production et livraison)** : trois axes de travail (Ingénierie & structure, Thématisation & décors, Sécurité & automatisation) avec ligne directrice (salariés requis) et courbe de charge réelle ; difficulté technique distincte de la durée théorique ; bugs en sur-effectif et en sous-effectif ; plan de l'attraction dessiné par paliers de 25 % ; finitions = correction des bugs
- **Section 5.2.2 (Atelier)** : sous-onglets Conception / Production ; la page Équipe devient Planning

### Supprimé
- Points Sensations / Ingénierie, priorité de l'équipe et profil idéal caché des types de coasters

## [1.4] - 2026-12-08

### Ajouté
- **Section 2.1.1 (Chantier et livraison)** : le joueur décide quand livrer (bouton « Livrer ») ; en attendant, mois de finitions (défauts corrigés, quelques points en baisse chaque mois), au risque de pénalités de retard

### Modifié
- **Section 3.1** : trois boutons de vitesse x1, x2, x3 (au lieu d'un bouton x1 / x2)

## [1.3] - 2026-12-08

Retours d'Arnaud après son premier test dans Unity.

### Modifié
- **Section 2.1.3 (Appels d'offres)** : plus de budget ni d'avance. Le client paie la construction (plafond de coût), le bureau d'études touche des honoraires à la livraison (+10 % si qualité >= 80 %) ; seules dépenses : frais fixes et recherche
- **Pénalités de retard par palier** : 1 à 3 mois = 20 % des honoraires retenus ; 4 à 12 mois = 50 % ; plus d'un an = résiliation et indemnité de 25 % des honoraires (comme un abandon)
- **Section 3.1 (Temps)** : Lecture / Pause et vitesse x2 dans la barre du haut, un mois = 5 s ; départ en pause ; pause automatique sur les événements importants (option)
- **Section 5.1** : règle « sans défilement » (sous-onglets plutôt que glisser) et boutons compacts
- **Section 5.2.2 (Atelier)** : sous-onglets Tracé / Éléments / Équipe / Bilan, résumé toujours visible, place prévue pour les réglages débloqués par la recherche

### Ajouté
- **Section 5.2.1** : détail du calcul de la capitalisation (Journal > Mon entreprise)

## [1.2] - 2026-12-07

### Ajouté
- **Section 2.0 (Évolution de l'entreprise)** : concepteur et exploitant sont deux activités cumulables
  - Début de partie : bureau d'études uniquement
  - Production sur fonds propres, puis vente clé en main ou exploitation
  - Passage automatique en mode exploitant à la première attraction exploitée, sans perdre le bureau d'études (modèle : groupe Mack)
  - Achat d'une attraction d'un concurrent possible dès le début, mais très coûteux (achat + charges mensuelles) et difficile à rentabiliser
  - Classements constructeurs et exploitants : le joueur figure dans les deux s'il exerce les deux activités
- Concurrents réels issus de la base historique (`Resources/Data/History`)

### Modifié
- **Section 2.2.1** : plus de seuil de capital ou de réputation pour ouvrir la Phase 2

## [1.1] - 2026-02-01

### Ajouté
- **Section 2.2.2 (Finances)** : Système de rachat/vente de parts de parcs
  - Possibilité de racheter des parts de son propre parc
  - Possibilité de racheter des parts de parcs concurrents
  - Possibilité de vendre des parts pour lever des fonds

### Modifié
- **Section 1.2 (Piliers de Gameplay - COMPÉTITION)** : 
  - Précision que la compétition porte sur le développement d'attractions ET sur les franchises de parcs
  - Mention explicite de Disneyland, Universal comme concurrents de franchises

## [1.0] - 2026-02-01

### Ajouté
- Document initial complet avec 11 sections principales
- Concept général et vision du jeu
- Mécaniques de jeu détaillées (Phase 1 Concepteur + Phase 2 Parcs)
- Timeline historique 1950-2025
- Systèmes techniques et architecture de données
- Principes UI/UX et écrans principaux
- Modèles de monétisation
- Roadmap de développement (Alpha/Beta/Release/Post-launch)
- Références et inspirations
- Analyse des risques et mitigation
- KPIs de succès
- Annexes (glossaire, fabricants, idées bonus)

---

## Format des Versions

### [X.Y.Z]
- **X (Majeure)** : Changements majeurs de direction ou refonte complète
- **Y (Mineure)** : Nouvelles fonctionnalités, sections ajoutées
- **Z (Patch)** : Corrections, clarifications, petites améliorations

### Catégories de Changements
- **Ajouté** : Nouvelles fonctionnalités ou sections
- **Modifié** : Changements sur fonctionnalités existantes
- **Obsolète** : Fonctionnalités qui seront retirées
- **Retiré** : Fonctionnalités retirées
- **Corrigé** : Corrections de bugs ou d'erreurs
- **Sécurité** : Changements liés à la sécurité
