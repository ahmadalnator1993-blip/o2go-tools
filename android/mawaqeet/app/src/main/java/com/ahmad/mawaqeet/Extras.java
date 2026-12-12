package com.ahmad.mawaqeet;

import android.Manifest;
import android.app.AlarmManager;
import android.content.Context;
import android.content.Intent;
import android.content.pm.PackageManager;
import android.location.Location;
import android.location.LocationManager;
import android.net.Uri;
import android.os.Build;
import android.os.CancellationSignal;
import android.os.Handler;
import android.os.Looper;
import android.provider.Settings;
import android.webkit.JavascriptInterface;

import org.json.JSONObject;

/** window.AppX for Mawaqeet: approximate location (only when the user taps "Use my location") and prayer notifications. */
class Extras {
    static final int REQ_LOC = 41, REQ_NOTIF = 42;
    final MainActivity a;
    private boolean locating = false;

    Extras(MainActivity a) { this.a = a; }

    void onPermissions(int code, String[] p, int[] r) {
        if (code == REQ_LOC) {
            if (hasLoc()) fetchLocation();
            else { locating = false; a.js("window.onLocation && onLocation({ok:false,err:'denied'})"); }
        } else if (code == REQ_NOTIF) {
            a.js("window.onNotifPerm && onNotifPerm(" + notifAllowed() + ")");
        }
    }

    private boolean hasLoc() {
        return a.checkSelfPermission(Manifest.permission.ACCESS_COARSE_LOCATION) == PackageManager.PERMISSION_GRANTED;
    }

    @JavascriptInterface public void locate() {
        a.runOnUiThread(() -> {
            if (locating) return;
            locating = true;
            if (hasLoc()) fetchLocation();
            else a.requestPermissions(new String[]{Manifest.permission.ACCESS_COARSE_LOCATION}, REQ_LOC);
        });
    }

    @SuppressWarnings({"MissingPermission", "deprecation"})
    private void fetchLocation() {
        LocationManager lm = (LocationManager) a.getSystemService(Context.LOCATION_SERVICE);
        if (lm == null) { done(null, "unavailable"); return; }
        String provider = null;
        if (Build.VERSION.SDK_INT >= 31 && lm.hasProvider(LocationManager.FUSED_PROVIDER) && lm.isProviderEnabled(LocationManager.FUSED_PROVIDER)) provider = LocationManager.FUSED_PROVIDER;
        else if (lm.isProviderEnabled(LocationManager.NETWORK_PROVIDER)) provider = LocationManager.NETWORK_PROVIDER;
        else if (lm.isProviderEnabled(LocationManager.GPS_PROVIDER)) provider = LocationManager.GPS_PROVIDER;
        Location best = null;
        try {
            for (String pr : lm.getProviders(true)) {
                Location l = lm.getLastKnownLocation(pr);
                if (l != null && (best == null || l.getTime() > best.getTime())) best = l;
            }
        } catch (Exception ignored) { }
        if (best != null && System.currentTimeMillis() - best.getTime() < 6 * 3600 * 1000L) { done(best, null); return; }
        if (provider == null) { done(best, best == null ? "off" : null); return; }
        final Location fallback = best;
        final Handler h = new Handler(Looper.getMainLooper());
        final boolean[] finished = {false};
        final CancellationSignal cancel = new CancellationSignal();
        h.postDelayed(() -> { if (!finished[0]) { finished[0] = true; cancel.cancel(); done(fallback, fallback == null ? "timeout" : null); } }, 20000);
        try {
            if (Build.VERSION.SDK_INT >= 30) {
                lm.getCurrentLocation(provider, cancel, a.getMainExecutor(), l -> {
                    if (finished[0]) return;
                    finished[0] = true;
                    done(l != null ? l : fallback, l == null && fallback == null ? "timeout" : null);
                });
            } else {
                lm.requestSingleUpdate(provider, l -> { if (!finished[0]) { finished[0] = true; done(l, null); } }, Looper.getMainLooper());
            }
        } catch (Exception e) { finished[0] = true; done(fallback, fallback == null ? "unavailable" : null); }
    }

    private void done(Location l, String err) {
        locating = false;
        try {
            JSONObject o = new JSONObject();
            if (l != null) { o.put("ok", true); o.put("lat", l.getLatitude()); o.put("lng", l.getLongitude()); }
            else { o.put("ok", false); o.put("err", err == null ? "unavailable" : err); }
            a.js("window.onLocation && onLocation(" + o + ")");
        } catch (Exception ignored) { }
    }

    @JavascriptInterface public void openLocationSettings() {
        a.runOnUiThread(() -> { try { a.startActivity(new Intent(Settings.ACTION_LOCATION_SOURCE_SETTINGS)); } catch (Exception ignored) { } });
    }

    /* ---------------- notifications ---------------- */
    @JavascriptInterface public boolean notifAllowed() {
        return Build.VERSION.SDK_INT < 33 || a.checkSelfPermission(Manifest.permission.POST_NOTIFICATIONS) == PackageManager.PERMISSION_GRANTED;
    }
    @JavascriptInterface public void askNotif() {
        a.runOnUiThread(() -> {
            if (Build.VERSION.SDK_INT >= 33 && !notifAllowed()) a.requestPermissions(new String[]{Manifest.permission.POST_NOTIFICATIONS}, REQ_NOTIF);
            else a.js("window.onNotifPerm && onNotifPerm(" + notifAllowed() + ")");
        });
    }
    @JavascriptInterface public boolean exactAllowed() {
        if (Build.VERSION.SDK_INT < 31) return true;
        AlarmManager am = (AlarmManager) a.getSystemService(Context.ALARM_SERVICE);
        return am != null && am.canScheduleExactAlarms();
    }
    @JavascriptInterface public void openExactSettings() {
        a.runOnUiThread(() -> {
            try {
                if (Build.VERSION.SDK_INT >= 31)
                    a.startActivity(new Intent(Settings.ACTION_REQUEST_SCHEDULE_EXACT_ALARM, Uri.parse("package:" + a.getPackageName())));
            } catch (Exception ignored) { }
        });
    }
    @JavascriptInterface public void setAlarms(String json) {
        Alarms.ensureChannel(a, a.getString(R.string.channel_name));
        Alarms.save(a, json);
    }
}
