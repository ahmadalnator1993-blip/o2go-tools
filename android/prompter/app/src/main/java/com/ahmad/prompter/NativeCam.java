package com.ahmad.prompter;

import android.Manifest;
import android.annotation.SuppressLint;
import android.app.Activity;
import android.content.Context;
import android.content.pm.PackageManager;
import android.graphics.Bitmap;
import android.graphics.BitmapFactory;
import android.graphics.Canvas;
import android.graphics.Paint;
import android.graphics.RectF;
import android.graphics.SurfaceTexture;
import android.graphics.Typeface;
import android.hardware.camera2.CameraCaptureSession;
import android.hardware.camera2.CameraCharacteristics;
import android.hardware.camera2.CameraDevice;
import android.hardware.camera2.CameraManager;
import android.hardware.camera2.CaptureRequest;
import android.hardware.camera2.params.StreamConfigurationMap;
import android.media.AudioFormat;
import android.media.AudioRecord;
import android.media.MediaCodec;
import android.media.MediaCodecInfo;
import android.media.MediaExtractor;
import android.media.MediaFormat;
import android.media.MediaMuxer;
import android.media.MediaRecorder;
import android.media.audiofx.NoiseSuppressor;
import android.opengl.EGL14;
import android.opengl.EGLConfig;
import android.opengl.EGLContext;
import android.opengl.EGLDisplay;
import android.opengl.EGLExt;
import android.opengl.EGLSurface;
import android.opengl.GLES11Ext;
import android.opengl.GLES20;
import android.opengl.GLES30;
import android.opengl.GLUtils;
import android.os.Handler;
import android.os.HandlerThread;
import android.util.Range;
import android.util.Size;
import android.view.Surface;
import android.view.SurfaceHolder;
import android.view.SurfaceView;

import org.json.JSONObject;

import com.google.mlkit.vision.common.InputImage;
import android.graphics.PointF;
import com.google.mlkit.vision.face.Face;
import com.google.mlkit.vision.face.FaceContour;
import com.google.mlkit.vision.face.FaceDetection;
import com.google.mlkit.vision.face.FaceDetector;
import com.google.mlkit.vision.face.FaceDetectorOptions;

import java.io.BufferedOutputStream;
import java.io.File;
import java.io.FileInputStream;
import java.io.FileOutputStream;
import java.io.InputStream;
import java.nio.ByteBuffer;
import java.nio.ByteOrder;
import java.nio.FloatBuffer;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.List;

/**
 * Native camera engine: Camera2 -> OES texture -> GL filter shader -> preview SurfaceView + MediaCodec encoder,
 * mic -> Java DSP (voice effects) -> AAC, muxed to MP4. The WebView UI sits on top (transparent).
 */
final class NativeCam {
    interface Host { void js(String code); Activity act(); }

    private final Host host;
    private final Context ctx;
    final File recDir;
    private final SurfaceView view;
    private HandlerThread glThread, camThread;
    private Handler gl, cam;

    // camera
    private CameraDevice device;
    private CameraCaptureSession session;
    private Size camSize;
    private int camFps = 30, sensorRot = 0;
    private boolean front = true;

    // settings from JS
    private volatile int outW = 1080, outH = 1920, wantFps = 30;
    private volatile boolean noise = false;
    private volatile JSONObject P = new JSONObject();

    NativeCam(Host h, SurfaceView v) {
        host = h; ctx = h.act(); view = v;
        recDir = new File(ctx.getFilesDir(), "rec"); recDir.mkdirs();
    }

    /* ------------------------------------------------------------ capabilities */
    private String frontId(CameraManager cm) throws Exception {
        for (String id : cm.getCameraIdList()) {
            Integer f = cm.getCameraCharacteristics(id).get(CameraCharacteristics.LENS_FACING);
            if (f != null && f == CameraCharacteristics.LENS_FACING_FRONT) return id;
        }
        return cm.getCameraIdList()[0];
    }

    private static int maxFps(StreamConfigurationMap map, Size s) {
        long d = map.getOutputMinFrameDuration(SurfaceTexture.class, s);
        return d <= 0 ? 30 : (int) Math.round(1e9 / d);
    }

    private static boolean rangeHas(Range<Integer>[] rs, int fps) {
        if (rs == null) return fps <= 30;
        for (Range<Integer> r : rs) if (r.getUpper() >= fps) return true;
        return false;
    }

    String caps() {
        JSONObject o = new JSONObject();
        try {
            CameraManager cm = (CameraManager) ctx.getSystemService(Context.CAMERA_SERVICE);
            CameraCharacteristics ch = cm.getCameraCharacteristics(frontId(cm));
            StreamConfigurationMap map = ch.get(CameraCharacteristics.SCALER_STREAM_CONFIGURATION_MAP);
            Range<Integer>[] rs = ch.get(CameraCharacteristics.CONTROL_AE_AVAILABLE_TARGET_FPS_RANGES);
            int best1080 = 0, best4k = 0; boolean uhd = false;
            for (Size s : map.getOutputSizes(SurfaceTexture.class)) {
                int lo = Math.min(s.getWidth(), s.getHeight()), hi = Math.max(s.getWidth(), s.getHeight());
                if (hi * 9 != lo * 16) continue;
                int f = Math.min(maxFps(map, s), rangeHas(rs, 60) ? 60 : 30);
                if (lo >= 1080) best1080 = Math.max(best1080, f);
                if (lo >= 2160) { uhd = true; best4k = Math.max(best4k, f); }
            }
            o.put("ok", true); o.put("fps1080", best1080); o.put("uhd", uhd); o.put("fps4k", best4k);
        } catch (Exception e) { try { o.put("ok", false); o.put("err", e.toString()); } catch (Exception ignored) { } }
        return o.toString();
    }

    /* ------------------------------------------------------------ open / close */
    @SuppressLint("MissingPermission")
    void open(JSONObject opt) {
        outW = opt.optInt("w", 1080); outH = opt.optInt("h", 1920);
        wantFps = opt.optInt("fps", 30); noise = opt.optBoolean("noise", false);
        if (ctx.checkSelfPermission(Manifest.permission.CAMERA) != PackageManager.PERMISSION_GRANTED
            || ctx.checkSelfPermission(Manifest.permission.RECORD_AUDIO) != PackageManager.PERMISSION_GRANTED) {
            host.js("window.onCam && onCam({ok:false,err:'perm'})"); return;
        }
        for (File f : recDir.listFiles() == null ? new File[0] : recDir.listFiles()) f.delete();
        glThread = new HandlerThread("tt-gl"); glThread.start(); gl = new Handler(glThread.getLooper());
        camThread = new HandlerThread("tt-cam"); camThread.start(); cam = new Handler(camThread.getLooper());
        audio = new AudioEngine(); audio.start();
        gl.post(() -> {
            try {
                setupEgl();
                CameraManager cm = (CameraManager) ctx.getSystemService(Context.CAMERA_SERVICE);
                String id = frontId(cm);
                CameraCharacteristics ch = cm.getCameraCharacteristics(id);
                Integer so = ch.get(CameraCharacteristics.SENSOR_ORIENTATION); sensorRot = so == null ? 270 : so;
                Integer lf = ch.get(CameraCharacteristics.LENS_FACING); front = lf == null || lf == CameraCharacteristics.LENS_FACING_FRONT;
                StreamConfigurationMap map = ch.get(CameraCharacteristics.SCALER_STREAM_CONFIGURATION_MAP);
                Range<Integer>[] rs = ch.get(CameraCharacteristics.CONTROL_AE_AVAILABLE_TARGET_FPS_RANGES);
                int fps = wantFps >= 60 && Math.max(outW, outH) <= 1920 && rangeHas(rs, 60) ? 60 : 30;   // 4K is always 30 fps, like iOS
                camSize = pickSize(map, Math.max(outW, outH), fps);
                if (camSize == null) { fps = 30; camSize = pickSize(map, Math.max(outW, outH), 30); }
                if (camSize == null) camSize = map.getOutputSizes(SurfaceTexture.class)[0];
                camFps = Math.min(fps, maxFps(map, camSize));
                Range<Integer> range = pickRange(rs, camFps);
                camFps = range.getUpper();
                surfTex.setDefaultBufferSize(camSize.getWidth(), camSize.getHeight());
                final Range<Integer> rg = range;
                cm.openCamera(id, new CameraDevice.StateCallback() {
                    @Override public void onOpened(CameraDevice d) { device = d; startSession(rg); }
                    @Override public void onDisconnected(CameraDevice d) { d.close(); device = null; }
                    @Override public void onError(CameraDevice d, int e) {
                        d.close(); device = null; host.js("window.onCam && onCam({ok:false,err:'camera " + e + "'})");
                    }
                }, cam);
            } catch (Throwable e) {
                host.js("window.onCam && onCam({ok:false,err:" + JSONObject.quote(e.toString()) + "})");
            }
        });
    }

    private Size pickSize(StreamConfigurationMap map, int longSide, int fps) {
        Size best = null;
        for (Size s : map.getOutputSizes(SurfaceTexture.class)) {
            int lo = Math.min(s.getWidth(), s.getHeight()), hi = Math.max(s.getWidth(), s.getHeight());
            if (hi * 9 != lo * 16 || maxFps(map, s) < fps - 1) continue;
            if (hi >= longSide) { if (best == null || hi < Math.max(best.getWidth(), best.getHeight())) best = s; }
        }
        if (best != null) return best;
        for (Size s : map.getOutputSizes(SurfaceTexture.class)) {
            int lo = Math.min(s.getWidth(), s.getHeight()), hi = Math.max(s.getWidth(), s.getHeight());
            if (hi * 9 != lo * 16 || maxFps(map, s) < fps - 1) continue;
            if (best == null || hi > Math.max(best.getWidth(), best.getHeight())) best = s;
        }
        return best;
    }

    private static Range<Integer> pickRange(Range<Integer>[] rs, int fps) {
        Range<Integer> best = new Range<>(fps, fps);
        if (rs == null) return best;
        Range<Integer> fixed = null, any = null;
        for (Range<Integer> r : rs) {
            if (r.getUpper() == fps && r.getLower() == fps) fixed = r;
            if (r.getUpper() == fps && (any == null || r.getLower() > any.getLower())) any = r;
        }
        if (fixed != null) return fixed;
        if (any != null) return any;
        Range<Integer> top = rs[0];
        for (Range<Integer> r : rs) if (r.getUpper() <= fps && r.getUpper() >= top.getUpper()) top = r;
        return top;
    }

    private void startSession(Range<Integer> range) {
        try {
            Surface s = new Surface(surfTex);
            camSurface = s;
            final CaptureRequest.Builder b = device.createCaptureRequest(CameraDevice.TEMPLATE_RECORD);
            b.addTarget(s);
            b.set(CaptureRequest.CONTROL_AE_TARGET_FPS_RANGE, range);
            b.set(CaptureRequest.CONTROL_MODE, CaptureRequest.CONTROL_MODE_AUTO);
            b.set(CaptureRequest.CONTROL_AF_MODE, CaptureRequest.CONTROL_AF_MODE_CONTINUOUS_VIDEO);
            device.createCaptureSession(Arrays.asList(s), new CameraCaptureSession.StateCallback() {
                @Override public void onConfigured(CameraCaptureSession cs) {
                    session = cs;
                    try { cs.setRepeatingRequest(b.build(), null, cam); } catch (Exception e) { }
                    try {
                        JSONObject o = new JSONObject();
                        o.put("ok", true); o.put("camW", camSize.getWidth()); o.put("camH", camSize.getHeight());
                        o.put("camFps", camFps); o.put("w", outW); o.put("h", outH);
                        host.js("window.onCam && onCam(" + o + ")");
                    } catch (Exception ignored) { }
                }
                @Override public void onConfigureFailed(CameraCaptureSession cs) {
                    host.js("window.onCam && onCam({ok:false,err:'session'})");
                }
            }, cam);
        } catch (Exception e) {
            host.js("window.onCam && onCam({ok:false,err:" + JSONObject.quote(e.toString()) + "})");
        }
    }

    void close() {
        try { if (recording) stopRecord(false); } catch (Exception ignored) { }
        try { if (session != null) session.close(); } catch (Exception ignored) { }
        try { if (device != null) device.close(); } catch (Exception ignored) { }
        session = null; device = null;
        if (audio != null) { audio.quit(); audio = null; }
        if (gl != null) {
            final HandlerThread t = glThread;
            final java.util.concurrent.CountDownLatch done = new java.util.concurrent.CountDownLatch(1);
            gl.post(() -> { try { releaseEgl(); } finally { done.countDown(); t.quitSafely(); } });
            try { done.await(900, java.util.concurrent.TimeUnit.MILLISECONDS); } catch (InterruptedException ignored) { }
        }
        if (camThread != null) camThread.quitSafely();
        gl = null; cam = null; glThread = null; camThread = null;
    }

    void params(String json) { try { P = new JSONObject(json); lutWanted = P.optString("lut", ""); } catch (Exception ignored) { } }

    /* ------------------------------------------------------------ GL */
    private EGLDisplay dpy = EGL14.EGL_NO_DISPLAY;
    private EGLContext eglCtx = EGL14.EGL_NO_CONTEXT;
    private EGLConfig eglCfg;
    private EGLSurface previewSurf = EGL14.EGL_NO_SURFACE, encSurf = EGL14.EGL_NO_SURFACE, pbuf = EGL14.EGL_NO_SURFACE;
    private SurfaceTexture surfTex;
    private Surface camSurface;
    private int oesTex, lutTex, markTex, mkTex, prog;
    private String lutLoaded = "", lutWanted = "";
    private boolean lutOk = false;
    private final float[] stm = new float[16];
    private FloatBuffer quad;
    private int frames = 0; private long fpsT0 = 0;
    private volatile int prevW = 0, prevH = 0;
    private volatile Surface previewTarget;

