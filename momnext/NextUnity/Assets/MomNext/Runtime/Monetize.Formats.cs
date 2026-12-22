using System;
using MomNext.Core;
using UnityEngine;

namespace MomNext
{
    /// The other ad formats (Assets/Plugins/Android/MomMoreAds.java; on iPhone the same in Assets/Plugins/iOS/MomMonetize.m
    /// through MonetizeIos, with the same messages back to MonetizeHost): a bottom banner on the main menu only, an app-open ad
    /// when the player comes back to the game, a rewarded interstitial after a skippable "bonus" intro on leaving the result
    /// screen, and a native ad card at the top of the result screen. None of them shows during a run, on the first day of
    /// play (the banner and the native card excepted) or after no_ads. Debug builds use Google's public test units; the
    /// release AAB (MOM_REAL_ADS) and the iPhone build use the game's own AdMob units, and a format whose unit is empty stays off.
    public static partial class Monetize
    {
        public const string MoreAdsClass = "com.techevo.momnext.MomMoreAds";
#if UNITY_IOS && (MOM_TEST_ADS || MOM_AD_PREVIEW)
        // iOS Simulator ad test only (IosBuild.BuildXcodeSimTest): Google's public iOS sample units, never in a store build
        public const string BannerUnit = "ca-app-pub-3940256099942544/2435281174";        // Google's iOS test adaptive banner
        public const string AppOpenUnit = "ca-app-pub-3940256099942544/5575463023";       // Google's iOS test app open
        public const string RewardedInterUnit = "ca-app-pub-3940256099942544/6978759866"; // Google's iOS test rewarded interstitial
        public const string NativeUnit = "ca-app-pub-3940256099942544/3986624511";        // Google's iOS test native advanced
#elif UNITY_IOS
        // iPhone: the game's own AdMob units (app Run from Mom iOS). Never Google's test ids in a store build.
        public const string BannerUnit = "ca-app-pub-4647899953334911/1442436842";        // menu_banner
        public const string AppOpenUnit = "ca-app-pub-4647899953334911/3087204359";       // app_open
        public const string RewardedInterUnit = "ca-app-pub-4647899953334911/5521796004"; // run_end_bonus
        public const string NativeUnit = "ca-app-pub-4647899953334911/1582550996";        // result_native
#elif MOM_REAL_ADS
        // the game's own AdMob units (app Run from your mom, Android), made 18 Dec 2026
        public const string BannerUnit = "ca-app-pub-4647899953334911/4109587508";        // menu_banner
        public const string AppOpenUnit = "ca-app-pub-4647899953334911/6536440296";       // app_open
        public const string RewardedInterUnit = "ca-app-pub-4647899953334911/1452826540"; // run_end_bonus
        public const string NativeUnit = "ca-app-pub-4647899953334911/8978770801";        // result_native
#else
        public const string BannerUnit = "ca-app-pub-3940256099942544/9214589741";        // Google's test adaptive banner
        public const string AppOpenUnit = "ca-app-pub-3940256099942544/9257395921";       // Google's test app open
        public const string RewardedInterUnit = "ca-app-pub-3940256099942544/5354046379"; // Google's test rewarded interstitial
        public const string NativeUnit = "ca-app-pub-3940256099942544/2247696110";        // Google's test native advanced
#endif

        static bool _bannerWant, _bannerSent, _riReady, _nativeShown;
        static int _bannerPx, _bannerReserve = -1;
        static Action<bool> _riDone;
        static float _riSince;
        static Action _appOpenDone;
        static float _appOpenSince;
        static readonly AppOpenPacer _appOpen = new AppOpenPacer();

#if MOM_TEST_ADS
        /// iOS Simulator ad test (SimAdTest): app-open ads shown and closed so far.
        public static int SimAppOpensShown;
#endif

        /// Set by the game: true while a run (or its cut-scene) is going, so no full-screen ad can open over play.
        public static Func<bool> InGameplay;

