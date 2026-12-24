package com.ahmad.prompter;

import android.Manifest;
import android.app.Activity;
import android.content.ContentValues;
import android.content.Intent;
import android.content.pm.PackageManager;
import android.graphics.Color;
import android.net.Uri;
import android.os.Build;
import android.os.Bundle;
import android.os.Environment;
import android.os.SystemClock;
import android.provider.MediaStore;
import android.util.Base64;
import android.view.Gravity;
import android.view.SurfaceHolder;
import android.view.SurfaceView;
import android.view.View;
import android.view.WindowManager;
import android.webkit.JavascriptInterface;
import android.webkit.PermissionRequest;
import android.webkit.WebChromeClient;
import android.webkit.WebResourceRequest;
import android.webkit.WebResourceResponse;
import android.webkit.WebSettings;
import android.webkit.WebView;
import android.webkit.WebViewClient;
import android.widget.FrameLayout;
import android.widget.Toast;

import androidx.annotation.NonNull;
import androidx.core.graphics.Insets;
import androidx.core.view.ViewCompat;
import androidx.core.view.WindowInsetsCompat;
import androidx.webkit.WebViewAssetLoader;

import com.android.billingclient.api.AcknowledgePurchaseParams;
import com.android.billingclient.api.BillingClient;
import com.android.billingclient.api.BillingClientStateListener;
import com.android.billingclient.api.BillingFlowParams;
import com.android.billingclient.api.BillingResult;
import com.android.billingclient.api.PendingPurchasesParams;
import com.android.billingclient.api.ProductDetails;
import com.android.billingclient.api.Purchase;
import com.android.billingclient.api.QueryProductDetailsParams;
import com.android.billingclient.api.QueryPurchasesParams;
import com.google.android.gms.ads.AdListener;
import com.google.android.gms.ads.AdRequest;
import com.google.android.gms.ads.AdSize;
import com.google.android.gms.ads.AdView;
import com.google.android.gms.ads.FullScreenContentCallback;
import com.google.android.gms.ads.LoadAdError;
import com.google.android.gms.ads.MobileAds;
import com.google.android.gms.ads.appopen.AppOpenAd;
import com.google.android.gms.ads.interstitial.InterstitialAd;
import com.google.android.gms.ads.interstitial.InterstitialAdLoadCallback;
import com.google.android.gms.ads.rewarded.RewardedAd;
import com.google.android.gms.ads.rewarded.RewardedAdLoadCallback;
import com.google.android.ump.ConsentInformation;
import com.google.android.ump.ConsentRequestParameters;
import com.google.android.ump.UserMessagingPlatform;

import org.json.JSONObject;

import java.io.File;
import java.util.Locale;
import java.io.FileInputStream;
import java.io.FileOutputStream;
import java.io.InputStream;
import java.io.OutputStream;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.concurrent.atomic.AtomicBoolean;

public class MainActivity extends Activity {
    // ---- IDs: replace the AdMob test IDs with the real ones before publishing (see Ads.java) ----

    private WebView web;
    private FrameLayout root;
    private AdView banner;
    private InterstitialAd inter;
    private RewardedAd rewarded; private boolean rewardedLoading = false;
    private PermissionRequest pending;
    private File tmp;
    private Uri lastUri;

    private Billing bill;
    private volatile boolean adFree = false, pro = false;
    private boolean bannerWanted = false;
    private int saves = 0;
    private long lastInterstitial = 0;
    private AppOpenAd appOpen;
    private long appOpenAt = 0, stoppedAt = 0, lastFull = 0;   // elapsedRealtime
    private boolean appOpenLoading = false, fullShowing = false;
    private final AtomicBoolean adsStarted = new AtomicBoolean(false);
    private ConsentInformation consent;
    private SurfaceView camView;
    private NativeCam nc;
    private Editor ed;
    private boolean camOn = false, edOn = false;

