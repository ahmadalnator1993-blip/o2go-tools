package com.ahmad.prompter;

import android.graphics.Bitmap;
import android.graphics.BitmapFactory;
import android.graphics.SurfaceTexture;
import android.media.AudioAttributes;
import android.media.AudioFormat;
import android.media.AudioTrack;
import android.media.MediaCodec;
import android.media.MediaCodecInfo;
import android.media.MediaExtractor;
import android.media.MediaFormat;
import android.media.MediaPlayer;
import android.opengl.EGL14;
import android.opengl.EGLConfig;
import android.opengl.EGLContext;
import android.opengl.EGLDisplay;
import android.opengl.EGLExt;
import android.opengl.EGLSurface;
import android.opengl.GLES11Ext;
import android.opengl.GLES20;
import android.opengl.GLUtils;
import android.os.Handler;
import android.os.HandlerThread;
import android.os.SystemClock;
import android.view.Surface;

import org.json.JSONObject;

import java.io.File;
import java.io.FileInputStream;
import java.io.InputStream;
import java.io.RandomAccessFile;
import java.nio.ByteBuffer;
import java.nio.ByteOrder;
import java.nio.FloatBuffer;
import java.util.Arrays;
import java.util.concurrent.CountDownLatch;
import java.util.concurrent.TimeUnit;

/**
 * Review screen after recording. The take was recorded without the colour look, so here it plays through the look shader live
 * (any filter / strength / contrast change shows at once), the voice effect is played live from the clean mic track (change
 * echo or its strength and hear it right away, no "apply"), there is a seek position, and export bakes both into the final MP4.
 */
final class Editor {
    private static final int SR = NativeCam.SR;
    private final NativeCam.Host host; private final File dir;
    private HandlerThread th; private Handler h;
    private EGLDisplay dpy = EGL14.EGL_NO_DISPLAY; private EGLContext ctx = EGL14.EGL_NO_CONTEXT; private EGLConfig cfg;
    private EGLSurface win = EGL14.EGL_NO_SURFACE, pbuf = EGL14.EGL_NO_SURFACE;
    private LookGL look; private int oes, lutTex, markTex; private String lutLoaded = "", lutWanted = ""; private boolean lutOk = false;
    private SurfaceTexture st; private Surface stSurf; private MediaPlayer mp; private FloatBuffer quad;
    private final float[] stm = new float[16]; private volatile boolean newFrame = false; private boolean haveFrame = false;
    private volatile Surface target; private volatile int tw, thh; private volatile float panel = 0;
    private volatile JSONObject P = new JSONObject();
    private int vw = 1080, vh = 1920; private long dur = 0; private volatile boolean playing = false;
    private String base = ""; private AudioOut audio;
    private volatile boolean exporting = false;

    Editor(NativeCam.Host host, File dir) { this.host = host; this.dir = dir; }

    static String baseOf(String name) { return new File(name).getName().replaceAll("(_fx\\d+|_ex\\d+)?\\.mp4$", ""); }

    /* ------------------------------------------------------------ open / close */
    void open(JSONObject o) {
        close();
        base = baseOf(o.optString("name", ""));
        JSONObject lk = o.optJSONObject("look"); P = lk == null ? new JSONObject() : lk; lutWanted = P.optString("lut", "");
        panel = (float) o.optDouble("panel", 0);
        final String fx = o.optString("fx", "studio"); final int wet = o.optInt("wet", 30);
        th = new HandlerThread("tt-ed"); th.start(); h = new Handler(th.getLooper());
        h.post(() -> {
            try {
                setupEgl();
                File f = new File(dir, base + ".mp4");
                mp = new MediaPlayer();
                mp.setDataSource(f.getAbsolutePath()); mp.setSurface(stSurf); mp.setVolume(0f, 0f);
                mp.prepare();
                vw = Math.max(2, mp.getVideoWidth()); vh = Math.max(2, mp.getVideoHeight()); dur = mp.getDuration();
                mp.setOnCompletionListener(m -> { playing = false; if (audio != null) audio.pause(); pos(); });
                mp.setOnSeekCompleteListener(m -> pos());
                File pcm = new File(dir, base + ".pcm");
                audio = new AudioOut(pcm, fx, wet); audio.start();
                mp.seekTo(0, MediaPlayer.SEEK_CLOSEST);
                host.js("window.onEd && onEd({ok:true,dur:" + dur + ",w:" + vw + ",h:" + vh + ",audio:" + pcm.exists() + "})");
            } catch (Throwable e) {
                host.js("window.onEd && onEd({ok:false,err:" + JSONObject.quote(e.toString()) + "})");
            }
        });
    }

