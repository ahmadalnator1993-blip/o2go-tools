using System;
using System.Collections.Generic;
using MomNext.Core;
using UnityEngine;

namespace MomNext
{
    /// Real rewarded ads (AdMob, with Google's UMP consent form) and Google Play in-app purchases, behind one static API.
    /// Android players talk to Assets/Plugins/Android/MomMonetize.java; the Editor and the Linux capture player show a short
    /// fake ad (labelled as a test) and have no store, so every flow can be tried without a phone.
    ///
    /// Rewarded ads show only when the player taps for a reward (opt-in). The forced interstitial comes on leaving the
    /// result screen, paced by AdGate/AdPacer (every 3 runs, not on the first day, skipped after a rewarded ad) and never
    /// with no_ads. The banner, app-open, bonus rewarded interstitial and native card are in Monetize.Formats.cs.
    /// Rewarded ads stay available after no_ads because the player chooses them.
    ///
    /// Purchases: coins_1000 / coins_3000 / coins_8000 and season_pass are consumed by Play and handed to OnPurchased (the
    /// game adds the coins: see CoinsFor). season_pass also sets PlayerPrefs momnext_season_pass=1. no_ads and hero
    /// products are kept for good and restored at every start. Grants wait in a saved queue until OnPurchased is set.
    public static partial class Monetize
    {
#if UNITY_IOS && (MOM_TEST_ADS || MOM_AD_PREVIEW)
        /// iOS Simulator ad test only (IosBuild.BuildXcodeSimTest; IosBuild.BuildXcode refuses MOM_TEST_ADS): Google's public
        /// iOS sample rewarded unit, never paid. The App Store build below never has these.
        public const string RewardedUnit = "ca-app-pub-3940256099942544/1712485313";
        public const bool RealAds = false;
        /// Google's public iOS sample interstitial unit.
        public const string InterstitialUnit = "ca-app-pub-3940256099942544/4411468910";
#elif UNITY_IOS
        /// iPhone (Runtime/MonetizeIos.cs, Assets/Plugins/iOS): the real rewarded unit of the AdMob app "Run from Mom iOS",
        /// the same one the earlier iPhone build used. Store builds never carry Google's test ids.
        public const string RewardedUnit = "ca-app-pub-4647899953334911/1193219512";
        public const bool RealAds = true;
        /// Real "run_end_interstitial" unit of the AdMob app "Run from Mom iOS". Paced by AdGate like Android: every 3 runs.
        public const string InterstitialUnit = "ca-app-pub-4647899953334911/8339531038";
#elif MOM_REAL_ADS
        /// Real "Run From Your Mom" rewarded unit. Only the release AAB (AndroidBuild.BuildReleaseAab) has MOM_REAL_ADS.
        public const string RewardedUnit = "ca-app-pub-4647899953334911/6603378150";
        public const bool RealAds = true;
        /// Real "run_end_interstitial" unit (AdMob app Run from your mom, Android), made 17 Dec 2026. Paced by AdGate: every 3 runs.
        public const string InterstitialUnit = "ca-app-pub-4647899953334911/7050667966";
#else
        /// Google's public test rewarded unit: real-looking ads marked "Test Ad", safe to tap, never paid.
        public const string RewardedUnit = "ca-app-pub-3940256099942544/5224354917";
        public const bool RealAds = false;
        /// Google's public test interstitial unit.
        public const string InterstitialUnit = "ca-app-pub-3940256099942544/1033173712";
#endif
        public const string NoAdsKey = "momnext_no_ads", SeasonPassKey = "momnext_season_pass", GrantsKey = "momnext_store_grants";

        static MonetizeHost _host;
        static readonly RewardDesk _desk = new RewardDesk();
        static Action<bool> _rewardDone;
        static float _rewardSince;
        static readonly Dictionary<string, string> _prices = new Dictionary<string, string>();
        static readonly Dictionary<string, Action<bool>> _buying = new Dictionary<string, Action<bool>>();
        static readonly List<Action<int>> _restoring = new List<Action<int>>();
        static GrantQueue _grants = new GrantQueue();
        static Action<string> _onPurchased;
        static bool _adReady, _privacyRequired, _storeReady, _noAds;
        static Action _interDone;
        static float _interSince;

        /// Fires when NoAds, the prices, the store's availability or the privacy entry point change.
        public static event Action Changed;

        /// Why the last ShowRewarded paid nothing: "not_ready", "closed", "show_failed", "busy", "unknown_placement", "timeout".
        public static string LastRewardError { get; private set; } = "";
        /// Why the last Buy failed: "cancel", "pending" (paid later, granted when it clears), "store_off", "not_ready", "error", "busy".
        public static string LastStoreError { get; private set; } = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _host = null; _desk.Cancel(); _rewardDone = null; _prices.Clear(); _buying.Clear(); _restoring.Clear();
            _grants = new GrantQueue(); _onPurchased = null; _adReady = _privacyRequired = _storeReady = _noAds = false; Changed = null; _interDone = null;
            ResetFormats();
        }

