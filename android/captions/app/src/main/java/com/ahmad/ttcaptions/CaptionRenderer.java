package com.ahmad.ttcaptions;

import android.content.Context;
import android.graphics.Bitmap;
import android.graphics.BlurMaskFilter;
import android.graphics.Canvas;
import android.graphics.Color;
import android.graphics.Paint;
import android.graphics.PorterDuff;
import android.graphics.RectF;
import android.graphics.Typeface;

import org.json.JSONArray;
import org.json.JSONObject;

import java.util.ArrayList;
import java.util.List;
import java.util.Locale;

/**
 * Draws the caption for time t onto a transparent full-frame bitmap. The same styles exist in the
 * WebView preview (assets/index.html); keep the two in sync.
 * Styles: line, box, karaoke, outline, minimal, neon, pop, type.
 */
final class CaptionRenderer {
    static final class Word { String w; double s, e; }
    static final class Seg { double s, e; List<Word> words = new ArrayList<>(); }

    private final List<Seg> segs = new ArrayList<>();
    private final String style;
    private final int color, accent;
    private final float sizeFrac, posY;
    private final boolean upper, rtl, mark;
    private final Typeface tf;
    private final Paint fill = new Paint(Paint.ANTI_ALIAS_FLAG), stroke = new Paint(Paint.ANTI_ALIAS_FLAG), bg = new Paint(Paint.ANTI_ALIAS_FLAG);
    final int W, H;
    final Bitmap bmp;
    private final Canvas cv;
    private String lastKey = "";

    CaptionRenderer(Context ctx, JSONObject spec, int W, int H) throws Exception {
        this.W = W; this.H = H;
        style = spec.optString("style", "line");
        color = Color.parseColor(spec.optString("color", "#FFFFFF"));
        accent = Color.parseColor(spec.optString("accent", "#FFD60A"));
        sizeFrac = (float) spec.optDouble("size", 0.075);
        posY = (float) spec.optDouble("posY", 0.72);
        upper = spec.optBoolean("upper", false);
        rtl = spec.optBoolean("rtl", false);
        mark = spec.optBoolean("mark", true);
        tf = loadFont(ctx, spec.optString("font", "montserrat"), spec.optInt("weight", 800), spec.optBoolean("variable", false));
        JSONArray a = spec.getJSONArray("segs");
        for (int i = 0; i < a.length(); i++) {
            JSONObject so = a.getJSONObject(i); Seg sg = new Seg();
            sg.s = so.getDouble("start"); sg.e = so.getDouble("end");
            JSONArray wa = so.getJSONArray("words");
            for (int k = 0; k < wa.length(); k++) {
                JSONObject wo = wa.getJSONObject(k); Word w = new Word();
                w.w = upper ? wo.getString("w").toUpperCase(Locale.ROOT) : wo.getString("w");
                w.s = wo.getDouble("start"); w.e = wo.getDouble("end"); sg.words.add(w);
            }
            if (!sg.words.isEmpty()) segs.add(sg);
        }
        bmp = Bitmap.createBitmap(W, H, Bitmap.Config.ARGB_8888);
        cv = new Canvas(bmp);
        for (Paint p : new Paint[]{fill, stroke}) { p.setTypeface(tf); p.setTextAlign(Paint.Align.LEFT); }
        stroke.setStyle(Paint.Style.STROKE); stroke.setStrokeJoin(Paint.Join.ROUND); stroke.setColor(Color.BLACK);
    }

    static Typeface loadFont(Context ctx, String id, int weight, boolean variable) {
        try {
            Typeface.Builder b = new Typeface.Builder(ctx.getAssets(), "fonts/" + id + ".ttf");
            if (variable) b.setFontVariationSettings("'wght' " + weight);
            Typeface t = b.build();
            if (t != null) return t;
        } catch (Exception ignored) { }
        return Typeface.create(Typeface.DEFAULT, Typeface.BOLD);
    }

    /** Re-renders if the visible state changed. Returns true when the bitmap was updated. */
    boolean update(double t) {
        Seg sg = null;
        for (Seg s : segs) if (t >= s.s && t < s.e + 0.15) { sg = s; break; }
        int cur = -1, spoken = 0;
        if (sg != null) for (int i = 0; i < sg.words.size(); i++) { Word w = sg.words.get(i); if (t >= w.s) { spoken = i + 1; cur = i; } }
        int bucket = 0;
        if (cur >= 0 && "pop".equals(style)) { double dt = t - sg.words.get(cur).s; bucket = dt < 0.05 ? 0 : dt < 0.1 ? 1 : dt < 0.16 ? 2 : 3; }
        String key = (sg == null ? "-" : segs.indexOf(sg) + ":" + cur + ":" + bucket);
        if (key.equals(lastKey)) return false;
        lastKey = key;
        cv.drawColor(0, PorterDuff.Mode.CLEAR);
        if (sg != null) drawSeg(sg, cur, spoken, bucket);
        if (mark) drawMark();
        return true;
    }