    void close() {
        if (th == null) return;
        final HandlerThread t = th; final Handler hh = h; th = null; h = null; playing = false;
        final CountDownLatch done = new CountDownLatch(1);
        hh.removeCallbacksAndMessages(null);
        hh.post(() -> {
            try {
                if (audio != null) { audio.quit(); audio = null; }
                if (mp != null) { try { mp.release(); } catch (Throwable ignored) { } mp = null; }
                releaseEgl();
            } catch (Throwable ignored) { }
            done.countDown(); t.quitSafely();
        });
        try { done.await(1200, TimeUnit.MILLISECONDS); } catch (InterruptedException ignored) { }
    }

    /* ------------------------------------------------------------ controls from the page */
    void setSurface(Surface s, int w, int hh) { target = s; tw = w; thh = hh; Handler x = h; if (x != null) x.post(() -> { attach(s); render(); }); }
    void params(String json) { try { P = new JSONObject(json); lutWanted = P.optString("lut", ""); } catch (Exception ignored) { } Handler x = h; if (x != null) x.post(this::render); }
    void panel(float f) { panel = Math.max(0, Math.min(.8f, f)); Handler x = h; if (x != null) x.post(this::render); }
    void fx(String fx, int wet) { AudioOut a = audio; if (a != null) a.set(fx, wet); }

    void play(boolean on) {
        Handler x = h; if (x == null) return;
        x.post(() -> {
            if (mp == null || exporting && on) return;
            try {
                if (on) {
                    if (mp.getCurrentPosition() >= dur - 80) mp.seekTo(0, MediaPlayer.SEEK_CLOSEST);
                    mp.start(); playing = true;
                    if (audio != null) audio.play(mp.getCurrentPosition());
                    tick();
                } else {
                    if (mp.isPlaying()) mp.pause();
                    playing = false; if (audio != null) audio.pause();
                }
            } catch (Throwable ignored) { }
            pos();
        });
    }

    void seek(long ms) {
        Handler x = h; if (x == null) return;
        x.post(() -> {
            if (mp == null) return;
            try {
                long t = Math.max(0, Math.min(dur, ms));
                mp.seekTo(t, MediaPlayer.SEEK_CLOSEST);
                if (playing && audio != null) audio.play(t);
            } catch (Throwable ignored) { }
        });
    }

    private final Runnable ticker = this::tick;
    private void tick() {
        Handler x = h; if (x == null) return;
        x.removeCallbacks(ticker);
        if (!playing || mp == null) return;
        try {
            long v = mp.getCurrentPosition();
            AudioOut a = audio;
            if (a != null && a.running()) { long d = a.ms() - v; if (Math.abs(d) > 90) a.play(v); }   // keep the voice on the lips
        } catch (Throwable ignored) { }
        pos();
        x.postDelayed(ticker, 150);
    }

    private void pos() {
        long t = 0; try { if (mp != null) t = mp.getCurrentPosition(); } catch (Throwable ignored) { }
        host.js("window.onEdPos && onEdPos({t:" + t + ",d:" + dur + ",p:" + playing + "})");
    }

