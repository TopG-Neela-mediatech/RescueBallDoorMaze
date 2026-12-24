using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace tmkoc.balldoormaze
{
    /// <summary>Small helpers for building UI pictures from code. All positions are y down, relative to the parent's centre.</summary>
    public static class UiKit
    {
        public static RectTransform Node(string name, Transform parent, Vector2 pos)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = Vector2.zero;
            Place(rt, pos);
            return rt;
        }
        public static void Place(RectTransform rt, Vector2 p) => rt.anchoredPosition = new Vector2(p.x, -p.y);

        /// <summary>height 0 = the sprite's own pixel size; otherwise scaled to that height with its aspect kept.</summary>
        public static Image Picture(string name, Transform parent, Sprite s, Vector2 pos, float height = 0f)
        {
            RectTransform rt = Node(name, parent, pos);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = s; img.raycastTarget = false;
            if (s != null)
            {
                float k = height > 0f ? height / s.rect.height : 1f;
                rt.sizeDelta = s.rect.size * k;
            }
            return img;
        }
        public static Image Shape(string name, Transform parent, Sprite s, Vector2 pos, Vector2 size, Color c)
        {
            Image img = Picture(name, parent, s, pos);
            img.rectTransform.sizeDelta = size; img.color = c;
            return img;
        }
        /// <summary>Moves the pivot without moving the picture.</summary>
        public static void Pivot(RectTransform rt, Vector2 pivot)
        {
            Vector2 d = pivot - rt.pivot;
            rt.anchoredPosition += new Vector2(d.x * rt.sizeDelta.x * rt.localScale.x, d.y * rt.sizeDelta.y * rt.localScale.y);
            rt.pivot = pivot;
        }
        public static TextMeshProUGUI Label(string text, Transform parent, TMP_FontAsset font, float size, Color c)
        {
            RectTransform rt = Node("Number", parent, Vector2.zero);
            rt.sizeDelta = new Vector2(60, 60);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = font; t.text = text; t.fontSize = size; t.color = c; t.raycastTarget = false;
            t.alignment = TextAlignmentOptions.Center; t.textWrappingMode = TextWrappingModes.NoWrap;
            return t;
        }
    }
}
