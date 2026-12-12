using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using CoasterInc.Core;
using CoasterInc.Systems;

namespace CoasterInc.UI
{
    /// <summary>
    /// Onglet Équipe, la partie RH (D56) : synthèse (effectif, masse salariale, moral), tableau des salariés
    /// filtrable et triable, découpé en pages (jamais de défilement, prévu pour plusieurs dizaines de personnes),
    /// fiche d'un salarié (augmentation, formation, licenciement) et recrutement.
    /// </summary>
    public partial class TestGameplayUI
    {
        private enum StaffFilter { All, Designers, Researchers, Available, Unhappy }
        private enum StaffSort { Name, Specialty, Skill, Morale, Salary }

        private bool showCandidates;
        private StaffFilter staffFilter = StaffFilter.All;
        private StaffSort staffSort = StaffSort.Specialty;
        private bool staffSortDescending;
        private int staffPage;
        private int confirmFireId = -1;         // licenciement à confirmer (deuxième appui)

        private const float STAFF_ROW_HEIGHT = 60f;
        private const float CANDIDATE_CARD_HEIGHT = 212f;
        private const float STAFF_TABLE_RESERVED = 560f;    // hauteur occupée au-dessus et au-dessous du tableau
        private static readonly float[] COLUMN_WIDTHS = { 52f, 0f, 250f, 170f, 130f, 150f };   // 0 = colonne extensible

        // ===================================================================
        // ONGLET
        // ===================================================================

        private void BuildStaffTab()
        {
            StaffManager sm = GameManager.Staff;
            Color tabColor = UIFactory.TabColors[(int)Tab.Staff];

            RectTransform tabs = UIFactory.CreateRow(content, SUB_TAB_HEIGHT, 8f);
            SubTab(tabs, $"Salariés ({sm.TotalStaff}/{GameConstants.MAX_STAFF})", !showCandidates, tabColor,
                   () => { showCandidates = false; confirmFireId = -1; MarkDirty(); });
            SubTab(tabs, $"Recrutement ({sm.Candidates.Count})", showCandidates, tabColor,
                   () => { showCandidates = true; confirmFireId = -1; MarkDirty(); });

            // Synthèse
            int unhappy = 0, designers = 0;
            foreach (StaffMember m in sm.Staff)
            {
                if (!m.isFounder && m.morale < 40f) unhappy++;
                if (!m.IsResearcher) designers++;
            }
            RectTransform stats = UIFactory.CreateStatRow(content, 76f);
            stats.GetComponent<HorizontalLayoutGroup>().spacing = 8f;
            UIFactory.CreateStatTile(stats, "Concepteurs / chercheurs", $"{designers} / {sm.TotalStaff - designers}", UIFactory.TextMain, compact: true);
            UIFactory.CreateStatTile(stats, "Masse salariale", $"{UIFactory.Money(sm.MonthlyPayroll)}/mois", UIFactory.TextMain, compact: true);
            UIFactory.CreateStatTile(stats, "Moral moyen", $"{sm.AverageMorale:F0} · {StaffWidgets.MoraleLabel(sm.AverageMorale)}",
                                     StaffWidgets.MoraleColor(sm.AverageMorale), compact: true);
            UIFactory.CreateStatTile(stats, "À surveiller", $"{unhappy}", unhappy > 0 ? UIFactory.Danger : UIFactory.Success, compact: true);

            if (showCandidates) BuildRecruitment();
            else BuildStaffTable();
        }

        // ===================================================================
        // TABLEAU DES SALARIÉS
        // ===================================================================

