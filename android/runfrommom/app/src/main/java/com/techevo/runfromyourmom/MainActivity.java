package com.techevo.runfromyourmom;

import android.app.Activity;
import android.content.Intent;
import android.graphics.Color;
import android.net.Uri;
import android.os.Build;
import android.os.Bundle;
import android.os.VibrationEffect;
import android.os.Vibrator;
import android.util.Base64;
import android.view.View;
import android.view.WindowManager;
import android.webkit.JavascriptInterface;
import android.webkit.WebResourceRequest;
import android.webkit.WebResourceResponse;
import android.webkit.WebSettings;
import android.webkit.WebView;
import android.webkit.WebViewClient;
import android.widget.FrameLayout;
import android.window.OnBackInvokedDispatcher;

import androidx.annotation.NonNull;
import androidx.core.content.FileProvider;
import androidx.core.graphics.Insets;
import androidx.core.view.ViewCompat;
import androidx.core.view.WindowInsetsCompat;
import androidx.webkit.WebViewAssetLoader;

import com.google.android.gms.ads.AdError;
import com.google.android.gms.ads.AdRequest;
import com.google.android.gms.ads.FullScreenContentCallback;
import com.google.android.gms.ads.LoadAdError;
import com.google.android.gms.ads.MobileAds;
import com.google.android.gms.ads.rewarded.RewardedAd;
import com.google.android.gms.ads.rewarded.RewardedAdLoadCallback;
import com.google.android.ump.ConsentInformation;
import com.google.android.ump.ConsentRequestParameters;
import com.google.android.ump.UserMessagingPlatform;

import org.json.JSONObject;

import java.io.File;
import java.io.FileOutputStream;
import java.util.concurrent.atomic.AtomicBoolean;

/** Thin Android shell for "Run from your mom": the 3D game is assets/index.html (Three.js bundled locally).
 *  Adds rewarded videos (only when the player taps for a reward), haptics, sharing and the back button. */
public class MainActivity extends Activity {
    private WebView web;
    private View splash;
    private RewardedAd rewarded;
    private boolean loadingRewarded = false;
    private final AtomicBoolean adsStarted = new AtomicBoolean(false);
    private ConsentInformation consent;
    private Billing billing;

    @Override
    protected void onCreate(Bundle b) {
        super.onCreate(b);
        getWindow().addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON);
        FrameLayout root = new FrameLayout(this);
        root.setBackgroundColor(Color.parseColor("#FFB74D"));
        web = new WebView(this);
        web.setBackgroundColor(Color.parseColor("#FFB74D"));
        root.addView(web, new FrameLayout.LayoutParams(-1, -1));
        splash = getLayoutInflater().inflate(R.layout.splash, root, false);
        root.addView(splash);
        setContentView(root);
        ViewCompat.setOnApplyWindowInsetsListener(root, (v, ins) -> {
            Insets i = ins.getInsets(WindowInsetsCompat.Type.systemBars() | WindowInsetsCompat.Type.displayCutout());
            v.setPadding(i.left, i.top, i.right, i.bottom);
            return WindowInsetsCompat.CONSUMED;
        });

