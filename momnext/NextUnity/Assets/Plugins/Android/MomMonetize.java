package com.techevo.momnext;

import android.app.Activity;
import android.os.Handler;
import android.os.Looper;
import android.util.Log;

import com.android.billingclient.api.AcknowledgePurchaseParams;
import com.android.billingclient.api.BillingClient;
import com.android.billingclient.api.BillingClientStateListener;
import com.android.billingclient.api.BillingFlowParams;
import com.android.billingclient.api.BillingResult;
import com.android.billingclient.api.ConsumeParams;
import com.android.billingclient.api.PendingPurchasesParams;
import com.android.billingclient.api.ProductDetails;
import com.android.billingclient.api.Purchase;
import com.android.billingclient.api.QueryProductDetailsParams;
import com.android.billingclient.api.QueryPurchasesParams;
import com.google.android.gms.ads.AdError;
import com.google.android.gms.ads.AdRequest;
import com.google.android.gms.ads.FullScreenContentCallback;
import com.google.android.gms.ads.LoadAdError;
import com.google.android.gms.ads.MobileAds;
import com.google.android.gms.ads.interstitial.InterstitialAd;
import com.google.android.gms.ads.interstitial.InterstitialAdLoadCallback;
import com.google.android.gms.ads.rewarded.RewardedAd;
import com.google.android.gms.ads.rewarded.RewardedAdLoadCallback;
import com.google.android.ump.ConsentInformation;
import com.google.android.ump.ConsentRequestParameters;
import com.google.android.ump.UserMessagingPlatform;
import com.unity3d.player.UnityPlayer;

import java.util.ArrayList;
import java.util.Collections;
import java.util.HashSet;
import java.util.List;
import java.util.Map;
import java.util.Set;
import java.util.concurrent.ConcurrentHashMap;

/**
 * Rewarded ads (AdMob + Google's UMP consent form) and Google Play Billing 8 for the Unity game "Run From Your Mom".
 * Ported from the shipped web-wrapper app (android/runfrommom: MainActivity.java, Billing.java).
 * Called from C# (Runtime/Monetize.cs) through AndroidJavaClass; answers with UnityPlayer.UnitySendMessage(receiver, method, text).
 * Nothing here may crash the game: every entry point catches Throwable and reports a failure instead.
 *
 * Messages to Unity (method: payload):
 *   OnAdState:     "1" a rewarded ad is loaded, "0" none
 *   OnReward:      "placement|1|" reward earned, "placement|0|reason" (not_ready, closed, show_failed)
 *   OnPrivacy:     "1" the privacy options entry point is required, "0" not
 *   OnStoreState:  "1" billing connected, "0|code" not available (side-loaded build, no Play account, ...)
 *   OnPrices:      "id=localized price" lines
 *   OnPurchase:    "sku|1|new|token", "sku|1|restored|token", "sku|0|reason" (cancel, error, pending, store_off, not_ready)
 *   OnRestoreDone: number of kept products found
 */
public final class MomMonetize {
    private static final String TAG = "MomMonetize";
    private static final Handler MAIN = new Handler(Looper.getMainLooper());

    static Activity activity;
    private static String receiver = "MomMonetize";
    private static String rewardedUnit = "";
    private static final Set<String> consumables = new HashSet<>();
    private static final Set<String> permanents = new HashSet<>();
    private static boolean started;

    // ---- ads ----
    static boolean adsStarted;
    private static boolean loading;
    private static int loadFailures;
    private static RewardedAd rewarded;
    // the one forced ad (paced by the game: every 3 runs, never with no_ads)
    private static String interstitialUnit = "";
    private static InterstitialAd interstitial;
    private static boolean interLoading;
    private static int interFailures;
    private static ConsentInformation consent;
    private static volatile boolean ready, privacyRequired;

    // ---- billing ----
    private static BillingClient billing;
    private static volatile boolean billingReady;
    private static boolean connecting, restoreWaiting;
    private static final Map<String, ProductDetails> details = new ConcurrentHashMap<>();
    private static final Map<String, Boolean> consuming = new ConcurrentHashMap<>();
    private static String pendingSku = "";

