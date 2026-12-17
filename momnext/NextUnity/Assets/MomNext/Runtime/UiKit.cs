using UnityEngine;
using UnityEngine.UI;

namespace MomNext
{
    /// Small helpers for the screens built at runtime (character select, celebration, test ad, run buttons), in the same
    /// style as the scene builder's menus: anchored rects inside the SafeArea, the Arabic font, rounded-looking buttons.
    public static class UiKit
    {
        public static Sprite Rounded;   // the menu buttons' sprite, when the scene has one

        public static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false); rt.anchorMin = min; rt.anchorMax = max; rt.offsetMin = rt.offsetMax = Vector2.zero; return rt;
        }

        public static Image Img(Transform p, string name, Vector2 min, Vector2 max, Color c, bool ray = false)
        {
            var i = Rect(name, p, min, max).gameObject.AddComponent<Image>(); i.color = c; i.raycastTarget = ray;
            if (Rounded != null) { i.sprite = Rounded; i.type = Image.Type.Sliced; }
            return i;
        }

        public static Text Txt(Transform p, string name, Vector2 min, Vector2 max, int size, TextAnchor a, Color? c = null)
        {
            var t = Rect(name, p, min, max).gameObject.AddComponent<Text>();
            t.font = ArabicLabel.Font; t.fontSize = size; t.alignment = a; t.color = c ?? Color.white;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false;
            t.resizeTextForBestFit = true; t.resizeTextMinSize = Mathf.Max(14, size / 2); t.resizeTextMaxSize = size;
            return t;
        }

        public static Button Btn(Transform p, string name, Vector2 min, Vector2 max, Color c, int size = 44)
        {
            var img = Img(p, name, min, max, c, true);
            var b = img.gameObject.AddComponent<Button>();
            var cb = b.colors; cb.disabledColor = new Color(.6f, .6f, .6f, .55f); cb.pressedColor = new Color(.8f, .8f, .8f); b.colors = cb;
            var t = Txt(img.transform, "Label", new Vector2(.04f, 0), new Vector2(.96f, 1), size, TextAnchor.MiddleCenter, new Color(.12f, .1f, .08f));
            var sh = img.gameObject.AddComponent<Shadow>(); sh.effectDistance = new Vector2(0, -6); sh.effectColor = new Color(0, 0, 0, .35f);
            return b;
        }

        public static void Label(Button b, string s) { if (b) ArabicLabel.Set(b.GetComponentInChildren<Text>(true), s); }

        /// A horizontal meter: grey track, coloured fill from 0 to k.
        public static Image Meter(Transform p, string name, Vector2 min, Vector2 max, Color fill)
        {
            var bg = Img(p, name, min, max, new Color(0, 0, 0, .35f));
            var f = Rect("Fill", bg.transform, Vector2.zero, new Vector2(.5f, 1)).gameObject.AddComponent<Image>(); f.color = fill; f.raycastTarget = false;
            if (Rounded != null) { f.sprite = Rounded; f.type = Image.Type.Sliced; }
            return f;
        }

        public static void SetMeter(Image fill, float k)
        {
            if (fill == null) return;
            var rt = fill.rectTransform; rt.anchorMax = new Vector2(Mathf.Clamp01(k), 1);
        }
    }
}