        /// Call once at startup (more calls do nothing). Shows Google's consent form when the law needs it, then loads ads;
        /// connects to Play, reads prices and restores no_ads.
        public static void Init()
        {
            if (_host) return;
            var go = new GameObject(MonetizeHost.ObjectName);
            UnityEngine.Object.DontDestroyOnLoad(go);
            _host = go.AddComponent<MonetizeHost>();
            _noAds = PlayerPrefs.GetInt(NoAdsKey, 0) == 1;
            _grants = GrantQueue.Parse(PlayerPrefs.GetString(GrantsKey, ""));
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var java = new AndroidJavaClass(MonetizeHost.JavaClass))
                {
                    var keep = new List<string> { StoreCatalog.NoAds, StoreCatalog.SeasonPass };
                    keep.AddRange(HeroProductIds());
                    var used = new List<string>();
                    foreach (var p in StoreCatalog.Products) if (StoreCatalog.IsConsumable(p)) used.Add(p);
                    java.CallStatic("init", activity, go.name, RewardedUnit, MonetizeWire.Csv(used), MonetizeWire.Csv(keep));
                    if (InterstitialUnit.Length > 0 && !_noAds) java.CallStatic("setInterstitial", InterstitialUnit);
                }
                using (var more = new AndroidJavaClass(MoreAdsClass))
                {
                    // no_ads turns off every ad the player didn't ask for (banner, app open, bonus, native); rewarded stays
                    if (!_noAds) more.CallStatic("setUnits", BannerUnit, AppOpenUnit, RewardedInterUnit, NativeUnit);
                }
            }
            catch (Exception e) { Debug.LogWarning("[MomNext] ads and store unavailable: " + e.Message); }
#elif UNITY_IOS && !UNITY_EDITOR
            try
            {
                var keep = new List<string> { StoreCatalog.NoAds, StoreCatalog.SeasonPass };
                keep.AddRange(HeroProductIds());
                var used = new List<string>();
                foreach (var p in StoreCatalog.Products) if (StoreCatalog.IsConsumable(p)) used.Add(p);
                MonetizeIos.Init(go.name, RewardedUnit, _noAds ? "" : InterstitialUnit, MonetizeWire.Csv(used), MonetizeWire.Csv(keep));
                // no_ads turns off every ad the player didn't ask for (banner, app open, bonus, native); rewarded stays
                if (!_noAds) MonetizeIos.SetUnits(BannerUnit, AppOpenUnit, RewardedInterUnit, NativeUnit);
            }
            catch (Exception e) { Debug.LogWarning("[MomNext] ads and store unavailable: " + e.Message); }
#else
            _adReady = true;   // the fake test ad is always there
            Debug.Log("[MomNext] monetize: Editor/desktop build, fake test ads and no store");
#endif
            FlushGrants();
        }

        // ------------------------------------------------------------------ rewarded ads

        /// A loaded ad is waiting (Editor/desktop: always true, the fake ad).
        public static bool RewardedReady => _adReady;

        /// Shows a rewarded ad for one of RewardPlacements (hero_unlock, revive, double_coins, daily_gift, wheel, chest).
        /// done(true) only when the player earned the reward; done(false) when no ad was ready, it was closed early or failed
        /// (see LastRewardError). done is called once, on Unity's main thread, never inside this call.
        public static void ShowRewarded(string placement, Action<bool> done)
        {
            Init();
            if (!_desk.Begin(placement, out var err))
            {
                LastRewardError = err; Debug.LogWarning("[MomNext] rewarded " + placement + " refused: " + err);
                _host.Later(() => done?.Invoke(false));
                return;
            }
            _rewardDone = done; _rewardSince = Time.realtimeSinceStartup; LastRewardError = "";
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Java("showRewarded", placement)) _host.Later(() => RewardAnswer(placement, false, "not_ready"));
#elif UNITY_IOS && !UNITY_EDITOR
            if (!MonetizeIos.ShowRewarded(placement)) _host.Later(() => RewardAnswer(placement, false, "not_ready"));
#else
            _host.ShowFakeAd(placement);
