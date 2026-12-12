package com.techevo.tintharbor;

import android.content.Context;
import android.util.Log;

/**
 * Game events (level_start, level_win, level_lose, power_used, wheel_spin, share, ...).
 * For now they only go to the log. To send them to Firebase Analytics: follow store/firebase-setup.md,
 * then replace the body of log() with FirebaseAnalytics.getInstance(ctx).logEvent(name, bundle).
 */
final class Analytics {
    private Analytics() { }
    static void log(Context ctx, String name, String json) {
        if (BuildConfig.DEBUG) Log.d("TintAnalytics", name + " " + json);
    }
}
