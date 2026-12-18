package com.techevo.momnext;

import android.app.Activity;
import android.graphics.Color;
import android.graphics.Typeface;
import android.graphics.drawable.GradientDrawable;
import android.os.Handler;
import android.os.Looper;
import android.os.SystemClock;
import android.util.DisplayMetrics;
import android.util.Log;
import android.util.TypedValue;
import android.view.Gravity;
import android.view.View;
import android.view.ViewGroup;
import android.widget.Button;
import android.widget.FrameLayout;
import android.widget.ImageView;
import android.widget.LinearLayout;
import android.widget.TextView;

import com.google.android.gms.ads.AdError;
import com.google.android.gms.ads.AdListener;
import com.google.android.gms.ads.AdRequest;
import com.google.android.gms.ads.AdSize;
import com.google.android.gms.ads.AdView;
import com.google.android.gms.ads.AdLoader;
import com.google.android.gms.ads.FullScreenContentCallback;
import com.google.android.gms.ads.LoadAdError;
import com.google.android.gms.ads.MobileAds;
import com.google.android.gms.ads.RequestConfiguration;
import com.google.android.gms.ads.appopen.AppOpenAd;
import com.google.android.gms.ads.nativead.NativeAd;
import com.google.android.gms.ads.nativead.NativeAdOptions;
import com.google.android.gms.ads.nativead.NativeAdView;
import com.google.android.gms.ads.rewardedinterstitial.RewardedInterstitialAd;
import com.google.android.gms.ads.rewardedinterstitial.RewardedInterstitialAdLoadCallback;

/**
 * The other ad formats of "Run From Your Mom", next to MomMonetize's rewarded ad and run-end interstitial:
 *  - an anchored adaptive banner, shown only on the main menu with no popup open (the menu leaves room for it, so it never
 *    sits on a button);
 *  - an app-open ad, when the player comes back to the game (the game decides when; this class refuses while another
 *    full-screen ad is up or just closed);
 *  - a rewarded interstitial, shown only after the game's own "bonus in 5 s, tap to skip" intro (Google's rule for it);
 *  - a native ad card, labelled "Ad", in an empty band at the top of the result screen, far from its buttons.
 * Nothing here runs during a run: the game hides the banner and the native card when a run starts and never asks for a
 * full-screen ad then. Every entry point catches Throwable and answers a failure instead of crashing the game.
 *
 * Messages to Unity: OnBanner "1|heightPx" shown / "0" hidden or none; OnAppOpen "1" shown and closed / "0" not shown;
 * OnRiState "1"/"0" a rewarded interstitial is loaded; OnRewardInter "1|" earned / "0|reason"; OnNativeState "1"/"0".
 */
public final class MomMoreAds {
    private static final String TAG = "MomMoreAds";
    private static final Handler MAIN = new Handler(Looper.getMainLooper());
    private static final long APP_OPEN_LIFE_MS = 4L * 3600L * 1000L;   // Google: an app-open ad expires after 4 hours

    private static String bannerUnit = "", appOpenUnit = "", riUnit = "", nativeUnit = "";
    private static boolean ready;   // MobileAds.initialize answered

    // full-screen pacing shared with MomMonetize
    private static boolean fullScreen;
    private static long lastFullScreenClose;

    // banner
    private static AdView banner;
    private static boolean bannerWanted, bannerLoaded;
    private static int bannerBottomPx;

    // app open
    private static AppOpenAd appOpen;
    private static long appOpenLoadedAt;
    private static boolean appOpenLoading;
    private static int appOpenFailures;

    // rewarded interstitial
    private static RewardedInterstitialAd ri;
    private static boolean riLoading;
    private static int riFailures;

    // native
    private static NativeAd nativeAd;
    private static NativeAdView nativeView;
    private static boolean nativeLoading, nativeWanted;
    private static int nativeFailures;
    private static int[] nativeRect;
    private static String nativeLabel = "Ad";

    private MomMoreAds() { }

    /** Before MobileAds.initialize: ads in this game are rated for teens at most. */
    static void configure() {
        try {
            RequestConfiguration rc = MobileAds.getRequestConfiguration().toBuilder()
                .setMaxAdContentRating(RequestConfiguration.MAX_AD_CONTENT_RATING_T).build();
            MobileAds.setRequestConfiguration(rc);
        } catch (Throwable t) { Log.w(TAG, "configure", t); }
    }

