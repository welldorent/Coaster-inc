# Clientèles et attentes cachées

> **Attention, ce fichier dévoile les secrets du jeu.** Tableaux générés depuis `Systems/AudienceSystem.cs` (17/12/2026, D61 et D66), qui reste la référence. À régénérer si les profils, la nuance par type (`TYPE_JITTER`) ou l'identifiant d'un type changent.

## Comment lire

Chaque attente va de 0 à 100.

- **Vitesse, taille, inversions** : position entre le minimum et le maximum que le joueur peut construire à ce moment (0 = minimum, 100 = maximum). Pour les montagnes russes, la taille est la moyenne de la longueur et de la hauteur.
- **Décors, automatisation** : niveau sur 3 (0 = aucun ou manuelle, 33 = niveau 1, 67 = niveau 2, 100 = niveau 3), plafonné par ce que permettent les technologies.
- **En mots dans le jeu** : moins de 15 très faible, moins de 35 faible, moins de 60 moyen, moins de 80 élevé, au-delà très élevé.
- Un écart de 10 points au plus ne coûte rien.
- `-` : critère sans effet (pas d'inversion possible, ou clientèle indifférente).
- Contrat à deux clientèles (un sur trois environ) : attentes mélangées à 80 % et 20 %.
- Les exigences du client sont tirées sans regarder ces attentes : elles peuvent les contredire (D67).

## Publics qui peuvent aller ensemble

| Clientèle | Associations possibles |
|---|---|
| Familles | Tout-petits, Jeunes, Novices, Seniors, Touristes |
| Jeunes | Familles, Passionnés, Touristes |
| Passionnés | Jeunes, Chasseurs de records |
| Novices | Familles, Seniors, Touristes |
| Tout-petits | Familles, Seniors |
| Seniors | Familles, Novices, Tout-petits, Touristes |
| Touristes | Familles, Jeunes, Novices, Seniors |
| Chasseurs de records | Passionnés |

## Profils de base

| Clientèle | Arrivée | Vitesse | Taille | Inversions | Décors | Automatisation |
|---|---|---|---|---|---|---|
| **Familles** | 1950 | 35 | 50 | 5 | 80 | 60 |
| **Jeunes** | 1950 | 80 | 60 | 60 | 65 | 40 |
| **Passionnés** | 1970 | 95 | 85 | 85 | 45 | 50 |
| **Novices** | 1950 | 40 | 35 | 10 | 40 | 85 |
| **Tout-petits** | 1950 | 10 | 10 | 0 | 95 | 80 |
| **Seniors** | 1985 | 15 | 50 | 0 | 85 | 90 |
| **Touristes** | 1980 | 45 | 95 | 5 | 85 | 55 |
| **Chasseurs de records** | 1989 | 100 | 100 | 45 | - | 55 |

Chaque type nuance ces valeurs de 18 points au plus ; les attractions scéniques ajoutent 15 points aux décors.

## Attentes exactes par clientèle et type d'attraction

Sont listés les seuls types que cette clientèle peut demander.

### Familles

| Attraction | Famille | Vitesse | Taille | Inversions | Décors | Automatisation |
|---|---|---|---|---|---|---|
| Montagnes russes en bois | Montagnes russes | 20 | 40 | - | 95 | 50 |
| Coaster junior | Montagnes russes | 40 | 50 | - | 90 | 75 |
| Souris folle | Montagnes russes | 30 | 60 | - | 70 | 70 |
| Bobsleigh | Montagnes russes | 30 | 60 | - | 75 | 60 |
| Montagnes russes en acier tubulaire | Montagnes russes | 25 | 55 | 20 | 80 | 55 |
| Train de la mine | Montagnes russes | 45 | 40 | - | 80 | 55 |
| Coaster à loopings | Montagnes russes | 50 | 50 | 0 | 85 | 65 |
| Navette lancée à looping | Montagnes russes | 35 | 65 | 15 | 80 | 50 |
| Coaster suspendu (balancier) | Montagnes russes | 20 | 35 | - | 70 | 50 |
| Boomerang (navette à inversions) | Montagnes russes | 25 | 65 | 15 | 65 | 50 |
| Coaster debout (stand-up) | Montagnes russes | 30 | 45 | 20 | 95 | 75 |
| Hyper coaster (plus de 60 m) | Montagnes russes | 45 | 65 | - | 95 | 45 |
| Coaster inversé | Montagnes russes | 30 | 40 | 20 | 65 | 65 |
| Coaster à propulsion (moteurs linéaires) | Montagnes russes | 55 | 35 | 0 | 70 | 45 |
| Coaster tournoyant | Montagnes russes | 40 | 40 | - | 95 | 45 |
| Dive coaster (chute verticale) | Montagnes russes | 25 | 65 | 0 | 95 | 45 |
| Coaster volant | Montagnes russes | 45 | 50 | 0 | 90 | 65 |
| Giga coaster (plus de 90 m) | Montagnes russes | 35 | 60 | - | 95 | 50 |
| Coaster à lancement hydraulique | Montagnes russes | 40 | 65 | 5 | 70 | 50 |
| Coaster 4e dimension | Montagnes russes | 25 | 55 | 0 | 75 | 50 |
| Strata coaster (plus de 120 m) | Montagnes russes | 35 | 40 | - | 70 | 80 |
| Coaster à lift vertical (chute au-delà de la verticale) | Montagnes russes | 20 | 50 | 10 | 85 | 55 |
| Coaster moto | Montagnes russes | 25 | 50 | - | 70 | 55 |
| Coaster aquatique | Montagnes russes | 20 | 35 | - | 80 | 70 |
| Wing coaster | Montagnes russes | 45 | 55 | 5 | 80 | 50 |
| Coaster hybride (rail acier sur bois) | Montagnes russes | 50 | 45 | 0 | 95 | 70 |
| Coaster monorail (rail unique) | Montagnes russes | 30 | 45 | 0 | 65 | 60 |
| Carrousel | Manèges | 40 | 65 | - | 75 | 65 |
| Chaises volantes | Manèges | 20 | 65 | - | 80 | 75 |
| Autos tamponneuses | Manèges | 30 | 40 | - | 95 | 75 |
| Rotor (cylindre centrifuge) | Manèges | 50 | 60 | - | 90 | 50 |
| Tasses tournantes | Manèges | 35 | 50 | - | 65 | 75 |
| Twist (Scrambler) | Manèges | 45 | 35 | - | 70 | 60 |
| Bateau pirate | Manèges | 40 | 60 | - | 95 | 70 |
| Roue inclinable (Enterprise) | Manèges | 20 | 65 | 0 | 65 | 55 |
| Top Spin (nacelle à retournements) | Manèges | 30 | 65 | 10 | 80 | 75 |
| Pendule géant | Manèges | 50 | 55 | - | 85 | 70 |
| Grande roue | Roues et tours | 45 | 45 | - | 75 | 45 |
| Grande roue géante (plus de 50 m) | Roues et tours | 20 | 55 | - | 90 | 60 |
| Roue d'observation à capsules | Roues et tours | 40 | 40 | - | 95 | 45 |
| Tour de chute libre | Roues et tours | 35 | 45 | - | 95 | 55 |
| Tour à catapulte verticale | Roues et tours | 40 | 60 | - | 95 | 50 |
| Chaises volantes géantes | Roues et tours | 15 | 35 | - | 90 | 75 |
| Tour panoramique rotative | Roues et tours | 35 | 50 | - | 65 | 55 |
| Ascenseur scénarisé (chute en bâtiment) | Roues et tours | 35 | 60 | - | 80 | 60 |
| Shoot-the-chute | Aquatiques | 20 | 45 | - | 95 | 55 |
| Croisière en bateaux | Aquatiques | 30 | 35 | - | 85 | 50 |
| Rivière à bûches | Aquatiques | 35 | 65 | - | 65 | 75 |
| Rivière rapide en bouées | Aquatiques | 35 | 40 | - | 95 | 60 |
| Train fantôme | Scéniques | 25 | 40 | - | 80 | 60 |
| Parcours scénique en bateaux | Scéniques | 35 | 50 | - | 85 | 55 |
| Parcours scénique continu | Scéniques | 45 | 65 | - | 80 | 40 |
| Parcours interactif (tir sur cibles) | Scéniques | 50 | 35 | - | 100 | 60 |
| Simulateur de mouvement | Scéniques | 45 | 60 | - | 100 | 50 |
| Parcours scénique sans rail | Scéniques | 25 | 50 | - | 100 | 55 |
| Parcours à bras robotisés | Scéniques | 40 | 60 | - | 90 | 70 |
| Cinéma volant | Scéniques | 50 | 65 | - | 100 | 50 |
| Petit train du parc | Transport | 20 | 65 | - | 75 | 50 |
| Télésiège panoramique | Transport | 45 | 35 | - | 60 | 70 |
| Monorail | Transport | 45 | 60 | - | 95 | 75 |

### Jeunes

| Attraction | Famille | Vitesse | Taille | Inversions | Décors | Automatisation |
|---|---|---|---|---|---|---|
| Montagnes russes en bois | Montagnes russes | 95 | 50 | - | 50 | 55 |
| Coaster junior | Montagnes russes | 85 | 60 | - | 80 | 45 |
| Souris folle | Montagnes russes | 65 | 45 | - | 70 | 40 |
| Bobsleigh | Montagnes russes | 60 | 65 | - | 55 | 45 |
| Montagnes russes en acier tubulaire | Montagnes russes | 65 | 75 | 50 | 60 | 35 |
| Train de la mine | Montagnes russes | 80 | 65 | - | 50 | 50 |
| Coaster à loopings | Montagnes russes | 90 | 50 | 75 | 80 | 35 |
| Navette lancée à looping | Montagnes russes | 65 | 55 | 50 | 60 | 30 |
| Coaster suspendu (balancier) | Montagnes russes | 80 | 50 | - | 45 | 40 |
| Boomerang (navette à inversions) | Montagnes russes | 70 | 55 | 45 | 50 | 40 |
| Coaster debout (stand-up) | Montagnes russes | 75 | 55 | 65 | 65 | 30 |
| Hyper coaster (plus de 60 m) | Montagnes russes | 90 | 45 | - | 70 | 25 |
| Coaster inversé | Montagnes russes | 95 | 75 | 40 | 55 | 55 |
| Coaster à propulsion (moteurs linéaires) | Montagnes russes | 85 | 65 | 55 | 55 | 25 |
| Coaster tournoyant | Montagnes russes | 65 | 60 | - | 65 | 60 |
| Dive coaster (chute verticale) | Montagnes russes | 70 | 60 | 65 | 50 | 55 |
| Coaster volant | Montagnes russes | 70 | 75 | 40 | 55 | 35 |
| Giga coaster (plus de 90 m) | Montagnes russes | 95 | 65 | - | 85 | 50 |
| Coaster à lancement hydraulique | Montagnes russes | 65 | 55 | 45 | 65 | 55 |
| Coaster 4e dimension | Montagnes russes | 100 | 60 | 60 | 55 | 40 |
| Strata coaster (plus de 120 m) | Montagnes russes | 80 | 50 | - | 75 | 25 |
| Coaster à lift vertical (chute au-delà de la verticale) | Montagnes russes | 90 | 55 | 70 | 55 | 55 |
| Coaster moto | Montagnes russes | 70 | 45 | - | 55 | 50 |
| Coaster aquatique | Montagnes russes | 60 | 70 | - | 70 | 50 |
| Wing coaster | Montagnes russes | 85 | 70 | 45 | 65 | 50 |
| Coaster hybride (rail acier sur bois) | Montagnes russes | 65 | 45 | 45 | 50 | 30 |
| Coaster monorail (rail unique) | Montagnes russes | 60 | 65 | 45 | 65 | 45 |
| Carrousel | Manèges | 85 | 50 | - | 45 | 25 |
| Chaises volantes | Manèges | 90 | 50 | - | 80 | 45 |
| Autos tamponneuses | Manèges | 90 | 80 | - | 65 | 50 |
| Rotor (cylindre centrifuge) | Manèges | 95 | 75 | - | 65 | 30 |
| Tasses tournantes | Manèges | 65 | 75 | - | 80 | 45 |
| Twist (Scrambler) | Manèges | 85 | 65 | - | 55 | 45 |
| Bateau pirate | Manèges | 70 | 80 | - | 60 | 55 |
| Roue inclinable (Enterprise) | Manèges | 90 | 50 | 50 | 70 | 25 |
| Top Spin (nacelle à retournements) | Manèges | 80 | 55 | 50 | 55 | 50 |
| Pendule géant | Manèges | 65 | 70 | - | 50 | 25 |
| Grande roue | Roues et tours | 70 | 70 | - | 55 | 25 |
| Grande roue géante (plus de 50 m) | Roues et tours | 90 | 75 | - | 55 | 45 |
| Roue d'observation à capsules | Roues et tours | 95 | 50 | - | 65 | 35 |
| Tour de chute libre | Roues et tours | 90 | 45 | - | 60 | 45 |
| Tour à catapulte verticale | Roues et tours | 95 | 60 | - | 65 | 40 |
| Chaises volantes géantes | Roues et tours | 90 | 70 | - | 55 | 45 |
| Tour panoramique rotative | Roues et tours | 65 | 80 | - | 60 | 25 |
| Ascenseur scénarisé (chute en bâtiment) | Roues et tours | 65 | 60 | - | 70 | 25 |
| Shoot-the-chute | Aquatiques | 75 | 55 | - | 60 | 20 |
| Croisière en bateaux | Aquatiques | 70 | 45 | - | 65 | 40 |
| Rivière à bûches | Aquatiques | 65 | 55 | - | 50 | 50 |
| Rivière rapide en bouées | Aquatiques | 95 | 75 | - | 50 | 40 |
| Train fantôme | Scéniques | 90 | 60 | - | 80 | 45 |
| Parcours scénique en bateaux | Scéniques | 70 | 50 | - | 90 | 50 |
| Parcours scénique continu | Scéniques | 85 | 65 | - | 75 | 25 |
| Parcours interactif (tir sur cibles) | Scéniques | 90 | 45 | - | 80 | 50 |
| Simulateur de mouvement | Scéniques | 85 | 65 | - | 90 | 40 |
| Parcours scénique sans rail | Scéniques | 70 | 45 | - | 95 | 50 |
| Parcours à bras robotisés | Scéniques | 90 | 70 | - | 65 | 35 |
| Cinéma volant | Scéniques | 75 | 45 | - | 65 | 35 |
| Petit train du parc | Transport | 75 | 65 | - | 80 | 40 |
| Télésiège panoramique | Transport | 95 | 70 | - | 50 | 25 |
| Monorail | Transport | 80 | 55 | - | 60 | 45 |

### Passionnés

| Attraction | Famille | Vitesse | Taille | Inversions | Décors | Automatisation |
|---|---|---|---|---|---|---|
| Montagnes russes en bois | Montagnes russes | 80 | 75 | - | 50 | 60 |
| Coaster junior | Montagnes russes | 80 | 75 | - | 30 | 55 |
| Souris folle | Montagnes russes | 100 | 95 | - | 40 | 35 |
| Bobsleigh | Montagnes russes | 100 | 85 | - | 55 | 40 |
| Montagnes russes en acier tubulaire | Montagnes russes | 75 | 70 | 90 | 30 | 45 |
| Train de la mine | Montagnes russes | 85 | 100 | - | 50 | 50 |
| Coaster à loopings | Montagnes russes | 95 | 100 | 75 | 35 | 45 |
| Navette lancée à looping | Montagnes russes | 100 | 95 | 95 | 30 | 35 |
| Coaster suspendu (balancier) | Montagnes russes | 100 | 95 | - | 30 | 60 |
| Boomerang (navette à inversions) | Montagnes russes | 85 | 75 | 85 | 40 | 55 |
| Coaster debout (stand-up) | Montagnes russes | 95 | 100 | 80 | 35 | 35 |
| Hyper coaster (plus de 60 m) | Montagnes russes | 100 | 75 | - | 45 | 35 |
| Coaster inversé | Montagnes russes | 100 | 95 | 90 | 35 | 40 |
| Coaster à propulsion (moteurs linéaires) | Montagnes russes | 100 | 85 | 85 | 30 | 50 |
| Coaster tournoyant | Montagnes russes | 85 | 90 | - | 55 | 55 |
| Dive coaster (chute verticale) | Montagnes russes | 85 | 95 | 80 | 45 | 50 |
| Coaster volant | Montagnes russes | 100 | 80 | 75 | 40 | 40 |
| Giga coaster (plus de 90 m) | Montagnes russes | 100 | 100 | - | 40 | 45 |
| Coaster à lancement hydraulique | Montagnes russes | 85 | 85 | 95 | 50 | 55 |
| Coaster 4e dimension | Montagnes russes | 100 | 95 | 75 | 45 | 55 |
| Strata coaster (plus de 120 m) | Montagnes russes | 95 | 75 | - | 60 | 50 |
| Coaster à lift vertical (chute au-delà de la verticale) | Montagnes russes | 100 | 80 | 85 | 40 | 35 |
| Coaster moto | Montagnes russes | 90 | 75 | - | 60 | 65 |
| Coaster aquatique | Montagnes russes | 100 | 80 | - | 35 | 65 |
| Wing coaster | Montagnes russes | 100 | 70 | 95 | 60 | 50 |
| Coaster hybride (rail acier sur bois) | Montagnes russes | 100 | 75 | 75 | 45 | 45 |
| Coaster monorail (rail unique) | Montagnes russes | 100 | 100 | 95 | 60 | 60 |
| Carrousel | Manèges | 80 | 85 | - | 40 | 35 |
| Chaises volantes | Manèges | 95 | 90 | - | 40 | 45 |
| Autos tamponneuses | Manèges | 85 | 95 | - | 30 | 55 |
| Rotor (cylindre centrifuge) | Manèges | 100 | 70 | - | 40 | 35 |
| Tasses tournantes | Manèges | 85 | 90 | - | 50 | 50 |
| Twist (Scrambler) | Manèges | 100 | 90 | - | 60 | 35 |
| Bateau pirate | Manèges | 100 | 75 | - | 60 | 65 |
| Roue inclinable (Enterprise) | Manèges | 95 | 85 | 75 | 30 | 60 |
| Top Spin (nacelle à retournements) | Manèges | 100 | 95 | 90 | 30 | 65 |
| Pendule géant | Manèges | 85 | 90 | - | 45 | 35 |
| Grande roue | Roues et tours | 100 | 75 | - | 30 | 65 |
| Grande roue géante (plus de 50 m) | Roues et tours | 90 | 70 | - | 55 | 60 |
| Roue d'observation à capsules | Roues et tours | 100 | 75 | - | 55 | 65 |
| Tour de chute libre | Roues et tours | 100 | 95 | - | 60 | 65 |
| Tour à catapulte verticale | Roues et tours | 90 | 85 | - | 30 | 55 |
| Chaises volantes géantes | Roues et tours | 100 | 85 | - | 55 | 65 |
| Tour panoramique rotative | Roues et tours | 90 | 80 | - | 55 | 40 |
| Ascenseur scénarisé (chute en bâtiment) | Roues et tours | 80 | 70 | - | 50 | 45 |
| Shoot-the-chute | Aquatiques | 100 | 95 | - | 55 | 60 |
| Croisière en bateaux | Aquatiques | 85 | 95 | - | 45 | 60 |
| Rivière à bûches | Aquatiques | 90 | 80 | - | 40 | 40 |
| Rivière rapide en bouées | Aquatiques | 90 | 85 | - | 35 | 55 |
| Train fantôme | Scéniques | 90 | 90 | - | 80 | 60 |
| Parcours scénique en bateaux | Scéniques | 80 | 95 | - | 75 | 55 |
| Parcours scénique continu | Scéniques | 100 | 85 | - | 70 | 55 |
| Parcours interactif (tir sur cibles) | Scéniques | 100 | 80 | - | 50 | 40 |
| Simulateur de mouvement | Scéniques | 80 | 90 | - | 75 | 50 |
| Parcours scénique sans rail | Scéniques | 85 | 85 | - | 75 | 50 |
| Parcours à bras robotisés | Scéniques | 100 | 75 | - | 45 | 35 |
| Cinéma volant | Scéniques | 80 | 100 | - | 50 | 50 |
| Petit train du parc | Transport | 100 | 80 | - | 50 | 55 |
| Télésiège panoramique | Transport | 95 | 100 | - | 40 | 65 |
| Monorail | Transport | 85 | 80 | - | 60 | 50 |

### Novices

| Attraction | Famille | Vitesse | Taille | Inversions | Décors | Automatisation |
|---|---|---|---|---|---|---|
| Montagnes russes en bois | Montagnes russes | 50 | 25 | - | 35 | 80 |
| Coaster junior | Montagnes russes | 30 | 50 | - | 45 | 100 |
| Souris folle | Montagnes russes | 50 | 35 | - | 55 | 80 |
| Bobsleigh | Montagnes russes | 50 | 50 | - | 35 | 80 |
| Montagnes russes en acier tubulaire | Montagnes russes | 40 | 15 | 25 | 45 | 100 |
| Train de la mine | Montagnes russes | 25 | 25 | - | 25 | 75 |
| Coaster à loopings | Montagnes russes | 30 | 50 | 5 | 50 | 95 |
| Navette lancée à looping | Montagnes russes | 30 | 20 | 5 | 55 | 70 |
| Coaster suspendu (balancier) | Montagnes russes | 55 | 45 | - | 35 | 80 |
| Boomerang (navette à inversions) | Montagnes russes | 25 | 40 | 0 | 35 | 80 |
| Coaster debout (stand-up) | Montagnes russes | 50 | 25 | 10 | 25 | 85 |
| Hyper coaster (plus de 60 m) | Montagnes russes | 55 | 50 | - | 35 | 75 |
| Coaster inversé | Montagnes russes | 45 | 30 | 0 | 25 | 80 |
| Coaster à propulsion (moteurs linéaires) | Montagnes russes | 25 | 25 | 0 | 30 | 90 |
| Coaster tournoyant | Montagnes russes | 40 | 20 | - | 40 | 85 |
| Dive coaster (chute verticale) | Montagnes russes | 30 | 40 | 10 | 30 | 75 |
| Coaster volant | Montagnes russes | 35 | 40 | 15 | 40 | 90 |
| Giga coaster (plus de 90 m) | Montagnes russes | 40 | 35 | - | 35 | 80 |
| Coaster à lancement hydraulique | Montagnes russes | 60 | 20 | 0 | 35 | 70 |
| Coaster 4e dimension | Montagnes russes | 55 | 50 | 25 | 45 | 80 |
| Strata coaster (plus de 120 m) | Montagnes russes | 35 | 25 | - | 25 | 85 |
| Coaster à lift vertical (chute au-delà de la verticale) | Montagnes russes | 25 | 30 | 5 | 50 | 95 |
| Coaster moto | Montagnes russes | 35 | 45 | - | 55 | 75 |
| Coaster aquatique | Montagnes russes | 30 | 55 | - | 50 | 70 |
| Wing coaster | Montagnes russes | 55 | 30 | 25 | 55 | 75 |
| Coaster hybride (rail acier sur bois) | Montagnes russes | 40 | 35 | 10 | 45 | 95 |
| Coaster monorail (rail unique) | Montagnes russes | 30 | 20 | 10 | 35 | 100 |
| Carrousel | Manèges | 30 | 40 | - | 55 | 85 |
| Chaises volantes | Manèges | 30 | 30 | - | 50 | 75 |
| Autos tamponneuses | Manèges | 40 | 35 | - | 45 | 85 |
| Rotor (cylindre centrifuge) | Manèges | 50 | 50 | - | 40 | 75 |
| Tasses tournantes | Manèges | 25 | 35 | - | 30 | 70 |
| Twist (Scrambler) | Manèges | 55 | 30 | - | 25 | 80 |
| Bateau pirate | Manèges | 40 | 35 | - | 35 | 70 |
| Roue inclinable (Enterprise) | Manèges | 30 | 30 | 20 | 25 | 95 |
| Top Spin (nacelle à retournements) | Manèges | 55 | 50 | 0 | 35 | 75 |
| Pendule géant | Manèges | 35 | 40 | - | 40 | 90 |
| Grande roue | Roues et tours | 35 | 35 | - | 55 | 100 |
| Grande roue géante (plus de 50 m) | Roues et tours | 55 | 30 | - | 30 | 100 |
| Roue d'observation à capsules | Roues et tours | 45 | 35 | - | 40 | 100 |
| Tour de chute libre | Roues et tours | 30 | 20 | - | 45 | 75 |
| Tour à catapulte verticale | Roues et tours | 25 | 45 | - | 45 | 80 |
| Chaises volantes géantes | Roues et tours | 30 | 25 | - | 35 | 75 |
| Tour panoramique rotative | Roues et tours | 35 | 40 | - | 40 | 75 |
| Ascenseur scénarisé (chute en bâtiment) | Roues et tours | 30 | 35 | - | 50 | 90 |
| Shoot-the-chute | Aquatiques | 50 | 50 | - | 50 | 75 |
| Croisière en bateaux | Aquatiques | 25 | 50 | - | 55 | 80 |
| Rivière à bûches | Aquatiques | 35 | 40 | - | 30 | 65 |
| Rivière rapide en bouées | Aquatiques | 50 | 20 | - | 35 | 90 |
| Train fantôme | Scéniques | 55 | 50 | - | 55 | 95 |
| Parcours scénique en bateaux | Scéniques | 45 | 50 | - | 40 | 85 |
| Parcours scénique continu | Scéniques | 55 | 25 | - | 70 | 100 |
| Parcours interactif (tir sur cibles) | Scéniques | 25 | 30 | - | 50 | 100 |
| Simulateur de mouvement | Scéniques | 30 | 45 | - | 35 | 75 |
| Parcours scénique sans rail | Scéniques | 35 | 45 | - | 50 | 75 |
| Parcours à bras robotisés | Scéniques | 50 | 20 | - | 40 | 90 |
| Cinéma volant | Scéniques | 45 | 45 | - | 65 | 95 |
| Petit train du parc | Transport | 45 | 40 | - | 25 | 80 |
| Télésiège panoramique | Transport | 60 | 30 | - | 50 | 90 |
| Monorail | Transport | 25 | 45 | - | 35 | 70 |

### Tout-petits

| Attraction | Famille | Vitesse | Taille | Inversions | Décors | Automatisation |
|---|---|---|---|---|---|---|
| Coaster junior | Montagnes russes | 10 | 25 | - | 90 | 75 |
| Carrousel | Manèges | 10 | 0 | - | 90 | 85 |
| Autos tamponneuses | Manèges | 25 | 0 | - | 85 | 75 |
| Rotor (cylindre centrifuge) | Manèges | 25 | 20 | - | 100 | 70 |
| Tasses tournantes | Manèges | 15 | 25 | - | 100 | 80 |
| Twist (Scrambler) | Manèges | 10 | 5 | - | 95 | 90 |
| Grande roue | Roues et tours | 30 | 25 | - | 100 | 90 |
| Grande roue géante (plus de 50 m) | Roues et tours | 10 | 15 | - | 100 | 60 |
| Roue d'observation à capsules | Roues et tours | 25 | 30 | - | 100 | 80 |
| Tour panoramique rotative | Roues et tours | 0 | 20 | - | 100 | 65 |
| Croisière en bateaux | Aquatiques | 5 | 5 | - | 85 | 75 |
| Rivière rapide en bouées | Aquatiques | 0 | 15 | - | 95 | 90 |
| Train fantôme | Scéniques | 10 | 0 | - | 100 | 95 |
| Parcours scénique en bateaux | Scéniques | 25 | 0 | - | 100 | 75 |
| Parcours scénique continu | Scéniques | 10 | 10 | - | 100 | 70 |
| Parcours interactif (tir sur cibles) | Scéniques | 0 | 0 | - | 100 | 85 |
| Simulateur de mouvement | Scéniques | 10 | 25 | - | 95 | 60 |
| Parcours scénique sans rail | Scéniques | 0 | 20 | - | 100 | 95 |
| Parcours à bras robotisés | Scéniques | 15 | 10 | - | 100 | 80 |
| Cinéma volant | Scéniques | 15 | 5 | - | 100 | 90 |
| Petit train du parc | Transport | 0 | 5 | - | 80 | 70 |
| Télésiège panoramique | Transport | 0 | 0 | - | 100 | 95 |

### Seniors

| Attraction | Famille | Vitesse | Taille | Inversions | Décors | Automatisation |
|---|---|---|---|---|---|---|
| Coaster junior | Montagnes russes | 25 | 35 | - | 75 | 80 |
| Souris folle | Montagnes russes | 0 | 60 | - | 70 | 90 |
| Train de la mine | Montagnes russes | 30 | 45 | - | 90 | 95 |
| Coaster tournoyant | Montagnes russes | 20 | 55 | - | 100 | 80 |
| Carrousel | Manèges | 20 | 55 | - | 75 | 90 |
| Chaises volantes | Manèges | 25 | 65 | - | 75 | 95 |
| Autos tamponneuses | Manèges | 10 | 35 | - | 95 | 80 |
| Rotor (cylindre centrifuge) | Manèges | 15 | 35 | - | 75 | 80 |
| Tasses tournantes | Manèges | 20 | 50 | - | 95 | 95 |
| Twist (Scrambler) | Manèges | 0 | 65 | - | 95 | 100 |
| Bateau pirate | Manèges | 20 | 65 | - | 75 | 85 |
| Top Spin (nacelle à retournements) | Manèges | 5 | 50 | 10 | 80 | 100 |
| Grande roue | Roues et tours | 15 | 45 | - | 85 | 100 |
| Grande roue géante (plus de 50 m) | Roues et tours | 0 | 60 | - | 70 | 75 |
| Roue d'observation à capsules | Roues et tours | 15 | 45 | - | 75 | 100 |
| Tour panoramique rotative | Roues et tours | 10 | 55 | - | 80 | 80 |
| Ascenseur scénarisé (chute en bâtiment) | Roues et tours | 10 | 45 | - | 85 | 80 |
| Shoot-the-chute | Aquatiques | 10 | 35 | - | 100 | 100 |
| Croisière en bateaux | Aquatiques | 15 | 35 | - | 75 | 90 |
| Rivière à bûches | Aquatiques | 10 | 40 | - | 100 | 100 |
| Rivière rapide en bouées | Aquatiques | 20 | 45 | - | 90 | 100 |
| Train fantôme | Scéniques | 0 | 45 | - | 95 | 75 |
| Parcours scénique en bateaux | Scéniques | 10 | 30 | - | 100 | 75 |
| Parcours scénique continu | Scéniques | 0 | 60 | - | 100 | 90 |
| Parcours interactif (tir sur cibles) | Scéniques | 30 | 65 | - | 100 | 100 |
| Simulateur de mouvement | Scéniques | 25 | 55 | - | 100 | 95 |
| Parcours scénique sans rail | Scéniques | 0 | 40 | - | 85 | 95 |
| Parcours à bras robotisés | Scéniques | 20 | 65 | - | 95 | 80 |
| Cinéma volant | Scéniques | 0 | 50 | - | 85 | 90 |
| Petit train du parc | Transport | 10 | 35 | - | 85 | 90 |
| Télésiège panoramique | Transport | 10 | 55 | - | 90 | 75 |
| Monorail | Transport | 25 | 50 | - | 95 | 100 |

### Touristes

| Attraction | Famille | Vitesse | Taille | Inversions | Décors | Automatisation |
|---|---|---|---|---|---|---|
| Montagnes russes en bois | Montagnes russes | 35 | 80 | - | 85 | 50 |
| Coaster junior | Montagnes russes | 45 | 80 | - | 85 | 50 |
| Souris folle | Montagnes russes | 60 | 80 | - | 85 | 45 |
| Bobsleigh | Montagnes russes | 35 | 100 | - | 75 | 45 |
| Montagnes russes en acier tubulaire | Montagnes russes | 50 | 80 | 15 | 95 | 50 |
| Train de la mine | Montagnes russes | 35 | 80 | - | 70 | 70 |
| Coaster à loopings | Montagnes russes | 50 | 85 | 5 | 100 | 75 |
| Navette lancée à looping | Montagnes russes | 60 | 90 | 20 | 85 | 70 |
| Coaster suspendu (balancier) | Montagnes russes | 50 | 95 | - | 90 | 55 |
| Boomerang (navette à inversions) | Montagnes russes | 60 | 90 | 15 | 90 | 55 |
| Coaster debout (stand-up) | Montagnes russes | 40 | 80 | 15 | 80 | 45 |
| Hyper coaster (plus de 60 m) | Montagnes russes | 40 | 85 | - | 70 | 45 |
| Coaster inversé | Montagnes russes | 45 | 100 | 0 | 75 | 50 |
| Coaster à propulsion (moteurs linéaires) | Montagnes russes | 55 | 90 | 0 | 70 | 50 |
| Coaster tournoyant | Montagnes russes | 25 | 80 | - | 80 | 70 |
| Dive coaster (chute verticale) | Montagnes russes | 40 | 90 | 20 | 90 | 45 |
| Coaster volant | Montagnes russes | 45 | 100 | 10 | 95 | 70 |
| Giga coaster (plus de 90 m) | Montagnes russes | 50 | 85 | - | 90 | 50 |
| Coaster à lancement hydraulique | Montagnes russes | 30 | 95 | 20 | 90 | 50 |
| Coaster 4e dimension | Montagnes russes | 30 | 90 | 10 | 70 | 70 |
| Strata coaster (plus de 120 m) | Montagnes russes | 60 | 80 | - | 80 | 60 |
| Coaster à lift vertical (chute au-delà de la verticale) | Montagnes russes | 50 | 100 | 0 | 90 | 55 |
| Coaster moto | Montagnes russes | 45 | 80 | - | 90 | 35 |
| Coaster aquatique | Montagnes russes | 35 | 100 | - | 85 | 65 |
| Wing coaster | Montagnes russes | 60 | 80 | 5 | 75 | 50 |
| Coaster hybride (rail acier sur bois) | Montagnes russes | 45 | 80 | 10 | 90 | 65 |
| Coaster monorail (rail unique) | Montagnes russes | 25 | 100 | 10 | 95 | 50 |
| Carrousel | Manèges | 50 | 95 | - | 70 | 40 |
| Chaises volantes | Manèges | 50 | 85 | - | 95 | 50 |
| Autos tamponneuses | Manèges | 55 | 100 | - | 80 | 40 |
| Rotor (cylindre centrifuge) | Manèges | 45 | 85 | - | 100 | 45 |
| Tasses tournantes | Manèges | 60 | 100 | - | 75 | 40 |
| Twist (Scrambler) | Manèges | 30 | 95 | - | 95 | 45 |
| Bateau pirate | Manèges | 35 | 85 | - | 90 | 55 |
| Roue inclinable (Enterprise) | Manèges | 50 | 80 | 15 | 85 | 65 |
| Top Spin (nacelle à retournements) | Manèges | 65 | 100 | 0 | 100 | 65 |
| Pendule géant | Manèges | 60 | 100 | - | 80 | 55 |
| Grande roue | Roues et tours | 30 | 100 | - | 80 | 65 |
| Grande roue géante (plus de 50 m) | Roues et tours | 55 | 80 | - | 85 | 45 |
| Roue d'observation à capsules | Roues et tours | 60 | 75 | - | 75 | 55 |
| Tour de chute libre | Roues et tours | 60 | 85 | - | 85 | 75 |
| Tour à catapulte verticale | Roues et tours | 30 | 95 | - | 90 | 65 |
| Chaises volantes géantes | Roues et tours | 45 | 90 | - | 70 | 50 |
| Tour panoramique rotative | Roues et tours | 30 | 100 | - | 70 | 45 |
| Ascenseur scénarisé (chute en bâtiment) | Roues et tours | 30 | 85 | - | 70 | 65 |
| Shoot-the-chute | Aquatiques | 40 | 100 | - | 90 | 40 |
| Croisière en bateaux | Aquatiques | 60 | 100 | - | 75 | 55 |
| Rivière à bûches | Aquatiques | 30 | 90 | - | 85 | 45 |
| Rivière rapide en bouées | Aquatiques | 30 | 100 | - | 95 | 65 |
| Train fantôme | Scéniques | 55 | 100 | - | 100 | 45 |
| Parcours scénique en bateaux | Scéniques | 40 | 100 | - | 90 | 40 |
| Parcours scénique continu | Scéniques | 30 | 95 | - | 100 | 60 |
| Parcours interactif (tir sur cibles) | Scéniques | 55 | 100 | - | 95 | 45 |
| Simulateur de mouvement | Scéniques | 50 | 95 | - | 100 | 70 |
| Parcours scénique sans rail | Scéniques | 45 | 80 | - | 85 | 40 |
| Parcours à bras robotisés | Scéniques | 60 | 90 | - | 100 | 55 |
| Cinéma volant | Scéniques | 35 | 100 | - | 100 | 35 |
| Petit train du parc | Transport | 45 | 100 | - | 70 | 65 |
| Télésiège panoramique | Transport | 35 | 100 | - | 85 | 55 |
| Monorail | Transport | 45 | 100 | - | 85 | 65 |

### Chasseurs de records

| Attraction | Famille | Vitesse | Taille | Inversions | Décors | Automatisation |
|---|---|---|---|---|---|---|
| Coaster à loopings | Montagnes russes | 80 | 100 | 60 | - | 75 |
| Navette lancée à looping | Montagnes russes | 85 | 100 | 45 | - | 55 |
| Coaster debout (stand-up) | Montagnes russes | 100 | 85 | 30 | - | 50 |
| Hyper coaster (plus de 60 m) | Montagnes russes | 90 | 100 | - | - | 40 |
| Coaster inversé | Montagnes russes | 100 | 95 | 55 | - | 45 |
| Coaster à propulsion (moteurs linéaires) | Montagnes russes | 100 | 95 | 45 | - | 65 |
| Dive coaster (chute verticale) | Montagnes russes | 95 | 85 | 35 | - | 60 |
| Coaster volant | Montagnes russes | 85 | 100 | 35 | - | 60 |
| Giga coaster (plus de 90 m) | Montagnes russes | 100 | 100 | - | - | 65 |
| Coaster à lancement hydraulique | Montagnes russes | 90 | 100 | 50 | - | 40 |
| Coaster 4e dimension | Montagnes russes | 100 | 100 | 30 | - | 40 |
| Strata coaster (plus de 120 m) | Montagnes russes | 95 | 100 | - | - | 45 |
| Coaster à lift vertical (chute au-delà de la verticale) | Montagnes russes | 100 | 90 | 55 | - | 45 |
| Coaster moto | Montagnes russes | 100 | 100 | - | - | 40 |
| Wing coaster | Montagnes russes | 85 | 100 | 55 | - | 60 |
| Coaster hybride (rail acier sur bois) | Montagnes russes | 100 | 100 | 35 | - | 50 |
