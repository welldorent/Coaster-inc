# 🎢 Coaster Inc

**Jeu mobile de simulation de gestion - Création de montagnes russes & parcs d'attractions**

[![Unity Version](https://img.shields.io/badge/Unity-2021.3%2B-blue)](https://unity.com/)
[![Platform](https://img.shields.io/badge/Platform-Mobile%20%7C%20PC-green)](https://github.com)
[![License](https://img.shields.io/badge/License-Private-red)](https://github.com)

---

## 📖 Description

Coaster Inc est un jeu de gestion ambitieux où le joueur incarne un créateur de montagnes russes qui bâtit son empire dans l'industrie des parcs d'attractions.

### Caractéristiques Principales

- 🎢 **Double Gameplay** : Conception technique d'attractions + Gestion stratégique de parcs
- 📅 **Timeline Historique** : Progression de 1950 à 2030 avec événements réels
- 💡 **Système de Brevets** : Soyez le premier à inventer des technologies révolutionnaires
- 🌍 **Expansion Mondiale** : Gérez des parcs à travers le monde
- 🏆 **Compétition** : Rivaliser avec des entreprises historiques réelles (Vekoma, B&M, Disney...)

---

## 📁 Structure du Projet

```
coaster-inc/
├── docs/                           # Documentation du projet
│   ├── GDD_Coaster_Inc.md         # Game Design Document complet
│   ├── CHANGELOG.md               # Historique des versions
│   └── README_GDD_Workflow.md     # Guide de versioning
│
├── unity/                          # Projet Unity
│   ├── Assets/
│   │   └── _Project/
│   │       ├── Scripts/           # Code source C#
│   │       ├── ScriptableObjects/ # Données de jeu
│   │       ├── Scenes/            # Scènes Unity
│   │       └── ...
│   ├── ProjectSettings/
│   └── Packages/
│
├── .gitignore                      # Configuration Git
└── README.md                       # Ce fichier
```

---

## 🚀 Quick Start

### Prérequis

- **Unity** 2021.3 LTS ou supérieur
- **Git** pour la gestion de version
- **IDE** : Visual Studio 2022, Rider ou VS Code

### Installation

1. **Clone le repository**
   ```bash
   git clone https://github.com/welldorent/coaster-inc.git
   cd coaster-inc
   ```

2. **Ouvre le projet Unity**
   ```
   Unity Hub → Add → Sélectionne le dossier "unity/"
   ```

3. **Première exécution**
   - Ouvre la scène `Assets/_Project/Scenes/_Boot.unity`
   - Appuie sur Play ▶️
   - Vérifie la Console pour les logs de démarrage

---

## 🛠️ Architecture Technique

### Stack Technologique

- **Moteur** : Unity 2021.3+ (C#)
- **Architecture** : MVC-like avec ScriptableObjects
- **Pattern** : Singleton pour les Managers
- **Data** : ScriptableObjects + JSON/CSV

### Composants Principaux

#### 📦 ScriptableObjects (Data)
- `CoasterData` - Définition des types de montagnes russes
- `TechnologyData` - Système de recherche et développement
- `HistoricalEventData` - Événements historiques
- `CompanyData` - Entreprises concurrentes

#### 🎮 Managers (Logic)
- `GameManager` - Orchestrateur principal (Singleton)
- `FinanceManager` - Gestion financière complète
- `TimeManager` - Timeline et progression temporelle
- `TechnologyManager` - Arbre de compétences et R&D
- `CoasterManager` - Création et gestion des attractions
- `ParkManager` - Gestion des parcs d'attractions

#### ⚙️ Systems (Specialized Logic)
- `CalculationSystem` - Formules de gameplay
- `ContractSystem` - Génération et gestion de contrats
- `RandomEventSystem` - Événements aléatoires
- `CompetitionSystem` - IA des concurrents

---

## 📊 État du Développement

### ✅ Complété

- [x] Game Design Document (v1.1)
- [x] Architecture Unity de base
- [x] Système d'énumérations et constantes
- [x] GameManager (Singleton)
- [x] FinanceManager (Système financier complet)
- [x] CoasterData (ScriptableObject)
- [x] TechnologyData (ScriptableObject)

### 🚧 En Cours

- [ ] TimeManager
- [ ] ReputationManager
- [ ] TechnologyManager
- [ ] CoasterManager

### 📋 Planifié

- [ ] Base de données historique (1950-2025)
- [ ] Système de sauvegarde (JSON + Cloud)
- [ ] Interface utilisateur
- [ ] Système de contrats
- [ ] IA des concurrents
- [ ] Prototype jouable (MVP)

---

## 📚 Documentation

### Pour les Développeurs

- [Architecture README](unity/Assets/_Project/Scripts/Architecture_README.md) - Guide d'architecture complète
- [Unity Folder Structure](unity/Assets/_Project/Scripts/Unity_Folder_Structure.md) - Organisation des dossiers
- [GDD Complet](docs/GDD_Coaster_Inc.md) - Game Design Document v1.1

### Conventions de Code

#### Nommage
- **Managers** : `[Nom]Manager.cs`
- **Systems** : `[Nom]System.cs`
- **Data** : `[Nom]Data.cs`
- **Controllers** : `[Nom]Controller.cs`

#### Commentaires
- Commentaires XML (`///`) pour toutes les méthodes publiques
- Tooltips `[Tooltip("...")]` pour l'Inspector Unity
- Logs conditionnels via `GameConstants.DEBUG_MODE`

---

## 🔄 Workflow Git

### Branches

- `main` - Version stable, production-ready
- `develop` - Développement actif
- `feature/[nom]` - Nouvelles fonctionnalités
- `fix/[nom]` - Corrections de bugs

### Commits

Format recommandé :
```
type(scope): description courte

[corps optionnel]
```

**Types :**
- `feat` - Nouvelle fonctionnalité
- `fix` - Correction de bug
- `docs` - Documentation
- `refactor` - Refactoring
- `test` - Ajout/modification de tests
- `chore` - Tâches de maintenance

**Exemples :**
```bash
git commit -m "feat(finance): ajout système de prêts bancaires"
git commit -m "fix(coaster): correction calcul capacité horaire"
git commit -m "docs(gdd): mise à jour section monétisation"
```

---

## 🤝 Collaboration

### Comment Contribuer

1. **Fork** le projet
2. Crée une branche feature (`git checkout -b feature/AmazingFeature`)
3. Commit tes changements (`git commit -m 'feat: Add AmazingFeature'`)
4. Push vers la branche (`git push origin feature/AmazingFeature`)
5. Ouvre une **Pull Request**

### Code Review

- Tous les PRs doivent être reviewés avant merge
- Les tests doivent passer
- Le code doit respecter les conventions

---

## 🐛 Bug Reports

Utilise les [GitHub Issues](https://github.com/welldorent/coaster-inc/issues) pour rapporter des bugs.

**Template :**
```markdown
**Description**
[Description claire du bug]

**Étapes pour Reproduire**
1. Faire X
2. Cliquer sur Y
3. Observer Z

**Résultat Attendu**
[Ce qui devrait se passer]

**Résultat Actuel**
[Ce qui se passe réellement]

**Environnement**
- Unity Version: [ex: 2021.3.5f1]
- OS: [ex: Windows 11]
- Device: [ex: Samsung Galaxy S21]
```

---

## 📈 Roadmap

### Phase Alpha (MVP)
- Interface de conception de coaster
- Arbre de recherche basique
- Système de contrats
- Finances et calculs

### Phase Beta
- Timeline historique complète
- Gestion de parcs (1 parc)
- Événements aléatoires
- IA concurrents

### Phase Release
- Multi-parcs (10 max)
- Sauvegarde cloud
- UI/UX polished
- Localisation

### Post-Launch
- Scénarios procéduraux
- Vue 2D isométrique
- Version PC
- Contenu additionnel

---

## 📄 License

Ce projet est sous licence **privée**. Tous droits réservés.

---

## 👥 Équipe

- **Game Designer** : [Ton Nom]
- **Développeur** : [Ton Nom]
- **Assistant IA** : Claude (Anthropic)

---

## 🙏 Remerciements

- Inspirations : Console Tycoon, Game Dev Tycoon, RollerCoaster Tycoon
- RCDB pour les données historiques des coasters
- Communauté Unity pour le support

---

## 📞 Contact

- GitHub: [@welldorent](https://github.com/welldorent)
- Email: ton.email@example.com

---

**Made with ❤️ and Unity** 🎮
