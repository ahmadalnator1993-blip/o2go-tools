package com.techevo.halaqat;

import android.app.Activity;
import android.os.Handler;
import android.os.Looper;
import android.os.SystemClock;

import androidx.annotation.NonNull;

import com.google.android.gms.ads.AdError;
import com.google.android.gms.ads.AdRequest;
import com.google.android.gms.ads.FullScreenContentCallback;
import com.google.android.gms.ads.LoadAdError;
import com.google.android.gms.ads.MobileAds;
import com.google.android.gms.ads.appopen.AppOpenAd;
import com.google.android.gms.ads.interstitial.InterstitialAd;
import com.google.android.gms.ads.interstitial.InterstitialAdLoadCallback;
import com.google.android.gms.ads.rewarded.RewardedAd;
import com.google.android.gms.ads.rewarded.RewardedAdLoadCallback;

import java.util.concurrent.atomic.AtomicBoolean;

/**
 * AdMob: rewarded (unlocks an episode / gives coins), interstitial (every few free episodes, decided by the page),
 * app-open (when coming back to the app). No banners — they would cover the video.
 * VIP members never see interstitial or app-open ads.
 */
final class Ads {
    interface RewardCb { void done(boolean earned); }

    private static final long MIN_GAP_MS = 60_000;            // never two full-screen ads within a minute
    private static final long APP_OPEN_GAP_MS = 30 * 60_000;  // app-open at most every 30 minutes
    private static final long APP_OPEN_TTL_MS = 4 * 3600_000; // app-open ads expire after 4 h
    private static final long REWARD_WAIT_MS = 8_000;

    private final Activity a;
    private final Handler h = new Handler(Looper.getMainLooper());
    private final AtomicBoolean started = new AtomicBoolean(false);
    private RewardedAd rewarded; private boolean loadingRewarded;
    private InterstitialAd inter;
    private AppOpenAd appOpen; private long appOpenLoadedAt; private boolean loadingAppOpen;
    private long lastFull = 0, lastAppOpen = 0;
    private boolean showing = false;
    private RewardCb waitingCb; private Runnable waitTimeout;
    boolean vip = false;

    Ads(Activity a) { this.a = a; }

    boolean isStarted() { return started.get(); }

    void start(Runnable onReady) {
        if (!started.compareAndSet(false, true)) return;
        MobileAds.initialize(a, st -> h.post(() -> { loadRewarded(); loadInter(); loadAppOpen(); if (onReady != null) onReady.run(); }));
    }

    /* ---------- rewarded ---------- */
    private void loadRewarded() {
        if (!started.get() || rewarded != null || loadingRewarded) return;
        loadingRewarded = true;
        RewardedAd.load(a, BuildConfig.AD_REWARDED, new AdRequest.Builder().build(), new RewardedAdLoadCallback() {
            @Override public void onAdLoaded(@NonNull RewardedAd ad) {
                rewarded = ad; loadingRewarded = false;
                if (waitingCb != null) { RewardCb cb = waitingCb; waitingCb = null; h.removeCallbacks(waitTimeout); showRewarded(cb); }
            }
            @Override public void onAdFailedToLoad(@NonNull LoadAdError e) {
                rewarded = null; loadingRewarded = false;
                if (waitingCb != null) { RewardCb cb = waitingCb; waitingCb = null; h.removeCallbacks(waitTimeout); cb.done(false); }
                h.postDelayed(Ads.this::loadRewarded, 30_000);
            }
        });
    }

