package com.ahmad.ttcaptions;

import android.content.Context;
import android.graphics.SurfaceTexture;
import android.media.MediaCodec;
import android.media.MediaCodecInfo;
import android.media.MediaExtractor;
import android.media.MediaFormat;
import android.media.MediaMuxer;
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
import android.view.Surface;

import org.json.JSONObject;

import java.io.File;
import java.nio.ByteBuffer;
import java.nio.ByteOrder;
import java.nio.FloatBuffer;

/**
 * Burns captions into a video: decode -> SurfaceTexture -> GL (video + caption overlay) -> H.264 encoder -> MP4.
 * The audio track is copied as is. Rotation metadata is baked into the output frames.
 */
final class Exporter {
    interface Progress { void at(int pct); }

    private final Context ctx;
    private final File in, out;
    private final JSONObject spec;

    Exporter(Context c, File in, File out, JSONObject spec) { ctx = c; this.in = in; this.out = out; this.spec = spec; }

    private static final String VS = "attribute vec2 p;varying vec2 uv;void main(){uv=p*.5+.5;gl_Position=vec4(p,0.,1.);}";
    private static final String FS_VID = "#extension GL_OES_EGL_image_external : require\n"
        + "precision mediump float;varying vec2 uv;uniform samplerExternalOES T;uniform mat4 uST;uniform int uRot;\n"
        + "void main(){vec2 s=uv; if(uRot==90) s=vec2(1.-uv.y,uv.x); else if(uRot==180) s=vec2(1.-uv.x,1.-uv.y); else if(uRot==270) s=vec2(uv.y,1.-uv.x);\n"
        + " gl_FragColor=texture2D(T,(uST*vec4(s,0.,1.)).xy);}";
    private static final String FS_OVL = "precision mediump float;varying vec2 uv;uniform sampler2D O;void main(){gl_FragColor=texture2D(O,vec2(uv.x,1.-uv.y));}";

    private EGLDisplay dpy; private EGLContext egl; private EGLSurface surf;
    private int progVid, progOvl, oes, ovl;
    private SurfaceTexture st;
    private final Object frameLock = new Object();
    private boolean frameReady = false;

