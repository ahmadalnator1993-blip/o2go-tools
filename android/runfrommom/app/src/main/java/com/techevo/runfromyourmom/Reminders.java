package com.techevo.runfromyourmom;

import android.app.AlarmManager;
import android.app.NotificationChannel;
import android.app.NotificationManager;
import android.app.PendingIntent;
import android.content.BroadcastReceiver;
import android.content.Context;
import android.content.Intent;
import android.content.SharedPreferences;
import android.os.Build;

import androidx.core.app.NotificationCompat;
import androidx.core.app.NotificationManagerCompat;

import org.json.JSONArray;

import java.util.Calendar;

/** One gentle daily reminder at about 7 PM local time, with a rotating message sent from the game. */
public class Reminders extends BroadcastReceiver {
    static final String CH = "daily";
    static final String PREF = "reminders";

    static void schedule(Context ctx, String jsonMsgs) {
        SharedPreferences p = ctx.getSharedPreferences(PREF, Context.MODE_PRIVATE);
        if (jsonMsgs != null && jsonMsgs.length() > 2) p.edit().putString("msgs", jsonMsgs).apply();
        AlarmManager am = (AlarmManager) ctx.getSystemService(Context.ALARM_SERVICE);
        if (am == null) return;
        Calendar c = Calendar.getInstance();
        c.set(Calendar.HOUR_OF_DAY, 19); c.set(Calendar.MINUTE, 0); c.set(Calendar.SECOND, 0);
        // Not on the same day the player already played.
        c.add(Calendar.DAY_OF_YEAR, 1);
        am.cancel(pi(ctx));
        am.setInexactRepeating(AlarmManager.RTC, c.getTimeInMillis(), AlarmManager.INTERVAL_DAY, pi(ctx));
        p.edit().putBoolean("on", true).apply();
    }

    private static PendingIntent pi(Context ctx) {
        Intent i = new Intent(ctx, Reminders.class).setAction("com.techevo.runfromyourmom.REMIND");
        return PendingIntent.getBroadcast(ctx, 7, i, PendingIntent.FLAG_UPDATE_CURRENT | PendingIntent.FLAG_IMMUTABLE);
    }

    @Override public void onReceive(Context ctx, Intent intent) {
        SharedPreferences p = ctx.getSharedPreferences(PREF, Context.MODE_PRIVATE);
        String a = intent.getAction();
        if (Intent.ACTION_BOOT_COMPLETED.equals(a) || Intent.ACTION_MY_PACKAGE_REPLACED.equals(a)) {
            if (p.getBoolean("on", false)) schedule(ctx, null);
            return;
        }
        String msg = ctx.getString(R.string.app_name);
        try {
            JSONArray arr = new JSONArray(p.getString("msgs", "[]"));
            if (arr.length() > 0) { int n = p.getInt("n", 0); msg = arr.getString(n % arr.length()); p.edit().putInt("n", n + 1).apply(); }
        } catch (Exception ignored) { }
        NotificationManager nm = (NotificationManager) ctx.getSystemService(Context.NOTIFICATION_SERVICE);
        if (nm == null) return;
        if (Build.VERSION.SDK_INT >= 26 && nm.getNotificationChannel(CH) == null)
            nm.createNotificationChannel(new NotificationChannel(CH, ctx.getString(R.string.ch_daily), NotificationManager.IMPORTANCE_DEFAULT));
        Intent open = new Intent(ctx, MainActivity.class).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK | Intent.FLAG_ACTIVITY_CLEAR_TOP);
        PendingIntent tap = PendingIntent.getActivity(ctx, 8, open, PendingIntent.FLAG_UPDATE_CURRENT | PendingIntent.FLAG_IMMUTABLE);
        NotificationCompat.Builder b = new NotificationCompat.Builder(ctx, CH)
            .setSmallIcon(R.drawable.ic_notify).setContentTitle(ctx.getString(R.string.app_name)).setContentText(msg)
            .setStyle(new NotificationCompat.BigTextStyle().bigText(msg)).setContentIntent(tap).setAutoCancel(true);
        try { if (NotificationManagerCompat.from(ctx).areNotificationsEnabled()) NotificationManagerCompat.from(ctx).notify(1, b.build()); }
        catch (SecurityException ignored) { }
    }
}
