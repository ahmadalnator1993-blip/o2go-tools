package com.ahmad.mawaqeet;

import android.app.Activity;
import android.content.ClipData;
import android.content.ClipboardManager;
import android.content.Context;
import android.content.Intent;
import android.content.res.Configuration;
import android.graphics.Color;
import android.net.Uri;
import android.os.Bundle;
import android.os.SystemClock;
import android.view.Gravity;
import android.view.View;
import android.webkit.JavascriptInterface;
import android.webkit.WebResourceRequest;
import android.webkit.WebResourceResponse;
import android.webkit.WebSettings;
import android.webkit.WebView;
import android.webkit.WebViewClient;
import android.widget.FrameLayout;
import android.widget.LinearLayout;
import android.widget.Toast;

import androidx.annotation.NonNull;
import androidx.core.graphics.Insets;
import androidx.core.view.ViewCompat;
import androidx.core.view.WindowInsetsCompat;
import androidx.webkit.WebViewAssetLoader;

import com.google.android.gms.ads.AdListener;
import com.google.android.gms.ads.AdRequest;
import com.google.android.gms.ads.AdSize;
import com.google.android.gms.ads.AdView;
import com.google.android.gms.ads.FullScreenContentCallback;
import com.google.android.gms.ads.LoadAdError;
import com.google.android.gms.ads.MobileAds;
import com.google.android.gms.ads.interstitial.InterstitialAd;
import com.google.android.gms.ads.interstitial.InterstitialAdLoadCallback;
import com.google.android.ump.ConsentInformation;
import com.google.android.ump.ConsentRequestParameters;
import com.google.android.ump.UserMessagingPlatform;

import org.json.JSONObject;

import java.util.Locale;
import java.util.concurrent.atomic.AtomicBoolean;

/**
 * WebView shell (UI lives in assets/index.html) + AdMob banner/interstitial + UMP consent + Play Billing "remove_ads".
 * Generated from apps/tools/template — same architecture as TrustTalk.
 */
public class MainActivity extends Activity {
    // Interstitial frequency cap: only at natural breaks the page reports (Android.milestone()),
    // never before 90 s of use, at most once every 4 minutes, and only every 3rd milestone.
    private static final long FIRST_AD_AFTER_MS = 90_000, MIN_GAP_MS = 240_000;
    private static final int MILESTONES_PER_AD = 3;

    WebView web;
    private LinearLayout root;
    private FrameLayout adSlot;
    private AdView banner;
    private InterstitialAd inter;
    private Billing bill;
    private volatile boolean adFree = false;
    private boolean bannerWanted = false;
    private int milestones = 0;
    private long lastInterstitial = 0, startedAt;
    private final AtomicBoolean adsStarted = new AtomicBoolean(false);
    private ConsentInformation consent;
    Extras extras;

    @Override
    protected void onCreate(Bundle b) {
        super.onCreate(b);
        startedAt = SystemClock.elapsedRealtime();
        boolean dark = (getResources().getConfiguration().uiMode & Configuration.UI_MODE_NIGHT_MASK) == Configuration.UI_MODE_NIGHT_YES;
        int bg = Color.parseColor(dark ? "#0E1614" : "#F4F1EA");
        // Banner lives in its own native slot at the TOP, above the page — never over the page's bottom navigation.
        root = new LinearLayout(this);
        root.setOrientation(LinearLayout.VERTICAL);
        root.setBackgroundColor(bg);
        adSlot = new FrameLayout(this);
        adSlot.setVisibility(View.GONE);
        int pad = Math.round(4 * getResources().getDisplayMetrics().density);
        adSlot.setPadding(0, pad, 0, pad);
        root.addView(adSlot, new LinearLayout.LayoutParams(-1, -2));
        web = new WebView(this);
        web.setBackgroundColor(bg);
        root.addView(web, new LinearLayout.LayoutParams(-1, 0, 1f));
        setContentView(root);
        ViewCompat.setOnApplyWindowInsetsListener(root, (v, ins) -> {
            Insets i = ins.getInsets(WindowInsetsCompat.Type.systemBars() | WindowInsetsCompat.Type.displayCutout());
            v.setPadding(i.left, i.top, i.right, i.bottom);
            return WindowInsetsCompat.CONSUMED;
        });

        WebSettings s = web.getSettings();
        s.setJavaScriptEnabled(true);
        s.setDomStorageEnabled(true);
        s.setAllowFileAccess(false);
        s.setAllowContentAccess(false);
        final WebViewAssetLoader loader = new WebViewAssetLoader.Builder()
            .addPathHandler("/assets/", new WebViewAssetLoader.AssetsPathHandler(this)).build();
        web.setWebViewClient(new WebViewClient() {
            @Override public WebResourceResponse shouldInterceptRequest(WebView v, WebResourceRequest r) { return loader.shouldInterceptRequest(r.getUrl()); }
            @Override public boolean shouldOverrideUrlLoading(WebView v, WebResourceRequest r) {
                Uri u = r.getUrl();
                if ("appassets.androidplatform.net".equals(u.getHost())) return false;
                openUrl(u.toString());
                return true;
            }
            @Override public void onPageFinished(WebView v, String url) { pushState(); }
        });
        web.addJavascriptInterface(new Bridge(), "Android");
        extras = new Extras(this);
        web.addJavascriptInterface(extras, "AppX");
        web.loadUrl("https://appassets.androidplatform.net/assets/index.html");

        setupBilling();
        setupConsentThenAds();
    }