    @Override
    protected void onCreate(Bundle b) {
        super.onCreate(b);
        getWindow().addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON);
        root = new FrameLayout(this);
        root.setBackgroundColor(Color.BLACK);
        camView = new SurfaceView(this);
        camView.setVisibility(View.GONE);
        root.addView(camView, new FrameLayout.LayoutParams(-1, -1));
        web = new WebView(this);
        web.setBackgroundColor(Color.BLACK);
        root.addView(web, new FrameLayout.LayoutParams(-1, -1));
        NativeCam.Host camHost = new NativeCam.Host() {
            @Override public void js(String code) { MainActivity.this.js(code); }
            @Override public Activity act() { return MainActivity.this; }
        };
        nc = new NativeCam(camHost, camView);
        ed = new Editor(camHost, nc.recDir);
        camView.getHolder().addCallback(new SurfaceHolder.Callback() {
            @Override public void surfaceCreated(@NonNull SurfaceHolder h) { }
            @Override public void surfaceChanged(@NonNull SurfaceHolder h, int f, int w, int hh) { nc.setPreview(h.getSurface(), w, hh); ed.setSurface(h.getSurface(), w, hh); }
            @Override public void surfaceDestroyed(@NonNull SurfaceHolder h) { nc.setPreview(null, 0, 0); ed.setSurface(null, 0, 0); }
        });
        setContentView(root);
        ViewCompat.setOnApplyWindowInsetsListener(root, (v, ins) -> {
            Insets i = ins.getInsets(WindowInsetsCompat.Type.systemBars() | WindowInsetsCompat.Type.displayCutout());
            v.setPadding(i.left, i.top, i.right, i.bottom);
            return WindowInsetsCompat.CONSUMED;
        });

        // test builds only: lets the automated emulator check drive the page
        if ((getApplicationInfo().flags & android.content.pm.ApplicationInfo.FLAG_DEBUGGABLE) != 0) WebView.setWebContentsDebuggingEnabled(true);
        WebSettings s = web.getSettings();
        s.setJavaScriptEnabled(true);
        s.setDomStorageEnabled(true);
        s.setMediaPlaybackRequiresUserGesture(false);
        final WebViewAssetLoader loader = new WebViewAssetLoader.Builder()
            .addPathHandler("/assets/", new WebViewAssetLoader.AssetsPathHandler(this))
            .addPathHandler("/rec/", new WebViewAssetLoader.InternalStoragePathHandler(this, nc.recDir)).build();
        web.setWebViewClient(new WebViewClient() {
            @Override
            public WebResourceResponse shouldInterceptRequest(WebView v, WebResourceRequest r) {
                return loader.shouldInterceptRequest(r.getUrl());
            }
            @Override
            public void onPageFinished(WebView v, String url) { pushState(); }
        });
        web.setWebChromeClient(new WebChromeClient() {
            @Override
            public void onPermissionRequest(final PermissionRequest req) {
                runOnUiThread(() -> {
                    if (hasPerms()) req.grant(req.getResources());
                    else { pending = req; askPerms(); }
                });
            }
        });
        web.addJavascriptInterface(new Bridge(), "Android");
        if (!hasPerms()) askPerms();
        web.loadUrl("https://appassets.androidplatform.net/assets/index.html");

