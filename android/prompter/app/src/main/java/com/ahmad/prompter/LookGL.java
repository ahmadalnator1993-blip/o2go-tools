package com.ahmad.prompter;

import android.opengl.GLES11Ext;
import android.opengl.GLES20;

import org.json.JSONObject;

import java.nio.FloatBuffer;
import java.util.HashMap;

/**
 * The colour "look" pass (LUT, brightness, contrast, colour, warmth, vignette, grain, glow, watermark), split out of the camera
 * shader so it can run on any picture: the camera's beauty frame (2D texture) while filming, and the recorded video (OES texture)
 * in the review screen and the export. The recording itself is kept without the look so it can still be changed afterwards.
 */
final class LookGL {
    private static String fs(boolean oes) {
        return (oes ? "#extension GL_OES_EGL_image_external : require\n" : "")
            + "precision highp float;varying vec2 uv;uniform " + (oes ? "samplerExternalOES" : "sampler2D") + " I;uniform mat4 uST;\n"
            + "uniform vec2 uOut,uSrc;uniform float uScale;uniform sampler2D uLut,uMark;\n"
            + "uniform float uLutOn,uBri,uCon,uSat,uWarm,uVig,uGrain,uTime,uGlow,uInt,uMarkOn,uSkin;uniform vec4 uMarkR;\n"
            + "float L(vec3 c){return dot(c,vec3(.299,.587,.114));}\n"
            + "vec3 sl(vec3 a,vec3 b){return mix(2.*a*b+a*a*(1.-2.*b),2.*a*(1.-b)+sqrt(a)*(2.*b-1.),step(.5,b));}\n"
            + "float h(vec2 p){return fract(sin(dot(p,vec2(12.9898,78.233)))*43758.5453);}\n"
            + "vec3 lut(vec3 c){c=clamp(c,0.,1.);float b=c.b*63.;float b0=floor(b),b1=min(b0+1.,63.);vec2 rg=(c.rg*63.+.5)/512.;\n"
            + " vec2 t0=vec2(mod(b0,8.),floor(b0/8.))*.125,t1=vec2(mod(b1,8.),floor(b1/8.))*.125;\n"
            + " return mix(texture2D(uLut,t0+rg).rgb,texture2D(uLut,t1+rg).rgb,b-b0);}\n"
            + "vec3 S(vec2 t){return texture2D(I,(uST*vec4(t.x,1.-t.y,0.,1.)).xy).rgb;}\n"
            + "void main(){\n"
            + " vec2 O=uv*uOut; vec2 t=((O-uOut*.5)/uScale+uSrc*.5)/uSrc;\n"
            + " if(t.x<0.||t.y<0.||t.x>1.||t.y>1.){gl_FragColor=vec4(0.,0.,0.,1.);return;}\n"
            + " vec3 c=S(t);\n"
            + " vec3 c1=c;if(uGlow>0.){vec3 s=vec3(0.);float w=0.;for(int i=0;i<16;i++){float f=float(i)+.5,a=f*2.39996,q=sqrt(f/16.);vec2 o=vec2(cos(a),sin(a)*uSrc.x/uSrc.y)*q*.028;\n"
            + "  float ww=1.-.6*q;s+=S(t+o)*ww;w+=ww;}s/=w;s*=smoothstep(.12,.75,L(s));c=mix(c,1.-(1.-c)*(1.-s*.55),uGlow*.55);c=mix(vec3(L(c)),c,1.+.14*uGlow);}\n"
            + " vec3 c0=clamp(c,0.,1.); c*=uBri; if(uLutOn>0.){vec3 k=lut(c);if(uSkin>0.){float Y=L(c1);float cr=(c1.r-Y)/max(Y,.08),cb=(c1.b-Y)/max(Y,.08);\n"
            + "  float m=smoothstep(.08,.2,cr)*(1.-smoothstep(.6,.95,cr))*smoothstep(.06,.18,-cb)*smoothstep(.08,.25,Y);\n"
            + "  vec3 g=c*(L(k)/max(L(c),.02));k=mix(k,g+g*(1.-clamp(g,0.,1.))*.16,m*uSkin);}c=k;}\n"
            + " c=(c-.5)*uCon+.5; c=mix(vec3(L(c)),c,uSat); c=clamp(c,0.,1.);\n"
            + " if(uWarm!=0.) c=mix(c,sl(c,uWarm>0.?vec3(1.,.59,.2):vec3(.16,.47,1.)),abs(uWarm)*1.8);\n"
            + " vec2 dd=t-vec2(.5,.45); dd.x*=uSrc.x/uSrc.y; c*=1.-uVig*smoothstep(.25,.85,length(dd)*1.25);\n"
            + " if(uGrain>0.) c+=(h(O+uTime)-.5)*uGrain*1.6;\n"
            + " c=mix(c0*uBri,c,uInt);\n"
            + " if(uMarkOn>0.){vec2 mq=(t-uMarkR.xy)/uMarkR.zw; if(mq.x>=0.&&mq.y>=0.&&mq.x<=1.&&mq.y<=1.){vec4 mk=texture2D(uMark,mq); c=mix(c,mk.rgb,mk.a);}}\n"
            + " gl_FragColor=vec4(clamp(c,0.,1.),1.);}";
    }

