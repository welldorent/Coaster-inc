using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using CoasterInc.Core;
using CoasterInc.Systems;

namespace CoasterInc.UI
{
    /// <summary>
    /// Petits éléments visuels des salariés (étape 5) : avatar rond avec initiales (couleur propre à chacun,
    /// doré pour le fondateur) et barres de compétence par axe. Utilisés par l'Atelier (Production, Équipe).
    /// </summary>
    public static class StaffWidgets
    {
        private static readonly Color[] AVATAR_COLORS =
        {
            new Color32(0x3A, 0x86, 0xFF, 0xFF), new Color32(0xE7, 0x6F, 0x51, 0xFF), new Color32(0x2A, 0x9D, 0x8F, 0xFF),
            new Color32(0x83, 0x38, 0xEC, 0xFF), new Color32(0xF7, 0x25, 0x85, 0xFF), new Color32(0x26, 0x46, 0x53, 0xFF),
            new Color32(0x6A, 0x99, 0x4E, 0xFF), new Color32(0xB5, 0x83, 0x8D, 0xFF)
        };

        /// <summary>Abréviations des axes pour les barres de compétence</summary>
        public static readonly string[] AXIS_SHORT = { "Ingé.", "Décors", "Sécu." };

        public static Color AvatarColor(StaffMember m) =>
            m.isFounder ? UIFactory.Gold : AVATAR_COLORS[Mathf.Abs(m.id) % AVATAR_COLORS.Length];

        /// <summary>Avatar rond (initiales). onClick facultatif : l'avatar devient un bouton</summary>
        public static RectTransform Avatar(Transform parent, StaffMember m, float size, Action onClick = null)
        {
            Image circle = UIFactory.CreateCircle(parent, AvatarColor(m), size);
            circle.raycastTarget = onClick != null;
            RectTransform rt = (RectTransform)circle.transform;
            var outline = rt.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 1f, 1f, 0.9f);
            outline.effectDistance = new Vector2(2f, -2f);

            TextMeshProUGUI t = UIFactory.CreateText(rt, string.IsNullOrEmpty(m.initials) ? "?" : m.initials, size * 0.4f,
                                                     UIFactory.ContrastText(AvatarColor(m)), TextAlignmentOptions.Center, true);
            UIFactory.Stretch(t.rectTransform);
            t.textWrappingMode = TextWrappingModes.NoWrap;

            if (onClick != null)
            {
                var b = rt.gameObject.AddComponent<Button>();
                b.onClick.AddListener(() => { AudioManager.Play(Sfx.Click); onClick(); });
            }
            return rt;
        }

        /// <summary>Avatar que l'on peut glisser jusqu'à un axe (StaffDrag) ; onClick facultatif</summary>
        public static RectTransform DraggableAvatar(Transform parent, StaffMember m, float size, Action onClick, bool draggable)
        {
            RectTransform rt = Avatar(parent, m, size, onClick);
            if (m.InTraining) rt.GetComponent<Image>().color = Color.Lerp(AvatarColor(m), Color.white, 0.55f);
            if (!draggable) return rt;
            rt.GetComponent<Image>().raycastTarget = true;
            rt.gameObject.AddComponent<StaffDrag>().staffId = m.id;
            return rt;
        }

        /// <summary>Trois lignes « Ingé. [=====    ] 120 » (points ; barre pleine = STAFF_SKILL_MAX) + la moyenne</summary>
        public static void SkillBars(Transform parent, StaffMember m, float rowHeight = 22f)
        {
            if (m.IsResearcher)
            {
                SkillBar(parent, "Rech.", m.research, UIFactory.Research, rowHeight);
                return;
            }
            for (int a = 0; a < m.skills.Length && a < ProductionModel.AXIS_COUNT; a++)
                SkillBar(parent, AXIS_SHORT[a], m.skills[a], AxisChart.AxisColor(ProductionModel.Axes[a]), rowHeight);
        }

        /// <summary>« 60 / 25 / 15 · moy. 33 » en couleurs (ingé., théma., automa.)</summary>
        public static string PointsText(StaffMember m)
        {
            if (m.IsResearcher) return $"Rech. <b>{m.research:0}</b>";
            return $"<color={UIFactory.Hex(AxisChart.AxisColor(ProductionAxis.Engineering))}>{m.skills[0]:0}</color> / " +
                   $"<color={UIFactory.Hex(AxisChart.AxisColor(ProductionAxis.Theming))}>{m.skills[1]:0}</color> / " +
                   $"<color={UIFactory.Hex(AxisChart.AxisColor(ProductionAxis.Safety))}>{m.skills[2]:0}</color>" +
                   $" <size=80%><color={UIFactory.Hex(UIFactory.TextMuted)}>moy. {StaffManager.AveragePoints(m):0}</color></size>";
        }

