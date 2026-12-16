using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using CoasterInc.Core;
using CoasterInc.Data;
using CoasterInc.Systems;

namespace CoasterInc.UI
{
    /// <summary>
    /// Onglet Recherche (D55, D57) : sous-onglets Technologies (arbre), Attractions (types concevables,
    /// une case par type, filtrés par famille) et Brevets (une case par découverte). Chaque recherche se lance
    /// depuis une fenêtre qui propose le laboratoire interne et les centres externes, avec leur devis.
    /// Tout tient à l'écran, sans défilement.
    /// </summary>
    public partial class TestGameplayUI
    {
        private enum ResearchView { Technologies, Rides, Patents }
        private ResearchView researchView = ResearchView.Technologies;
        private string rideFamily = "coaster";
        private int treePage;
        private const float TREE_PAGE_HEIGHT = 40f;
        private const float TEAM_LINE_HEIGHT = 26f;     // une équipe de recherche, en haut de l'onglet
        private const float TREE_LEGEND_HEIGHT = 28f;   // légende des états, sous le choix de la page
        private const float SHEET_PHOTO_WIDTH = 480f;    // photo d'époque de la fiche d'une attraction

        private const float RIDE_TILE_HEIGHT = 96f;
        private const float PATENT_TILE_HEIGHT = 104f;
        private const float TEAM_ROW_HEIGHT = 92f;
        private const float MIN_TILE_WIDTH = 330f;      // largeur minimale d'une case des grilles (attractions, brevets)
        private const int MIN_GRID_COLUMNS = 3;
        private const int MAX_GRID_COLUMNS = 8;
        private const float GRID_GAP = 8f;
        private const float RIDE_FOOTNOTE_HEIGHT = 56f;  // texte d'explication sous la grille des attractions

        /// <summary>
        /// Grille de cases de largeurs égales. Colonnes selon la largeur de l'écran (3 sur téléphone, 6 sur PC), et
        /// davantage si les lignes ne tiennent pas dans la hauteur restante (aucun défilement).
        /// </summary>
        private void BuildGrid<T>(List<T> items, float tileHeight, System.Action<Transform, T> tile, float reserveBelow)
        {
            if (items.Count == 0) return;
            float spacing = content.GetComponent<VerticalLayoutGroup>().spacing;
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            float room = middle.rect.height - LayoutUtility.GetPreferredHeight(content) - spacing - reserveBelow;
            int rowsFit = Mathf.Max(1, Mathf.FloorToInt((room + spacing) / (tileHeight + spacing)));
            float width = middle.rect.width - 48f;
            int columns = Mathf.Clamp(Mathf.FloorToInt(width / MIN_TILE_WIDTH), MIN_GRID_COLUMNS, MAX_GRID_COLUMNS);
            columns = Mathf.Clamp(Mathf.CeilToInt(items.Count / (float)rowsFit), columns, MAX_GRID_COLUMNS);

            RectTransform row = null;
            for (int i = 0; i < items.Count; i++)
            {
                if (i % columns == 0) row = UIFactory.CreateRow(content, tileHeight, GRID_GAP);
                tile(row, items[i]);
            }
            for (int i = items.Count % columns; i > 0 && i < columns; i++) UIFactory.CreateRect(row, "Vide");
            // Largeurs égales : la largeur préférée (texte) ne doit pas compter
            for (int k = content.childCount - Mathf.CeilToInt(items.Count / (float)columns); k < content.childCount; k++)
                foreach (Transform cell in content.GetChild(k))
                {
                    var le = cell.GetComponent<LayoutElement>();
                    if (le == null) le = cell.gameObject.AddComponent<LayoutElement>();
                    le.minWidth = 0f;
                    le.preferredWidth = 1f;
                    le.flexibleWidth = 1f;
                }
        }

        // ===================================================================
        // ONGLET
        // ===================================================================

