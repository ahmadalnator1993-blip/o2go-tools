package com.ahmad.ttcaptions;

import android.media.MediaCodec;
import android.media.MediaExtractor;
import android.media.MediaFormat;
import android.media.MediaMuxer;

import java.io.ByteArrayOutputStream;
import java.io.DataOutputStream;
import java.io.File;
import java.io.FileInputStream;
import java.io.InputStream;
import java.net.HttpURLConnection;
import java.net.URL;
import java.nio.ByteBuffer;

final class Media {
    private Media() { }

    /** Copy the (AAC) audio track of a video into an .m4a file without re-encoding. */
    static void extractAudio(File video, File out) throws Exception {
        MediaExtractor ex = new MediaExtractor();
        ex.setDataSource(video.getAbsolutePath());
        int track = -1;
        for (int i = 0; i < ex.getTrackCount(); i++) {
            String mime = ex.getTrackFormat(i).getString(MediaFormat.KEY_MIME);
            if (mime != null && mime.startsWith("audio/")) { track = i; break; }
        }
        if (track < 0) { ex.release(); throw new Exception("no audio track"); }
        ex.selectTrack(track);
        MediaFormat f = ex.getTrackFormat(track);
        MediaMuxer mux = new MediaMuxer(out.getAbsolutePath(), MediaMuxer.OutputFormat.MUXER_OUTPUT_MPEG_4);
        int t = mux.addTrack(f);
        mux.start();
        ByteBuffer buf = ByteBuffer.allocate(1 << 20);
        MediaCodec.BufferInfo info = new MediaCodec.BufferInfo();
        while (true) {
            int n = ex.readSampleData(buf, 0);
            if (n < 0) break;
            info.set(0, n, ex.getSampleTime(), (ex.getSampleFlags() & MediaExtractor.SAMPLE_FLAG_SYNC) != 0 ? MediaCodec.BUFFER_FLAG_KEY_FRAME : 0);
            mux.writeSampleData(t, buf, info);
            ex.advance();
        }
        mux.stop(); mux.release(); ex.release();
    }

    /** multipart/form-data POST of the audio file; returns the response body (JSON). */
    static String upload(String url, File audio, String language) throws Exception {
        String bnd = "----tt" + System.nanoTime();
        HttpURLConnection c = (HttpURLConnection) new URL(url).openConnection();
        c.setConnectTimeout(20000); c.setReadTimeout(300000);
        c.setDoOutput(true); c.setRequestMethod("POST");
        c.setRequestProperty("Content-Type", "multipart/form-data; boundary=" + bnd);
        c.setChunkedStreamingMode(1 << 16);
        try (DataOutputStream o = new DataOutputStream(c.getOutputStream())) {
            if (language != null && !language.isEmpty()) {
                o.writeBytes("--" + bnd + "\r\nContent-Disposition: form-data; name=\"language\"\r\n\r\n" + language + "\r\n");
            }
            o.writeBytes("--" + bnd + "\r\nContent-Disposition: form-data; name=\"file\"; filename=\"audio.m4a\"\r\nContent-Type: audio/mp4\r\n\r\n");
            try (InputStream in = new FileInputStream(audio)) {
                byte[] b = new byte[1 << 16]; int n; while ((n = in.read(b)) > 0) o.write(b, 0, n);
            }
            o.writeBytes("\r\n--" + bnd + "--\r\n");
        }
        int code = c.getResponseCode();
        InputStream in = code >= 400 ? c.getErrorStream() : c.getInputStream();
        ByteArrayOutputStream bo = new ByteArrayOutputStream();
        if (in != null) { byte[] b = new byte[8192]; int n; while ((n = in.read(b)) > 0) bo.write(b, 0, n); in.close(); }
        String body = bo.toString("UTF-8");
        if (code >= 400) throw new Exception("server " + code + ": " + body);
        return body;
    }
}