    /* ------------------------------------------------------------ GL */
    private void setupEgl() {
        dpy = EGL14.eglGetDisplay(EGL14.EGL_DEFAULT_DISPLAY);
        int[] v = new int[2]; EGL14.eglInitialize(dpy, v, 0, v, 1);
        int[] attr = { EGL14.EGL_RED_SIZE, 8, EGL14.EGL_GREEN_SIZE, 8, EGL14.EGL_BLUE_SIZE, 8, EGL14.EGL_ALPHA_SIZE, 8,
            EGL14.EGL_RENDERABLE_TYPE, EGL14.EGL_OPENGL_ES2_BIT, EGL14.EGL_NONE };
        EGLConfig[] c = new EGLConfig[1]; int[] n = new int[1];
        EGL14.eglChooseConfig(dpy, attr, 0, c, 0, 1, n, 0); cfg = c[0];
        ctx = EGL14.eglCreateContext(dpy, cfg, EGL14.EGL_NO_CONTEXT, new int[]{EGL14.EGL_CONTEXT_CLIENT_VERSION, 2, EGL14.EGL_NONE}, 0);
        pbuf = EGL14.eglCreatePbufferSurface(dpy, cfg, new int[]{EGL14.EGL_WIDTH, 1, EGL14.EGL_HEIGHT, 1, EGL14.EGL_NONE}, 0);
        EGL14.eglMakeCurrent(dpy, pbuf, pbuf, ctx);
        look = new LookGL(true);
        quad = quadBuf();
        int[] t = new int[3]; GLES20.glGenTextures(3, t, 0); oes = t[0]; lutTex = t[1]; markTex = t[2];
        GLES20.glBindTexture(GLES11Ext.GL_TEXTURE_EXTERNAL_OES, oes); NativeCam.texParams(GLES11Ext.GL_TEXTURE_EXTERNAL_OES);
        GLES20.glBindTexture(GLES20.GL_TEXTURE_2D, lutTex); NativeCam.texParams(GLES20.GL_TEXTURE_2D);
        GLES20.glBindTexture(GLES20.GL_TEXTURE_2D, markTex); NativeCam.texParams(GLES20.GL_TEXTURE_2D);
        Bitmap mk = NativeCam.makeMark(); GLUtils.texImage2D(GLES20.GL_TEXTURE_2D, 0, mk, 0); mk.recycle();
        lutLoaded = ""; lutOk = false; haveFrame = false;
        st = new SurfaceTexture(oes);
        st.setOnFrameAvailableListener(s -> { newFrame = true; render(); }, h);
        stSurf = new Surface(st);
        attach(target);
    }

    static FloatBuffer quadBuf() {
        FloatBuffer q = ByteBuffer.allocateDirect(32).order(ByteOrder.nativeOrder()).asFloatBuffer();
        q.put(new float[]{-1, -1, 1, -1, -1, 1, 1, 1}).position(0); return q;
    }

    private void attach(Surface s) {
        if (dpy == EGL14.EGL_NO_DISPLAY) return;
        if (win != EGL14.EGL_NO_SURFACE) { EGL14.eglMakeCurrent(dpy, pbuf, pbuf, ctx); EGL14.eglDestroySurface(dpy, win); win = EGL14.EGL_NO_SURFACE; }
        if (s == null || !s.isValid()) return;
        // the camera may still be letting go of this surface for a moment
        for (int i = 0; i < 12 && win == EGL14.EGL_NO_SURFACE; i++) {
            EGLSurface w = EGL14.eglCreateWindowSurface(dpy, cfg, s, new int[]{EGL14.EGL_NONE}, 0);
            if (w != null && w != EGL14.EGL_NO_SURFACE) win = w; else SystemClock.sleep(60);
        }
    }

    private void loadLut() {
        if (lutWanted.equals(lutLoaded)) return;
        lutLoaded = lutWanted; lutOk = loadLut(host, lutWanted, lutTex);
    }

    static boolean loadLut(NativeCam.Host host, String name, int tex) {
        if (name == null || name.isEmpty()) return false;
        try (InputStream in = host.act().getAssets().open("luts/" + name + ".png")) {
            Bitmap b = BitmapFactory.decodeStream(in);
            GLES20.glActiveTexture(GLES20.GL_TEXTURE1); GLES20.glBindTexture(GLES20.GL_TEXTURE_2D, tex);
            GLUtils.texImage2D(GLES20.GL_TEXTURE_2D, 0, b, 0); b.recycle();
            GLES20.glActiveTexture(GLES20.GL_TEXTURE0);
            return true;
        } catch (Exception e) { return false; }
    }

