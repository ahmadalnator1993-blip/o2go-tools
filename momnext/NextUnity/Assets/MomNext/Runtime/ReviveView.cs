using MomNext.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MomNext
{
    /// The second-chance offer when Mom catches the kid: «بوس إيد أمك», a four-second ring counting down, "watch an ad",
    /// "pay one or two sweets" (or the mood wheel's free kiss) and "no thanks". Once a run. Built with UiKit on the HUD canvas.
    public sealed class ReviveView : MonoBehaviour
    {
        public System.Action OnAd, OnCoins, OnNo;
        Image _ring; Text _title, _count, _left; Button _ad, _coins, _no;
        RectTransform _card;
        float _pop;

        public static ReviveView Create(Canvas canvas)
        {
            var root = UiKit.Rect("ReviveView", canvas.transform, Vector2.zero, Vector2.one);
            var v = root.gameObject.AddComponent<ReviveView>();
            var dim = root.gameObject.AddComponent<Image>(); dim.color = new Color(0, 0, 0, .55f); dim.raycastTarget = true;   // swipes don't reach the run
            var card = UiKit.Img(root, "Card", new Vector2(.08f, .27f), new Vector2(.92f, .74f), new Color(1f, .97f, .9f, .98f), true);
            v._card = card.rectTransform;
            var sh = card.gameObject.AddComponent<Shadow>(); sh.effectDistance = new Vector2(0, -10); sh.effectColor = new Color(0, 0, 0, .35f);
            var c = card.transform;
            v._title = UiKit.Txt(c, "Title", new Vector2(.05f, .84f), new Vector2(.95f, .97f), 64, TextAnchor.MiddleCenter, new Color(.8f, .15f, .1f));

            var ringRt = UiKit.Rect("Ring", c, new Vector2(.5f, .64f), new Vector2(.5f, .64f)); ringRt.sizeDelta = new Vector2(250, 250);
            var track = ringRt.gameObject.AddComponent<Image>(); track.sprite = RingSprite(); track.color = new Color(0, 0, 0, .12f); track.raycastTarget = false;
            var fillRt = UiKit.Rect("Fill", ringRt, Vector2.zero, Vector2.one);
            v._ring = fillRt.gameObject.AddComponent<Image>(); v._ring.sprite = RingSprite(); v._ring.raycastTarget = false;
            v._ring.type = Image.Type.Filled; v._ring.fillMethod = Image.FillMethod.Radial360; v._ring.fillOrigin = (int)Image.Origin360.Top; v._ring.fillClockwise = false;
            v._count = UiKit.Txt(ringRt, "Count", new Vector2(.1f, .1f), new Vector2(.9f, .9f), 110, TextAnchor.MiddleCenter, new Color(.25f, .18f, .12f));

            v._left = UiKit.Txt(c, "Left", new Vector2(.05f, .42f), new Vector2(.95f, .49f), 36, TextAnchor.MiddleCenter, new Color(.45f, .36f, .3f));
            v._ad = UiKit.Btn(c, "Ad", new Vector2(.08f, .27f), new Vector2(.92f, .40f), new Color(.4f, .85f, .35f), 46);
            v._coins = UiKit.Btn(c, "Coins", new Vector2(.08f, .13f), new Vector2(.92f, .255f), new Color(1f, .8f, .2f), 46);
            v._no = UiKit.Btn(c, "No", new Vector2(.3f, .02f), new Vector2(.7f, .11f), new Color(.85f, .82f, .78f), 34);
            v._ad.onClick.AddListener(() => v.OnAd?.Invoke());
            v._coins.onClick.AddListener(() => v.OnCoins?.Invoke());
            v._no.onClick.AddListener(() => v.OnNo?.Invoke());
            root.gameObject.SetActive(false);
            return v;
        }

        /// «بوس إيد أمك» (deep study #8): once a run, paid with one or two sweets (never more), the mood wheel's free kiss,
        /// or one rewarded ad. sweets is what the jar holds; freeKiss: the wheel left a free revive in the jar.
        public void Show(Lang lang, bool girl, bool adReady, int cost, int sweets, bool freeKiss)
        {
            gameObject.SetActive(true); transform.SetAsLastSibling();
            ArabicLabel.Set(_title, UiText.Get("sorry_title", lang));
            ArabicLabel.Set(_left, UiText.Get("sorry_sub", lang) + "   |   " + UiText.Format("sorry_have", lang, sweets));
            _ad.gameObject.SetActive(adReady);
            UiKit.Label(_ad, UiText.Get("sorry_ad", lang));
            _coins.gameObject.SetActive(true);
            _coins.interactable = freeKiss || sweets >= cost;
            UiKit.Label(_coins, freeKiss ? UiText.Get("sorry_free", lang) : UiText.Format("sorry_pay", lang, cost));
            UiKit.Label(_no, UiText.Get("sorry_no", lang));
            _pop = 0; _card.localScale = Vector3.one * .7f;
            Tick(1, ReviveRules.OfferSeconds, 0);
        }

        /// k: fraction of the countdown left; seconds: shown as a whole number. dt animates the card's pop.
        public void Tick(float k, float seconds, float dt)
        {
            _ring.fillAmount = Mathf.Clamp01(k);
            _ring.color = Color.Lerp(new Color(.9f, .2f, .15f), new Color(1f, .7f, .1f), Mathf.Clamp01(k * 1.4f));
            _count.text = Mathf.Max(0, Mathf.CeilToInt(seconds)).ToString();
            _pop = Mathf.Min(1, _pop + dt * 6);
            float s = _pop < 1 ? Mathf.Lerp(.7f, 1.06f, _pop) : 1f;
            _card.localScale = Vector3.Lerp(_card.localScale, Vector3.one * s, Mathf.Clamp01(dt * 14 + (_pop >= 1 ? .2f : 0)));
        }

        /// While the ad plays the buttons wait.
        public void Busy(bool busy) { _ad.interactable = !busy; _no.interactable = !busy; if (busy) _coins.interactable = false; }

        public void Hide() => gameObject.SetActive(false);

        static Sprite _ringSprite;
        static Sprite RingSprite()
        {
            if (_ringSprite != null) return _ringSprite;
            const int N = 128; const float outer = 62, inner = 47;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "ReviveRing" };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = x + .5f - N / 2f, dy = y + .5f - N / 2f, r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(outer - r + .5f) * Mathf.Clamp01(r - inner + .5f);
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            _ringSprite = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(.5f, .5f), 100);
            return _ringSprite;
        }
    }
}