    static final String VS = "attribute vec2 p;varying vec2 uv;void main(){uv=vec2(p.x*.5+.5,.5-p.y*.5);gl_Position=vec4(p,0.,1.);}";
    static final String FS = "#extension GL_OES_EGL_image_external : require\n"
        + "precision highp float;varying vec2 uv;uniform samplerExternalOES T;uniform mat4 uST;\n"
        + "uniform vec2 uOut,uVid,uTx;uniform float uScale,uRot,uMir,uBri,uCon,uSat,uWarm,uVig,uGrain,uTime,uSm,uGlow,uInt;\n"
        + "uniform sampler2D uLut,uMark;uniform float uLutOn,uSharp,uMarkOn;uniform vec4 uMarkR;\n"
        + "uniform float uFace,uJawK,uTeeth,uFound,uUnder,uDbg,uMkOn,uPre,uBase,uTone,uEyeB;uniform sampler2D uB;uniform sampler2D uMk;uniform vec4 uMkMap,uLipC,uBlC,uShC,uMk2;uniform vec2 uFC,uDown;uniform vec3 uJaw;uniform vec4 uEyeL,uEyeR,uMouth,uFaceE;\n"
        + "vec2 eye(vec2 P,vec4 e){vec2 d=P-e.xy;float r=length(d);if(r<e.z){float f=1.-r/e.z;P=e.xy+d*(1.-e.w*f*f*(3.-2.*f));}return P;}\n"
        + "float ell(vec2 P,vec2 c,vec2 rr,vec2 dn){vec2 d=P-c;vec2 rt=vec2(-dn.y,dn.x);vec2 q=vec2(dot(d,rt)/rr.x,dot(d,dn)/rr.y);return 1.-smoothstep(.75,1.,length(q));}\n"
        + "float L(vec3 c){return dot(c,vec3(.299,.587,.114));}\n"
        + "float soft(vec2 P,vec2 c,vec2 rr,vec2 dn){vec2 d=P-c;vec2 rt=vec2(-dn.y,dn.x);vec2 q=vec2(dot(d,rt)/rr.x,dot(d,dn)/rr.y);float l=length(q);return 1.-smoothstep(.15,1.,l);}\n"
        + "vec2 o2t(vec2 o){vec2 q=(o-uOut*.5)/uScale;q.x*=uMir;float cs=cos(-uRot),sn=sin(-uRot);q=vec2(cs*q.x-sn*q.y,sn*q.x+cs*q.y);return clamp((q+uVid*.5)/uVid,0.,1.);}\n"
        + "vec3 S(vec2 t){return texture2D(T,(uST*vec4(t.x,1.-t.y,0.,1.)).xy).rgb;}\n"
        + "vec3 sl(vec3 a,vec3 b){return mix(2.*a*b+a*a*(1.-2.*b),2.*a*(1.-b)+sqrt(a)*(2.*b-1.),step(.5,b));}\n"
        + "float h(vec2 p){return fract(sin(dot(p,vec2(12.9898,78.233)))*43758.5453);}\n"
        + "vec3 lut(vec3 c){c=clamp(c,0.,1.);float b=c.b*63.;float b0=floor(b),b1=min(b0+1.,63.);vec2 rg=(c.rg*63.+.5)/512.;\n"
        + " vec2 t0=vec2(mod(b0,8.),floor(b0/8.))*.125,t1=vec2(mod(b1,8.),floor(b1/8.))*.125;\n"
        + " return mix(texture2D(uLut,t0+rg).rgb,texture2D(uLut,t1+rg).rgb,b-b0);}\n"
        + "vec3 B(vec2 o){vec2 q=o/uOut;return texture2D(uB,vec2(q.x,1.-q.y)).rgb;}\n"
        + "void main(){\n"
        + " vec2 O=uv*uOut;\n"
        + " if(uFace>0.){vec2 rt=vec2(-uDown.y,uDown.x);vec2 d=O-uFC;float vd=dot(d,uDown),vr=dot(d,rt);\n"
        + "  float wy=exp(-pow(vd-uJaw.x,2.)/(2.*uJaw.z*uJaw.z));float wx=1.-smoothstep(uJaw.y*.85,uJaw.y*1.7,abs(vr));\n"
        + "  vr=vr/(1.+uJawK*wy*wx*uFace);O=uFC+rt*vr+uDown*vd;O=eye(O,vec4(uEyeL.xyz,uEyeL.w*uFace));O=eye(O,vec4(uEyeR.xyz,uEyeR.w*uFace));}\n"
        + " vec2 q=(O/uOut-.5)*uOut/uScale; q.x*=uMir; float cs=cos(-uRot),sn=sin(-uRot); q=vec2(cs*q.x-sn*q.y,sn*q.x+cs*q.y);\n"
        + " vec2 P=q+uVid*.5; vec2 t=P/uVid; if(t.x<0.||t.y<0.||t.x>1.||t.y>1.){gl_FragColor=vec4(0,0,0,1);return;}\n"
        + " if(uPre>0.){vec2 e=uTx*uPre;gl_FragColor=vec4((S(t+e)+S(t-e)+S(t+vec2(e.x,-e.y))+S(t+vec2(-e.x,e.y)))*.25,1.);return;}\n"
        + " vec3 c=S(t),sh=vec3(0.);float bm=0.;\n"
        + " if(uSharp>0.){vec3 nb=S(t+vec2(uTx.x,0.))+S(t-vec2(uTx.x,0.))+S(t+vec2(0.,uTx.y))+S(t-vec2(0.,uTx.y));sh=(c-nb*.25)*uSharp*1.6;}\n"
        // beauty: b = the skin without its texture (edge-preserving blur made in small passes, sized to the face); the skin keeps only
        // a little of the texture on top of it, its colour is evened toward the cheek colour, then it is lit. Eyes, lips, brows, beard stay.
        + " if(uBase>0.){vec3 b=B(uv*uOut);vec3 d=c-b;float Yb=L(b);\n"
        + "  if(uFace>0.){vec2 rt=vec2(-uDown.y,uDown.x);float z=.5*(uEyeL.z+uEyeR.z);\n"
        + "   vec3 r=.5*(B(uEyeL.xy+uDown*z*1.35)+B(uEyeR.xy+uDown*z*1.35));float Yr=max(L(r),.05);\n"
        + "   float sk=1.-smoothstep(.15,.36,length((b.rb-Yb)/max(Yb,.05)-(r.rb-Yr)/Yr));sk*=smoothstep(.25,.52,Yb/Yr);\n"
        + "   vec2 o=O-uFaceE.xy;float ly=dot(o,uDown)/uFaceE.w;float l=length(vec2(dot(o,rt)/uFaceE.z,ly*(ly>0.?.72:1.)));\n"
        + "   float ey=max(ell(O,uEyeL.xy,vec2(z*.64,z*.36),uDown),ell(O,uEyeR.xy,vec2(z*.64,z*.36),uDown));\n"
        + "   float lp=ell(O,uMouth.xy,vec2(uMouth.z*1.3,uMouth.z*.7),uDown);\n"
        + "   bm=sk*(1.-smoothstep(1.08,1.5,l))*(1.-ey)*(1.-.7*lp)*uFace;\n"
        + "   float a=bm*(1.-smoothstep(.10,.24,abs(L(d))/(Yr*.8+.1)));\n"
        + "   c=mix(c,b+d*(1.-.8*uFound),a);c=mix(c,r*(L(c)/Yr),a*.3*uFound);\n"
        + "   vec2 em=.5*(uEyeL.xy+uEyeR.xy);\n"
        + "   float li=soft(O,uEyeL.xy+uDown*z*.95,vec2(z*.95,z*.7),uDown)+soft(O,uEyeR.xy+uDown*z*.95,vec2(z*.95,z*.7),uDown)\n"
        + "    +.8*soft(O,em-uDown*z*1.15,vec2(z*1.5,z*.8),uDown)+.7*soft(O,em+uDown*z*.6,vec2(z*.22,z*1.),uDown);\n"
        + "   float k=uTone*(bm*.8+.2*uFace*(1.-smoothstep(.8,1.05,l)));\n"
        + "   c=clamp(c,0.,1.);c+=c*(1.-c)*(.5*k+.32*uTone*bm*min(li,1.));c*=mix(vec3(1.),vec3(1.02,.995,1.012),k);\n"
        + "   c=mix(c,mix(vec3(L(c)),c,1.18),lp*uTone*uFace);\n"
        + "   ey*=uEyeB*uFace;c+=d*.7*ey;c+=c*(1.-c)*.4*ey*smoothstep(.25,.7,Yb/Yr);\n"
        + "  }else{float cr=(b.r-Yb)*.713;bm=uSm*smoothstep(.02,.06,cr)*(1.-smoothstep(.17,.24,cr));\n"
        + "   c=mix(c,b+d*.3,bm*(1.-smoothstep(.06,.16,abs(L(d)))));}}\n"
        + " c=clamp(c+sh*(1.-bm*.95),0.,1.);\n"
        + " if(uUnder>0.&&uFace>0.){vec2 rt=vec2(-uDown.y,uDown.x);\n"
        + "  for(int e=0;e<2;e++){vec4 E=e==0?uEyeL:uEyeR;float z=E.z;float m=soft(O,E.xy+uDown*z*.6,vec2(z*.74,z*.36),uDown)*uUnder*uFace;\n"
        + "   if(m>.004){vec2 ck=E.xy+uDown*z*1.35;vec3 rf=(S(o2t(ck))+S(o2t(ck+rt*z*.28))+S(o2t(ck-rt*z*.28))+S(o2t(ck+uDown*z*.2))+S(o2t(ck-uDown*z*.14)))*.2;\n"
        + "    float Y=L(c),Yr=L(rf);float lift=clamp((Yr-Y)/max(Y,.06),0.,.32)*smoothstep(.38,.6,Y/max(Yr,.04));vec3 k=c*(1.+lift);k=mix(k,rf*(L(k)/max(Yr,.05)),.3);c=mix(c,k,m);}}}\n"
        + " if(uTeeth>0.&&uFace>0.){float mm=ell(O,uMouth.xy,uMouth.zw,uDown);float Y=L(c);float st=max(c.r,max(c.g,c.b))-min(c.r,min(c.g,c.b));\n"
        + "  float tm=mm*smoothstep(.28,.5,Y)*(1.-smoothstep(.16,.36,st));c=mix(c,vec3(Y)*1.12+vec3(.02,.03,.05),uTeeth*tm*uFace);}\n"
        + " if(uMkOn>0.&&uFace>0.){vec2 mu=(O-uMkMap.xy)/uMkMap.zw;if(mu.x>0.&&mu.y>0.&&mu.x<1.&&mu.y<1.){float my=clamp(mu.y,.002,.998)/3.;\n"
        + "  vec3 a=texture2D(uMk,vec2(mu.x,my)).rgb,b=texture2D(uMk,vec2(mu.x,my+.33333)).rgb;float hl=texture2D(uMk,vec2(mu.x,my+.66667)).r;float Y=L(c);\n"
        + "  c=mix(c,c*mix(vec3(1.),uBlC.rgb*1.25,.85)+uBlC.rgb*.04,a.g*uBlC.a*.55*uFace);\n"
        + "  c*=1.-b.b*uMk2.z*.4*uFace;\n"
        + "  c=mix(c,uShC.rgb*(.35+.75*Y),a.b*uShC.a*.7*uFace);\n"
        + "  c=mix(c,c*.42,b.g*uMk2.y*.75*uFace);\n"
        + "  c=mix(c,vec3(.04,.03,.04),b.r*uMk2.x*.9*uFace);\n"
        + "  c+=hl*uMk2.w*.22*uFace*vec3(1.,.97,.92);\n"
        + "  c=mix(c,uLipC.rgb*(.42+.85*L(c)),a.r*uLipC.a*.85*uFace);}}\n"
        + " vec3 c0=clamp(c,0.,1.); c*=uBri; if(uLutOn>0.) c=lut(c);\n"
        + " c=(c-.5)*uCon+.5; c=mix(vec3(L(c)),c,uSat); c=clamp(c,0.,1.);\n"
        + " if(uWarm!=0.) c=mix(c,sl(c,uWarm>0.?vec3(1.,.59,.2):vec3(.16,.47,1.)),abs(uWarm)*1.8);\n"
        + " vec2 dd=uv-vec2(.5,.45); dd.x*=uOut.x/uOut.y; c*=1.-uVig*smoothstep(.25,.85,length(dd)*1.25);\n"
        + " if(uGrain>0.) c+=(h(uv*uOut+uTime)-.5)*uGrain*1.6;\n"
        + " c=mix(c0*uBri,c,uInt);\n"
        + " if(uMarkOn>0.){vec2 mq=(uv-uMarkR.xy)/uMarkR.zw; if(mq.x>=0.&&mq.y>=0.&&mq.x<=1.&&mq.y<=1.){vec4 mk=texture2D(uMark,mq); c=mix(c,mk.rgb,mk.a);}}\n"
        + " if(uDbg>0.&&uFace>0.){float e1=length(O-uEyeL.xy),e2=length(O-uEyeR.xy),mm=length(O-uMouth.xy),fc=length(O-uFC);float r=uEyeL.z*.18;\n"
        + "  if(e1<r||e2<r)c=vec3(0.,1.,0.);if(mm<r)c=vec3(1.,0.,0.);if(fc<r)c=vec3(0.,.4,1.);float fe=ell(O,uFaceE.xy,uFaceE.zw,uDown);if(fe>.02&&fe<.2)c=mix(c,vec3(1.,1.,0.),.7);}\n"
        + " gl_FragColor=vec4(clamp(c,0.,1.),1.);}";

