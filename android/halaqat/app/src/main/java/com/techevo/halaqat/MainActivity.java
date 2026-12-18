package com.techevo.halaqat;

import android.Manifest;
import android.app.Activity;
import android.content.Intent;
import android.content.SharedPreferences;
import android.content.pm.PackageManager;
import android.graphics.Bitmap;
import android.graphics.Color;
import android.net.Uri;
import android.os.Build;
import android.os.Bundle;
import android.os.SystemClock;
import android.view.HapticFeedbackConstants;
import android.view.View;
import android.webkit.JavascriptInterface;
import android.webkit.WebChromeClient;
import android.webkit.WebResourceRequest;
import android.webkit.WebResourceResponse;
import android.webkit.WebSettings;
import android.webkit.WebView;
import android.webkit.WebViewClient;
import android.widget.FrameLayout;
import android.widget.Toast;

import androidx.core.graphics.Insets;
import androidx.core.view.ViewCompat;
import androidx.core.view.WindowInsetsCompat;
import androidx.webkit.WebViewAssetLoader;

import com.android.installreferrer.api.InstallReferrerClient;
import com.android.installreferrer.api.InstallReferrerStateListener;
import com.google.android.ump.ConsentInformation;
import com.google.android.ump.ConsentRequestParameters;
import com.google.android.ump.UserMessagingPlatform;

import org.json.JSONObject;

import java.util.ArrayList;
import java.util.List;
import java.util.Locale;

/**
 * «حلقات» — short vertical drama series.
 * The whole UI is the shared web app (assets/index.html, same files as iOS). This class adds:
 * AdMob (rewarded / interstitial / app-open + UMP consent), Play Billing (coin packs + VIP),
 * deep links (halaqat://series/<id>?ep=N, and the Play install referrer from the Facebook landing page),
 * and new-episode / daily notifications (CatalogWorker).
 */
public class MainActivity extends Activity {
    private WebView web;
    private Ads ads;
    private Billing bill;
    private ConsentInformation consent;
    private SharedPreferences prefs;
    private boolean pageReady = false, launchedByLink = false, firstRun;
    private final List<String> pendingJs = new ArrayList<>();
    private long pausedAt = 0;