        static void ResetFormats()
        {
            _bannerWant = _bannerSent = _riReady = _nativeShown = false; _bannerPx = 0; _bannerReserve = -1;
            _riDone = null; _appOpenDone = null; _appOpen.Last = double.NegativeInfinity; InGameplay = null;
        }

        static bool FormatsOn => !NoAds;

        static void FormatsOff()
        {
            SetBanner(false); HideNative();
#if UNITY_ANDROID && !UNITY_EDITOR
            try { using (var more = new AndroidJavaClass(MoreAdsClass)) more.CallStatic("setUnits", "", "", "", ""); }
            catch (Exception e) { Debug.LogWarning("[MomNext] ads off: " + e.Message); }
#elif UNITY_IOS && !UNITY_EDITOR
            MonetizeIos.SetUnits("", "", "", "");
#endif
        }

        static void MoreJava(string method, params object[] args)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try { using (var more = new AndroidJavaClass(MoreAdsClass)) more.CallStatic(method, args); }
            catch (Exception e) { Debug.LogWarning("[MomNext] " + method + ": " + e.Message); }
#endif
        }

        // ------------------------------------------------------------------ banner

        /// The main menu wants its banner (true) or not (false). Sent to Android only when it changes.
        public static void SetBanner(bool want)
        {
            want = want && FormatsOn && BannerUnit.Length > 0;
            if (want == _bannerWant && _bannerSent) return;
            Init();
            _bannerWant = want; _bannerSent = true;
#if UNITY_ANDROID && !UNITY_EDITOR
            MoreJava("showBanner", want, Mathf.RoundToInt(Screen.safeArea.yMin));
#elif UNITY_IOS && !UNITY_EDITOR
            MonetizeIos.ShowBanner(want, Mathf.RoundToInt(Screen.safeArea.yMin));
#else
            _host.FakeBanner(want ? BannerReservePx : 0);
            _bannerPx = want ? BannerReservePx : 0;
#endif
        }

        /// Pixels the menu keeps free at the bottom for the banner (its adaptive height), 0 when there is no banner.
        public static int BannerReservePx
        {
            get
            {
                if (!FormatsOn || BannerUnit.Length == 0) return 0;
                if (_bannerReserve < 0)
                {
#if UNITY_ANDROID && !UNITY_EDITOR
                    try { using (var more = new AndroidJavaClass(MoreAdsClass)) _bannerReserve = more.CallStatic<int>("bannerHeightPx"); }
                    catch { _bannerReserve = 0; }
                    if (_bannerReserve <= 0) _bannerReserve = Mathf.RoundToInt(Screen.dpi > 0 ? Screen.dpi / 160f * 60f : Screen.height * .07f);
#elif UNITY_IOS && !UNITY_EDITOR
                    _bannerReserve = MonetizeIos.BannerHeightPx();
                    if (_bannerReserve <= 0) _bannerReserve = Mathf.RoundToInt(Screen.dpi > 0 ? Screen.dpi / 160f * 60f : Screen.height * .07f);
#else
                    _bannerReserve = Mathf.RoundToInt(Screen.width * 62f / 411f);   // an adaptive banner on a 411 dp wide phone
#endif
                }
                return Mathf.Max(_bannerReserve, _bannerPx);
            }
        }

        internal static void BannerState(string s)
        {
            var p = (s ?? "").Split('|');
            _bannerPx = p.Length > 1 && int.TryParse(p[1], out var h) && p[0] == "1" ? h : 0;
        }

        // ------------------------------------------------------------------ app open

        /// The player came back after away seconds (cold: the game just started). Shows the app-open ad when AppOpenPacer
        /// allows it and no run is going.
        public static void TryAppOpen(bool cold, double away)
        {
            if (AppOpenUnit.Length == 0 || _appOpenDone != null) return;
            bool playing = false; try { playing = InGameplay != null && InGameplay(); } catch { }
            double now = Time.realtimeSinceStartupAsDouble;
            if (!_appOpen.Due(now, away, cold, AdGate.FirstDay, NoAds, playing || _desk.Busy != null || _interDone != null || _riDone != null)) return;
            Init();
            _appOpenDone = () => { }; _appOpenSince = Time.realtimeSinceStartup;
#if UNITY_ANDROID && !UNITY_EDITOR
            MoreJava("showAppOpen");
#elif UNITY_IOS && !UNITY_EDITOR
            if (!MonetizeIos.ShowAppOpen()) AppOpenAnswer("0");
#else
            Debug.Log("[MomNext] app open ad due (" + (cold ? "start" : "back after " + away.ToString("0") + " s") + "; Editor/desktop: skipped)");
            AppOpenAnswer("0");
#endif
        }