        WebSettings s = web.getSettings();
        s.setJavaScriptEnabled(true);
        s.setDomStorageEnabled(true);
        s.setMediaPlaybackRequiresUserGesture(false);
        s.setAllowFileAccess(false);
        final WebViewAssetLoader loader = new WebViewAssetLoader.Builder()
            .addPathHandler("/assets/", new WebViewAssetLoader.AssetsPathHandler(this)).build();
        web.setWebViewClient(new WebViewClient() {
            @Override
            public WebResourceResponse shouldInterceptRequest(WebView v, WebResourceRequest r) {
                return loader.shouldInterceptRequest(r.getUrl());
            }
            @Override
            public boolean shouldOverrideUrlLoading(WebView v, WebResourceRequest r) { return true; } // stay inside the game
            @Override
            public void onPageFinished(WebView v, String url) { hideSplash(900); if (billing == null) startBilling(); }
        });
        web.addJavascriptInterface(new Bridge(), "Android");
        web.loadUrl("https://appassets.androidplatform.net/assets/index.html");
        hideSplash(6000); // never keep the splash forever
        setupConsentThenAds();
        if (Build.VERSION.SDK_INT >= 33) getOnBackInvokedDispatcher().registerOnBackInvokedCallback(OnBackInvokedDispatcher.PRIORITY_DEFAULT, this::handleBack);
    }

    private void hideSplash(long delay) {
        if (splash == null) return;
        splash.postDelayed(() -> {
            if (splash == null) return;
            final View sp = splash; splash = null;
            sp.animate().alpha(0f).setDuration(350).withEndAction(() -> ((FrameLayout) sp.getParent()).removeView(sp)).start();
        }, delay);
    }

    /** Back pauses the run or closes the game's windows first; only then closes the app. */
    private void handleBack() {
        if (web == null) { finish(); return; }
        web.evaluateJavascript("(window.onBack && onBack()) ? 1 : 0", v -> { if (!"1".equals(v)) finish(); });
    }
    @SuppressWarnings("deprecation")
    @Override public void onBackPressed() { handleBack(); }

    @Override protected void onPause() { js("window.onAppPause && onAppPause()"); if (web != null) web.onPause(); super.onPause(); }
    @Override protected void onResume() { super.onResume(); if (web != null) { web.onResume(); js("window.onAppResume && onAppResume()"); } if (billing != null) billing.refresh(); }
    @Override protected void onDestroy() { if (web != null) { web.destroy(); web = null; } super.onDestroy(); }

    /** Saves the slow-motion clip the game made and opens Android's share sheet (WhatsApp, Instagram, ...). */
    private void shareFile(String b64, String mime, String name, String text) {
        try {
            File dir = new File(getCacheDir(), "share");
            if (!dir.exists() && !dir.mkdirs()) return;
            String safe = name.replaceAll("[^A-Za-z0-9._-]", "_");
            File f = new File(dir, safe);
            try (FileOutputStream o = new FileOutputStream(f)) { o.write(Base64.decode(b64, Base64.DEFAULT)); }
            Uri uri = FileProvider.getUriForFile(this, getPackageName() + ".share", f);
            Intent send = new Intent(Intent.ACTION_SEND).setType(mime).putExtra(Intent.EXTRA_STREAM, uri).putExtra(Intent.EXTRA_TEXT, text)
                .addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION);
            startActivity(Intent.createChooser(send, null));
        } catch (Exception e) { /* the game keeps its own clip screen */ }
    }

    /* ---------------- rewarded ads (AdMob + Google consent form) ---------------- */
    private void setupConsentThenAds() {
        consent = UserMessagingPlatform.getConsentInformation(this);
        consent.requestConsentInfoUpdate(this, new ConsentRequestParameters.Builder().build(),
            () -> UserMessagingPlatform.loadAndShowConsentFormIfRequired(this, err -> { if (consent.canRequestAds()) startAds(); }),
            err -> { if (consent.canRequestAds()) startAds(); });
        if (consent.canRequestAds()) startAds();
    }

    private void startAds() {
        if (!adsStarted.compareAndSet(false, true)) return;
        MobileAds.initialize(this, st -> runOnUiThread(this::loadRewarded));
    }

    private void loadRewarded() {
        if (!adsStarted.get() || loadingRewarded || rewarded != null) return;
        loadingRewarded = true;
        RewardedAd.load(this, BuildConfig.AD_REWARDED, new AdRequest.Builder().build(), new RewardedAdLoadCallback() {
            @Override public void onAdLoaded(@NonNull RewardedAd ad) { rewarded = ad; loadingRewarded = false; }
            @Override public void onAdFailedToLoad(@NonNull LoadAdError e) { rewarded = null; loadingRewarded = false; }
        });
    }

    private void showRewarded(String tag) {
        if (rewarded == null) { result(tag, false, "not_ready"); loadRewarded(); return; }
        final boolean[] earned = {false};
        RewardedAd ad = rewarded; rewarded = null;
        ad.setFullScreenContentCallback(new FullScreenContentCallback() {
            @Override public void onAdDismissedFullScreenContent() { result(tag, earned[0], earned[0] ? "" : "closed"); loadRewarded(); }
            @Override public void onAdFailedToShowFullScreenContent(@NonNull AdError e) { result(tag, false, "not_ready"); loadRewarded(); }
        });
        ad.show(this, item -> earned[0] = true);
    }

    private void result(String tag, boolean ok, String reason) {
        js("window.onRewardResult && onRewardResult(" + JSONObject.quote(tag) + "," + ok + "," + JSONObject.quote(reason) + ")");
    }

    private void startBilling() {
        billing = new Billing(this, new Billing.Listener() {
            @Override public void granted(String sku, boolean restored) {
                js(restored ? "window.onOwned && onOwned(" + JSONObject.quote(sku) + ")" : "window.onPurchase && onPurchase(" + JSONObject.quote(sku) + ",true)");
            }
            @Override public void failed(String sku, String why) {
                js("window.onPurchase && onPurchase(" + JSONObject.quote(sku) + ",false," + JSONObject.quote(why) + ")");
            }
        });
    }

    private void js(String code) { runOnUiThread(() -> { if (web != null) web.evaluateJavascript(code, null); }); }

    class Bridge {
        @JavascriptInterface public void showRewarded(String tag) { runOnUiThread(() -> MainActivity.this.showRewarded(tag)); }
        @JavascriptInterface public boolean privacyRequired() {
            return consent != null && consent.getPrivacyOptionsRequirementStatus() == ConsentInformation.PrivacyOptionsRequirementStatus.REQUIRED;
        }
        @JavascriptInterface public void privacyOptions() {
            runOnUiThread(() -> UserMessagingPlatform.showPrivacyOptionsForm(MainActivity.this, e -> { }));
        }
        @JavascriptInterface public void shareFile(String b64, String mime, String name, String text) { runOnUiThread(() -> MainActivity.this.shareFile(b64, mime, name, text)); }
        @JavascriptInterface public String getPrice(String sku) { return billing == null ? "" : billing.price(sku); }
        @JavascriptInterface public void buy(String sku) { runOnUiThread(() -> { if (billing != null) billing.buy(MainActivity.this, sku); }); }
        @JavascriptInterface public void logEvent(String name, String json) { Analytics.log(MainActivity.this, name, json); }
        @JavascriptInterface public void scheduleReminders(String json) { Reminders.schedule(MainActivity.this, json); }
        // Google Play in-app review; Play decides whether the card shows (quota), so the game only asks at happy moments
        @JavascriptInterface public void askReview() {
            runOnUiThread(() -> {
                try {
                    com.google.android.play.core.review.ReviewManager rm = com.google.android.play.core.review.ReviewManagerFactory.create(MainActivity.this);
                    rm.requestReviewFlow().addOnCompleteListener(t -> { if (t.isSuccessful()) rm.launchReviewFlow(MainActivity.this, t.getResult()); });
                } catch (Throwable e) { }
            });
        }
        @JavascriptInterface public void askNotifications() {
            if (Build.VERSION.SDK_INT >= 33 && checkSelfPermission(android.Manifest.permission.POST_NOTIFICATIONS) != android.content.pm.PackageManager.PERMISSION_GRANTED)
                runOnUiThread(() -> requestPermissions(new String[]{android.Manifest.permission.POST_NOTIFICATIONS}, 41));
        }
        @JavascriptInterface public void vibrate(int ms) {
            Vibrator v = (Vibrator) getSystemService(VIBRATOR_SERVICE);
            if (v == null || !v.hasVibrator()) return;
            if (Build.VERSION.SDK_INT >= 26) v.vibrate(VibrationEffect.createOneShot(Math.max(1, ms), 60));
            else v.vibrate(ms);
        }
    }
}