        private void BuildResearchTab()
        {
            PatentManager pm = GameManager.Patents;
            TechnologyManager tm = GameManager.Technologies;
            int patentsAvailable = 0;
            foreach (PatentData p in GameDatabase.Patents) if (pm.GetStatus(p) == PatentStatus.Available) patentsAvailable++;
            int ridesAvailable = 0;
            foreach (CoasterData c in GameDatabase.Coasters) if (tm.CanResearchRide(c, out _)) ridesAvailable++;

            RectTransform tabs = UIFactory.CreateRow(content, SUB_TAB_HEIGHT, 8f);
            SubTab(tabs, "Technologies", researchView == ResearchView.Technologies, UIFactory.Research,
                   () => { researchView = ResearchView.Technologies; MarkDirty(); });
            SubTab(tabs, ridesAvailable > 0 ? $"Attractions <size=18>({ridesAvailable})</size>" : "Attractions", researchView == ResearchView.Rides,
                   UIFactory.TabColors[(int)Tab.Workshop], () => { researchView = ResearchView.Rides; MarkDirty(); });
            SubTab(tabs, patentsAvailable > 0 ? $"Brevets <size=18>({patentsAvailable})</size>" : "Brevets", researchView == ResearchView.Patents,
                   UIFactory.Gold, () => { researchView = ResearchView.Patents; MarkDirty(); });

            BuildTeamsCard();

            switch (researchView)
            {
                case ResearchView.Rides:   BuildRidesView();        break;
                case ResearchView.Patents: BuildPatentsGrid();      break;
                default:                   BuildTechnologiesView(); break;
            }
        }

        /// <summary>Une ligne par équipe : laboratoire interne puis centres externes ouverts</summary>
        private void BuildTeamsCard()
        {
            ResearchManager rm = GameManager.Research;
            StaffManager sm = GameManager.Staff;
            RectTransform card = CompactCard();
            card.GetComponent<Image>().color = UIFactory.SurfaceAlt;
            card.GetComponent<VerticalLayoutGroup>().spacing = 0f;

            string lab = sm.ResearcherCount > 0
                ? $"<b>Votre laboratoire</b> · {sm.ResearcherCount} chercheur(s), puissance {sm.ResearchPower:0.0}"
                : "<b>Votre laboratoire</b> · aucun chercheur (recrutez-en dans l'onglet Équipe)";
            var teams = new List<(string text, ResearchProject project)> { (lab, rm.LabProject) };
            foreach (ResearchCenter c in ResearchManager.OpenCenters())
                teams.Add(($"<b>{c.name}</b> · {c.researchers} chercheurs, marge {c.margin:P0}, retard {c.delayChance:P0}/mois", rm.GetCenterProject(c.id)));

            // En paysage, deux équipes par ligne : la hauteur gagnée revient à la frise des technologies
            int perRow = UIFactory.IsLandscape ? 2 : 1;
            for (int i = 0; i < teams.Count; i += perRow)
            {
                Transform parent = card;
                if (perRow > 1)
                {
                    RectTransform line = UIFactory.CreateRow(card, TEAM_LINE_HEIGHT, 48f);
                    parent = line;
                }
                for (int k = i; k < i + perRow; k++)
                {
                    RectTransform cell = k < teams.Count ? TeamLine(parent, teams[k].text, teams[k].project) : UIFactory.CreateRect(parent, "Vide");
                    if (perRow > 1) UIFactory.SetWidth(cell, 1f, 1f);
                }
            }
        }

        private RectTransform TeamLine(Transform card, string team, ResearchProject r)
        {
            RectTransform row = UIFactory.CreateRow(card, TEAM_LINE_HEIGHT, 8f);
            row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            TextMeshProUGUI left = UIFactory.CreateText(row, team, 19f, UIFactory.TextMain, TextAlignmentOptions.MidlineLeft);
            left.textWrappingMode = TextWrappingModes.NoWrap;
            left.overflowMode = TextOverflowModes.Ellipsis;
            UIFactory.SetWidth(left.rectTransform, 300f, 1f);

            string right;
            Color color;
            if (r == null) { right = "libre"; color = UIFactory.TextMuted; }
            else
            {
                int left_ = GameManager.Research.MonthsRemaining(r);
                right = $"{ResearchManager.TargetName(r.kind, r.targetId)} · {r.Progress * 100f:F0} %" +
                        (left_ >= 0 ? $" · {left_} mois" : " · en pause") + (r.setbacks > 0 ? $" · {r.setbacks} retard(s)" : "");
                color = KindColor(r.kind);
            }
            TextMeshProUGUI t = UIFactory.CreateText(row, right, 19f, color, TextAlignmentOptions.MidlineRight, r != null);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Ellipsis;
            UIFactory.SetWidth(t.rectTransform, r == null ? 60f : 340f);
            return row;
        }