    @Override
    protected void onCreate(Bundle b) {
        super.onCreate(b);
        prefs = getSharedPreferences(CatalogWorker.PREFS, MODE_PRIVATE);
        firstRun = !prefs.getBoolean("ran", false);
        prefs.edit().putBoolean("ran", true).putLong("lastOpen", System.currentTimeMillis()).apply();

        FrameLayout root = new FrameLayout(this);
        root.setBackgroundColor(Color.parseColor("#0B0A0F"));
        web = new WebView(this);
        web.setBackgroundColor(Color.parseColor("#0B0A0F"));
        root.addView(web, new FrameLayout.LayoutParams(-1, -1));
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
        });
        web.setWebChromeClient(new WebChromeClient() {
            // hide WebView's grey default video poster
            @Override public Bitmap getDefaultVideoPoster() { return Bitmap.createBitmap(1, 1, Bitmap.Config.ARGB_8888); }
        });
        web.addJavascriptInterface(new Bridge(), "HalaqatNative");
        web.loadUrl("https://appassets.androidplatform.net/assets/index.html");

        ads = new Ads(this);
        bill = new Billing(this, new Billing.Listener() {
            @Override public void onState() { ads.vip = bill.isVip(); pushStore(); }
            @Override public void onCoins(String id, String token) { js("H.onPurchased(" + JSONObject.quote(id) + "," + JSONObject.quote(token) + ")"); }
            @Override public void onFail(String why) { js("H.onPurchaseFailed(" + JSONObject.quote(why) + ")"); }
        });
        ads.vip = bill.isVip();
        CatalogWorker.channels(this);
        handleIntent(getIntent());
        if (firstRun) readInstallReferrer();
        setupConsentThenAds();
    }

    @Override protected void onNewIntent(Intent i) { super.onNewIntent(i); setIntent(i); handleIntent(i); }

    @Override protected void onPause() { super.onPause(); pausedAt = SystemClock.elapsedRealtime(); }

    @Override protected void onResume() {
        super.onResume();
        prefs.edit().putLong("lastOpen", System.currentTimeMillis()).apply();
        if (bill != null) bill.refresh();
        if (pageReady) js("H.onResume()");
        // App-open ad only when coming back after a real break (not after our own full-screen ads / purchase sheets).
        if (pausedAt != 0 && SystemClock.elapsedRealtime() - pausedAt > 60_000 && !ads.isShowing()) ads.maybeAppOpen();
    }

    @SuppressWarnings("deprecation")
    @Override public void onBackPressed() {
        web.evaluateJavascript("(window.H && H.onBack && H.onBack()) ? 1 : 0", v -> { if (!"1".equals(v)) finish(); });
    }

    /* ---------------- deep links ---------------- */
    private void handleIntent(Intent i) {
        if (i == null || i.getData() == null) return;
        Uri u = i.getData();
        if (!"halaqat".equals(u.getScheme())) return;
        launchedByLink = true;
        deliverLink(u.toString());
        i.setData(null);
    }

    private void deliverLink(String url) { js("H.onDeepLink(" + JSONObject.quote(url) + ")"); }

    /** Facebook ad → landing page → Play Store with referrer "s=<series>&e=<ep>" → first launch opens that episode. */
    private void readInstallReferrer() {
        final InstallReferrerClient rc = InstallReferrerClient.newBuilder(this).build();
        try {
            rc.startConnection(new InstallReferrerStateListener() {
                @Override public void onInstallReferrerSetupFinished(int code) {
                    if (code == InstallReferrerClient.InstallReferrerResponse.OK) {
                        try {
                            String ref = rc.getInstallReferrer().getInstallReferrer();
                            if (ref != null && ref.contains("s=")) { launchedByLink = true; runOnUiThread(() -> deliverLink("halaqat://open?" + ref)); }
                        } catch (Exception ignored) { }
                    }
                    try { rc.endConnection(); } catch (Exception ignored) { }
                }
                @Override public void onInstallReferrerServiceDisconnected() { }
            });
        } catch (Exception ignored) { }
    }

    /* ---------------- ads + consent ---------------- */
    private void setupConsentThenAds() {
        consent = UserMessagingPlatform.getConsentInformation(this);
        consent.requestConsentInfoUpdate(this, new ConsentRequestParameters.Builder().build(),
            () -> UserMessagingPlatform.loadAndShowConsentFormIfRequired(this, e -> { if (consent.canRequestAds()) startAds(); pushStore(); }),
            e -> { if (consent.canRequestAds()) startAds(); });
        if (consent.canRequestAds()) startAds();
    }

    private void startAds() {
        // App-open on a normal cold start — never on the very first launch or when opened from an ad/link.
        ads.start(() -> web.postDelayed(() -> { if (!firstRun && !launchedByLink) ads.maybeAppOpen(); }, 2500));
    }

    /* ---------------- state to the page ---------------- */
    void pushStore() {
        try {
            JSONObject o = new JSONObject();
            o.put("vip", bill != null && bill.isVip());
            o.put("prices", bill == null ? new JSONObject() : bill.prices());
            o.put("platform", "android");
            o.put("version", BuildConfig.VERSION_NAME);
            o.put("privacyOptions", consent != null && consent.getPrivacyOptionsRequirementStatus() == ConsentInformation.PrivacyOptionsRequirementStatus.REQUIRED);
            js("H.onStore(" + o + ")");
        } catch (Exception ignored) { }
    }

    /** Calls into the page; queued until the page says it's ready. */
    void js(String code) {
        runOnUiThread(() -> {
            if (!pageReady) { pendingJs.add(code); return; }
            web.evaluateJavascript("try{" + code + "}catch(e){}", null);
        });
    }

    void toast(String t) { runOnUiThread(() -> Toast.makeText(this, t, Toast.LENGTH_SHORT).show()); }

    void openUrl(String url) {
        try { startActivity(new Intent(Intent.ACTION_VIEW, Uri.parse(url)).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK)); } catch (Exception ignored) { }
    }

    private void askNotificationPermission() {
        if (Build.VERSION.SDK_INT >= 33 && checkSelfPermission(Manifest.permission.POST_NOTIFICATIONS) != PackageManager.PERMISSION_GRANTED
            && !prefs.getBoolean("askedNotif", false)) {
            prefs.edit().putBoolean("askedNotif", true).apply();
            requestPermissions(new String[]{Manifest.permission.POST_NOTIFICATIONS}, 7);
        }
    }

    class Bridge {
        @JavascriptInterface public String lang() { return Locale.getDefault().getLanguage(); }
        @JavascriptInterface public void ready() {
            runOnUiThread(() -> {
                pageReady = true;
                for (String c : pendingJs) web.evaluateJavascript("try{" + c + "}catch(e){}", null);
                pendingJs.clear();
                pushStore();
                bill.refresh();
            });
        }
        @JavascriptInterface public void rewarded(String tag) {
            runOnUiThread(() -> {
                if (!ads.isStarted()) { toast(getString(R.string.ad_wait)); js("H.onReward(" + JSONObject.quote(tag) + ",false)"); return; }
                ads.showRewarded(earned -> js("H.onReward(" + JSONObject.quote(tag) + "," + earned + ")"));
            });
        }
        @JavascriptInterface public void interstitial() { runOnUiThread(() -> ads.showInterstitial()); }
        @JavascriptInterface public void buy(String id) { runOnUiThread(() -> bill.buy(MainActivity.this, id)); }
        @JavascriptInterface public void consume(String token) { runOnUiThread(() -> bill.consume(token)); }
        @JavascriptInterface public void restore() { runOnUiThread(() -> bill.refresh()); }
        @JavascriptInterface public void manage() {
            String sku = bill.vipProduct();
            runOnUiThread(() -> openUrl("https://play.google.com/store/account/subscriptions?package=" + getPackageName() + (sku.isEmpty() ? "" : "&sku=" + sku)));
        }
        @JavascriptInterface public void privacyOptions() { runOnUiThread(() -> UserMessagingPlatform.showPrivacyOptionsForm(MainActivity.this, e -> pushStore())); }
        @JavascriptInterface public void follow(String json) {
            prefs.edit().putString("follow", json == null ? "{}" : json).apply();
            CatalogWorker.schedule(getApplicationContext());
        }
        @JavascriptInterface public void notify(String on) {
            boolean v = "true".equals(on);
            prefs.edit().putBoolean("notif", v).apply();
            if (v) runOnUiThread(() -> { askNotificationPermission(); CatalogWorker.schedule(getApplicationContext()); });
        }
        @JavascriptInterface public void share(String text) {
            runOnUiThread(() -> {
                Intent i = new Intent(Intent.ACTION_SEND).setType("text/plain").putExtra(Intent.EXTRA_TEXT, text);
                try { startActivity(Intent.createChooser(i, null)); } catch (Exception ignored) { }
            });
        }
        @JavascriptInterface public void open(String url) { if (url != null && url.startsWith("https://")) runOnUiThread(() -> openUrl(url)); }
        @JavascriptInterface public void haptic() { runOnUiThread(() -> web.performHapticFeedback(HapticFeedbackConstants.CONTEXT_CLICK)); }
    }
}