    @Override protected void onResume() { super.onResume(); if (bill != null) bill.refresh(); js("window.onResumeApp && onResumeApp()"); }
    @Override protected void onDestroy() { if (banner != null) banner.destroy(); super.onDestroy(); }

    @SuppressWarnings("deprecation")
    @Override public void onBackPressed() {
        web.evaluateJavascript("(window.onBack && window.onBack()) ? 1 : 0", v -> { if (!"1".equals(v)) finish(); });
    }

    @Override
    public void onRequestPermissionsResult(int code, @NonNull String[] p, @NonNull int[] r) {
        super.onRequestPermissionsResult(code, p, r);
        extras.onPermissions(code, p, r);
    }

    /* ---------------- ads (AdMob + UMP consent) ---------------- */
    private void setupConsentThenAds() {
        consent = UserMessagingPlatform.getConsentInformation(this);
        ConsentRequestParameters params = new ConsentRequestParameters.Builder().build();
        consent.requestConsentInfoUpdate(this, params,
            () -> UserMessagingPlatform.loadAndShowConsentFormIfRequired(this, formError -> {
                if (consent.canRequestAds()) startAds();
                pushState();
            }),
            err -> { if (consent.canRequestAds()) startAds(); });
        if (consent.canRequestAds()) startAds();
    }

    private void startAds() {
        if (!adsStarted.compareAndSet(false, true)) return;
        MobileAds.initialize(this, st -> runOnUiThread(() -> { loadInterstitial(); updateBanner(); }));
    }

    private void loadInterstitial() {
        if (adFree || !adsStarted.get()) return;
        InterstitialAd.load(this, BuildConfig.AD_INTERSTITIAL, new AdRequest.Builder().build(), new InterstitialAdLoadCallback() {
            @Override public void onAdLoaded(@NonNull InterstitialAd ad) { inter = ad; }
            @Override public void onAdFailedToLoad(@NonNull LoadAdError e) { inter = null; }
        });
    }

    private void maybeShowInterstitial() {
        milestones++;
        if (adFree || inter == null) return;
        long now = SystemClock.elapsedRealtime();
        if (milestones < MILESTONES_PER_AD || now - startedAt < FIRST_AD_AFTER_MS || now - lastInterstitial < MIN_GAP_MS) return;
        milestones = 0;
        lastInterstitial = now;
        inter.setFullScreenContentCallback(new FullScreenContentCallback() {
            @Override public void onAdDismissedFullScreenContent() { inter = null; loadInterstitial(); }
            @Override public void onAdFailedToShowFullScreenContent(@NonNull com.google.android.gms.ads.AdError e) { inter = null; loadInterstitial(); }
        });
        inter.show(this);
    }