    /** MobileAds is ready (consent allows ads): load what the game asked for. */
    static void started() {
        ready = true;
        loadAppOpen(); loadRi(); loadNative();
        if (bannerWanted) applyBanner();
    }

    static void fullScreenOpened() { fullScreen = true; }
    static void fullScreenClosed() { fullScreen = false; lastFullScreenClose = SystemClock.elapsedRealtime(); }

    private static Activity act() { return MomMonetize.activity; }
    private static AdRequest req() { return new AdRequest.Builder().build(); }
    private static long backoff(int n) { return Math.min(120000L, 5000L << Math.min(n, 5)); }

    private static FrameLayout root() {
        Activity a = act();
        if (a == null) return null;
        View v = a.findViewById(android.R.id.content);
        return v instanceof FrameLayout ? (FrameLayout) v : null;
    }

    /** The game's units; an empty unit turns that format off. May come before or after init. */
    public static void setUnits(final String banner, final String appOpenU, final String riU, final String nativeU) {
        MAIN.post(() -> {
            bannerUnit = banner == null ? "" : banner;
            appOpenUnit = appOpenU == null ? "" : appOpenU;
            riUnit = riU == null ? "" : riU;
            nativeUnit = nativeU == null ? "" : nativeU;
            if (ready) { loadAppOpen(); loadRi(); loadNative(); }
        });
    }

    /* ---------------- banner ---------------- */

    /** Shows (or hides) the bottom banner. bottomPx keeps it above the phone's gesture bar. */
    public static void showBanner(final boolean show, final int bottomPx) {
        MAIN.post(() -> {
            bannerWanted = show; bannerBottomPx = Math.max(0, bottomPx);
            if (ready) applyBanner();
        });
    }

    private static void applyBanner() {
        try {
            Activity a = act(); FrameLayout r = root();
            if (a == null || r == null || bannerUnit.length() == 0) { MomMonetize.send("OnBanner", "0"); return; }
            if (!bannerWanted) {
                if (banner != null) { banner.setVisibility(View.GONE); banner.pause(); }
                MomMonetize.send("OnBanner", "0");
                return;
            }
            if (banner == null) {
                DisplayMetrics dm = a.getResources().getDisplayMetrics();
                int widthDp = (int) (dm.widthPixels / dm.density);
                final AdSize size = AdSize.getCurrentOrientationAnchoredAdaptiveBannerAdSize(a, widthDp);
                banner = new AdView(a);
                banner.setAdUnitId(bannerUnit);
                banner.setAdSize(size);
                banner.setAdListener(new AdListener() {
                    @Override public void onAdLoaded() { bannerLoaded = true; report(); }
                    @Override public void onAdFailedToLoad(LoadAdError e) {
                        Log.i(TAG, "banner load failed: " + e.getCode() + " " + e.getMessage());
                        // the banner keeps its slot; AdMob retries at the refresh rate set for the unit
                        if (!bannerLoaded) report();
                    }
                });
                FrameLayout.LayoutParams lp = new FrameLayout.LayoutParams(ViewGroup.LayoutParams.WRAP_CONTENT,
                    ViewGroup.LayoutParams.WRAP_CONTENT, Gravity.BOTTOM | Gravity.CENTER_HORIZONTAL);
                r.addView(banner, lp);
                banner.loadAd(req());
            }
            FrameLayout.LayoutParams lp = (FrameLayout.LayoutParams) banner.getLayoutParams();
            if (lp.bottomMargin != bannerBottomPx) { lp.bottomMargin = bannerBottomPx; banner.setLayoutParams(lp); }
            banner.setVisibility(View.VISIBLE); banner.resume(); banner.bringToFront();
            report();
        } catch (Throwable t) { Log.w(TAG, "banner", t); MomMonetize.send("OnBanner", "0"); }
    }

    private static void report() {
        try {
            if (banner == null || !bannerWanted || !bannerLoaded) { MomMonetize.send("OnBanner", "0"); return; }
            MomMonetize.send("OnBanner", "1|" + banner.getAdSize().getHeightInPixels(act()));
        } catch (Throwable t) { MomMonetize.send("OnBanner", "0"); }
    }

