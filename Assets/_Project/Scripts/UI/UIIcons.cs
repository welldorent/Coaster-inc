using UnityEngine;
using UnityEngine.UI;

namespace CoasterInc.UI
{
    /// <summary>Petits logos dessinés en code (aucune image à importer)</summary>
    public enum IconKind
    {
        // Catégories de technologies
        Track, Train, Restraint, Safety, Braking, Launch, Element, Marketing, Other,
        // Domaines de brevets
        Materials, Mechanics, Electronics, Computing, Hydraulics
    }

    public static class UIIcons
    {
        public static IconKind ForCategory(TechnologyCategory c) => c switch
        {
            TechnologyCategory.Track     => IconKind.Track,
            TechnologyCategory.Train     => IconKind.Train,
            TechnologyCategory.Restraint => IconKind.Restraint,
            TechnologyCategory.Safety    => IconKind.Safety,
            TechnologyCategory.Braking   => IconKind.Braking,
            TechnologyCategory.Launch    => IconKind.Launch,
            TechnologyCategory.Element   => IconKind.Element,
            TechnologyCategory.Marketing => IconKind.Marketing,
            TechnologyCategory.Structure => IconKind.Materials,
            TechnologyCategory.Water     => IconKind.Hydraulics,
            TechnologyCategory.Show      => IconKind.Electronics,
            TechnologyCategory.Control   => IconKind.Mechanics,
            _                            => IconKind.Other
        };

        public static IconKind ForField(PatentField f) => f switch
        {
            PatentField.Materials   => IconKind.Materials,
            PatentField.Mechanics   => IconKind.Mechanics,
            PatentField.Electronics => IconKind.Electronics,
            PatentField.Computing   => IconKind.Computing,
            _                       => IconKind.Hydraulics
        };