    private void render() {
        if (st == null || dpy == EGL14.EGL_NO_DISPLAY) return;
        try {
            EGL14.eglMakeCurrent(dpy, pbuf, pbuf, ctx);
            if (newFrame) { newFrame = false; st.updateTexImage(); st.getTransformMatrix(stm); haveFrame = true; }
            loadLut();
            if (win == EGL14.EGL_NO_SURFACE || tw <= 0 || thh <= 0) return;
            EGL14.eglMakeCurrent(dpy, win, win, ctx);
            GLES20.glViewport(0, 0, tw, thh); GLES20.glClearColor(0, 0, 0, 1); GLES20.glClear(GLES20.GL_COLOR_BUFFER_BIT);
            if (haveFrame) {
                int area = Math.round(thh * (1 - panel)), pad = Math.round(Math.min(tw, area) * .02f);
                int rw = tw - pad * 2, rh = area - pad * 2;
                if (rh < thh * .25f) { rh = thh; pad = 0; }
                float s = Math.min(rw / (float) vw, rh / (float) vh);
                int dw = Math.round(vw * s), dh = Math.round(vh * s);
                int x = (tw - dw) / 2, top = pad + (rh - dh) / 2, y = thh - top - dh;
                look.draw(oes, stm, vw, vh, x, y, dw, dh, false, P, lutTex, lutOk, markTex, quad);
            }
            EGL14.eglSwapBuffers(dpy, win);
        } catch (Throwable ignored) { }
    }

    private void releaseEgl() {
        try { if (stSurf != null) stSurf.release(); } catch (Throwable ignored) { }
        try { if (st != null) st.release(); } catch (Throwable ignored) { }
        st = null; stSurf = null;
        if (dpy != EGL14.EGL_NO_DISPLAY) {
            EGL14.eglMakeCurrent(dpy, EGL14.EGL_NO_SURFACE, EGL14.EGL_NO_SURFACE, EGL14.EGL_NO_CONTEXT);
            if (win != EGL14.EGL_NO_SURFACE) EGL14.eglDestroySurface(dpy, win);
            if (pbuf != EGL14.EGL_NO_SURFACE) EGL14.eglDestroySurface(dpy, pbuf);
            if (ctx != EGL14.EGL_NO_CONTEXT) EGL14.eglDestroyContext(dpy, ctx);
        }
        win = pbuf = EGL14.EGL_NO_SURFACE; ctx = EGL14.EGL_NO_CONTEXT; dpy = EGL14.EGL_NO_DISPLAY;
    }

    /* ------------------------------------------------------------ live voice: clean mic track -> effect -> speaker, following the video */
    final class AudioOut extends Thread {
        private final File pcmF; private AudioTrack at;
        private volatile String fx; private volatile int wet;
        private volatile NativeCam.Voice v;
        private volatile boolean run = true, want = false, started = false;
        private volatile long req = -1, baseFrame = 0;
        AudioOut(File f, String fx, int wet) { super("tt-ed-audio"); pcmF = f; this.fx = fx; this.wet = wet; }
        void set(String f, int w) { fx = f; wet = w; NativeCam.Voice x = v; if (x != null) x.set(f, w / 100f, 1f); }
        void play(long ms) { req = ms * SR / 1000; want = true; }
        void pause() { want = false; }
        void quit() { run = false; want = false; try { join(600); } catch (InterruptedException ignored) { } }
        boolean running() { return started && req < 0; }
        long ms() { AudioTrack a = at; if (a == null) return 0; return (baseFrame + (a.getPlaybackHeadPosition() & 0xffffffffL)) * 1000L / SR; }

