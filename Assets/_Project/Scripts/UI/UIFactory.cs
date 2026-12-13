using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using CoasterInc.Core;

namespace CoasterInc.UI
{
    /// <summary>
    /// Fabrique d'éléments d'interface créés en code (prototype).
    /// Toutes les tailles sont exprimées pour une résolution de référence
    /// portrait 1080×1920 (le CanvasScaler adapte au vrai écran).
    /// </summary>
    public static class UIFactory
    {
        // ===================================================================
        // RÉSOLUTION ET PALETTE
        // ===================================================================

        public static readonly Vector2 REFERENCE_RESOLUTION = new Vector2(1080f, 1920f);
        /// <summary>
        /// Référence en paysage (PC, fenêtre de l'éditeur, tablette tournée) : l'interface garde au moins
        /// 1 200 unités de haut, la largeur s'étend selon l'écran (2 133 en 16:9). Les tailles de police et de
        /// boutons restent les mêmes qu'en portrait ; un écran 1920 x 1080 affiche donc l'interface à 90 %.
        /// </summary>
        public static readonly Vector2 LANDSCAPE_REFERENCE_RESOLUTION = new Vector2(1920f, 1200f);

        /// <summary>Vrai si l'écran est plus large que haut (PC, éditeur) : mise en page paysage</summary>
        public static bool IsLandscape => Screen.width > Screen.height;

        // Thème clair et coloré (esprit « tycoon »)
        public static readonly Color Background = new Color32(0xFF, 0xF4, 0xE0, 0xFF);   // crème
        public static readonly Color Surface    = new Color32(0xFF, 0xFF, 0xFF, 0xFF);   // cartes
        public static readonly Color SurfaceAlt = new Color32(0xEF, 0xE7, 0xDA, 0xFF);   // boutons neutres
        public static readonly Color Primary    = new Color32(0x3A, 0x86, 0xFF, 0xFF);   // bleu
        public static readonly Color Success    = new Color32(0x2A, 0x9D, 0x8F, 0xFF);   // vert d'eau
        public static readonly Color Warning    = new Color32(0xE7, 0x6F, 0x51, 0xFF);   // orange brûlé
        public static readonly Color Danger     = new Color32(0xE6, 0x39, 0x46, 0xFF);   // rouge
        public static readonly Color Disabled   = new Color32(0xDD, 0xD7, 0xCE, 0xFF);
        public static readonly Color TextMain   = new Color32(0x2B, 0x2D, 0x42, 0xFF);   // encre
        public static readonly Color TextMuted  = new Color32(0x7A, 0x7F, 0x91, 0xFF);
        public static readonly Color Accent     = new Color32(0x83, 0x38, 0xEC, 0xFF);   // violet (titres)

        // Barres (haut et onglets)
        public static readonly Color Ink        = new Color32(0x26, 0x46, 0x53, 0xFF);   // bleu canard
        public static readonly Color TextOnDark = new Color32(0xFF, 0xFF, 0xFF, 0xFF);
        public static readonly Color TextOnDarkMuted = new Color32(0xBF, 0xD9, 0xDE, 0xFF);
        public static readonly Color Gold       = new Color32(0xFF, 0xB7, 0x03, 0xFF);

        // Points de production (mêmes couleurs partout : scène, Atelier, bilans)
        public static readonly Color Sensation   = new Color32(0xFB, 0x85, 0x00, 0xFF);  // orange
        public static readonly Color Engineering = new Color32(0x21, 0x9E, 0xBC, 0xFF);  // bleu ciel
        public static readonly Color Defect      = new Color32(0xE6, 0x39, 0x46, 0xFF);  // rouge
        public static readonly Color Research    = new Color32(0x83, 0x38, 0xEC, 0xFF);  // violet

        // Couleur de chaque onglet
        public static readonly Color[] TabColors =
        {
            new Color32(0x26, 0x46, 0x53, 0xFF),   // Bureau
            new Color32(0xFB, 0x85, 0x00, 0xFF),   // Contrats
            new Color32(0x3A, 0x86, 0xFF, 0xFF),   // Atelier
            new Color32(0x83, 0x38, 0xEC, 0xFF),   // Recherche
            new Color32(0xE6, 0x3E, 0x6D, 0xFF),   // Équipe
            new Color32(0x2A, 0x9D, 0x8F, 0xFF)    // Journal
        };

        public const float CARD_RADIUS = 28f;
        public const float BUTTON_RADIUS = 22f;

