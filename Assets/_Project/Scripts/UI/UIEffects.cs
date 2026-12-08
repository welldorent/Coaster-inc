using System;
using UnityEngine;
using UnityEngine.UI;

namespace CoasterInc.UI
{
    /// <summary>
    /// Formes générées en code (aucune image à importer) : rectangle arrondi
    /// découpable en 9 (cartes, boutons) et disque (bulles, têtes, icônes).
    /// </summary>
    public static class UISprites
    {
        private const int ROUNDED_SIZE = 64;
        private const int ROUNDED_RADIUS = 24;
        private const int CIRCLE_SIZE = 128;

        private static Sprite rounded, circle, ring;

        /// <summary>Rectangle arrondi (Image.Type.Sliced), rayon 24 px à pixelsPerUnitMultiplier = 1</summary>
        public static Sprite Rounded => rounded != null ? rounded : (rounded = Create(ROUNDED_SIZE, ROUNDED_RADIUS, true));

        /// <summary>Disque plein</summary>
        public static Sprite Circle => circle != null ? circle : (circle = Create(CIRCLE_SIZE, CIRCLE_SIZE / 2, false));

        /// <summary>Anneau (cercle évidé, épaisseur 18 % du diamètre)</summary>
        public static Sprite Ring => ring != null ? ring : (ring = CreateRing(CIRCLE_SIZE, 0.18f));

        public static float RoundedRadius => ROUNDED_RADIUS;

        private static Sprite CreateRing(int size, float thickness)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "UI_Ring"
            };
            float outer = size / 2f, inner = outer - size * thickness;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(outer, outer));
                    float a = Mathf.Clamp01(outer - d + 0.5f) * Mathf.Clamp01(d - inner + 0.5f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite Create(int size, int radius, bool sliced)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = sliced ? "UI_Rounded" : "UI_Circle"
            };

            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float cx = Mathf.Clamp(px, radius, size - radius);
                    float cy = Mathf.Clamp(py, radius, size - radius);
                    float d = Vector2.Distance(new Vector2(px, py), new Vector2(cx, cy));
                    float a = Mathf.Clamp01(radius - d + 0.5f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(pixels);
            tex.Apply();

            Vector4 border = sliced ? new Vector4(radius, radius, radius, radius) : Vector4.zero;
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }

        /// <summary>Arrondit les coins d'une Image (rayon en unités de l'UI de référence)</summary>
        public static void MakeRounded(Image img, float radius)
        {
            img.sprite = Rounded;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = ROUNDED_RADIUS / Mathf.Max(1f, radius);
        }

        /// <summary>Transforme une Image en disque</summary>
        public static void MakeCircle(Image img)
        {
            img.sprite = Circle;
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
        }
    }

    /// <summary>Petites animations d'interface, toutes en temps réel (indépendantes de la pause du jeu)</summary>
    public static class UIEffects
    {
        /// <summary>Fait monter puis disparaître un élément (texte flottant « +12 000 € »)</summary>
        public static void FloatUp(RectTransform rt, float distance = 90f, float duration = 1.4f)
        {
            var f = rt.gameObject.AddComponent<UIFloatUp>();
            f.distance = distance;
            f.duration = duration;
        }

        /// <summary>Bulle : apparaît, flotte un instant puis vole vers une cible ; onArrive est appelé à l'arrivée</summary>
        public static void FlyTo(RectTransform rt, RectTransform target, Action onArrive, float hover = 0.35f, float flight = 0.5f)
        {
            var f = rt.gameObject.AddComponent<UIFlyTo>();
            f.target = target;
            f.onArrive = onArrive;
            f.hoverDuration = hover;
            f.flightDuration = flight;
        }

        /// <summary>Petit rebond d'échelle (compteur qui s'incrémente)</summary>
        public static void Pulse(RectTransform rt, float amount = 0.25f)
        {
            if (rt == null) return;
            var p = rt.GetComponent<UIPulse>();
            if (p == null) p = rt.gameObject.AddComponent<UIPulse>();
            p.Play(amount);
        }

        /// <summary>Apparition en fondu, maintien, puis disparition (bandeau de notification)</summary>
        public static void Toast(RectTransform rt, float hold = 3f)
        {
            var t = rt.gameObject.AddComponent<UIToast>();
            t.hold = hold;
        }

        public static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3) + c1 * Mathf.Pow(t - 1f, 2);
        }

        public static float EaseInOut(float t) => t * t * (3f - 2f * t);
    }

    internal class UIFloatUp : MonoBehaviour
    {
        public float distance, duration;
        private float t;
        private Vector3 start;
        private CanvasGroup group;

        private void Start()
        {
            start = transform.localPosition;
            group = GetComponent<CanvasGroup>();
            if (group == null) group = gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
        }

        private void Update()
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / duration);
            transform.localPosition = start + Vector3.up * distance * (1f - (1f - k) * (1f - k));
            group.alpha = k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f;
            if (k >= 1f) Destroy(gameObject);
        }
    }

    internal class UIFlyTo : MonoBehaviour
    {
        public RectTransform target;
        public Action onArrive;
        public float hoverDuration, flightDuration;

        private const float POP_DURATION = 0.22f;
        private const float HOVER_RISE = 40f;

        private float t;
        private Vector3 start, hoverEnd;

        private void Start()
        {
            start = transform.position;
            float scale = transform.lossyScale.y;
            hoverEnd = start + Vector3.up * HOVER_RISE * scale;
            transform.localScale = Vector3.zero;
        }

        private void Update()
        {
            t += Time.unscaledDeltaTime;

            if (t < hoverDuration)
            {
                float pop = Mathf.Clamp01(t / POP_DURATION);
                transform.localScale = Vector3.one * UIEffects.EaseOutBack(pop);
                transform.position = Vector3.Lerp(start, hoverEnd, UIEffects.EaseInOut(t / hoverDuration));
                return;
            }

            if (target == null) { Destroy(gameObject); return; }

            float k = Mathf.Clamp01((t - hoverDuration) / flightDuration);
            float e = k * k;                                   // accélère vers la cible
            transform.position = Vector3.Lerp(hoverEnd, target.position, e);
            transform.localScale = Vector3.one * Mathf.Lerp(1f, 0.45f, e);

            if (k >= 1f)
            {
                onArrive?.Invoke();
                Destroy(gameObject);
            }
        }
    }

    internal class UIPulse : MonoBehaviour
    {
        private const float DURATION = 0.25f;
        private float t = DURATION, amount;

        public void Play(float a) { amount = a; t = 0f; }

        private void Update()
        {
            if (t >= DURATION) return;
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / DURATION);
            transform.localScale = Vector3.one * (1f + amount * Mathf.Sin(k * Mathf.PI));
        }
    }

    internal class UIToast : MonoBehaviour
    {
        public float hold;
        private const float FADE = 0.3f;
        private float t;
        private CanvasGroup group;

        private void Start()
        {
            group = GetComponent<CanvasGroup>();
            if (group == null) group = gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.alpha = 0f;
        }

        private void Update()
        {
            t += Time.unscaledDeltaTime;
            float total = hold + 2f * FADE;
            group.alpha = t < FADE ? t / FADE : t > hold + FADE ? Mathf.Clamp01((total - t) / FADE) : 1f;
            if (t >= total) Destroy(gameObject);
        }
    }
}