    void run(Progress pr) throws Exception {
        MediaExtractor vx = new MediaExtractor(); vx.setDataSource(in.getAbsolutePath());
        int vt = -1, at = -1;
        for (int i = 0; i < vx.getTrackCount(); i++) {
            String m = vx.getTrackFormat(i).getString(MediaFormat.KEY_MIME);
            if (m == null) continue;
            if (m.startsWith("video/") && vt < 0) vt = i;
            if (m.startsWith("audio/") && at < 0) at = i;
        }
        if (vt < 0) throw new Exception("no video track");
        vx.selectTrack(vt);
        MediaFormat vf = vx.getTrackFormat(vt);
        int sw = vf.getInteger(MediaFormat.KEY_WIDTH), sh = vf.getInteger(MediaFormat.KEY_HEIGHT);
        int rot = vf.containsKey("rotation-degrees") ? vf.getInteger("rotation-degrees") : 0;
        if (rot == 0) {
            try {
                android.media.MediaMetadataRetriever mr = new android.media.MediaMetadataRetriever(); mr.setDataSource(in.getAbsolutePath());
                rot = MainActivity.parse(mr.extractMetadata(android.media.MediaMetadataRetriever.METADATA_KEY_VIDEO_ROTATION)); mr.release();
            } catch (Exception ignored) { }
        }
        int dw = (rot == 90 || rot == 270) ? sh : sw, dh = (rot == 90 || rot == 270) ? sw : sh;
        float sc = Math.min(1f, 1920f / Math.max(dw, dh));
        int W = ((int) (dw * sc)) & ~1, H = ((int) (dh * sc)) & ~1;
        long durUs = vf.containsKey(MediaFormat.KEY_DURATION) ? vf.getLong(MediaFormat.KEY_DURATION) : 1;
        int fps = vf.containsKey(MediaFormat.KEY_FRAME_RATE) ? vf.getInteger(MediaFormat.KEY_FRAME_RATE) : 30;

        CaptionRenderer cr = new CaptionRenderer(ctx, spec, W, H);

        // encoder
        MediaFormat ef = MediaFormat.createVideoFormat(MediaFormat.MIMETYPE_VIDEO_AVC, W, H);
        ef.setInteger(MediaFormat.KEY_COLOR_FORMAT, MediaCodecInfo.CodecCapabilities.COLOR_FormatSurface);
        ef.setInteger(MediaFormat.KEY_BIT_RATE, Math.max(4_000_000, W * H * 6));
        ef.setInteger(MediaFormat.KEY_FRAME_RATE, Math.max(24, Math.min(60, fps)));
        ef.setInteger(MediaFormat.KEY_I_FRAME_INTERVAL, 1);
        MediaCodec enc = MediaCodec.createEncoderByType(MediaFormat.MIMETYPE_VIDEO_AVC);
        enc.configure(ef, null, null, MediaCodec.CONFIGURE_FLAG_ENCODE);
        Surface encIn = enc.createInputSurface();
        enc.start();

        HandlerThread ht = new HandlerThread("tt-frames"); ht.start();
        setupGl(encIn);
        st = new SurfaceTexture(oes);
        st.setOnFrameAvailableListener(s -> { synchronized (frameLock) { frameReady = true; frameLock.notifyAll(); } }, new Handler(ht.getLooper()));
        Surface decOut = new Surface(st);

        MediaCodec dec = MediaCodec.createDecoderByType(vf.getString(MediaFormat.KEY_MIME));
        dec.configure(vf, decOut, null, 0);
        dec.start();

        MediaMuxer mux = new MediaMuxer(out.getAbsolutePath(), MediaMuxer.OutputFormat.MUXER_OUTPUT_MPEG_4);
        MediaExtractor ax = null; int muxA = -1, muxV = -1;
        if (at >= 0) { ax = new MediaExtractor(); ax.setDataSource(in.getAbsolutePath()); ax.selectTrack(at); muxA = mux.addTrack(ax.getTrackFormat(at)); }
        boolean muxStarted = false;

        MediaCodec.BufferInfo di = new MediaCodec.BufferInfo(), ei = new MediaCodec.BufferInfo();
        boolean inDone = false, decDone = false, encDone = false;
        float[] stm = new float[16];
        int lastPct = -1;
        try {
            while (!encDone) {
                if (!inDone) {
                    int ii = dec.dequeueInputBuffer(10_000);
                    if (ii >= 0) {
                        ByteBuffer b = dec.getInputBuffer(ii);
                        int n = vx.readSampleData(b, 0);
                        if (n < 0) { dec.queueInputBuffer(ii, 0, 0, 0, MediaCodec.BUFFER_FLAG_END_OF_STREAM); inDone = true; }
                        else { dec.queueInputBuffer(ii, 0, n, vx.getSampleTime(), 0); vx.advance(); }
                    }
                }
                // drain encoder
                while (true) {
                    int oi = enc.dequeueOutputBuffer(ei, 0);
                    if (oi == MediaCodec.INFO_TRY_AGAIN_LATER) break;
                    if (oi == MediaCodec.INFO_OUTPUT_FORMAT_CHANGED) { muxV = mux.addTrack(enc.getOutputFormat()); mux.start(); muxStarted = true; continue; }
                    if (oi < 0) continue;
                    ByteBuffer ob = enc.getOutputBuffer(oi);
                    if ((ei.flags & MediaCodec.BUFFER_FLAG_CODEC_CONFIG) != 0) ei.size = 0;
                    if (ei.size > 0 && muxStarted && ob != null) mux.writeSampleData(muxV, ob, ei);
                    enc.releaseOutputBuffer(oi, false);
                    if ((ei.flags & MediaCodec.BUFFER_FLAG_END_OF_STREAM) != 0) { encDone = true; break; }
                }
                if (!decDone) {
                    int oi = dec.dequeueOutputBuffer(di, 10_000);
                    if (oi >= 0) {
                        boolean render = di.size != 0;
                        dec.releaseOutputBuffer(oi, render);
                        if (render) {
                            awaitFrame();
                            st.updateTexImage(); st.getTransformMatrix(stm);
                            double t = di.presentationTimeUs / 1e6;
                            boolean changed = cr.update(t);
                            draw(W, H, stm, rot, cr, changed);
                            EGLExt.eglPresentationTimeANDROID(dpy, surf, di.presentationTimeUs * 1000L);
                            EGL14.eglSwapBuffers(dpy, surf);
                            int pct = (int) Math.min(95, di.presentationTimeUs * 95 / Math.max(1, durUs));
                            if (pct != lastPct) { lastPct = pct; pr.at(pct); }
                        }
                        if ((di.flags & MediaCodec.BUFFER_FLAG_END_OF_STREAM) != 0) { enc.signalEndOfInputStream(); decDone = true; }
                    }
                }
            }
            // copy audio after video (MP4 muxer handles non-interleaved writes)
            if (ax != null && muxStarted) {
                ByteBuffer ab = ByteBuffer.allocate(1 << 20); MediaCodec.BufferInfo ai = new MediaCodec.BufferInfo();
                while (true) {
                    int n = ax.readSampleData(ab, 0); if (n < 0) break;
                    ai.set(0, n, ax.getSampleTime(), (ax.getSampleFlags() & MediaExtractor.SAMPLE_FLAG_SYNC) != 0 ? MediaCodec.BUFFER_FLAG_KEY_FRAME : 0);
                    mux.writeSampleData(muxA, ab, ai); ax.advance();
                }
            }
            pr.at(100);
        } finally {
            try { dec.stop(); } catch (Exception ignored) { } dec.release();
            try { enc.stop(); } catch (Exception ignored) { } enc.release();
            try { if (muxStarted) mux.stop(); } catch (Exception ignored) { } mux.release();
            vx.release(); if (ax != null) ax.release();
            decOut.release(); st.release(); encIn.release(); cr.bmp.recycle();
            releaseGl(); ht.quitSafely();
        }
    }

