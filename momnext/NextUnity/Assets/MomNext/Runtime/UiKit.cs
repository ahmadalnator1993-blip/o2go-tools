using System;
using MomNext.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MomNext
{
    /// The look of every screen built at runtime: chunky glossy buttons with a thick dark outline, a "3D" lip and a drop
    /// shadow, bold outlined text, rounded panels with a title ribbon, pill counters, round icon buttons and switches. The art
    /// is the game's own (Tools/make_ui_sprites.py → Resources/UI); without it everything still works with plain shapes.
    /// The original helpers (Rect, Img, Txt, Btn, Label, Meter, SetMeter) keep their signatures, so older screens take the
    /// new style as they are.
    public static class UiKit
    {
        public static Sprite Rounded;   // overrides the soft rounded sprite of Img, when set

        // ---------- palette (warm cartoon) ----------
        public static readonly Color Ink = new Color(.176f, .11f, .227f);          // outlines and dark text
        public static readonly Color Cream = new Color(1f, .957f, .863f);          // panel body
        public static readonly Color CreamDark = new Color(.98f, .88f, .72f);      // rows inside panels
        public static readonly Color Sun = new Color(1f, .79f, .2f);               // main call to action
        public static readonly Color Leaf = new Color(.38f, .84f, .34f);           // go / play again / claim
        public static readonly Color Sky = new Color(.25f, .72f, .97f);
        public static readonly Color Orange = new Color(1f, .55f, .24f);
        public static readonly Color Pink = new Color(1f, .44f, .65f);
        public static readonly Color Purple = new Color(.6f, .42f, 1f);
        public static readonly Color Red = new Color(1f, .36f, .36f);
        public static readonly Color Slate = new Color(.33f, .29f, .47f);
        public static readonly Color TextDark = new Color(.29f, .18f, .1f);        // text on cream
        public static readonly Color Dim = new Color(.05f, .03f, .1f, .62f);        // behind popups

        /// Played on every button press (the game sets it to its UI sound).
        public static Action Click;

        // ---------- art ----------
        static readonly System.Collections.Generic.Dictionary<string, Sprite> _sprites = new System.Collections.Generic.Dictionary<string, Sprite>();
        public static Sprite Spr(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (_sprites.TryGetValue(name, out var s) && s != null) return s;
            s = Resources.Load<Sprite>("UI/" + name);
            _sprites[name] = s;
            return s;
        }
        public static Sprite IconSprite(string icon) => Spr("icon_" + icon);

        static Font _heavy;
        /// The heavy weight of the UI font (titles, buttons); the body font when the heavy file is missing.
        public static Font Heavy
        {
            get
            {
                if (_heavy != null) return _heavy;
                _heavy = Resources.Load<Font>("MomNextArabicHeavy");
                if (_heavy == null) _heavy = ArabicLabel.Font;
                return _heavy;
            }
        }

        // ---------- the original helpers ----------
        public static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false); rt.anchorMin = min; rt.anchorMax = max; rt.offsetMin = rt.offsetMax = Vector2.zero; return rt;
        }

        /// A filled shape with softly rounded corners.
        public static Image Img(Transform p, string name, Vector2 min, Vector2 max, Color c, bool ray = false)
        {
            var i = Rect(name, p, min, max).gameObject.AddComponent<Image>(); i.color = c; i.raycastTarget = ray;
            var sp = Rounded != null ? Rounded : Spr("ui_soft");
            if (sp != null) { i.sprite = sp; i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = 1.6f; }
            return i;
        }

        /// Text in the bold UI font (the heavy one from size 48). Light text gets a dark edge so it reads on the street.
        /// Arabic always goes in through ArabicLabel.Set.
        public static Text Txt(Transform p, string name, Vector2 min, Vector2 max, int size, TextAnchor a, Color? c = null)
        {
            var t = Rect(name, p, min, max).gameObject.AddComponent<Text>();
            var col = c ?? Color.white;
            t.font = size >= 48 ? Heavy : ArabicLabel.Font; t.fontSize = size; t.alignment = a; t.color = col;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false;
            t.resizeTextForBestFit = true; t.resizeTextMinSize = Mathf.Max(14, size / 2); t.resizeTextMaxSize = size;
            if (col.grayscale > .55f && col.a > .5f) Outlined(t, Mathf.Clamp(size / 18f, 1.5f, 4f));
            return t;
        }

        /// A chunky glossy button: face (tinted c), gloss, bold white label with a dark outline, lip and drop shadow,
        /// press bounce and click sound. A see-through c becomes a dark slate face, so it still reads as a button.
        public static Button Btn(Transform p, string name, Vector2 min, Vector2 max, Color c, int size = 44)
        {
            var face = Rect(name, p, min, max).gameObject.AddComponent<Image>();
            face.raycastTarget = true;
            var b = face.gameObject.AddComponent<Button>();
            Txt(face.transform, "Label", new Vector2(.05f, .14f), new Vector2(.95f, .96f), size, TextAnchor.MiddleCenter, Color.white);
            Skin(b, c, size);
            return b;
        }

        /// Gives an existing button (scene builder or older code) the chunky look; keeps its listeners and its label object.
        public static void Skin(Button b, Color c, int size = 0)
        {
            if (b == null) return;
            var face = b.GetComponent<Image>();
            if (face == null) face = b.gameObject.AddComponent<Image>();
            if (c.a < .5f) c = Color.Lerp(Slate, new Color(c.r, c.g, c.b, 1), .2f);
            face.color = new Color(c.r, c.g, c.b, 1);
            var sp = Spr("ui_button");
            if (sp != null) { face.sprite = sp; face.type = Image.Type.Sliced; face.pixelsPerUnitMultiplier = 1.15f; }
            if (face.GetComponent<Shadow>() == null) { var sh = face.gameObject.AddComponent<Shadow>(); sh.effectDistance = new Vector2(0, -9); sh.effectColor = new Color(0, 0, 0, .3f); }
            if (b.transform.Find("Gloss") == null && Spr("ui_gloss") != null)
            {
                var g = Rect("Gloss", b.transform, new Vector2(0, .55f), new Vector2(1, 1)).gameObject.AddComponent<Image>();
                g.sprite = Spr("ui_gloss"); g.type = Image.Type.Sliced; g.pixelsPerUnitMultiplier = 1.4f; g.raycastTarget = false;
                g.color = new Color(1, 1, 1, .75f);
                var gr = g.rectTransform; gr.offsetMin = new Vector2(11, 0); gr.offsetMax = new Vector2(-11, -9);
                gr.SetAsFirstSibling();
            }
            var t = b.GetComponentInChildren<Text>(true);
            if (t != null)
            {
                t.font = Heavy; t.color = Color.white;
                if (size > 0) { t.fontSize = size; t.resizeTextMaxSize = size; }
                t.resizeTextForBestFit = true; t.resizeTextMinSize = Mathf.Max(14, t.fontSize / 2);
                var lr = t.rectTransform;
                if (lr.anchorMin == Vector2.zero && lr.anchorMax == Vector2.one) { lr.anchorMin = new Vector2(.05f, .14f); lr.anchorMax = new Vector2(.95f, .96f); }
                Outlined(t, Mathf.Clamp(t.fontSize / 14f, 2f, 4.5f));
            }
            b.targetGraphic = face;
            var cb = b.colors; cb.normalColor = Color.white; cb.highlightedColor = Color.white; cb.selectedColor = Color.white;
            cb.pressedColor = new Color(.88f, .88f, .9f); cb.disabledColor = new Color(.6f, .6f, .66f, .8f); cb.fadeDuration = .06f; b.colors = cb;
            if (b.GetComponent<UiPress>() == null) { b.gameObject.AddComponent<UiPress>(); b.onClick.AddListener(() => Click?.Invoke()); }
        }

        public static void Label(Button b, string s) { if (b) ArabicLabel.Set(b.GetComponentInChildren<Text>(true), s); }

        /// A horizontal meter: dark rounded track with an outline, coloured fill from 0 to k.
        public static Image Meter(Transform p, string name, Vector2 min, Vector2 max, Color fill)
        {
            var bg = Rect(name, p, min, max).gameObject.AddComponent<Image>(); bg.raycastTarget = false;
            bg.color = new Color(.16f, .12f, .25f, .85f);
            var track = Spr("ui_pill");
            if (track != null) { bg.sprite = track; bg.type = Image.Type.Sliced; bg.pixelsPerUnitMultiplier = 2.2f; }
            var fr = Rect("Fill", bg.transform, Vector2.zero, new Vector2(.5f, 1));
            fr.offsetMin = new Vector2(4, 4); fr.offsetMax = new Vector2(-4, -4);
            var f = fr.gameObject.AddComponent<Image>(); f.color = fill; f.raycastTarget = false;
            var fs = Spr("ui_pill_fill");
            if (fs != null) { f.sprite = fs; f.type = Image.Type.Sliced; f.pixelsPerUnitMultiplier = 1.6f; }
            return f;
        }

        public static void SetMeter(Image fill, float k)
        {
            if (fill == null) return;
            var rt = fill.rectTransform; rt.anchorMax = new Vector2(Mathf.Clamp01(k), 1);
            fill.enabled = k > .015f;
        }

        // ---------- new helpers ----------
        /// Dark outline on text, so white text stands out on any background.
        public static Text Outlined(Text t, float px = 3f)
        {
            if (t == null) return t;
            var o = t.GetComponent<Outline>(); if (o == null) o = t.gameObject.AddComponent<Outline>();
            o.effectColor = Ink; o.effectDistance = new Vector2(px, -px);
            return t;
        }

        /// A big title in the heavy font: coloured fill, thick dark outline, drop shadow.
        public static Text Title(Transform p, string name, Vector2 min, Vector2 max, int size, Color? c = null, TextAnchor a = TextAnchor.MiddleCenter)
        {
            var t = Txt(p, name, min, max, size, a, c ?? Color.white);
            t.font = Heavy; Outlined(t, Mathf.Clamp(size / 13f, 3f, 6f));
            var sh = t.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, .35f); sh.effectDistance = new Vector2(0, -Mathf.Clamp(size / 10f, 3, 9));
            return t;
        }

        /// Dark text for cream panels (no outline).
        public static Text Dark(Transform p, string name, Vector2 min, Vector2 max, int size, TextAnchor a = TextAnchor.MiddleCenter)
        {
            var t = Txt(p, name, min, max, size, a, TextDark);
            if (size >= 40) t.font = Heavy;
            return t;
        }

        /// An icon sticker (keeps its aspect).
        public static Image Icon(Transform p, string name, string icon, Vector2 min, Vector2 max)
        {
            var i = Rect(name, p, min, max).gameObject.AddComponent<Image>();
            i.sprite = IconSprite(icon); i.preserveAspect = true; i.raycastTarget = false;
            if (i.sprite == null) i.color = new Color(1, 1, 1, 0);
            return i;
        }

        /// A rounded panel with an outline (tinted body) and a soft shadow below.
        public static Image Panel(Transform p, string name, Vector2 min, Vector2 max, Color body)
        {
            var i = Rect(name, p, min, max).gameObject.AddComponent<Image>(); i.color = body; i.raycastTarget = true;
            var sp = Spr("ui_panel");
            if (sp != null) { i.sprite = sp; i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = 1.2f; }
            var sh = i.gameObject.AddComponent<Shadow>(); sh.effectDistance = new Vector2(0, -14); sh.effectColor = new Color(0, 0, 0, .28f);
            return i;
        }

        /// A round button with an icon, and an optional caption under the circle.
        public static Button IconBtn(Transform p, string name, string icon, Vector2 min, Vector2 max, Color face, string caption = null, int captionSize = 30)
        {
            var root = Rect(name, p, min, max);
            var circle = Rect("Circle", root, new Vector2(.5f, caption != null ? .26f : 0), new Vector2(.5f, 1)).gameObject.AddComponent<Image>();
            circle.color = face; circle.raycastTarget = true;
            var sp = Spr("ui_circle_btn"); if (sp != null) circle.sprite = sp;
            circle.preserveAspect = true;
            var fit = circle.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.HeightControlsWidth; fit.aspectRatio = 1;
            var sh = circle.gameObject.AddComponent<Shadow>(); sh.effectDistance = new Vector2(0, -8); sh.effectColor = new Color(0, 0, 0, .3f);
            Icon(circle.transform, "Icon", icon, new Vector2(.2f, .24f), new Vector2(.8f, .84f));
            var b = circle.gameObject.AddComponent<Button>(); b.targetGraphic = circle;
            var cb = b.colors; cb.pressedColor = new Color(.88f, .88f, .9f); cb.disabledColor = new Color(.6f, .6f, .66f, .8f); b.colors = cb;
            circle.gameObject.AddComponent<UiPress>(); b.onClick.AddListener(() => Click?.Invoke());
            if (caption != null)
            {
                var t = Txt(root, "Caption", new Vector2(-.25f, -.02f), new Vector2(1.25f, .27f), captionSize, TextAnchor.MiddleCenter, Color.white);
                t.font = Heavy; Outlined(t, 3);
                ArabicLabel.Set(t, caption);
            }
            return b;
        }

        /// The caption under an IconBtn (to relabel it).
        public static Text Caption(Button iconBtn) { var c = iconBtn ? iconBtn.transform.parent.Find("Caption") : null; return c ? c.GetComponent<Text>() : null; }

        /// A small red dot with "!" on the corner of a button (daily gift ready and the like).
        public static GameObject Badge(Transform target, string text = "!")
        {
            var r = Rect("Badge", target, new Vector2(.68f, .68f), new Vector2(1.04f, 1.04f));
            var i = r.gameObject.AddComponent<Image>(); i.sprite = Spr("ui_circle_btn"); i.color = Red; i.raycastTarget = false; i.preserveAspect = true;
            var t = Txt(r, "T", new Vector2(0, .12f), new Vector2(1, .95f), 34, TextAnchor.MiddleCenter, Color.white); t.font = Heavy; t.text = text;
            r.gameObject.AddComponent<UiPulse>().Amount = .12f;
            return r.gameObject;
        }

        /// A counter pill: icon on the start end, the number, and an optional green + button at the far end.
        public static Text Pill(Transform p, string name, string icon, Vector2 min, Vector2 max, Action plus = null)
        {
            var root = Rect(name, p, min, max);
            var bg = Rect("Bg", root, new Vector2(0, .08f), new Vector2(1, .92f)).gameObject.AddComponent<Image>();
            bg.color = new Color(.2f, .14f, .32f, .9f); bg.raycastTarget = plus != null;
            var sp = Spr("ui_pill"); if (sp != null) { bg.sprite = sp; bg.type = Image.Type.Sliced; bg.pixelsPerUnitMultiplier = 1.6f; }
            Icon(root, "Icon", icon, new Vector2(-.08f, -.06f), new Vector2(.3f, 1.06f));
            var t = Txt(root, "Value", new Vector2(.24f, .08f), new Vector2(plus != null ? .74f : .94f, .92f), 40, TextAnchor.MiddleCenter, Color.white);
            t.font = Heavy; Outlined(t, 2.5f);
            if (plus != null)
            {
                var pb = IconBtn(root, "Plus", "plus", new Vector2(.72f, .04f), new Vector2(1.02f, .96f), Leaf);
                pb.onClick.AddListener(() => plus());
                var bb = bg.gameObject.AddComponent<Button>(); bb.transition = Selectable.Transition.None; bb.onClick.AddListener(() => { Click?.Invoke(); plus(); });
            }
            return t;
        }

        /// A popup: dimmed backdrop, rounded cream panel, coloured title ribbon and a red close button; body is the area for
        /// the content. The panel pops in; Close(root) plays it out and destroys it.
        public static GameObject Popup(Transform parent, string name, string title, Color ribbon, Vector2 min, Vector2 max, Action onClose, out RectTransform body)
        {
            var root = Rect(name, parent, Vector2.zero, Vector2.one);
            var dim = root.gameObject.AddComponent<Image>(); dim.color = Dim; dim.raycastTarget = true;
            var cg = root.gameObject.AddComponent<CanvasGroup>();
            var panel = Panel(root, "Panel", min, max, Cream);
            var rb = Rect("Ribbon", panel.transform, new Vector2(.1f, 1), new Vector2(.9f, 1));
            rb.offsetMin = new Vector2(0, -62); rb.offsetMax = new Vector2(0, 70);
            var ri = rb.gameObject.AddComponent<Image>(); ri.color = ribbon; ri.raycastTarget = false;
            var rs = Spr("ui_ribbon"); if (rs != null) { ri.sprite = rs; ri.type = Image.Type.Sliced; }
            var tt = Title(rb, "Title", new Vector2(.17f, .24f), new Vector2(.83f, .9f), 52);
            ArabicLabel.Set(tt, title);
            if (onClose != null)
            {
                var cr = Rect("CloseBox", panel.transform, new Vector2(1, 1), new Vector2(1, 1));
                cr.sizeDelta = new Vector2(120, 120); cr.anchoredPosition = new Vector2(-16, -12);
                var cb = IconBtn(cr, "Close", "close", Vector2.zero, Vector2.one, Red);
                cb.onClick.AddListener(() => onClose());
            }
            body = Rect("Body", panel.transform, new Vector2(.04f, .025f), new Vector2(.96f, 1));
            body.offsetMax = new Vector2(0, -78);
            root.SetAsLastSibling();
            cg.alpha = 0; UiTween.Fade(cg, 0, 1, .18f);
            UiTween.Pop(panel.transform);
            return root.gameObject;
        }

        /// Plays a popup out and destroys it.
        public static void Close(GameObject popup, Action then = null)
        {
            if (popup == null) { then?.Invoke(); return; }
            var cg = popup.GetComponent<CanvasGroup>();
            var panel = popup.transform.Find("Panel");
            if (panel) UiTween.Scale(panel, panel.localScale, new Vector3(.86f, .86f, 1), .14f, UiEase.InCubic);
            if (cg) { cg.interactable = false; cg.blocksRaycasts = false; UiTween.Fade(cg, cg.alpha, 0, .16f, 0, () => { if (popup) UnityEngine.Object.Destroy(popup); then?.Invoke(); }); }
            else { UnityEngine.Object.Destroy(popup); then?.Invoke(); }
        }

        /// A row card inside a panel.
        public static Image Row(Transform p, string name, Vector2 min, Vector2 max, Color? c = null)
        {
            var i = Rect(name, p, min, max).gameObject.AddComponent<Image>(); i.color = c ?? CreamDark; i.raycastTarget = false;
            var sp = Spr("ui_panel"); if (sp != null) { i.sprite = sp; i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = 2.2f; }
            return i;
        }

        /// Horizontal anchors mirrored for right-to-left layouts (Arabic): what is at the start of a line sits on the right.
        public static RectTransform At(RectTransform r, Vector2 min, Vector2 max, bool rtl)
        {
            if (rtl) { float a = 1 - max.x, b = 1 - min.x; min.x = a; max.x = b; }
            r.anchorMin = min; r.anchorMax = max; r.offsetMin = r.offsetMax = Vector2.zero;
            return r;
        }
        public static T At<T>(T c, Vector2 min, Vector2 max, bool rtl) where T : Component { At((RectTransform)c.transform, min, max, rtl); return c; }
        public static TextAnchor LineStart(bool rtl) => rtl ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;

        /// An on/off switch (green, knob at the end of the reading direction when on). Returns a setter for the shown state.
        public static Action<bool> Switch(Transform p, string name, Vector2 min, Vector2 max, bool on, bool rtl, Action<bool> changed)
        {
            var root = Rect(name, p, min, max);
            var track = root.gameObject.AddComponent<Image>(); track.raycastTarget = true;
            var sp = Spr("ui_pill"); if (sp != null) { track.sprite = sp; track.type = Image.Type.Sliced; track.pixelsPerUnitMultiplier = 1.6f; }
            var knobR = Rect("Knob", root, new Vector2(0, -.08f), new Vector2(.5f, 1.08f));
            var knob = knobR.gameObject.AddComponent<Image>(); knob.raycastTarget = false; knob.color = Color.white;
            var ks = Spr("ui_circle_btn"); if (ks != null) { knob.sprite = ks; knob.preserveAspect = true; }
            var mark = Icon(knobR, "Mark", "check", new Vector2(.26f, .3f), new Vector2(.74f, .78f));
            bool state = on;
            Action<bool> show = v =>
            {
                state = v;
                track.color = v ? Leaf : new Color(.62f, .6f, .7f);
                bool right = v != rtl;
                var from = right ? new Vector2(.5f, -.08f) : new Vector2(0, -.08f);
                knobR.anchorMin = from; knobR.anchorMax = from + new Vector2(.5f, 1.16f);
                mark.enabled = v;
            };
            var b = root.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => { Click?.Invoke(); show(!state); UiTween.Pop(knobR, 0, .8f); changed?.Invoke(state); });
            show(on);
            return show;
        }

        /// A short message that pops up and fades by itself.
        public static void Toast(Transform canvas, string text, float hold = 1.8f)
        {
            if (canvas == null) return;
            var r = Rect("Toast", canvas, new Vector2(.08f, .44f), new Vector2(.92f, .52f));
            var bg = r.gameObject.AddComponent<Image>(); bg.color = new Color(.16f, .1f, .24f, .95f); bg.raycastTarget = false;
            var sp = Spr("ui_pill"); if (sp != null) { bg.sprite = sp; bg.type = Image.Type.Sliced; }
            var t = Txt(r, "T", new Vector2(.05f, .1f), new Vector2(.95f, .9f), 40, TextAnchor.MiddleCenter, Color.white); t.font = Heavy;
            ArabicLabel.Set(t, text);
            var cg = r.gameObject.AddComponent<CanvasGroup>(); cg.blocksRaycasts = false;
            r.SetAsLastSibling();
            UiTween.Pop(r);
            UiTween.Fade(cg, 1, 0, .35f, hold, () => { if (r) UnityEngine.Object.Destroy(r.gameObject); });
        }

        /// "1,250": Western digits, grouped, as in the rest of the UI.
        public static string Num(int n) => n.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture);

        /// Sets a label in the given language (Arabic joined and ordered).
        public static void Say(Text t, string key, Lang lang) => ArabicLabel.Set(t, UiText.Get(key, lang));
    }
}