    private void setupEgl() {
        dpy = EGL14.eglGetDisplay(EGL14.EGL_DEFAULT_DISPLAY);
        int[] v = new int[2]; EGL14.eglInitialize(dpy, v, 0, v, 1);
        int[] attr = { EGL14.EGL_RED_SIZE, 8, EGL14.EGL_GREEN_SIZE, 8, EGL14.EGL_BLUE_SIZE, 8, EGL14.EGL_ALPHA_SIZE, 8,
            EGL14.EGL_RENDERABLE_TYPE, EGL14.EGL_OPENGL_ES2_BIT, 0x3142 /*EGL_RECORDABLE_ANDROID*/, 1, EGL14.EGL_NONE };
        EGLConfig[] cfg = new EGLConfig[1]; int[] n = new int[1];
        es3 = false;
        try {
            int[] a3 = attr.clone(); a3[9] = EGL14.EGL_OPENGL_ES2_BIT | 0x40 /*EGL_OPENGL_ES3_BIT_KHR*/;
            if (EGL14.eglChooseConfig(dpy, a3, 0, cfg, 0, 1, n, 0) && n[0] > 0) {
                EGLContext c3 = EGL14.eglCreateContext(dpy, cfg[0], EGL14.EGL_NO_CONTEXT, new int[]{EGL14.EGL_CONTEXT_CLIENT_VERSION, 3, EGL14.EGL_NONE}, 0);
                if (c3 != null && c3 != EGL14.EGL_NO_CONTEXT) { eglCfg = cfg[0]; eglCtx = c3; es3 = true; }
            }
        } catch (Throwable ignored) { es3 = false; }
        if (!es3) {
            EGL14.eglChooseConfig(dpy, attr, 0, cfg, 0, 1, n, 0); eglCfg = cfg[0];
            eglCtx = EGL14.eglCreateContext(dpy, eglCfg, EGL14.EGL_NO_CONTEXT, new int[]{EGL14.EGL_CONTEXT_CLIENT_VERSION, 2, EGL14.EGL_NONE}, 0);
        }
        pbuf = EGL14.eglCreatePbufferSurface(dpy, eglCfg, new int[]{EGL14.EGL_WIDTH, 1, EGL14.EGL_HEIGHT, 1, EGL14.EGL_NONE}, 0);
        EGL14.eglMakeCurrent(dpy, pbuf, pbuf, eglCtx);

        prog = program(VS, FS); uc.clear();
        look2d = new LookGL(false); copyProg = program(VS, COPY_FS); blurProg = program(VS, BLUR_FS); bFbo[0] = bFbo[1] = 0; bW = bH = 0; fbo = 0; fboTex = 0; fboW = fboH = 0;
        pboPrimed = false;
        if (es3) {
            try {
                GLES30.glGenBuffers(2, pbo, 0);
                for (int i = 0; i < 2; i++) {
                    GLES30.glBindBuffer(GLES30.GL_PIXEL_PACK_BUFFER, pbo[i]);
                    GLES30.glBufferData(GLES30.GL_PIXEL_PACK_BUFFER, FW * FH * 4, null, GLES30.GL_STREAM_READ);
                }
                GLES30.glBindBuffer(GLES30.GL_PIXEL_PACK_BUFFER, 0);
            } catch (Throwable e) { es3 = false; }
        }
        quad = ByteBuffer.allocateDirect(32).order(ByteOrder.nativeOrder()).asFloatBuffer();
        quad.put(new float[]{-1, -1, 1, -1, -1, 1, 1, 1}).position(0);
        int[] t = new int[4]; GLES20.glGenTextures(4, t, 0); oesTex = t[0]; lutTex = t[1]; markTex = t[2]; mkTex = t[3]; mkReady = false;
        GLES20.glBindTexture(GLES20.GL_TEXTURE_2D, mkTex); texParams(GLES20.GL_TEXTURE_2D);
        GLES20.glBindTexture(GLES11Ext.GL_TEXTURE_EXTERNAL_OES, oesTex);
        texParams(GLES11Ext.GL_TEXTURE_EXTERNAL_OES);
        GLES20.glBindTexture(GLES20.GL_TEXTURE_2D, markTex); texParams(GLES20.GL_TEXTURE_2D);
        Bitmap mk = makeMark(); GLUtils.texImage2D(GLES20.GL_TEXTURE_2D, 0, mk, 0); mk.recycle();
        GLES20.glBindTexture(GLES20.GL_TEXTURE_2D, lutTex); texParams(GLES20.GL_TEXTURE_2D);
        surfTex = new SurfaceTexture(oesTex);
        surfTex.setOnFrameAvailableListener(st -> drawFrame(), gl);
        if (previewTarget != null) attachPreview(previewTarget);
    }

    static void texParams(int target) {
        GLES20.glTexParameteri(target, GLES20.GL_TEXTURE_MIN_FILTER, GLES20.GL_LINEAR);
        GLES20.glTexParameteri(target, GLES20.GL_TEXTURE_MAG_FILTER, GLES20.GL_LINEAR);
        GLES20.glTexParameteri(target, GLES20.GL_TEXTURE_WRAP_S, GLES20.GL_CLAMP_TO_EDGE);
        GLES20.glTexParameteri(target, GLES20.GL_TEXTURE_WRAP_T, GLES20.GL_CLAMP_TO_EDGE);
    }

    private static int shader(int type, String src) {
        int s = GLES20.glCreateShader(type); GLES20.glShaderSource(s, src); GLES20.glCompileShader(s);
        int[] ok = new int[1]; GLES20.glGetShaderiv(s, GLES20.GL_COMPILE_STATUS, ok, 0);
        if (ok[0] == 0) throw new RuntimeException("shader: " + GLES20.glGetShaderInfoLog(s));
        return s;
    }

    static int program(String vs, String fs) {
        int p = GLES20.glCreateProgram();
        GLES20.glAttachShader(p, shader(GLES20.GL_VERTEX_SHADER, vs)); GLES20.glAttachShader(p, shader(GLES20.GL_FRAGMENT_SHADER, fs));
        GLES20.glLinkProgram(p); return p;
    }

    static Bitmap makeMark() {
        Bitmap b = Bitmap.createBitmap(420, 96, Bitmap.Config.ARGB_8888); Canvas c = new Canvas(b);
        Paint p = new Paint(Paint.ANTI_ALIAS_FLAG);
        p.setColor(0x6B000000); c.drawRoundRect(new RectF(2, 2, 418, 94), 46, 46, p);
        p.setColor(0xFFFFD600); c.drawCircle(52, 48, 26, p);
        p.setColor(0xFF111111); p.setTypeface(Typeface.create(Typeface.DEFAULT, Typeface.BOLD)); p.setTextSize(26); p.setTextAlign(Paint.Align.CENTER);
        c.drawText("TT", 52, 57, p);
        p.setColor(0xFFFFFFFF); p.setTextAlign(Paint.Align.LEFT); p.setTextSize(40); c.drawText("TrustTalk", 92, 62, p);
        return b;
    }

    /** called from UI thread when the preview SurfaceView surface changes */
    void setPreview(Surface s, int w, int h) {
        previewTarget = s; prevW = w; prevH = h;
        if (gl != null) gl.post(() -> { if (eglCtx != EGL14.EGL_NO_CONTEXT) attachPreview(s); });
    }

    private void attachPreview(Surface s) {
        if (previewSurf != EGL14.EGL_NO_SURFACE) { EGL14.eglDestroySurface(dpy, previewSurf); previewSurf = EGL14.EGL_NO_SURFACE; }
        if (s != null && s.isValid())
            previewSurf = EGL14.eglCreateWindowSurface(dpy, eglCfg, s, new int[]{EGL14.EGL_NONE}, 0);
    }

    private void loadLut() {
        if (lutWanted.equals(lutLoaded)) return;
        lutLoaded = lutWanted; lutOk = false;
        if (lutWanted.isEmpty()) return;
        try (InputStream in = ctx.getAssets().open("luts/" + lutWanted + ".png")) {
            Bitmap b = BitmapFactory.decodeStream(in);
            GLES20.glActiveTexture(GLES20.GL_TEXTURE1); GLES20.glBindTexture(GLES20.GL_TEXTURE_2D, lutTex);
            GLUtils.texImage2D(GLES20.GL_TEXTURE_2D, 0, b, 0); b.recycle(); lutOk = true;
            GLES20.glActiveTexture(GLES20.GL_TEXTURE0);
        } catch (Exception ignored) { }
    }

    private final java.util.HashMap<String, Integer> uc = new java.util.HashMap<>();
    private int u(String n) { Integer l = uc.get(n); if (l == null) { l = GLES20.glGetUniformLocation(prog, n); uc.put(n, l); } return l; }

    // two passes: the beauty frame goes into an offscreen texture (that is what gets recorded), then the look is drawn on top of it for
    // the screen only, so the look can still be changed after recording. 4K records with one heavy pass instead of two.
    private boolean es3 = false;
    private final int[] pbo = new int[2]; private int pboIdx = 0; private boolean pboPrimed = false;
    private final long[] pboT = new long[2]; private long faceFrameT = 0;
    private int fbo = 0, fboTex = 0, fboW = 0, fboH = 0, copyProg = 0;
    private LookGL look2d;
    static final String COPY_FS = "precision mediump float;varying vec2 uv;uniform sampler2D I;void main(){gl_FragColor=texture2D(I,vec2(uv.x,1.-uv.y));}";

    // edge-preserving blur, one direction per pass (differences are measured against the local brightness so dark scenes work too)
    static final String BLUR_FS = "precision highp float;varying vec2 uv;uniform sampler2D I;uniform vec2 uStep;\n"
        + "void main(){vec2 t=vec2(uv.x,1.-uv.y);vec3 c=texture2D(I,t).rgb;float n=dot(c,vec3(.299,.587,.114))+.12;n=13./(n*n);vec3 s=c;float w=1.;\n"
        + " for(int i=1;i<7;i++){float f=float(i),g=exp(-.074*f*f);vec3 a=texture2D(I,t+uStep*f).rgb,b=texture2D(I,t-uStep*f).rgb;\n"
        + "  float x=g*exp(-dot(a-c,a-c)*n),y=g*exp(-dot(b-c,b-c)*n);s+=a*x+b*y;w+=x+y;}\n"
        + " gl_FragColor=vec4(s/w,1.);}";

    private void ensureFbo(int w, int h) {
        if (fbo != 0 && fboW == w && fboH == h) return;
        if (fbo != 0) { GLES20.glDeleteFramebuffers(1, new int[]{fbo}, 0); GLES20.glDeleteTextures(1, new int[]{fboTex}, 0); }
        int[] t = new int[1]; GLES20.glGenTextures(1, t, 0); fboTex = t[0];
        GLES20.glActiveTexture(GLES20.GL_TEXTURE0);
        GLES20.glBindTexture(GLES20.GL_TEXTURE_2D, fboTex); texParams(GLES20.GL_TEXTURE_2D);
        GLES20.glTexImage2D(GLES20.GL_TEXTURE_2D, 0, GLES20.GL_RGBA, w, h, 0, GLES20.GL_RGBA, GLES20.GL_UNSIGNED_BYTE, null);
        GLES20.glBindTexture(GLES20.GL_TEXTURE_2D, 0);
        int[] f = new int[1]; GLES20.glGenFramebuffers(1, f, 0); fbo = f[0];
        GLES20.glBindFramebuffer(GLES20.GL_FRAMEBUFFER, fbo);
        GLES20.glFramebufferTexture2D(GLES20.GL_FRAMEBUFFER, GLES20.GL_COLOR_ATTACHMENT0, GLES20.GL_TEXTURE_2D, fboTex, 0);
        GLES20.glBindFramebuffer(GLES20.GL_FRAMEBUFFER, 0);
        fboW = w; fboH = h;
    }

    // small textures for the beauty blur: about the same cost whatever the recording size is
    private final int[] bFbo = new int[2], bTex = new int[2]; private int bW = 0, bH = 0, blurProg = 0; private float faceK = 0; private boolean baseOn = false;

    private static boolean wantsBase(JSONObject p) { return p.optDouble("found", 0) > 0 || p.optDouble("tone", 0) > 0 || p.optDouble("eyeb", 0) > 0; }