        @Override public void run() {
            if (!pcmF.exists()) return;
            try (RandomAccessFile raf = new RandomAccessFile(pcmF, "r")) {
                int min = AudioTrack.getMinBufferSize(SR, AudioFormat.CHANNEL_OUT_STEREO, AudioFormat.ENCODING_PCM_16BIT);
                at = new AudioTrack.Builder()
                    .setAudioAttributes(new AudioAttributes.Builder().setUsage(AudioAttributes.USAGE_MEDIA).setContentType(AudioAttributes.CONTENT_TYPE_MOVIE).build())
                    .setAudioFormat(new AudioFormat.Builder().setSampleRate(SR).setChannelMask(AudioFormat.CHANNEL_OUT_STEREO).setEncoding(AudioFormat.ENCODING_PCM_16BIT).build())
                    .setBufferSizeInBytes(Math.max(min, 4096 * 4)).setTransferMode(AudioTrack.MODE_STREAM).build();
                final int N = 1024; byte[] in = new byte[N * 2]; float[] c = new float[N], L = new float[N], R = new float[N]; short[] out = new short[N * 2];
                long len = raf.length();
                while (run) {
                    long r = req;
                    if (r >= 0) {
                        req = -1;
                        try { at.pause(); at.flush(); } catch (Throwable ignored) { }
                        started = false;
                        raf.seek(Math.max(0, Math.min(len, r * 2)) & ~1L); baseFrame = r;
                        NativeCam.Voice x = new NativeCam.Voice(false); x.set(fx, wet / 100f, 1f); v = x;
                    }
                    if (!want) { if (started) { try { at.pause(); } catch (Throwable ignored) { } started = false; } SystemClock.sleep(8); continue; }
                    int k = raf.read(in, 0, N * 2);
                    if (k <= 0) { Arrays.fill(out, (short) 0); k = N * 2; if (!started) { at.play(); started = true; } at.write(out, 0, N * 2); continue; }
                    int n = k / 2;
                    for (int i = 0; i < n; i++) c[i] = (short) ((in[i * 2] & 0xff) | (in[i * 2 + 1] << 8)) / 32768f;
                    NativeCam.Voice x = v; if (x == null) { x = new NativeCam.Voice(false); x.set(fx, wet / 100f, 1f); v = x; }
                    x.post(c, n, L, R);
                    for (int i = 0; i < n; i++) { out[i * 2] = NativeCam.clip(L[i]); out[i * 2 + 1] = NativeCam.clip(R[i]); }
                    if (!started) { at.play(); started = true; }
                    at.write(out, 0, n * 2);
                }
            } catch (Throwable ignored) {
            } finally {
                try { if (at != null) { at.stop(); at.release(); } } catch (Throwable ignored) { }
                at = null;
            }
        }
    }

    /* ------------------------------------------------------------ export: look + voice baked into a new MP4 */
    void export(JSONObject o) {
        if (exporting) return;
        exporting = true;
        play(false);
        final String b = baseOf(o.optString("name", base + ".mp4"));
        final JSONObject lk = o.optJSONObject("look") == null ? new JSONObject() : o.optJSONObject("look");
        final String fx = o.optString("fx", "studio"); final int wet = o.optInt("wet", 30), idx = o.optInt("idx", 1);
        new Thread(() -> {
            File out = new File(dir, b + "_ex" + idx + ".mp4");
            try {
                exportRun(b, lk, fx, wet, out);
                File[] old = dir.listFiles();
                if (old != null) for (File f : old) if (f.getName().startsWith(b + "_ex") && !f.equals(out)) f.delete();
                JSONObject r = new JSONObject(); r.put("ok", true); r.put("name", out.getName());
                r.put("url", "https://appassets.androidplatform.net/rec/" + out.getName());
                host.js("window.onEdExport && onEdExport(" + r + ")");
            } catch (Throwable e) {
                out.delete();
                host.js("window.onEdExport && onEdExport({ok:false,err:" + JSONObject.quote(e.toString()) + "})");
            } finally { exporting = false; }
        }, "tt-export").start();
    }

    private int lastPr = -1;
    private void progress(int p) { if (p != lastPr) { lastPr = p; host.js("window.onEdExport && onEdExport({progress:" + p + "})"); } }