    static final float[] IDENT = { 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1 };

    private final int prog; private final boolean oes;
    private final HashMap<String, Integer> loc = new HashMap<>();

    LookGL(boolean oes) { this.oes = oes; prog = NativeCam.program(NativeCam.VS, fs(oes)); }

    private int u(String n) { Integer l = loc.get(n); if (l == null) { l = GLES20.glGetUniformLocation(prog, n); loc.put(n, l); } return l; }

    /** true when the look changes nothing, so the video can be copied instead of re-encoded */
    static boolean identity(JSONObject p) {
        return p.optString("lut", "").isEmpty() && p.optDouble("glow", 0) == 0 && p.optDouble("bri", 1) == 1 && p.optDouble("con", 1) == 1
            && p.optDouble("sat", 1) == 1 && p.optDouble("warm", 0) == 0 && p.optDouble("vig", 0) == 0 && p.optDouble("grain", 0) == 0
            && !p.optBoolean("mark", false);
    }

    /** Draws the src picture (srcW x srcH, upright) into the viewport rect, scaled to cover or fit it, with the look in p. */
    void draw(int tex, float[] st, int srcW, int srcH, int vx, int vy, int vw, int vh, boolean cover, JSONObject p,
              int lutTex, boolean lutOk, int markTex, FloatBuffer quad) {
        GLES20.glViewport(vx, vy, vw, vh);
        GLES20.glUseProgram(prog);
        int a = GLES20.glGetAttribLocation(prog, "p");
        GLES20.glEnableVertexAttribArray(a); GLES20.glVertexAttribPointer(a, 2, GLES20.GL_FLOAT, false, 0, quad);
        GLES20.glActiveTexture(GLES20.GL_TEXTURE0); GLES20.glBindTexture(oes ? GLES11Ext.GL_TEXTURE_EXTERNAL_OES : GLES20.GL_TEXTURE_2D, tex);
        GLES20.glActiveTexture(GLES20.GL_TEXTURE1); GLES20.glBindTexture(GLES20.GL_TEXTURE_2D, lutTex);
        GLES20.glActiveTexture(GLES20.GL_TEXTURE2); GLES20.glBindTexture(GLES20.GL_TEXTURE_2D, markTex);
        GLES20.glActiveTexture(GLES20.GL_TEXTURE0);
        GLES20.glUniform1i(u("I"), 0); GLES20.glUniform1i(u("uLut"), 1); GLES20.glUniform1i(u("uMark"), 2);
        GLES20.glUniformMatrix4fv(u("uST"), 1, false, st == null ? IDENT : st, 0);
        float sx = vw / (float) srcW, sy = vh / (float) srcH;
        GLES20.glUniform2f(u("uOut"), vw, vh); GLES20.glUniform2f(u("uSrc"), srcW, srcH);
        GLES20.glUniform1f(u("uScale"), cover ? Math.max(sx, sy) : Math.min(sx, sy));
        GLES20.glUniform1f(u("uLutOn"), lutOk && !p.optString("lut", "").isEmpty() ? 1 : 0);
        GLES20.glUniform1f(u("uBri"), (float) p.optDouble("bri", 1)); GLES20.glUniform1f(u("uCon"), (float) p.optDouble("con", 1));
        GLES20.glUniform1f(u("uSat"), (float) p.optDouble("sat", 1)); GLES20.glUniform1f(u("uWarm"), (float) p.optDouble("warm", 0));
        GLES20.glUniform1f(u("uVig"), (float) p.optDouble("vig", 0)); GLES20.glUniform1f(u("uGrain"), (float) p.optDouble("grain", 0));
        GLES20.glUniform1f(u("uGlow"), (float) p.optDouble("glow", 0)); GLES20.glUniform1f(u("uInt"), (float) p.optDouble("int", 1));
        GLES20.glUniform1f(u("uTime"), (System.nanoTime() / 1_000_000) % 1000);
        String ln = p.optString("lut", ""); GLES20.glUniform1f(u("uSkin"), ln.startsWith("bw") || ln.equals("noir") || ln.equals("oldcinema") ? 0 : .5f);
        boolean mark = p.optBoolean("mark", false);
        float mw = .30f, mh = mw * (96f / 420f) * ((float) srcW / srcH);
        GLES20.glUniform1f(u("uMarkOn"), mark ? 1 : 0); GLES20.glUniform4f(u("uMarkR"), .04f, .955f - mh, mw, mh);
        GLES20.glDrawArrays(GLES20.GL_TRIANGLE_STRIP, 0, 4);
    }
}
