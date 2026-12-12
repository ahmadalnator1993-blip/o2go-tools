package com.ahmad.mawaqeet;

import android.app.AlarmManager;
import android.app.NotificationChannel;
import android.app.NotificationManager;
import android.app.PendingIntent;
import android.content.BroadcastReceiver;
import android.content.Context;
import android.content.Intent;
import android.content.SharedPreferences;
import android.os.Build;

import org.json.JSONObject;

import java.time.LocalDate;
import java.time.ZoneId;

/**
 * Prayer notifications: only the next enabled prayer is scheduled; when it fires, the following one is scheduled.
 * Settings JSON (saved by the page via AppX.setAlarms):
 * {lat,lng,tz,fajr,isha,ishaMin,ramadanIshaMin,asr,adj:{fajr..isha},on:{fajr..isha},names:{..},title,body}
 */
final class Alarms {
    static final String PREFS = "alarms", CHANNEL = "prayer_times";
    private Alarms() { }

    static void save(Context c, String json) {
        c.getSharedPreferences(PREFS, Context.MODE_PRIVATE).edit().putString("cfg", json).apply();
        schedule(c);
    }

    static void schedule(Context c) {
        AlarmManager am = (AlarmManager) c.getSystemService(Context.ALARM_SERVICE);
        PendingIntent pi = PendingIntent.getBroadcast(c, 1, new Intent(c, Fire.class), PendingIntent.FLAG_UPDATE_CURRENT | PendingIntent.FLAG_IMMUTABLE);
        am.cancel(pi);
        SharedPreferences sp = c.getSharedPreferences(PREFS, Context.MODE_PRIVATE);
        try {
            JSONObject o = new JSONObject(sp.getString("cfg", "{}"));
            JSONObject on = o.optJSONObject("on");
            if (on == null || !o.has("lat")) return;
            ZoneId zone;
            try { String tz = o.optString("tz", ""); zone = tz.isEmpty() ? ZoneId.systemDefault() : ZoneId.of(tz); }
            catch (Exception e) { zone = ZoneId.systemDefault(); }
            JSONObject adjO = o.optJSONObject("adj");
            int[] adj = new int[6];
            for (int i = 0; i < 6; i++) adj[i] = adjO == null ? 0 : adjO.optInt(Prayer.KEYS[i], 0);
            long now = System.currentTimeMillis();
            LocalDate today = LocalDate.now(zone);
            for (int dd = -1; dd < 3; dd++) {
                LocalDate d = today.plusDays(dd);
                double ishaMin = o.optDouble("ishaMin", 90);
                if (o.has("ramadanIshaMin") && isRamadan(d, o.optInt("hijriAdj", 0))) ishaMin = o.optDouble("ramadanIshaMin", ishaMin);
                long[] t = Prayer.day(d.getYear(), d.getMonthValue(), d.getDayOfMonth(), o.getDouble("lat"), o.getDouble("lng"),
                    o.getDouble("fajr"), o.optDouble("isha", 0), ishaMin, o.optInt("asr", 1), adj);
                for (int i = 0; i < 6; i++) {
                    String k = Prayer.KEYS[i];
                    if (!on.optBoolean(k, false) || t[i] == Long.MIN_VALUE || t[i] <= now + 5000) continue;
                    JSONObject names = o.optJSONObject("names");
                    String name = names == null ? k : names.optString(k, k);
                    Intent it = new Intent(c, Fire.class)
                        .putExtra("title", o.optString("title", "%s").replace("%s", name))
                        .putExtra("body", o.optString("body", ""))
                        .putExtra("at", t[i]);
                    pi = PendingIntent.getBroadcast(c, 1, it, PendingIntent.FLAG_UPDATE_CURRENT | PendingIntent.FLAG_IMMUTABLE);
                    if (Build.VERSION.SDK_INT >= 31 && !am.canScheduleExactAlarms()) am.setAndAllowWhileIdle(AlarmManager.RTC_WAKEUP, t[i], pi);
                    else am.setExactAndAllowWhileIdle(AlarmManager.RTC_WAKEUP, t[i], pi);
                    return;
                }
            }
        } catch (Exception ignored) { }
    }

    static boolean isRamadan(LocalDate d, int hijriAdj) {
        try {
            android.icu.util.IslamicCalendar cal = new android.icu.util.IslamicCalendar();
            cal.setCalculationType(android.icu.util.IslamicCalendar.CalculationType.ISLAMIC_UMALQURA);
            cal.setTimeInMillis(d.plusDays(hijriAdj).atTime(12, 0).atZone(ZoneId.of("UTC")).toInstant().toEpochMilli());
            return cal.get(android.icu.util.IslamicCalendar.MONTH) == 8; // 0-based: Ramadan = 9th month
        } catch (Throwable e) { return false; }
    }

    static void ensureChannel(Context c, String name) {
        NotificationManager nm = c.getSystemService(NotificationManager.class);
        if (nm != null && nm.getNotificationChannel(CHANNEL) == null) {
            NotificationChannel ch = new NotificationChannel(CHANNEL, name, NotificationManager.IMPORTANCE_HIGH);
            nm.createNotificationChannel(ch);
        }
    }

    /** Alarm fired: show the notification, then schedule the next prayer. */
    public static class Fire extends BroadcastReceiver {
        @Override public void onReceive(Context c, Intent i) {
            long at = i.getLongExtra("at", 0);
            if (Math.abs(System.currentTimeMillis() - at) < 30 * 60 * 1000L) {
                ensureChannel(c, c.getString(R.string.channel_name));
                NotificationManager nm = c.getSystemService(NotificationManager.class);
                Intent open = new Intent(c, MainActivity.class).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK | Intent.FLAG_ACTIVITY_CLEAR_TOP);
                PendingIntent pi = PendingIntent.getActivity(c, 0, open, PendingIntent.FLAG_IMMUTABLE);
                android.app.Notification n = new android.app.Notification.Builder(c, CHANNEL)
                    .setSmallIcon(R.drawable.ic_stat)
                    .setContentTitle(i.getStringExtra("title"))
                    .setContentText(i.getStringExtra("body"))
                    .setContentIntent(pi).setAutoCancel(true)
                    .setCategory(android.app.Notification.CATEGORY_REMINDER)
                    .build();
                try { if (nm != null) nm.notify(7, n); } catch (SecurityException ignored) { }
            }
            schedule(c);
        }
    }

    /** Re-schedule after reboot, app update or time / timezone change. */
    public static class Boot extends BroadcastReceiver {
        @Override public void onReceive(Context c, Intent i) { schedule(c); }
    }
}