    private void awaitFrame() throws Exception {
        synchronized (frameLock) {
            long end = System.currentTimeMillis() + 3000;
            while (!frameReady) {
                long left = end - System.currentTimeMillis();
                if (left <= 0) throw new Exception("frame timeout");
                frameLock.wait(left);
            }
            frameReady = false;
        }
    }

    private FloatBuffer quad;

    private void setupGl(Surface target) {
        dpy = EGL14.eglGetDisplay(EGL14.EGL_DEFAULT_DISPLAY);
        int[] v = new int[2]; EGL14.eglInitialize(dpy, v, 0, v, 1);
        int[] attr = { EGL14.EGL_RED_SIZE, 8, EGL14.EGL_GREEN_SIZE, 8, EGL14.EGL_BLUE_SIZE, 8, EGL14.EGL_ALPHA_SIZE, 8,
            EGL14.EGL_RENDERABLE_TYPE, EGL14.EGL_OPENGL_ES2_BIT, 0x3142, 1, EGL14.EGL_NONE };
        EGLConfig[] cfg = new EGLConfig[1]; int[] n = new int[1];
        EGL14.eglChooseConfig(dpy, attr, 0, cfg, 0, 1, n, 0);
        egl = EGL14.eglCreateContext(dpy, cfg[0], EGL14.EGL_NO_CONTEXT, new int[]{EGL14.EGL_CONTEXT_CLIENT_VERSION, 2, EGL14.EGL_NONE}, 0);
        surf = EGL14.eglCreateWindowSurface(dpy, cfg[0], target, new int[]{EGL14.EGL_NONE}, 0);
        EGL14.eglMakeCurrent(dpy, surf, surf, egl);
        progVid = program(VS, FS_VID); progOvl = program(VS, FS_OVL);
        int[] t = new int[2]; GLES20.glGenTextures(2, t, 0); oes = t[0]; ovl = t[1];
        GLES20.glBindTexture(GLES11Ext.GL_TEXTURE_EXTERNAL_OES, oes); params(GLES11Ext.GL_TEXTURE_EXTERNAL_OES);
        GLES20.glBindTexture(GLES20.GL_TEXTURE_2D, ovl); params(GLES20.GL_TEXTURE_2D);
        quad = ByteBuffer.allocateDirect(32).order(ByteOrder.nativeOrder()).asFloatBuffer();
        quad.put(new float[]{-1, -1, 1, -1, -1, 1, 1, 1}).position(0);
    }

