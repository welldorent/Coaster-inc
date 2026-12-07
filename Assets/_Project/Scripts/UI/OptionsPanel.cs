using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using CoasterInc.Core;

namespace CoasterInc.UI
{
    /// <summary>
    /// Fenêtre des options (son, volume, présentation, vitesse de défilement des mois).
    /// Accessible depuis l'accueil et pendant la partie. Les réglages sont enregistrés
    /// immédiatement (GameSettings).
    /// </summary>
    public class OptionsPanel : MonoBehaviour
    {
        private const float VOLUME_STEP = 0.1f;

        private RectTransform body;
        private Action onClose;

        public static OptionsPanel Show(Transform canvas, Action onClose = null)
        {
            RectTransform overlay = UIFactory.CreatePanel(canvas, "Options", new Color(0.1f, 0.12f, 0.2f, 0.75f), raycast: true);
            UIFactory.Stretch(overlay);
            var panel = overlay.gameObject.AddComponent<OptionsPanel>();
            panel.onClose = onClose;
            panel.Build();
            return panel;
        }

        private void Build()
        {
            RectTransform card = UIFactory.CreateCard(transform);
            card.anchorMin = new Vector2(0.06f, 0.16f);
            card.anchorMax = new Vector2(0.94f, 0.84f);
            card.offsetMin = card.offsetMax = Vector2.zero;
            card.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(40, 40, 36, 32);

            UIFactory.CreateText(card, "Options", 56f, UIFactory.Primary, TextAlignmentOptions.Center, true);

            body = UIFactory.CreateRect(card, "Body");
            body.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            UIFactory.AddVertical(body.gameObject, 14f, new RectOffset(), fitHeight: false);

            RectTransform nav = UIFactory.CreateRow(card, 110f, 16f);
            UIFactory.CreateButton(nav, "Par défaut", () => { GameSettings.ResetToDefaults(); Rebuild(); }, UIFactory.SurfaceAlt, 110f);
            UIFactory.CreateButton(nav, "Fermer", Close, UIFactory.Success, 110f);

            Rebuild();
        }

        private void Rebuild()
        {
            for (int i = body.childCount - 1; i >= 0; i--)
            {
                GameObject child = body.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }

            Title("Son");
            Toggle("Musique", GameSettings.MusicEnabled, v => GameSettings.MusicEnabled = v);
            if (!AudioManager.Instance.HasMusic)
                Note("Aucune musique installée pour l'instant : déposez un fichier audio nommé « music » dans Assets/_Project/Resources/Audio/.");
            Toggle("Effets sonores", GameSettings.SfxEnabled, v => GameSettings.SfxEnabled = v);

            RectTransform volume = Row("Volume");
            Button minus = UIFactory.CreateButton(volume, "-", () => { GameSettings.Volume -= VOLUME_STEP; Rebuild(); }, UIFactory.SurfaceAlt, 84f);
            UIFactory.SetWidth((RectTransform)minus.transform, 90f);
            TextMeshProUGUI value = UIFactory.CreateText(volume, $"{Mathf.RoundToInt(GameSettings.Volume * 100f)} %", UIFactory.FONT_BODY,
                                                         UIFactory.TextMain, TextAlignmentOptions.Center, true);
            UIFactory.SetWidth(value.rectTransform, 130f);
            Button plus = UIFactory.CreateButton(volume, "+", () => { GameSettings.Volume += VOLUME_STEP; AudioManager.Play(Sfx.Pop); Rebuild(); }, UIFactory.SurfaceAlt, 84f);
            UIFactory.SetWidth((RectTransform)plus.transform, 90f);

            Title("Partie");
            Toggle("Présentation au début", GameSettings.ShowIntro, v => GameSettings.ShowIntro = v);

            RectTransform speed = Row("Défilement des mois");
            for (int i = 0; i < GameSettings.MONTH_STEP_NAMES.Length; i++)
            {
                int index = i;
                bool selected = GameSettings.MonthStepIndex == i;
                Button b = UIFactory.CreateButton(speed, GameSettings.MONTH_STEP_NAMES[i], () => { GameSettings.MonthStepIndex = index; Rebuild(); },
                                                  selected ? UIFactory.Primary : UIFactory.SurfaceAlt, 84f, fontSize: 26f);
                UIFactory.SetWidth((RectTransform)b.transform, 130f);
            }
            Note("Durée d'un mois quand vous faites avancer le temps (bulles et chantier animés).");
        }

        // ===================================================================
        // ÉLÉMENTS
        // ===================================================================

        private void Title(string text)
        {
            UIFactory.CreateSpacer(body, 6f);
            UIFactory.CreateText(body, text, 38f, UIFactory.Accent, bold: true);
        }

        private void Note(string text) => UIFactory.CreateText(body, text, 22f, UIFactory.TextMuted);

        /// <summary>Ligne « libellé ... contrôles à droite »</summary>
        private RectTransform Row(string label)
        {
            RectTransform row = UIFactory.CreateRow(body, 84f, 10f);
            row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            TextMeshProUGUI t = UIFactory.CreateText(row, label, UIFactory.FONT_BODY, UIFactory.TextMain, TextAlignmentOptions.MidlineLeft);
            UIFactory.SetWidth(t.rectTransform, 200f, 1f);
            return row;
        }

        private void Toggle(string label, bool on, Action<bool> set)
        {
            RectTransform row = Row(label);
            Button b = UIFactory.CreateButton(row, on ? "Activé" : "Désactivé", () => { set(!on); Rebuild(); },
                                              on ? UIFactory.Success : UIFactory.SurfaceAlt, 84f, fontSize: 28f);
            UIFactory.SetWidth((RectTransform)b.transform, 250f);
        }

        private void Close()
        {
            Destroy(gameObject);
            onClose?.Invoke();
        }
    }
}