        private void BuildStaffTable()
        {
            StaffManager sm = GameManager.Staff;
            Color tabColor = UIFactory.TabColors[(int)Tab.Staff];

            // Filtres
            RectTransform filters = UIFactory.CreateRow(content, 52f, 6f);
            FilterChip(filters, "Tous", StaffFilter.All, tabColor);
            FilterChip(filters, "Concepteurs", StaffFilter.Designers, tabColor);
            FilterChip(filters, "Chercheurs", StaffFilter.Researchers, tabColor);
            FilterChip(filters, "Disponibles", StaffFilter.Available, tabColor);
            FilterChip(filters, "Mécontents", StaffFilter.Unhappy, UIFactory.Danger);

            var list = new List<StaffMember>();
            foreach (StaffMember m in sm.Staff) if (PassesFilter(m)) list.Add(m);
            list.Sort(CompareStaff);
            if (staffSortDescending) list.Reverse();

            // En-tête du tableau : toucher une colonne trie
            RectTransform header = TableRow(content, 40f, UIFactory.SurfaceAlt);
            HeaderCell(header, 0, "", null);
            HeaderCell(header, 1, "Nom · spécialité", StaffSort.Name);
            HeaderCell(header, 2, "Occupation", StaffSort.Specialty);
            HeaderCell(header, 3, "Compétence", StaffSort.Skill);
            HeaderCell(header, 4, "Salaire", StaffSort.Salary);
            HeaderCell(header, 5, "Moral", StaffSort.Morale);

            // Pages : autant de lignes que l'écran en contient
            float available = middle != null ? middle.rect.height - STAFF_TABLE_RESERVED : 800f;
            int perPage = Mathf.Clamp(Mathf.FloorToInt(available / (STAFF_ROW_HEIGHT + 4f)), 5, 24);
            int pages = Mathf.Max(1, Mathf.CeilToInt(list.Count / (float)perPage));
            staffPage = Mathf.Clamp(staffPage, 0, pages - 1);

            if (list.Count == 0) Muted("Personne ne correspond à ce filtre.");
            for (int i = staffPage * perPage; i < list.Count && i < (staffPage + 1) * perPage; i++)
                StaffRow(list[i], i % 2 == 0);

            if (pages > 1)
            {
                RectTransform nav = UIFactory.CreateRow(content, SMALL_BUTTON_HEIGHT, 10f);
                UIFactory.CreateButton(nav, "< Page précédente", () => { staffPage--; MarkDirty(); }, UIFactory.SurfaceAlt, SMALL_BUTTON_HEIGHT,
                                       staffPage > 0, SMALL_BUTTON_FONT);
                TextMeshProUGUI p = UIFactory.CreateText(nav, $"Page {staffPage + 1} / {pages}", 24f, UIFactory.TextMain, TextAlignmentOptions.Center, true);
                UIFactory.SetWidth(p.rectTransform, 200f);
                UIFactory.CreateButton(nav, "Page suivante >", () => { staffPage++; MarkDirty(); }, UIFactory.SurfaceAlt, SMALL_BUTTON_HEIGHT,
                                       staffPage < pages - 1, SMALL_BUTTON_FONT);
            }

            UIFactory.CreateText(content,
                "Touchez un salarié pour l'augmenter, le former ou le licencier. Le moral suit le salaire comparé au marché " +
                "(qui monte avec la compétence) et l'ennui ; un salarié mécontent travaille moins bien et peut démissionner.", 19f, UIFactory.TextMuted);
        }

        private void FilterChip(Transform row, string label, StaffFilter filter, Color color)
        {
            int count = 0;
            foreach (StaffMember m in GameManager.Staff.Staff)
            {
                StaffFilter keep = staffFilter;
                staffFilter = filter;
                if (PassesFilter(m)) count++;
                staffFilter = keep;
            }
            Button b = UIFactory.CreateButton(row, $"{label} <size=17>({count})</size>", () => { staffFilter = filter; staffPage = 0; MarkDirty(); },
                                              staffFilter == filter ? color : UIFactory.SurfaceAlt, 52f, fontSize: 20f);
            b.GetComponentInChildren<TextMeshProUGUI>().textWrappingMode = TextWrappingModes.NoWrap;
        }

        private bool PassesFilter(StaffMember m) => staffFilter switch
        {
            StaffFilter.Designers   => !m.IsResearcher,
            StaffFilter.Researchers => m.IsResearcher,
            StaffFilter.Available   => !StaffWidgets.IsBusy(m),
            StaffFilter.Unhappy     => !m.isFounder && m.morale < 40f,
            _                       => true
        };