    private static void params(int target) {
        GLES20.glTexParameteri(target, GLES20.GL_TEXTURE_MIN_FILTER, GLES20.GL_LINEAR);
        GLES20.glTexParameteri(target, GLES20.GL_TEXTURE_MAG_FILTER, GLES20.GL_LINEAR);
        GLES20.glTexParameteri(target, GLES20.GL_TEXTURE_WRAP_S, GLES20.GL_CLAMP_TO_EDGE);
        GLES20.glTexParameteri(target, GLES20.GL_TEXTURE_WRAP_T, GLES20.GL_CLAMP_TO_EDGE);
    }

    private static int program(String vs, String fs) {
        int p = GLES20.glCreateProgram();
        GLES20.glAttachShader(p, shader(GLES20.GL_VERTEX_SHADER, vs)); GLES20.glAttachShader(p, shader(GLES20.GL_FRAGMENT_SHADER, fs));
        GLES20.glLinkProgram(p); return p;
    }

    private static int shader(int type, String src) {
        int s = GLES20.glCreateShader(type); GLES20.glShaderSource(s, src); GLES20.glCompileShader(s);
        int[] ok = new int[1]; GLES20.glGetShaderiv(s, GLES20.GL_COMPILE_STATUS, ok, 0);
        if (ok[0] == 0) throw new RuntimeException("shader: " + GLES20.glGetShaderInfoLog(s));
        return s;
    }

    private void bindQuad(int prog) {
        int loc = GLES20.glGetAttribLocation(prog, "p");
        GLES20.glEnableVertexAttribArray(loc); GLES20.glVertexAttribPointer(loc, 2, GLES20.GL_FLOAT, false, 0, quad);
    }

    private void draw(int W, int H, float[] stm, int rot, CaptionRenderer cr, boolean changed) {
        GLES20.glViewport(0, 0, W, H);
        GLES20.glDisable(GLES20.GL_BLEND);
        GLES20.glUseProgram(progVid); bindQuad(progVid);
        GLES20.glActiveTexture(GLES20.GL_TEXTURE0); GLES20.glBindTexture(GLES11Ext.GL_TEXTURE_EXTERNAL_OES, oes);
        GLES20.glUniform1i(GLES20.glGetUniformLocation(progVid, "T"), 0);
        GLES20.glUniformMatrix4fv(GLES20.glGetUniformLocation(progVid, "uST"), 1, false, stm, 0);
        GLES20.glUniform1i(GLES20.glGetUniformLocation(progVid, "uRot"), rot);
        GLES20.glDrawArrays(GLES20.GL_TRIANGLE_STRIP, 0, 4);

        GLES20.glUseProgram(progOvl); bindQuad(progOvl);
        GLES20.glActiveTexture(GLES20.GL_TEXTURE1); GLES20.glBindTexture(GLES20.GL_TEXTURE_2D, ovl);
        if (changed) GLUtils.texImage2D(GLES20.GL_TEXTURE_2D, 0, cr.bmp, 0);
        GLES20.glUniform1i(GLES20.glGetUniformLocation(progOvl, "O"), 1);
        GLES20.glEnable(GLES20.GL_BLEND); GLES20.glBlendFunc(GLES20.GL_ONE, GLES20.GL_ONE_MINUS_SRC_ALPHA);
        GLES20.glDrawArrays(GLES20.GL_TRIANGLE_STRIP, 0, 4);
        GLES20.glDisable(GLES20.GL_BLEND);
    }

    private void releaseGl() {
        if (dpy == null) return;
        EGL14.eglMakeCurrent(dpy, EGL14.EGL_NO_SURFACE, EGL14.EGL_NO_SURFACE, EGL14.EGL_NO_CONTEXT);
        EGL14.eglDestroySurface(dpy, surf); EGL14.eglDestroyContext(dpy, egl); EGL14.eglTerminate(dpy);
    }
}