    private MomMonetize() { }

    /** Once per process; later calls only refresh the purchases. */
    public static void init(final Activity a, final String go, final String unit, final String consumableCsv, final String permanentCsv) {
        if (a == null) return;
        a.runOnUiThread(() -> {
            try {
                if (started) { refreshPurchases(false); return; }
                started = true;
                activity = a;
                if (go != null && go.length() > 0) receiver = go;
                rewardedUnit = unit == null ? "" : unit;
                split(consumableCsv, consumables);
                split(permanentCsv, permanents);
            } catch (Throwable t) { Log.w(TAG, "init", t); }
            try { setupConsentThenAds(); } catch (Throwable t) { Log.w(TAG, "ads unavailable", t); send("OnAdState", "0"); }
            try { startBilling(); } catch (Throwable t) { Log.w(TAG, "billing unavailable", t); send("OnStoreState", "0|exception"); }
        });
    }

    private static void split(String csv, Set<String> into) {
        if (csv == null) return;
        for (String s : csv.split(",")) { String t = s.trim(); if (t.length() > 0) into.add(t); }
    }

    static void send(String method, String payload) {
        try { UnityPlayer.UnitySendMessage(receiver, method, payload == null ? "" : payload); }
        catch (Throwable t) { Log.w(TAG, "UnitySendMessage " + method, t); }
    }

    /* ---------------- consent (UMP) and rewarded ads ---------------- */

    private static void setupConsentThenAds() {
        consent = UserMessagingPlatform.getConsentInformation(activity);
        consent.requestConsentInfoUpdate(activity, new ConsentRequestParameters.Builder().build(),
            () -> {
                try {
                    UserMessagingPlatform.loadAndShowConsentFormIfRequired(activity, err -> {
                        if (err != null) Log.w(TAG, "consent form: " + err.getMessage());
                        reportPrivacy();
                        if (consent.canRequestAds()) startAds();
                    });
                } catch (Throwable t) { Log.w(TAG, "consent form", t); }
            },
            err -> {
                Log.w(TAG, "consent update: " + (err == null ? "" : err.getMessage()));
                reportPrivacy();
                if (consent.canRequestAds()) startAds();
            });
        // a consent answer from an earlier start lets the ads load while the update runs
        if (consent.canRequestAds()) startAds();
    }

    private static void reportPrivacy() {
        try {
            privacyRequired = consent != null
                && consent.getPrivacyOptionsRequirementStatus() == ConsentInformation.PrivacyOptionsRequirementStatus.REQUIRED;
        } catch (Throwable t) { privacyRequired = false; }
        send("OnPrivacy", privacyRequired ? "1" : "0");
    }

    private static void startAds() {
        if (adsStarted) return;
        adsStarted = true;
        MomMoreAds.configure();
        MobileAds.initialize(activity, status -> MAIN.post(() -> { loadRewarded(); loadInterstitial(); MomMoreAds.started(); }));
    }

    private static void loadRewarded() {
        if (!adsStarted || loading || rewarded != null || rewardedUnit.length() == 0) return;
        loading = true;
        try {
            RewardedAd.load(activity, rewardedUnit, new AdRequest.Builder().build(), new RewardedAdLoadCallback() {
                @Override public void onAdLoaded(RewardedAd ad) {
                    rewarded = ad; loading = false; loadFailures = 0; ready = true; send("OnAdState", "1");
                }
                @Override public void onAdFailedToLoad(LoadAdError e) {
                    rewarded = null; loading = false; ready = false; send("OnAdState", "0");
                    Log.i(TAG, "rewarded load failed: " + e.getCode() + " " + e.getMessage());
                    // back off 5 s, 10 s, 20 s ... up to 2 minutes, so a phone with no network doesn't spin
                    long wait = Math.min(120000L, 5000L << Math.min(loadFailures++, 5));
                    MAIN.postDelayed(MomMonetize::loadRewarded, wait);
                }
            });
        } catch (Throwable t) { loading = false; Log.w(TAG, "rewarded load", t); }
    }

    public static boolean rewardedReady() { return ready; }