    /** the picture without its fine texture (camera with the face geometry, small, then an edge-preserving blur sized to the face) */
    private void makeBase(int W, int H, JSONObject p) {
        baseOn = false;
        if (!wantsBase(p)) return;
        int w = Math.min(432, W), h = Math.max(1, Math.round(w * H / (float) W));
        if (bFbo[0] == 0 || bW != w || bH != h) {
            if (bFbo[0] != 0) { GLES20.glDeleteFramebuffers(2, bFbo, 0); GLES20.glDeleteTextures(2, bTex, 0); }
            GLES20.glGenTextures(2, bTex, 0); GLES20.glGenFramebuffers(2, bFbo, 0);
            GLES20.glActiveTexture(GLES20.GL_TEXTURE4);
            for (int i = 0; i < 2; i++) {
                GLES20.glBindTexture(GLES20.GL_TEXTURE_2D, bTex[i]); texParams(GLES20.GL_TEXTURE_2D);
                GLES20.glTexImage2D(GLES20.GL_TEXTURE_2D, 0, GLES20.GL_RGBA, w, h, 0, GLES20.GL_RGBA, GLES20.GL_UNSIGNED_BYTE, null);
                GLES20.glBindFramebuffer(GLES20.GL_FRAMEBUFFER, bFbo[i]);
                GLES20.glFramebufferTexture2D(GLES20.GL_FRAMEBUFFER, GLES20.GL_COLOR_ATTACHMENT0, GLES20.GL_TEXTURE_2D, bTex[i], 0);
            }
            bW = w; bH = h;
        }
        GLES20.glActiveTexture(GLES20.GL_TEXTURE4); GLES20.glBindTexture(GLES20.GL_TEXTURE_2D, 0);
        GLES20.glBindFramebuffer(GLES20.GL_FRAMEBUFFER, bFbo[0]);
        faceK = 0; draw(w, h, p, false, true);
        float[] F = faceDraw != null ? faceDraw : faceF;
        float fw = F != null && faceK > 0 ? F[19] * 2 * faceK : w * .42f, st = Math.max(1f, fw * .034f / 2.6f);
        GLES20.glUseProgram(blurProg);
        int a = GLES20.glGetAttribLocation(blurProg, "p"), us = GLES20.glGetUniformLocation(blurProg, "uStep");
        GLES20.glEnableVertexAttribArray(a); GLES20.glVertexAttribPointer(a, 2, GLES20.GL_FLOAT, false, 0, quad);
        GLES20.glUniform1i(GLES20.glGetUniformLocation(blurProg, "I"), 4);
        for (int d = 0; d < 2; d++) {
            GLES20.glBindFramebuffer(GLES20.GL_FRAMEBUFFER, bFbo[1 - d]); GLES20.glViewport(0, 0, w, h);
            GLES20.glActiveTexture(GLES20.GL_TEXTURE4); GLES20.glBindTexture(GLES20.GL_TEXTURE_2D, bTex[d]);
            GLES20.glUniform2f(us, d == 0 ? st / w : 0, d == 1 ? st / h : 0);
            GLES20.glDrawArrays(GLES20.GL_TRIANGLE_STRIP, 0, 4);
        }
        GLES20.glBindTexture(GLES20.GL_TEXTURE_2D, bTex[0]); GLES20.glActiveTexture(GLES20.GL_TEXTURE0);
        GLES20.glBindFramebuffer(GLES20.GL_FRAMEBUFFER, 0);
        baseOn = true;
    }

    private void copy(int W, int H) {
        GLES20.glViewport(0, 0, W, H);
        GLES20.glUseProgram(copyProg);
        int a = GLES20.glGetAttribLocation(copyProg, "p");
        GLES20.glEnableVertexAttribArray(a); GLES20.glVertexAttribPointer(a, 2, GLES20.GL_FLOAT, false, 0, quad);
        GLES20.glActiveTexture(GLES20.GL_TEXTURE0); GLES20.glBindTexture(GLES20.GL_TEXTURE_2D, fboTex);
        GLES20.glUniform1i(GLES20.glGetUniformLocation(copyProg, "I"), 0);
        GLES20.glDrawArrays(GLES20.GL_TRIANGLE_STRIP, 0, 4);
    }

    /** the beauty pass: camera, geometry, face, makeup, sharpening. The colour look is left out (it is drawn later by LookGL). */
    private void draw(int W, int H, JSONObject p, boolean neutral) { draw(W, H, p, neutral, false); }
    private void draw(int W, int H, JSONObject p, boolean neutral, boolean pre) {
        boolean side = sensorRot == 90 || sensorRot == 270;
        float vw = side ? camSize.getHeight() : camSize.getWidth(), vh = side ? camSize.getWidth() : camSize.getHeight();
        int rot = p.optInt("rot", 0) % 360; boolean rs = rot == 90 || rot == 270;
        float fw = rs ? vh : vw, fh = rs ? vw : vh;
        float scale = (float) (Math.max(W / fw, H / fh) * p.optDouble("zoom", 1));
        if (neutral && W == FW && H == FH) faceScale = scale;
        GLES20.glViewport(0, 0, W, H);
        GLES20.glUseProgram(prog);
        int loc = GLES20.glGetAttribLocation(prog, "p");
        GLES20.glEnableVertexAttribArray(loc); GLES20.glVertexAttribPointer(loc, 2, GLES20.GL_FLOAT, false, 0, quad);
        GLES20.glActiveTexture(GLES20.GL_TEXTURE0); GLES20.glBindTexture(GLES11Ext.GL_TEXTURE_EXTERNAL_OES, oesTex);
        GLES20.glActiveTexture(GLES20.GL_TEXTURE1); GLES20.glBindTexture(GLES20.GL_TEXTURE_2D, lutTex);
        GLES20.glActiveTexture(GLES20.GL_TEXTURE2); GLES20.glBindTexture(GLES20.GL_TEXTURE_2D, markTex);
        GLES20.glActiveTexture(GLES20.GL_TEXTURE0);
        GLES20.glActiveTexture(GLES20.GL_TEXTURE3); GLES20.glBindTexture(GLES20.GL_TEXTURE_2D, mkTex); GLES20.glActiveTexture(GLES20.GL_TEXTURE0);
        GLES20.glUniform1i(u("T"), 0); GLES20.glUniform1i(u("uLut"), 1); GLES20.glUniform1i(u("uMark"), 2); GLES20.glUniform1i(u("uMk"), 3); GLES20.glUniform1i(u("uB"), 4);
        GLES20.glUniform1f(u("uPre"), pre ? .25f / scale : 0); GLES20.glUniform1f(u("uBase"), !pre && !neutral && baseOn ? 1 : 0);
        GLES20.glUniformMatrix4fv(u("uST"), 1, false, stm, 0);
        GLES20.glUniform2f(u("uOut"), W, H); GLES20.glUniform2f(u("uVid"), vw, vh); GLES20.glUniform2f(u("uTx"), 1f / vw, 1f / vh);
        GLES20.glUniform1f(u("uScale"), scale); GLES20.glUniform1f(u("uRot"), (float) Math.toRadians(rot));
        GLES20.glUniform1f(u("uMir"), p.optBoolean("mirror", true) ? -1 : 1);
        GLES20.glUniform1f(u("uBri"), 1); GLES20.glUniform1f(u("uCon"), 1);
        GLES20.glUniform1f(u("uSat"), 1); GLES20.glUniform1f(u("uWarm"), 0);
        GLES20.glUniform1f(u("uVig"), 0); GLES20.glUniform1f(u("uGrain"), 0);
        GLES20.glUniform1f(u("uTime"), 0);
        GLES20.glUniform1f(u("uSm"), (float) p.optDouble("sm", 0)); GLES20.glUniform1f(u("uGlow"), 0);
        float[] F = faceDraw != null ? faceDraw : faceF; float fa = neutral ? 0 : faceAmt;
        if (F != null && fa > 0 && p.optBoolean("face", false)) {
            // The landmarks are in the detector frame (FW x FH, cover-fitted around the picture centre). The output can have
            // another aspect (a tall preview vs. the 9:16 detector frame), so map through the centre with the ratio of the two
            // cover scales - a plain W/FW stretch puts every feature too high on tall screens.
            float fs = faceScale > 0 ? faceScale : scale * FW / W;
            float k = scale / fs, ox = W * .5f - FW * .5f * k, oy = H * .5f - FH * .5f * k;
            if (pre) faceK = k;
            GLES20.glUniform1f(u("uFace"), fa); GLES20.glUniform1f(u("uSm"), 0);
            GLES20.glUniform1f(u("uTone"), (float) p.optDouble("tone", 0)); GLES20.glUniform1f(u("uEyeB"), (float) p.optDouble("eyeb", 0));
            GLES20.glUniform2f(u("uFC"), F[0] * k + ox, F[1] * k + oy); GLES20.glUniform2f(u("uDown"), F[2], F[3]);
            GLES20.glUniform3f(u("uJaw"), F[4] * k, F[5] * k, F[6] * k); GLES20.glUniform1f(u("uJawK"), (float) p.optDouble("jaw", 0));
            float ey = (float) p.optDouble("eyes", 0);
            GLES20.glUniform4f(u("uEyeL"), F[7] * k + ox, F[8] * k + oy, F[9] * k, ey); GLES20.glUniform4f(u("uEyeR"), F[10] * k + ox, F[11] * k + oy, F[12] * k, ey);
            GLES20.glUniform4f(u("uMouth"), F[13] * k + ox, F[14] * k + oy, F[15] * k, F[16] * k); GLES20.glUniform1f(u("uTeeth"), (float) p.optDouble("teeth", 0));
            GLES20.glUniform4f(u("uFaceE"), F[17] * k + ox, F[18] * k + oy, F[19] * k, F[20] * k);
            GLES20.glUniform1f(u("uFound"), (float) p.optDouble("found", 0)); GLES20.glUniform1f(u("uUnder"), (float) p.optDouble("under", 0));
            GLES20.glUniform1f(u("uDbg"), p.optBoolean("dbg", false) ? 1 : 0);
            org.json.JSONArray mk = p.optJSONArray("mk");
            if (mk != null && mk.length() >= 16 && mkReady) {
                GLES20.glUniform1f(u("uMkOn"), 1); GLES20.glUniform4f(u("uMkMap"), ox, oy, FW * k, FH * k);
                GLES20.glUniform4f(u("uLipC"), (float) mk.optDouble(1), (float) mk.optDouble(2), (float) mk.optDouble(3), (float) mk.optDouble(0));
                GLES20.glUniform4f(u("uBlC"), (float) mk.optDouble(5), (float) mk.optDouble(6), (float) mk.optDouble(7), (float) mk.optDouble(4));
                GLES20.glUniform4f(u("uShC"), (float) mk.optDouble(9), (float) mk.optDouble(10), (float) mk.optDouble(11), (float) mk.optDouble(8));
                GLES20.glUniform4f(u("uMk2"), (float) mk.optDouble(12), (float) mk.optDouble(13), (float) mk.optDouble(14), (float) mk.optDouble(15));
            } else GLES20.glUniform1f(u("uMkOn"), 0);
        } else {
            GLES20.glUniform1f(u("uDbg"), 0); GLES20.glUniform1f(u("uMkOn"), 0);
            GLES20.glUniform1f(u("uFace"), 0); GLES20.glUniform1f(u("uTeeth"), 0); GLES20.glUniform1f(u("uJawK"), 0);
            GLES20.glUniform1f(u("uFound"), 0); GLES20.glUniform1f(u("uUnder"), 0); GLES20.glUniform1f(u("uTone"), 0); GLES20.glUniform1f(u("uEyeB"), 0);
        }
        GLES20.glUniform1f(u("uInt"), 1);
        GLES20.glUniform1f(u("uLutOn"), 0); GLES20.glUniform1f(u("uSharp"), neutral ? 0 : (float) p.optDouble("sharp", 0));
        GLES20.glUniform1f(u("uMarkOn"), 0); GLES20.glUniform4f(u("uMarkR"), 0, 0, 1, 1);
        GLES20.glDrawArrays(GLES20.GL_TRIANGLE_STRIP, 0, 4);
    }

    private void drawFrame() {
        if (surfTex == null) return;
        try {
            surfTex.updateTexImage(); surfTex.getTransformMatrix(stm);
            loadLut(); uploadMk(); stepFace();
            boolean rec = recording && encSurf != EGL14.EGL_NO_SURFACE;
            int bw = rec ? outW : prevW, bh = rec ? outH : prevH;
            if (bw > 0 && bh > 0) {
                EGL14.eglMakeCurrent(dpy, pbuf, pbuf, eglCtx);
                ensureFbo(bw, bh); makeBase(bw, bh, P);
                GLES20.glBindFramebuffer(GLES20.GL_FRAMEBUFFER, fbo);
                draw(bw, bh, P, false);
                GLES20.glBindFramebuffer(GLES20.GL_FRAMEBUFFER, 0);
                if (rec && !paused) {
                    EGL14.eglMakeCurrent(dpy, encSurf, encSurf, eglCtx);
                    copy(outW, outH);
                    long ns = System.nanoTime() - pauseTotNs;
                    EGLExt.eglPresentationTimeANDROID(dpy, encSurf, ns);
                    EGL14.eglSwapBuffers(dpy, encSurf);
                    video.drain(false);
                }
                if (previewSurf != EGL14.EGL_NO_SURFACE && prevW > 0) {
                    EGL14.eglMakeCurrent(dpy, previewSurf, previewSurf, eglCtx);
                    look2d.draw(fboTex, null, bw, bh, 0, 0, prevW, prevH, true, P, lutTex, lutOk, markTex, quad);
                    EGL14.eglSwapBuffers(dpy, previewSurf);
                }
            }
            EGL14.eglMakeCurrent(dpy, pbuf, pbuf, eglCtx);
            if (snapReq) doSnap();
            faceTick();
            frames++;
            long now = System.nanoTime();
            if (fpsT0 == 0) fpsT0 = now;
            if (now - fpsT0 >= 1_000_000_000L) {
                int f = Math.round(frames * 1e9f / (now - fpsT0)); frames = 0; fpsT0 = now;
                host.js("window.onCamStats && onCamStats({fps:" + f + ",camFps:" + camFps + ",w:" + outW + ",h:" + outH + "})");
            }
        } catch (Exception ignored) { }
    }

    /* ------------------------------------------------------------ face tracking (ML Kit contours on a small neutral render) */
    private static final int FW = 540, FH = 960;   // ML Kit needs a face of ~200 px or more for accurate contours; 270x480 was too small
    private FaceDetector faceDet; private boolean faceFailed = false;
    private volatile boolean faceBusy = false; private long lastFace = 0; private int faceState = 0;
    private volatile float[] faceF = null; private volatile float faceAmt = 0;
    private volatile boolean faceNoFlip = false; private int faceUpsideN = 0;   // set when the read-back turns out to be already upright on this GPU
    private volatile float faceScale = 0;   // video-px → detector-px scale of the frame the landmarks came from
    private EGLSurface facePb = EGL14.EGL_NO_SURFACE; private ByteBuffer facePx;

