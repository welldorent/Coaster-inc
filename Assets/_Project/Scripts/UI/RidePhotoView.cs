using TMPro;
using UnityEngine;
using UnityEngine.UI;
using CoasterInc.Data;

namespace CoasterInc.UI
{
    /// <summary>Photo d'une attraction (16:10) avec sa légende et son crédit, imposé par les licences libres</summary>
    public static class RidePhotoView
    {
        public const float RATIO = 1.6f;

        /// <summary>Photo, légende et crédit empilés, sur la largeur donnée (rien si photo est null)</summary>
        public static void Create(Transform parent, RidePhoto photo, float width, float captionSize = 19f)
        {
            if (photo == null) return;
            RectTransform column = UIFactory.CreateRect(parent, "Photo");
            UIFactory.AddVertical(column.gameObject, 4f, new RectOffset(), fitHeight: false);
            UIFactory.SetWidth(column, width);
            UIFactory.SetHeight(Picture(column, photo), width / RATIO);
            UIFactory.CreateText(column, photo.caption, captionSize, UIFactory.TextMain, bold: true);
            UIFactory.CreateText(column, photo.Credit, 15f, UIFactory.TextMuted);
        }

        /// <summary>Image seule</summary>
        public static RectTransform Picture(Transform parent, RidePhoto photo)
        {
            RectTransform rt = UIFactory.CreateRect(parent, "Picture");
            var image = rt.gameObject.AddComponent<RawImage>();
            image.texture = photo?.Load();
            image.color = image.texture != null ? Color.white : UIFactory.Disabled;
            image.raycastTarget = false;
            return rt;
        }
    }
}