        private int CompareStaff(StaffMember a, StaffMember b)
        {
            int c = staffSort switch
            {
                StaffSort.Name      => string.Compare(a.name, b.name, System.StringComparison.CurrentCulture),
                StaffSort.Specialty => ((int)StaffManager.Specialty(a)).CompareTo((int)StaffManager.Specialty(b)),
                StaffSort.Skill     => StaffManager.MainSkill(b).CompareTo(StaffManager.MainSkill(a)),
                StaffSort.Morale    => a.morale.CompareTo(b.morale),
                _                   => b.salary.CompareTo(a.salary)
            };
            if (c == 0) c = a.isFounder ? -1 : b.isFounder ? 1 : a.id.CompareTo(b.id);
            return c;
        }

        private static RectTransform TableRow(Transform parent, float height, Color color)
        {
            RectTransform row = UIFactory.CreatePanel(parent, "Row", color);
            UISprites.MakeRounded(row.GetComponent<Image>(), 12f);
            UIFactory.SetHeight(row, height);
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 10f;
            h.padding = new RectOffset(10, 10, 4, 4);
            h.childAlignment = TextAnchor.MiddleLeft;
            h.childControlWidth = h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = true;
            return row;
        }

        private static void SizeColumn(RectTransform rt, int column)
        {
            float w = COLUMN_WIDTHS[column];
            if (w > 0f) UIFactory.SetWidth(rt, w);
            else UIFactory.SetWidth(rt, 180f, 1f);
        }

        private void HeaderCell(Transform row, int column, string label, StaffSort? sort)
        {
            string arrow = sort.HasValue && staffSort == sort.Value ? (staffSortDescending ? " ^" : " v") : "";
            if (!sort.HasValue)
            {
                SizeColumn(UIFactory.CreateRect(row, "Vide"), column);
                return;
            }
            Button b = UIFactory.CreateButton(row, label + arrow, () =>
            {
                if (staffSort == sort.Value) staffSortDescending = !staffSortDescending;
                else { staffSort = sort.Value; staffSortDescending = false; }
                MarkDirty();
            }, UIFactory.SurfaceAlt, 34f, fontSize: 18f);
            b.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            TextMeshProUGUI t = b.GetComponentInChildren<TextMeshProUGUI>();
            t.color = staffSort == sort.Value ? UIFactory.Accent : UIFactory.TextMuted;
            t.alignment = TextAlignmentOptions.MidlineLeft;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            SizeColumn((RectTransform)b.transform, column);
        }

        private void StaffRow(StaffMember m, bool even)
        {
            RectTransform row = TableRow(content, STAFF_ROW_HEIGHT, even ? UIFactory.Surface : new Color32(0xFB, 0xF7, 0xF0, 0xFF));
            Button tap = row.gameObject.AddComponent<Button>();
            tap.transition = Selectable.Transition.None;
            tap.onClick.AddListener(() => { AudioManager.Play(Sfx.Click); ShowStaffSheet(m); });

            RectTransform avatarSlot = UIFactory.CreateRect(row, "Avatar");
            SizeColumn(avatarSlot, 0);
            RectTransform av = StaffWidgets.Avatar(avatarSlot, m, 46f);
            av.anchorMin = av.anchorMax = new Vector2(0.5f, 0.5f);

            StaffSpecialty spec = StaffManager.Specialty(m);
            Cell(row, 1, $"<b>{m.name}</b>\n<size=16><color={UIFactory.Hex(StaffWidgets.SpecialtyColor(spec))}>{(m.isFounder ? "Fondateur · " : "")}{StaffWidgets.SpecialtyName(spec)}</color></size>", 21f);

            bool busy = StaffWidgets.IsBusy(m);
            Cell(row, 2, StaffWidgets.Occupation(m), 18f, m.InTraining ? UIFactory.Accent : busy ? UIFactory.TextMain : UIFactory.Warning);

            string skills = m.IsResearcher ? $"Rech. <b>{m.research:0.0}</b>"
                          : $"<color={UIFactory.Hex(UIFactory.Engineering)}>{m.skills[0]:0.0}</color> " +
                            $"<color={UIFactory.Hex(AxisChart.AxisColor(ProductionAxis.Theming))}>{m.skills[1]:0.0}</color> " +
                            $"<color={UIFactory.Hex(AxisChart.AxisColor(ProductionAxis.Safety))}>{m.skills[2]:0.0}</color>";
            Cell(row, 3, skills, 19f);
            Cell(row, 4, m.isFounder ? "-" : UIFactory.Money(m.salary), 19f);

            // Moral : jauge colorée + valeur
            RectTransform moraleCell = UIFactory.CreateRect(row, "Moral");
            UIFactory.AddVertical(moraleCell.gameObject, 2f, new RectOffset(0, 0, 8, 6), fitHeight: false);
            SizeColumn(moraleCell, 5);
            TextMeshProUGUI ml = UIFactory.CreateText(moraleCell, m.isFounder ? "-" : $"{m.morale:F0} {StaffWidgets.MoraleLabel(m.morale)}", 16f,
                                                      StaffWidgets.MoraleColor(m.morale), TextAlignmentOptions.MidlineLeft);
            ml.textWrappingMode = TextWrappingModes.NoWrap;
            if (!m.isFounder) UIFactory.CreateProgressBar(moraleCell, m.morale / 100f, StaffWidgets.MoraleColor(m.morale), 8f);
        }