    private void exportRun(String b, JSONObject lk, String fx, int wet, File out) throws Exception {
        File src = new File(dir, b + ".mp4"), pcm = new File(dir, b + ".pcm");
        lastPr = -1; progress(0);
        MediaExtractor ex = new MediaExtractor(); ex.setDataSource(src.getAbsolutePath());
        int vt = -1, atk = -1;
        for (int i = 0; i < ex.getTrackCount(); i++) {
            String mime = ex.getTrackFormat(i).getString(MediaFormat.KEY_MIME);
            if (mime == null) continue;
            if (mime.startsWith("video/") && vt < 0) vt = i;
            if (mime.startsWith("audio/") && atk < 0) atk = i;
        }
        if (vt < 0) { ex.release(); throw new Exception("no video"); }
        boolean hasAudio = pcm.exists() || atk >= 0;
        NativeCam.Mux m = new NativeCam.Mux(out, hasAudio ? 2 : 1);
        try {
          try {
            // audio first (small); the muxer keeps it until the video track is ready
            if (pcm.exists()) renderAudio(pcm, fx, wet, m, p -> progress(p * 12 / 100));
            else if (atk >= 0) copyTrack(src, atk, m, null);
            MediaFormat vf = ex.getTrackFormat(vt);
            if (LookGL.identity(lk)) { ex.release(); ex = null; copyTrack(src, vt, m, p -> progress(12 + p * 88 / 100)); }
            else { reencode(ex, vt, vf, lk, m); }
          } catch (Exception e) { m.waitStop(1); throw e; }
            m.waitStop(6000);
            if (!m.ok()) throw new Exception("mux");
        } finally { if (ex != null) ex.release(); }
        progress(100);
    }

    interface Prog { void on(int pct); }

    static void renderAudio(File pcm, String fx, int wet, NativeCam.Mux m, Prog prog) throws Exception {
        NativeCam.Voice v = new NativeCam.Voice(false); v.set(fx, wet / 100f, 1f);
        MediaFormat f = MediaFormat.createAudioFormat(MediaFormat.MIMETYPE_AUDIO_AAC, SR, 2);
        f.setInteger(MediaFormat.KEY_AAC_PROFILE, MediaCodecInfo.CodecProfileLevel.AACObjectLC);
        f.setInteger(MediaFormat.KEY_BIT_RATE, 192_000); f.setInteger(MediaFormat.KEY_MAX_INPUT_SIZE, 16384);
        MediaCodec c = MediaCodec.createEncoderByType(MediaFormat.MIMETYPE_AUDIO_AAC);
        c.configure(f, null, null, MediaCodec.CONFIGURE_FLAG_ENCODE); c.start();
        int track = -1; long frames = 0, total = Math.max(1, pcm.length() / 2);
        final int N = 1024; byte[] buf = new byte[N * 2]; float[] cl = new float[N], L = new float[N], R = new float[N]; byte[] stb = new byte[N * 4];
        try (FileInputStream in = new FileInputStream(pcm)) {
            int k;
            while ((k = in.read(buf)) > 0) {
                int n = k / 2;
                for (int i = 0; i < n; i++) cl[i] = (short) ((buf[i * 2] & 0xff) | (buf[i * 2 + 1] << 8)) / 32768f;
                v.post(cl, n, L, R);
                for (int i = 0; i < n; i++) { short l = NativeCam.clip(L[i]), r = NativeCam.clip(R[i]); stb[i * 4] = (byte) l; stb[i * 4 + 1] = (byte) (l >> 8); stb[i * 4 + 2] = (byte) r; stb[i * 4 + 3] = (byte) (r >> 8); }
                NativeCam.feed(c, stb, n * 4, frames * 1_000_000L / SR, false); frames += n;
                track = NativeCam.drainAac(c, m, track, false);
                if (prog != null) prog.on((int) (frames * 100 / total));
            }
        }
        NativeCam.feed(c, new byte[0], 0, frames * 1_000_000L / SR, true);
        NativeCam.drainAac(c, m, track, true);
        try { c.stop(); } catch (Exception ignored) { }
        c.release(); m.trackDone();
    }