        /// <summary>Ligne de recherche en cours (tableau de bord du Bureau)</summary>
        private void ResearchLine(Transform card, ResearchProject r)
        {
            int left = GameManager.Research.MonthsRemaining(r);
            UIFactory.CreateText(card,
                $"<b>{ResearchManager.TargetName(r.kind, r.targetId)}</b> <size=20>({KindName(r.kind)}, {ResearchManager.TeamName(r)})</size> · " +
                (left >= 0 ? $"encore {left} mois" : "en pause : aucun chercheur"), 22f, KindColor(r.kind));
            UIFactory.CreateProgressBar(card, r.Progress, KindColor(r.kind), 10f);
        }

        private static Color KindColor(ResearchKind k) => k switch
        {
            ResearchKind.Technology => UIFactory.Research,
            ResearchKind.Ride       => UIFactory.TabColors[2],
            _                       => UIFactory.Warning
        };

        private static string KindName(ResearchKind k) => k switch
        {
            ResearchKind.Technology => "technologie",
            ResearchKind.Ride       => "attraction",
            _                       => "brevet"
        };

        // ===================================================================
        // SOUS-ONGLET TECHNOLOGIES
        // ===================================================================

        private void BuildTechnologiesView()
        {
            RectTransform pages = UIFactory.CreateRow(content, TREE_PAGE_HEIGHT, 8f);
            for (int i = 0; i < ResearchTree.PageNames.Length; i++)
            {
                int page = i;
                Button b = SubTabButton(pages, ResearchTree.PageNames[i], treePage == i, UIFactory.Research, () => { treePage = page; MarkDirty(); });
                UIFactory.SetHeight((RectTransform)b.transform, TREE_PAGE_HEIGHT);
                b.GetComponentInChildren<TextMeshProUGUI>().fontSize = 19f;
                UIFactory.SetWidth((RectTransform)b.transform, 330f);
            }
            RectTransform legend = UIFactory.CreateRow(content, TREE_LEGEND_HEIGHT, 8f);
            LegendChip(legend, "Maîtrisée", ResearchTree.StateColor(ResearchTree.NodeState.Mastered));
            LegendChip(legend, "En cours", ResearchTree.StateColor(ResearchTree.NodeState.Researching));
            LegendChip(legend, "Disponible", UIFactory.Primary);
            LegendChip(legend, "Verrouillée", UIFactory.Disabled);
            LegendChip(legend, "B : brevet à découvrir", ResearchTree.PatentMissing);
            LegendChip(legend, "B : brevet découvert", ResearchTree.PatentFound);
            // La frise se resserre pour tenir dans la place restante (PC en paysage, petit écran)
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            float room = middle.rect.height - LayoutUtility.GetPreferredHeight(content) - content.GetComponent<VerticalLayoutGroup>().spacing;
            ResearchTree.Create(content, treePage, selectedTechId, ShowTechSheet, Mathf.Max(MIN_TREE_HEIGHT, room));
        }

        private static void LegendChip(Transform row, string label, Color color)
        {
            bool available = color == UIFactory.Primary;
            Color bg = available ? UIFactory.Surface : color;
            RectTransform chip = UIFactory.CreatePanel(row, "Chip", bg);
            UISprites.MakeRounded(chip.GetComponent<Image>(), 12f);
            if (available)
            {
                var o = chip.gameObject.AddComponent<Outline>();
                o.effectColor = UIFactory.Primary;
                o.effectDistance = new Vector2(2f, -2f);
            }
            TextMeshProUGUI t = UIFactory.CreateText(chip, label, 17f, bg == UIFactory.Disabled ? UIFactory.TextMuted : UIFactory.ContrastText(bg),
                                                     TextAlignmentOptions.Center, true);
            UIFactory.Stretch(t.rectTransform);
            t.textWrappingMode = TextWrappingModes.NoWrap;
        }

        // ===================================================================
        // SOUS-ONGLET ATTRACTIONS (types concevables)
        // ===================================================================

        private enum RideState { Mastered, Researching, Available, Locked }

        private static RideState GetRideState(CoasterData c, out string reason)
        {
            reason = "";
            if (GameManager.Technologies.IsRideUnlocked(c.id)) return RideState.Mastered;
            if (GameManager.Research.IsInResearch(ResearchKind.Ride, c.id)) return RideState.Researching;
            return GameManager.Technologies.CanResearchRide(c, out reason) ? RideState.Available : RideState.Locked;
        }