    private void faceState(int st) { if (st != faceState) { faceState = st; host.js("window.onFace && onFace(" + st + ")"); } }

    private void faceTick() {
        if (!P.optBoolean("face", false)) { if (faceAmt > 0) faceAmt = Math.max(0, faceAmt - .1f); return; }
        long now = System.nanoTime() / 1_000_000;
        boolean big = recording && (long) outW * outH > 2_500_000L;
        if (faceBusy || faceFailed || now - lastFace < (big ? 120 : 90)) return;
        lastFace = now;
        try {
            if (faceDet == null) faceDet = FaceDetection.getClient(new FaceDetectorOptions.Builder()
                .setPerformanceMode(FaceDetectorOptions.PERFORMANCE_MODE_FAST)
                .setContourMode(FaceDetectorOptions.CONTOUR_MODE_ALL).setMinFaceSize(.15f).build());
            if (facePb == EGL14.EGL_NO_SURFACE)
                facePb = EGL14.eglCreatePbufferSurface(dpy, eglCfg, new int[]{EGL14.EGL_WIDTH, FW, EGL14.EGL_HEIGHT, FH, EGL14.EGL_NONE}, 0);
            EGL14.eglMakeCurrent(dpy, facePb, facePb, eglCtx);
            JSONObject n = new JSONObject();
            n.put("zoom", P.optDouble("zoom", 1)); n.put("rot", P.optInt("rot", 0)); n.put("mirror", P.optBoolean("mirror", true));
            draw(FW, FH, n, true);
            if (facePx == null) facePx = ByteBuffer.allocateDirect(FW * FH * 4).order(ByteOrder.nativeOrder());
            facePx.rewind();
            if (big && es3) {
                // read this frame into one buffer, use the one read last time (already finished on the GPU, so no wait)
                GLES30.glBindBuffer(GLES30.GL_PIXEL_PACK_BUFFER, pbo[pboIdx]);
                GLES30.glReadPixels(0, 0, FW, FH, GLES20.GL_RGBA, GLES20.GL_UNSIGNED_BYTE, 0);
                pboT[pboIdx] = System.nanoTime();
                int prev = 1 - pboIdx; boolean got = false; faceFrameT = pboT[prev];
                if (pboPrimed) {
                    GLES30.glBindBuffer(GLES30.GL_PIXEL_PACK_BUFFER, pbo[prev]);
                    java.nio.Buffer mb = GLES30.glMapBufferRange(GLES30.GL_PIXEL_PACK_BUFFER, 0, FW * FH * 4, GLES30.GL_MAP_READ_BIT);
                    if (mb instanceof ByteBuffer) { ByteBuffer bb = (ByteBuffer) mb; bb.order(ByteOrder.nativeOrder()); facePx.put(bb); facePx.rewind(); got = true; }
                    GLES30.glUnmapBuffer(GLES30.GL_PIXEL_PACK_BUFFER);
                }
                GLES30.glBindBuffer(GLES30.GL_PIXEL_PACK_BUFFER, 0);
                pboIdx = prev; pboPrimed = true;
                EGL14.eglMakeCurrent(dpy, pbuf, pbuf, eglCtx);
                if (!got) return;
            } else {
                pboPrimed = false; faceFrameT = System.nanoTime();
                GLES20.glReadPixels(0, 0, FW, FH, GLES20.GL_RGBA, GLES20.GL_UNSIGNED_BYTE, facePx);
                EGL14.eglMakeCurrent(dpy, pbuf, pbuf, eglCtx);
            }
            Bitmap b = Bitmap.createBitmap(FW, FH, Bitmap.Config.ARGB_8888); facePx.rewind(); b.copyPixelsFromBuffer(facePx);
            android.graphics.Matrix m = new android.graphics.Matrix(); m.preScale(1, faceNoFlip ? 1 : -1);
            Bitmap up = Bitmap.createBitmap(b, 0, 0, FW, FH, m, false); b.recycle();
            faceBusy = true;
            final long ft = faceFrameT;
            faceDet.process(InputImage.fromBitmap(up, 0))
                .addOnSuccessListener(fs -> onFaces(fs, ft))
                .addOnFailureListener(e -> { faceMiss(); })
                .addOnCompleteListener(t -> { faceBusy = false; up.recycle(); });
        } catch (Throwable e) {
            faceBusy = false; faceFailed = true; faceState(-1);
            try { EGL14.eglMakeCurrent(dpy, pbuf, pbuf, eglCtx); } catch (Throwable ignored) { }
        }
    }

    private void faceMiss() { faceAmt = Math.max(0, faceAmt - .08f); if (faceAmt == 0) faceState(0); }

    private static float[] mean(List<PointF> ps) { float x = 0, y = 0; for (PointF p : ps) { x += p.x; y += p.y; } return new float[]{x / ps.size(), y / ps.size()}; }
    private static float dist(PointF a, PointF b) { return (float) Math.hypot(a.x - b.x, a.y - b.y); }

    // face shape per detection (raw), its speed, and the position actually drawn (moved every frame toward the predicted place)
    private volatile float[] faceVel = null; private volatile long faceT = 0; private float[] faceRawPrev = null; private long faceRawPrevT = 0;
    private float[] faceDraw = null;
    private void stepFace() {
        float[] F = faceF;
        if (F == null) { faceDraw = null; return; }
        float[] v = faceVel; float h = Math.max(0f, Math.min(.15f, (System.nanoTime() - faceT) / 1e9f));
        float[] d = faceDraw;
        if (d == null || d.length != F.length) { faceDraw = F.clone(); return; }
        for (int i = 0; i < F.length; i++) { float tgt = F[i] + (v != null ? v[i] * h : 0); d[i] += (tgt - d[i]) * .5f; }
        float l = (float) Math.hypot(d[2], d[3]); if (l > 0) { d[2] /= l; d[3] /= l; }
    }

    private void onFaces(List<Face> fs, long ft) {
        Face f = null; float best = 0;
        for (Face x : fs) { float a = x.getBoundingBox().width() * x.getBoundingBox().height(); if (a > best) { best = a; f = x; } }
        if (f == null) { faceMiss(); return; }
        FaceContour oval = f.getContour(FaceContour.FACE), le = f.getContour(FaceContour.LEFT_EYE), re = f.getContour(FaceContour.RIGHT_EYE),
            ub = f.getContour(FaceContour.UPPER_LIP_BOTTOM), lt = f.getContour(FaceContour.LOWER_LIP_TOP);
        if (oval == null || le == null || re == null || ub == null || lt == null) { faceMiss(); return; }
        List<PointF> o = oval.getPoints(), lp = le.getPoints(), rp = re.getPoints(), up = ub.getPoints(), lo = lt.getPoints();
        if (o.size() < 36 || lp.size() < 9 || rp.size() < 9 || up.size() < 2 || lo.size() < 2) { faceMiss(); return; }
        PointF top = o.get(0), chin = o.get(18), rc = o.get(9), lc = o.get(27), jR = o.get(13), jL = o.get(23);
        float dx = chin.x - top.x, dy = chin.y - top.y, fh = (float) Math.hypot(dx, dy); if (fh < 10) { faceMiss(); return; }
        // a selfie is never chin-up: if the detector keeps seeing the face upside down, the frame it gets is flipped - feed it the other way round
        if (dy < -fh * .5f) { if (++faceUpsideN >= 3) { faceUpsideN = 0; faceNoFlip = !faceNoFlip; faceF = null; } faceMiss(); return; }
        faceUpsideN = 0;
        float dnx = dx / fh, dny = dy / fh, rtx = -dny, rty = dnx;
        float fcx = (lc.x + rc.x) / 2, fcy = (lc.y + rc.y) / 2;
        float jaw0 = (((jL.x - fcx) * dnx + (jL.y - fcy) * dny) + ((jR.x - fcx) * dnx + (jR.y - fcy) * dny)) / 2;
        float jaw1 = Math.abs((jR.x - jL.x) * rtx + (jR.y - jL.y) * rty) / 2;
        float[] el = mean(lp), er = mean(rp);
        float elr = dist(lp.get(0), lp.get(8)) * 1.05f, err = dist(rp.get(0), rp.get(8)) * 1.05f;
        float[] mu = mean(up), ml = mean(lo);
        float mx = (mu[0] + ml[0]) / 2, my = (mu[1] + ml[1]) / 2;
        float mrx = dist(up.get(0), up.get(up.size() - 1)) / 2 * 1.05f;
        float mry = Math.max((float) Math.hypot(ml[0] - mu[0], ml[1] - mu[1]) / 2 * 1.2f, mrx * .18f);
        float[] nf = { fcx, fcy, dnx, dny, jaw0, jaw1, fh * .11f, el[0], el[1], elr, er[0], er[1], err, mx, my, mrx, mry,
            (top.x + chin.x) / 2, (top.y + chin.y) / 2, dist(lc, rc) / 2 * .98f, fh / 2 * 1.02f };
        // light smoothing of the raw landmarks (they jitter), then speed from the last detection so the drawn face keeps up between detections
        float[] cur = faceF;
        float[] sm = nf;
        if (cur != null && cur.length == nf.length) { sm = new float[nf.length]; for (int i = 0; i < nf.length; i++) sm[i] = cur[i] + (nf[i] - cur[i]) * .75f;
            float l = (float) Math.hypot(sm[2], sm[3]); if (l > 0) { sm[2] /= l; sm[3] /= l; } }
        float[] pv = faceRawPrev; long dtN = ft - faceRawPrevT;
        if (pv != null && pv.length == sm.length && dtN > 30_000_000L && dtN < 400_000_000L) {
            float dt = dtN / 1e9f; float[] ov = faceVel; float[] nv = new float[sm.length];
            for (int i = 0; i < sm.length; i++) { float vi = (sm[i] - pv[i]) / dt; nv[i] = ov != null && ov.length == sm.length ? ov[i] * .4f + vi * .6f : vi; }
            nv[2] = nv[3] = 0;   // the face direction is not extrapolated
            faceVel = nv;
        } else faceVel = null;
        faceRawPrev = sm; faceRawPrevT = ft; faceT = ft;
        faceF = sm;
        faceAmt = Math.min(1, faceAmt + .25f); faceState(1);
        if (P.optJSONArray("mk") != null) { try { drawMakeup(f, new float[]{fcx, fcy}, dnx, dny, dist(lc, rc), fh, chin); } catch (Throwable ignored) { } }
    }