    void showRewarded(RewardCb cb) {
        if (!started.get()) { cb.done(false); return; }
        if (rewarded == null) {
            // Not loaded yet: wait a few seconds for it instead of failing straight away.
            if (waitingCb != null) waitingCb.done(false);
            waitingCb = cb;
            waitTimeout = () -> { if (waitingCb != null) { RewardCb c = waitingCb; waitingCb = null; c.done(false); } };
            h.postDelayed(waitTimeout, REWARD_WAIT_MS);
            loadRewarded();
            return;
        }
        final boolean[] earned = {false};
        RewardedAd ad = rewarded; rewarded = null;
        ad.setFullScreenContentCallback(new FullScreenContentCallback() {
            @Override public void onAdShowedFullScreenContent() { showing = true; }
            @Override public void onAdDismissedFullScreenContent() { showing = false; lastFull = SystemClock.elapsedRealtime(); cb.done(earned[0]); loadRewarded(); }
            @Override public void onAdFailedToShowFullScreenContent(@NonNull AdError e) { showing = false; cb.done(false); loadRewarded(); }
        });
        ad.show(a, item -> earned[0] = true);
    }

    /* ---------- interstitial ---------- */
    private void loadInter() {
        if (!started.get() || inter != null) return;
        InterstitialAd.load(a, BuildConfig.AD_INTERSTITIAL, new AdRequest.Builder().build(), new InterstitialAdLoadCallback() {
            @Override public void onAdLoaded(@NonNull InterstitialAd ad) { inter = ad; }
            @Override public void onAdFailedToLoad(@NonNull LoadAdError e) { inter = null; h.postDelayed(Ads.this::loadInter, 60_000); }
        });
    }

    void showInterstitial() {
        long now = SystemClock.elapsedRealtime();
        if (vip || showing || inter == null || now - lastFull < MIN_GAP_MS) { loadInter(); return; }
        InterstitialAd ad = inter; inter = null;
        ad.setFullScreenContentCallback(new FullScreenContentCallback() {
            @Override public void onAdShowedFullScreenContent() { showing = true; }
            @Override public void onAdDismissedFullScreenContent() { showing = false; lastFull = SystemClock.elapsedRealtime(); loadInter(); }
            @Override public void onAdFailedToShowFullScreenContent(@NonNull AdError e) { showing = false; loadInter(); }
        });
        ad.show(a);
    }

    /* ---------- app-open ---------- */
    private void loadAppOpen() {
        if (!started.get() || vip || loadingAppOpen) return;
        if (appOpen != null && SystemClock.elapsedRealtime() - appOpenLoadedAt < APP_OPEN_TTL_MS) return;
        loadingAppOpen = true;
        AppOpenAd.load(a, BuildConfig.AD_APPOPEN, new AdRequest.Builder().build(), new AppOpenAd.AppOpenAdLoadCallback() {
            @Override public void onAdLoaded(@NonNull AppOpenAd ad) { appOpen = ad; appOpenLoadedAt = SystemClock.elapsedRealtime(); loadingAppOpen = false; }
            @Override public void onAdFailedToLoad(@NonNull LoadAdError e) { appOpen = null; loadingAppOpen = false; }
        });
    }

    /** Called when the user comes back to the app. Returns true if an ad is shown. */
    boolean maybeAppOpen() {
        long now = SystemClock.elapsedRealtime();
        if (vip || showing || !started.get()) return false;
        if (appOpen == null || now - appOpenLoadedAt > APP_OPEN_TTL_MS) { appOpen = null; loadAppOpen(); return false; }
        if (now - lastFull < MIN_GAP_MS || (lastAppOpen != 0 && now - lastAppOpen < APP_OPEN_GAP_MS)) return false;
        AppOpenAd ad = appOpen; appOpen = null; lastAppOpen = now;
        ad.setFullScreenContentCallback(new FullScreenContentCallback() {
            @Override public void onAdShowedFullScreenContent() { showing = true; }
            @Override public void onAdDismissedFullScreenContent() { showing = false; lastFull = SystemClock.elapsedRealtime(); loadAppOpen(); }
            @Override public void onAdFailedToShowFullScreenContent(@NonNull AdError e) { showing = false; loadAppOpen(); }
        });
        ad.show(a);
        return true;
    }

    boolean isShowing() { return showing; }
}