        private void BuildRidesView()
        {
            // Familles (une ligne de puces) : chaque famille tient sur un écran
            RectTransform chips = UIFactory.CreateRow(content, SUB_TAB_HEIGHT, 6f);
            foreach (string family in CoasterData.Families)
            {
                int total = 0, mastered = 0;
                foreach (CoasterData c in GameDatabase.Coasters)
                {
                    if (c.family != family) continue;
                    total++;
                    if (GameManager.Technologies.IsRideUnlocked(c.id)) mastered++;
                }
                string f = family;
                Button b = SubTabButton(chips, $"{CoasterData.FamilyName(family)}\n<size=16>{mastered}/{total}</size>", rideFamily == family,
                                        UIFactory.TabColors[(int)Tab.Workshop], () => { rideFamily = f; MarkDirty(); });
                b.GetComponentInChildren<TextMeshProUGUI>().fontSize = 18f;
            }

            RectTransform legend = UIFactory.CreateRow(content, 30f, 8f);
            LegendChip(legend, "Maîtrisée", UIFactory.Success);
            LegendChip(legend, "En cours", UIFactory.Research);
            LegendChip(legend, "Disponible", UIFactory.Primary);
            LegendChip(legend, "Verrouillée", UIFactory.Disabled);

            List<CoasterData> rides = GameDatabase.GetRidesOfFamily(rideFamily);
            rides.Sort((a, b) => a.yearInvented != b.yearInvented ? a.yearInvented.CompareTo(b.yearInvented) : string.CompareOrdinal(a.id, b.id));
            BuildGrid(rides, RIDE_TILE_HEIGHT, RideTile, RIDE_FOOTNOTE_HEIGHT);

            UIFactory.CreateText(content,
                "Un type se débloque quand ses technologies sont maîtrisées et ses brevets découverts (par vous ou la concurrence). " +
                "Les clients demandent aussi des types que vous ne maîtrisez pas encore.", 19f, UIFactory.TextMuted);
        }

        private void RideTile(Transform row, CoasterData c)
        {
            RideState state = GetRideState(c, out string reason);
            Color bg = state switch
            {
                RideState.Mastered    => UIFactory.Success,
                RideState.Researching => UIFactory.Research,
                RideState.Available   => UIFactory.Surface,
                _                     => UIFactory.Disabled
            };
            string status = state switch
            {
                RideState.Mastered    => $"Maîtrisée · {c.designMonthsMin}-{c.designMonthsMax} mois",
                RideState.Researching => $"En cours {(GameManager.Research.GetProject(ResearchKind.Ride, c.id)?.Progress ?? 0f) * 100f:F0} %",
                RideState.Available   => $"{c.researchMonths} mois réf. · {c.yearInvented}",
                _                     => ShortLock(c, reason)
            };
            Color text = state == RideState.Locked ? UIFactory.TextMuted : UIFactory.ContrastText(bg);
            if (state == RideState.Available) text = UIFactory.TextMain;

            Button b = UIFactory.CreateButton(row, $"<b>{c.coasterName}</b>\n<size=16>{status}</size>", () => ShowRideSheet(c), bg, RIDE_TILE_HEIGHT, fontSize: 19f);
            TextMeshProUGUI label = b.GetComponentInChildren<TextMeshProUGUI>();
            label.color = text;
            label.overflowMode = TextOverflowModes.Ellipsis;
            if (state == RideState.Available)
            {
                var o = b.gameObject.AddComponent<Outline>();
                o.effectColor = UIFactory.Primary;
                o.effectDistance = new Vector2(3f, -3f);
            }
        }

        private static string ShortLock(CoasterData c, string reason)
        {
            foreach (TechnologyData t in c.requiredTechnologies)
                if (!GameManager.Technologies.IsUnlocked(t.id)) return $"Techno : {t.technologyName}";
            return reason.StartsWith("Brevet") ? "Brevet à découvrir" : reason;
        }

