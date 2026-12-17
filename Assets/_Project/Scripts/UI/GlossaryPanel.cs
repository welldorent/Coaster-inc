using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using CoasterInc.Data;

namespace CoasterInc.UI
{
    /// <summary>
    /// Glossaire des attractions (D65), ouvert depuis l'accueil ou la fiche d'une attraction : une liste illustrée
    /// par famille, et une page par type (photos par décennie, présentation, dates clés, exemplaires célèbres).
    /// Tout tient à l'écran, sans défilement.
    /// </summary>
    public class GlossaryPanel : MonoBehaviour
    {
        private const float BAR_HEIGHT = 60f;
        private const float GAP = 10f;
        private const float TILE_LABEL_HEIGHT = 46f;
        private const float PHOTO_SHARE = 0.48f;            // part de la largeur réservée à la photo
        private const float PHOTO_MAX_HEIGHT_SHARE = 0.72f; // part de la hauteur

        private RectTransform root;
        private string rideId;          // null = liste
        private string family = "coaster";
        private int year;               // année de la partie (0 = aucune partie)
        private int photoDecade = -1;   // photo choisie (-1 = celle de l'époque)
        private Vector2 builtSize;

        /// <param name="rideId">page à ouvrir (null = liste)</param>
        /// <param name="year">année de la partie, pour choisir la photo (0 = aucune partie)</param>
        public static GlossaryPanel Show(Transform canvas, string rideId, int year)
        {
            RectTransform rt = UIFactory.CreatePanel(canvas, "Glossary", UIFactory.Background, raycast: true);
            UIFactory.Stretch(rt);
            var panel = rt.gameObject.AddComponent<GlossaryPanel>();
            panel.root = rt;
            panel.year = year;
            panel.rideId = rideId;
            if (rideId != null) panel.family = GameDatabase.GetCoaster(rideId).family;
            return panel;
        }

        private void LateUpdate()
        {
            Vector2 size = root.rect.size;
            if (size.x <= 1f || size == builtSize) return;
            builtSize = size;
            Rebuild();
        }

        private void Open(string id)
        {
            rideId = id;
            photoDecade = -1;
            Rebuild();
        }

