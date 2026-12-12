package com.ahmad.ttcaptions;

import android.app.Activity;
import android.content.ContentValues;
import android.content.Intent;
import android.graphics.Color;
import android.media.MediaMetadataRetriever;
import android.net.Uri;
import android.os.Build;
import android.os.Bundle;
import android.os.Environment;
import android.provider.MediaStore;
import android.view.View;
import android.view.Window;
import android.view.WindowManager;
import android.webkit.JavascriptInterface;
import android.webkit.WebChromeClient;
import android.webkit.WebResourceRequest;
import android.webkit.WebResourceResponse;
import android.webkit.WebSettings;
import android.webkit.WebView;
import android.webkit.WebViewClient;
import android.widget.Toast;

import androidx.annotation.NonNull;
import androidx.core.content.FileProvider;
import androidx.webkit.WebViewAssetLoader;

import org.json.JSONArray;
import org.json.JSONObject;

import java.io.File;
import java.io.FileInputStream;
import java.io.FileOutputStream;
import java.io.InputStream;
import java.io.OutputStream;
import java.util.Locale;

public class MainActivity extends Activity {
    static final String HOST = "https://appassets.androidplatform.net";
    private static final int REQ_PICK = 11, REQ_REC = 12;
    private WebView web;
    private File mediaDir;
    private File input, lastOut;
    private Uri recUri;
    private boolean busy = false;
    private Billing billing;
    private boolean pageReady = false;
    private Uri pendingIncoming;

