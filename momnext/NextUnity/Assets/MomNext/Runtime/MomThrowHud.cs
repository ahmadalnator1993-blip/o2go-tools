using System;
using MomNext.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MomNext
{
    /// Play as Mom's throw controls (runner study v3, 8f): a big round button at the bottom right (about 96 dp) with a
    /// bright slipper and «ارمي!», the three slippers in her hands above it, a glow and a 1 Hz pulse while one is ready,
    /// a dark sweep while they all come back, and a yellow ring that fills while the button is held for the double
    /// slipper. A reticle rides on the kid: grey and "too far" out of range, amber when he can still sidestep, green and
    /// pulsing when a throw is a sure hit. The first-time lesson dims the street and a hand points at the button.
    /// The slipper and the ring are drawn in code, so no picture file is needed.
    public sealed class MomThrowHud : MonoBehaviour
    {
        public const float Size = 250f, Margin = 64f, HoldSeconds = .6f;
        /// A throw from the button: false for a tap, true for the held double slipper.
        public Action<bool> OnThrow;

        RectTransform _area, _btn, _pulse, _circle, _reticle, _tutRoot, _hand;
        Image _glow, _face, _rim, _icon, _cool, _hold, _ret, _dim;
        readonly Image[] _pipFill = new Image[MomChase.MaxCharges];
        Text _label, _retText, _tutText, _tutOr;
        UiPulse _pulser;
        Vector2 _handBase;
        bool _down, _holdFired, _tut, _canDouble; float _downAt;
        string _retKey = "-", _labelLang = "";
        static Sprite _slipper, _ring;

        public bool Tutorial => _tut;

        public static MomThrowHud Create(RectTransform safe)
        {
            var root = UiKit.Rect("MomThrowHud", safe, Vector2.zero, Vector2.one);
            var h = root.gameObject.AddComponent<MomThrowHud>();
            h._area = root;

            // the lesson's dim goes first, so the button and the reticle stay bright above it; it never takes a touch
            h._dim = UiKit.Rect("Dim", root, new Vector2(-.2f, -.2f), new Vector2(1.2f, 1.2f)).gameObject.AddComponent<Image>();
            h._dim.color = new Color(0, 0, 0, .5f); h._dim.raycastTarget = false; h._dim.gameObject.SetActive(false);

            h._reticle = UiKit.Rect("Reticle", root, new Vector2(.5f, .5f), new Vector2(.5f, .5f));
            h._reticle.sizeDelta = new Vector2(170, 170);
            h._ret = h._reticle.gameObject.AddComponent<Image>(); h._ret.sprite = Ring(); h._ret.raycastTarget = false; h._ret.preserveAspect = true;
            h._retText = UiKit.Txt(h._reticle, "Text", new Vector2(-.7f, -.5f), new Vector2(1.7f, -.02f), 40, TextAnchor.UpperCenter, Color.white);
            h._reticle.gameObject.SetActive(false);

            h._btn = UiKit.Rect("ThrowButton", root, new Vector2(1, 0), new Vector2(1, 0));
            h._btn.pivot = new Vector2(1, 0); h._btn.sizeDelta = new Vector2(Size, Size); h._btn.anchoredPosition = new Vector2(-Margin, Margin);
            h._pulse = UiKit.Rect("Pulse", h._btn, Vector2.zero, Vector2.one);
            h._glow = Pic(h._pulse, "Glow", new Vector2(-.38f, -.38f), new Vector2(1.38f, 1.38f), UiKit.Spr("ui_glow"), new Color(1f, .72f, .25f, .7f));
            h._circle = UiKit.Rect("Circle", h._pulse, Vector2.zero, Vector2.one);
            h._face = h._circle.gameObject.AddComponent<Image>();
            var faceSprite = UiKit.Spr("ui_circle_btn"); if (faceSprite == null) faceSprite = UiKit.Spr("ui_circle");
            h._face.sprite = faceSprite; h._face.color = UiKit.Orange; h._face.raycastTarget = true; h._face.preserveAspect = true;
            var sh = h._circle.gameObject.AddComponent<Shadow>(); sh.effectDistance = new Vector2(0, -10); sh.effectColor = new Color(0, 0, 0, .35f);
            h._rim = Pic(h._circle, "Rim", new Vector2(-.03f, -.03f), new Vector2(1.03f, 1.03f), Ring(), new Color(1f, .93f, .55f));
            h._icon = Pic(h._circle, "Slipper", new Vector2(.2f, .3f), new Vector2(.8f, .93f), Slipper(), Color.white);
            h._icon.rectTransform.localEulerAngles = new Vector3(0, 0, -28f);
            h._label = UiKit.Txt(h._circle, "Label", new Vector2(.04f, .05f), new Vector2(.96f, .38f), 60, TextAnchor.MiddleCenter, Color.white);
            h._label.font = UiKit.Heavy; UiKit.Outlined(h._label, 4f);
            h._cool = Pic(h._circle, "Cooldown", Vector2.zero, Vector2.one, UiKit.Spr("ui_circle"), new Color(.08f, .05f, .12f, .55f));
            h._cool.type = Image.Type.Filled; h._cool.fillMethod = Image.FillMethod.Radial360; h._cool.fillOrigin = (int)Image.Origin360.Top; h._cool.fillClockwise = false; h._cool.fillAmount = 0;
            h._hold = Pic(h._circle, "Hold", new Vector2(-.1f, -.1f), new Vector2(1.1f, 1.1f), Ring(), new Color(1f, .9f, .2f));
            h._hold.type = Image.Type.Filled; h._hold.fillMethod = Image.FillMethod.Radial360; h._hold.fillOrigin = (int)Image.Origin360.Top; h._hold.fillAmount = 0;
            h._pulser = h._pulse.gameObject.AddComponent<UiPulse>(); h._pulser.Amount = .06f; h._pulser.Speed = 6.283f;   // 1 Hz
            var touch = h._circle.gameObject.AddComponent<MomThrowTouch>(); touch.Hud = h;

            // the three slippers in her hands, above the button
            for (int i = 0; i < MomChase.MaxCharges; i++)
            {
                float x0 = .03f + i * .33f;
                var back = Pic(h._btn, "Pip" + i, new Vector2(x0, 1.04f), new Vector2(x0 + .28f, 1.3f), Slipper(), new Color(0, 0, 0, .45f));
                var fill = Pic(back.transform, "Fill", Vector2.zero, Vector2.one, Slipper(), Color.white);
                fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Vertical; fill.fillOrigin = (int)Image.OriginVertical.Bottom;
                h._pipFill[i] = fill;
            }

            // the first-time lesson: a hand that taps the button and two lines above it
            h._tutRoot = UiKit.Rect("Lesson", root, Vector2.zero, Vector2.one);
            h._tutText = UiKit.Title(h._tutRoot, "Text", new Vector2(.05f, .3f), new Vector2(.95f, .38f), 62, UiKit.Sun);
            h._tutOr = UiKit.Txt(h._tutRoot, "Or", new Vector2(.08f, .245f), new Vector2(.92f, .29f), 40, TextAnchor.MiddleCenter, Color.white);
            h._hand = UiKit.Icon(h._tutRoot, "Hand", "hand", new Vector2(1, 0), new Vector2(1, 0)).rectTransform;
            h._hand.sizeDelta = new Vector2(170, 170);
            h._handBase = new Vector2(-Margin - Size - 70f, Margin + Size * .5f);
            h._hand.anchoredPosition = h._handBase; h._hand.localEulerAngles = new Vector3(0, 0, -90f);   // the finger points right, at the button
            h._tutRoot.gameObject.SetActive(false);
            return h;
        }

        static Image Pic(Transform p, string name, Vector2 min, Vector2 max, Sprite s, Color c)
        {
            var i = UiKit.Rect(name, p, min, max).gameObject.AddComponent<Image>();
            i.sprite = s; i.color = c; i.raycastTarget = false; i.preserveAspect = true;
            return i;
        }

        public void Show(bool on)
        {
            if (!on) { _down = false; _holdFired = false; ShowTutorial(false, Lang.Ar); }
            gameObject.SetActive(on);
        }

        /// The once-only lesson: the street dims, a hand taps at the button, and the words say what to do.
        public void ShowTutorial(bool on, Lang lang)
        {
            _tut = on;
            if (_dim) _dim.gameObject.SetActive(on);
            if (_tutRoot) _tutRoot.gameObject.SetActive(on);
            if (!on) return;
            ArabicLabel.Set(_tutText, UiText.Get("mom_tut_tap", lang));
            ArabicLabel.Set(_tutOr, UiText.Get("mom_tut_or", lang));
            UiTween.Pop(_tutText.transform, 0, .6f);
        }

        /// One bounce, to say "I'm here" (no throw for a while, or a tap with empty hands).
        public void Nudge() { if (_btn) UiTween.Pop(_btn, 0, .8f); }

        public void Tick(MomChase c, SlipperAim aim, Vector3 kidHead, Camera cam, Lang lang)
        {
            if (c == null) return;
            if (_labelLang != lang.ToString()) { _labelLang = lang.ToString(); ArabicLabel.Set(_label, UiText.Get("mom_throw_btn", lang)); _retKey = "-"; }
            bool ready = c.CanThrow;
            _canDouble = c.CanDouble;
            _face.color = ready ? UiKit.Orange : new Color(.48f, .43f, .54f);
            _icon.color = ready ? Color.white : new Color(1, 1, 1, .5f);
            _rim.color = ready ? new Color(1f, .93f, .55f) : new Color(1, 1, 1, .3f);
            _label.color = ready ? Color.white : new Color(1, 1, 1, .6f);
            _glow.enabled = ready;
            if (ready) _glow.color = new Color(1f, .72f, .25f, .5f + .25f * Mathf.Sin(Time.unscaledTime * 6.283f));
            _pulser.enabled = ready && !_down;
            _cool.fillAmount = ready ? 0f : 1f - c.ReloadFraction;
            for (int i = 0; i < _pipFill.Length; i++)
            {
                bool full = i < c.Charges, coming = i == c.Charges;
                _pipFill[i].fillAmount = full ? 1f : coming ? c.ReloadFraction : 0f;
                _pipFill[i].color = full ? new Color(.3f, .95f, .88f) : new Color(.3f, .95f, .88f, .5f);
            }
            float held = _down && !_holdFired && _canDouble ? Mathf.Clamp01((Time.unscaledTime - _downAt - .12f) / (HoldSeconds - .12f)) : 0f;
            _hold.fillAmount = held;
            Reticle(c.Finished, aim, kidHead, cam, lang);
        }

        void Reticle(bool finished, SlipperAim aim, Vector3 head, Camera cam, Lang lang)
        {
            bool show = !finished && cam != null;
            if (show)
            {
                Vector3 sp = cam.WorldToScreenPoint(head);
                Vector2 p = Vector2.zero;
                show = sp.z > .2f && RectTransformUtility.ScreenPointToLocalPointInRectangle(_area, sp, null, out p);
                if (show)
                {
                    var r = _area.rect;
                    _reticle.anchoredPosition = new Vector2(p.x + (_area.pivot.x - .5f) * r.width, p.y + (_area.pivot.y - .5f) * r.height);
                }
            }
            if (_reticle.gameObject.activeSelf != show) _reticle.gameObject.SetActive(show);
            if (!show) return;
            _ret.color = aim == SlipperAim.Green ? new Color(.3f, 1f, .42f) : aim == SlipperAim.Chance ? new Color(1f, .78f, .2f) : new Color(.85f, .85f, .9f, .55f);
            float s = aim == SlipperAim.Green ? 1.08f + .12f * Mathf.Sin(Time.unscaledTime * 12f) : aim == SlipperAim.Chance ? 1f : .82f;
            _reticle.localScale = new Vector3(s, s, 1);
            string key = aim == SlipperAim.TooFar ? "mom_far" : "";
            if (key != _retKey) { _retKey = key; ArabicLabel.Set(_retText, key.Length == 0 ? "" : UiText.Get(key, lang)); }
        }

        void Update()
        {
            if (_down && !_holdFired && _canDouble && Time.unscaledTime - _downAt >= HoldSeconds) { _holdFired = true; OnThrow?.Invoke(true); }
            if (_tut && _hand) _hand.anchoredPosition = _handBase + new Vector2(Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f)) * 45f, 0);
        }

        internal void Down()
        {
            _down = true; _holdFired = false; _downAt = Time.unscaledTime;
            UiTween.Scale(_circle, _circle.localScale, new Vector3(.9f, .9f, 1), .07f, UiEase.OutCubic);
        }

        internal void Up()
        {
            if (!_down) return;
            _down = false;
            UiTween.Scale(_circle, _circle.localScale, Vector3.one, .3f, UiEase.OutElastic);
            if (!_holdFired) OnThrow?.Invoke(false);
        }

        void OnDisable() { _down = false; _holdFired = false; if (_circle) { UiTween.Kill(_circle); _circle.localScale = Vector3.one; } }

        // ---------- the pictures, drawn once in code ----------
        /// Mom's turquoise slipper with a white strap and an orange stripe, seen from above.
        static Sprite Slipper()
        {
            if (_slipper != null) return _slipper;
            const int N = 128;
            var px = new Color32[N * N];
            Color rim = new Color(.05f, .33f, .35f), sole = new Color(.22f, .87f, .8f), strapEdge = new Color(.18f, .11f, .24f), stripe = new Color(1f, .55f, .24f);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float fx = (x + .5f) / N * 2f - 1f, fy = (y + .5f) / N * 2f - 1f;
                    float w = .36f + .08f * fy;   // a little wider at the toes (the top)
                    float d = Mathf.Sqrt((fx / w) * (fx / w) + (fy / .93f) * (fy / .93f));
                    float band = Mathf.Abs(fy - .3f);
                    bool strap = band < .19f && d < 1.12f;
                    Color c;
                    float edge;
                    if (strap) { c = band < .06f ? stripe : band > .15f ? strapEdge : Color.white; edge = Mathf.Min(1.12f - d, .19f - band); }
                    else if (d < 1f) { c = d > .84f ? rim : sole; edge = 1f - d; }
                    else { px[y * N + x] = new Color32(0, 0, 0, 0); continue; }
                    c.a = Mathf.Clamp01(edge * 40f);
                    px[y * N + x] = c;
                }
            _slipper = MakeSprite(px, N);
            return _slipper;
        }

        /// A white ring with four short ticks (the reticle, the button's rim and the hold ring).
        static Sprite Ring()
        {
            if (_ring != null) return _ring;
            const int N = 128;
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float fx = (x + .5f) / N * 2f - 1f, fy = (y + .5f) / N * 2f - 1f;
                    float d = Mathf.Sqrt(fx * fx + fy * fy);
                    float a = Mathf.Clamp01(Mathf.Min(d - .8f, .96f - d) * 60f);
                    float ax = Mathf.Abs(fx), ay = Mathf.Abs(fy);
                    bool tick = (ax < .035f && ay > .6f && ay < .82f) || (ay < .035f && ax > .6f && ax < .82f);
                    if (tick) a = 1f;
                    px[y * N + x] = new Color(1f, 1f, 1f, a);
                }
            _ring = MakeSprite(px, N);
            return _ring;
        }

        static Sprite MakeSprite(Color32[] px, int n)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Bilinear;
            t.SetPixels32(px); t.Apply();
            return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 100f);
        }
    }

    /// The throw button's own touch: down starts the hold clock, up throws (unless the hold already threw the double).
    public sealed class MomThrowTouch : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public MomThrowHud Hud;
        public void OnPointerDown(PointerEventData e) { if (Hud) Hud.Down(); }
        public void OnPointerUp(PointerEventData e) { if (Hud) Hud.Up(); }
    }
}