    /* ------------------------------------------------------------ makeup masks (drawn from the face contours into a 3-tile atlas)
       tile 0: R lips, G blush, B eye shadow · tile 1: R liner, G brows, B contour · tile 2: R highlight */
    private static final int MW = 270, MH = 480;
    private volatile Bitmap mkPending; private volatile boolean mkReady = false;
    private void uploadMk() {
        Bitmap b = mkPending; if (b == null) return; mkPending = null;
        GLES20.glActiveTexture(GLES20.GL_TEXTURE3); GLES20.glBindTexture(GLES20.GL_TEXTURE_2D, mkTex);
        GLUtils.texImage2D(GLES20.GL_TEXTURE_2D, 0, b, 0); b.recycle(); GLES20.glActiveTexture(GLES20.GL_TEXTURE0); mkReady = true;
    }
    private static List<PointF> along(FaceContour c, float rx, float ry) {
        java.util.ArrayList<PointF> a = new java.util.ArrayList<>(); if (c == null) return a; a.addAll(c.getPoints());
        java.util.Collections.sort(a, (p, q) -> Float.compare(p.x * rx + p.y * ry, q.x * rx + q.y * ry)); return a;
    }
    private void drawMakeup(Face f, float[] fc, float dnx, float dny, float fw, float fh, PointF chin) {
        final float s = MW / (float) FW, rx = -dny, ry = dnx;
        Bitmap bm = Bitmap.createBitmap(MW, MH * 3, Bitmap.Config.ARGB_8888);
        android.graphics.Canvas cv = new android.graphics.Canvas(bm); cv.drawColor(0xFF000000);
        Paint pa = new Paint(Paint.ANTI_ALIAS_FLAG); pa.setXfermode(new android.graphics.PorterDuffXfermode(android.graphics.PorterDuff.Mode.ADD));
        android.graphics.Path path = new android.graphics.Path();
        // ---- tile 0
        cv.save(); cv.clipRect(0, 0, MW, MH);
        List<PointF> ut = along(f.getContour(FaceContour.UPPER_LIP_TOP), rx, ry), lb = along(f.getContour(FaceContour.LOWER_LIP_BOTTOM), rx, ry),
            ub = along(f.getContour(FaceContour.UPPER_LIP_BOTTOM), rx, ry), lt = along(f.getContour(FaceContour.LOWER_LIP_TOP), rx, ry);
        if (ut.size() > 3 && lb.size() > 3) {
            path.reset(); path.setFillType(android.graphics.Path.FillType.EVEN_ODD);
            ring(path, ut, lb, s); if (ub.size() > 2 && lt.size() > 2) ring(path, ub, lt, s);
            pa.setStyle(Paint.Style.FILL); pa.setShader(null); pa.setColor(0xFFFF0000); pa.setMaskFilter(new android.graphics.BlurMaskFilter(Math.max(1f, fw * s * .008f), android.graphics.BlurMaskFilter.Blur.NORMAL));
            cv.drawPath(path, pa);
        }
        PointF[] cheeks = { one(f.getContour(FaceContour.LEFT_CHEEK)), one(f.getContour(FaceContour.RIGHT_CHEEK)) };
        pa.setMaskFilter(null);
        for (PointF ck : cheeks) { if (ck == null) continue;
            float sg = ((ck.x - fc[0]) * rx + (ck.y - fc[1]) * ry) >= 0 ? 1 : -1;
            float cx = (ck.x + sg * rx * fw * .05f - dnx * fh * .02f) * s, cy = (ck.y + sg * ry * fw * .05f - dny * fh * .02f) * s, r = fw * .19f * s;
            pa.setShader(new android.graphics.RadialGradient(cx, cy, r, new int[]{0xFF00E600, 0xFF007000, 0xFF000000}, new float[]{0f, .55f, 1f}, android.graphics.Shader.TileMode.CLAMP));
            cv.drawCircle(cx, cy, r, pa);
        }
        pa.setShader(null);
        Eye[] eyes = { eye(f, FaceContour.LEFT_EYE, FaceContour.LEFT_EYEBROW_BOTTOM, fc, dnx, dny), eye(f, FaceContour.RIGHT_EYE, FaceContour.RIGHT_EYEBROW_BOTTOM, fc, dnx, dny) };
        for (Eye e : eyes) { if (e == null) continue;
            path.reset(); path.setFillType(android.graphics.Path.FillType.WINDING);
            int n = e.up.size();
            for (int i = 0; i < n; i++) { PointF p = e.up.get(i); if (i == 0) path.moveTo(p.x * s, p.y * s); else path.lineTo(p.x * s, p.y * s); }
            for (int i = n - 1; i >= 0; i--) { PointF p = e.up.get(i); float t = n > 1 ? i / (float) (n - 1) : 0, arch = .62f + .25f * (float) Math.sin(Math.PI * t);
                path.lineTo((p.x - dnx * e.h * arch) * s, (p.y - dny * e.h * arch) * s); }
            path.close();
            pa.setStyle(Paint.Style.FILL); pa.setColor(0xFF0000FF); pa.setMaskFilter(new android.graphics.BlurMaskFilter(Math.max(1.5f, e.w * s * .11f), android.graphics.BlurMaskFilter.Blur.NORMAL));
            cv.drawPath(path, pa);
        }
        cv.restore();
        // ---- tile 1
        cv.save(); cv.clipRect(0, MH, MW, MH * 2); cv.translate(0, MH);
        for (Eye e : eyes) { if (e == null) continue;
            path.reset(); int n = e.up.size();
            for (int i = 0; i < n; i++) { PointF p = e.up.get(i); float x = (p.x - dnx * e.w * .012f) * s, y = (p.y - dny * e.w * .012f) * s; if (i == 0) path.moveTo(x, y); else path.lineTo(x, y); }
            PointF o = e.outer; float wx = o.x + e.sg * rx * e.w * .2f - dnx * e.w * .1f, wy = o.y + e.sg * ry * e.w * .2f - dny * e.w * .1f;
            if (e.outerLast) path.lineTo(wx * s, wy * s); else { android.graphics.Path w = new android.graphics.Path(); w.moveTo(wx * s, wy * s); w.lineTo(e.up.get(0).x * s, e.up.get(0).y * s); path.addPath(w); }
            pa.setStyle(Paint.Style.STROKE); pa.setStrokeCap(Paint.Cap.ROUND); pa.setStrokeJoin(Paint.Join.ROUND); pa.setStrokeWidth(Math.max(1.3f, e.w * s * .065f));
            pa.setColor(0xFFFF0000); pa.setMaskFilter(new android.graphics.BlurMaskFilter(.6f, android.graphics.BlurMaskFilter.Blur.NORMAL));
            cv.drawPath(path, pa);
        }
        pa.setStyle(Paint.Style.FILL);
        int[][] brows = { {FaceContour.LEFT_EYEBROW_TOP, FaceContour.LEFT_EYEBROW_BOTTOM}, {FaceContour.RIGHT_EYEBROW_TOP, FaceContour.RIGHT_EYEBROW_BOTTOM} };
        for (int[] b : brows) { List<PointF> top = along(f.getContour(b[0]), rx, ry), bot = along(f.getContour(b[1]), rx, ry);
            if (top.size() < 3 || bot.size() < 3) continue;
            path.reset(); path.setFillType(android.graphics.Path.FillType.WINDING); ring(path, top, bot, s);
            pa.setColor(0xFF00FF00); pa.setMaskFilter(new android.graphics.BlurMaskFilter(Math.max(1f, fw * s * .01f), android.graphics.BlurMaskFilter.Blur.NORMAL));
            cv.drawPath(path, pa);
        }
        pa.setStyle(Paint.Style.STROKE); pa.setStrokeCap(Paint.Cap.ROUND);
        for (int sg = -1; sg <= 1; sg += 2) {
            float ax = fc[0] + sg * rx * fw * .47f + dnx * fh * .02f, ay = fc[1] + sg * ry * fw * .47f + dny * fh * .02f;
            float bx = fc[0] + sg * rx * fw * .25f + dnx * fh * .2f, by = fc[1] + sg * ry * fw * .25f + dny * fh * .2f;
            pa.setColor(0xFF0000A0); pa.setStrokeWidth(fw * s * .055f); pa.setMaskFilter(new android.graphics.BlurMaskFilter(Math.max(1.5f, fw * s * .045f), android.graphics.BlurMaskFilter.Blur.NORMAL));
            cv.drawLine(ax * s, ay * s, bx * s, by * s, pa);
        }
        FaceContour nbC = f.getContour(FaceContour.NOSE_BRIDGE); PointF n0 = null, n1 = null;
        if (nbC != null && nbC.getPoints().size() >= 2) { n0 = nbC.getPoints().get(0); n1 = nbC.getPoints().get(nbC.getPoints().size() - 1); }
        if (n0 != null) for (int sg = -1; sg <= 1; sg += 2) {
            float off = fw * .055f; pa.setColor(0xFF000078); pa.setStrokeWidth(fw * s * .016f); pa.setMaskFilter(new android.graphics.BlurMaskFilter(Math.max(1f, fw * s * .018f), android.graphics.BlurMaskFilter.Blur.NORMAL));
            float x0 = n0.x + (n1.x - n0.x) * .2f + sg * rx * off, y0 = n0.y + (n1.y - n0.y) * .2f + sg * ry * off, x1 = n0.x + (n1.x - n0.x) * .85f + sg * rx * off * 1.15f, y1 = n0.y + (n1.y - n0.y) * .85f + sg * ry * off * 1.15f;
            cv.drawLine(x0 * s, y0 * s, x1 * s, y1 * s, pa);
        }
        cv.restore();
        // ---- tile 2: highlight
        cv.save(); cv.clipRect(0, MH * 2, MW, MH * 3); cv.translate(0, MH * 2);
        if (n0 != null) { pa.setStyle(Paint.Style.STROKE); pa.setColor(0xFFD00000); pa.setStrokeWidth(fw * s * .018f); pa.setMaskFilter(new android.graphics.BlurMaskFilter(Math.max(1f, fw * s * .018f), android.graphics.BlurMaskFilter.Blur.NORMAL));
            cv.drawLine((n0.x + (n1.x - n0.x) * .1f) * s, (n0.y + (n1.y - n0.y) * .1f) * s, (n0.x + (n1.x - n0.x) * .8f) * s, (n0.y + (n1.y - n0.y) * .8f) * s, pa); }
        pa.setStyle(Paint.Style.FILL); pa.setMaskFilter(null);
        for (PointF ck : cheeks) { if (ck == null) continue;
            float sg = ((ck.x - fc[0]) * rx + (ck.y - fc[1]) * ry) >= 0 ? 1 : -1;
            glow(cv, pa, (ck.x + sg * rx * fw * .06f - dnx * fh * .09f) * s, (ck.y + sg * ry * fw * .06f - dny * fh * .09f) * s, fw * .09f * s, 0xB0); }
        if (ut.size() > 3) { PointF m = ut.get(ut.size() / 2); glow(cv, pa, (m.x - dnx * fh * .012f) * s, (m.y - dny * fh * .012f) * s, fw * .03f * s, 0xC8); }
        glow(cv, pa, (chin.x - dnx * fh * .1f) * s, (chin.y - dny * fh * .1f) * s, fw * .06f * s, 0x70);
        glow(cv, pa, (fc[0] - dnx * fh * .36f) * s, (fc[1] - dny * fh * .36f) * s, fw * .13f * s, 0x70);
        cv.restore();
        mkPending = bm;
    }
    private static void glow(android.graphics.Canvas cv, Paint pa, float cx, float cy, float r, int v) {
        pa.setShader(new android.graphics.RadialGradient(cx, cy, Math.max(1f, r), new int[]{0xFF000000 | (v << 16), 0xFF000000}, null, android.graphics.Shader.TileMode.CLAMP));
        cv.drawCircle(cx, cy, Math.max(1f, r), pa); pa.setShader(null);
    }
    private static PointF one(FaceContour c) { return c == null || c.getPoints().isEmpty() ? null : c.getPoints().get(0); }
    /** closed ring: a left-to-right, then b right-to-left */
    private static void ring(android.graphics.Path path, List<PointF> a, List<PointF> b, float s) {
        path.moveTo(a.get(0).x * s, a.get(0).y * s);
        for (int i = 1; i < a.size(); i++) path.lineTo(a.get(i).x * s, a.get(i).y * s);
        for (int i = b.size() - 1; i >= 0; i--) path.lineTo(b.get(i).x * s, b.get(i).y * s);
        path.close();
    }
    private static final class Eye { List<PointF> up; float w, h, sg; PointF outer; boolean outerLast; }
    /** upper lid (sorted left to right), eye width, lid-to-brow height and which end is the outer corner */
    private static Eye eye(Face f, int eyeC, int browC, float[] fc, float dnx, float dny) {
        FaceContour ec = f.getContour(eyeC), bc = f.getContour(browC); if (ec == null || bc == null || ec.getPoints().size() < 8 || bc.getPoints().isEmpty()) return null;
        float rx = -dny, ry = dnx; float[] c = mean(ec.getPoints()), b = mean(bc.getPoints());
        java.util.ArrayList<PointF> up = new java.util.ArrayList<>(); PointF lo = null, hi = null; float lov = 1e9f, hiv = -1e9f;
        for (PointF p : ec.getPoints()) { float v = p.x * rx + p.y * ry; if (v < lov) { lov = v; lo = p; } if (v > hiv) { hiv = v; hi = p; } }
        for (PointF p : ec.getPoints()) if (p == lo || p == hi || ((p.x - c[0]) * dnx + (p.y - c[1]) * dny) < 0) up.add(p);
        java.util.Collections.sort(up, (p, q) -> Float.compare(p.x * rx + p.y * ry, q.x * rx + q.y * ry));
        Eye e = new Eye(); e.up = up; e.w = hiv - lov; e.h = Math.max(e.w * .25f, (c[0] - b[0]) * dnx + (c[1] - b[1]) * dny);
        e.sg = ((c[0] - fc[0]) * rx + (c[1] - fc[1]) * ry) >= 0 ? 1 : -1; e.outerLast = e.sg > 0; e.outer = e.outerLast ? hi : lo;
        return e;
    }

    private volatile boolean snapReq = false;
    void snap() { snapReq = true; }
    private void doSnap() {
        snapReq = false;
        try {
            final int S = 160;
            EGLSurface ss = EGL14.eglCreatePbufferSurface(dpy, eglCfg, new int[]{EGL14.EGL_WIDTH, S, EGL14.EGL_HEIGHT, S, EGL14.EGL_NONE}, 0);
            EGL14.eglMakeCurrent(dpy, ss, ss, eglCtx);
            JSONObject n = new JSONObject();
            n.put("zoom", 1.7); n.put("rot", P.optInt("rot", 0)); n.put("mirror", P.optBoolean("mirror", true));
            draw(S, S, n, true);
            ByteBuffer px = ByteBuffer.allocateDirect(S * S * 4).order(ByteOrder.nativeOrder());
            GLES20.glReadPixels(0, 0, S, S, GLES20.GL_RGBA, GLES20.GL_UNSIGNED_BYTE, px);
            EGL14.eglMakeCurrent(dpy, pbuf, pbuf, eglCtx); EGL14.eglDestroySurface(dpy, ss);
            Bitmap b = Bitmap.createBitmap(S, S, Bitmap.Config.ARGB_8888); px.rewind(); b.copyPixelsFromBuffer(px);
            android.graphics.Matrix m = new android.graphics.Matrix(); m.preScale(1, -1);
            Bitmap f = Bitmap.createBitmap(b, 0, 0, S, S, m, false);
            java.io.ByteArrayOutputStream bo = new java.io.ByteArrayOutputStream(); f.compress(Bitmap.CompressFormat.JPEG, 80, bo);
            b.recycle(); f.recycle();
            host.js("window.onCamSnap && onCamSnap('data:image/jpeg;base64," + android.util.Base64.encodeToString(bo.toByteArray(), android.util.Base64.NO_WRAP) + "')");
        } catch (Exception ignored) { EGL14.eglMakeCurrent(dpy, pbuf, pbuf, eglCtx); }
    }

