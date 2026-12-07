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
import com.google.android.gms.ads.interstitial.InterstitialAd;
import com.google.android.gms.ads.interstitial.InterstitialAdLoadCallback;
import com.google.android.ump.ConsentInformation;
import com.google.android.ump.ConsentRequestParameters;
import com.google.android.ump.UserMessagingPlatform;

import org.json.JSONObject;

import java.io.File;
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
    static final String SKU_AD_FREE = "ad_free";
    static final String SKU_PRO = "pro";

    private WebView web;
    private FrameLayout root;
    private AdView banner;
    private InterstitialAd inter;
    private PermissionRequest pending;
    private File tmp;
    private Uri lastUri;

    private BillingClient billing;
    private final Map<String, ProductDetails> products = new HashMap<>();
    private volatile boolean adFree = false, pro = false;
    private boolean bannerWanted = false;
    private int saves = 0;
    private long lastInterstitial = 0;
    private final AtomicBoolean adsStarted = new AtomicBoolean(false);
    private ConsentInformation consent;

    @Override
    protected void onCreate(Bundle b) {
        super.onCreate(b);
        getWindow().addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON);
        root = new FrameLayout(this);
        root.setBackgroundColor(Color.BLACK);
        web = new WebView(this);
        web.setBackgroundColor(Color.BLACK);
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
        final WebViewAssetLoader loader = new WebViewAssetLoader.Builder()
            .addPathHandler("/assets/", new WebViewAssetLoader.AssetsPathHandler(this)).build();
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
        MobileAds.initialize(this, st -> runOnUiThread(() -> { loadInterstitial(); updateBanner(); }));
    }

    private void loadInterstitial() {
        if (noAds() || !adsStarted.get()) return;
        InterstitialAd.load(this, Ads.INTERSTITIAL, new AdRequest.Builder().build(), new InterstitialAdLoadCallback() {
            @Override public void onAdLoaded(@NonNull InterstitialAd ad) { inter = ad; }
            @Override public void onAdFailedToLoad(@NonNull LoadAdError e) { inter = null; }
        });
    }

    private void maybeShowInterstitial() {
        if (noAds() || inter == null) return;
        long now = SystemClock.elapsedRealtime();
        if (saves % 2 != 0 || now - lastInterstitial < 3 * 60 * 1000) return;   // every 2nd save, max once per 3 min
        lastInterstitial = now;
        inter.setFullScreenContentCallback(new FullScreenContentCallback() {
            @Override public void onAdDismissedFullScreenContent() { inter = null; loadInterstitial(); }
            @Override public void onAdFailedToShowFullScreenContent(@NonNull com.google.android.gms.ads.AdError e) { inter = null; loadInterstitial(); }
        });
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

    /* ---------------- Google Play Billing ---------------- */
    private void setupBilling() {
        billing = BillingClient.newBuilder(this)
            .setListener((res, purchases) -> {
                if (res.getResponseCode() == BillingClient.BillingResponseCode.OK && purchases != null) handlePurchases(purchases);
                else if (res.getResponseCode() == BillingClient.BillingResponseCode.ITEM_ALREADY_OWNED) refreshPurchases();
                else if (res.getResponseCode() != BillingClient.BillingResponseCode.USER_CANCELED)
                    toast(t("ما زبط الشراء، جرّب كمان مرة", "Purchase failed, please try again"));
            })
            .enablePendingPurchases(PendingPurchasesParams.newBuilder().enableOneTimeProducts().build())
            .build();
        connectBilling();
    }

    private void connectBilling() {
        billing.startConnection(new BillingClientStateListener() {
            @Override public void onBillingSetupFinished(@NonNull BillingResult r) {
                if (r.getResponseCode() == BillingClient.BillingResponseCode.OK) { refreshPurchases(); queryProducts(); }
            }
            @Override public void onBillingServiceDisconnected() { }
        });
    }

    private void refreshPurchases() {
        billing.queryPurchasesAsync(QueryPurchasesParams.newBuilder().setProductType(BillingClient.ProductType.INAPP).build(),
            (r, list) -> { if (r.getResponseCode() == BillingClient.BillingResponseCode.OK) handlePurchases(list); });
    }

    private void handlePurchases(List<Purchase> list) {
        boolean a = false, p = false;
        for (Purchase pu : list) {
            if (pu.getPurchaseState() != Purchase.PurchaseState.PURCHASED) continue;
            if (pu.getProducts().contains(SKU_AD_FREE)) a = true;
            if (pu.getProducts().contains(SKU_PRO)) p = true;
            if (!pu.isAcknowledged()) {
                billing.acknowledgePurchase(AcknowledgePurchaseParams.newBuilder().setPurchaseToken(pu.getPurchaseToken()).build(), r -> { });
            }
        }
        adFree = a; pro = p;
        runOnUiThread(() -> { updateBanner(); pushState(); });
    }

    private void queryProducts() {
        List<QueryProductDetailsParams.Product> ps = new ArrayList<>();
        for (String id : new String[]{SKU_AD_FREE, SKU_PRO})
            ps.add(QueryProductDetailsParams.Product.newBuilder().setProductId(id).setProductType(BillingClient.ProductType.INAPP).build());
        billing.queryProductDetailsAsync(QueryProductDetailsParams.newBuilder().setProductList(ps).build(), (r, res) -> {
            if (r.getResponseCode() != BillingClient.BillingResponseCode.OK || res == null) return;
            for (ProductDetails d : res) products.put(d.getProductId(), d);
            runOnUiThread(this::pushState);
        });
    }

    private void buy(String sku) {
        ProductDetails d = products.get(sku);
        if (d == null) { toast(t("المتجر مش جاهز، جرّب بعد شوي", "Store not ready yet, try again shortly")); if (billing.isReady()) queryProducts(); else connectBilling(); return; }
        List<BillingFlowParams.ProductDetailsParams> l = new ArrayList<>();
        l.add(BillingFlowParams.ProductDetailsParams.newBuilder().setProductDetails(d).build());
        billing.launchBillingFlow(this, BillingFlowParams.newBuilder().setProductDetailsParamsList(l).build());
    }

    private String price(String sku) {
        ProductDetails d = products.get(sku);
        if (d == null || d.getOneTimePurchaseOfferDetails() == null) return "";
        return d.getOneTimePurchaseOfferDetails().getFormattedPrice();
    }

    private void pushState() {
        try {
            JSONObject o = new JSONObject();
            o.put("adFree", adFree); o.put("pro", pro);
            o.put("priceAdFree", price(SKU_AD_FREE)); o.put("pricePro", price(SKU_PRO));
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
                saves++;
                final Uri u = lastUri; final String m = mime;
                runOnUiThread(() -> {
                    Toast.makeText(MainActivity.this, t("انحفظ الفيديو بالمعرض (Movies/TrustTalk)", "Video saved to gallery (Movies/TrustTalk)"), Toast.LENGTH_LONG).show();
                    if (share) {
                        Intent i = new Intent(Intent.ACTION_SEND);
                        i.setType(m);
                        i.putExtra(Intent.EXTRA_STREAM, u);
                        i.addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION);
                        startActivity(Intent.createChooser(i, t("ابعت الفيديو", "Share video")));
                    } else {
                        maybeShowInterstitial();
                    }
                });
                return "ok";
            } catch (Exception e) { return "err:" + e.getMessage(); }
        }
        @JavascriptInterface public void buy(String sku) { runOnUiThread(() -> MainActivity.this.buy(sku)); }
        @JavascriptInterface public void restore() { runOnUiThread(MainActivity.this::refreshPurchases); }
        @JavascriptInterface public void banner(boolean want) { runOnUiThread(() -> { bannerWanted = want; updateBanner(); }); }
        @JavascriptInterface public void state() { runOnUiThread(MainActivity.this::pushState); }
        @JavascriptInterface public void privacyOptions() {
            runOnUiThread(() -> UserMessagingPlatform.showPrivacyOptionsForm(MainActivity.this, e -> { }));
        }
    }
}