    public static void showRewarded(final String placement) {
        if (activity == null) { send("OnReward", placement + "|0|not_ready"); return; }
        activity.runOnUiThread(() -> {
            try {
                if (rewarded == null) { send("OnReward", placement + "|0|not_ready"); loadRewarded(); return; }
                final boolean[] earned = {false};
                final boolean[] answered = {false};
                RewardedAd ad = rewarded; rewarded = null; ready = false; send("OnAdState", "0");
                ad.setFullScreenContentCallback(new FullScreenContentCallback() {
                    @Override public void onAdDismissedFullScreenContent() {
                        // the reward callback normally comes first; wait a moment in case it arrives just after the close
                        MAIN.postDelayed(() -> {
                            if (answered[0]) return; answered[0] = true;
                            MomMoreAds.fullScreenClosed();
                            send("OnReward", placement + (earned[0] ? "|1|" : "|0|closed"));
                            loadRewarded();
                        }, 250);
                    }
                    @Override public void onAdFailedToShowFullScreenContent(AdError e) {
                        if (answered[0]) return; answered[0] = true;
                        MomMoreAds.fullScreenClosed();
                        send("OnReward", placement + "|0|show_failed");
                        loadRewarded();
                    }
                });
                MomMoreAds.fullScreenOpened();
                ad.show(activity, item -> earned[0] = true);
            } catch (Throwable t) {
                Log.w(TAG, "show rewarded", t);
                send("OnReward", placement + "|0|show_failed");
            }
        });
    }

    /** The interstitial unit; may come before or after init. An empty unit means no forced ad. */
    public static void setInterstitial(final String unit) {
        MAIN.post(() -> {
            interstitialUnit = unit == null ? "" : unit;
            loadInterstitial();
        });
    }

    private static void loadInterstitial() {
        if (!adsStarted || interLoading || interstitial != null || interstitialUnit.length() == 0 || activity == null) return;
        interLoading = true;
        try {
            InterstitialAd.load(activity, interstitialUnit, new AdRequest.Builder().build(), new InterstitialAdLoadCallback() {
                @Override public void onAdLoaded(InterstitialAd ad) { interstitial = ad; interLoading = false; interFailures = 0; }
                @Override public void onAdFailedToLoad(LoadAdError e) {
                    interstitial = null; interLoading = false;
                    Log.i(TAG, "interstitial load failed: " + e.getCode() + " " + e.getMessage());
                    long wait = Math.min(120000L, 5000L << Math.min(interFailures++, 5));
                    MAIN.postDelayed(MomMonetize::loadInterstitial, wait);
                }
            });
        } catch (Throwable t) { interLoading = false; Log.w(TAG, "interstitial load", t); }
    }

    /** Shows the loaded interstitial; always answers OnInterstitial once: "1" shown and closed, "0" none or failed. */
    public static void showInterstitial() {
        if (activity == null) { send("OnInterstitial", "0"); return; }
        activity.runOnUiThread(() -> {
            try {
                if (interstitial == null) { send("OnInterstitial", "0"); loadInterstitial(); return; }
                final boolean[] answered = {false};
                InterstitialAd ad = interstitial; interstitial = null;
                ad.setFullScreenContentCallback(new FullScreenContentCallback() {
                    @Override public void onAdDismissedFullScreenContent() {
                        if (answered[0]) return; answered[0] = true;
                        MomMoreAds.fullScreenClosed();
                        send("OnInterstitial", "1"); loadInterstitial();
                    }
                    @Override public void onAdFailedToShowFullScreenContent(AdError e) {
                        if (answered[0]) return; answered[0] = true;
                        MomMoreAds.fullScreenClosed();
                        send("OnInterstitial", "0"); loadInterstitial();
                    }
                });
                MomMoreAds.fullScreenOpened();
                ad.show(activity);
            } catch (Throwable t) {
                Log.w(TAG, "show interstitial", t);
                send("OnInterstitial", "0");
            }
        });
    }

    public static boolean privacyOptionsRequired() { return privacyRequired; }