    /** The height in pixels the banner will take (for the menu to leave room before it loads). */
    public static int bannerHeightPx() {
        try {
            Activity a = act(); if (a == null) return 0;
            DisplayMetrics dm = a.getResources().getDisplayMetrics();
            return AdSize.getCurrentOrientationAnchoredAdaptiveBannerAdSize(a, (int) (dm.widthPixels / dm.density)).getHeightInPixels(a);
        } catch (Throwable t) { return 0; }
    }

    /* ---------------- app open ---------------- */

    private static void loadAppOpen() {
        Activity a = act();
        if (!ready || a == null || appOpenLoading || appOpenUnit.length() == 0) return;
        if (appOpen != null && SystemClock.elapsedRealtime() - appOpenLoadedAt < APP_OPEN_LIFE_MS) return;
        appOpen = null; appOpenLoading = true;
        try {
            AppOpenAd.load(a, appOpenUnit, req(), new AppOpenAd.AppOpenAdLoadCallback() {
                @Override public void onAdLoaded(AppOpenAd ad) { appOpen = ad; appOpenLoadedAt = SystemClock.elapsedRealtime(); appOpenLoading = false; appOpenFailures = 0; }
                @Override public void onAdFailedToLoad(LoadAdError e) {
                    appOpenLoading = false;
                    Log.i(TAG, "app open load failed: " + e.getCode() + " " + e.getMessage());
                    MAIN.postDelayed(MomMoreAds::loadAppOpen, backoff(appOpenFailures++));
                }
            });
        } catch (Throwable t) { appOpenLoading = false; Log.w(TAG, "app open load", t); }
    }

    public static boolean appOpenReady() {
        return appOpen != null && SystemClock.elapsedRealtime() - appOpenLoadedAt < APP_OPEN_LIFE_MS;
    }

    /** Shows the app-open ad when one is loaded and no other full-screen ad is up or closed in the last 3 s. Answers OnAppOpen. */
    public static void showAppOpen() {
        final Activity a = act();
        if (a == null) { MomMonetize.send("OnAppOpen", "0"); return; }
        a.runOnUiThread(() -> {
            try {
                long now = SystemClock.elapsedRealtime();
                if (!appOpenReady() || fullScreen || now - lastFullScreenClose < 3000) { MomMonetize.send("OnAppOpen", "0"); loadAppOpen(); return; }
                AppOpenAd ad = appOpen; appOpen = null;
                final boolean[] answered = {false};
                ad.setFullScreenContentCallback(new FullScreenContentCallback() {
                    @Override public void onAdDismissedFullScreenContent() {
                        if (answered[0]) return; answered[0] = true;
                        fullScreenClosed(); MomMonetize.send("OnAppOpen", "1"); loadAppOpen();
                    }
                    @Override public void onAdFailedToShowFullScreenContent(AdError e) {
                        if (answered[0]) return; answered[0] = true;
                        fullScreenClosed(); MomMonetize.send("OnAppOpen", "0"); loadAppOpen();
                    }
                });
                fullScreenOpened();
                ad.show(a);
            } catch (Throwable t) { Log.w(TAG, "show app open", t); fullScreenClosed(); MomMonetize.send("OnAppOpen", "0"); }
        });
    }

    /* ---------------- rewarded interstitial ---------------- */

    private static void loadRi() {
        Activity a = act();
        if (!ready || a == null || riLoading || ri != null || riUnit.length() == 0) return;
        riLoading = true;
        try {
            RewardedInterstitialAd.load(a, riUnit, req(), new RewardedInterstitialAdLoadCallback() {
                @Override public void onAdLoaded(RewardedInterstitialAd ad) { ri = ad; riLoading = false; riFailures = 0; MomMonetize.send("OnRiState", "1"); }
                @Override public void onAdFailedToLoad(LoadAdError e) {
                    ri = null; riLoading = false; MomMonetize.send("OnRiState", "0");
                    Log.i(TAG, "rewarded interstitial load failed: " + e.getCode() + " " + e.getMessage());
                    MAIN.postDelayed(MomMoreAds::loadRi, backoff(riFailures++));
                }
            });
        } catch (Throwable t) { riLoading = false; Log.w(TAG, "rewarded interstitial load", t); }
    }