        /// <summary>Fiche d'un type d'attraction : description, durées, conditions, redevances, bouton Rechercher</summary>
        private void ShowRideSheet(CoasterData c)
        {
            RectTransform card = OpenSheet("RideSheet");
            TechnologyManager tm = GameManager.Technologies;
            PatentManager pm = GameManager.Patents;
            RideState state = GetRideState(c, out string reason);

            // Photo de l'époque à gauche, texte à droite (D65)
            RectTransform top = UIFactory.CreateRect(card, "Top");
            HorizontalLayoutGroup h = UIFactory.AddHorizontal(top.gameObject, 20f);
            h.childForceExpandWidth = h.childForceExpandHeight = false;
            h.childAlignment = TextAnchor.UpperLeft;
            GlossaryEntry entry = GlossaryDatabase.Get(c.id);
            RidePhotoView.Create(top, entry?.PhotoAt(Year), SHEET_PHOTO_WIDTH);
            RectTransform info = UIFactory.CreateRect(top, "Info");
            UIFactory.AddVertical(info.gameObject, 8f, new RectOffset(), fitHeight: false);
            UIFactory.SetWidth(info, 300f, 1f);

            UIFactory.CreateText(info, $"{c.coasterName}\n<size=22><color={UIFactory.Hex(UIFactory.TextMuted)}>{CoasterData.FamilyName(c.family)} · " +
                                       $"apparu en {c.yearInvented}</color></size>", 34f, UIFactory.TextMain, bold: true);
            UIFactory.CreateText(info, entry != null ? entry.presentation : c.description, 22f, UIFactory.TextMuted);
            Button more = UIFactory.CreateButton(info, "Voir la page du glossaire", () => GlossaryPanel.Show(canvas.transform, c.id, Year),
                                                 UIFactory.Accent, 50f, fontSize: 21f);
            UIFactory.SetHeight((RectTransform)more.transform, 50f);
            UIFactory.CreateText(info,
                $"Conception : <b>{c.designMonthsMin} à {c.designMonthsMax} mois</b> · construction sur site : {c.siteBuildMonths} mois (à venir) · " +
                $"{c.sizeLabel.ToLowerInvariant()} {c.minTrackLength:F0} à {c.maxTrackLength:F0} {c.SizeUnit}" +
                (c.limitTrackLength > c.maxTrackLength ? $" ({c.limitTrackLength:F0} avec les progrès techniques)" : "") +
                (c.HasHeight ? $" · hauteur {c.minHeight:F0} à {c.maxHeight:F0} m ({c.limitHeight:F0} avec les progrès techniques)" : "") +
                $" · jusqu'à {c.maxSpeed:F0} km/h", 21f, UIFactory.TextMain);

            if (state == RideState.Mastered)
                UIFactory.CreateText(card, "Maîtrisée : votre bureau d'études sait la concevoir.", 24f, UIFactory.Success, bold: true);
            else
            {
                UIFactory.CreateText(card, "Conditions", 26f, UIFactory.Accent, bold: true);
                foreach (TechnologyData t in c.requiredTechnologies)
                    Condition(card, tm.IsUnlocked(t.id), $"Maîtriser « {t.technologyName} »");
                foreach (PatentData p in PatentManager.GetRideLineage(c))
                    Condition(card, pm.IsDiscovered(p), $"Brevet « {p.patentName} » : {PatentStatusText(p, pm.GetStatus(p))}");
                int ahead = Mathf.Max(0, c.yearInvented - Year);
                if (ahead > 0) UIFactory.CreateText(card, $"{ahead} an(s) d'avance sur l'histoire : recherche plus chère.", 21f, UIFactory.Accent);
            }

            List<PatentData> royalty = pm.GetRideRoyaltyPatents(c);
            if (royalty.Count > 0)
                UIFactory.CreateText(card, $"Redevance à la concurrence à chaque projet : {pm.GetRideRoyaltyRate(c):P0} des honoraires " +
                                           $"({royalty.Count} brevet(s) détenu(s) par d'autres).", 21f, UIFactory.Danger);

            RectTransform row = UIFactory.CreateRow(card, 80f, 14f);
            if (state == RideState.Available)
            {
                string id = c.id;
                UIFactory.CreateButton(row, $"Rechercher · {c.researchMonths} mois (équipe de référence)", () => { HideTechSheet(); ShowTeamPicker(ResearchKind.Ride, id); },
                                       UIFactory.TabColors[(int)Tab.Workshop], 80f, fontSize: 26f);
            }
            else if (state == RideState.Locked && reason.StartsWith("Brevet"))
                UIFactory.CreateButton(row, "Voir les brevets", () => { HideTechSheet(); researchView = ResearchView.Patents; MarkDirty(); }, UIFactory.Gold, 80f, fontSize: 26f);
            Button close = UIFactory.CreateButton(row, "Fermer", HideTechSheet, UIFactory.SurfaceAlt, 80f, fontSize: 26f);
            if (row.childCount > 1) UIFactory.SetWidth((RectTransform)close.transform, 200f);
        }

        // ===================================================================
        // SOUS-ONGLET BREVETS (grille de cases)
        // ===================================================================