    private void releaseEgl() {
        try { if (facePb != EGL14.EGL_NO_SURFACE) EGL14.eglDestroySurface(dpy, facePb); } catch (Throwable ignored) { }
        facePb = EGL14.EGL_NO_SURFACE;
        try { if (faceDet != null) faceDet.close(); } catch (Throwable ignored) { }
        faceDet = null; faceF = null; faceDraw = null; faceVel = null; faceRawPrev = null; faceAmt = 0; faceState = 0; faceFailed = false;
        try { if (surfTex != null) surfTex.release(); } catch (Exception ignored) { }
        try { if (camSurface != null) camSurface.release(); } catch (Exception ignored) { }
        surfTex = null;
        if (dpy != EGL14.EGL_NO_DISPLAY) {
            EGL14.eglMakeCurrent(dpy, EGL14.EGL_NO_SURFACE, EGL14.EGL_NO_SURFACE, EGL14.EGL_NO_CONTEXT);
            if (previewSurf != EGL14.EGL_NO_SURFACE) EGL14.eglDestroySurface(dpy, previewSurf);
            if (encSurf != EGL14.EGL_NO_SURFACE) EGL14.eglDestroySurface(dpy, encSurf);
            if (pbuf != EGL14.EGL_NO_SURFACE) EGL14.eglDestroySurface(dpy, pbuf);
            EGL14.eglDestroyContext(dpy, eglCtx); EGL14.eglTerminate(dpy);
        }
        previewSurf = encSurf = pbuf = EGL14.EGL_NO_SURFACE; eglCtx = EGL14.EGL_NO_CONTEXT; dpy = EGL14.EGL_NO_DISPLAY;
    }

    /* ------------------------------------------------------------ recording */
    private volatile boolean recording = false, paused = false;
    private volatile long pausedAtNs = 0, pauseTotNs = 0;
    void pause(boolean on) { if (!recording || on == paused) return; long now = System.nanoTime(); if (on) pausedAtNs = now; else pauseTotNs += now - pausedAtNs; paused = on; }
    private Mux mux;
    private VideoEnc video;
    private File outFile, cleanFile;
    private String recName;

    void startRecord() {
        if (gl == null || recording) return;
        gl.post(() -> {
            try {
                recName = "rec_" + System.currentTimeMillis();
                outFile = new File(recDir, recName + ".mp4"); cleanFile = new File(recDir, recName + ".pcm");
                mux = new Mux(outFile, 2);
                video = new VideoEnc(outW, outH, camFps, mux);
                encSurf = EGL14.eglCreateWindowSurface(dpy, eglCfg, video.input, new int[]{EGL14.EGL_NONE}, 0);
                audio.beginRecord(mux, cleanFile);
                paused = false; pauseTotNs = 0;
                recording = true;
            } catch (Exception e) {
                recording = false;
                host.js("window.onRecDone && onRecDone({ok:false,err:" + JSONObject.quote(e.toString()) + "})");
            }
        });
    }

    void stopRecord(final boolean report) {
        if (gl == null || !recording) return;
        gl.post(() -> {
            recording = false; paused = false;
            try {
                audio.endRecord();
                video.finish();
                if (encSurf != EGL14.EGL_NO_SURFACE) { EGL14.eglDestroySurface(dpy, encSurf); encSurf = EGL14.EGL_NO_SURFACE; }
                video.release();
                mux.waitStop(4000);
                if (report) {
                    JSONObject o = new JSONObject();
                    o.put("ok", mux.ok()); o.put("url", "https://appassets.androidplatform.net/rec/" + outFile.getName());
                    o.put("name", outFile.getName()); o.put("w", outW); o.put("h", outH); o.put("fps", camFps);
                    host.js("window.onRecDone && onRecDone(" + o + ")");
                }
            } catch (Exception e) {
                if (report) host.js("window.onRecDone && onRecDone({ok:false,err:" + JSONObject.quote(e.toString()) + "})");
            }
        });
    }

    /** thread-safe muxer that starts once all tracks are added */
    static final class Mux {
        private final MediaMuxer m; private final int need; private int added = 0, done = 0; private boolean started = false, failed = false;
        private final List<Object[]> pending = new ArrayList<>();
        Mux(File f, int tracks) throws Exception { m = new MediaMuxer(f.getAbsolutePath(), MediaMuxer.OutputFormat.MUXER_OUTPUT_MPEG_4); need = tracks; }
        synchronized int add(MediaFormat fmt) {
            int t = m.addTrack(fmt); added++;
            if (added == need) {
                m.start(); started = true;
                for (Object[] p : pending) m.writeSampleData((Integer) p[0], (ByteBuffer) p[1], (MediaCodec.BufferInfo) p[2]);
                pending.clear();
            }
            return t;
        }
        synchronized void write(int track, ByteBuffer b, MediaCodec.BufferInfo info) {
            if (started) { try { m.writeSampleData(track, b, info); } catch (Exception e) { failed = true; } return; }
            ByteBuffer c = ByteBuffer.allocate(info.size); b.position(info.offset); b.limit(info.offset + info.size); c.put(b); c.flip();
            MediaCodec.BufferInfo i = new MediaCodec.BufferInfo(); i.set(0, info.size, info.presentationTimeUs, info.flags);
            pending.add(new Object[]{track, c, i});
        }
        synchronized void trackDone() {
            done++;
            if (done >= need) { try { if (started) m.stop(); } catch (Exception e) { failed = true; } try { m.release(); } catch (Exception ignored) { } notifyAll(); }
        }
        synchronized void waitStop(long ms) { long end = System.currentTimeMillis() + ms; while (done < need && System.currentTimeMillis() < end) { try { wait(100); } catch (InterruptedException ignored) { } } if (done < need) { done = need; failed = true; try { m.release(); } catch (Exception ignored) { } } }
        synchronized boolean ok() { return started && !failed; }
    }

    static final class VideoEnc {
        final MediaCodec codec; final Surface input; private final Mux mux; private int track = -1; private long lastPts = -1, basePts = -1;
        private final MediaCodec.BufferInfo info = new MediaCodec.BufferInfo();
        VideoEnc(int w, int h, int fps, Mux m) throws Exception {
            mux = m;
            int bitrate = (int) Math.min(80_000_000L, (long) w * h * fps / 30 * 6);  // ~12 Mbps 1080p30, 24 @60, 50 @4K30
            MediaFormat f = MediaFormat.createVideoFormat(MediaFormat.MIMETYPE_VIDEO_AVC, w, h);
            f.setInteger(MediaFormat.KEY_COLOR_FORMAT, MediaCodecInfo.CodecCapabilities.COLOR_FormatSurface);
            f.setInteger(MediaFormat.KEY_BIT_RATE, bitrate); f.setInteger(MediaFormat.KEY_FRAME_RATE, fps);
            f.setInteger(MediaFormat.KEY_I_FRAME_INTERVAL, 1); f.setInteger(MediaFormat.KEY_PRIORITY, 0);
            MediaCodec c = MediaCodec.createEncoderByType(MediaFormat.MIMETYPE_VIDEO_AVC);
            try {
                MediaFormat hp = MediaFormat.createVideoFormat(MediaFormat.MIMETYPE_VIDEO_AVC, w, h);
                hp.setInteger(MediaFormat.KEY_COLOR_FORMAT, MediaCodecInfo.CodecCapabilities.COLOR_FormatSurface);
                hp.setInteger(MediaFormat.KEY_BIT_RATE, bitrate); hp.setInteger(MediaFormat.KEY_FRAME_RATE, fps);
                hp.setInteger(MediaFormat.KEY_I_FRAME_INTERVAL, 1); hp.setInteger(MediaFormat.KEY_PRIORITY, 0);
                hp.setInteger(MediaFormat.KEY_PROFILE, MediaCodecInfo.CodecProfileLevel.AVCProfileHigh);
                hp.setInteger(MediaFormat.KEY_LEVEL, w * h > 2_100_000 ? MediaCodecInfo.CodecProfileLevel.AVCLevel52 : MediaCodecInfo.CodecProfileLevel.AVCLevel42);
                c.configure(hp, null, null, MediaCodec.CONFIGURE_FLAG_ENCODE);
            } catch (Exception e) {
                c.release(); c = MediaCodec.createEncoderByType(MediaFormat.MIMETYPE_VIDEO_AVC);
                c.configure(f, null, null, MediaCodec.CONFIGURE_FLAG_ENCODE);
            }
            codec = c; input = codec.createInputSurface(); codec.start();
        }
        void drain(boolean eos) {
            long end = System.currentTimeMillis() + (eos ? 3000 : 0);
            while (true) {
                int i = codec.dequeueOutputBuffer(info, eos ? 10_000 : 0);
                if (i == MediaCodec.INFO_TRY_AGAIN_LATER) { if (!eos || System.currentTimeMillis() > end) break; continue; }
                if (i == MediaCodec.INFO_OUTPUT_FORMAT_CHANGED) { track = mux.add(codec.getOutputFormat()); continue; }
                if (i < 0) continue;
                ByteBuffer b = codec.getOutputBuffer(i);
                if ((info.flags & MediaCodec.BUFFER_FLAG_CODEC_CONFIG) != 0) info.size = 0;
                if (info.size > 0 && track >= 0 && b != null) {
                    if (basePts < 0) basePts = info.presentationTimeUs;
                    long pts = info.presentationTimeUs - basePts;
                    if (pts <= lastPts) pts = lastPts + 1;
                    lastPts = pts; info.presentationTimeUs = pts;
                    mux.write(track, b, info);
                }
                codec.releaseOutputBuffer(i, false);
                if ((info.flags & MediaCodec.BUFFER_FLAG_END_OF_STREAM) != 0) break;
            }
        }
        long base() { return basePts; }
        void finish() { try { codec.signalEndOfInputStream(); } catch (Exception ignored) { } drain(true); mux.trackDone(); }
        void release() { try { codec.stop(); } catch (Exception ignored) { } codec.release(); input.release(); }
    }

    /* ------------------------------------------------------------ audio */
    private AudioEngine audio;
    static final int SR = 48000;

    void audioParams(String fx, int wet, int gn) { if (audio != null) audio.dsp.set(fx, wet / 100f, gn / 100f); }
    void sfx(short[] pcm) { if (audio != null) audio.addSfx(pcm); }

    final class AudioEngine extends Thread {
        final Voice dsp = new Voice(true);
        private volatile boolean run = true;
        private volatile Mux recMux; private BufferedOutputStream clean;
        private MediaCodec aac; private int track = -1; private long frames = 0; private long startNs = 0;
        private final List<short[]> sfxQ = new ArrayList<>(); private short[] sfxCur; private int sfxPos;
        private volatile boolean endReq = false;
        void addSfx(short[] p) { synchronized (sfxQ) { sfxQ.add(p); } }
        void beginRecord(Mux m, File cleanF) throws Exception {
            MediaFormat f = MediaFormat.createAudioFormat(MediaFormat.MIMETYPE_AUDIO_AAC, SR, 2);
            f.setInteger(MediaFormat.KEY_AAC_PROFILE, MediaCodecInfo.CodecProfileLevel.AACObjectLC);
            f.setInteger(MediaFormat.KEY_BIT_RATE, 192_000); f.setInteger(MediaFormat.KEY_MAX_INPUT_SIZE, 16384);
            MediaCodec c = MediaCodec.createEncoderByType(MediaFormat.MIMETYPE_AUDIO_AAC);
            c.configure(f, null, null, MediaCodec.CONFIGURE_FLAG_ENCODE); c.start();
            clean = new BufferedOutputStream(new FileOutputStream(cleanF), 1 << 16);
            frames = 0; track = -1; startNs = 0; aac = c; endReq = false; recMux = m;
        }
        void endRecord() { endReq = true; long end = System.currentTimeMillis() + 3000; while (recMux != null && System.currentTimeMillis() < end) { try { Thread.sleep(10); } catch (InterruptedException ignored) { } } }
        void quit() { run = false; }

        @SuppressLint("MissingPermission")
        @Override public void run() {
            int min = AudioRecord.getMinBufferSize(SR, AudioFormat.CHANNEL_IN_MONO, AudioFormat.ENCODING_PCM_16BIT);
            AudioRecord ar;
            try {
                ar = new AudioRecord(noise ? MediaRecorder.AudioSource.VOICE_RECOGNITION : MediaRecorder.AudioSource.MIC, SR,
                    AudioFormat.CHANNEL_IN_MONO, AudioFormat.ENCODING_PCM_16BIT, Math.max(min, 8192) * 2);
                ar.startRecording();
            } catch (Exception e) { return; }
            NoiseSuppressor ns = null;
            if (noise && NoiseSuppressor.isAvailable()) { try { ns = NoiseSuppressor.create(ar.getAudioSessionId()); ns.setEnabled(true); } catch (Exception ignored) { } }
            final int N = 1024; short[] in = new short[N]; float[] x = new float[N], cl = new float[N]; float[] L = new float[N], R = new float[N];
            byte[] stereo = new byte[N * 4]; byte[] mono = new byte[N * 2];
            long lastMeter = 0; float pk = 0;
            while (run) {
                int n = ar.read(in, 0, N);
                if (n <= 0) continue;
                long readNs = System.nanoTime() - (long) n * 1_000_000_000L / SR;
                for (int i = 0; i < n; i++) x[i] = in[i] / 32768f;
                dsp.pre(x, n, cl);
                for (int i = 0; i < n; i++) pk = Math.max(pk, Math.abs(cl[i]));
                mixSfx(cl, n);
                dsp.post(cl, n, L, R);
                long now = System.currentTimeMillis();
                if (now - lastMeter > 70) { lastMeter = now; host.js("window.onMeter && onMeter(" + pk + ")"); pk = 0; }
                Mux m = recMux;
                if (m != null && aac != null && paused && !endReq) continue;
                if (m != null && aac != null) {
                    if (startNs == 0) startNs = readNs;
                    for (int i = 0; i < n; i++) {
                        short l = clip(L[i]), r = clip(R[i]), c = clip(cl[i]);
                        stereo[i * 4] = (byte) l; stereo[i * 4 + 1] = (byte) (l >> 8); stereo[i * 4 + 2] = (byte) r; stereo[i * 4 + 3] = (byte) (r >> 8);
                        mono[i * 2] = (byte) c; mono[i * 2 + 1] = (byte) (c >> 8);
                    }
                    try { clean.write(mono, 0, n * 2); } catch (Exception ignored) { }
                    long pts = frames * 1_000_000L / SR; frames += n;
                    feed(aac, stereo, n * 4, pts, false);
                    track = drainAac(aac, m, track, false);
                    if (endReq) {
                        feed(aac, stereo, 0, frames * 1_000_000L / SR, true);
                        drainAac(aac, m, track, true);
                        try { aac.stop(); } catch (Exception ignored) { } aac.release(); aac = null;
                        try { clean.close(); } catch (Exception ignored) { }
                        m.trackDone(); recMux = null;
                    }
                }
            }
            try { ar.stop(); } catch (Exception ignored) { } ar.release();
            if (ns != null) ns.release();
        }