    public static void privacyOptions() {
        if (activity == null) return;
        activity.runOnUiThread(() -> {
            try {
                UserMessagingPlatform.showPrivacyOptionsForm(activity, err -> {
                    reportPrivacy();
                    if (consent != null && consent.canRequestAds()) startAds();
                });
            } catch (Throwable t) { Log.w(TAG, "privacy options", t); }
        });
    }

    /* ---------------- Google Play Billing 8 ---------------- */

    private static void startBilling() {
        billing = BillingClient.newBuilder(activity.getApplicationContext())
            .setListener((res, purchases) -> {
                int code = res.getResponseCode();
                if (code == BillingClient.BillingResponseCode.OK && purchases != null) handle(purchases, false, true);
                else if (code == BillingClient.BillingResponseCode.ITEM_ALREADY_OWNED) refreshPurchases(false);
                else if (code == BillingClient.BillingResponseCode.USER_CANCELED) fail(pendingSku, "cancel");
                else fail(pendingSku, "error");
            })
            .enablePendingPurchases(PendingPurchasesParams.newBuilder().enableOneTimeProducts().build())
            .build();
        connect();
    }

    private static void connect() {
        if (billing == null) { send("OnStoreState", "0|no_client"); finishWaitingRestore(false); return; }
        if (billing.isReady()) { finishWaitingRestore(true); return; }
        if (connecting) return;
        connecting = true;
        billing.startConnection(new BillingClientStateListener() {
            @Override public void onBillingSetupFinished(BillingResult r) {
                final int code = r.getResponseCode(); final String msg = r.getDebugMessage();
                MAIN.post(() -> {
                    connecting = false;
                    if (code == BillingClient.BillingResponseCode.OK) {
                        billingReady = true; send("OnStoreState", "1");
                        queryProducts();
                        if (restoreWaiting) finishWaitingRestore(true); else refreshPurchases(false);
                    } else {
                        billingReady = false; send("OnStoreState", "0|" + code);
                        Log.i(TAG, "billing unavailable: " + code + " " + msg);
                        finishWaitingRestore(false);
                    }
                });
            }
            @Override public void onBillingServiceDisconnected() { MAIN.post(() -> { connecting = false; billingReady = false; finishWaitingRestore(false); }); }
        });
    }

    private static void finishWaitingRestore(boolean connected) {
        if (!restoreWaiting) return;
        restoreWaiting = false;
        if (connected) refreshPurchases(true); else send("OnRestoreDone", "0");
    }

    private static void fail(String sku, String why) { send("OnPurchase", (sku == null ? "" : sku) + "|0|" + why); }

    private static void queryProducts() {
        List<String> ids = new ArrayList<>(consumables); ids.addAll(permanents);
        if (ids.isEmpty()) return;
        List<QueryProductDetailsParams.Product> prods = new ArrayList<>();
        for (String id : ids)
            prods.add(QueryProductDetailsParams.Product.newBuilder().setProductId(id).setProductType(BillingClient.ProductType.INAPP).build());
        billing.queryProductDetailsAsync(QueryProductDetailsParams.newBuilder().setProductList(prods).build(), (r, res) -> {
            if (r.getResponseCode() != BillingClient.BillingResponseCode.OK || res == null || res.getProductDetailsList() == null) return;
            StringBuilder sb = new StringBuilder();
            for (ProductDetails d : res.getProductDetailsList()) {
                details.put(d.getProductId(), d);
                String p = price(d);
                if (p.length() > 0) sb.append(d.getProductId()).append('=').append(p.replace('\n', ' ')).append('\n');
            }
            send("OnPrices", sb.toString());
        });
    }

    @SuppressWarnings("deprecation")
    private static String price(ProductDetails d) {
        if (d == null || d.getOneTimePurchaseOfferDetails() == null) return "";
        return d.getOneTimePurchaseOfferDetails().getFormattedPrice();
    }

    public static boolean storeReady() { return billingReady; }

