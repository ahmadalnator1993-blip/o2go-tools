using System;
using MomNext.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MomNext
{
    /// The language screen: shown with the logo the first time the game opens, and again from the menu's language button.
    /// Five languages, each written in its own name, so anyone can find theirs without reading the others.
    public sealed class LanguagePicker : MonoBehaviour
    {
        public Action<Lang> Picked;
        Button[] _buttons; Text _title; Button _close; bool _first;

        static readonly Color Bg = new Color(.07f, .1f, .2f, .97f);
        static Color Sky => UiKit.Sun;      // the current language: the yellow of the main buttons
        static Color Card => UiKit.Slate;   // solid faces for the chunky menu buttons (UiKit.Btn)

        public static LanguagePicker Create(Transform canvas)
        {
            var root = UiKit.Rect("LanguagePicker", canvas, Vector2.zero, Vector2.one);
            var p = root.gameObject.AddComponent<LanguagePicker>();
            UiKit.Img(root, "Bg", Vector2.zero, Vector2.one, Bg, true);
            var safe = UiKit.Rect("Safe", root, new Vector2(.06f, .05f), new Vector2(.94f, .95f));

            var tex = Resources.Load<Texture2D>("MomNextLogo");
            if (tex)
            {
                var box = UiKit.Rect("LogoBox", safe, new Vector2(.2f, .67f), new Vector2(.8f, .97f));   // FitInParent fits the parent, so the logo gets its own box
                var logo = UiKit.Rect("Logo", box, Vector2.zero, Vector2.one).gameObject.AddComponent<RawImage>();
                logo.texture = tex; logo.raycastTarget = false;
                var fit = logo.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent; fit.aspectRatio = (float)tex.width / tex.height;
            }
            // the question in all five languages at once, since nobody has picked yet
            p._title = UiKit.Txt(safe, "Title", new Vector2(0, .555f), new Vector2(1, .655f), 36, TextAnchor.MiddleCenter, Color.white);

            var langs = UiText.AllLangs;
            p._buttons = new Button[langs.Length];
            for (int i = 0; i < langs.Length; i++)
            {
                var l = langs[i];
                float top = .54f - i * .085f;
                var b = UiKit.Btn(safe, "Lang_" + l, new Vector2(.12f, top - .07f), new Vector2(.88f, top), Card, 46);
                UiKit.Label(b, UiText.NativeName(l));
                b.onClick.AddListener(() => p.Choose(l));
                p._buttons[i] = b;
            }
            p._close = UiKit.Btn(safe, "Close", new Vector2(.4f, 0), new Vector2(.6f, .06f), UiKit.Red, 40);
            UiKit.Label(p._close, "×");
            p._close.onClick.AddListener(() => p.gameObject.SetActive(false));
            root.gameObject.SetActive(false);
            return p;
        }

        /// first: the opening screen (no way out but a choice); otherwise opened from the menu with the current one marked.
        public void Show(bool first, Lang current)
        {
            _first = first;
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            _close.gameObject.SetActive(!first);
            UiKit.Label(_close, first ? "" : "×");
            ArabicLabel.Set(_title, first ? "اختر اللغة\nChoose your language" : UiText.Get("pick_language", current));
            var langs = UiText.AllLangs;
            for (int i = 0; i < langs.Length; i++)
            {
                var img = _buttons[i].GetComponent<Image>();
                bool on = !first && langs[i] == current;
                if (img) img.color = on ? Sky : Card;
                var t = _buttons[i].GetComponentInChildren<Text>(true);
                if (t) t.color = Color.white;
            }
        }

        void Choose(Lang l)
        {
            gameObject.SetActive(false);
            Picked?.Invoke(l);
        }

        public bool Open => gameObject.activeSelf;
    }
}