        private void mixSfx(float[] b, int n) {
            for (int i = 0; i < n; i++) {
                if (sfxCur == null || sfxPos >= sfxCur.length) {
                    synchronized (sfxQ) { sfxCur = sfxQ.isEmpty() ? null : sfxQ.remove(0); } sfxPos = 0;
                    if (sfxCur == null) return;
                }
                b[i] += sfxCur[sfxPos++] / 32768f * 0.85f;
            }
        }
    }

    static short clip(float v) { int s = Math.round(Math.max(-1f, Math.min(1f, v)) * 32767f); return (short) s; }

    static void feed(MediaCodec c, byte[] data, int len, long pts, boolean eos) {
        int off = 0;
        do {
            int i = c.dequeueInputBuffer(10_000);
            if (i < 0) return;
            ByteBuffer b = c.getInputBuffer(i); b.clear();
            int k = Math.min(b.remaining(), len - off);
            b.put(data, off, k);
            long p = pts + (long) (off / 4) * 1_000_000L / SR;
            c.queueInputBuffer(i, 0, k, p, eos && off + k >= len ? MediaCodec.BUFFER_FLAG_END_OF_STREAM : 0);
            off += k;
        } while (off < len);
    }

    static int drainAac(MediaCodec c, Mux m, int track, boolean eos) {
        MediaCodec.BufferInfo info = new MediaCodec.BufferInfo();
        long end = System.currentTimeMillis() + (eos ? 2000 : 0);
        while (true) {
            int i = c.dequeueOutputBuffer(info, eos ? 10_000 : 0);
            if (i == MediaCodec.INFO_TRY_AGAIN_LATER) { if (!eos || System.currentTimeMillis() > end) break; continue; }
            if (i == MediaCodec.INFO_OUTPUT_FORMAT_CHANGED) { track = m.add(c.getOutputFormat()); continue; }
            if (i < 0) continue;
            ByteBuffer b = c.getOutputBuffer(i);
            if ((info.flags & MediaCodec.BUFFER_FLAG_CODEC_CONFIG) != 0) info.size = 0;
            if (info.size > 0 && track >= 0 && b != null) m.write(track, b, info);
            c.releaseOutputBuffer(i, false);
            if ((info.flags & MediaCodec.BUFFER_FLAG_END_OF_STREAM) != 0) break;
        }
        return track;
    }

    /* ------------------------------------------------------------ DSP: voice chain like the web version */
    static final class Biquad {
        float b0, b1, b2, a1, a2, z1, z2;
        static Biquad make(String type, float f, float q) {
            Biquad b = new Biquad(); double w = 2 * Math.PI * f / SR, cs = Math.cos(w), al = Math.sin(w) / (2 * q), a0;
            double B0, B1, B2, A1, A2;
            switch (type) {
                case "hp": B0 = (1 + cs) / 2; B1 = -(1 + cs); B2 = (1 + cs) / 2; break;
                case "bp": B0 = al; B1 = 0; B2 = -al; break;
                default: B0 = (1 - cs) / 2; B1 = 1 - cs; B2 = (1 - cs) / 2;
            }
            a0 = 1 + al; A1 = -2 * cs; A2 = 1 - al;
            b.b0 = (float) (B0 / a0); b.b1 = (float) (B1 / a0); b.b2 = (float) (B2 / a0); b.a1 = (float) (A1 / a0); b.a2 = (float) (A2 / a0);
            return b;
        }
        float p(float x) { float y = b0 * x + z1; z1 = b1 * x - a1 * y + z2; z2 = b2 * x - a2 * y; return y; }
    }

    static final class Comp {
        final float thr, ratio, att, rel; float env = 0, makeup;
        Comp(float thrDb, float ratio, float attS, float relS, float makeupDb) {
            thr = thrDb; this.ratio = ratio; att = (float) Math.exp(-1.0 / (attS * SR)); rel = (float) Math.exp(-1.0 / (relS * SR));
            makeup = (float) Math.pow(10, makeupDb / 20);
        }
        float p(float x) {
            float a = Math.abs(x); env = a > env ? att * env + (1 - att) * a : rel * env + (1 - rel) * a;
            float db = (float) (20 * Math.log10(env + 1e-9)), over = db - thr;
            float g = over > 0 ? (float) Math.pow(10, -over * (1 - 1 / ratio) / 20) : 1f;
            return x * g * makeup;
        }
    }

    /** Freeverb-style mono-in stereo-out reverb */
    static final class Reverb {
        final float[][] comb; final int[] ci; final float[] cf; final float[][] ap; final int[] ai; final float fb, damp;
        Reverb(float size, float damp) {
            int[] cl = {1116, 1188, 1277, 1356, 1422, 1491, 1557, 1617}; int[] al = {556, 441, 341, 225};
            comb = new float[16][]; ci = new int[16]; cf = new float[16];
            for (int i = 0; i < 16; i++) comb[i] = new float[(int) ((cl[i % 8] + (i >= 8 ? 23 : 0)) * SR / 44100f)];
            ap = new float[8][]; ai = new int[8];
            for (int i = 0; i < 8; i++) ap[i] = new float[(int) ((al[i % 4] + (i >= 4 ? 23 : 0)) * SR / 44100f)];
            fb = size; this.damp = damp;
        }
        void p(float x, float[] out) {
            x *= 0.015f; float l = 0, r = 0;
            for (int i = 0; i < 16; i++) {
                float[] b = comb[i]; float y = b[ci[i]];
                cf[i] = y * (1 - damp) + cf[i] * damp; b[ci[i]] = x + cf[i] * fb; ci[i] = (ci[i] + 1) % b.length;
                if (i < 8) l += y; else r += y;
            }
            for (int i = 0; i < 8; i++) {
                float[] b = ap[i]; float v = i < 4 ? l : r; float bo = b[ai[i]];
                b[ai[i]] = v + bo * 0.5f; v = bo - v; ai[i] = (ai[i] + 1) % b.length;
                if (i < 4) l = v; else r = v;
            }
            out[0] = l; out[1] = r;
        }
    }

    static final class Voice {
        final boolean live;
        private final Biquad hp = Biquad.make("hp", 70, 0.707f);
        private final Comp comp = new Comp(-18, 2.2f, 0.012f, 0.22f, 2f), lim = new Comp(-3, 20, 0.002f, 0.08f, 0);
        private volatile String fx = "studio"; private volatile float wet = .3f, gain = 1f;
        private Reverb studio = new Reverb(0.80f, 0.35f), stage = new Reverb(0.89f, 0.25f);
        private Biquad lpS2 = Biquad.make("lp", 7000, .707f), lpG2 = Biquad.make("lp", 5000, .707f);
        private Biquad lpS = Biquad.make("lp", 7000, .707f), lpG = Biquad.make("lp", 5000, .707f), lpE = Biquad.make("lp", 4000, .707f), bp = Biquad.make("bp", 1400, .9f);
        private final float[] dl = new float[(int) (SR * 0.28f)]; private int di = 0;
        private final float[] o2 = new float[2];
        Voice(boolean live) { this.live = live; }
        void set(String f, float w, float g) { fx = f; wet = w; gain = g; }
        /** mic -> highpass -> gain -> compressor (this is the "clean" signal kept for post-editing) */
        void pre(float[] x, int n, float[] out) { float g = gain; for (int i = 0; i < n; i++) out[i] = comp.p(hp.p(x[i] * g)); }
        /** clean -> effect -> limiter -> stereo */
        void post(float[] c, int n, float[] L, float[] R) {
            String f = fx; float w = wet;
            for (int i = 0; i < n; i++) {
                float d = c[i], l = d, r = d;
                switch (f) {
                    case "studio": studio.p(d, o2); l += lpS.p(o2[0]) * 0.7f * w * 3f; r += lpS2.p(o2[1]) * 0.7f * w * 3f; break;
                    case "stage": stage.p(d, o2); l += lpG.p(o2[0]) * w * 3f; r += lpG2.p(o2[1]) * w * 3f; break;
                    case "echo": { float e = dl[di]; float y = lpE.p(e); dl[di] = d + y * 0.35f; di = (di + 1) % dl.length; l += y * w; r += y * w; break; }
                    case "radio": { float y = (float) Math.tanh(bp.p(d) * 2.5f); l = d * (1 - w) + y; r = l; break; }
                    default: break;
                }
                L[i] = lim.p(l); R[i] = lim2(r);
            }
        }
        private final Comp limR = new Comp(-3, 20, 0.002f, 0.08f, 0);
        private float lim2(float v) { return limR.p(v); }
    }

    /* ------------------------------------------------------------ post edit: new voice effect on the same video, no video re-encode */
    void reFx(final String name, final String fx, final int wet, final int idx) {
        new Thread(() -> {
            try {
                File src = new File(recDir, name);
                String base = name.replaceAll("(_fx\\d+)?\\.mp4$", "");
                File pcm = new File(recDir, base + ".pcm");
                File out = new File(recDir, base + "_fx" + idx + ".mp4");
                Voice v = new Voice(false); v.set(fx, wet / 100f, 1f);
                MediaExtractor ex = new MediaExtractor(); ex.setDataSource(new File(recDir, base + ".mp4").getAbsolutePath());
                int vt = -1; for (int i = 0; i < ex.getTrackCount(); i++) if (ex.getTrackFormat(i).getString(MediaFormat.KEY_MIME).startsWith("video/")) vt = i;
                Mux m = new Mux(out, 2);
                ex.selectTrack(vt); MediaFormat vf = ex.getTrackFormat(vt);
                MediaFormat f = MediaFormat.createAudioFormat(MediaFormat.MIMETYPE_AUDIO_AAC, SR, 2);
                f.setInteger(MediaFormat.KEY_AAC_PROFILE, MediaCodecInfo.CodecProfileLevel.AACObjectLC);
                f.setInteger(MediaFormat.KEY_BIT_RATE, 192_000); f.setInteger(MediaFormat.KEY_MAX_INPUT_SIZE, 16384);
                MediaCodec c = MediaCodec.createEncoderByType(MediaFormat.MIMETYPE_AUDIO_AAC);
                c.configure(f, null, null, MediaCodec.CONFIGURE_FLAG_ENCODE); c.start();
                int vtrack = m.add(vf);
                // audio
                int track = -1; long frames = 0, total = pcm.length() / 2;
                final int N = 1024; byte[] buf = new byte[N * 2]; float[] cl = new float[N], L = new float[N], R = new float[N]; byte[] st = new byte[N * 4];
                try (FileInputStream in = new FileInputStream(pcm)) {
                    int k; long lastP = 0;
                    while ((k = in.read(buf)) > 0) {
                        int n = k / 2;
                        for (int i = 0; i < n; i++) cl[i] = (short) ((buf[i * 2] & 0xff) | (buf[i * 2 + 1] << 8)) / 32768f;
                        v.post(cl, n, L, R);
                        for (int i = 0; i < n; i++) { short l = clip(L[i]), r = clip(R[i]); st[i * 4] = (byte) l; st[i * 4 + 1] = (byte) (l >> 8); st[i * 4 + 2] = (byte) r; st[i * 4 + 3] = (byte) (r >> 8); }
                        feed(c, st, n * 4, frames * 1_000_000L / SR, false); frames += n;
                        track = drainAac(c, m, track, false);
                        long pr = frames * 90 / Math.max(1, total);
                        if (pr != lastP) { lastP = pr; host.js("window.onReFx && onReFx({progress:" + pr + "})"); }
                    }
                }
                feed(c, new byte[0], 0, frames * 1_000_000L / SR, true);
                track = drainAac(c, m, track, true);
                c.stop(); c.release(); m.trackDone();
                // video copy
                ByteBuffer bb = ByteBuffer.allocate(vf.containsKey(MediaFormat.KEY_MAX_INPUT_SIZE) ? Math.max(vf.getInteger(MediaFormat.KEY_MAX_INPUT_SIZE), 1 << 20) : 8 << 20);
                MediaCodec.BufferInfo info = new MediaCodec.BufferInfo();
                while (true) {
                    int sz = ex.readSampleData(bb, 0); if (sz < 0) break;
                    info.set(0, sz, ex.getSampleTime(), (ex.getSampleFlags() & MediaExtractor.SAMPLE_FLAG_SYNC) != 0 ? MediaCodec.BUFFER_FLAG_KEY_FRAME : 0);
                    m.write(vtrack, bb, info); ex.advance();
                }
                ex.release(); m.trackDone(); m.waitStop(3000);
                JSONObject o = new JSONObject(); o.put("ok", m.ok()); o.put("url", "https://appassets.androidplatform.net/rec/" + out.getName()); o.put("name", out.getName());
                host.js("window.onReFx && onReFx(" + o + ")");
            } catch (Exception e) {
                host.js("window.onReFx && onReFx({ok:false,err:" + JSONObject.quote(e.toString()) + "})");
            }
        }).start();
    }

    File file(String name) { return new File(recDir, new File(name).getName()); }
}