    public static void buy(final String sku) {
        if (activity == null) { fail(sku, "store_off"); return; }
        activity.runOnUiThread(() -> {
            try {
                if (billing == null) { fail(sku, "store_off"); return; }
                if (!billing.isReady()) { fail(sku, "store_off"); connect(); return; }
                ProductDetails d = details.get(sku);
                if (d == null) { fail(sku, "not_ready"); queryProducts(); return; }
                pendingSku = sku;
                BillingFlowParams.ProductDetailsParams p = BillingFlowParams.ProductDetailsParams.newBuilder().setProductDetails(d).build();
                BillingResult r = billing.launchBillingFlow(activity,
                    BillingFlowParams.newBuilder().setProductDetailsParamsList(Collections.singletonList(p)).build());
                if (r.getResponseCode() == BillingClient.BillingResponseCode.ITEM_ALREADY_OWNED) refreshPurchases(false);
                else if (r.getResponseCode() != BillingClient.BillingResponseCode.OK) fail(sku, "error");
            } catch (Throwable t) { Log.w(TAG, "buy", t); fail(sku, "error"); }
        });
    }

    /** Asks Play for what the player owns: kept products come back as "restored", unfinished coin packs are finished. */
    public static void restore() {
        if (activity == null) { send("OnRestoreDone", "0"); return; }
        activity.runOnUiThread(() -> {
            try {
                if (billing == null) { send("OnRestoreDone", "0"); return; }
                if (!billing.isReady()) { restoreWaiting = true; connect(); return; }
                refreshPurchases(true);
            } catch (Throwable t) { Log.w(TAG, "restore", t); send("OnRestoreDone", "0"); }
        });
    }

    private static void refreshPurchases(final boolean report) {
        if (billing == null || !billing.isReady()) { if (report) send("OnRestoreDone", "0"); return; }
        billing.queryPurchasesAsync(QueryPurchasesParams.newBuilder().setProductType(BillingClient.ProductType.INAPP).build(), (r, list) -> {
            int kept = 0;
            if (r.getResponseCode() == BillingClient.BillingResponseCode.OK && list != null) kept = handle(list, true, false);
            if (report) send("OnRestoreDone", String.valueOf(kept));
        });
    }

    /** Returns how many kept (non-consumable) products were found. Coins are granted only after Play confirms the consume. */
    private static int handle(List<Purchase> list, boolean restored, boolean fromFlow) {
        int kept = 0;
        for (Purchase pu : list) {
            final String token = pu.getPurchaseToken();
            if (pu.getPurchaseState() == Purchase.PurchaseState.PENDING) {
                if (fromFlow) for (String sku : pu.getProducts()) fail(sku, "pending");
                continue;
            }
            if (pu.getPurchaseState() != Purchase.PurchaseState.PURCHASED) continue;
            for (final String sku : pu.getProducts()) {
                if (consumables.contains(sku)) {
                    if (consuming.putIfAbsent(token, true) != null) continue;
                    billing.consumeAsync(ConsumeParams.newBuilder().setPurchaseToken(token).build(), (cr, t) -> {
                        if (cr.getResponseCode() == BillingClient.BillingResponseCode.OK) send("OnPurchase", sku + "|1|new|" + token);
                        else { consuming.remove(token); if (fromFlow) fail(sku, "error"); }
                    });
                } else {
                    // no_ads, hero products and anything else not listed as consumable is kept for good
                    if (!pu.isAcknowledged())
                        billing.acknowledgePurchase(AcknowledgePurchaseParams.newBuilder().setPurchaseToken(token).build(),
                            ar -> { if (ar.getResponseCode() != BillingClient.BillingResponseCode.OK) Log.w(TAG, "acknowledge " + sku + ": " + ar.getResponseCode()); });
                    kept++;
                    send("OnPurchase", sku + "|1|" + (restored ? "restored" : "new") + "|" + token);
                }
            }
        }
        return kept;
    }

    /** Called from Unity when the game comes back to the front: finishes purchases completed meanwhile (pending payments). */
    public static void resume() {
        if (activity == null) return;
        activity.runOnUiThread(() -> { try { if (billing != null && billing.isReady()) refreshPurchases(false); else if (billing != null) connect(); } catch (Throwable t) { Log.w(TAG, "resume", t); } });
    }

    /** Price shown by Play in the player's currency, or "" when unknown. */
    public static String price(String sku) { return price(details.get(sku)); }
}
