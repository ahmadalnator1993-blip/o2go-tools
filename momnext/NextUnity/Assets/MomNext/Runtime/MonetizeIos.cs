#if UNITY_IOS && !UNITY_EDITOR
using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace MomNext
{
    /// The iPhone side of Monetize: C entry points of Assets/Plugins/iOS/MomMonetize.m (Google Mobile Ads with the UMP consent
    /// form and the App Tracking Transparency prompt) and MomStore.swift (StoreKit 2). They answer with UnitySendMessage to
    /// the same MonetizeHost methods and payloads as the Android plugin (OnAdState, OnReward, OnInterstitial, OnPrivacy,
    /// OnStoreState, OnPrices, OnPurchase, OnRestoreDone). App Store product ids are ProductPrefix + the game's sku.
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
    }
}
#endif
