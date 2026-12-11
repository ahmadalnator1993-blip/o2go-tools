package com.ahmad.ttcaptions;

import android.content.Context;
import android.media.MediaCodec;
import android.media.MediaExtractor;
import android.media.MediaFormat;

import java.io.File;
import java.io.FileOutputStream;
import java.io.InputStream;
import java.io.RandomAccessFile;
import java.net.HttpURLConnection;
import java.net.URL;
import java.nio.ByteBuffer;
import java.nio.ByteOrder;
import java.nio.charset.StandardCharsets;

/** On-device speech-to-text with whisper.cpp. The model downloads once on first use, then everything runs offline. */
final class Whisper {
    static { System.loadLibrary("ttwhisper"); }

    interface Progress { void onProgress(int pct); }
    interface Status { void status(String stage, int pct); }

    private static native long nInit(String modelPath);
    private static native void nFree(long h);
    private static native byte[] nRun(long h, float[] pcm, String lang, int threads, Progress p);

    static final String[][] MODELS = {
        {"ggml-small-q5_1.bin", "https://huggingface.co/ggerganov/whisper.cpp/resolve/main/ggml-small-q5_1.bin", "180000000"},
        {"ggml-base-q5_1.bin", "https://huggingface.co/ggerganov/whisper.cpp/resolve/main/ggml-base-q5_1.bin", "55000000"},
    };

    private static long handle = 0;
    private static String loaded = null;

    /** Full pipeline: ensure model -> decode audio -> run. Returns JSON {language, words}. Call off the UI thread. */
    static synchronized String transcribe(Context c, File video, String lang, Status st) throws Exception {
        File model = ensureModel(c, st);
        if (handle == 0 || !model.getName().equals(loaded)) {
            if (handle != 0) nFree(handle);
            st.status("load", 0);
            handle = nInit(model.getAbsolutePath());
            loaded = model.getName();
            if (handle == 0) { model.delete(); loaded = null; throw new Exception("model load failed — try again"); }
        }
        st.status("audio", 0);
        float[] pcm = decode16k(video);
        if (pcm.length < 1600) throw new Exception("no speech audio in this video");
        int cores = Runtime.getRuntime().availableProcessors();
        int threads = Math.max(2, Math.min(6, cores - 2));
        st.status("run", 0);
        byte[] r = nRun(handle, pcm, lang == null ? "" : lang, threads, p -> st.status("run", p));
        if (r == null) throw new Exception("transcription failed");
        return new String(r, StandardCharsets.UTF_8);
    }

    /* ------------------------------------------------------------------ model download (resumable) */
    static File ensureModel(Context c, Status st) throws Exception {
        File dir = new File(c.getFilesDir(), "whisper"); dir.mkdirs();
        for (String[] m : MODELS) { File f = new File(dir, m[0]); if (f.exists() && f.length() >= Long.parseLong(m[2])) return f; }
        Exception last = null;
        for (String[] m : MODELS) {
            for (int attempt = 0; attempt < 4; attempt++) {
                try { return download(m[1], new File(dir, m[0]), Long.parseLong(m[2]), st); }
                catch (Exception e) { last = e; Thread.sleep(1500L * (attempt + 1)); }
            }
        }
        throw new Exception("couldn't download the speech model — check the internet and try again (" + (last == null ? "" : last.getMessage()) + ")");
    }

    private static File download(String url, File dst, long minSize, Status st) throws Exception {
        File part = new File(dst.getPath() + ".part");
        long have = part.exists() ? part.length() : 0;
        HttpURLConnection c = open(url, have);
        int code = c.getResponseCode();
        if (code == 200) have = 0;               // server ignored the range: start over
        else if (code != 206) { c.disconnect(); throw new Exception("HTTP " + code); }
        long total = c.getContentLengthLong();
        if (total > 0) total += have;
        try (InputStream in = c.getInputStream(); RandomAccessFile out = new RandomAccessFile(part, "rw")) {
            out.setLength(have); out.seek(have);
            byte[] buf = new byte[1 << 16]; int n; long done = have; int lastPct = -1;
            while ((n = in.read(buf)) > 0) {
                out.write(buf, 0, n); done += n;
                int pct = total > 0 ? (int) (done * 100 / total) : 0;
                if (pct != lastPct) { lastPct = pct; st.status("model", pct); }
            }
        } finally { c.disconnect(); }
        if (part.length() < minSize) throw new Exception("incomplete download");
        if (!part.renameTo(dst)) throw new Exception("rename failed");
        return dst;
    }

    private static HttpURLConnection open(String url, long from) throws Exception {
        for (int hop = 0; hop < 6; hop++) {
            HttpURLConnection c = (HttpURLConnection) new URL(url).openConnection();
            c.setInstanceFollowRedirects(false);
            c.setConnectTimeout(20000); c.setReadTimeout(60000);
            if (from > 0) c.setRequestProperty("Range", "bytes=" + from + "-");
            int code = c.getResponseCode();
            if (code >= 300 && code < 400) {
                String loc = c.getHeaderField("Location"); c.disconnect();
                if (loc == null) throw new Exception("bad redirect");
                url = new URL(new URL(url), loc).toString(); continue;
            }
            return c;
        }
        throw new Exception("too many redirects");
    }