    private void drawMark() {
        Paint p = new Paint(Paint.ANTI_ALIAS_FLAG); p.setTypeface(Typeface.create(Typeface.DEFAULT, Typeface.BOLD));
        p.setTextSize(W * 0.03f); p.setColor(0xCCFFFFFF); p.setShadowLayer(4, 0, 2, 0x99000000);
        p.setTextAlign(Paint.Align.RIGHT);
        cv.drawText("TrustTalk Captions", W * 0.96f, H * 0.965f, p);
    }

    private void drawSeg(Seg sg, int cur, int spoken, int bucket) {
        float fs = W * sizeFrac;
        List<Word> show = new ArrayList<>();
        if ("pop".equals(style)) { if (cur < 0) return; show.add(sg.words.get(cur)); fs *= 1.55f * (bucket == 0 ? 0.7f : bucket == 1 ? 1.12f : bucket == 2 ? 1.04f : 1f); }
        else if ("type".equals(style)) { for (int i = 0; i < spoken; i++) show.add(sg.words.get(i)); if (show.isEmpty()) return; }
        else show.addAll(sg.words);
        fill.setTextSize(fs); stroke.setTextSize(fs);
        float sw = "outline".equals(style) ? fs * 0.22f : "minimal".equals(style) ? 0 : fs * 0.14f;
        stroke.setStrokeWidth(sw);
        float space = fs * 0.28f, maxW = W * 0.86f, lineH = fs * 1.28f;
        // wrap into lines
        List<List<Integer>> lines = new ArrayList<>(); List<Integer> line = new ArrayList<>(); float lw = 0;
        float[] wd = new float[show.size()];
        for (int i = 0; i < show.size(); i++) {
            wd[i] = fill.measureText(show.get(i).w) + ("box".equals(style) ? fs * 0.3f : 0);
            float add = (line.isEmpty() ? 0 : space) + wd[i];
            if (!line.isEmpty() && lw + add > maxW) { lines.add(line); line = new ArrayList<>(); lw = 0; add = wd[i]; }
            line.add(i); lw += add;
        }
        if (!line.isEmpty()) lines.add(line);
        float total = lines.size() * lineH, y0 = H * posY - total / 2f;
        if ("minimal".equals(style)) {
            float bw = 0; for (List<Integer> ln : lines) { float w = 0; for (int k = 0; k < ln.size(); k++) w += wd[ln.get(k)] + (k > 0 ? space : 0); bw = Math.max(bw, w); }
            bg.setColor(0x99000000);
            cv.drawRoundRect(new RectF(W / 2f - bw / 2 - fs * 0.5f, y0 - fs * 0.25f, W / 2f + bw / 2 + fs * 0.5f, y0 + total + fs * 0.1f), fs * 0.35f, fs * 0.35f, bg);
        }
        for (int li = 0; li < lines.size(); li++) {
            List<Integer> ln = lines.get(li);
            float w = 0; for (int k = 0; k < ln.size(); k++) w += wd[ln.get(k)] + (k > 0 ? space : 0);
            float base = y0 + li * lineH + fs;
            float x = rtl ? W / 2f + w / 2 : W / 2f - w / 2;
            for (int k = 0; k < ln.size(); k++) {
                int i = ln.get(k); Word wo = show.get(i);
                int idx = sg.words.indexOf(wo);
                boolean isCur = idx == cur, isSpoken = idx < spoken;
                float left = rtl ? x - wd[i] : x;
                int c = color;
                switch (style) {
                    case "line": case "type": if (isCur) c = accent; break;
                    case "karaoke": c = isSpoken ? accent : color; break;
                    case "pop": c = accent; break;
                    case "box":
                        if (isCur) { bg.setColor(accent); cv.drawRoundRect(new RectF(left, base - fs * 0.92f, left + wd[i], base + fs * 0.28f), fs * 0.22f, fs * 0.22f, bg); c = 0xFF111111; }
                        break;
                    default: break;
                }
                float tx = left + ("box".equals(style) ? fs * 0.15f : 0);
                if ("neon".equals(style)) {
                    fill.setColor(accent); fill.setMaskFilter(new BlurMaskFilter(fs * (isCur ? 0.35f : 0.22f), BlurMaskFilter.Blur.NORMAL));
                    cv.drawText(wo.w, tx, base, fill); fill.setMaskFilter(null);
                    c = isCur ? Color.WHITE : 0xFFEFEFEF;
                } else if (sw > 0 && !("box".equals(style) && isCur)) {
                    cv.drawText(wo.w, tx, base, stroke);
                }
                fill.setColor(c);
                fill.setShadowLayer("minimal".equals(style) ? 0 : fs * 0.06f, 0, fs * 0.05f, 0x66000000);
                cv.drawText(wo.w, tx, base, fill);
                fill.clearShadowLayer();
                x = rtl ? x - wd[i] - space : x + wd[i] + space;
            }
        }
    }
}
