#if UNITY_IOS && !UNITY_EDITOR
using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace MomNext
{
    /// The iPhone side of Monetize: C entry points of Assets/Plugins/iOS/MomMonetize.m (Google Mobile Ads with the UMP consent
    /// form and the App Tracking Transparency prompt) and MomStore.swift (StoreKit 2). They answer with UnitySendMessage to
    /// the same MonetizeHost methods and payloads as the Android plugin (OnAdState, OnReward, OnInterstitial, OnPrivacy,
    /// OnStoreState, OnPrices, OnPurchase, OnRestoreDone), and for the other formats of Monetize.Formats.cs the same as
    /// MomMoreAds.java (OnBanner, OnAppOpen, OnRiState, OnRewardInter, OnNativeState). Pixel values are Unity Screen pixels;
    /// Screen.width goes along so the native side converts them to points exactly. App Store product ids are
    /// ProductPrefix + the game's sku.
    /// Every wrapper returns false (and logs) instead of throwing when the native side is missing.
    static class MonetizeIos
    {
        public const string ProductPrefix = "com.techevo.runfromyourmom.";

        [DllImport("__Internal")] static extern void MomIos_Init(string receiver, string rewardedUnit, string interstitialUnit, string consumableCsv, string permanentCsv, string productPrefix);
        [DllImport("__Internal")] static extern void MomIos_ShowRewarded(string placement);
        [DllImport("__Internal")] static extern void MomIos_ShowInterstitial();
        [DllImport("__Internal")] static extern void MomIos_PrivacyOptions();
        [DllImport("__Internal")] static extern void MomIos_Buy(string sku);
        [DllImport("__Internal")] static extern void MomIos_Restore();
        [DllImport("__Internal")] static extern void MomIos_Resume();
        [DllImport("__Internal")] static extern void MomIos_SetUnits(string bannerUnit, string appOpenUnit, string rewardedInterUnit, string nativeUnit);
        [DllImport("__Internal")] static extern void MomIos_ShowBanner(int show, int bottomPx, int screenWidthPx);
        [DllImport("__Internal")] static extern int MomIos_BannerHeightPx(int screenWidthPx);
        [DllImport("__Internal")] static extern void MomIos_ShowAppOpen();
        [DllImport("__Internal")] static extern void MomIos_ShowRewardedInter();
        [DllImport("__Internal")] static extern void MomIos_ShowNative(int x, int y, int w, int h, string label, int screenWidthPx);
        [DllImport("__Internal")] static extern void MomIos_HideNative();

        public static bool Init(string receiver, string rewardedUnit, string interstitialUnit, string consumableCsv, string permanentCsv)
        {
            try { MomIos_Init(receiver, rewardedUnit ?? "", interstitialUnit ?? "", consumableCsv ?? "", permanentCsv ?? "", ProductPrefix); return true; }
            catch (Exception e) { Debug.LogWarning("[MomNext] iOS init: " + e.Message); return false; }
        }

        public static bool ShowRewarded(string placement)
        {
            try { MomIos_ShowRewarded(placement ?? ""); return true; }
            catch (Exception e) { Debug.LogWarning("[MomNext] iOS showRewarded: " + e.Message); return false; }
        }

        public static bool ShowInterstitial()
        {
            try { MomIos_ShowInterstitial(); return true; }
            catch (Exception e) { Debug.LogWarning("[MomNext] iOS showInterstitial: " + e.Message); return false; }
        }

        public static bool PrivacyOptions()
        {
            try { MomIos_PrivacyOptions(); return true; }
            catch (Exception e) { Debug.LogWarning("[MomNext] iOS privacyOptions: " + e.Message); return false; }
        }

        public static bool Buy(string sku)
        {
            try { MomIos_Buy(sku ?? ""); return true; }
            catch (Exception e) { Debug.LogWarning("[MomNext] iOS buy: " + e.Message); return false; }
        }

        public static bool Restore()
        {
            try { MomIos_Restore(); return true; }
            catch (Exception e) { Debug.LogWarning("[MomNext] iOS restore: " + e.Message); return false; }
        }

        public static bool Resume()
        {
            try { MomIos_Resume(); return true; }
            catch (Exception e) { Debug.LogWarning("[MomNext] iOS resume: " + e.Message); return false; }
        }

        // ---- the other formats (Monetize.Formats.cs); an empty unit turns that format off ----

        public static bool SetUnits(string bannerUnit, string appOpenUnit, string rewardedInterUnit, string nativeUnit)
        {
            try { MomIos_SetUnits(bannerUnit ?? "", appOpenUnit ?? "", rewardedInterUnit ?? "", nativeUnit ?? ""); return true; }
            catch (Exception e) { Debug.LogWarning("[MomNext] iOS setUnits: " + e.Message); return false; }
        }

        public static bool ShowBanner(bool show, int bottomPx)
        {
            try { MomIos_ShowBanner(show ? 1 : 0, bottomPx, Screen.width); return true; }
            catch (Exception e) { Debug.LogWarning("[MomNext] iOS showBanner: " + e.Message); return false; }
        }

        /// The banner's adaptive height in pixels, 0 when unknown (the caller then estimates it).
        public static int BannerHeightPx()
        {
            try { return MomIos_BannerHeightPx(Screen.width); }
            catch (Exception e) { Debug.LogWarning("[MomNext] iOS bannerHeightPx: " + e.Message); return 0; }
        }

        public static bool ShowAppOpen()
        {
            try { MomIos_ShowAppOpen(); return true; }
            catch (Exception e) { Debug.LogWarning("[MomNext] iOS showAppOpen: " + e.Message); return false; }
        }

        public static bool ShowRewardedInter()
        {
            try { MomIos_ShowRewardedInter(); return true; }
            catch (Exception e) { Debug.LogWarning("[MomNext] iOS showRewardedInter: " + e.Message); return false; }
        }

        public static bool ShowNative(int x, int y, int w, int h, string label)
        {
            try { MomIos_ShowNative(x, y, w, h, label ?? "Ad", Screen.width); return true; }
            catch (Exception e) { Debug.LogWarning("[MomNext] iOS showNative: " + e.Message); return false; }
        }

        public static bool HideNative()
        {
            try { MomIos_HideNative(); return true; }
            catch (Exception e) { Debug.LogWarning("[MomNext] iOS hideNative: " + e.Message); return false; }
        }
    }
}
#endif