    /* ------------------------------------------------------------------ audio -> 16 kHz mono float */
    static float[] decode16k(File video) throws Exception {
        MediaExtractor ex = new MediaExtractor();
        ex.setDataSource(video.getAbsolutePath());
        int track = -1;
        for (int i = 0; i < ex.getTrackCount(); i++) {
            String mime = ex.getTrackFormat(i).getString(MediaFormat.KEY_MIME);
            if (mime != null && mime.startsWith("audio/")) { track = i; break; }
        }
        if (track < 0) { ex.release(); throw new Exception("this video has no audio"); }
        ex.selectTrack(track);
        MediaFormat f = ex.getTrackFormat(track);
        MediaCodec dec = MediaCodec.createDecoderByType(f.getString(MediaFormat.KEY_MIME));
        dec.configure(f, null, null, 0);
        dec.start();
        int rate = f.getInteger(MediaFormat.KEY_SAMPLE_RATE), ch = f.getInteger(MediaFormat.KEY_CHANNEL_COUNT);
        boolean isFloat = false;
        FloatBuf mono = new FloatBuf();
        MediaCodec.BufferInfo info = new MediaCodec.BufferInfo();
        boolean inEos = false, outEos = false;
        while (!outEos) {
            if (!inEos) {
                int ii = dec.dequeueInputBuffer(10000);
                if (ii >= 0) {
                    ByteBuffer ib = dec.getInputBuffer(ii);
                    int n = ex.readSampleData(ib, 0);
                    if (n < 0) { dec.queueInputBuffer(ii, 0, 0, 0, MediaCodec.BUFFER_FLAG_END_OF_STREAM); inEos = true; }
                    else { dec.queueInputBuffer(ii, 0, n, ex.getSampleTime(), 0); ex.advance(); }
                }
            }
            int oi = dec.dequeueOutputBuffer(info, 10000);
            if (oi == MediaCodec.INFO_OUTPUT_FORMAT_CHANGED) {
                MediaFormat of = dec.getOutputFormat();
                rate = of.getInteger(MediaFormat.KEY_SAMPLE_RATE); ch = of.getInteger(MediaFormat.KEY_CHANNEL_COUNT);
                isFloat = of.containsKey(MediaFormat.KEY_PCM_ENCODING) && of.getInteger(MediaFormat.KEY_PCM_ENCODING) == 4;
            } else if (oi >= 0) {
                ByteBuffer ob = dec.getOutputBuffer(oi);
                ob.position(info.offset); ob.limit(info.offset + info.size);
                ByteBuffer b = ob.slice().order(ByteOrder.nativeOrder());
                if (isFloat) {
                    int frames = info.size / 4 / ch;
                    for (int i = 0; i < frames; i++) { float s = 0; for (int c = 0; c < ch; c++) s += b.getFloat((i * ch + c) * 4); mono.add(s / ch); }
                } else {
                    int frames = info.size / 2 / ch;
                    for (int i = 0; i < frames; i++) { float s = 0; for (int c = 0; c < ch; c++) s += b.getShort((i * ch + c) * 2); mono.add(s / ch / 32768f); }
                }
                dec.releaseOutputBuffer(oi, false);
                if ((info.flags & MediaCodec.BUFFER_FLAG_END_OF_STREAM) != 0) outEos = true;
            }
        }
        dec.stop(); dec.release(); ex.release();
        return resample(mono.toArray(), rate, 16000);
    }

    static float[] resample(float[] in, int from, int to) {
        if (from == to) return in;
        double ratio = (double) from / to;
        int n = (int) (in.length / ratio);
        float[] out = new float[n];
        if (from > to) {
            // box filter over each output step (simple anti-aliasing), then pick
            int w = Math.max(1, (int) Math.round(ratio));
            for (int i = 0; i < n; i++) {
                int s = (int) (i * ratio); float acc = 0; int k = 0;
                for (int j = s; j < s + w && j < in.length; j++, k++) acc += in[j];
                out[i] = k > 0 ? acc / k : 0;
            }
        } else {
            for (int i = 0; i < n; i++) {
                double x = i * ratio; int a = (int) x; double t = x - a;
                float va = in[Math.min(a, in.length - 1)], vb = in[Math.min(a + 1, in.length - 1)];
                out[i] = (float) (va + (vb - va) * t);
            }
        }
        return out;
    }

    private static final class FloatBuf {
        float[] a = new float[1 << 20]; int n = 0;
        void add(float v) { if (n == a.length) a = java.util.Arrays.copyOf(a, a.length * 2); a[n++] = v; }
        float[] toArray() { return java.util.Arrays.copyOf(a, n); }
    }
}