        private static void Cell(Transform row, int column, string text, float size, Color? color = null)
        {
            TextMeshProUGUI t = UIFactory.CreateText(row, text, size, color ?? UIFactory.TextMain, TextAlignmentOptions.MidlineLeft);
            t.textWrappingMode = column == 1 ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Ellipsis;
            t.raycastTarget = false;
            SizeColumn(t.rectTransform, column);
        }

        // ===================================================================
        // FICHE D'UN SALARIÉ
        // ===================================================================

        private void ShowStaffSheet(StaffMember m)
        {
            RectTransform card = OpenSheet("StaffSheet");
            StaffManager sm = GameManager.Staff;
            int year = Year;

            RectTransform head = UIFactory.CreateRow(card, 76f, 16f);
            head.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            RectTransform slot = UIFactory.CreateRect(head, "Avatar");
            UIFactory.SetWidth(slot, 72f);
            RectTransform av = StaffWidgets.Avatar(slot, m, 72f);
            av.anchorMin = av.anchorMax = new Vector2(0.5f, 0.5f);
            TextMeshProUGUI title = UIFactory.CreateText(head,
                $"{m.name}\n<size=22><color={UIFactory.Hex(UIFactory.TextMuted)}>{StaffWidgets.ProfileName(m)} · " +
                $"{(m.IsResearcher ? "chercheur" : "concepteur")} depuis {m.hiredYear} · {m.monthsWorked} mois de travail</color></size>",
                32f, UIFactory.TextMain, TextAlignmentOptions.MidlineLeft, true);
            UIFactory.SetWidth(title.rectTransform, 300f, 1f);

            StaffWidgets.SkillBars(card, m, 26f);
            UIFactory.CreateText(card, $"Occupation : <b>{StaffWidgets.Occupation(m)}</b> · productivité <b>{StaffManager.Productivity(m) * 100f:F0} %</b>", 22f, UIFactory.TextMain);

            if (!m.isFounder)
            {
                float market = StaffManager.MarketSalary(m, year);
                float gap = market > 0f ? m.salary / market - 1f : 0f;
                Color payColor = gap < -0.05f ? UIFactory.Danger : gap > 0.05f ? UIFactory.Success : UIFactory.TextMain;
                UIFactory.CreateText(card,
                    $"Salaire <b>{UIFactory.Money(m.salary)}</b>/mois · marché <b>{UIFactory.Money(market)}</b> " +
                    $"<color={UIFactory.Hex(payColor)}>({(gap >= 0 ? "+" : "")}{gap * 100f:F0} %)</color>", 22f, UIFactory.TextMain);
                float target = StaffManager.TargetMorale(m, year);
                UIFactory.CreateText(card,
                    $"Moral <b><color={UIFactory.Hex(StaffWidgets.MoraleColor(m.morale))}>{m.morale:F0} · {StaffWidgets.MoraleLabel(m.morale)}</color></b> " +
                    $"(tend vers {target:F0})" + (m.idleMonths > GameConstants.MORALE_IDLE_GRACE ? $" · s'ennuie depuis {m.idleMonths} mois" : ""), 22f, UIFactory.TextMain);
                UIFactory.CreateProgressBar(card, m.morale / 100f, StaffWidgets.MoraleColor(m.morale), 10f);
            }

            // Actions : augmentation et licenciement
            int id = m.id;
            if (!m.isFounder)
            {
                RectTransform row = UIFactory.CreateRow(card, 70f, 10f);
                float raised = Mathf.Round(m.salary * (1f + GameConstants.RAISE_RATE) / 10f) * 10f;
                UIFactory.CreateButton(row, $"Augmenter de {GameConstants.RAISE_RATE:P0}\n<size=18>{UIFactory.Money(raised)}/mois</size>", () =>
                {
                    if (GameManager.Staff.GiveRaise(id, out string reason))
                    {
                        AudioManager.Play(Sfx.Coin);
                        Toast($"{m.name} est ravi(e) de son augmentation !", UIFactory.Success);
                    }
                    else Toast(reason, UIFactory.Danger);
                    ShowStaffSheet(m);
                    MarkDirty();
                }, UIFactory.Success, 70f, fontSize: 22f);

                bool confirm = confirmFireId == id;
                UIFactory.CreateButton(row, confirm ? $"Confirmer\n<size=18>indemnité {UIFactory.Money(StaffManager.Severance(m))}</size>" : "Licencier", () =>
                {
                    if (confirmFireId != id) { confirmFireId = id; ShowStaffSheet(m); return; }
                    confirmFireId = -1;
                    if (GameManager.Staff.Fire(id, out string reason))
                    {
                        Log($"{m.name} quitte l'entreprise (indemnité {UIFactory.Money(StaffManager.Severance(m))}).");
                        HideTechSheet();
                    }
                    else Toast(reason, UIFactory.Danger);
                    MarkDirty();
                }, confirm ? UIFactory.Danger : UIFactory.SurfaceAlt, 70f, fontSize: 22f);
            }

            // Formations
            if (m.InTraining)
                UIFactory.CreateText(card, $"En formation : encore {m.trainingMonthsLeft} mois.", 22f, UIFactory.Accent, bold: true);
            else
            {
                float cost = StaffManager.TrainingCost(year);
                UIFactory.CreateText(card, $"Formation : {GameConstants.TRAINING_MONTHS} mois d'absence, {UIFactory.Money(cost)}, " +
                                           $"+{GameConstants.TRAINING_SKILL_GAIN:0.0} de compétence et du moral.", 20f, UIFactory.TextMuted);
                RectTransform row = UIFactory.CreateRow(card, 60f, 10f);
                if (m.IsResearcher) TrainingButton(row, m, StaffMember.AXIS_RESEARCH, "Recherche", UIFactory.Research);
                else
                    for (int a = 0; a < ProductionModel.AXIS_COUNT; a++)
                        TrainingButton(row, m, a, StaffWidgets.AXIS_SHORT[a], AxisChart.AxisColor(ProductionModel.Axes[a]));
            }

            Button close = UIFactory.CreateButton(card, "Fermer", () => { confirmFireId = -1; HideTechSheet(); }, UIFactory.SurfaceAlt, SMALL_BUTTON_HEIGHT,
                                                  fontSize: SMALL_BUTTON_FONT);
            UIFactory.SetHeight((RectTransform)close.transform, SMALL_BUTTON_HEIGHT);
        }