        internal static void AppOpenAnswer(string s)
        {
            if (_appOpenDone == null) return;
            _appOpenDone = null;
            if (s == "1") _appOpen.Shown(Time.realtimeSinceStartupAsDouble);
#if MOM_TEST_ADS
            if (s == "1") SimAppOpensShown++;
#endif
            Debug.Log("[MomNext] app open " + (s == "1" ? "shown" : "not shown"));
        }

        // ------------------------------------------------------------------ rewarded interstitial

        /// A rewarded interstitial is loaded (Editor/desktop: never, the bonus intro is skipped there).
        public static bool RewardedInterReady => _riReady && FormatsOn && RewardedInterUnit.Length > 0 && _riDone == null;

        /// Shows the rewarded interstitial. Call only after the game's skippable intro ran to its end. done(true) when the
        /// reward was earned; always called once, on the main thread, never inside this call.
        public static void ShowRewardedInter(Action<bool> done)
        {
            Init();
            if (done == null) done = _ => { };
            if (!RewardedInterReady) { _host.Later(() => done(false)); return; }
            _riDone = done; _riSince = Time.realtimeSinceStartup;
#if UNITY_ANDROID && !UNITY_EDITOR
            MoreJava("showRewardedInter");
#elif UNITY_IOS && !UNITY_EDITOR
            if (!MonetizeIos.ShowRewardedInter()) RewardInterAnswer("0|not_ready");
#else
            RewardInterAnswer("0|desktop");
#endif
        }

        internal static void RiState(string s) => _riReady = s == "1";

        internal static void RewardInterAnswer(string s)
        {
            var d = _riDone; _riDone = null;
            if (d == null) return;
            bool earned = s != null && s.StartsWith("1");
            Debug.Log("[MomNext] bonus ad " + (earned ? "earned" : "not earned: " + s));
            if (earned) AdGate.RewardedWatched();
            _host.Later(() => { try { d(earned); } catch (Exception e) { Debug.LogException(e); } });
        }

        // ------------------------------------------------------------------ native

        /// Shows the native ad card in a screen rectangle given from the top-left corner, in pixels. label: "Ad" in the
        /// player's language (the card always carries it).
        public static void ShowNative(RectInt topLeftPx, string label)
        {
            if (!FormatsOn || NativeUnit.Length == 0) return;
            Init();
            _nativeShown = true;
#if UNITY_ANDROID && !UNITY_EDITOR
            MoreJava("showNative", topLeftPx.x, topLeftPx.y, topLeftPx.width, topLeftPx.height, label ?? "Ad");
#elif UNITY_IOS && !UNITY_EDITOR
            MonetizeIos.ShowNative(topLeftPx.x, topLeftPx.y, topLeftPx.width, topLeftPx.height, label ?? "Ad");
#else
            _host.FakeNative(topLeftPx, label);
#endif
        }

        public static void HideNative()
        {
            if (!_nativeShown) return;
            _nativeShown = false;
#if UNITY_ANDROID && !UNITY_EDITOR
            MoreJava("hideNative");
#elif UNITY_IOS && !UNITY_EDITOR
            MonetizeIos.HideNative();
#else
            if (_host) _host.FakeNative(new RectInt(), null);
#endif
        }

        internal static void NativeState(string s) { }

        static void CheckFormatsStuck()
        {
            if (_riDone != null && Time.realtimeSinceStartup - _riSince > 150f) RewardInterAnswer("0|timeout");
            if (_appOpenDone != null && Time.realtimeSinceStartup - _appOpenSince > 90f) AppOpenAnswer("0");
        }
    }
}