    @Override
    protected void onCreate(Bundle b) {
        super.onCreate(b);
        Window w = getWindow();
        w.addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON);
        w.setStatusBarColor(Color.BLACK);
        mediaDir = new File(getFilesDir(), "media"); mediaDir.mkdirs();
        web = new WebView(this);
        web.setBackgroundColor(Color.BLACK);
        setContentView(web);
        WebSettings s = web.getSettings();
        s.setJavaScriptEnabled(true);
        s.setDomStorageEnabled(true);
        s.setMediaPlaybackRequiresUserGesture(false);
        s.setAllowFileAccess(false);
        final WebViewAssetLoader loader = new WebViewAssetLoader.Builder()
            .addPathHandler("/assets/", new WebViewAssetLoader.AssetsPathHandler(this))
            .addPathHandler("/media/", new WebViewAssetLoader.InternalStoragePathHandler(this, mediaDir))
            .build();
        web.setWebViewClient(new WebViewClient() {
            @Override public WebResourceResponse shouldInterceptRequest(WebView v, WebResourceRequest r) { return loader.shouldInterceptRequest(r.getUrl()); }
            @Override public void onPageFinished(WebView v, String url) {
                pageReady = true; pushStore();
                if (pendingIncoming != null) { Uri u = pendingIncoming; pendingIncoming = null; loadVideo(u, false); }
            }
        });
        web.setWebChromeClient(new WebChromeClient());
        web.addJavascriptInterface(new Bridge(), "Android");
        web.loadUrl(HOST + "/assets/index.html");
        billing = new Billing(this, new Billing.Listener() {
            @Override public void onState() { pushStore(); }
            @Override public void onMessage(String what) {
                runOnUiThread(() -> Toast.makeText(MainActivity.this,
                    "store_not_ready".equals(what) ? getString(R.string.store_not_ready) : what, Toast.LENGTH_SHORT).show());
            }
        });
        handleIncoming(getIntent());
    }

    @Override protected void onNewIntent(Intent i) { super.onNewIntent(i); setIntent(i); handleIncoming(i); }

    @Override protected void onResume() { super.onResume(); if (billing != null) billing.refresh(); }

    /** A video shared to us (e.g. from TrustTalk's «أضف كابشن») or opened with us. */
    private void handleIncoming(Intent i) {
        if (i == null) return;
        Uri u = null;
        if (Intent.ACTION_SEND.equals(i.getAction())) {
            if (Build.VERSION.SDK_INT >= 33) u = i.getParcelableExtra(Intent.EXTRA_STREAM, Uri.class);
            else u = i.getParcelableExtra(Intent.EXTRA_STREAM);
            if (u == null && i.getClipData() != null && i.getClipData().getItemCount() > 0) u = i.getClipData().getItemAt(0).getUri();
        } else if (Intent.ACTION_VIEW.equals(i.getAction())) u = i.getData();
        if (u == null) return;
        i.setAction(Intent.ACTION_MAIN);   // don't re-import on rotation / recreate
        if (pageReady) loadVideo(u, false); else pendingIncoming = u;
    }

    void pushStore() {
        if (!pageReady || billing == null) return;
        try {
            JSONObject o = new JSONObject();
            o.put("pro", billing.isPro());
            o.put("priceMonthly", billing.price("monthly")); o.put("priceYearly", billing.price("yearly"));
            o.put("trialMonthly", billing.hasTrial("monthly")); o.put("trialYearly", billing.hasTrial("yearly"));
            js("window.onStore && onStore(" + o + ")");
        } catch (Exception ignored) { }
    }

    void js(final String code) { runOnUiThread(() -> web.evaluateJavascript(code, null)); }
    static String q(String s) { return JSONObject.quote(s == null ? "" : s); }

    @Override public void onBackPressed() {
        web.evaluateJavascript("window.onBack ? onBack() : false", v -> { if (!"true".equals(v)) MainActivity.super.onBackPressed(); });
    }

    @Override
    protected void onActivityResult(int req, int res, Intent data) {
        super.onActivityResult(req, res, data);
        if (res != RESULT_OK) { js("window.onVideo && onVideo({ok:false,err:'cancel'})"); return; }
        Uri u = req == REQ_REC ? (data != null && data.getData() != null ? data.getData() : recUri) : (data == null ? null : data.getData());
        if (u == null) { js("window.onVideo && onVideo({ok:false,err:'nodata'})"); return; }
        loadVideo(u, req == REQ_REC && recUri != null && u.equals(recUri));
    }

    void loadVideo(final Uri src, final boolean fromCapture) {
        js("window.onBusy && onBusy(true)");
        new Thread(() -> {
            try {
                for (File f : mediaDir.listFiles()) if (!f.getName().startsWith("rec_")) f.delete();
                input = new File(mediaDir, "in_" + System.currentTimeMillis() + ".mp4");
                if (fromCapture) {
                    File tmp = new File(mediaDir, "rec_capture.mp4");
                    tmp.renameTo(input);
                } else {
                    try (InputStream in = getContentResolver().openInputStream(src); OutputStream out = new FileOutputStream(input)) {
                        byte[] buf = new byte[1 << 16]; int n; while ((n = in.read(buf)) > 0) out.write(buf, 0, n);
                    }
                }
                MediaMetadataRetriever mr = new MediaMetadataRetriever();
                mr.setDataSource(input.getAbsolutePath());
                int vw = parse(mr.extractMetadata(MediaMetadataRetriever.METADATA_KEY_VIDEO_WIDTH));
                int vh = parse(mr.extractMetadata(MediaMetadataRetriever.METADATA_KEY_VIDEO_HEIGHT));
                int rot = parse(mr.extractMetadata(MediaMetadataRetriever.METADATA_KEY_VIDEO_ROTATION));
                long dur = parse(mr.extractMetadata(MediaMetadataRetriever.METADATA_KEY_DURATION));
                mr.release();
                if (rot == 90 || rot == 270) { int t = vw; vw = vh; vh = t; }
                JSONObject o = new JSONObject();
                o.put("ok", true); o.put("url", HOST + "/media/" + input.getName()); o.put("w", vw); o.put("h", vh); o.put("dur", dur / 1000.0);
                js("window.onVideo && onVideo(" + o + ")");
            } catch (Exception e) {
                js("window.onVideo && onVideo({ok:false,err:" + q(e.toString()) + "})");
            }
        }).start();
    }

    static int parse(String s) { try { return Integer.parseInt(s); } catch (Exception e) { return 0; } }

    Uri saveToGallery(File f, String name) throws Exception {
        if (Build.VERSION.SDK_INT >= 29) {
            ContentValues cv = new ContentValues();
            cv.put(MediaStore.Video.Media.DISPLAY_NAME, name);
            cv.put(MediaStore.Video.Media.MIME_TYPE, "video/mp4");
            cv.put(MediaStore.Video.Media.RELATIVE_PATH, Environment.DIRECTORY_MOVIES + "/TrustTalk");
            cv.put(MediaStore.Video.Media.IS_PENDING, 1);
            Uri u = getContentResolver().insert(MediaStore.Video.Media.EXTERNAL_CONTENT_URI, cv);
            try (OutputStream out = getContentResolver().openOutputStream(u); InputStream in = new FileInputStream(f)) {
                byte[] buf = new byte[1 << 16]; int n; while ((n = in.read(buf)) > 0) out.write(buf, 0, n);
            }
            cv.clear(); cv.put(MediaStore.Video.Media.IS_PENDING, 0);
            getContentResolver().update(u, cv, null, null);
            return u;
        }
        File dir = new File(Environment.getExternalStoragePublicDirectory(Environment.DIRECTORY_MOVIES), "TrustTalk");
        dir.mkdirs();
        File dst = new File(dir, name);
        try (OutputStream out = new FileOutputStream(dst); InputStream in = new FileInputStream(f)) {
            byte[] buf = new byte[1 << 16]; int n; while ((n = in.read(buf)) > 0) out.write(buf, 0, n);
        }
        return Uri.fromFile(dst);
    }

    final class Bridge {
        @JavascriptInterface public String lang() { return Locale.getDefault().getLanguage(); }
        @JavascriptInterface public boolean isPro() { return billing != null && billing.isPro(); }
        @JavascriptInterface public void buy(String sku) { runOnUiThread(() -> billing.buy(MainActivity.this, sku)); }
        @JavascriptInterface public void restore() { runOnUiThread(() -> { billing.refresh(); Toast.makeText(MainActivity.this, getString(R.string.restoring), Toast.LENGTH_SHORT).show(); }); }
        @JavascriptInterface public boolean redeem(String c) {
            boolean ok = billing != null && billing.redeem(c);
            if (ok) runOnUiThread(MainActivity.this::pushStore);
            return ok;
        }
        @JavascriptInterface public void state() { runOnUiThread(MainActivity.this::pushStore); }
        @JavascriptInterface public void manage() {
            runOnUiThread(() -> {
                try { startActivity(new Intent(Intent.ACTION_VIEW, Uri.parse("https://play.google.com/store/account/subscriptions?sku=" + Billing.PRODUCT + "&package=" + getPackageName()))); }
                catch (Exception ignored) { }
            });
        }
        @JavascriptInterface public boolean serverReady() { return true; }

        @JavascriptInterface public void pickVideo() {
            runOnUiThread(() -> {
                Intent i = new Intent(Intent.ACTION_GET_CONTENT); i.setType("video/*"); i.addCategory(Intent.CATEGORY_OPENABLE);
                startActivityForResult(Intent.createChooser(i, null), REQ_PICK);
            });
        }

        @JavascriptInterface public void recordVideo() {
            runOnUiThread(() -> {
                try {
                    File f = new File(mediaDir, "rec_capture.mp4"); f.delete();
                    recUri = FileProvider.getUriForFile(MainActivity.this, "com.ahmad.ttcaptions.files", f);
                    Intent i = new Intent(MediaStore.ACTION_VIDEO_CAPTURE);
                    i.putExtra(MediaStore.EXTRA_OUTPUT, recUri);
                    i.putExtra("android.intent.extras.CAMERA_FACING", 1);
                    i.putExtra("android.intent.extras.LENS_FACING_FRONT", 1);
                    i.putExtra("android.intent.extra.USE_FRONT_CAMERA", true);
                    i.addFlags(Intent.FLAG_GRANT_WRITE_URI_PERMISSION | Intent.FLAG_GRANT_READ_URI_PERMISSION);
                    startActivityForResult(i, REQ_REC);
                } catch (Exception e) { js("window.onVideo && onVideo({ok:false,err:" + q(e.toString()) + "})"); }
            });
        }

        /** On-device Whisper. Progress: onTranscript({progress:stage,pct}); result: onTranscript({ok, language, words}) */
        @JavascriptInterface public void transcribe(final String langHint) {
            if (input == null) { js("window.onTranscript && onTranscript({ok:false,err:'novideo'})"); return; }
            final File video = input;
            new Thread(() -> {
                try {
                    String res = Whisper.transcribe(MainActivity.this, video, langHint == null ? "" : langHint,
                        (stage, pct) -> js("window.onTranscript && onTranscript({progress:" + q(stage) + ",pct:" + pct + "})"));
                    JSONObject o = new JSONObject(res); o.put("ok", true);
                    js("window.onTranscript && onTranscript(" + o + ")");
                } catch (Throwable e) {
                    js("window.onTranscript && onTranscript({ok:false,err:" + q(String.valueOf(e.getMessage())) + "})");
                }
            }).start();
        }

        @JavascriptInterface public boolean modelReady() {
            File dir = new File(getFilesDir(), "whisper");
            for (String[] m : Whisper.MODELS) { File f = new File(dir, m[0]); if (f.exists() && f.length() >= Long.parseLong(m[2])) return true; }
            return false;
        }

        /** json {from, to, texts:[...]} -> onTranslated({ok, texts:[...]}) using on-device ML Kit models */
        @JavascriptInterface public void translate(final String json) {
            try {
                JSONObject j = new JSONObject(json);
                JSONArray a = j.getJSONArray("texts");
                String[] texts = new String[a.length()];
                for (int i = 0; i < texts.length; i++) texts[i] = a.getString(i);
                Translate.run(j.getString("from"), j.getString("to"), texts, new Translate.Done() {
                    @Override public void ok(String[] out) {
                        JSONArray r = new JSONArray(); for (String s : out) r.put(s);
                        js("window.onTranslated && onTranslated({ok:true,texts:" + r + "})");
                    }
                    @Override public void fail(String err) { js("window.onTranslated && onTranslated({ok:false,err:" + q(err) + "})"); }
                    @Override public void progress(String what) { js("window.onTranslated && onTranslated({progress:" + q(what) + "})"); }
                });
            } catch (Exception e) { js("window.onTranslated && onTranslated({ok:false,err:" + q(e.toString()) + "})"); }
        }

        /** Burn the captions into the video natively, then save to the gallery (and share if asked). */
        @JavascriptInterface public void exportVideo(final String spec, final boolean share) {
            if (busy || input == null) return;
            busy = true;
            new Thread(() -> {
                try {
                    lastOut = new File(mediaDir, "out_" + System.currentTimeMillis() + ".mp4");
                    Exporter ex = new Exporter(MainActivity.this, input, lastOut, new JSONObject(spec));
                    ex.run(p -> js("window.onExport && onExport({progress:" + p + "})"));
                    Uri u = saveToGallery(lastOut, "TrustTalkCaptions_" + System.currentTimeMillis() + ".mp4");
                    js("window.onExport && onExport({ok:true})");
                    runOnUiThread(() -> {
                        Toast.makeText(MainActivity.this, getString(R.string.saved), Toast.LENGTH_LONG).show();
                        if (share) {
                            Intent i = new Intent(Intent.ACTION_SEND); i.setType("video/mp4");
                            i.putExtra(Intent.EXTRA_STREAM, u); i.addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION);
                            startActivity(Intent.createChooser(i, getString(R.string.share)));
                        }
                    });
                } catch (Throwable e) {
                    js("window.onExport && onExport({ok:false,err:" + q(e.toString()) + "})");
                } finally { busy = false; }
            }).start();
        }
    }
}