        private void TrainingButton(Transform row, StaffMember m, int axis, string label, Color color)
        {
            int id = m.id;
            UIFactory.CreateButton(row, $"Former : {label}", () =>
            {
                if (GameManager.Staff.StartTraining(id, axis, out string reason))
                {
                    AudioManager.Play(Sfx.Success);
                    Toast($"{m.name} part en formation ({label}).", color);
                    HideTechSheet();
                }
                else Toast(reason, UIFactory.Danger);
                MarkDirty();
            }, color, 60f, fontSize: 21f);
        }

        // ===================================================================
        // RECRUTEMENT
        // ===================================================================

        private void BuildRecruitment()
        {
            StaffManager sm = GameManager.Staff;
            UIFactory.CreateText(content,
                $"Nouveaux candidats dans {sm.MonthsUntilRefresh} mois · une meilleure réputation attire plus de talents. " +
                "Frais d'embauche : un mois de salaire. Les chercheurs travaillent au laboratoire (onglet Recherche).", 20f, UIFactory.TextMuted);
            if (sm.Candidates.Count == 0) { Muted("Aucun candidat pour le moment."); return; }
            for (int i = 0; i < sm.Candidates.Count; i += 2)
            {
                RectTransform row = UIFactory.CreateRow(content, CANDIDATE_CARD_HEIGHT, 12f);
                CandidateCard(row, sm.Candidates[i]);
                if (i + 1 < sm.Candidates.Count) CandidateCard(row, sm.Candidates[i + 1]);
                else UIFactory.CreateRect(row, "Vide");
            }
        }