    private static void copyTrack(File src, int t, NativeCam.Mux m, Prog prog) throws Exception {
        MediaExtractor ex = new MediaExtractor(); ex.setDataSource(src.getAbsolutePath());
        try {
            ex.selectTrack(t); MediaFormat f = ex.getTrackFormat(t);
            long durUs = f.containsKey(MediaFormat.KEY_DURATION) ? Math.max(1, f.getLong(MediaFormat.KEY_DURATION)) : 1;
            int track = m.add(f);
            ByteBuffer bb = ByteBuffer.allocate(f.containsKey(MediaFormat.KEY_MAX_INPUT_SIZE) ? Math.max(f.getInteger(MediaFormat.KEY_MAX_INPUT_SIZE), 1 << 20) : 8 << 20);
            MediaCodec.BufferInfo info = new MediaCodec.BufferInfo();
            while (true) {
                int sz = ex.readSampleData(bb, 0); if (sz < 0) break;
                info.set(0, sz, ex.getSampleTime(), (ex.getSampleFlags() & MediaExtractor.SAMPLE_FLAG_SYNC) != 0 ? MediaCodec.BUFFER_FLAG_KEY_FRAME : 0);
                m.write(track, bb, info);
                if (prog != null) prog.on((int) Math.min(100, ex.getSampleTime() * 100 / durUs));
                ex.advance();
            }
        } finally { ex.release(); m.trackDone(); }
    }