    private void updateBanner() {
        boolean show = bannerWanted && !adFree && adsStarted.get();
        if (show && banner == null) {
            banner = new AdView(this);
            banner.setAdUnitId(BuildConfig.AD_BANNER);
            banner.setAdSize(AdSize.BANNER);
            adSlot.addView(banner, new FrameLayout.LayoutParams(-2, -2, Gravity.CENTER_HORIZONTAL));
            banner.setAdListener(new AdListener() {
                @Override public void onAdLoaded() { adSlot.setVisibility(bannerWanted && !adFree ? View.VISIBLE : View.GONE); }
                @Override public void onAdFailedToLoad(@NonNull LoadAdError e) { adSlot.setVisibility(View.GONE); }
            });
            banner.loadAd(new AdRequest.Builder().build());
        }
        if (banner != null) adSlot.setVisibility(show && banner.getResponseInfo() != null ? View.VISIBLE : View.GONE);
    }

    /* ---------------- Play Billing: one-time "remove_ads" ---------------- */
    private void setupBilling() {
        bill = new Billing(this, new Billing.Listener() {
            @Override public void onState() { adFree = bill.isOwned(); runOnUiThread(() -> { updateBanner(); pushState(); }); }
            @Override public void onMessage(String what) { toast(getString("store_not_ready".equals(what) ? R.string.store_not_ready : R.string.buy_failed)); }
        });
        adFree = bill.isOwned();
    }

    void pushState() {
        try {
            JSONObject o = new JSONObject();
            o.put("adFree", adFree);
            o.put("price", bill == null ? "" : bill.price());
            o.put("privacyOptions", consent != null && consent.getPrivacyOptionsRequirementStatus() == ConsentInformation.PrivacyOptionsRequirementStatus.REQUIRED);
            o.put("version", BuildConfig.VERSION_NAME);
            js("window.onStore && onStore(" + o + ")");
        } catch (Exception ignored) { }
    }

    /* ---------------- helpers ---------------- */
    void js(String code) { runOnUiThread(() -> { if (web != null) web.evaluateJavascript(code, null); }); }
    void toast(String t) { runOnUiThread(() -> Toast.makeText(this, t, Toast.LENGTH_SHORT).show()); }
    void openUrl(String url) {
        try { startActivity(new Intent(Intent.ACTION_VIEW, Uri.parse(url)).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK)); } catch (Exception ignored) { }
    }

    class Bridge {
        @JavascriptInterface public String lang() { return Locale.getDefault().getLanguage(); }
        @JavascriptInterface public void banner(boolean want) { runOnUiThread(() -> { bannerWanted = want; updateBanner(); }); }
        @JavascriptInterface public void milestone() { runOnUiThread(MainActivity.this::maybeShowInterstitial); }
        @JavascriptInterface public void state() { runOnUiThread(MainActivity.this::pushState); }
        @JavascriptInterface public void buy() { runOnUiThread(() -> bill.buy(MainActivity.this)); }
        @JavascriptInterface public void restore() { runOnUiThread(() -> bill.refresh()); }
        @JavascriptInterface public void privacyOptions() { runOnUiThread(() -> UserMessagingPlatform.showPrivacyOptionsForm(MainActivity.this, e -> pushState())); }
        @JavascriptInterface public void open(String url) { if (url != null && url.startsWith("https://")) runOnUiThread(() -> openUrl(url)); }
        @JavascriptInterface public void toast(String t) { MainActivity.this.toast(t); }
        @JavascriptInterface public void copy(String text) {
            runOnUiThread(() -> {
                ClipboardManager cm = (ClipboardManager) getSystemService(Context.CLIPBOARD_SERVICE);
                if (cm != null) cm.setPrimaryClip(ClipData.newPlainText("text", text));
            });
        }
        @JavascriptInterface public void share(String text) {
            runOnUiThread(() -> {
                Intent i = new Intent(Intent.ACTION_SEND).setType("text/plain").putExtra(Intent.EXTRA_TEXT, text);
                try { startActivity(Intent.createChooser(i, null)); } catch (Exception ignored) { }
            });
        }
        @JavascriptInterface public void rate() { runOnUiThread(() -> openUrl("https://play.google.com/store/apps/details?id=" + getPackageName())); }
    }
}
