package com.techevo.runfromyourmom;

import android.content.Context;
import android.os.Bundle;
import android.util.Log;

import com.google.firebase.FirebaseApp;
import com.google.firebase.analytics.FirebaseAnalytics;

import org.json.JSONObject;

import java.util.Iterator;

/**
 * Game events (run_start, run_end, ad_reward, purchase, pass_claim, ...).
 * They go to Firebase Analytics once app/google-services.json is added; until then only to the debug log.
 */
final class Analytics {
    private Analytics() { }
    static void log(Context ctx, String name, String json) {
        if (BuildConfig.DEBUG) Log.d("RunMomAnalytics", name + " " + json);
        try {
            if (FirebaseApp.getApps(ctx).isEmpty()) return;
            Bundle b = new Bundle();
            JSONObject o = new JSONObject(json == null || json.isEmpty() ? "{}" : json);
            for (Iterator<String> it = o.keys(); it.hasNext(); ) {
                String k = it.next(); Object v = o.get(k);
                if (v instanceof Number) { Number n = (Number) v; if (n.doubleValue() == Math.rint(n.doubleValue())) b.putLong(k, n.longValue()); else b.putDouble(k, n.doubleValue()); }
                else b.putString(k, String.valueOf(v));
            }
            FirebaseAnalytics.getInstance(ctx).logEvent(name, b);
        } catch (Throwable ignored) { }
    }
}
