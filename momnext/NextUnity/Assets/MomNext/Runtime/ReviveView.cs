using MomNext.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MomNext
{
    /// The second-chance offer when Mom catches the kid, «تيتا بتنقذك!»: Teta on the card (her white headscarf with little
    /// flowers, her glasses, a glass of tea and a plate of ka'ek beside her), the run's distance against the best one, the
    /// four-second ring counting down, "Teta, help me!" (one rewarded ad), "pay one or two sweets" (or the mood wheel's free
    /// kiss) and a quiet "no thanks". Once a run. Built with UiKit on the HUD canvas, every shape drawn in code.
    /// The card's children "Left", "Ad" and "Coins" keep their names: today's free chance (HaraGame.Feel2.cs) finds them.
    public sealed class ReviveView : MonoBehaviour
    {
        public System.Action OnAd, OnCoins, OnNo;
        Image _ring; Text _title, _count, _left; Button _ad, _coins, _no;
        RectTransform _card, _teta, _steam;
        float _pop, _t;
        // the run against the best (SetRun)
        RectTransform _bar, _barKid; Image _barFill; Text _barText, _recordText; GameObject _record;
        float _barShown, _barWant; Lang _lang;

        static readonly Color Paper = new Color(1f, .97f, .9f, .98f), Brown = new Color(.29f, .18f, .1f), Scarf = new Color(.99f, .98f, .96f);

        public static ReviveView Create(Canvas canvas)
        {
            var root = UiKit.Rect("ReviveView", canvas.transform, Vector2.zero, Vector2.one);
            var v = root.gameObject.AddComponent<ReviveView>();
            var dim = root.gameObject.AddComponent<Image>(); dim.color = new Color(0, 0, 0, .55f); dim.raycastTarget = true;   // swipes don't reach the run
            var card = UiKit.Img(root, "Card", new Vector2(.06f, .22f), new Vector2(.94f, .76f), Paper, true);
            v._card = card.rectTransform;
            var sh = card.gameObject.AddComponent<Shadow>(); sh.effectDistance = new Vector2(0, -10); sh.effectColor = new Color(0, 0, 0, .35f);
            var c = card.transform;
            // a warm band behind Teta and the ring, like the light in her kitchen
            UiKit.Img(c, "Glow", new Vector2(.03f, .6f), new Vector2(.97f, .9f), new Color(1f, .86f, .62f, .55f));

            // ---- the header ribbon ----
            var rb = UiKit.Rect("Ribbon", c, new Vector2(.08f, .9f), new Vector2(.92f, 1.03f));
            var ri = rb.gameObject.AddComponent<Image>(); ri.color = new Color(.86f, .2f, .26f); ri.raycastTarget = false;
            var rs = UiKit.Spr("ui_ribbon"); if (rs != null) { ri.sprite = rs; ri.type = Image.Type.Sliced; }
            v._title = UiKit.Title(rb, "Title", new Vector2(.12f, .16f), new Vector2(.88f, .92f), 62);

            // ---- Teta, her tea and her ka'ek ----
            v._teta = UiKit.Rect("Teta", c, new Vector2(.27f, .745f), new Vector2(.27f, .745f)); v._teta.sizeDelta = new Vector2(300, 300);
            DrawTeta(v._teta);
            var table = UiKit.Rect("TeaTable", c, new Vector2(.5f, .68f), new Vector2(.5f, .68f)); table.sizeDelta = new Vector2(170, 130);
            v._steam = DrawTea(table);

            // ---- the ring (kept from before) ----
            var ringRt = UiKit.Rect("Ring", c, new Vector2(.77f, .745f), new Vector2(.77f, .745f)); ringRt.sizeDelta = new Vector2(230, 230);
            var back = ringRt.gameObject.AddComponent<Image>(); back.sprite = UiKit.Spr("ui_circle"); back.color = new Color(1, 1, 1, .85f); back.raycastTarget = false;
            var trackRt = UiKit.Rect("Track", ringRt, Vector2.zero, Vector2.one);
            var track = trackRt.gameObject.AddComponent<Image>(); track.sprite = RingSprite(); track.color = new Color(0, 0, 0, .12f); track.raycastTarget = false;
            var fillRt = UiKit.Rect("Fill", ringRt, Vector2.zero, Vector2.one);
            v._ring = fillRt.gameObject.AddComponent<Image>(); v._ring.sprite = RingSprite(); v._ring.raycastTarget = false;
            v._ring.type = Image.Type.Filled; v._ring.fillMethod = Image.FillMethod.Radial360; v._ring.fillOrigin = (int)Image.Origin360.Top; v._ring.fillClockwise = false;
            v._count = UiKit.Txt(ringRt, "Count", new Vector2(.1f, .1f), new Vector2(.9f, .9f), 104, TextAnchor.MiddleCenter, Brown);

            // ---- this run against the best ----
            v._barText = UiKit.Txt(c, "RunText", new Vector2(.06f, .572f), new Vector2(.94f, .612f), 30, TextAnchor.MiddleCenter, new Color(.45f, .3f, .2f));
            v._bar = UiKit.Rect("RunBar", c, new Vector2(.08f, .535f), new Vector2(.92f, .566f));
            UiKit.Img(v._bar, "Track", Vector2.zero, Vector2.one, new Color(.35f, .22f, .12f, .16f));
            v._barFill = UiKit.Img(v._bar, "Fill", Vector2.zero, new Vector2(0, 1), new Color(.33f, .78f, .38f));
            var flag = UiKit.Icon(v._bar, "Best", "flag", new Vector2(1, .5f), new Vector2(1, .5f)); flag.rectTransform.sizeDelta = new Vector2(56, 56);
            flag.rectTransform.anchoredPosition = new Vector2(-4, 26);
            v._barKid = UiKit.Rect("Kid", v._bar, new Vector2(0, .5f), new Vector2(0, .5f)); v._barKid.sizeDelta = new Vector2(44, 44);
            var dot = v._barKid.gameObject.AddComponent<Image>(); dot.sprite = UiKit.Spr("ui_circle"); dot.color = new Color(1f, .79f, .2f); dot.raycastTarget = false;
            dot.gameObject.AddComponent<Outline>().effectColor = new Color(.3f, .18f, .08f, .8f);
            var rec = UiKit.Img(c, "Record", new Vector2(.63f, .57f), new Vector2(.96f, .625f), new Color(1f, .79f, .2f));
            UiKit.Icon(rec.transform, "Star", "star", new Vector2(.03f, .08f), new Vector2(.24f, .92f));
            v._recordText = UiKit.Txt(rec.transform, "RecordText", new Vector2(.22f, .04f), new Vector2(.98f, .96f), 30, TextAnchor.MiddleCenter, Brown);
            v._record = rec.gameObject; v._record.SetActive(false);
            v._bar.gameObject.SetActive(false); v._barText.gameObject.SetActive(false);

            // ---- the buttons (names kept: the daily chance looks them up) ----
            v._left = UiKit.Txt(c, "Left", new Vector2(.05f, .42f), new Vector2(.95f, .52f), 34, TextAnchor.MiddleCenter, new Color(.45f, .36f, .3f));
            v._ad = UiKit.Btn(c, "Ad", new Vector2(.08f, .27f), new Vector2(.92f, .40f), new Color(.4f, .85f, .35f), 46);
            var adLabel = v._ad.GetComponentInChildren<Text>(true);
            if (adLabel) { adLabel.rectTransform.anchorMin = new Vector2(.2f, .14f); adLabel.rectTransform.anchorMax = new Vector2(.95f, .96f); }
            DrawFilm(v._ad.transform);
            v._coins = UiKit.Btn(c, "Coins", new Vector2(.08f, .13f), new Vector2(.92f, .255f), new Color(1f, .8f, .2f), 46);
            v._no = UiKit.Btn(c, "No", new Vector2(.32f, .025f), new Vector2(.68f, .105f), new Color(.84f, .8f, .76f), 30);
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
            _lang = lang;
            gameObject.SetActive(true); transform.SetAsLastSibling();
            ArabicLabel.Set(_title, UiText.Get("teta_title", lang));
            ArabicLabel.Set(_left, UiText.Get("sorry_sub", lang) + "   |   " + UiText.Format("sorry_have", lang, sweets));
            _ad.gameObject.SetActive(adReady);
            UiKit.Label(_ad, UiText.Get("teta_ad", lang));
            _coins.gameObject.SetActive(true);
            _coins.interactable = freeKiss || sweets >= cost;
            UiKit.Label(_coins, freeKiss ? UiText.Get("sorry_free", lang) : UiText.Format("sorry_pay", lang, cost));
            UiKit.Label(_no, UiText.Get("teta_no", lang));
            _bar.gameObject.SetActive(false); _barText.gameObject.SetActive(false); _record.SetActive(false);   // until SetRun
            _pop = 0; _card.localScale = Vector3.one * .7f;
            Tick(1, ReviveRules.OfferSeconds, 0);
        }

        /// Optional, after Show: this run's metres against the best before it. The bar fills up to the run; past the best it
        /// is full and gold with «رقم جديد!», else it says how far the record still is.
        public void SetRun(int metres, int best)
        {
            metres = Mathf.Max(0, metres); best = Mathf.Max(0, best);
            bool record = metres > best;
            _bar.gameObject.SetActive(true); _barText.gameObject.SetActive(true); _record.SetActive(record);
            _barWant = best <= 0 ? 1f : Mathf.Clamp01(metres / (float)best);
            _barShown = 0;
            _barFill.color = record ? new Color(1f, .74f, .16f) : new Color(.33f, .78f, .38f);
            string line = best <= 0 ? UiText.Get("teta_first", _lang)
                : record ? UiText.Format("teta_dist", _lang, metres, best)
                : UiText.Format("teta_left", _lang, best - metres) + "  ·  " + UiText.Format("teta_dist", _lang, metres, best);
            // with the gold «رقم جديد!» badge on the right the line keeps to the left
            _barText.rectTransform.anchorMax = new Vector2(record ? .62f : .94f, _barText.rectTransform.anchorMax.y);
            ArabicLabel.Set(_barText, line);
            ArabicLabel.Set(_recordText, UiText.Get("teta_record", _lang));
            if (record) UiTween.Pop(_record.transform, .35f, .4f);
            Bar(0);
        }

        /// k: fraction of the countdown left; seconds: shown as a whole number. dt animates the card's pop, Teta and the bar.
        public void Tick(float k, float seconds, float dt)
        {
            _ring.fillAmount = Mathf.Clamp01(k);
            _ring.color = Color.Lerp(new Color(.9f, .2f, .15f), new Color(1f, .7f, .1f), Mathf.Clamp01(k * 1.4f));
            _count.text = Mathf.Max(0, Mathf.CeilToInt(seconds)).ToString();
            _pop = Mathf.Min(1, _pop + dt * 6);
            float s = _pop < 1 ? Mathf.Lerp(.7f, 1.06f, _pop) : 1f;
            _card.localScale = Vector3.Lerp(_card.localScale, Vector3.one * s, Mathf.Clamp01(dt * 14 + (_pop >= 1 ? .2f : 0)));
            _t += dt;
            if (_teta) _teta.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(_t * 2.4f) * 3f);   // she rocks a little, calling him over
            if (_steam)
                for (int i = 0; i < _steam.childCount; i++)
                {
                    var w = (RectTransform)_steam.GetChild(i);
                    float u = Mathf.Repeat(_t * .6f + i * .33f, 1f);
                    w.anchoredPosition = new Vector2(Mathf.Sin((u + i) * 6f) * 6f, u * 40f);
                    var im = w.GetComponent<Image>(); if (im) im.color = new Color(1, 1, 1, .55f * (1 - u));
                }
            if (_bar && _bar.gameObject.activeSelf && _barShown < _barWant) { _barShown = Mathf.MoveTowards(_barShown, _barWant, dt * 1.6f); Bar(_barShown); }
        }

        void Bar(float k)
        {
            k = Mathf.Clamp01(k);
            _barFill.rectTransform.anchorMax = new Vector2(k, 1);
            _barFill.rectTransform.offsetMax = Vector2.zero;
            _barKid.anchorMin = _barKid.anchorMax = new Vector2(k, .5f);
            _barKid.anchoredPosition = Vector2.zero;
        }

        /// While the ad plays the buttons wait.
        public void Busy(bool busy) { _ad.interactable = !busy; _no.interactable = !busy; if (busy) _coins.interactable = false; }

        public void Hide() => gameObject.SetActive(false);

        // ------------------------------------------------------------------ the drawings

        static Image Shape(Transform p, string name, Sprite sp, Vector2 min, Vector2 max, Color c)
        {
            var i = UiKit.Rect(name, p, min, max).gameObject.AddComponent<Image>();
            i.sprite = sp; i.type = Image.Type.Simple; i.color = c; i.raycastTarget = false;
            return i;
        }

        static Image Dot(Transform p, string name, Vector2 centre, float size, Color c)
            => Shape(p, name, UiKit.Spr("ui_circle"), centre - Vector2.one * (size / 2), centre + Vector2.one * (size / 2), c);

        /// Teta in a square: her plum dress, the white headscarf with small flower dots round her round face, her glasses,
        /// rosy cheeks and a smile.
        static void DrawTeta(RectTransform r)
        {
            var circle = UiKit.Spr("ui_circle");
            var dress = UiKit.Img(r, "Dress", new Vector2(.12f, -.04f), new Vector2(.88f, .3f), new Color(.55f, .22f, .38f));
            UiKit.Img(dress.transform, "Collar", new Vector2(.38f, .62f), new Vector2(.62f, 1f), new Color(.95f, .86f, .7f));
            UiKit.Img(r, "Drape", new Vector2(.17f, .14f), new Vector2(.83f, .46f), Scarf);
            var scarf = Shape(r, "Scarf", circle, new Vector2(.17f, .2f), new Vector2(.83f, .9f), Scarf);
            scarf.gameObject.AddComponent<Outline>().effectColor = new Color(.6f, .55f, .5f, .45f);
            Shape(r, "Face", circle, new Vector2(.29f, .32f), new Vector2(.71f, .76f), new Color(.97f, .8f, .66f));
            UiKit.Img(r, "Brow", new Vector2(.27f, .68f), new Vector2(.73f, .8f), Scarf);   // the scarf's edge on her forehead
            // little flowers on the scarf
            Color[] petals = { new Color(1f, .55f, .7f), new Color(.45f, .65f, 1f), new Color(1f, .75f, .3f) };
            Vector2[] at = { new Vector2(.23f, .62f), new Vector2(.77f, .62f), new Vector2(.3f, .83f), new Vector2(.7f, .83f), new Vector2(.5f, .86f), new Vector2(.22f, .4f), new Vector2(.78f, .4f), new Vector2(.36f, .22f), new Vector2(.64f, .22f) };
            for (int i = 0; i < at.Length; i++)
            {
                Dot(r, "Flower" + i, at[i], .055f, petals[i % petals.Length]);
                Dot(r, "Heart" + i, at[i], .02f, new Color(1f, .95f, .6f));
            }
            // cheeks, eyes and the glasses
            Dot(r, "CheekL", new Vector2(.37f, .44f), .08f, new Color(1f, .5f, .5f, .45f));
            Dot(r, "CheekR", new Vector2(.63f, .44f), .08f, new Color(1f, .5f, .5f, .45f));
            Dot(r, "EyeL", new Vector2(.41f, .56f), .03f, Brown);
            Dot(r, "EyeR", new Vector2(.59f, .56f), .03f, Brown);
            var frame = new Color(.36f, .24f, .16f);
            Shape(r, "LensL", RingSprite(), new Vector2(.34f, .49f), new Vector2(.48f, .63f), frame);
            Shape(r, "LensR", RingSprite(), new Vector2(.52f, .49f), new Vector2(.66f, .63f), frame);
            UiKit.Img(r, "Bridge", new Vector2(.475f, .552f), new Vector2(.525f, .57f), frame);
            var smile = Shape(r, "Smile", RingSprite(), new Vector2(.42f, .34f), new Vector2(.58f, .5f), new Color(.7f, .3f, .28f));
            smile.type = Image.Type.Filled; smile.fillMethod = Image.FillMethod.Radial360; smile.fillOrigin = (int)Image.Origin360.Bottom;
            smile.fillClockwise = true; smile.fillAmount = .25f; smile.rectTransform.localEulerAngles = new Vector3(0, 0, 45);   // the bottom quarter
        }

        /// A glass of tea on its saucer and a plate of sesame ka'ek beside it; returns the steam (three wisps Tick moves).
        static RectTransform DrawTea(RectTransform r)
        {
            var circle = UiKit.Spr("ui_circle");
            var plate = Shape(r, "Plate", circle, new Vector2(0f, 0f), new Vector2(.62f, .34f), new Color(.93f, .92f, .88f));
            plate.gameObject.AddComponent<Outline>().effectColor = new Color(.5f, .45f, .4f, .5f);
            var kaek = new Color(.82f, .56f, .27f);
            Shape(r, "Kaek1", RingSprite(), new Vector2(.06f, .1f), new Vector2(.34f, .38f), kaek);
            Shape(r, "Kaek2", RingSprite(), new Vector2(.28f, .12f), new Vector2(.56f, .4f), kaek);
            for (int i = 0; i < 6; i++) Dot(r, "Sesame" + i, new Vector2(.13f + i * .07f, .26f + (i % 2) * .05f), .025f, new Color(1f, .95f, .8f));
            Shape(r, "Saucer", circle, new Vector2(.6f, 0f), new Vector2(1f, .16f), new Color(.96f, .95f, .92f));
            var glass = UiKit.Img(r, "Glass", new Vector2(.68f, .08f), new Vector2(.92f, .7f), new Color(.85f, .93f, 1f, .75f));
            UiKit.Img(glass.transform, "Tea", new Vector2(.1f, .06f), new Vector2(.9f, .74f), new Color(.72f, .2f, .1f, .9f));
            UiKit.Img(glass.transform, "Shine", new Vector2(.16f, .2f), new Vector2(.3f, .9f), new Color(1, 1, 1, .55f));
            var steam = UiKit.Rect("Steam", r, new Vector2(.8f, .72f), new Vector2(.8f, .72f));
            for (int i = 0; i < 3; i++)
            {
                var w = Shape(steam, "Wisp" + i, circle, new Vector2(.5f, 0), new Vector2(.5f, 0), new Color(1, 1, 1, .5f)).rectTransform;
                w.sizeDelta = new Vector2(14, 22);
            }
            return steam;
        }

        /// A small film strip at the start of the ad button.
        static void DrawFilm(Transform b)
        {
            var film = UiKit.Rect("Film", b, new Vector2(.05f, .22f), new Vector2(.19f, .82f));
            var strip = film.gameObject.AddComponent<Image>(); strip.color = new Color(.18f, .16f, .2f); strip.raycastTarget = false;
            for (int i = 0; i < 3; i++)
            {
                float y = .1f + i * .3f;
                UiKit.Img(film, "HoleL" + i, new Vector2(.08f, y), new Vector2(.24f, y + .16f), Color.white);
                UiKit.Img(film, "HoleR" + i, new Vector2(.76f, y), new Vector2(.92f, y + .16f), Color.white);
            }
            UiKit.Img(film, "Frame", new Vector2(.32f, .18f), new Vector2(.68f, .82f), new Color(.6f, .85f, 1f));
        }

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
