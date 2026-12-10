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

        /// <summary>Trois lignes « Ingé. [=====    ] 1,2 » (barre pleine = compétence maximale)</summary>
        public static void SkillBars(Transform parent, StaffMember m, float rowHeight = 22f)
        {
            for (int a = 0; a < m.skills.Length && a < ProductionModel.AXIS_COUNT; a++)
            {
                RectTransform row = UIFactory.CreateRow(parent, rowHeight, 8f);
                var h = row.GetComponent<HorizontalLayoutGroup>();
                h.childForceExpandWidth = false;
                h.childAlignment = TextAnchor.MiddleLeft;
                Color c = AxisChart.AxisColor(ProductionModel.Axes[a]);

                TextMeshProUGUI label = UIFactory.CreateText(row, AXIS_SHORT[a], 17f, c, TextAlignmentOptions.MidlineLeft, true);
                label.textWrappingMode = TextWrappingModes.NoWrap;
                UIFactory.SetWidth(label.rectTransform, 64f);

                RectTransform barHolder = UIFactory.CreateRect(row, "Bar");
                UIFactory.AddVertical(barHolder.gameObject, 0f, new RectOffset(0, 0, (int)(rowHeight * 0.3f), 0), fitHeight: false);
                UIFactory.SetWidth(barHolder, 80f, 1f);
                UIFactory.CreateProgressBar(barHolder, m.skills[a] / GameConstants.STAFF_SKILL_MAX, c, rowHeight * 0.45f);

                TextMeshProUGUI value = UIFactory.CreateText(row, $"{m.skills[a]:0.0}", 17f, UIFactory.TextMain, TextAlignmentOptions.MidlineRight, true);
                value.textWrappingMode = TextWrappingModes.NoWrap;
                UIFactory.SetWidth(value.rectTransform, 40f);
            }
        }

        /// <summary>« Spécialiste décors », « Polyvalent »...</summary>
        public static string ProfileName(StaffMember m)
        {
            if (m.isFounder) return "Fondateur · profil moyen";
            float min = float.MaxValue, max = 0f;
            foreach (float s in m.skills) { min = Mathf.Min(min, s); max = Mathf.Max(max, s); }
            if (max - min < 0.35f) return "Polyvalent";
            return StaffManager.BestAxis(m) switch
            {
                0 => "Spécialiste ingénierie",
                1 => "Spécialiste décors",
                _ => "Spécialiste sécurité"
            };
        }
    }
}