#endif
        }

        internal static void RewardAnswer(string placement, bool earned, string reason)
        {
            if (!_desk.Finish(placement, earned)) return;
            var d = _rewardDone; _rewardDone = null;
            LastRewardError = earned ? "" : (string.IsNullOrEmpty(reason) ? "closed" : reason);
            Debug.Log("[MomNext] rewarded " + placement + (earned ? " earned" : " not earned: " + LastRewardError));
            if (earned) AdGate.RewardedWatched();
            try { d?.Invoke(earned); } catch (Exception e) { Debug.LogException(e); }
        }

        /// An ad that never answers (the SDK lost it) must not lock the button forever.
        internal static void CheckStuck(bool paused)
        {
            if (paused) return;
            if (_interDone != null && Time.realtimeSinceStartup - _interSince > 90f) InterstitialAnswer("timeout");
            CheckFormatsStuck();
            if (_desk.Busy == null) return;
            if (Time.realtimeSinceStartup - _rewardSince > 150f) RewardAnswer(_desk.Busy, false, "timeout");
        }

        // ------------------------------------------------------------------ the one forced ad

        /// Shows the interstitial when one is loaded, then calls done (always once, on the main thread, never inside this
        /// call), also when there is no ad, no unit, no_ads or an error. Callers pace it with AdGate.
        public static void ShowInterstitial(Action done)
        {
            Init();
            if (done == null) done = () => { };
            if (NoAds || InterstitialUnit.Length == 0 || _interDone != null) { _host.Later(done); return; }
            _interDone = done; _interSince = Time.realtimeSinceStartup;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Java("showInterstitial")) InterstitialAnswer("0");
#elif UNITY_IOS && !UNITY_EDITOR
            if (!MonetizeIos.ShowInterstitial()) InterstitialAnswer("0");
#else
            Debug.Log("[MomNext] interstitial due (Editor/desktop: skipped)");
            InterstitialAnswer("0");