    /** decode -> look shader -> encode, frame by frame */
    private void reencode(MediaExtractor ex, int vt, MediaFormat vf, JSONObject lk, NativeCam.Mux m) throws Exception {
        int W = vf.getInteger(MediaFormat.KEY_WIDTH), H = vf.getInteger(MediaFormat.KEY_HEIGHT);
        int fps = vf.containsKey(MediaFormat.KEY_FRAME_RATE) ? vf.getInteger(MediaFormat.KEY_FRAME_RATE) : 30;
        long durUs = vf.containsKey(MediaFormat.KEY_DURATION) ? Math.max(1, vf.getLong(MediaFormat.KEY_DURATION)) : 1;
        HandlerThread cbT = new HandlerThread("tt-exp-cb"); cbT.start();
        EGLDisplay d = EGL14.eglGetDisplay(EGL14.EGL_DEFAULT_DISPLAY);
        int[] v = new int[2]; EGL14.eglInitialize(d, v, 0, v, 1);
        int[] attr = { EGL14.EGL_RED_SIZE, 8, EGL14.EGL_GREEN_SIZE, 8, EGL14.EGL_BLUE_SIZE, 8, EGL14.EGL_ALPHA_SIZE, 8,
            EGL14.EGL_RENDERABLE_TYPE, EGL14.EGL_OPENGL_ES2_BIT, 0x3142 /*EGL_RECORDABLE_ANDROID*/, 1, EGL14.EGL_NONE };
        EGLConfig[] c = new EGLConfig[1]; int[] n = new int[1];
        EGL14.eglChooseConfig(d, attr, 0, c, 0, 1, n, 0);
        EGLContext x = EGL14.eglCreateContext(d, c[0], EGL14.EGL_NO_CONTEXT, new int[]{EGL14.EGL_CONTEXT_CLIENT_VERSION, 2, EGL14.EGL_NONE}, 0);
        NativeCam.VideoEnc enc = null; EGLSurface es = EGL14.EGL_NO_SURFACE; MediaCodec dec = null; SurfaceTexture xst = null; Surface ds = null;
        try {
            enc = new NativeCam.VideoEnc(W, H, fps, m);
            es = EGL14.eglCreateWindowSurface(d, c[0], enc.input, new int[]{EGL14.EGL_NONE}, 0);
            EGL14.eglMakeCurrent(d, es, es, x);
            LookGL lg = new LookGL(true); FloatBuffer q = quadBuf();
            int[] t = new int[3]; GLES20.glGenTextures(3, t, 0);
            GLES20.glBindTexture(GLES11Ext.GL_TEXTURE_EXTERNAL_OES, t[0]); NativeCam.texParams(GLES11Ext.GL_TEXTURE_EXTERNAL_OES);
            GLES20.glBindTexture(GLES20.GL_TEXTURE_2D, t[1]); NativeCam.texParams(GLES20.GL_TEXTURE_2D);
            GLES20.glBindTexture(GLES20.GL_TEXTURE_2D, t[2]); NativeCam.texParams(GLES20.GL_TEXTURE_2D);
            Bitmap mk = NativeCam.makeMark(); GLUtils.texImage2D(GLES20.GL_TEXTURE_2D, 0, mk, 0); mk.recycle();
            boolean lutOk = loadLut(host, lk.optString("lut", ""), t[1]);
            final Object lock = new Object(); final boolean[] avail = { false };
            xst = new SurfaceTexture(t[0]);
            xst.setOnFrameAvailableListener(s -> { synchronized (lock) { avail[0] = true; lock.notifyAll(); } }, new Handler(cbT.getLooper()));
            ds = new Surface(xst);
            dec = MediaCodec.createDecoderByType(vf.getString(MediaFormat.KEY_MIME));
            dec.configure(vf, ds, null, 0); dec.start();
            ex.selectTrack(vt);
            float[] sm = new float[16];
            MediaCodec.BufferInfo info = new MediaCodec.BufferInfo();
            boolean inDone = false, outDone = false; long lastPts = -1;
            while (!outDone) {
                if (!inDone) {
                    int ii = dec.dequeueInputBuffer(10_000);
                    if (ii >= 0) {
                        ByteBuffer b = dec.getInputBuffer(ii); int sz = b == null ? -1 : ex.readSampleData(b, 0);
                        if (sz < 0) { dec.queueInputBuffer(ii, 0, 0, 0, MediaCodec.BUFFER_FLAG_END_OF_STREAM); inDone = true; }
                        else { dec.queueInputBuffer(ii, 0, sz, ex.getSampleTime(), 0); ex.advance(); }
                    }
                }
                int oi = dec.dequeueOutputBuffer(info, 10_000);
                if (oi < 0) continue;
                boolean eos = (info.flags & MediaCodec.BUFFER_FLAG_END_OF_STREAM) != 0, draw = info.size > 0 && info.presentationTimeUs > lastPts;
                long pts = info.presentationTimeUs;
                dec.releaseOutputBuffer(oi, draw);
                if (draw) {
                    boolean got;
                    synchronized (lock) {
                        long end = SystemClock.uptimeMillis() + 2500;
                        while (!avail[0] && SystemClock.uptimeMillis() < end) lock.wait(50);
                        got = avail[0]; avail[0] = false;
                    }
                    if (got) {
                        xst.updateTexImage(); xst.getTransformMatrix(sm);
                        lg.draw(t[0], sm, W, H, 0, 0, W, H, true, lk, t[1], lutOk, t[2], q);
                        EGLExt.eglPresentationTimeANDROID(d, es, pts * 1000);
                        EGL14.eglSwapBuffers(d, es);
                        enc.drain(false); lastPts = pts;
                        progress(12 + (int) Math.min(87, pts * 87 / durUs));
                    }
                }
                if (eos) { enc.finish(); outDone = true; }
            }
        } finally {
            try { if (dec != null) { dec.stop(); dec.release(); } } catch (Throwable ignored) { }
            EGL14.eglMakeCurrent(d, EGL14.EGL_NO_SURFACE, EGL14.EGL_NO_SURFACE, EGL14.EGL_NO_CONTEXT);
            if (es != EGL14.EGL_NO_SURFACE) EGL14.eglDestroySurface(d, es);
            EGL14.eglDestroyContext(d, x);
            try { if (enc != null) enc.release(); } catch (Throwable ignored) { }
            try { if (ds != null) ds.release(); if (xst != null) xst.release(); } catch (Throwable ignored) { }
            cbT.quitSafely();
        }
    }
}
