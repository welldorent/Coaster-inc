# COASTER INC
## Game Design Document

**Simulation de Gestion - Création de Montagnes Russes & Parcs d'Attractions**

---

## Informations du Projet

| Élément | Détail |
|---------|--------|
| **Version** | 1.13 - Exigences au hasard |
| **Date** | 08/12/2026 |
| **Plateforme** | PC et Android, en paysage ; iOS envisageable |
| **Moteur** | Unity (C#) |
| **Genre** | Simulation / Gestion / Tycoon |
| **Public cible** | Joueurs amateurs de jeux de gestion et de stratégie |

---

## Historique des Versions

| Version | Date | Modifications |
|---------|------|---------------|
| 1.0 | 01/02/2026 | Document initial |
| 1.1 | 01/02/2026 | Ajout système rachat/vente parts de parcs + précision compétition franchises |
| 1.2 | 07/12/2026 | § 2.0 : concepteur et exploitant cumulables, passage automatique en exploitant, achat d'attraction possible dès le début ; concurrents réels (base historique) |
| 1.3 | 08/12/2026 | § 2.1.3 : contrats à honoraires (pas de budget), pénalités de retard par palier ; § 3.1 : temps en lecture / pause (5 s par mois, x2) ; § 5.1 et 5.2.2 : pas de défilement, Atelier en sous-onglets ; § 5.2.1 : capitalisation détaillée |
| 1.4 | 08/12/2026 | § 2.1.1 : livraison décidée par le joueur, mois de finitions (défauts corrigés, quelques points) ; § 3.1 : boutons x1, x2, x3 |
| 1.5 | 08/12/2026 | § 2.1.1 : production à trois axes, courbes de charge, plan par paliers |
| 1.6 | 10/12/2026 | § 2.1.1 : peaufinage après l'objectif d'un axe, série parfaite, qualité en étoiles ; salariés (recrutement, salaires, progression) ; § 4 : sauvegarde automatique et manuelle |
| 1.7 | 12/12/2026 | § 2.1.5 : 60 types d'attractions à rechercher (technologies + brevets), contrats 25 % types maîtrisés / 75 % types existants, durées de conception par type ; recherche par le laboratoire interne ou des centres externes ; ressources humaines (métiers, moral, formation, augmentation) |
| 1.8 | 13/12/2026 | § 2.1.5 : compétences en points (100 points sur un axe = charge 1), débutant à environ 100 points ; Atelier : résumé en barre, équipe au-dessus du plan |
| 1.9 | 13/12/2026 | § 2.1.6 : clientèles cibles des contrats et attentes cachées par clientèle x type, découvertes à 95/100 ; Planification par compétence (décors, automatisation) ; Atelier : Planification puis Conception |
| 1.10 | 15/12/2026 | § 2.1.7 : dimensions maximales (longueur, hauteur) qui progressent avec les technologies ; réglage de la hauteur ; cinq technologies de structure |
| 1.11 | 16/12/2026 | § 2.1.8 : la hauteur limite la vitesse, sauf avec un système de lancement ; § 2.1.9 : glossaire illustré des types d'attractions |
| 1.12 | 17/12/2026 | § 2.1.6 : huit clientèles, dont quatre nouvelles, qui arrivent avec les époques |
| 1.13 | 17/12/2026 | § 2.1.6 : exigences du client de « aucune » à « toutes », décors et automatisation compris ; doubles clientèles cohérentes |

---

## TABLE DES MATIÈRES

1. [Concept Général](#1-concept-général)
   - 1.1 [Vision du Jeu](#11-vision-du-jeu)
   - 1.2 [Piliers de Gameplay](#12-piliers-de-gameplay)
   - 1.3 [Proposition Unique de Vente (USP)](#13-proposition-unique-de-vente-usp)
2. [Mécaniques de Jeu Principales](#2-mécaniques-de-jeu-principales)
   - 2.0 [Évolution de l'entreprise : concepteur ET exploitant](#20-évolution-de-lentreprise--concepteur-et-exploitant)
   - 2.1 [Phase 1 : Concepteur de Montagnes Russes](#21-phase-1--concepteur-de-montagnes-russes)
   - 2.2 [Phase 2 : Gestionnaire de Parcs d'Attractions](#22-phase-2--gestionnaire-de-parcs-dattractions)
3. [Progression & Timeline Historique](#3-progression--timeline-historique)
4. [Systèmes Techniques & Données](#4-systèmes-techniques--données)
5. [Interface Utilisateur & UX](#5-interface-utilisateur--ux)
6. [Monétisation & Business Model](#6-monétisation--business-model)
7. [Roadmap de Développement](#7-roadmap-de-développement)
8. [Références & Inspirations](#8-références--inspirations)
9. [Risques & Challenges](#9-risques--challenges)
10. [Indicateurs de Succès (KPI)](#10-indicateurs-de-succès-kpi)
11. [Annexes](#11-annexes)

---

# 1. CONCEPT GÉNÉRAL

## 1.1 Vision du Jeu

Coaster Inc est un jeu de simulation de gestion où le joueur incarne un créateur de montagnes russes débutant qui va bâtir son empire dans l'industrie des parcs d'attractions. Le jeu combine deux phases de gameplay complémentaires : la conception technique d'attractions et la gestion stratégique de parcs.

Le joueur vivra une progression historique réaliste, débutant dans les années 1950 (avant même la création de Disneyland en 1955) et évoluant à travers les décennies, découvrant les innovations techniques réelles et affrontant les événements historiques qui ont marqué l'industrie.

## 1.2 Piliers de Gameplay

- **CRÉATION** : Concevoir des montagnes russes innovantes en combinant technologies et designs
- **PROGRESSION** : Développer ses compétences et sa réputation pour accéder à des projets plus ambitieux
- **COMPÉTITION** : Rivaliser avec des entreprises historiques réelles (Vekoma, Gerstlauer, etc.) concernant le développement d'attraction et de franchises de parc d'attractions réel (Disneyland, Universal etc..)
- **EXPANSION** : Créer et gérer ses propres parcs d'attractions dans le monde entier
- **STRATÉGIE** : Gérer budget, employés, recherche et marketing pour dominer le marché

## 1.3 Proposition Unique de Vente (USP)

- Double gameplay intégré : conception technique ET gestion de parcs
- Progression historique authentique avec événements réels (crises pétrolières, COVID-19, etc.)
- Système de brevets : possibilité d'être le premier à inventer des technologies (looping, launch coaster...)
- Mécanique basée sur données avec interface épurée et intuitive
- Rejouabilité via scénarios procéduraux alternatifs

---

# 2. MÉCANIQUES DE JEU PRINCIPALES

## 2.0 Évolution de l'entreprise : concepteur ET exploitant

> Ajouté en v1.2 (07/12/2026), décision d'Arnaud. Cette section prime sur les mentions de « déblocage » de la Phase 2.

Les deux phases ne se succèdent pas : ce sont **deux activités cumulables** de la même entreprise. Le joueur ne choisit pas de mode, son entreprise évolue d'elle-même selon ce qu'il fait. Modèle réel : le **groupe Mack**, constructeur (Mack Rides) devenu aussi exploitant (Europa-Park, ouvert en 1975) sans abandonner la construction.

1. **Début de partie : bureau d'études uniquement.** Le joueur conçoit des attractions pour des clients (appels d'offres, contrats). Ses concurrents sont les bureaux d'études et constructeurs.
2. **Production sur fonds propres.** Quand ses économies le permettent, il peut financer lui-même la construction d'une attraction, sans client. Une fois l'attraction construite, deux choix :
   - **la vendre clé en main** à un parc (revenu ponctuel, marge plus forte qu'un contrat, mais risque d'invendu) ;
   - **l'exploiter lui-même** (revenus réguliers de billetterie, charges mensuelles).
3. **Passage automatique en exploitant.** Dès qu'il exploite sa première attraction, le mode exploitant s'ouvre automatiquement (gestion de l'exploitation, puis des parcs). **Il garde son bureau d'études** : les deux activités continuent en parallèle (contrats, recherche, conception d'un côté ; exploitation de l'autre).
4. **Raccourci possible dès le début : acheter une attraction.** Rien n'empêche le joueur de devenir exploitant tout de suite en achetant un modèle déjà proposé à la vente par un autre concepteur (catalogue des concurrents). Mais :
   - le **coût instantané est très élevé** (prix de vente du concurrent, sa marge comprise, plus l'installation) ;
   - les **coûts mensuels réguliers** (personnel, entretien, assurance, terrain, énergie) sont lourds ;
   - il sera donc **difficile à rentabiliser** en début de partie. C'est un choix risqué, pas une voie interdite.
5. **Pas de seuil de déblocage arbitraire** : la seule barrière est financière (et la réputation, qui attire ou non le public).
6. **Concurrence.** Bureau d'études : classement face aux constructeurs (Arrow, Schwarzkopf, Intamin, Vekoma, B&M, Mack Rides, Zamperla…). Dès qu'il est exploitant, il apparaît **aussi** dans le classement des exploitants (Disney, Universal, Six Flags, Cedar Fair, Compagnie des Alpes, Merlin, Chimelong, Europa-Park…). La valeur de l'entreprise additionne les deux activités.

---

## 2.1 Phase 1 : Concepteur de Montagnes Russes

### 2.1.1 Système de Conception

Chaque montagne russe est définie par deux familles de paramètres :

#### PARAMÈTRES CLIENTS (visibles au public)

- Design global de l'attraction (esthétique, thématisation)
- Intensité du plaisir ressenti (thrills, excitement)
- Durée de l'expérience
- Caractère innovant / originalité
- Capacité horaire (nombre de passagers/heure)

#### PARAMÈTRES TECHNIQUES (cachés, influençant les coûts)

- Type de coaster (wooden, steel, inverted, launched, etc.)
- Technologies d'attaches (lap bar, over-shoulder, etc.)
- Système de propulsion (chaîne, LSM, hydraulique...)
- Éléments spéciaux (looping, cobra roll, air time hills, inversions...)
- Vitesse maximale atteinte
- Nombre de trains et de wagons
- Longueur totale du circuit
- Système de freinage

#### PRODUCTION ET LIVRAISON (trois axes, D50)

- Chaque projet a une **difficulté technique** (1 à 5 : vitesse proche du maximum, inversions, options, exigence du client) et une **durée théorique** (mois de travail si l'équipe est bien dimensionnée). Ce sont deux choses distinctes : un petit projet peut être très technique.
- La production avance sur **trois axes indépendants** : **Ingénierie & structure**, **Thématisation & décors**, **Sécurité & automatisation**. Chaque axe a sa **ligne directrice** : le nombre idéal de salariés au fil du projet (l'ingénierie pèse au début, la thématisation au milieu, la sécurité à la fin). Plus le projet est technique, plus la ligne est haute et plus elle bouge en cours de mois (1 point par mois à difficulté 1-2, jusqu'à 4 points par mois à difficulté 5).
- Le joueur affecte ses salariés (+ / -) sur chaque axe. Règles, axe par axe :
  - **aligné** (écart de 0,6 salarié au plus) : vitesse normale, aucun bug ;
  - **au-dessus** (sur-effectif) : vitesse normale (pas d'accélération), quelques bugs de coordination ;
  - **en dessous** (sous-effectif) : vitesse proportionnelle (moitié des salariés = moitié de la vitesse), et des bugs ;
  - **personne** : l'axe est à l'arrêt (ni bug ni progrès, seulement du retard).
- Chaque axe a son graphique façon oscilloscope : abscisse = mois théoriques (un mois passé et jusqu'aux 6 suivants), ordonnée = salariés. La ligne directrice est en pointillés avec sa zone de tolérance ; la **courbe de charge réelle** se trace en temps réel de gauche à droite (sa hauteur = l'effectif ; avec moins de salariés que prévu, elle n'atteint pas la distance d'un mois en un mois). L'aperçu des 6 premiers mois est visible dans l'Atelier avant le lancement.
- Un **plan technique unique** de l'attraction se dessine en place, par calques : 25 % ingénierie et tracés (axe en pointillés), 50 % structure et rails, 75 % décors et thème, 100 % sécurité et automates (gare, freins, capteurs).
- **Qualité finale** = qualité du plan x (0,6 + 0,4 x alignement moyen) + finitions - 4 % par bug restant. Les technologies de sécurité et de freinage réduisent les bugs (jusqu'à 60 %).
- **La livraison est décidée par le joueur** (bouton « Livrer ») quand les trois axes sont terminés. En attendant, c'est la phase de **finitions** : les salariés restés sur le projet corrigent les bugs et peaufinent un peu (gain de qualité décroissant). Attendre a un prix : au-delà de l'échéance, les pénalités de retard du § 2.1.3 s'appliquent.
- Au début, le **fondateur est le seul salarié** (profil moyen : compétence 1 sur chaque axe). Il travaille sur un axe à la fois et passe de l'un à l'autre selon les pointillés ; sur un projet simple, les pics de besoin se suivent (ingénierie, puis décors, puis sécurité). Les recrues (étape 5) auront des compétences différentes selon l'axe ; la charge d'un axe = somme des compétences de ses salariés.
- Un axe sans personne alors que la ligne demande plus que la tolérance est **bloqué** (ni progrès ni bug) ; quand la ligne est basse, il avance seul.
- **Peaufinage (D52)** : dès qu'un axe a atteint son objectif (sa durée théorique), les salariés laissés dessus **corrigent les bugs** et **améliorent encore un tout petit peu** la qualité : jusqu'à +3 % par axe, de plus en plus lentement à l'approche du maximum (rendements décroissants). Le joueur choisit : peaufiner un axe terminé ou renforcer les axes en retard.
- **Série parfaite** : tant que tous les axes en cours sont dans la tolérance, sans bug, une série se prolonge (affichée en mois) ; la meilleure série donne un bonus de qualité (0,5 % par mois, 2 % au plus). Un bug ou un écart la remet à zéro.
- La qualité estimée s'affiche en **étoiles** (sur 5, par demi-étoile) ; « Objectif atteint ! » s'affiche en doré sur l'axe ; chaque bug fait sursauter la carte de l'axe.

#### SALARIÉS ET RECRUTEMENT (D53)

- Le fondateur (profil moyen, sans salaire propre : compris dans les frais de bureau) ne peut pas être licencié.
- Tous les **3 mois**, de nouveaux **candidats** (3, jusqu'à 5 avec la réputation) : spécialistes d'un axe (1,0 à 1,6 sur leur axe, 0,4 à 0,9 ailleurs) ou polyvalents ; la réputation améliore aussi leur niveau.
- **Salaire** mensuel = 900 € x (compétence moyenne)^1,6, corrigé de l'inflation ; **frais d'embauche** = 1 mois de salaire ; **indemnité de licenciement** = 2 mois. Bureau limité à **8 personnes**.
- **Progression** : chaque mois passé sur un axe fait gagner de la compétence sur cet axe (+0,03 par mois au départ, de moins en moins jusqu'au plafond de 2).
- Atelier > **Équipe** : sous-onglets Mes salariés / Recrutement, cartes avec avatar, profil, trois barres de compétence et salaire ; en Production, les avatars des salariés apparaissent sur chaque axe (toucher un avatar le retire).

### 2.1.2 Arbre de Compétences & Recherche

Inspiré de Console Tycoon, le joueur débloque progressivement :

#### TECHNOLOGIES DE BASE

- **Vitesses** : 40 km/h → 60 km/h → 80 km/h → 100 km/h → 120 km/h → 150 km/h+
- **Types de rails** : bois → acier simple → acier tubulaire → hybride
- **Systèmes de freinage** : friction → magnétique → pneumatique

#### ÉLÉMENTS ICONIQUES

- Vertical Loop (1976 - Revolution, Six Flags Magic Mountain)
- Cobra Roll
- Corkscrews
- Air Time Hills (niveau 1, 2, 3)
- Dive Loop
- Zero-G Roll

#### SYSTÈMES DE LANCEMENT

- Chaîne traditionnelle (lift hill)
- Catapulte hydraulique (2000s)
- LSM - Linear Synchronous Motor (2010s)
- Compressed Air Launch

#### COMPÉTENCES DE GESTION

- Capacité à gérer 3/5/10/20/50 employés
- Négociation de contrats (bonus sur appels d'offres)
- Optimisation de production (réduction des coûts -5%/-10%/-15%)
- Marketing & visibilité (+10%/+20%/+30% de reconnaissance)

### 2.1.3 Sources de Revenus

- **Appels d'offres** : Répondre aux demandes de parcs existants. Le bureau d'études ne paie pas la construction (le client la finance, dans la limite d'un plafond) : il touche des **honoraires** à la livraison, +10 % si la qualité atteint 80 %. Ses seules dépenses sont ses frais fixes (salaires, loyer) et la recherche. **Retard** : 1 à 3 mois = 20 % des honoraires retenus (moitié de la réputation promise) ; 4 à 12 mois = 50 % retenus (aucune réputation) ; plus d'un an = contrat résilié, indemnité de 25 % des honoraires (comme un abandon).
- **Ventes sur fonds propres** : Concevoir et vendre des attractions à l'initiative du joueur
- **Fêtes foraines** : Présenter ses créations dans des événements pour générer des revenus directs
- **Licences et royalties** : Si un parc utilise une de vos attractions avec succès

### 2.1.4 Système de Réputation & Récompenses

- Prix annuels décernés aux meilleures nouvelles attractions (Golden Ticket Awards, IAAPA)
- Classement mondial des fabricants (rivalité avec Vekoma, B&M, Intamin, Gerstlauer...)
- Niveau de reconnaissance influençant l'accès aux contrats prestigieux
- Système de brevets : Bonus temporaire pour être le premier à inventer une technologie

### 2.1.5 Types d'attractions, recherche et ressources humaines (v1.7, 12/12/2026)

> Demande d'Arnaud du 10/12/2026 (décisions D55 à D57 du HANDOFF).

**Types d'attractions.** Le bureau d'études peut concevoir **60 types** : 27 montagnes russes, 10 manèges, 8 tours et attractions verticales, 4 attractions aquatiques, 8 parcours scéniques et salles de simulation, 3 transports. Dix types sont maîtrisés dès 1950 (montagnes russes en bois et pour enfants, carrousel, chaises volantes, autos tamponneuses, grande roue, shoot-the-chute, rivière en barque, train fantôme, petit train). Les autres se débloquent dans **Recherche > Attractions** :
- un type devient « recherchable » quand ses **technologies** sont maîtrisées et ses **brevets** découverts, par le joueur **ou par un concurrent** ;
- si un brevet nécessaire appartient à un concurrent, chaque projet de ce type paie une **redevance** (5 % des honoraires par brevet, 25 % au plus) ;
- chaque type a sa durée de conception (en mois, de quelques mois pour un manège à 12-20 mois pour un coaster record) et sa durée de construction sur site. Exemple : montagne russe en bois, **6 à 10 mois de conception**. Les durées sont des estimations tirées de sources publiques (voir `coasters.json`, champ `_comment`).
- **Phase de construction sur site : pas encore développée.** La durée est enregistrée (`buildMonths`) pour plus tard (exploitant, chantier).

**Contrats.** Environ **25 %** des offres portent sur un type déjà maîtrisé ; les **75 %** restants sur un type tiré au hasard parmi ceux qui existent à cette date (ou que le joueur maîtrise déjà) et dont **tous les brevets sont découverts**. Les types les plus modernes n'apparaissent donc que tard. Un contrat d'un type non maîtrisé pousse à le rechercher.

**Recherche par équipes.** Toute recherche (technologie, type d'attraction, brevet) demande un travail en « chercheurs-mois ». Deux façons de la mener, en parallèle :
- le **laboratoire interne** : les chercheurs salariés y travaillent ensemble sur un seul projet ; il ne paie que le matériel (50 % du coût de base) ; durée = travail / puissance des chercheurs ;
- un **centre de recherche externe** (un projet chacun) : quatre centres, ouverts selon l'époque, qui diffèrent par le nombre de chercheurs, la marge (20 % à 110 %) et le risque de retard (3 % à 25 % par mois).

**Compétences en points (v1.8).** Chaque concepteur a des points d'ingénierie, de thématisation et d'automatisation (0 à 150 par axe) ; un débutant en a environ 100 au total, répartis selon sa spécialité ; la réputation attire de meilleurs profils. Sur la courbe d'un axe, un salarié apporte ses points / 100 (100 points = 1, 130 points = 1,3). Le fondateur a 100 points partout. Le salaire suit le total des points.

**Ressources humaines (onglet Équipe).** Deux métiers : concepteurs (trois compétences, ingénierie, thématisation, automatisation) et chercheurs (une compétence, recherche). Spécialité = compétence la plus haute ; **généraliste** quand l'écart avec la deuxième est inférieur à 25 % de la plus haute.
- **Moral** (0 à 100) : tend vers une cible qui dépend du salaire comparé au marché et de l'inactivité ; un salarié mécontent travaille moins bien (productivité 75 % à 110 %) et peut démissionner sous 25.
- **Actions** : augmentation de 10 %, formation (2 mois d'absence, +0,2 de compétence), licenciement avec indemnité.
- Le tableau des salariés se filtre, se trie et se découpe en pages : il reste lisible avec plusieurs dizaines de personnes (60 au plus).
- Dans l'Atelier, un tableau spécialité x occupation (disponibles / occupés) montre toute l'équipe ; on **glisse une pastille** de salarié sur un axe pour l'y affecter.

## 2.2 Phase 2 : Gestionnaire de Parcs d'Attractions


### 2.1.6 Clientèles et attentes cachées (v1.9, 13/12/2026)

**Exigences visibles et attentes cachées.** Chaque contrat affiche ses exigences minimales (type, vitesse, longueur, inversions) et sa **clientèle cible** : une clientèle (100 %) ou deux (principale 80 %, secondaire 20 %) parmi huit (voir « Les huit clientèles »). Le contrat ne dit pas ce que ces clientèles attendent.

**Attentes.** Pour chaque couple clientèle x type d'attraction, il existe des attentes sur cinq paramètres de la Planification : vitesse, taille, inversions (ingénierie), décors (thématisation), automatisation (sécurité & automatisation). Profils de base : les familles aiment les décors et la douceur ; les jeunes, la vitesse et les frissons ; les passionnés, les sensations et les grands parcours ; les novices, un peu de vitesse et une exploitation rassurante. Chaque type d'attraction nuance ces profils (un parcours scénique est attendu plus décoré). Le public n'attend pas plus que ce que permettent les technologies de l'époque.

**Les huit clientèles (v1.12).** Elles arrivent avec les époques ; le joueur est prévenu, et celles à venir sont grisées avec leur année dans Contrats > Clientèles.

| Clientèle | Arrivée | Profil de base | Attractions concernées |
|---|---|---|---|
| Familles, Jeunes, Novices | 1950 | voir ci-dessus | toutes |
| Tout-petits | 1950 | très petit, très décoré, rassurant, sans vitesse | 45 km/h au plus |
| Passionnés | 1970 | sensations, grand parcours | toutes, surtout les rapides |
| Touristes | 1980 | très grand, décors spectaculaires, presque sans inversions | toutes, surtout roues et tours |
| Seniors | 1985 | douceur, beaux décors, automatisation élevée | 65 km/h au plus |
| Chasseurs de records | 1989 | vitesse et taille extrêmes, indifférents aux décors | montagnes russes d'au moins 90 km/h, contrats difficiles ou experts, honoraires x 1,5 |

Le détail chiffré, par clientèle et par type, est dans `docs/CLIENTELES.md`. Un critère indifférent ne compte ni en bien ni en mal dans l'adéquation.

**Doubles clientèles (v1.13).** Un contrat sur trois environ vise deux publics, uniquement s'ils vont ensemble : Familles avec Tout-petits, Jeunes, Novices, Seniors ou Touristes ; Jeunes avec Passionnés ou Touristes ; Passionnés avec Chasseurs de records ; Seniors avec Novices, Tout-petits ou Touristes ; Novices avec Touristes.

**Exigences du client (v1.13).** Le client peut imposer un minimum sur six paramètres : vitesse, longueur (ou taille), hauteur, inversions, décors, automatisation. Leur nombre est tiré au hasard : certains clients laissent carte blanche, d'autres imposent tout. Elles sont tirées **sans tenir compte du public visé** : une exigence peut le contredire, au joueur de trouver le compromis. Une exigence non tenue empêche de lancer la conception ; une exigence hors de portée des technologies empêche d'accepter le contrat. Les honoraires vont de x 0,90 (aucune exigence) à x 1,15 (toutes). Le budget et le délai du client sont calculés sur son projet complet, qu'il l'impose ou non.

**Planification par compétence (paramètres concrets).** La page Planification de l'Atelier a cinq sous-pages : **Ingénierie** (longueur, vitesse, inversions, éléments), **Thématisation** (décors : aucun, simples, thème complet [Thématisation], spectacle [technologie de spectacle]), **Automatisation** (manuelle, assistée, automatique [cantonnement], supervisée [CAO]), Planning et Bilan. Plus un réglage est ambitieux, plus il coûte et plus il faut de compétences cumulées sur l'axe correspondant dans les graphiques de conception.

**Qualité.** Qualité du plan = 30 % qualité technique (plaisir) + 70 % adéquation aux attentes. Pendant la Planification, seule la qualité technique est affichée ; l'adéquation se révèle dans la qualité estimée une fois la conception lancée, et l'inauguration indique l'« accueil de la clientèle ».

**Découverte.** Une livraison d'une qualité de **95/100 ou plus** dévoile les attentes des clientèles de ce contrat **pour ce type d'attraction uniquement**. Elles sont consultables dans **Contrats > Clientèles** (une puce par clientèle, une case par type découvert) et rappelées dans les pages de la Planification.

### 2.1.7 Dimensions et progrès techniques (v1.10, 15/12/2026)

**Principe.** Un même type de montagnes russes n'a pas les mêmes limites en 1950 et en 2020. Chaque type a une longueur et une hauteur maximales **à son invention**, et une **limite absolue** proche des records réels. Chaque technologie de structure maîtrisée, apparue après l'invention du type, rapproche le maximum de cette limite. Les contrats demandent ce que l'époque sait construire : un joueur en retard de recherche ne peut pas accepter les plus ambitieux.

**Exemple : montagnes russes en bois** (toutes les technologies de l'époque) : 25 m en 1950, 40 m en 1970, 50 m en 1990, 62 m en 2005, 65 m en 2025 (record réel : environ 66 m) ; longueur de 1 500 à 2 300 m.

**Technologies.** Nouvelles : traitement du bois amélioré (1964), calcul au vent et fondations profondes (1989), structures en acier à haute résistance (2000), rails en bois préfabriqués (2001), simulation dynamique du tracé (2010). Contribuent aussi : cintrage de l'acier, structures de grande hauteur, CAO, cantonnement automatique, lift à câble.

**Hauteur.** Réglage de la page Ingénierie pour les montagnes russes. Elle augmente le coût, le plaisir (0,1 point par mètre) et la charge d'ingénierie. L'attente « taille » des clientèles est la moyenne de la longueur et de la hauteur. Les grandes roues et les tours, déjà réglées en hauteur, suivent les mêmes progrès.

### 2.1.8 Hauteur, vitesse et systèmes de lancement (v1.11, 16/12/2026)

**Principe.** Sans propulsion, un train ne va pas plus vite que ce que sa hauteur lui donne : v = racine(2 x g x h), soit 79 km/h à 25 m et 130 km/h à 66 m (pertes non comptées). Dans la page Ingénierie, la partie du réglage de vitesse hors d'atteinte est en orange ; baisser la hauteur fait reculer la vitesse.

**Systèmes de lancement.** Ils lèvent cette limite, dans la limite de leur propre vitesse. Chacun a un prix et demande sa technologie :

| Système | Technologie (année) | Vitesse maximale | Prix (€ de 1950) |
|---|---|---|---|
| Catapulte à contrepoids | 1977 (recherche dès 1966) | 95 km/h | 12 000 |
| Lancement électromagnétique (LIM) | 1996 (recherche dès 1984) | 180 km/h | 25 000 |
| Lancement hydraulique | 2002 (recherche dès 1990) | 240 km/h | 45 000 |

Les types lancés par nature (navette à looping, lancé, moto, hydraulique, strata) ont leur système d'office, compris dans leur prix.

### 2.1.9 Glossaire (v1.11, 16/12/2026)

Accessible depuis le menu et depuis la fiche d'une attraction (Recherche > Attractions). Une page par type d'attraction (60) : présentation, dates clés, exemplaires célèbres avec parc, ville et pays, photos par époque. Dans la fiche, la photo suit l'année de la partie : elle représente la décennie en cours, ou la précédente si aucune photo ne convient. La légende indique toujours l'attraction réelle et son année.

### 2.2.1 Création de Parcs

Ouvert automatiquement dès que le joueur exploite sa première attraction (voir § 2.0 : pas de seuil arbitraire, la barrière est financière). Le joueur peut alors :

- Participer à des fêtes foraines avec ses propres attractions
- Ouvrir des parcs permanents à travers le monde
- Choisir des emplacements stratégiques basés sur des données démographiques réelles

### 2.2.2 Gestion Opérationnelle

#### FINANCES

- Prix d'entrée (unique, pass annuel, packages famille)
- Tarification dynamique selon la saison / événements
- Gestion du budget : salaires, maintenance, marketing, investissements
- **Possibilité de racheter ou vendre des parts de son parc ou des parcs concurrents**

#### INFRASTRUCTURE

- Nombre de parkings et capacité
- Hôtels partenaires ou propriétaires
- Restaurants, boutiques, services
- Accessibilité (transports en commun, routes)

#### RESSOURCES HUMAINES

- Embauche et formation des employés
- Opérateurs d'attractions
- Personnel de sécurité, maintenance, restauration
- Équipes de nettoyage et service client

#### MARKETING & COMMUNICATION

- Campagnes publicitaires locales/nationales/internationales
- Événements spéciaux (Halloween, Noël, etc.)
- Partenariats avec marques (ex: attractions Spider-Man, Star Wars)
- Programmes de fidélité

### 2.2.3 Thématisation & Expérience Visiteur

- Zones thématiques (Western, Science-Fiction, Fantastique, Historique...)
- Spectacles et animations
- Mascotte et parades
- Décoration saisonnière
- Attractions achetées aux concurrents si nécessaire

### 2.2.4 Système de Localisation & Concurrence

Basé sur des données démographiques pré-enregistrées :

- Bassins de population dans un rayon configurable (ex: 500 km)
- Concurrence directe (ex: Disneyland Paris rayonne sur toute l'Île-de-France)
- Accessibilité via routes, trains, aéroports
- Restrictions régionales : hauteur max, surface max, taxes, météo, réglementations

### 2.2.5 Événements Aléatoires

- **ACCIDENTS** : Impact sur la sécurité, fermetures temporaires, réparations coûteuses
- **MÉTÉO** : Fermetures lors de conditions extrêmes, impact sur la fréquentation
- **CÉLÉBRITÉS** : Visite médiatique boostant temporairement l'affluence
- **TENDANCES** : Certains types de coasters deviennent populaires puis passent de mode
- **CRISES ÉCONOMIQUES** : Crise pétrolière, COVID-19, récessions affectant les revenus

---

# 3. PROGRESSION & TIMELINE HISTORIQUE

## 3.1 Déroulement Temporel

Le jeu débute en 1950 (5 ans avant Disneyland) et progresse mois par mois. Le joueur contrôle le temps avec **Lecture / Pause** (barre du haut) : en lecture, un mois dure environ 5 secondes, les boutons **x1**, **x2** et **x3** règlent la vitesse. Chaque partie commence en pause ; le temps se met en pause tout seul sur les événements importants (coaster terminé, recherche aboutie, contrat perdu), option désactivable.
Chaque décennie apporte de nouvelles technologies, tendances et événements historiques.

## 3.2 Événements Historiques Clés

| Année | Événement | Impact Gameplay |
|-------|-----------|-----------------|
| 1955 | Ouverture de Disneyland | Nouvelle concurrence majeure, apparition du concept de parc thématique |
| 1976 | Premier looping moderne (Revolution) | Déblocage technologie vertical loop, course aux brevets d'inversions |
| 1973-79 | Crise pétrolière | Baisse de fréquentation des parcs, coûts de transport augmentés |
| 1992 | Ouverture Euro Disney | Concurrence européenne renforcée, nouveau standard de qualité |
| 1997 | Premier LIM coaster (Flight of Fear) | Déblocage technologie electromagnetic launch |
| 2000s | Ère des méga-coasters | Course à la hauteur et vitesse, budgets massifs |
| 2020 | Pandémie COVID-19 | Fermetures prolongées, protocoles sanitaires, chute des revenus |

## 3.3 Possibilité de Réécrire l'Histoire

Le joueur peut tenter de changer le cours de l'histoire :

- Créer un parc thématique AVANT Disneyland (1955)
- Inventer le premier looping AVANT 1976
- Introduire des technologies en avance sur leur temps
- **Avantages** : Brevets donnant un bonus temporaire de revenus/réputation
- **Risques** : Coûts de R&D élevés, marché pas forcément prêt

---

# 4. SYSTÈMES TECHNIQUES & DONNÉES

## 4.0 Sauvegarde (D54)

- Sauvegarde **automatique** tous les 3 mois de jeu, en revenant à l'accueil, en quittant et quand l'application mobile passe en arrière-plan ; sauvegarde **manuelle** (Journal > Mon entreprise > Sauvegarder).
- « Continuer l'histoire » (accueil) reprend la sauvegarde la plus récente, en pause. Une faillite efface la sauvegarde automatique.
- Format : un fichier JSON par emplacement dans le dossier de données de l'application (écriture via un fichier temporaire).

## 4.1 Architecture Technique

Le jeu est conçu comme une base de données avec une interface élégante.
Toutes les mécaniques sont des modifications de données présentées via des interactions UI fluides.

### STRUCTURE

- **DATA** : ScriptableObjects pour toutes les données (coasters, technologies, événements...)
- **LOGIC** : Managers et Systems pour les calculs et règles métier
- **UI** : Controllers pour l'affichage et interactions utilisateur
- **SAVE** : Système de sauvegarde JSON avec support cloud (cross-platform)

## 4.2 Modèle de Données - Montagne Russe

Exemple de structure :

```csharp
CoasterData {
    string Name
    CoasterType Type (Wooden, Steel, Inverted, Launched...)
    int YearInvented
    float BaseProductionCost
    float BaseMaintenanceCost
    int ProductionTimeWeeks
    TechnologyRequirement[] RequiredTechs
    ParametersClient ClientStats
    ParametersTechnical TechnicalStats
}
```

## 4.3 Calculs de Performance

Formules simplifiées mais réalistes :

```
PLAISIR CLIENT = (Vitesse × 0.3) + (Inversions × 0.25) + (Durée × 0.15) + (Innovation × 0.3)

COÛT TOTAL = CoûtBase × MultipliateurTechnologies × (1 + Longueur/1000)

MAINTENANCE ANNUELLE = CoûtProduction × 0.08 × FacteurUsure

CAPACITÉ HORAIRE = (NombreTrains × PassagersParTrain × 3600) / DuréeCycleSecondes
```

## 4.4 Synergies Technologies & Types

Certaines combinaisons sont plus efficaces :

- Wooden Coaster + Air Time Hills = Bonus +15% plaisir
- Inverted Coaster + Cobra Roll = Bonus +20% excitement
- Launched Coaster + LSM = Réduction -10% maintenance
- Steel Coaster + Multiple Inversions = Standard (pas de bonus/malus)

À l'inverse, des combinaisons inappropriées donnent des malus :

- Wooden Coaster + Inversions = Malus -30% sécurité, +50% maintenance

---

# 5. INTERFACE UTILISATEUR & UX

## 5.1 Principes de Design UI

- **ÉPURÉ** : Interfaces minimalistes inspirées de Console Tycoon
- **INTUITIF** : Chaque écran doit être compréhensible sans tutoriel
- **MOBILE-FIRST** : Boutons compacts (environ 60 px, police 24) mais faciles à toucher, gestes tactiles fluides
- **SANS DÉFILEMENT** : chaque écran tient en entier ; s'il y a trop d'informations, on les répartit en sous-onglets plutôt que de faire glisser le doigt
- **INFORMATIONS HIÉRARCHISÉES** : Important en gros, détails accessibles en sous-menus
- **FEEDBACK VISUEL** : Animations et effets pour valider les actions

## 5.2 Écrans Principaux

### 5.2.1 Dashboard Principal

- Résumé financier (trésorerie, revenus mensuels, dépenses)
- Niveau de réputation et classement mondial
- Capitalisation (valeur estimée) détaillée dans Journal > Mon entreprise : trésorerie - prêts + chiffre d'affaires des 12 derniers mois x 1,2 (même multiple que les bureaux d'études concurrents) + notoriété (réputation) + brevets valides
- Notifications (nouveaux contrats, événements, récompenses)
- Accès rapide : Conception, Recherche, Parcs, Employés, Statistiques

### 5.2.2 Atelier de Conception

- Sélection du type de coaster
- Sous-onglets sans défilement : **Tracé** (une ligne compacte par réglage chiffré ; les réglages débloqués par la recherche, comme la hauteur ou les trains, s'y ajoutent), **Éléments** (options de technologies), **Planning** (difficulté technique, durée théorique, aperçu des salariés requis sur les 6 premiers mois), **Bilan** (détail chiffré et alertes)
- Sous-onglet **Production** (à côté de Conception) : à gauche, les trois graphiques des axes avec leurs boutons - / + ; à droite, le plan de l'attraction qui se dessine par paliers, l'état du projet (salariés libres, alignement, bugs, qualité estimée) et le bouton Livrer
- Résumé toujours visible sous chaque page : qualité du plan, délai (et retard prévu), coût de construction (plafonné par le client), risque de défauts
- Ajout de technologies et éléments via drag & drop (plus tard)
- Aperçu en temps réel des stats client et coûts
- Indicateur de compatibilité technologies/type
- Bouton 'Valider conception' ou 'Soumettre à appel d'offre'

### 5.2.3 Arbre de Recherche

- Vue graphique des technologies disponibles/débloquées
- Coût de recherche et temps nécessaire pour chaque tech
- Prérequis clairement indiqués
- Possibilité de recherches multiples en parallèle (si employés suffisants)

### 5.2.4 Gestion de Parc

- Vue carte du monde pour choisir l'emplacement
- Liste des attractions installées avec stats de performance
- Graphiques de fréquentation et revenus
- Gestion des prix, événements, marketing
- Indicateurs de satisfaction visiteurs et incidents

## 5.3 Système de Navigation

- Menu latéral ou tabs en bas d'écran (selon mobile/tablette)
- Breadcrumb pour savoir où on est dans l'arborescence
- Bouton 'Retour' toujours accessible
- Accès direct aux sections critiques depuis le dashboard

---

# 6. MONÉTISATION & BUSINESS MODEL

## 6.1 Modèle Premium

### OPTION 1 : Achat unique (Premium)

- Prix : 4,99€ - 6,99€
- Jeu complet sans publicités ni achats in-app
- Mises à jour de contenu gratuites

### OPTION 2 : Free-to-Play avec IAP éthiques

- Version gratuite avec fonctionnalités limitées (uniquement phase 1)
- Débloquage phase 2 (parcs) : 3,99€
- Scénarios procéduraux additionnels : 1,99€
- Templates de coasters premium : 0,99€
- **JAMAIS de pay-to-win ni de monnaie premium abusive**

## 6.2 Extensions & DLC Potentiels

- Pack de Parcs Historiques Réels (licences Europa Park, Six Flags...)
- Coasters Légendaires (reproductions exactes de coasters mythiques)
- Mode Campagne avec défis chronométrés
- Éditeur de scénarios personnalisés

---

# 7. ROADMAP DE DÉVELOPPEMENT

## 7.1 Phase Alpha (MVP)

**Objectif : Prouver le concept de gameplay**

- Interface de conception de coaster avec 5 types de base
- Arbre de recherche avec 20 technologies
- Système d'appels d'offres (10 contrats génériques)
- Calculs de coûts et plaisir fonctionnels
- Sauvegarde locale basique

## 7.2 Phase Beta

**Objectif : Enrichir le contenu et ajouter la phase 2**

- Ajout de 15+ types de coasters
- Arbre de recherche complet (100+ technologies)
- Timeline historique 1950-2025 avec événements
- Système de réputation et concurrence AI
- Première version gestion de parc (1 parc jouable)
- Événements aléatoires (accidents, météo, célébrités)

## 7.3 Phase Release

**Objectif : Version commerciale complète**

- Gestion multi-parcs (jusqu'à 10 parcs simultanés)
- Système de localisation mondiale avec données démographiques
- Partenariats marques (Marvel, DC, etc.)
- Galerie communautaire (partage de stats)
- Sauvegarde cloud cross-platform
- Tutoriel complet et localisation multilingue
- Polish UI/UX et optimisation mobile

## 7.4 Post-Launch

- Mode scénarios procéduraux (rejouabilité infinie)
- Vue isométrique 2D optionnelle des coasters/parcs
- Version PC avec support clavier/souris
- Classements en ligne et achievements
- Contenu saisonnier (événements limités)

---

# 8. RÉFÉRENCES & INSPIRATIONS

## 8.1 Jeux Similaires

| Jeu | Plateforme | Éléments à S'inspirer |
|-----|------------|------------------------|
| Console Tycoon | Mobile | Interface épurée, système de recherche, progression par données |
| Game Dev Tycoon | PC | Combinaison de paramètres, synergies, timeline historique |
| RollerCoaster Tycoon | PC | Gestion de parc, satisfaction visiteurs, design d'attractions |
| Planet Coaster | PC | Personnalisation poussée, détails techniques réalistes |
| Mad Games Tycoon | PC | Gestion d'entreprise, compétition avec IA, évolution décennies |

## 8.2 Documentation Réelle

- **RCDB (Roller Coaster Database)** - Base de données exhaustive des coasters mondiaux
- **IAAPA (International Association of Amusement Parks)** - Standards de l'industrie
- **Livres** : 'The Roller Coaster Lover's Companion' de Steven J. Urbanowicz
- **Documentaires** historiques sur les parcs (Disney Imagineering, etc.)

---

# 9. RISQUES & CHALLENGES

## 9.1 Risques Techniques

| Risque | Probabilité | Mitigation |
|--------|-------------|------------|
| Performance mobile avec beaucoup de données | Moyenne | Optimisation base de données, pagination, lazy loading |
| Complexité de l'équilibrage gameplay | Haute | Prototypage rapide, tests utilisateurs fréquents, ajustements itératifs |
| Sauvegarde cloud cross-platform | Moyenne | Utiliser services tiers éprouvés (PlayFab, Firebase) |

## 9.2 Risques Design

| Risque | Probabilité | Mitigation |
|--------|-------------|------------|
| Courbe d'apprentissage trop raide | Moyenne | Tutoriel progressif, tooltips contextuels, difficulté graduelle |
| Manque de profondeur à long terme | Basse | Contenu riche (100+ techs), événements aléatoires, scénarios procéduraux |
| Phase 2 (parcs) moins engageante que phase 1 | Moyenne | Intégration forte des deux phases, défis croisés, synergies mécaniques |

## 9.3 Risques Business

| Risque | Probabilité | Mitigation |
|--------|-------------|------------|
| Marché de niche trop étroit | Basse | Positionnement casual-friendly, marketing ciblé fans de tycoons |
| Coûts de licences marques (Marvel, etc.) trop élevés | Haute | Lancer sans licences, ajouter en post-launch si rentable |
| Concurrence avec RCT/Planet Coaster établis | Moyenne | Focus mobile (moins concurrentiel), USP timeline historique unique |

---

# 10. INDICATEURS DE SUCCÈS (KPI)

## 10.1 KPI Développement

- Nombre de fonctionnalités implémentées / planifiées
- Couverture de tests (cible: 70%+ pour logique métier)
- Performance : maintenir 60 FPS sur appareils mid-range
- Temps de chargement < 3 secondes

## 10.2 KPI Engagement Utilisateur

- Durée moyenne de session : cible 15-30 minutes
- Rétention J1 : cible 50%+
- Rétention J7 : cible 30%+
- Rétention J30 : cible 15%+
- Nombre moyen de coasters créés par joueur : cible 10+
- Taux de progression vers phase 2 : cible 40%+

## 10.3 KPI Business

- Taux de conversion F2P → Premium : cible 5-10%
- ARPU (Average Revenue Per User) : cible 2-4€
- Note App Store/Play Store : cible 4.5+/5
- Nombre de téléchargements mois 1 : cible 10,000+
- Coût d'acquisition utilisateur < 1€ (organique + marketing)

---

# 11. ANNEXES

## 11.1 Glossaire des Termes Techniques

| Terme | Définition |
|-------|------------|
| **Air Time** | Moment où les passagers ressentent une sensation d'apesanteur (forces G négatives) |
| **Cobra Roll** | Inversion double en forme de serpent, popularisée par Vekoma |
| **Inverted Coaster** | Montagnes russes où les passagers sont suspendus sous les rails |
| **Launch Coaster** | Utilise un système de propulsion (magnétique, hydraulique) au lieu d'une chaîne |
| **LSM/LIM** | Linear Synchronous/Induction Motor - Systèmes de lancement électromagnétiques |
| **RCDB** | Roller Coaster Database - Base de données mondiale de tous les coasters |
| **Throughput** | Capacité horaire d'une attraction (passagers par heure) |
| **Vertical Loop** | Looping circulaire parfait, élément iconique des coasters modernes |

## 11.2 Liste des Fabricants Historiques Réels

- **Bolliger & Mabillard (B&M)** - Suisse, spécialiste des inverted et mega coasters
- **Intamin** - Suisse/Allemagne, innovateurs technologiques (launch, mega)
- **Vekoma** - Pays-Bas, pionnier des inversions abordables
- **Gerstlauer** - Allemagne, spécialiste des spinning coasters
- **Mack Rides** - Allemagne (Europa Park), polyvalent et familial
- **Arrow Dynamics** - USA, inventeur du modern looping (disparu 2002)
- **RMC (Rocky Mountain Construction)** - USA, spécialiste hybrid wood/steel

## 11.3 Idées Bonus pour Versions Futures

- Mode Bac à Sable : argent illimité, toutes technologies débloquées
- Défis Communautaires : créer un coaster selon contraintes (budget, espace, plaisir min)
- Système de Mods : permettre à la communauté d'ajouter types de coasters custom
- VR Preview : Visualiser ses coasters en réalité virtuelle (vision lointaine)
- Collaborations cross-game : importer des coasters de Planet Coaster/RCT via API

---

# CONCLUSION

Coaster Inc est un projet ambitieux qui combine la profondeur d'un jeu de gestion PC avec l'accessibilité d'une expérience mobile. En fusionnant la création technique de montagnes russes et la gestion stratégique de parcs d'attractions, le jeu offre une proposition unique sur le marché mobile actuel.

La timeline historique authentique et la possibilité de réécrire l'histoire apportent une dimension narrative et éducative rarement vue dans les jeux de gestion. Le système basé sur données permet une grande modularité et facilitera l'ajout de contenu post-launch.

Avec une interface épurée inspirée des meilleurs tycoons mobiles et une progression addictive sur plusieurs décennies de gameplay, Coaster Inc a le potentiel de devenir LA référence des simulateurs de parcs d'attractions sur mobile.

## Prochaines étapes

- Validation du GDD avec l'équipe / stakeholders
- Prototypage rapide du système de conception de coaster (MVP)
- Création de la base de données historique (technologies 1950-2025)
- Design des mockups UI/UX haute-fidélité
- Planification sprint 1 de développement Unity

---

**— FIN DU DOCUMENT —**
