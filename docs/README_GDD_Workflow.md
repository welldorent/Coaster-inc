# GDD Coaster Inc - Workflow de Versioning

## 📁 Fichiers du Projet

- **GDD_Coaster_Inc_v1.1.md** : Version Markdown (source de vérité, tracking Git)
- **Coaster_Inc_GDD_v1.1.docx** : Version Word professionnelle (pour présentations)

## 🔄 Workflow Git Recommandé

### 1. Configuration Initiale

```bash
# Dans ton repo GitHub
git init
git add GDD_Coaster_Inc_v1.1.md
git commit -m "Initial commit: GDD v1.1"
git branch -M main
git remote add origin https://github.com/TON_USERNAME/coaster-inc.git
git push -u origin main
```

### 2. Structure Recommandée du Repo

```
coaster-inc/
├── docs/
│   ├── GDD_Coaster_Inc.md          # Version actuelle (renommée sans version)
│   ├── changelog.md                 # Historique des modifications
│   └── archives/
│       ├── GDD_v1.0.md
│       └── GDD_v1.1.md
├── assets/                          # Images, mockups UI
├── data/                            # Fichiers JSON/CSV de données de jeu
└── README.md
```

### 3. Workflow de Modification

#### Option A : Je fais les modifs (RECOMMANDÉ)

1. **Tu me dis les changements** :
   ```
   "Modifie le GDD :
   - Section 2.3 : Ajoute système de météo dynamique
   - Section 5.1 : Change la palette de couleurs UI"
   ```

2. **Je génère les nouveaux fichiers** :
   - `GDD_Coaster_Inc_v1.2.md`
   - `Coaster_Inc_GDD_v1.2.docx`

3. **Tu commit sur Git** :
   ```bash
   git add docs/GDD_Coaster_Inc.md
   git commit -m "v1.2: Ajout météo dynamique + nouvelle palette UI"
   git push
   ```

#### Option B : Tu modifies toi-même le Markdown

1. **Édite directement** `GDD_Coaster_Inc.md`
2. **Commit tes changements** :
   ```bash
   git add docs/GDD_Coaster_Inc.md
   git commit -m "v1.2: Description des changements"
   git push
   ```
3. **Envoie-moi le fichier** pour que je régénère le DOCX propre

## 📝 Convention de Commits

```bash
# Pour nouvelles features
git commit -m "feat(section): Description courte"

# Pour corrections/améliorations
git commit -m "fix(section): Description courte"

# Pour changements de version majeure
git commit -m "v2.0: Refonte complète système de parcs"
```

## 🏷️ Système de Versions

- **v1.0** → Document initial
- **v1.1** → Ajouts mineurs (nouvelles fonctionnalités)
- **v1.2** → Corrections/améliorations
- **v2.0** → Refonte majeure d'une section
- **v3.0** → Changement de direction du projet

## 🔧 Régénérer le DOCX depuis Markdown

Si tu modifies le .md toi-même, tu peux :
1. **M'envoyer le .md** : "Voici mon GDD mis à jour, régénère le DOCX"
2. **Utiliser pandoc** (avancé) :
   ```bash
   pandoc GDD_Coaster_Inc.md -o GDD_Coaster_Inc.docx
   ```

## 📊 Avantages de cette Approche

✅ **Historique complet** : Git track tous les changements  
✅ **Collaboration facile** : Branches pour tester des idées  
✅ **Version Markdown** : Facile à lire/modifier dans n'importe quel éditeur  
✅ **Version DOCX** : Professionnelle pour pitchs/présentations  
✅ **Rollback possible** : Retour à n'importe quelle version antérieure

## 💡 Commandes Git Utiles

```bash
# Voir l'historique des versions
git log --oneline

# Comparer avec version précédente
git diff HEAD~1 docs/GDD_Coaster_Inc.md

# Revenir à une version précédente (sans perdre l'historique)
git revert <commit-hash>

# Créer une branche pour tester des idées
git checkout -b experimental-multiplayer
```

## 🎯 Prochaines Étapes

1. Upload `GDD_Coaster_Inc_v1.1.md` sur ton GitHub
2. Demande-moi de créer le `changelog.md` si besoin
3. Pour chaque modification future, juste me ping avec tes changements ! 🚀

---

**Note** : Le fichier .docx peut être ajouté au `.gitignore` car il est généré automatiquement depuis le .md