        public const float FONT_TITLE = 46f;
        public const float FONT_BODY  = 34f;
        public const float FONT_SMALL = 28f;

        // ===================================================================
        // CANVAS ET EVENTSYSTEM
        // ===================================================================

        /// <summary>Crée un Canvas plein écran adapté au mobile portrait</summary>
        public static Canvas CreateCanvas(string name, int sortingOrder)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            var scaler = go.AddComponent<CanvasScaler>();
            ApplyScreenProfile(scaler);

            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        /// <summary>
        /// Échelle de l'interface selon l'orientation de l'écran. Mode « Expand » : la zone de travail fait toujours
        /// au moins la résolution de référence dans les deux sens (jamais moins de 1 920 de haut en portrait, ni de
        /// 1 200 en paysage), pour que les écrans sans défilement tiennent sur tous les formats (téléphones 16:9 à
        /// 21:9, tablettes, moniteurs 16:9, 16:10, 21:9). À rappeler quand la taille de l'écran change.
        /// </summary>
        public static void ApplyScreenProfile(CanvasScaler scaler)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.referenceResolution = IsLandscape ? LANDSCAPE_REFERENCE_RESOLUTION : REFERENCE_RESOLUTION;
        }

        /// <summary>Garantit la présence d'un EventSystem compatible Input System</summary>
        public static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>();
        }

        // ===================================================================
        // CONTENEURS
        // ===================================================================

        /// <summary>Crée un objet UI vide enfant de parent</summary>
        public static RectTransform CreateRect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        /// <summary>Étire un RectTransform sur tout son parent, avec marges optionnelles</summary>
        public static void Stretch(RectTransform rt, float left = 0, float right = 0, float top = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        /// <summary>Panneau coloré (Image)</summary>
        public static RectTransform CreatePanel(Transform parent, string name, Color color, bool raycast = false)
        {
            RectTransform rt = CreateRect(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = raycast;
            return rt;
        }

        /// <summary>Ajoute une disposition verticale avec ajustement automatique de la hauteur</summary>
        public static VerticalLayoutGroup AddVertical(GameObject go, float spacing, RectOffset padding, bool fitHeight = true)
        {
            var layout = go.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = padding ?? new RectOffset();
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            if (fitHeight)
            {
                var fitter = go.AddComponent<ContentSizeFitter>();
                fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            }
            return layout;
        }

        /// <summary>Ajoute une disposition horizontale (éléments répartis sur la largeur)</summary>
        public static HorizontalLayoutGroup AddHorizontal(GameObject go, float spacing, RectOffset padding = null)
        {
            var layout = go.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = padding ?? new RectOffset();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
            return layout;
        }

        /// <summary>Carte : panneau avec disposition verticale, pour regrouper un élément de liste</summary>
        public static RectTransform CreateCard(Transform parent, Color? color = null)
        {
            RectTransform card = CreatePanel(parent, "Card", color ?? Surface);
            Image img = card.GetComponent<Image>();
            UISprites.MakeRounded(img, CARD_RADIUS);
            var shadow = card.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.35f, 0.25f, 0.1f, 0.18f);
            shadow.effectDistance = new Vector2(0f, -5f);
            AddVertical(card.gameObject, 12f, new RectOffset(28, 28, 24, 24), fitHeight: false);
            return card;
        }

        /// <summary>Ligne horizontale de hauteur fixe (pour des boutons côte à côte)</summary>
        public static RectTransform CreateRow(Transform parent, float height, float spacing = 16f)
        {
            RectTransform row = CreateRect(parent, "Row");
            AddHorizontal(row.gameObject, spacing);
            SetHeight(row, height);
            return row;
        }

        /// <summary>Fixe la hauteur préférée d'un élément dans une disposition</summary>
        public static void SetHeight(RectTransform rt, float height)
        {
            var le = rt.GetComponent<LayoutElement>();
            if (le == null) le = rt.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;
        }

        /// <summary>Fixe la largeur préférée d'un élément dans une disposition horizontale</summary>
        public static void SetWidth(RectTransform rt, float width, float flexible = 0f)
        {
            var le = rt.GetComponent<LayoutElement>();
            if (le == null) le = rt.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = width;
            le.flexibleWidth = flexible;
        }

        /// <summary>
        /// Zone défilante verticale. Retourne le conteneur où ajouter les éléments.
        /// </summary>
        public static RectTransform CreateScrollView(Transform parent, out ScrollRect scrollRect)
        {
            RectTransform root = CreateRect(parent, "ScrollView");
            scrollRect = root.gameObject.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.movementType = ScrollRect.MovementType.Elastic;
            scrollRect.scrollSensitivity = 60f;

            RectTransform viewport = CreateRect(root, "Viewport");
            Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            var img = viewport.gameObject.AddComponent<Image>();
            img.color = new Color(0, 0, 0, 0);     // invisible mais capte le glissement du doigt

            RectTransform content = CreateRect(viewport, "Content");
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = content.offsetMax = Vector2.zero;
            AddVertical(content.gameObject, 20f, new RectOffset(24, 24, 24, 48));

            scrollRect.viewport = viewport;
            scrollRect.content = content;

            // Barre de défilement visible à droite (pratique à la souris, indique qu'il y a une suite)
            RectTransform barRect = CreatePanel(root, "Scrollbar", new Color(0f, 0f, 0f, 0.06f), raycast: true);
            UISprites.MakeRounded(barRect.GetComponent<Image>(), 6f);
            barRect.anchorMin = new Vector2(1f, 0f);
            barRect.anchorMax = Vector2.one;
            barRect.pivot = new Vector2(1f, 0.5f);
            barRect.sizeDelta = new Vector2(12f, -16f);
            barRect.anchoredPosition = new Vector2(-4f, 0f);
            RectTransform sliding = CreateRect(barRect, "SlidingArea");
            Stretch(sliding);
            RectTransform handle = CreatePanel(sliding, "Handle", new Color(0.17f, 0.18f, 0.26f, 0.35f), raycast: true);
            UISprites.MakeRounded(handle.GetComponent<Image>(), 6f);
            handle.offsetMin = handle.offsetMax = Vector2.zero;
            var scrollbar = barRect.gameObject.AddComponent<Scrollbar>();
            scrollbar.handleRect = handle;
            scrollbar.targetGraphic = handle.GetComponent<Image>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scrollRect.verticalScrollbar = scrollbar;
            scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            return content;
        }

        // ===================================================================
        // ÉLÉMENTS
        // ===================================================================

        /// <summary>Texte TextMeshPro (rich text activé)</summary>
        public static TextMeshProUGUI CreateText(Transform parent, string text, float size = FONT_BODY,
                                                 Color? color = null, TextAlignmentOptions align = TextAlignmentOptions.TopLeft,
                                                 bool bold = false)
        {
            RectTransform rt = CreateRect(parent, "Text");
            var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color ?? TextMain;
            tmp.alignment = align;
            tmp.richText = true;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            if (bold) tmp.fontStyle = FontStyles.Bold;
            return tmp;
        }

        /// <summary>Bouton avec libellé ; interactable = false le grise</summary>
        public static Button CreateButton(Transform parent, string label, Action onClick,
                                          Color? color = null, float height = 110f, bool interactable = true,
                                          float fontSize = FONT_BODY)
        {
            Color background = interactable ? (color ?? Primary) : Disabled;
            RectTransform rt = CreatePanel(parent, "Button", background, raycast: true);
            UISprites.MakeRounded(rt.GetComponent<Image>(), BUTTON_RADIUS);
            SetHeight(rt, height);

            var button = rt.gameObject.AddComponent<Button>();
            button.interactable = interactable;
            var colors = button.colors;
            colors.disabledColor = Color.white;          // la couleur grise est déjà dans l'image
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f);
            button.colors = colors;
            button.onClick.AddListener(() =>
            {
                AudioManager.Play(Sfx.Click);
                onClick?.Invoke();
            });

            TextMeshProUGUI tmp = CreateText(rt, label, fontSize, interactable ? ContrastText(background) : TextMuted, TextAlignmentOptions.Center, bold: true);
            Stretch(tmp.rectTransform, 12, 12, 6, 6);
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 18f;
            tmp.fontSizeMax = fontSize;
            return button;
        }

        /// <summary>Barre de progression horizontale (0 à 1)</summary>
        public static void CreateProgressBar(Transform parent, float fraction, Color fill, float height = 22f)
        {
            CreateProgressBarImage(parent, fraction, fill, height);
        }

        /// <summary>Barre de progression arrondie ; retourne le RectTransform du remplissage (ancre max X = fraction)</summary>
        public static RectTransform CreateProgressBarImage(Transform parent, float fraction, Color fill, float height = 22f)
        {
            RectTransform bg = CreatePanel(parent, "ProgressBar", SurfaceAlt);
            UISprites.MakeRounded(bg.GetComponent<Image>(), height / 2f);
            SetHeight(bg, height);
            RectTransform bar = CreatePanel(bg, "Fill", fill);
            UISprites.MakeRounded(bar.GetComponent<Image>(), height / 2f);
            bar.anchorMin = Vector2.zero;
            bar.anchorMax = new Vector2(Mathf.Clamp01(fraction), 1f);
            bar.offsetMin = bar.offsetMax = Vector2.zero;
            return bar;
        }

        /// <summary>Ligne de pavés « libellé + grande valeur » (chiffres clés d'un contrat)</summary>
        public static RectTransform CreateStatRow(Transform parent, float height = 112f)
        {
            RectTransform row = CreateRow(parent, height, 10f);
            return row;
        }

        /// <summary>Pavé de chiffre clé : petit libellé gris au-dessus d'une valeur en gros</summary>
        public static void CreateStatTile(Transform row, string label, string value, Color? valueColor = null, bool compact = false)
        {
            RectTransform tile = CreatePanel(row, "Stat", new Color32(0xF7, 0xF2, 0xEA, 0xFF));
            UISprites.MakeRounded(tile.GetComponent<Image>(), compact ? 12f : 16f);
            AddVertical(tile.gameObject, 0f, compact ? new RectOffset(6, 6, 6, 4) : new RectOffset(10, 10, 12, 10), fitHeight: false);
            tile.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;

            TextMeshProUGUI l = CreateText(tile, label, compact ? 19f : 22f, TextMuted, TextAlignmentOptions.Center);
            l.textWrappingMode = TextWrappingModes.NoWrap;
            TextMeshProUGUI v = CreateText(tile, value, 36f, valueColor ?? TextMain, TextAlignmentOptions.Center, true);
            v.textWrappingMode = TextWrappingModes.NoWrap;
            v.enableAutoSizing = true;
            v.fontSizeMin = 20f;
            v.fontSizeMax = compact ? 30f : 36f;
            SetHeight(v.rectTransform, compact ? 40f : 50f);
        }

        /// <summary>Disque coloré de taille fixe (icône, pastille)</summary>
        public static Image CreateCircle(Transform parent, Color color, float size)
        {
            RectTransform rt = CreatePanel(parent, "Circle", color);
            Image img = rt.GetComponent<Image>();
            UISprites.MakeCircle(img);
            rt.sizeDelta = new Vector2(size, size);
            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = le.minWidth = size;
            le.preferredHeight = le.minHeight = size;
            return img;
        }

        /// <summary>Pastille « point coloré + nombre » pour les compteurs de points</summary>
        public static TextMeshProUGUI CreateCounter(Transform parent, Color color, string label, out RectTransform icon, float size = 34f)
        {
            RectTransform row = CreateRect(parent, "Counter");
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 8f;
            h.childAlignment = TextAnchor.MiddleLeft;
            h.childControlWidth = h.childControlHeight = true;
            h.childForceExpandWidth = h.childForceExpandHeight = false;

            icon = (RectTransform)CreateCircle(row, color, size).transform;
            TextMeshProUGUI txt = CreateText(row, label, FONT_SMALL, color, TextAlignmentOptions.MidlineLeft, true);
            txt.textWrappingMode = TextWrappingModes.NoWrap;
            return txt;
        }

        /// <summary>Couleur de texte lisible sur un fond donné (encre ou blanc)</summary>
        public static Color ContrastText(Color background)
        {
            float luminance = 0.299f * background.r + 0.587f * background.g + 0.114f * background.b;
            return luminance > 0.62f ? TextMain : TextOnDark;
        }

        /// <summary>Petit espace vertical dans une disposition</summary>
        /// <summary>Nom des espaceurs qui précèdent un titre de section : point de coupure préféré entre deux colonnes</summary>
        public const string SECTION_BREAK = "SectionBreak";

        public static void CreateSpacer(Transform parent, float height)
        {
            SetHeight(CreateRect(parent, "Spacer"), height);
        }

        // ===================================================================
        // FORMATAGE
        // ===================================================================

        /// <summary>Montant en euros avec séparateurs (ex. « 12 500 € »)</summary>
        public static string Money(float amount) =>
            Mathf.Round(amount).ToString("#,0", System.Globalization.CultureInfo.InvariantCulture).Replace(",", " ") + " €";

        /// <summary>Code couleur hexadécimal pour le rich text TMP</summary>
        public static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);
    }
}