        private void Rebuild()
        {
            for (int i = root.childCount - 1; i >= 0; i--)
            {
                GameObject child = root.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
            RectTransform body = UIFactory.CreateRect(root, "Body");
            UIFactory.Stretch(body, 24f, 24f, 18f, 18f);
            UIFactory.AddVertical(body.gameObject, GAP, new RectOffset(), fitHeight: false);
            if (rideId == null) BuildIndex(body);
            else BuildPage(body, GameDatabase.GetCoaster(rideId), GlossaryDatabase.Get(rideId));
        }

        private static List<CoasterData> Rides(string family)
        {
            List<CoasterData> rides = GameDatabase.GetRidesOfFamily(family);
            rides.Sort((a, b) => a.yearInvented != b.yearInvented ? a.yearInvented.CompareTo(b.yearInvented) : string.CompareOrdinal(a.id, b.id));
            return rides;
        }

        /// <summary>Ligne à hauteur fixe : elle ne prend pas la place libre de l'écran</summary>
        private static RectTransform Row(Transform parent, float height, float spacing)
        {
            RectTransform row = UIFactory.CreateRow(parent, height, spacing);
            row.GetComponent<LayoutElement>().flexibleHeight = 0f;
            return row;
        }

        private static Button BarButton(Transform row, string label, System.Action action, Color color, float width)
        {
            Button b = UIFactory.CreateButton(row, label, action, color, BAR_HEIGHT, fontSize: 22f);
            UIFactory.SetWidth((RectTransform)b.transform, width);
            return b;
        }

        private RectTransform Bar(Transform body, string title)
        {
            RectTransform bar = Row(body, BAR_HEIGHT, 8f);
            bar.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            TextMeshProUGUI t = UIFactory.CreateText(bar, title, 34f, UIFactory.Accent, TextAlignmentOptions.MidlineLeft, true);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Ellipsis;
            UIFactory.SetWidth(t.rectTransform, 200f, 1f);
            return bar;
        }

        // ===================================================================
        // LISTE
        // ===================================================================

        private void BuildIndex(RectTransform body)
        {
            BarButton(Bar(body, "Glossaire des attractions"), "Fermer", () => Destroy(gameObject), UIFactory.SurfaceAlt, 160f);

            RectTransform chips = Row(body, BAR_HEIGHT, 8f);
            foreach (string f in CoasterData.Families)
            {
                string id = f;
                UIFactory.CreateButton(chips, CoasterData.FamilyName(f), () => { family = id; Rebuild(); },
                                       family == f ? UIFactory.Accent : UIFactory.SurfaceAlt, BAR_HEIGHT, fontSize: 21f);
            }

            // Vignettes : le nombre de colonnes qui donne les plus grandes cases sans dépasser la hauteur
            List<CoasterData> rides = Rides(family);
            float width = builtSize.x - 48f, height = builtSize.y - 36f - 2f * (BAR_HEIGHT + GAP);
            int columns = UIFactory.IsLandscape ? 4 : 2;
            float picture;
            while (true)
            {
                int rows = Mathf.CeilToInt(rides.Count / (float)columns);
                picture = Mathf.Min((width - (columns - 1) * GAP) / columns / RidePhotoView.RATIO, height / rows - GAP - TILE_LABEL_HEIGHT);
                bool widthBound = (width - (columns - 1) * GAP) / columns / RidePhotoView.RATIO <= height / rows - GAP - TILE_LABEL_HEIGHT;
                if (widthBound || columns >= 9) break;
                columns++;
            }

            RectTransform row = null;
            for (int i = 0; i < rides.Count; i++)
            {
                if (i % columns == 0) row = Row(body, picture + TILE_LABEL_HEIGHT, GAP);
                Tile(row, rides[i]);
            }
            for (int i = rides.Count % columns; i > 0 && i < columns; i++) UIFactory.SetWidth(UIFactory.CreateRect(row, "Vide"), 0f, 1f);
        }

        private void Tile(Transform row, CoasterData c)
        {
            Button b = UIFactory.CreateButton(row, c.coasterName, () => Open(c.id), UIFactory.Surface, 100f, fontSize: 18f);
            UIFactory.SetWidth((RectTransform)b.transform, 0f, 1f);
            TextMeshProUGUI label = b.GetComponentInChildren<TextMeshProUGUI>();
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = new Vector2(1f, 0f);
            label.rectTransform.offsetMin = new Vector2(6f, 0f);
            label.rectTransform.offsetMax = new Vector2(-6f, TILE_LABEL_HEIGHT);
            label.enableAutoSizing = true;
            label.fontSizeMin = 13f;
            label.fontSizeMax = 18f;
            RectTransform pic = RidePhotoView.Picture(b.transform, GlossaryDatabase.Get(c.id)?.PhotoAt(year));
            UIFactory.Stretch(pic, 5f, 5f, 5f, TILE_LABEL_HEIGHT);
        }

        // ===================================================================
        // PAGE D'UNE ATTRACTION
        // ===================================================================

        private void BuildPage(RectTransform body, CoasterData c, GlossaryEntry e)
        {
            List<CoasterData> rides = Rides(c.family);
            int index = rides.FindIndex(r => r.id == c.id);
            RectTransform bar = Bar(body, c.coasterName);
            BarButton(bar, "Liste", () => { rideId = null; Rebuild(); }, UIFactory.SurfaceAlt, 130f);
            BarButton(bar, "Précédente", () => Open(rides[(index - 1 + rides.Count) % rides.Count].id), UIFactory.SurfaceAlt, 170f);
            BarButton(bar, "Suivante", () => Open(rides[(index + 1) % rides.Count].id), UIFactory.SurfaceAlt, 150f);
            BarButton(bar, "Fermer", () => Destroy(gameObject), UIFactory.Accent, 140f);
            if (e == null) { UIFactory.CreateText(body, c.description, 24f, UIFactory.TextMain); return; }

            bool wide = UIFactory.IsLandscape;
            RectTransform left = body, right = body;
            float photoWidth = Mathf.Min((builtSize.x - 48f) * (wide ? PHOTO_SHARE : 1f), builtSize.y * (wide ? PHOTO_MAX_HEIGHT_SHARE : 0.3f) * RidePhotoView.RATIO);
            if (wide)
            {
                RectTransform columns = UIFactory.CreateRect(body, "Columns");
                HorizontalLayoutGroup h = UIFactory.AddHorizontal(columns.gameObject, 24f);
                h.childForceExpandWidth = h.childForceExpandHeight = false;
                h.childAlignment = TextAnchor.UpperLeft;
                left = Column(columns, photoWidth, 0f);
                right = Column(columns, 300f, 1f);
            }

            // Photos : une par décennie, celle de l'époque de la partie par défaut
            RidePhoto photo = e.PhotoAt(photoDecade > 0 ? photoDecade : year);
            if (e.photos.Count > 1)
            {
                RectTransform decades = Row(left, 42f, 6f);
                foreach (RidePhoto p in e.photos)
                {
                    int d = p.from;
                    UIFactory.CreateButton(decades, $"{d}", () => { photoDecade = d; Rebuild(); }, p == photo ? UIFactory.Gold : UIFactory.SurfaceAlt, 42f, fontSize: 20f);
                }
            }
            RidePhotoView.Create(left, photo, photoWidth, 21f);

            UIFactory.CreateText(right, $"{CoasterData.FamilyName(c.family)} · dans le jeu à partir de {c.yearInvented}", 20f, UIFactory.TextMuted, bold: true);
            UIFactory.CreateText(right, e.presentation, wide ? 26f : 24f, UIFactory.TextMain);

            UIFactory.CreateText(right, "Dates clés", 28f, UIFactory.Accent, bold: true);
            foreach (GlossaryDate d in e.dates)
                UIFactory.CreateText(right, $"<color={UIFactory.Hex(UIFactory.Warning)}><b>{d.year}</b></color>   {d.text}", wide ? 23f : 21f, UIFactory.TextMain);

            UIFactory.CreateText(right, "Exemplaires célèbres", 28f, UIFactory.Accent, bold: true);
            foreach (GlossaryExample x in e.examples)
            {
                RectTransform card = UIFactory.CreateCard(right, UIFactory.Surface);
                var v = card.GetComponent<VerticalLayoutGroup>();
                v.padding = new RectOffset(18, 18, 8, 10);
                UIFactory.CreateText(card,
                    $"<b>{x.name}</b>{(x.year > 0 ? $" <color={UIFactory.Hex(UIFactory.Warning)}>({x.year})</color>" : "")}   " +
                    $"<size=19><color={UIFactory.Hex(UIFactory.Primary)}>{Place(x)}</color></size>" +
                    (string.IsNullOrEmpty(x.note) ? "" : $"\n<size=19><color={UIFactory.Hex(UIFactory.TextMuted)}>{x.note}</color></size>"), 22f, UIFactory.TextMain);
            }
        }

        private static string Place(GlossaryExample x)
        {
            var parts = new List<string>();
            foreach (string s in new[] { x.park, x.city, x.country }) if (!string.IsNullOrEmpty(s)) parts.Add(s);
            return string.Join(", ", parts);
        }

        private static RectTransform Column(Transform parent, float width, float flexible)
        {
            RectTransform col = UIFactory.CreateRect(parent, "Column");
            UIFactory.AddVertical(col.gameObject, 8f, new RectOffset(), fitHeight: false);
            UIFactory.SetWidth(col, width, flexible);
            return col;
        }
    }
}
