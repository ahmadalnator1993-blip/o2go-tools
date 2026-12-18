package com.techevo.halaqat;

import android.Manifest;
import android.app.NotificationChannel;
import android.app.NotificationManager;
import android.app.PendingIntent;
import android.content.Context;
import android.content.Intent;
import android.content.SharedPreferences;
import android.content.pm.PackageManager;
import android.net.Uri;
import android.os.Build;

import androidx.annotation.NonNull;
import androidx.core.app.NotificationCompat;
import androidx.core.app.NotificationManagerCompat;
import androidx.core.content.ContextCompat;
import androidx.work.Constraints;
import androidx.work.ExistingPeriodicWorkPolicy;
import androidx.work.NetworkType;
import androidx.work.PeriodicWorkRequest;
import androidx.work.WorkManager;
import androidx.work.Worker;
import androidx.work.WorkerParameters;

import org.json.JSONArray;
import org.json.JSONObject;

import java.io.ByteArrayOutputStream;
import java.io.InputStream;
import java.net.HttpURLConnection;
import java.net.URL;
import java.util.Calendar;
import java.util.Iterator;
import java.util.concurrent.TimeUnit;

/**
 * Runs every few hours with no server of our own:
 *  1) reads the public catalog and notifies when a followed series gets a new episode;
 *  2) in the evening, reminds about the daily check-in coins if the app wasn't opened today.
 */
public class CatalogWorker extends Worker {
    static final String PREFS = "halaqat";
    static final String CH_NEW = "new_eps", CH_DAILY = "daily";

    public CatalogWorker(@NonNull Context c, @NonNull WorkerParameters p) { super(c, p); }

    static void schedule(Context c) {
        PeriodicWorkRequest r = new PeriodicWorkRequest.Builder(CatalogWorker.class, 3, TimeUnit.HOURS)
            .setConstraints(new Constraints.Builder().setRequiredNetworkType(NetworkType.CONNECTED).build()).build();
        WorkManager.getInstance(c).enqueueUniquePeriodicWork("catalog", ExistingPeriodicWorkPolicy.KEEP, r);
    }

    static void channels(Context c) {
        if (Build.VERSION.SDK_INT < 26) return;
        NotificationManager nm = c.getSystemService(NotificationManager.class);
        nm.createNotificationChannel(new NotificationChannel(CH_NEW, c.getString(R.string.ch_new), NotificationManager.IMPORTANCE_HIGH));
        nm.createNotificationChannel(new NotificationChannel(CH_DAILY, c.getString(R.string.ch_daily), NotificationManager.IMPORTANCE_DEFAULT));
    }

    @NonNull @Override public Result doWork() {
        Context c = getApplicationContext();
        SharedPreferences p = c.getSharedPreferences(PREFS, Context.MODE_PRIVATE);
        if (!p.getBoolean("notif", true)) return Result.success();
        channels(c);
        try { checkNewEpisodes(c, p); } catch (Exception ignored) { }
        try { dailyReminder(c, p); } catch (Exception ignored) { }
        return Result.success();
    }

    private void checkNewEpisodes(Context c, SharedPreferences p) throws Exception {
        JSONObject follow = new JSONObject(p.getString("follow", "{}"));
        String url = follow.optString("url", "");
        JSONObject known = follow.optJSONObject("series");
        if (!url.startsWith("https://") || known == null || known.length() == 0) return;
        boolean ar = follow.optBoolean("ar", true);
        JSONObject cat = new JSONObject(get(url + "?t=" + System.currentTimeMillis() / 600000));
        JSONArray series = cat.optJSONArray("series");
        if (series == null) return;
        JSONObject seen = new JSONObject(p.getString("notified", "{}"));
        for (int i = 0; i < series.length(); i++) {
            JSONObject s = series.getJSONObject(i);
            String id = s.optString("id");
            if (!known.has(id)) continue;
            JSONArray eps = s.optJSONArray("episodes");
            int n = 0;
            if (eps != null) for (int j = 0; j < eps.length(); j++) if (!eps.getJSONObject(j).optString("video").isEmpty()) n++;
            int base = Math.max(known.optInt(id, 0), seen.optInt(id, 0));
            if (n > base && base > 0) {
                String title = ar ? s.optString("title") : s.optString("titleEn", s.optString("title"));
                post(c, 100 + i, CH_NEW, c.getString(R.string.n_new_title, title), c.getString(R.string.n_new_body, base + 1),
                    "halaqat://series/" + id + "?ep=" + (base + 1));
            }
            seen.put(id, Math.max(n, seen.optInt(id, 0)));
        }
        p.edit().putString("notified", seen.toString()).apply();
    }

    private void dailyReminder(Context c, SharedPreferences p) {
        long now = System.currentTimeMillis();
        int hour = Calendar.getInstance().get(Calendar.HOUR_OF_DAY);
        if (hour < 17 || hour > 22) return;
        if (now - p.getLong("lastOpen", now) < 20 * 3600_000L) return;
        if (now - p.getLong("lastDaily", 0) < 20 * 3600_000L) return;
        p.edit().putLong("lastDaily", now).apply();
        boolean resume = now - p.getLong("lastOpen", now) > 3 * 24 * 3600_000L;
        post(c, 1, CH_DAILY, c.getString(resume ? R.string.n_resume_title : R.string.n_daily_title),
            c.getString(resume ? R.string.n_resume_body : R.string.n_daily_body), "halaqat://rewards");
    }

    static void post(Context c, int id, String ch, String title, String body, String link) {
        if (Build.VERSION.SDK_INT >= 33 && ContextCompat.checkSelfPermission(c, Manifest.permission.POST_NOTIFICATIONS) != PackageManager.PERMISSION_GRANTED) return;
        Intent i = new Intent(c, MainActivity.class).setAction(Intent.ACTION_VIEW).setData(Uri.parse(link))
            .addFlags(Intent.FLAG_ACTIVITY_NEW_TASK | Intent.FLAG_ACTIVITY_CLEAR_TOP);
        PendingIntent pi = PendingIntent.getActivity(c, id, i, PendingIntent.FLAG_IMMUTABLE | PendingIntent.FLAG_UPDATE_CURRENT);
        NotificationCompat.Builder b = new NotificationCompat.Builder(c, ch)
            .setSmallIcon(R.drawable.ic_stat).setColor(0xFFF2B33D)
            .setContentTitle(title).setContentText(body).setStyle(new NotificationCompat.BigTextStyle().bigText(body))
            .setAutoCancel(true).setContentIntent(pi)
            .setPriority(CH_NEW.equals(ch) ? NotificationCompat.PRIORITY_HIGH : NotificationCompat.PRIORITY_DEFAULT);
        try { NotificationManagerCompat.from(c).notify(id, b.build()); } catch (SecurityException ignored) { }
    }

    private static String get(String u) throws Exception {
        HttpURLConnection h = (HttpURLConnection) new URL(u).openConnection();
        h.setConnectTimeout(15000); h.setReadTimeout(20000);
        try (InputStream in = h.getInputStream()) {
            ByteArrayOutputStream o = new ByteArrayOutputStream(); byte[] b = new byte[16384]; int n;
            while ((n = in.read(b)) > 0) { o.write(b, 0, n); if (o.size() > 4_000_000) break; }
            return o.toString("UTF-8");
        } finally { h.disconnect(); }
    }
}