        setupBilling();
        setupConsentThenAds();
    }

    /* ---------------- permissions ---------------- */
    private boolean hasPerms() {
        return checkSelfPermission(Manifest.permission.CAMERA) == PackageManager.PERMISSION_GRANTED
            && checkSelfPermission(Manifest.permission.RECORD_AUDIO) == PackageManager.PERMISSION_GRANTED;
    }
    private void askPerms() {
        requestPermissions(new String[]{Manifest.permission.CAMERA, Manifest.permission.RECORD_AUDIO}, 7);
    }
    @Override
    public void onRequestPermissionsResult(int code, String[] p, int[] r) {
        if (pending != null) {
            if (hasPerms()) pending.grant(pending.getResources()); else pending.deny();
            pending = null;
        }
        if (hasPerms()) js("window.onPerm && onPerm()");
    }
    @Override
    protected void onResume() {
        super.onResume();
        refreshPurchases();
    }

    @Override
    protected void onStop() { super.onStop(); if (!fullShowing) stoppedAt = SystemClock.elapsedRealtime(); }

    @Override
    protected void onStart() {
        super.onStart();
        long away = stoppedAt == 0 ? 0 : SystemClock.elapsedRealtime() - stoppedAt;
        stoppedAt = 0;
        if (away >= 30 * 1000) maybeShowAppOpen(); else loadAppOpen();
    }

    @Override
    protected void onPause() {
        super.onPause();
        if (edOn) ed.play(false);
        if (camOn) { camOn = false; nc.close(); camView.setVisibility(View.GONE); web.setBackgroundColor(Color.BLACK); js("window.onCamLost && onCamLost()"); }
    }
    @Override
    public void onBackPressed() {
        if (web.canGoBack()) web.goBack(); else super.onBackPressed();
    }

    /* ---------------- ads (AdMob + UMP consent) ---------------- */
    private boolean noAds() { return adFree || pro; }

    private void setupConsentThenAds() {
        consent = UserMessagingPlatform.getConsentInformation(this);
        ConsentRequestParameters params = new ConsentRequestParameters.Builder().build();
        consent.requestConsentInfoUpdate(this, params,
            () -> UserMessagingPlatform.loadAndShowConsentFormIfRequired(this, formError -> {
                if (consent.canRequestAds()) startAds();
            }),
            err -> { if (consent.canRequestAds()) startAds(); });
        if (consent.canRequestAds()) startAds();
    }

    private void startAds() {
        if (!adsStarted.compareAndSet(false, true)) return;
        MobileAds.initialize(this, st -> runOnUiThread(() -> { loadInterstitial(); loadRewarded(null); loadAppOpen(); updateBanner(); }));
    }

    private void loadInterstitial() {
        if (noAds() || !adsStarted.get()) return;
        InterstitialAd.load(this, Ads.INTERSTITIAL, new AdRequest.Builder().build(), new InterstitialAdLoadCallback() {
            @Override public void onAdLoaded(@NonNull InterstitialAd ad) { inter = ad; }
            @Override public void onAdFailedToLoad(@NonNull LoadAdError e) { inter = null; }
        });
    }

    /* App-open ad: when the user comes back after 30 s or more away, at most once every 4 hours, never right after another full-screen ad. */
    private void loadAppOpen() {
        if (noAds() || !adsStarted.get() || appOpenLoading) return;
        long now = SystemClock.elapsedRealtime();
        if (appOpen != null && now - appOpenAt < 4 * 3600 * 1000L - 5 * 60 * 1000L) return;
        appOpenLoading = true; appOpen = null;
        AppOpenAd.load(this, Ads.APP_OPEN, new AdRequest.Builder().build(), new AppOpenAd.AppOpenAdLoadCallback() {
            @Override public void onAdLoaded(@NonNull AppOpenAd ad) { appOpen = ad; appOpenAt = SystemClock.elapsedRealtime(); appOpenLoading = false; }
            @Override public void onAdFailedToLoad(@NonNull LoadAdError e) { appOpen = null; appOpenLoading = false; }
        });
    }

    private void maybeShowAppOpen() {
        long now = SystemClock.elapsedRealtime(), wall = System.currentTimeMillis();
        android.content.SharedPreferences sp = getSharedPreferences("tt_ads", MODE_PRIVATE);
        long last = sp.getLong("ao", 0);
        boolean fresh = appOpen != null && now - appOpenAt < 4 * 3600 * 1000L - 5 * 60 * 1000L;
        if (noAds() || fullShowing || camOn || !fresh || Math.abs(wall - last) < 4 * 3600 * 1000L
                || (lastFull != 0 && now - lastFull < 3 * 60 * 1000)) { loadAppOpen(); return; }
        AppOpenAd ad = appOpen; appOpen = null;
        sp.edit().putLong("ao", wall).apply();
        ad.setFullScreenContentCallback(new FullScreenContentCallback() {
            @Override public void onAdDismissedFullScreenContent() { fullShowing = false; lastFull = SystemClock.elapsedRealtime(); loadAppOpen(); }
            @Override public void onAdFailedToShowFullScreenContent(@NonNull com.google.android.gms.ads.AdError e) { fullShowing = false; loadAppOpen(); }
        });
        fullShowing = true;
        ad.show(this);
    }

    /* Rewarded ad: opens one Pro feature for the current video (the page decides which). Offered to everyone who is not Pro. */
    private void loadRewarded(Runnable then) {
        if (pro || !adsStarted.get()) { if (then != null) then.run(); return; }
        if (rewarded != null || rewardedLoading) { if (then != null) then.run(); return; }
        rewardedLoading = true;
        RewardedAd.load(this, Ads.REWARDED, new AdRequest.Builder().build(), new RewardedAdLoadCallback() {
            @Override public void onAdLoaded(@NonNull RewardedAd ad) { rewarded = ad; rewardedLoading = false; if (then != null) then.run(); }
            @Override public void onAdFailedToLoad(@NonNull LoadAdError e) { rewarded = null; rewardedLoading = false; if (then != null) then.run(); }
        });
    }

    private void showRewarded(String key) {
        final String k = key == null ? "" : key.replace("'", "");
        final boolean[] earned = {false};
        Runnable show = () -> {
            RewardedAd ad = rewarded;
            if (ad == null) { js("window.onReward && onReward('" + k + "',false)"); return; }
            rewarded = null;
            ad.setFullScreenContentCallback(new FullScreenContentCallback() {
                @Override public void onAdDismissedFullScreenContent() { fullShowing = false; lastFull = SystemClock.elapsedRealtime(); js("window.onReward && onReward('" + k + "'," + earned[0] + ")"); loadRewarded(null); }
                @Override public void onAdFailedToShowFullScreenContent(@NonNull com.google.android.gms.ads.AdError e) { fullShowing = false; js("window.onReward && onReward('" + k + "',false)"); loadRewarded(null); }
            });
            fullShowing = true;
            ad.show(this, item -> earned[0] = true);
        };
        if (rewarded != null) show.run(); else if (rewardedLoading) js("window.onReward && onReward('" + k + "',false)"); else loadRewarded(show);
    }

    private void maybeShowInterstitial() {
        if (noAds() || inter == null) return;
        long now = SystemClock.elapsedRealtime();
        if (saves % 2 != 0 || now - lastInterstitial < 3 * 60 * 1000) return;   // every 2nd save, max once per 3 min
        lastInterstitial = now;
        inter.setFullScreenContentCallback(new FullScreenContentCallback() {
            @Override public void onAdDismissedFullScreenContent() { fullShowing = false; lastFull = SystemClock.elapsedRealtime(); inter = null; loadInterstitial(); }
            @Override public void onAdFailedToShowFullScreenContent(@NonNull com.google.android.gms.ads.AdError e) { fullShowing = false; inter = null; loadInterstitial(); }
        });
        fullShowing = true;
        inter.show(this);
    }

    private void updateBanner() {
        boolean show = bannerWanted && !noAds() && adsStarted.get();
        if (show && banner == null) {
            banner = new AdView(this);
            banner.setAdUnitId(Ads.BANNER);
            banner.setAdSize(AdSize.BANNER);
            FrameLayout.LayoutParams lp = new FrameLayout.LayoutParams(-2, -2, Gravity.BOTTOM | Gravity.CENTER_HORIZONTAL);
            root.addView(banner, lp);
            banner.setAdListener(new AdListener() {
                @Override public void onAdLoaded() { js("window.onBanner && window.onBanner(true)"); }
                @Override public void onAdFailedToLoad(@NonNull LoadAdError e) { js("window.onBanner && window.onBanner(false)"); }
            });
            banner.loadAd(new AdRequest.Builder().build());
        }
        if (banner != null) {
            banner.setVisibility(show ? View.VISIBLE : View.GONE);
            if (!show) js("window.onBanner && window.onBanner(false)");
        }
    }

    /* ---------------- Google Play Billing: subscription "trusttalk_pro" (monthly / yearly) ---------------- */
    static final int FREE_PRO_VIDEOS = 2;
    private void setupBilling() {
        bill = new Billing(this, new Billing.Listener() {
            @Override public void onState() { pro = bill.isPro(); adFree = pro || bill.isNoAds(); runOnUiThread(() -> { updateBanner(); pushState(); }); }
            @Override public void onMessage(String what) {
                toast(getString("store_not_ready".equals(what) ? R.string.store_not_ready : R.string.buy_failed));
            }
        });
        pro = bill.isPro(); adFree = pro || bill.isNoAds();
    }

    private void refreshPurchases() { if (bill != null) bill.refresh(); }

    private void buy(String sku) { bill.buy(this, sku); }

    private int freeLeft() { return getSharedPreferences("store", MODE_PRIVATE).getInt("freePro", FREE_PRO_VIDEOS); }

    /** every saved video while not subscribed uses one of the free Pro videos */
    private void useFreeVideo() {
        if (pro) return;
        int left = freeLeft();
        if (left > 0) getSharedPreferences("store", MODE_PRIVATE).edit().putInt("freePro", left - 1).apply();
        runOnUiThread(this::pushState);
    }

    private void pushState() {
        try {
            JSONObject o = new JSONObject();
            o.put("pro", pro); o.put("adFree", adFree);
            o.put("noAds", true); o.put("priceNoAds", bill == null ? "" : bill.priceNoAds()); o.put("reward", !pro);
            o.put("priceMonthly", bill == null ? "" : bill.price("monthly"));
            o.put("priceYearly", bill == null ? "" : bill.price("yearly"));
            o.put("trialYearly", bill != null && bill.hasTrial("yearly"));
            o.put("freeLeft", pro ? 0 : freeLeft());
            js("window.onStore && window.onStore(" + o + ")");
        } catch (Exception ignored) { }
    }

    /* ---------------- helpers ---------------- */
    private String t(String ar, String en) { return "ar".equals(java.util.Locale.getDefault().getLanguage()) ? ar : en; }
    private void js(String code) { runOnUiThread(() -> { if (web != null) web.evaluateJavascript(code, null); }); }
    private void toast(String t) { runOnUiThread(() -> Toast.makeText(this, t, Toast.LENGTH_LONG).show()); }

    private Uri saveToGallery(File src, String name, String mime) throws Exception {
        ContentValues v = new ContentValues();
        v.put(MediaStore.Video.Media.DISPLAY_NAME, name);
        v.put(MediaStore.Video.Media.MIME_TYPE, mime);
        Uri col;
        if (Build.VERSION.SDK_INT >= 29) {
            v.put(MediaStore.Video.Media.RELATIVE_PATH, Environment.DIRECTORY_MOVIES + "/TrustTalk");
            col = MediaStore.Video.Media.getContentUri(MediaStore.VOLUME_EXTERNAL_PRIMARY);
        } else {
            File dir = new File(Environment.getExternalStoragePublicDirectory(Environment.DIRECTORY_MOVIES), "TrustTalk");
            dir.mkdirs();
            v.put(MediaStore.Video.Media.DATA, new File(dir, name).getAbsolutePath());
            col = MediaStore.Video.Media.EXTERNAL_CONTENT_URI;
        }
        Uri uri = getContentResolver().insert(col, v);
        try (InputStream in = new FileInputStream(src); OutputStream out = getContentResolver().openOutputStream(uri)) {
            byte[] buf = new byte[1 << 16]; int n;
            while ((n = in.read(buf)) > 0) out.write(buf, 0, n);
        }
        return uri;
    }

    static final String CAPTIONS_PKG = "com.ahmad.ttcaptions";
    private String capRecName; private Uri capUri;

    private void launchCaptions(Uri video) {
        boolean installed;
        try { getPackageManager().getPackageInfo(CAPTIONS_PKG, 0); installed = true; } catch (Exception e) { installed = false; }
        if (installed && video != null) {
            Intent i = new Intent(Intent.ACTION_SEND);
            i.setPackage(CAPTIONS_PKG);
            i.setType("video/mp4");
            i.putExtra(Intent.EXTRA_STREAM, video);
            i.setClipData(android.content.ClipData.newRawUri("video", video));
            i.addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION | Intent.FLAG_ACTIVITY_NEW_TASK);
            try { startActivity(i); return; } catch (Exception ignored) { }
        }
        if (installed) {
            Intent l = getPackageManager().getLaunchIntentForPackage(CAPTIONS_PKG);
            if (l != null) { startActivity(l); return; }
        }
        try { startActivity(new Intent(Intent.ACTION_VIEW, Uri.parse("market://details?id=" + CAPTIONS_PKG)).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK)); }
        catch (Exception e) { startActivity(new Intent(Intent.ACTION_VIEW, Uri.parse("https://play.google.com/store/apps/details?id=" + CAPTIONS_PKG))); }
    }

    class Bridge {
        @JavascriptInterface public void begin() {
            try { tmp = new File(getCacheDir(), "rec.bin"); new FileOutputStream(tmp, false).close(); } catch (Exception e) { }
        }
        @JavascriptInterface public void chunk(String b64) {
            try (FileOutputStream f = new FileOutputStream(tmp, true)) { f.write(Base64.decode(b64, Base64.DEFAULT)); } catch (Exception e) { }
        }
        @JavascriptInterface public String finish(String name, String mime, boolean share) {
            try {
                lastUri = saveToGallery(tmp, name, mime);
                tmp.delete();
                saves++; useFreeVideo();
                final Uri u = lastUri; final String m = mime;
                runOnUiThread(() -> {
                    Toast.makeText(MainActivity.this, getString(R.string.saved), Toast.LENGTH_LONG).show();
                    if (share) {
                        Intent i = new Intent(Intent.ACTION_SEND);
                        i.setType(m);
                        i.putExtra(Intent.EXTRA_STREAM, u);
                        i.addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION);
                        startActivity(Intent.createChooser(i, getString(R.string.share)));
                    } else {
                        maybeShowInterstitial();
                    }
                });
                return "ok";
            } catch (Exception e) { return "err:" + e.getMessage(); }
        }
        @JavascriptInterface public boolean camAvailable() { return Build.VERSION.SDK_INT >= 26; }
        @JavascriptInterface public String camCaps() { return nc.caps(); }
        @JavascriptInterface public boolean hasMakeup() { return true; }
        @JavascriptInterface public boolean hasBeauty2() { return true; }
        @JavascriptInterface public void camOpen(String json) {
            runOnUiThread(() -> {
                try {
                    if (!hasPerms()) { askPerms(); js("window.onCam && onCam({ok:false,err:'perm'})"); return; }
                    if (edOn) { edOn = false; ed.close(); }
                    if (camOn) nc.close();
                    camOn = true;
                    web.setBackgroundColor(Color.TRANSPARENT);
                    camView.setVisibility(View.VISIBLE);
                    nc.open(new JSONObject(json));
                } catch (Exception e) { js("window.onCam && onCam({ok:false,err:" + JSONObject.quote(e.toString()) + "})"); }
            });
        }
        @JavascriptInterface public void camClose() {
            runOnUiThread(() -> { if (camOn) { camOn = false; nc.close(); } if (!edOn) { camView.setVisibility(View.GONE); web.setBackgroundColor(Color.BLACK); } });
        }
        /* review screen: the take plays with the look and the voice effect applied live, with a seek bar; export bakes them in */
        @JavascriptInterface public boolean edAvailable() { return true; }
        @JavascriptInterface public void edOpen(String json) {
            runOnUiThread(() -> {
                try {
                    if (camOn) { camOn = false; nc.close(); }
                    edOn = true;
                    web.setBackgroundColor(Color.TRANSPARENT);
                    camView.setVisibility(View.VISIBLE);
                    ed.open(new JSONObject(json));
                } catch (Exception e) { js("window.onEd && onEd({ok:false,err:" + JSONObject.quote(e.toString()) + "})"); }
            });
        }
        @JavascriptInterface public void edClose() {
            runOnUiThread(() -> { if (edOn) { edOn = false; ed.close(); } if (!camOn) { camView.setVisibility(View.GONE); web.setBackgroundColor(Color.BLACK); } });
        }
        @JavascriptInterface public void edParams(String json) { ed.params(json); }
        @JavascriptInterface public void edFx(String fx, int wet) { ed.fx(fx, wet); }
        @JavascriptInterface public void edPlay(boolean on) { ed.play(on); }
        @JavascriptInterface public void edSeek(int ms) { ed.seek(ms); }
        @JavascriptInterface public void edPanel(float frac) { ed.panel(frac); }
        @JavascriptInterface public void edExport(String json) {
            try { ed.export(new JSONObject(json)); } catch (Exception e) { js("window.onEdExport && onEdExport({ok:false,err:'json'})"); }
        }
        @JavascriptInterface public void camParams(String json) { nc.params(json); }
        @JavascriptInterface public void camSnap() { nc.snap(); }
        @JavascriptInterface public void camPause(boolean on) { nc.pause(on); }
        @JavascriptInterface public void camAudio(String fx, int wet, int gn) { nc.audioParams(fx, wet, gn); }
        @JavascriptInterface public void camRecord(boolean on) { if (on) nc.startRecord(); else nc.stopRecord(true); }
        @JavascriptInterface public void camSfx(String b64) {
            try {
                byte[] b = Base64.decode(b64, Base64.DEFAULT); short[] s = new short[b.length / 2];
                for (int i = 0; i < s.length; i++) s[i] = (short) ((b[i * 2] & 0xff) | (b[i * 2 + 1] << 8));
                nc.sfx(s);
            } catch (Exception ignored) { }
        }
        @JavascriptInterface public void camReFx(String name, String fx, int wet, int idx) { nc.reFx(name, fx, wet, idx); }
        @JavascriptInterface public String camSave(String recName, String name, boolean share) {
            try {
                File f = nc.file(recName);
                lastUri = saveToGallery(f, name, "video/mp4");
                saves++; useFreeVideo();
                final Uri u = lastUri;
                runOnUiThread(() -> {
                    Toast.makeText(MainActivity.this, getString(R.string.saved), Toast.LENGTH_LONG).show();
                    if (share) {
                        Intent i = new Intent(Intent.ACTION_SEND);
                        i.setType("video/mp4");
                        i.putExtra(Intent.EXTRA_STREAM, u);
                        i.addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION);
                        startActivity(Intent.createChooser(i, getString(R.string.share)));
                    } else maybeShowInterstitial();
                });
                return "ok";
            } catch (Exception e) { return "err:" + e.getMessage(); }
        }
        /** «أضف كابشن»: hand the finished video to TrustTalk Captions, or open its store page if it isn't installed. */
        @JavascriptInterface public String openCaptions(String recName) {
            try {
                Uri u = lastUri;
                if (recName != null && !recName.isEmpty()) {
                    if (!recName.equals(capRecName) || capUri == null) {
                        String d = new java.text.SimpleDateFormat("yyyyMMdd_HHmmss", Locale.US).format(new java.util.Date());
                        capUri = saveToGallery(nc.file(recName), "TrustTalk_" + d + ".mp4", "video/mp4");
                        capRecName = recName; saves++; useFreeVideo();
                    }
                    u = capUri;
                }
                final Uri video = u;
                runOnUiThread(() -> launchCaptions(video));
                return "ok";
            } catch (Exception e) { return "err:" + e.getMessage(); }
        }
        @JavascriptInterface public void buy(String sku) { runOnUiThread(() -> MainActivity.this.buy(sku)); }
        @JavascriptInterface public void reward(String key) { runOnUiThread(() -> showRewarded(key)); }
        @JavascriptInterface public void restore() { runOnUiThread(MainActivity.this::refreshPurchases); }
        @JavascriptInterface public void manageSubs() {
            runOnUiThread(() -> {
                try { startActivity(new Intent(Intent.ACTION_VIEW, Uri.parse("https://play.google.com/store/account/subscriptions?sku=" + Billing.PRODUCT + "&package=" + getPackageName()))); } catch (Exception ignored) { }
            });
        }
        @JavascriptInterface public void banner(boolean want) { runOnUiThread(() -> { bannerWanted = want; updateBanner(); }); }
        @JavascriptInterface public void state() { runOnUiThread(MainActivity.this::pushState); }
        @JavascriptInterface public void privacyOptions() {
            runOnUiThread(() -> UserMessagingPlatform.showPrivacyOptionsForm(MainActivity.this, e -> { }));
        }
    }
}