        /// <summary>
        /// Pastille ronde de couleur bg avec un pictogramme de couleur fg, de taille size.
        /// Le RectTransform retourné est centré sur son ancre (à placer par l'appelant).
        /// </summary>
        public static RectTransform Create(Transform parent, IconKind kind, float size, Color bg, Color fg)
        {
            RectTransform disc = UIFactory.CreatePanel(parent, "Icon", bg);
            UISprites.MakeCircle(disc.GetComponent<Image>());
            disc.sizeDelta = new Vector2(size, size);

            float k = size * 0.32f;                        // demi-taille utile du dessin
            float w = Mathf.Max(2f, size * 0.085f);        // épaisseur des traits
            Transform p = disc;

            switch (kind)
            {
                case IconKind.Track:
                    L(p, -k, 0.35f * k, k, 0.35f * k, w, fg);
                    L(p, -k, -0.35f * k, k, -0.35f * k, w, fg);
                    for (int i = -1; i <= 1; i++) L(p, i * 0.6f * k, -0.65f * k, i * 0.6f * k, 0.65f * k, w * 0.8f, fg);
                    break;
                case IconKind.Train:
                    Box(p, 0f, 0.15f * k, 1.8f * k, 0.9f * k, fg, 0.2f * k);
                    Dot(p, -0.5f * k, -0.55f * k, 0.55f * k, fg);
                    Dot(p, 0.5f * k, -0.55f * k, 0.55f * k, fg);
                    break;
                case IconKind.Restraint:
                    L(p, -0.6f * k, -0.8f * k, -0.6f * k, 0.6f * k, w * 1.2f, fg);
                    L(p, 0.6f * k, -0.8f * k, 0.6f * k, 0.6f * k, w * 1.2f, fg);
                    L(p, -0.6f * k, 0.6f * k, 0.6f * k, 0.6f * k, w * 1.2f, fg);
                    Dot(p, 0f, 0.05f * k, 0.6f * k, fg);
                    break;
                case IconKind.Safety:
                    Ring(p, 0f, 0f, 2f * k, fg);
                    L(p, 0f, 0.55f * k, 0f, -0.05f * k, w * 1.2f, fg);
                    Dot(p, 0f, -0.45f * k, w * 1.5f, fg);
                    break;
                case IconKind.Braking:
                    Ring(p, 0f, 0f, 1.9f * k, fg);
                    Dot(p, 0f, 0f, 0.6f * k, fg);
                    break;
                case IconKind.Launch:
                    for (int i = 0; i < 2; i++)
                    {
                        float x = -0.7f * k + i * 0.75f * k;
                        L(p, x, 0.65f * k, x + 0.55f * k, 0f, w * 1.2f, fg);
                        L(p, x + 0.55f * k, 0f, x, -0.65f * k, w * 1.2f, fg);
                    }
                    break;
                case IconKind.Element:
                    Ring(p, 0f, 0.2f * k, 1.5f * k, fg);
                    L(p, -k, -0.8f * k, k, -0.8f * k, w, fg);
                    break;
                case IconKind.Marketing:
                    L(p, -0.6f * k, -k, -0.6f * k, k, w, fg);
                    Box(p, 0.1f * k, 0.5f * k, 1.3f * k, 0.9f * k, fg, 0f);
                    break;
                case IconKind.Materials:
                    RectTransform d = Box(p, 0f, 0f, 1.25f * k, 1.25f * k, fg, 0f);
                    d.localRotation = Quaternion.Euler(0f, 0f, 45f);
                    break;
                case IconKind.Mechanics:
                    Ring(p, 0f, 0f, 1.4f * k, fg);
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * Mathf.PI / 4f;
                        Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                        L(p, dir.x * 0.65f * k, dir.y * 0.65f * k, dir.x * k, dir.y * k, w * 1.4f, fg);
                    }
                    break;
                case IconKind.Electronics:
                    Box(p, 0f, 0f, 1.1f * k, 1.1f * k, fg, 0.1f * k);
                    for (int i = -1; i <= 1; i++)
                    {
                        L(p, -k, i * 0.35f * k, -0.55f * k, i * 0.35f * k, w * 0.8f, fg);
                        L(p, 0.55f * k, i * 0.35f * k, k, i * 0.35f * k, w * 0.8f, fg);
                    }
                    break;
                case IconKind.Computing:
                    Box(p, 0f, 0.2f * k, 1.9f * k, 1.25f * k, fg, 0.1f * k);
                    Box(p, 0f, 0.2f * k, 1.5f * k, 0.85f * k, bg, 0f);
                    L(p, -0.5f * k, -0.75f * k, 0.5f * k, -0.75f * k, w, fg);
                    break;
                case IconKind.Hydraulics:
                    Dot(p, 0f, -0.25f * k, 1.25f * k, fg);
                    RectTransform tip = Box(p, 0f, 0.2f * k, 0.88f * k, 0.88f * k, fg, 0f);
                    tip.localRotation = Quaternion.Euler(0f, 0f, 45f);
                    break;
                default:
                    Dot(p, 0f, 0f, k, fg);
                    break;
            }
            return disc;
        }

        // ===================================================================
        // PRIMITIVES (coordonnées par rapport au centre de la pastille)
        // ===================================================================

        private static void L(Transform p, float x1, float y1, float x2, float y2, float w, Color c) =>
            OfficeScene.Line(p, new Vector2(x1, y1), new Vector2(x2, y2), w, c).raycastTarget = false;

        private static RectTransform Box(Transform p, float x, float y, float width, float height, Color c, float radius)
        {
            RectTransform rt = UIFactory.CreatePanel(p, "Box", c);
            if (radius > 0f) UISprites.MakeRounded(rt.GetComponent<Image>(), radius);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(width, height);
            rt.anchoredPosition = new Vector2(x, y);
            return rt;
        }

        private static void Dot(Transform p, float x, float y, float diameter, Color c)
        {
            RectTransform rt = Box(p, x, y, diameter, diameter, c, 0f);
            UISprites.MakeCircle(rt.GetComponent<Image>());
        }

        private static void Ring(Transform p, float x, float y, float diameter, Color c)
        {
            RectTransform rt = Box(p, x, y, diameter, diameter, c, 0f);
            Image img = rt.GetComponent<Image>();
            img.sprite = UISprites.Ring;
            img.preserveAspect = true;
        }
    }
}