    /** Shows the rewarded interstitial (the game already showed its skippable intro). Answers OnRewardInter once. */
    public static void showRewardedInter() {
        final Activity a = act();
        if (a == null) { MomMonetize.send("OnRewardInter", "0|not_ready"); return; }
        a.runOnUiThread(() -> {
            try {
                if (ri == null) { MomMonetize.send("OnRewardInter", "0|not_ready"); loadRi(); return; }
                final boolean[] earned = {false}, answered = {false};
                RewardedInterstitialAd ad = ri; ri = null; MomMonetize.send("OnRiState", "0");
                ad.setFullScreenContentCallback(new FullScreenContentCallback() {
                    @Override public void onAdDismissedFullScreenContent() {
                        MAIN.postDelayed(() -> {
                            if (answered[0]) return; answered[0] = true;
                            fullScreenClosed(); MomMonetize.send("OnRewardInter", earned[0] ? "1|" : "0|closed"); loadRi();
                        }, 250);
                    }
                    @Override public void onAdFailedToShowFullScreenContent(AdError e) {
                        if (answered[0]) return; answered[0] = true;
                        fullScreenClosed(); MomMonetize.send("OnRewardInter", "0|show_failed"); loadRi();
                    }
                });
                fullScreenOpened();
                ad.show(a, item -> earned[0] = true);
            } catch (Throwable t) { Log.w(TAG, "show rewarded interstitial", t); fullScreenClosed(); MomMonetize.send("OnRewardInter", "0|show_failed"); }
        });
    }

    /* ---------------- native ---------------- */

    private static void loadNative() {
        Activity a = act();
        if (!ready || a == null || nativeLoading || nativeAd != null || nativeUnit.length() == 0) return;
        nativeLoading = true;
        try {
            AdLoader loader = new AdLoader.Builder(a, nativeUnit)
                .forNativeAd(ad -> {
                    nativeLoading = false; nativeFailures = 0;
                    if (nativeAd != null) nativeAd.destroy();
                    nativeAd = ad; MomMonetize.send("OnNativeState", "1");
                    if (nativeWanted) placeNative();
                })
                .withAdListener(new AdListener() {
                    @Override public void onAdFailedToLoad(LoadAdError e) {
                        nativeLoading = false; MomMonetize.send("OnNativeState", "0");
                        Log.i(TAG, "native load failed: " + e.getCode() + " " + e.getMessage());
                        MAIN.postDelayed(MomMoreAds::loadNative, backoff(nativeFailures++));
                    }
                })
                .withNativeAdOptions(new NativeAdOptions.Builder().setAdChoicesPlacement(NativeAdOptions.ADCHOICES_TOP_RIGHT).build())
                .build();
            loader.loadAd(req());
        } catch (Throwable t) { nativeLoading = false; Log.w(TAG, "native load", t); }
    }

    /** Shows the native card in this screen rectangle (pixels from the top-left). label is the localized word for "Ad". */
    public static void showNative(final int x, final int y, final int w, final int h, final String label) {
        MAIN.post(() -> {
            nativeWanted = true; nativeRect = new int[]{x, y, w, h};
            nativeLabel = label == null || label.length() == 0 ? "Ad" : label;
            if (nativeAd != null) placeNative(); else loadNative();
        });
    }

    /** Removes the card; the next result screen gets a new ad. */
    public static void hideNative() {
        MAIN.post(() -> {
            boolean had = nativeView != null;
            nativeWanted = false;
            try {
                if (nativeView != null) { ViewGroup p = (ViewGroup) nativeView.getParent(); if (p != null) p.removeView(nativeView); nativeView.destroy(); }
            } catch (Throwable t) { Log.w(TAG, "hide native", t); }
            nativeView = null;
            if (had && nativeAd != null) { nativeAd.destroy(); nativeAd = null; MomMonetize.send("OnNativeState", "0"); loadNative(); }
        });
    }

    private static int dp(Activity a, float v) { return (int) TypedValue.applyDimension(TypedValue.COMPLEX_UNIT_DIP, v, a.getResources().getDisplayMetrics()); }

