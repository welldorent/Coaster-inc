using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CoasterInc.UI
{
    /// <summary>
    /// Menu principal « Accueil » : titre, circuit décoratif animé et boutons
    /// Histoire (mode actuel), Bac à sable (à venir), Glossaire, Options et Quitter.
    /// Si une partie est en cours, propose de la continuer ; lancer une nouvelle
    /// histoire demande alors une confirmation.
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        private const int TRACK_SEGMENTS = 40;
        private const float CART_SPEED = 0.12f;

        private Action onNewStory, onContinue, onOptions, onGlossary;
        private bool hasGameInProgress;
        private string continueDetail;          // « Coaster Inc · mars 1953 » (sauvegarde)
        private bool confirmNew;

        private RectTransform buttons, track, cart;
        private Vector2 trackSize;
        private float cartPosition;

        /// <summary>Affiche l'accueil par-dessus tout le reste</summary>
        /// <param name="onContinue">Reprise de la partie en cours (null s'il n'y en a pas)</param>
        public static MainMenu Show(Transform canvas, Action onNewStory, Action onContinue, Action onOptions, Action onGlossary, string continueDetail = null)
        {
            RectTransform root = UIFactory.CreatePanel(canvas, "MainMenu", UIFactory.Ink, raycast: true);
            UIFactory.Stretch(root);
            var menu = root.gameObject.AddComponent<MainMenu>();
            menu.onNewStory = onNewStory;
            menu.onContinue = onContinue;
            menu.continueDetail = continueDetail;
            menu.onOptions = onOptions;
            menu.onGlossary = onGlossary;
            menu.hasGameInProgress = onContinue != null;
            menu.Build();
            return menu;
        }

        private void Build()
        {
            RectTransform root = (RectTransform)transform;

            // Décor : soleil, collines, circuit
            RectTransform sun = UIFactory.CreatePanel(root, "Sun", UIFactory.Gold);
            UISprites.MakeCircle(sun.GetComponent<Image>());
            sun.anchorMin = sun.anchorMax = new Vector2(0.8f, 0.86f);
            sun.sizeDelta = new Vector2(200f, 200f);

            RectTransform hills = UIFactory.CreatePanel(root, "Hills", new Color32(0x2A, 0x9D, 0x8F, 0xFF));
            hills.anchorMin = new Vector2(-0.1f, 0.6f);
            hills.anchorMax = new Vector2(1.1f, 0.66f);
            hills.offsetMin = hills.offsetMax = Vector2.zero;
            UISprites.MakeRounded(hills.GetComponent<Image>(), 40f);

            track = UIFactory.CreateRect(root, "Track");
            track.anchorMin = new Vector2(0.06f, 0.64f);
            track.anchorMax = new Vector2(0.94f, 0.92f);
            track.offsetMin = track.offsetMax = Vector2.zero;

            cart = UIFactory.CreatePanel(track, "Cart", UIFactory.Danger);
            UISprites.MakeRounded(cart.GetComponent<Image>(), 8f);
            cart.anchorMin = cart.anchorMax = new Vector2(0.5f, 0.5f);
            cart.sizeDelta = new Vector2(46f, 26f);

            // Titre
            RectTransform titleRect = UIFactory.CreateRect(root, "Title");
            titleRect.anchorMin = new Vector2(0.05f, 0.47f);
            titleRect.anchorMax = new Vector2(0.95f, 0.6f);
            titleRect.offsetMin = titleRect.offsetMax = Vector2.zero;
            UIFactory.AddVertical(titleRect.gameObject, 6f, new RectOffset(), fitHeight: false);
            titleRect.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            UIFactory.CreateText(titleRect, "COASTER INC", 120f, UIFactory.Gold, TextAlignmentOptions.Center, true);
            UIFactory.CreateText(titleRect, "Écrivez l'histoire des montagnes russes, de 1950 à 2030", 32f,
                                 UIFactory.TextOnDarkMuted, TextAlignmentOptions.Center);

            // Boutons
            buttons = UIFactory.CreateRect(root, "Buttons");
            buttons.anchorMin = new Vector2(0.12f, 0.08f);
            buttons.anchorMax = new Vector2(0.88f, 0.45f);
            buttons.offsetMin = buttons.offsetMax = Vector2.zero;
            UIFactory.AddVertical(buttons.gameObject, 22f, new RectOffset(), fitHeight: false);
            BuildButtons();

            TextMeshProUGUI version = UIFactory.CreateText(root, "Prototype · décembre 2026", 22f, UIFactory.TextOnDarkMuted, TextAlignmentOptions.Center);
            version.rectTransform.anchorMin = new Vector2(0f, 0.02f);
            version.rectTransform.anchorMax = new Vector2(1f, 0.05f);
            version.rectTransform.offsetMin = version.rectTransform.offsetMax = Vector2.zero;
        }

        /// <summary>Rangée de boutons à hauteur fixe (sans quoi elle s'étire dans la place libre)</summary>
        private RectTransform FixedRow(float height)
        {
            RectTransform row = UIFactory.CreateRow(buttons, height, 22f);
            row.GetComponent<LayoutElement>().flexibleHeight = 0f;
            return row;
        }

        private void BuildButtons()
        {
            for (int i = buttons.childCount - 1; i >= 0; i--)
            {
                GameObject child = buttons.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }

            // En paysage, la hauteur manque : deux rangées de boutons au lieu d'une pile
            bool wide = UIFactory.IsLandscape;
            Transform main = wide ? FixedRow(130f) : buttons;
            if (hasGameInProgress)
                UIFactory.CreateButton(main, "Continuer l'histoire" + (string.IsNullOrEmpty(continueDetail) ? "" : $"\n<size=26>{continueDetail}</size>"),
                                       () => { Close(); onContinue?.Invoke(); }, UIFactory.Success, 130f, fontSize: 42f);

            string storyLabel = confirmNew
                ? "Abandonner la partie en cours ?\n<size=26>Touchez encore pour confirmer</size>"
                : (hasGameInProgress ? "Nouvelle histoire" : "Histoire") + "\n<size=26>Dirigez votre bureau d'études, de 1950 à 2030</size>";
            UIFactory.CreateButton(main, storyLabel, () =>
            {
                if (hasGameInProgress && !confirmNew) { confirmNew = true; BuildButtons(); return; }
                Close();
                onNewStory?.Invoke();
            }, confirmNew ? UIFactory.Danger : UIFactory.Sensation, wide ? 130f : 150f, fontSize: wide ? 40f : 46f);

            RectTransform row = wide ? FixedRow(110f) : null;
            UIFactory.CreateButton(wide ? row : buttons, "Bac à sable\n<size=24>bientôt</size>", null, UIFactory.SurfaceAlt, 110f, interactable: false, fontSize: 36f);
            if (!wide) row = FixedRow(110f);
            UIFactory.CreateButton(row, "Glossaire\n<size=24>toutes les attractions</size>", () => onGlossary?.Invoke(), UIFactory.Accent, 110f, fontSize: 36f);
            UIFactory.CreateButton(row, "Options", () => onOptions?.Invoke(), UIFactory.Primary, 110f, fontSize: 38f);
            UIFactory.CreateButton(wide ? row : buttons, "Quitter", Quit, new Color32(0x3B, 0x63, 0x70, 0xFF), wide ? 110f : 100f, fontSize: 34f);
        }

        private void Update()
        {
            Vector2 size = track.rect.size;
            if (size.x <= 1f) return;
            if (size != trackSize) BuildTrack(size);

            cartPosition = Mathf.Repeat(cartPosition + Time.unscaledDeltaTime * CART_SPEED, 1f);
            Vector2 p = OfficeScene.TrackPoint(cartPosition, size);
            Vector2 q = OfficeScene.TrackPoint(Mathf.Min(1f, cartPosition + 0.01f), size);
            cart.anchoredPosition = p + new Vector2(0f, 16f);
            cart.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(q.y - p.y, q.x - p.x) * Mathf.Rad2Deg);
        }

        private readonly List<GameObject> trackParts = new List<GameObject>();

        private void BuildTrack(Vector2 size)
        {
            trackSize = size;
            foreach (GameObject g in trackParts) Destroy(g);
            trackParts.Clear();

            Color rail = new Color32(0xFF, 0xFF, 0xFF, 0xE6);
            Color support = new Color(1f, 1f, 1f, 0.25f);
            for (int i = 0; i < TRACK_SEGMENTS; i++)
            {
                Vector2 a = OfficeScene.TrackPoint((float)i / TRACK_SEGMENTS, size);
                Vector2 b = OfficeScene.TrackPoint((float)(i + 1) / TRACK_SEGMENTS, size);
                if (i % 2 == 0)
                {
                    Vector2 mid = (a + b) / 2f;
                    trackParts.Add(OfficeScene.Line(track, new Vector2(mid.x, -size.y / 2f), mid, 4f, support).gameObject);
                }
                trackParts.Add(OfficeScene.Line(track, a, b, 9f, rail).gameObject);
            }
            cart.SetAsLastSibling();
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void Close() => Destroy(gameObject);
    }
}
