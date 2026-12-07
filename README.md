# Coaster Inc

Jeu mobile de gestion (tycoon) : le joueur dirige une société de conception de montagnes russes, de 1950 à 2030, puis gère ses propres parcs d'attractions.

## Projet
- **Moteur** : Unity 6000.6.8f1 (Unity 6), template 2D URP.
- **Cible** : Android d'abord, iOS et PC plus tard.
- Ce dépôt **est** le projet Unity : ouvrir la racine du dépôt dans Unity Hub.

## Organisation
```
Assets/_Project/Scripts/   Code C# (Core, Systems, Data, UI, Utils…)
Assets/Scenes/             SampleScene.unity : scène de test actuelle
docs/                      HANDOFF.md, GDD (Markdown = source de vérité), CHANGELOG
Pour unity/                Notes d'architecture cible (février 2026)
Packages/, ProjectSettings/  Configuration Unity
CLAUDE.md                  Instructions pour Claude Code
Coaster Inc - Cahier des charges.docx   Vision et spécifications
```

## Documentation
- [`docs/HANDOFF.md`](docs/HANDOFF.md) : historique, décisions, dette technique, feuille de route.
- [`docs/GDD_Coaster_Inc_v1.1.md`](docs/GDD_Coaster_Inc_v1.1.md) : Game Design Document.
- [`CLAUDE.md`](CLAUDE.md) : état actuel et conventions de code.

## Historique du dépôt
Jusqu'au 7 décembre 2026, ce dépôt ne contenait qu'une copie des scripts (`scripts/`) et de la configuration (`config/`), synchronisée par des `.bat`. Depuis, il contient directement le projet Unity complet (hors `Library/`, `Temp/`, etc.).