        private void BuildPatentsGrid()
        {
            PatentManager pm = GameManager.Patents;
            UIFactory.CreateText(content,
                "Un brevet est une <b>découverte générale</b> (matériau, électronique...). Il ne bloque personne : qui l'exploite sans le détenir paie " +
                $"<b>{GameConstants.PATENT_ROYALTY_RATE:P0}</b> du coût des recherches qui l'utilisent (et une redevance sur chaque attraction concernée), " +
                $"pendant <b>{GameConstants.PATENT_DURATION_YEARS} ans</b>. Déposez-le avant la concurrence !", 20f, UIFactory.TextMain);

            int owned = 0;
            foreach (OwnedPatent o in pm.Owned) if (o.expiryYear > Year) owned++;
            RectTransform stats = UIFactory.CreateStatRow(content, 76f);
            stats.GetComponent<HorizontalLayoutGroup>().spacing = 8f;
            UIFactory.CreateStatTile(stats, "Brevets valides", $"{owned}", UIFactory.Gold, compact: true);
            UIFactory.CreateStatTile(stats, "Redevances reçues", UIFactory.Money(pm.RoyaltiesEarned), UIFactory.Success, compact: true);
            UIFactory.CreateStatTile(stats, "Redevances payées", UIFactory.Money(pm.RoyaltiesPaid), UIFactory.Danger, compact: true);

            // Ordre : à prendre, en cours, à vous, concurrence, à venir, domaine public
            var order = new[] { PatentStatus.Available, PatentStatus.Funding, PatentStatus.Owned, PatentStatus.OwnedExpired,
                                PatentStatus.Competitor, PatentStatus.Upcoming, PatentStatus.PublicDomain };
            var list = new List<PatentData>(GameDatabase.Patents);
            list.Sort((a, b) =>
            {
                int sa = System.Array.IndexOf(order, pm.GetStatus(a)), sb = System.Array.IndexOf(order, pm.GetStatus(b));
                return sa != sb ? sa.CompareTo(sb) : a.historicalYear.CompareTo(b.historicalYear);
            });

            BuildGrid(list, PATENT_TILE_HEIGHT, PatentTile, 0f);
        }

        private void PatentTile(Transform row, PatentData p)
        {
            PatentManager pm = GameManager.Patents;
            PatentStatus s = pm.GetStatus(p);
            Color bg = s switch
            {
                PatentStatus.Available  => UIFactory.Surface,
                PatentStatus.Funding    => UIFactory.Research,
                PatentStatus.Owned      => UIFactory.Success,
                PatentStatus.Competitor => new Color32(0xF6, 0xD5, 0xD8, 0xFF),
                _                       => UIFactory.Disabled
            };
            string status = s switch
            {
                PatentStatus.Available    => $"À prendre avant {p.historicalYear}",
                PatentStatus.Funding      => $"En cours {(GameManager.Research.GetProject(ResearchKind.Patent, p.id)?.Progress ?? 0f) * 100f:F0} %",
                PatentStatus.Owned        => $"À vous jusqu'en {pm.GetOwned(p.id).expiryYear}",
                PatentStatus.OwnedExpired => "Expiré",
                PatentStatus.Competitor   => $"{HolderName(p)}",
                PatentStatus.PublicDomain => "Domaine public",
                _                         => $"Dès {PatentManager.EarliestYear(p)}"
            };
            Button b = UIFactory.CreateButton(row, $"<b>{p.patentName}</b>\n<size=16>{FieldName(p.field)} · {status}</size>", () => ShowPatentSheet(p),
                                              bg, PATENT_TILE_HEIGHT, fontSize: 18f);
            TextMeshProUGUI label = b.GetComponentInChildren<TextMeshProUGUI>();
            label.color = s == PatentStatus.Funding || s == PatentStatus.Owned ? UIFactory.TextOnDark : UIFactory.TextMain;
            label.overflowMode = TextOverflowModes.Ellipsis;
            if (s == PatentStatus.Available)
            {
                var o = b.gameObject.AddComponent<Outline>();
                o.effectColor = UIFactory.Gold;
                o.effectDistance = new Vector2(3f, -3f);
            }
        }