        private void CandidateCard(Transform parent, StaffMember m)
        {
            StaffManager sm = GameManager.Staff;
            RectTransform card = UIFactory.CreateCard(parent);
            var v = card.GetComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(16, 16, 12, 12);
            v.spacing = 4f;

            RectTransform head = UIFactory.CreateRow(card, 64f, 12f);
            head.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            StaffWidgets.Avatar(head, m, 60f);
            RectTransform names = UIFactory.CreateRect(head, "Nom");
            UIFactory.AddVertical(names.gameObject, 0f, new RectOffset(), fitHeight: false);
            names.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
            UIFactory.SetWidth(names, 100f, 1f);
            TextMeshProUGUI n = UIFactory.CreateText(names, m.name, 24f, UIFactory.TextMain, TextAlignmentOptions.MidlineLeft, true);
            n.textWrappingMode = TextWrappingModes.NoWrap;
            n.overflowMode = TextOverflowModes.Ellipsis;
            StaffSpecialty spec = StaffManager.Specialty(m);
            TextMeshProUGUI pr = UIFactory.CreateText(names, StaffWidgets.SpecialtyName(spec, full: true), 18f, StaffWidgets.SpecialtyColor(spec), TextAlignmentOptions.MidlineLeft);
            pr.textWrappingMode = TextWrappingModes.NoWrap;

            StaffWidgets.SkillBars(card, m);
            if (m.IsResearcher) UIFactory.CreateSpacer(card, 44f);

            RectTransform foot = UIFactory.CreateRow(card, 48f, 8f);
            foot.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            TextMeshProUGUI t = UIFactory.CreateText(foot, $"{UIFactory.Money(m.salary)}/mois", 19f, UIFactory.TextMain, TextAlignmentOptions.MidlineLeft);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            UIFactory.SetWidth(t.rectTransform, 80f, 1f);

            int id = m.id;
            float fee = StaffManager.HireFee(m);
            bool can = !sm.IsFull && GameManager.Finance.CurrentMoney >= fee;
            Button b = UIFactory.CreateButton(foot, "Embaucher", () =>
            {
                if (GameManager.Staff.Hire(id, out string reason))
                {
                    AudioManager.Play(Sfx.Success);
                    Toast($"Bienvenue à {m.name} !", UIFactory.Success);
                    Log($"<color={UIFactory.Hex(UIFactory.Success)}>Embauche : {m.name} ({StaffWidgets.ProfileName(m)}, {UIFactory.Money(m.salary)}/mois)</color>");
                }
                else Toast(reason, UIFactory.Danger);
                MarkDirty();
            }, UIFactory.Success, 48f, can, 20f);
            UIFactory.SetWidth((RectTransform)b.transform, 150f);
        }

        // ===================================================================
        // ÉVÉNEMENTS RH
        // ===================================================================

        private void HandleResigned(StaffMember m)
        {
            Log($"<color={UIFactory.Hex(UIFactory.Danger)}>{m.name} démissionne : son moral était au plus bas ({m.morale:F0}).</color>");
            Toast($"{m.name} démissionne !", UIFactory.Danger);
            AudioManager.Play(Sfx.Fail);
            MarkDirty();
        }

        private void HandleTrainingDone(StaffMember m)
        {
            Log($"<color={UIFactory.Hex(UIFactory.Success)}>{m.name} termine sa formation.</color>");
            Toast($"{m.name} revient de formation, plus compétent(e) !", UIFactory.Success);
            MarkDirty();
        }
    }
}