        /// <summary>Une ligne « libellé [=====    ] 120 » (points)</summary>
        public static void SkillBar(Transform parent, string name, float skill, Color c, float rowHeight = 22f)
        {
            {
                RectTransform row = UIFactory.CreateRow(parent, rowHeight, 8f);
                var h = row.GetComponent<HorizontalLayoutGroup>();
                h.childForceExpandWidth = false;
                h.childAlignment = TextAnchor.MiddleLeft;
                TextMeshProUGUI label = UIFactory.CreateText(row, name, 17f, c, TextAlignmentOptions.MidlineLeft, true);
                label.textWrappingMode = TextWrappingModes.NoWrap;
                UIFactory.SetWidth(label.rectTransform, 64f);

                RectTransform barHolder = UIFactory.CreateRect(row, "Bar");
                UIFactory.AddVertical(barHolder.gameObject, 0f, new RectOffset(0, 0, (int)(rowHeight * 0.3f), 0), fitHeight: false);
                UIFactory.SetWidth(barHolder, 80f, 1f);
                UIFactory.CreateProgressBar(barHolder, skill / GameConstants.STAFF_SKILL_MAX, c, rowHeight * 0.45f);

                TextMeshProUGUI value = UIFactory.CreateText(row, $"{skill:0}", 17f, UIFactory.TextMain, TextAlignmentOptions.MidlineRight, true);
                value.textWrappingMode = TextWrappingModes.NoWrap;
                UIFactory.SetWidth(value.rectTransform, 40f);
            }
        }

        /// <summary>« Spécialiste décors », « Polyvalent »...</summary>
        public static string ProfileName(StaffMember m)
        {
            if (m.isFounder) return "Fondateur · généraliste";
            return SpecialtyName(StaffManager.Specialty(m), full: true);
        }

        /// <summary>Nom d'une spécialité (D56)</summary>
        public static string SpecialtyName(StaffSpecialty s, bool full = false) => s switch
        {
            StaffSpecialty.Engineering => full ? "Spécialiste ingénierie" : "Spé. ingé.",
            StaffSpecialty.Theming     => full ? "Spécialiste thématisation" : "Spé. théma.",
            StaffSpecialty.Automation  => full ? "Spécialiste automatisation" : "Spé. automa.",
            StaffSpecialty.Generalist  => "Généraliste",
            _                          => "Chercheur"
        };

        public static Color SpecialtyColor(StaffSpecialty s) => s switch
        {
            StaffSpecialty.Engineering => AxisChart.AxisColor(ProductionAxis.Engineering),
            StaffSpecialty.Theming     => AxisChart.AxisColor(ProductionAxis.Theming),
            StaffSpecialty.Automation  => AxisChart.AxisColor(ProductionAxis.Safety),
            StaffSpecialty.Generalist  => UIFactory.Ink,
            _                          => UIFactory.Research
        };

        /// <summary>Couleur du moral : rouge (mécontent), orange, vert (heureux)</summary>
        public static Color MoraleColor(float morale) =>
            morale < 35f ? UIFactory.Danger : morale < 60f ? UIFactory.Warning : UIFactory.Success;

        public static string MoraleLabel(float morale) =>
            morale < 25f ? "Prêt à partir" : morale < 40f ? "Mécontent" : morale < 60f ? "Mitigé" : morale < 80f ? "Content" : "Ravi";

        /// <summary>Occupation actuelle en clair</summary>
        public static string Occupation(StaffMember m)
        {
            if (m.InTraining) return $"Formation ({m.trainingMonthsLeft} mois)";
            if (m.IsResearcher)
                return GameManager.Research != null && GameManager.Research.LabProject != null ? "Laboratoire" : "Labo inactif";
            if (!m.IsAssigned) return "Disponible";
            CoasterProject p = GameManager.Coasters != null ? GameManager.Coasters.GetProject(m.projectId) : null;
            string axis = m.axis >= 0 && m.axis < AXIS_SHORT.Length ? AXIS_SHORT[m.axis] : "";
            return p != null ? $"{axis} · {p.name}" : "Projet";
        }

        /// <summary>Occupé au sens du tableau des salariés (projet, laboratoire actif, formation)</summary>
        public static bool IsBusy(StaffMember m) =>
            m.InTraining || (m.IsResearcher ? GameManager.Research != null && GameManager.Research.LabProject != null : m.IsAssigned);
    }
}
