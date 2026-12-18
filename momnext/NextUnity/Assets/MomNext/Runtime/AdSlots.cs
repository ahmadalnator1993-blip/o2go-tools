using System;
using MomNext.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MomNext
{
    /// On the main menu's root: keeps the bottom of the menu free for the banner (its height plus a 16 dp gap, so the Play
    /// button never sits against an ad), and shows the banner only while the menu is on screen with no popup open and no
    /// run going. The first time the menu shows after a cold start it also tries the app-open ad.
    public sealed class MenuBannerSpace : MonoBehaviour
    {
        MenuHub _hub; RectTransform _rt; Canvas _canvas;
        static bool _coldTried;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _coldTried = false;

        public static void Attach(MenuHub hub, RectTransform root)
        {
            var s = root.gameObject.AddComponent<MenuBannerSpace>();
            s._hub = hub; s._rt = root;
        }

        void OnEnable()
        {
            if (!_coldTried && Time.realtimeSinceStartup < 25f) { _coldTried = true; Monetize.TryAppOpen(true, 0); }
        }

        void Update()
        {
            if (!_canvas) _canvas = GetComponentInParent<Canvas>();
            bool inRun = _hub && _hub.Game && _hub.Game.MenuInRun;
            int px = inRun ? 0 : Monetize.BannerReservePx;
            float gap = Screen.dpi > 0 ? Screen.dpi / 160f * 16f : Screen.height * .012f;
            float scale = _canvas ? Mathf.Max(.01f, _canvas.scaleFactor) : 1f;
            float y = px > 0 ? (px + gap) / scale : 0f;
            if (Mathf.Abs(_rt.offsetMin.y - y) > .5f) _rt.offsetMin = new Vector2(_rt.offsetMin.x, y);
            Monetize.SetBanner(px > 0 && !(_hub && _hub.AnyOpen));
        }

        void OnDisable() => Monetize.SetBanner(false);
    }

    /// On the result screen: the native ad card in the empty band above the score card (its top 10 %), far from the
    /// buttons at the bottom. It comes once the card has popped in, and goes when a popup opens or the screen closes.
    public sealed class ResultNativeSlot : MonoBehaviour
    {
        MenuHub _hub; RectTransform _slot; float _showAt; bool _shown;

        public static ResultNativeSlot Attach(MenuHub hub, RectTransform panel)
        {
            var s = panel.gameObject.AddComponent<ResultNativeSlot>();
            s._hub = hub;
            s._slot = UiKit.Rect("NativeAdSlot", panel, new Vector2(.04f, .885f), new Vector2(.96f, .985f));
            return s;
        }

        void OnEnable() { _showAt = Time.unscaledTime + .8f; _shown = false; }
        void OnDisable() { if (_shown) Monetize.HideNative(); _shown = false; }

        void Update()
        {
            bool want = _hub && !_hub.AnyOpen && Time.unscaledTime >= _showAt;
            if (want == _shown) return;
            _shown = want;
            if (!want) { Monetize.HideNative(); return; }
            var c = new Vector3[4]; _slot.GetWorldCorners(c);
            var canvas = GetComponentInParent<Canvas>();
            var cam = canvas && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            Vector2 lo = RectTransformUtility.WorldToScreenPoint(cam, c[0]), hi = RectTransformUtility.WorldToScreenPoint(cam, c[2]);
            var r = new RectInt(Mathf.RoundToInt(lo.x), Mathf.RoundToInt(Screen.height - hi.y), Mathf.RoundToInt(hi.x - lo.x), Mathf.RoundToInt(hi.y - lo.y));
            Monetize.ShowNative(r, UiText.Get("ad_label", _hub.Lang));
        }
    }

    /// The skippable intro Google asks for before a rewarded interstitial: "Bonus! A short ad gives you +150 coins",
    /// counting down from 5 with a Skip button. Running out starts the ad; Skip or Back goes on without it.
    public static class BonusIntro
    {
        public const int Coins = 150, Seconds = 5;

        public static void Hook(MenuHub hub)
        {
            AdGate.BonusIntro = go => Open(hub, go);
            AdGate.BonusEarned = () => { Wallet.AddCoins(Coins); hub.Toast(UiText.Format("bonus_got", hub.Lang, Coins)); hub.Sfx("yay", .7f); };
        }

        static void Open(MenuHub hub, Action<bool> go)
        {
            if (!hub || hub.Root == null) { go(false); return; }
            bool done = false; GameObject pop = null;
            void Finish(bool ok) { if (done) return; done = true; hub.Close(pop, () => go(ok)); }
            pop = hub.Push(UiKit.Popup(hub.Root, "BonusIntro", UiText.Get("bonus_title", hub.Lang), UiKit.Purple,
                new Vector2(.08f, .34f), new Vector2(.92f, .66f), () => Finish(false), out var body));
            var msg = UiKit.Dark(body, "Msg", new Vector2(.04f, .55f), new Vector2(.96f, .95f), 40);
            ArabicLabel.Set(msg, UiText.Format("bonus_body", hub.Lang, Coins));
            var count = UiKit.Dark(body, "Count", new Vector2(.04f, .36f), new Vector2(.96f, .55f), 34);
            var skip = UiKit.Btn(body, "Skip", new Vector2(.2f, .05f), new Vector2(.8f, .3f), UiKit.Slate, 40);
            UiKit.Label(skip, UiText.Get("bonus_skip", hub.Lang));
            skip.onClick.AddListener(() => Finish(false));
            var t = pop.AddComponent<BonusCountdown>();
            t.Count = count; t.Lang = hub.Lang; t.Done = () => Finish(true);
            t.Gone = () => { if (done) return; done = true; go(false); };   // closed some other way (the Back key)
        }

        sealed class BonusCountdown : MonoBehaviour
        {
            public Text Count; public Lang Lang; public Action Done, Gone;
            float _end; int _shown = -1;
            void Start() => _end = Time.unscaledTime + Seconds;
            void Update()
            {
                int left = Mathf.CeilToInt(_end - Time.unscaledTime);
                if (left != _shown && Count) { _shown = left; ArabicLabel.Set(Count, UiText.Format("bonus_in", Lang, Mathf.Max(left, 0))); }
                if (left <= 0 && Done != null) { var d = Done; Done = null; d(); }
            }
            void OnDestroy() { var g = Gone; Gone = null; g?.Invoke(); }
        }
    }
}