    private static void placeNative() {
        try {
            Activity a = act(); FrameLayout r = root();
            if (a == null || r == null || nativeAd == null || nativeRect == null) return;
            if (nativeView != null) { ViewGroup p = (ViewGroup) nativeView.getParent(); if (p != null) p.removeView(nativeView); nativeView.destroy(); nativeView = null; }
            int pad = dp(a, 8);
            NativeAdView v = new NativeAdView(a);
            GradientDrawable bg = new GradientDrawable(); bg.setColor(Color.WHITE); bg.setCornerRadius(dp(a, 14)); bg.setStroke(dp(a, 2), Color.rgb(255, 176, 59));
            v.setBackground(bg);
            LinearLayout row = new LinearLayout(a); row.setOrientation(LinearLayout.HORIZONTAL); row.setGravity(Gravity.CENTER_VERTICAL);
            row.setPadding(pad, pad, pad, pad);
            int h = nativeRect[3];
            ImageView icon = new ImageView(a);
            int iconSize = Math.max(dp(a, 32), h - 2 * pad);
            row.addView(icon, new LinearLayout.LayoutParams(iconSize, iconSize));
            if (nativeAd.getIcon() != null) { icon.setImageDrawable(nativeAd.getIcon().getDrawable()); v.setIconView(icon); } else icon.setVisibility(View.GONE);
            LinearLayout col = new LinearLayout(a); col.setOrientation(LinearLayout.VERTICAL); col.setPadding(pad, 0, pad, 0);
            LinearLayout top = new LinearLayout(a); top.setOrientation(LinearLayout.HORIZONTAL); top.setGravity(Gravity.CENTER_VERTICAL);
            TextView badge = new TextView(a); badge.setText(nativeLabel); badge.setTextColor(Color.WHITE); badge.setTextSize(11); badge.setTypeface(Typeface.DEFAULT_BOLD);
            GradientDrawable bb = new GradientDrawable(); bb.setColor(Color.rgb(255, 176, 59)); bb.setCornerRadius(dp(a, 4)); badge.setBackground(bb); badge.setPadding(dp(a, 5), 0, dp(a, 5), 0);
            top.addView(badge);
            TextView head = new TextView(a); head.setText(nativeAd.getHeadline()); head.setTextColor(Color.rgb(40, 30, 60)); head.setTextSize(15);
            head.setTypeface(Typeface.DEFAULT_BOLD); head.setMaxLines(1); head.setEllipsize(android.text.TextUtils.TruncateAt.END); head.setPadding(dp(a, 6), 0, 0, 0);
            top.addView(head, new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WRAP_CONTENT, 1f));
            col.addView(top);
            v.setHeadlineView(head);
            if (nativeAd.getBody() != null) {
                TextView body = new TextView(a); body.setText(nativeAd.getBody()); body.setTextColor(Color.rgb(90, 80, 110)); body.setTextSize(12);
                body.setMaxLines(2); body.setEllipsize(android.text.TextUtils.TruncateAt.END);
                col.addView(body); v.setBodyView(body);
            }
            row.addView(col, new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WRAP_CONTENT, 1f));
            if (nativeAd.getCallToAction() != null) {
                Button cta = new Button(a); cta.setText(nativeAd.getCallToAction()); cta.setAllCaps(false); cta.setTextColor(Color.WHITE); cta.setTextSize(13);
                GradientDrawable cb = new GradientDrawable(); cb.setColor(Color.rgb(76, 175, 80)); cb.setCornerRadius(dp(a, 10)); cta.setBackground(cb);
                cta.setPadding(dp(a, 12), 0, dp(a, 12), 0); cta.setMinHeight(0); cta.setMinimumHeight(0);
                row.addView(cta, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.WRAP_CONTENT, Math.min(h - 2 * pad, dp(a, 40))));
                v.setCallToActionView(cta);
            }
            v.addView(row, new FrameLayout.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.MATCH_PARENT));
            v.setNativeAd(nativeAd);
            FrameLayout.LayoutParams lp = new FrameLayout.LayoutParams(nativeRect[2], nativeRect[3], Gravity.TOP | Gravity.START);
            lp.leftMargin = nativeRect[0]; lp.topMargin = nativeRect[1];
            r.addView(v, lp);
            nativeView = v;
        } catch (Throwable t) { Log.w(TAG, "place native", t); }
    }
}