#endif
        }

        internal static void InterstitialAnswer(string s)
        {
            var d = _interDone; _interDone = null;
            if (d == null) return;
            Debug.Log("[MomNext] interstitial " + (s == "1" ? "shown" : "not shown: " + s));
            _host.Later(d);
        }

        /// Placement → completed rewards this session (for diagnostics and tests).
        public static int Earned(string placement) => _desk.Earned(placement);

        // ------------------------------------------------------------------ consent

        /// True when the law needs a way back into the consent choices (EEA/UK): show a "Privacy options" button then.
        public static bool PrivacyOptionsRequired => _privacyRequired;

        /// Opens Google's privacy options form (Android and iPhone).
        public static void PrivacyOptions()
        {
            Init();
#if UNITY_ANDROID && !UNITY_EDITOR
            Java("privacyOptions");
#elif UNITY_IOS && !UNITY_EDITOR
            MonetizeIos.PrivacyOptions();
#else
            Debug.Log("[MomNext] privacy options: shown by Google's form on Android only");
#endif
        }

        // ------------------------------------------------------------------ store

        /// The player bought no_ads (kept, restored at start).
        public static bool NoAds => _noAds || PlayerPrefs.GetInt(NoAdsKey, 0) == 1;

        /// The player bought the season pass.
        public static bool SeasonPass => PlayerPrefs.GetInt(SeasonPassKey, 0) == 1;

        /// Play answered and in-app purchases can be made (false when side-loaded, offline or in the Editor).
        public static bool StoreReady => _storeReady;

        /// Price in the player's currency as Play shows it ("JOD 0.70"), or "" when unknown (then don't offer the purchase).
        public static string Price(string productId) => productId != null && _prices.TryGetValue(productId, out var p) ? p : "";

        /// Coins a product adds (1000/3000/8000 for the coin packs, else 0).
        public static int CoinsFor(string productId) => StoreCatalog.CoinsFor(productId);

        /// Set by the game (HaraGame) to credit what Play confirmed: add CoinsFor(sku) to the wallet and save it. Gets every
        /// newly bought product id (coins, season_pass, no_ads, hero products), each once. Grants made before it is set are
        /// saved and delivered as soon as it is set.
        public static Action<string> OnPurchased
        {
            get => _onPurchased;
            set { _onPurchased = value; FlushGrants(); }
        }

        /// Starts Google Play's purchase sheet. done(true) once Play confirmed (and coins were consumed), else done(false)
        /// with LastStoreError. Side-loaded or Editor builds answer false with "store_off", never a fake purchase.
        public static void Buy(string productId, Action<bool> done)
        {
            Init();
            if (string.IsNullOrEmpty(productId) || _buying.ContainsKey(productId))
            {
                LastStoreError = "busy"; _host.Later(() => done?.Invoke(false)); return;
            }
#if UNITY_ANDROID && !UNITY_EDITOR
            _buying[productId] = done;
            if (!Java("buy", productId)) PurchaseAnswer(productId + "|0|store_off");
#elif UNITY_IOS && !UNITY_EDITOR
            _buying[productId] = done;
            if (!MonetizeIos.Buy(productId)) PurchaseAnswer(productId + "|0|store_off");
#else
            LastStoreError = "store_off";
            _host.Later(() => done?.Invoke(false));
#endif
        }

        /// Asks Play what the player owns. done(n) with the number of kept products found (no_ads, heroes).
        public static void Restore(Action<int> done)
        {
            Init();
#if UNITY_ANDROID && !UNITY_EDITOR
            _restoring.Add(done);
            if (_restoring.Count == 1 && !Java("restore")) RestoreAnswer("0");
#elif UNITY_IOS && !UNITY_EDITOR
            _restoring.Add(done);
            if (_restoring.Count == 1 && !MonetizeIos.Restore()) RestoreAnswer("0");
#else
            _host.Later(() => done?.Invoke(0));
#endif
        }

        // ------------------------------------------------------------------ answers from Java (via MonetizeHost)

        internal static void AdState(string s) { bool r = s == "1"; if (r == _adReady) return; _adReady = r; Fire(); }
        internal static void PrivacyState(string s) { bool r = s == "1"; if (r == _privacyRequired) return; _privacyRequired = r; Fire(); }

        internal static void StoreState(string s)
        {
            bool r = s == "1"; if (!r) Debug.Log("[MomNext] store unavailable: " + s);
            if (r == _storeReady) return; _storeReady = r; Fire();
        }

        internal static void Prices(string s)
        {
            foreach (var kv in MonetizeWire.ParsePrices(s)) _prices[kv.Key] = kv.Value;
            Fire();
        }

        internal static void PurchaseAnswer(string s)
        {
            if (!MonetizeWire.TryParsePurchase(s, out var sku, out var ok, out var kind, out var token))
            {
                // an error with no product id: answer every open purchase
                if (s != null && s.StartsWith("|")) foreach (var id in new List<string>(_buying.Keys)) PurchaseAnswer(id + s);
                return;
            }
            if (ok) Grant(sku, kind == "restored", token);
            else { LastStoreError = kind; Debug.Log("[MomNext] purchase " + sku + " failed: " + kind); }
            if (_buying.TryGetValue(sku, out var cb))
            {
                _buying.Remove(sku);
                try { cb?.Invoke(ok); } catch (Exception e) { Debug.LogException(e); }
            }
        }

        internal static void RestoreAnswer(string s)
        {
            int.TryParse(s, out var n);
            var all = new List<Action<int>>(_restoring); _restoring.Clear();
            foreach (var d in all) { try { d?.Invoke(n); } catch (Exception e) { Debug.LogException(e); } }
        }

        static void Grant(string sku, bool restored, string token)
        {
            if (sku == StoreCatalog.NoAds)
            {
                if (!_noAds) { _noAds = true; PlayerPrefs.SetInt(NoAdsKey, 1); PlayerPrefs.Save(); FormatsOff(); Fire(); }
            }
            else if (sku == StoreCatalog.SeasonPass) { PlayerPrefs.SetInt(SeasonPassKey, 1); PlayerPrefs.Save(); }
            else GrantHero(sku, restored, token);
            if (restored) return;            // a kept product found again at start is not a new purchase
            _grants.Add(sku);
            PlayerPrefs.SetString(GrantsKey, _grants.Serialize()); PlayerPrefs.Save();
            FlushGrants();
        }

        static void GrantHero(string sku, bool restored, string token)
        {
            foreach (var h in HeroCatalog.All)
            {
                if (!h.HasPurchase || h.ProductId != sku) continue;
                var book = HeroStore.Book;
                if (restored) book.Restore(new[] { sku });
                else book.GrantPurchase(h.Id, sku, string.IsNullOrEmpty(token) ? sku : token, true);
                HeroStore.Save();
                return;
            }
        }

        static IEnumerable<string> HeroProductIds()
        {
            var _ = HeroStore.Book;   // loads the catalogue
            foreach (var h in HeroCatalog.All) if (h.HasPurchase) yield return h.ProductId;
        }

        static void FlushGrants()
        {
            if (_onPurchased == null || _grants.Count == 0) return;
            try { _grants.Drain(_onPurchased); }
            catch (Exception e) { Debug.LogException(e); }
            PlayerPrefs.SetString(GrantsKey, _grants.Serialize()); PlayerPrefs.Save();
        }

        static void Fire() { try { Changed?.Invoke(); } catch (Exception e) { Debug.LogException(e); } }

#if UNITY_ANDROID && !UNITY_EDITOR
        internal static bool Java(string method, params object[] args)
        {
            try { using (var java = new AndroidJavaClass(MonetizeHost.JavaClass)) java.CallStatic(method, args); return true; }
            catch (Exception e) { Debug.LogWarning("[MomNext] " + method + ": " + e.Message); return false; }
        }
#endif
    }
}
