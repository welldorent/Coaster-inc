using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using CoasterInc.Core;

namespace CoasterInc.UI
{
    /// <summary>
    /// Réglage à coulisser de la Planification : un wagon que l'on fait glisser sur un rail (souris ou doigt).
    /// Le drapeau marque l'exigence du client ; le rail parcouru est vert si elle est tenue, orange sinon.
    /// onChange est appelé à chaque cran pendant le glissement, onRelease au lâcher.
    /// </summary>
    public class ParamSlider : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IInitializePotentialDragHandler, IDragHandler
    {
        private const float EDGE = 36f;            // marge de chaque côté, pour que le wagon ne dépasse pas
        private const float RAIL_Y = 12f;          // hauteur du rail au-dessus du bas
        private const float RAIL_HEIGHT = 8f;
        private const float SLEEPER_COUNT = 24f;   // traverses
        private const float CAR_WIDTH = 60f;
        private const float GRAB_SCALE = 1.15f;

        private static readonly Color BlockedColor = new Color32(0xF2, 0xB8, 0xA6, 0xFF);   // zone hors de portée

        /// <summary>Un wagon est en cours de glissement : l'interface ne doit pas être reconstruite</summary>
        public static bool IsDragging { get; private set; }

        private float min, max, step, required, value, limit;
        private RectTransform blocked;

        public float Value => value;
        private Action<float> onChange;
        private Action onRelease;
        private RectTransform track, fill, car;
        private bool grabbed;

        public static ParamSlider Create(Transform parent, float value, float min, float max, float step, float required,
                                         Color carColor, Action<float> onChange, Action onRelease)
        {
            // Fond transparent : toute la hauteur de la ligne est saisissable
            RectTransform root = UIFactory.CreatePanel(parent, "ParamSlider", Color.clear, raycast: true);
            var s = root.gameObject.AddComponent<ParamSlider>();
            s.min = min;
            s.max = s.limit = Mathf.Max(min, max);
            s.step = step;
            s.required = required;
            s.onChange = onChange;
            s.onRelease = onRelease;
            s.Build(root, carColor);
            s.SetValue(value);
            return s;
        }

        private float Ratio(float v) => max > min ? Mathf.InverseLerp(min, max, v) : 0f;

        /// <summary>Valeur arrondie au cran, dans les limites ; l'exigence exacte est toujours atteignable</summary>
        public float Snap(float v)
        {
            float snapped = Mathf.Round(v / step) * step;
            if (required > 0f && Mathf.Abs(snapped - required) <= step * 0.5f) snapped = required;
            return Mathf.Clamp(snapped, min, limit);
        }

        /// <summary>
        /// Limite provisoire sous le maximum (ex. : vitesse permise par la hauteur, D64). La zone au-delà est
        /// barrée d'orange et le wagon est repoussé s'il la dépasse ; retourne la valeur obtenue.
        /// </summary>
        public float SetLimit(float newLimit)
        {
            limit = Mathf.Clamp(newLimit, min, max);
            blocked.anchorMin = new Vector2(Ratio(limit), 0f);
            blocked.gameObject.SetActive(limit < max - 0.01f);
            if (value > limit) SetValue(limit);
            return value;
        }

        /// <summary>Place le wagon sans prévenir le reste de l'interface</summary>
        public void SetValue(float v)
        {
            value = Mathf.Clamp(v, min, limit);
            float t = Ratio(value);
            fill.anchorMax = new Vector2(t, 0f);
            car.anchorMin = car.anchorMax = new Vector2(t, 0f);
            fill.GetComponent<Image>().color = value >= required - 0.01f ? UIFactory.Success : UIFactory.Warning;
        }

        // ===================================================================
        // DESSIN
        // ===================================================================

        private void Build(RectTransform root, Color carColor)
        {
            track = UIFactory.CreateRect(root, "Track");
            UIFactory.Stretch(track, EDGE, EDGE);

            for (int i = 0; i <= SLEEPER_COUNT; i++)
                Part(track, "Sleeper", UIFactory.Disabled, i / SLEEPER_COUNT, 0f, RAIL_Y - 8f, 5f, 12f);
            Rail("Rail", UIFactory.Disabled);
            fill = Rail("Fill", UIFactory.Success);
            blocked = Rail("Blocked", BlockedColor);
            blocked.gameObject.SetActive(false);

            if (required > 0f)
            {
                float t = Ratio(required);
                Part(track, "FlagPole", UIFactory.TextMain, t, 0f, RAIL_Y, 3f, 44f);
                Part(track, "Flag", UIFactory.Gold, t, 10f, RAIL_Y + 30f, 18f, 14f);
            }

            // Wagon : deux passagers, une caisse, deux roues
            car = UIFactory.CreateRect(track, "Car");
            car.pivot = new Vector2(0.5f, 0f);
            car.sizeDelta = new Vector2(CAR_WIDTH, 48f);
            car.anchoredPosition = new Vector2(0f, RAIL_Y + RAIL_HEIGHT);
            foreach (float x in new[] { -13f, 13f })
                UISprites.MakeCircle(Part(car, "Rider", UIFactory.Gold, 0.5f, x, 25f, 16f, 16f));
            UISprites.MakeRounded(Part(car, "Body", carColor, 0.5f, 0f, 8f, CAR_WIDTH, 22f), 9f);
            foreach (float x in new[] { -17f, 17f })
                UISprites.MakeCircle(Part(car, "Wheel", UIFactory.TextMain, 0.5f, x, 0f, 14f, 14f));
        }

        private RectTransform Rail(string name, Color color)
        {
            RectTransform rt = UIFactory.CreatePanel(track, name, color);
            UISprites.MakeRounded(rt.GetComponent<Image>(), RAIL_HEIGHT * 0.5f);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = new Vector2(1f, 0f);
            rt.offsetMin = new Vector2(0f, RAIL_Y);
            rt.offsetMax = new Vector2(0f, RAIL_Y + RAIL_HEIGHT);
            return rt;
        }

        private static Image Part(Transform parent, string name, Color color, float anchorX, float x, float y, float width, float height)
        {
            RectTransform rt = UIFactory.CreatePanel(parent, name, color);
            rt.anchorMin = rt.anchorMax = new Vector2(anchorX, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(width, height);
            rt.anchoredPosition = new Vector2(x, y);
            return rt.GetComponent<Image>();
        }

        // ===================================================================
        // GLISSEMENT
        // ===================================================================

        public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false;

        public void OnPointerDown(PointerEventData e)
        {
            if (max <= min) return;
            grabbed = IsDragging = true;
            car.localScale = Vector3.one * GRAB_SCALE;
            AudioManager.Play(Sfx.Click);
            Follow(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (grabbed) Follow(e);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (!grabbed) return;
            Release();
            AudioManager.Play(Sfx.Pop);
            onRelease?.Invoke();
        }

        private void Follow(PointerEventData e)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(track, e.position, e.pressEventCamera, out Vector2 local)) return;
            Rect r = track.rect;
            float v = Snap(Mathf.Lerp(min, max, Mathf.InverseLerp(r.xMin, r.xMax, local.x)));
            if (Mathf.Approximately(v, value)) return;
            SetValue(v);
            onChange?.Invoke(v);
        }

        private void Release()
        {
            grabbed = IsDragging = false;
            car.localScale = Vector3.one;
        }

        private void OnDisable()
        {
            if (grabbed) Release();
        }
    }
}