        private void ShowPatentSheet(PatentData p)
        {
            RectTransform card = OpenSheet("PatentSheet");
            PatentManager pm = GameManager.Patents;
            PatentStatus s = pm.GetStatus(p);

            RectTransform head = UIFactory.CreateRow(card, 70f, 16f);
            head.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            RectTransform slot = UIFactory.CreateRect(head, "IconSlot");
            UIFactory.SetWidth(slot, 64f);
            RectTransform icon = UIIcons.Create(slot, UIIcons.ForField(p.field), 64f, FieldColor(p.field), Color.white);
            icon.anchorMin = icon.anchorMax = new Vector2(0.5f, 0.5f);
            TextMeshProUGUI title = UIFactory.CreateText(head, $"{p.patentName}\n<size=22><color={UIFactory.Hex(PatentStatusColor(s))}>{PatentStatusText(p, s)}</color></size>",
                                                         32f, UIFactory.TextMain, TextAlignmentOptions.MidlineLeft, true);
            UIFactory.SetWidth(title.rectTransform, 300f, 1f);

            UIFactory.CreateText(card, p.description, 23f, UIFactory.TextMuted);
            var users = new List<string>();
            foreach (TechnologyData t in GameDatabase.Technologies) if (t.requiredPatents.Contains(p)) users.Add(t.technologyName);
            foreach (CoasterData c in GameDatabase.Coasters) if (c.requiredPatents.Contains(p)) users.Add(c.coasterName);
            if (users.Count > 0) UIFactory.CreateText(card, $"Exploité par : {string.Join(", ", users)}", 21f, UIFactory.Primary);
            if (s == PatentStatus.Available)
                UIFactory.CreateText(card, $"Course contre la montre : la concurrence le déposera en {p.historicalYear}. Si elle gagne, l'argent est perdu.", 21f, UIFactory.Warning);

            RectTransform row = UIFactory.CreateRow(card, 80f, 14f);
            if (s == PatentStatus.Available)
            {
                string id = p.id;
                UIFactory.CreateButton(row, $"Rechercher · {pm.GetResearchMonths(p)} mois (équipe de référence)", () => { HideTechSheet(); ShowTeamPicker(ResearchKind.Patent, id); },
                                       UIFactory.Gold, 80f, fontSize: 26f);
            }
            Button close = UIFactory.CreateButton(row, "Fermer", HideTechSheet, UIFactory.SurfaceAlt, 80f, fontSize: 26f);
            if (row.childCount > 1) UIFactory.SetWidth((RectTransform)close.transform, 200f);
        }

        // ===================================================================
        // CHOIX DE L'ÉQUIPE DE RECHERCHE
        // ===================================================================

        /// <summary>Fenêtre de lancement : laboratoire interne et centres externes, chacun avec son devis</summary>
        private void ShowTeamPicker(ResearchKind kind, string id)
        {
            RectTransform card = OpenSheet("TeamPicker");
            ResearchManager rm = GameManager.Research;
            StaffManager sm = GameManager.Staff;

            UIFactory.CreateText(card, $"Qui recherche « {ResearchManager.TargetName(kind, id)} » ?", 30f, UIFactory.TextMain, bold: true);
            float royalty = ResearchManager.Royalty(kind, id);
            UIFactory.CreateText(card,
                $"Travail : {ResearchManager.Work(kind, id):0} chercheurs-mois. Votre laboratoire ne paie que le matériel ({GameConstants.RESEARCH_INTERNAL_COST_SHARE:P0} du coût) ; " +
                "un centre externe facture sa marge et peut prendre du retard." +
                (royalty > 0f ? $" Redevance de brevets comprise : {UIFactory.Money(royalty)}." : ""), 20f, UIFactory.TextMuted);

            // Laboratoire interne
            rm.QuoteInternal(kind, id, out float labCost, out int labMonths);
            bool labOk = rm.CanStart(kind, id, "", out string labReason);
            TeamOption(card, "Votre laboratoire",
                       sm.ResearcherCount > 0 ? $"{sm.ResearcherCount} chercheur(s) · puissance {sm.ResearchPower:0.0} · aucun retard" : "Aucun chercheur salarié",
                       labMonths >= 0 ? $"{labMonths} mois · {UIFactory.Money(labCost)}" : "—", labOk, labReason, UIFactory.Research,
                       () => Launch(kind, id, ""));

            foreach (ResearchCenter c in ResearchManager.OpenCenters())
            {
                ResearchManager.QuoteCenter(c, kind, id, out float cost, out int months);
                bool ok = rm.CanStart(kind, id, c.id, out string reason);
                string centerId = c.id;
                TeamOption(card, c.name, $"{c.researchers} chercheurs · marge {c.margin:P0} · risque de retard {RiskName(c.delayChance)} ({c.delayChance:P0}/mois)",
                           $"{months} mois · {UIFactory.Money(cost)}", ok, reason, UIFactory.Warning, () => Launch(kind, id, centerId));
            }

            Button close = UIFactory.CreateButton(card, "Annuler", HideTechSheet, UIFactory.SurfaceAlt, SMALL_BUTTON_HEIGHT, fontSize: SMALL_BUTTON_FONT);
            UIFactory.SetHeight((RectTransform)close.transform, SMALL_BUTTON_HEIGHT);
        }

