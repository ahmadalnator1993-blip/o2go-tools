using MomNext.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MomNext
{
    /// The film look over the capture endings and the intro card: black letterbox bars, the red "slow-mo" tag, the big
    /// impact word that pops over the kid's head, the caption, the "tap to skip" hint and the intro's question card.
    /// Built at runtime on the HUD canvas with UiKit, so it follows the menus' look.
    public sealed class CineOverlay : MonoBehaviour
    {
        RectTransform _top, _bottom, _impactRt;
        Text _tag, _impact, _caption, _skip, _q, _reason;
        GameObject _card;
        Canvas _canvas;
        float _bars, _barsWant, _impactT = -1, _captionT;
        public bool Open => gameObject.activeSelf;

        public static CineOverlay Create(Canvas canvas)
        {
            var root = UiKit.Rect("CineOverlay", canvas.transform, Vector2.zero, Vector2.one);
            var o = root.gameObject.AddComponent<CineOverlay>(); o._canvas = canvas;
            o._top = UiKit.Img(root, "BarTop", new Vector2(0, 1), new Vector2(1, 1.1f), Color.black).rectTransform;
            o._bottom = UiKit.Img(root, "BarBottom", new Vector2(0, -.1f), new Vector2(1, 0), Color.black).rectTransform;
            foreach (var bar in new[] { o._top, o._bottom }) { var im = bar.GetComponent<Image>(); im.sprite = null; im.type = Image.Type.Simple; }
            o._tag = UiKit.Txt(root, "SlowMo", new Vector2(.05f, .86f), new Vector2(.6f, .895f), 40, TextAnchor.MiddleLeft, new Color(1f, .32f, .32f));
            o._impact = UiKit.Txt(root, "Impact", new Vector2(.5f, .5f), new Vector2(.5f, .5f), 120, TextAnchor.MiddleCenter, new Color(1f, .92f, .23f));
            o._impactRt = o._impact.rectTransform; o._impactRt.sizeDelta = new Vector2(1000, 220);
            Outline(o._impact, 6);
            o._caption = UiKit.Txt(root, "Caption", new Vector2(.04f, .115f), new Vector2(.96f, .19f), 56, TextAnchor.MiddleCenter, new Color(1f, .92f, .23f));
            Outline(o._caption, 4);
            o._skip = UiKit.Txt(root, "Skip", new Vector2(.5f, .015f), new Vector2(.96f, .07f), 34, TextAnchor.MiddleRight, new Color(1, 1, 1, .7f));
            // the intro card: "Why is Mom chasing you?" and the reason, then RUN!!!
            var card = UiKit.Img(root, "IntroCard", new Vector2(.07f, .7f), new Vector2(.93f, .84f), new Color(1f, .97f, .9f, .96f));
            o._card = card.gameObject;
            var sh = card.gameObject.AddComponent<Shadow>(); sh.effectDistance = new Vector2(0, -8); sh.effectColor = new Color(0, 0, 0, .3f);
            o._q = UiKit.Txt(card.transform, "Q", new Vector2(.05f, .62f), new Vector2(.95f, .94f), 44, TextAnchor.MiddleCenter, new Color(.55f, .43f, .39f));
            o._reason = UiKit.Txt(card.transform, "Reason", new Vector2(.04f, .06f), new Vector2(.96f, .64f), 72, TextAnchor.MiddleCenter, new Color(.2f, .14f, .1f));
            root.gameObject.SetActive(false);
            return o;
        }

        static void Outline(Text t, float d)
        {
            var ol = t.gameObject.AddComponent<Outline>(); ol.effectDistance = new Vector2(d, -d); ol.effectColor = new Color(.15f, .05f, 0, .9f);
        }

        /// Bars in, tag on: the start of an ending.
        public void BeginEnding(Lang lang, bool canSkip)
        {
            gameObject.SetActive(true); transform.SetAsLastSibling();
            _card.SetActive(false);
            _barsWant = 1; _impactT = -1; _captionT = 0;
            _impact.gameObject.SetActive(false); _caption.gameObject.SetActive(false);
            _tag.gameObject.SetActive(true); ArabicLabel.Set(_tag, EndingText.Get("slowmo", lang));
            _skip.gameObject.SetActive(canSkip); if (canSkip) ArabicLabel.Set(_skip, EndingText.Get("tap_skip", lang));
        }

        public void Impact(string word, string caption)
        {
            _tag.gameObject.SetActive(false);
            _impact.gameObject.SetActive(true); ArabicLabel.Set(_impact, word); _impactT = 0;
            _caption.gameObject.SetActive(true); ArabicLabel.Set(_caption, caption); _captionT = 0;
        }

        /// The intro card: the question and the reason, then (Run) the shout.
        public void BeginIntro(string question, string reason)
        {
            gameObject.SetActive(true); transform.SetAsLastSibling();
            _barsWant = 1; _tag.gameObject.SetActive(false); _impact.gameObject.SetActive(false); _caption.gameObject.SetActive(false); _skip.gameObject.SetActive(false);
            _card.SetActive(true); _card.transform.localScale = Vector3.one;
            ArabicLabel.Set(_q, question); ArabicLabel.Set(_reason, reason); _reason.color = new Color(.2f, .14f, .1f);
        }

        public void IntroRun(string shout)
        {
            ArabicLabel.Set(_q, ""); ArabicLabel.Set(_reason, shout); _reason.color = new Color(.86f, .16f, .12f);
            _card.transform.localScale = Vector3.one * 1.15f;
        }

        public void Hide() { _barsWant = 0; _bars = 0; Bars(0); gameObject.SetActive(false); }

        /// Unscaled seconds; head is the kid's head in the world, for the impact word.
        public void Tick(float dt, Camera cam, Vector3 head)
        {
            _bars = Mathf.MoveTowards(_bars, _barsWant, dt * 4f); Bars(_bars);
            if (_tag.gameObject.activeSelf) _tag.color = new Color(1f, .32f, .32f, .55f + .45f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3)));
            if (_card.activeSelf) _card.transform.localScale = Vector3.Lerp(_card.transform.localScale, Vector3.one, dt * 6);
            if (_impactT >= 0)
            {
                _impactT += dt;
                float pop = _impactT < .12f ? Mathf.Lerp(1.7f, 1f, _impactT / .12f) : 1f + (_impactT - .12f) * .2f;
                _impactRt.localScale = Vector3.one * pop;
                var c = _impact.color; c.a = Mathf.Clamp01(1 - (_impactT - .4f) / 1.2f); _impact.color = c;
                if (cam != null && _canvas != null)
                {
                    var sp = cam.WorldToScreenPoint(head + Vector3.up * .75f);
                    var rt = (RectTransform)transform;
                    if (sp.z > 0 && RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, sp, _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera, out var lp))
                    {
                        float hw = rt.rect.width * .5f - 380, hh = rt.rect.height * .5f - 260;   // keep the word on screen
                        _impactRt.anchoredPosition = new Vector2(Mathf.Clamp(lp.x, -hw, hw), Mathf.Clamp(lp.y, -hh, hh));
                    }
                }
                if (_impactT > 1.7f) { _impactT = -1; _impact.gameObject.SetActive(false); }
            }
            if (_caption.gameObject.activeSelf) { _captionT += dt; var c = _caption.color; c.a = Mathf.Clamp01(_captionT * 5); _caption.color = c; }
        }

        void Bars(float k)
        {
            float h = .1f * Mathf.SmoothStep(0, 1, k);
            _top.anchorMin = new Vector2(0, 1 - h); _top.anchorMax = new Vector2(1, 1 + .001f);
            _bottom.anchorMin = new Vector2(0, -.001f); _bottom.anchorMax = new Vector2(1, h);
        }
    }
}