        private static string RiskName(float chance) => chance >= 0.2f ? "élevé" : chance >= 0.1f ? "moyen" : chance >= 0.05f ? "faible" : "très faible";

        private void TeamOption(Transform card, string name, string detail, string quote, bool ok, string reason, Color color, System.Action launch)
        {
            RectTransform row = UIFactory.CreateRow(card, TEAM_ROW_HEIGHT, 12f);
            row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            TextMeshProUGUI t = UIFactory.CreateText(row, $"<b>{name}</b>\n<size=19><color={UIFactory.Hex(UIFactory.TextMuted)}>{detail}</color></size>",
                                                     24f, UIFactory.TextMain, TextAlignmentOptions.MidlineLeft);
            t.overflowMode = TextOverflowModes.Ellipsis;
            UIFactory.SetWidth(t.rectTransform, 300f, 1f);
            Button b = UIFactory.CreateButton(row, ok ? $"Lancer\n<size=19>{quote}</size>" : $"<size=18>{reason}</size>", launch, color, TEAM_ROW_HEIGHT - 12f, ok, 24f);
            UIFactory.SetWidth((RectTransform)b.transform, 280f);
        }

        private void Launch(ResearchKind kind, string id, string centerId)
        {
            if (GameManager.Research.StartResearch(kind, id, centerId, out string reason))
            {
                HideTechSheet();
                AudioManager.Play(Sfx.Success);
            }
            else Toast(reason, UIFactory.Danger);
            MarkDirty();
        }

        // ===================================================================
        // FENÊTRE EN BAS DE L'ÉCRAN (partagée : technologies, attractions, brevets, équipes, salariés)
        // ===================================================================

        /// <summary>Ouvre une fiche en bas de l'écran (fond cliquable qui la ferme) ; retourne la carte à remplir</summary>
        private RectTransform OpenSheet(string name)
        {
            HideTechSheet();
            techSheet = UIFactory.CreateRect(canvas.transform, name);
            UIFactory.Stretch(techSheet);
            RectTransform backdrop = UIFactory.CreatePanel(techSheet, "Backdrop", new Color(0.1f, 0.12f, 0.2f, 0.55f), raycast: true);
            UIFactory.Stretch(backdrop);
            Button dismiss = backdrop.gameObject.AddComponent<Button>();
            dismiss.transition = Selectable.Transition.None;
            dismiss.onClick.AddListener(HideTechSheet);

            RectTransform card = UIFactory.CreateCard(techSheet);
            card.anchorMin = new Vector2(0.03f, 0f);
            card.anchorMax = new Vector2(0.97f, 0f);
            card.pivot = new Vector2(0.5f, 0f);
            card.anchoredPosition = new Vector2(0f, 24f);
            card.GetComponent<Image>().raycastTarget = true;
            var fitter = card.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            card.GetComponent<VerticalLayoutGroup>().spacing = 8f;
            return card;
        }

        // ===================================================================
        // ÉVÉNEMENTS DE RECHERCHE
        // ===================================================================

        private void HandleResearchStarted(ResearchProject r)
        {
            Log($"Recherche lancée : {ResearchManager.TargetName(r.kind, r.targetId)} ({ResearchManager.TeamName(r)}, {UIFactory.Money(r.cost)}).");
            MarkDirty();
        }

        private void HandleResearchSetback(ResearchProject r)
        {
            Log($"<color={UIFactory.Hex(UIFactory.Warning)}>{ResearchManager.TeamName(r)} prend du retard sur « {ResearchManager.TargetName(r.kind, r.targetId)} ».</color>");
            MarkDirty();
        }

        private void HandleRideUnlocked(CoasterData c)
        {
            Log($"<color={UIFactory.Hex(UIFactory.Success)}>Nouveau savoir-faire : votre bureau d'études sait concevoir « {c.coasterName} » !</color>");
            Toast($"Nouvelle attraction maîtrisée : {c.coasterName} !", UIFactory.TabColors[(int)Tab.Workshop]);
            AudioManager.Play(Sfx.Success);
            MarkDirty();
        }
    }
}
