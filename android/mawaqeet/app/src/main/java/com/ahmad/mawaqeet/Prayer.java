package com.ahmad.mawaqeet;

/** Java port of assets/prayer.js (PrayTimes.org v2.3 algorithm) used to schedule notifications without the UI. */
final class Prayer {
    static final String[] KEYS = {"fajr", "sunrise", "dhuhr", "asr", "maghrib", "isha"};
    private Prayer() { }

    private static double sin(double d) { return Math.sin(Math.toRadians(d)); }
    private static double cos(double d) { return Math.cos(Math.toRadians(d)); }
    private static double tan(double d) { return Math.tan(Math.toRadians(d)); }
    private static double asin(double x) { return Math.toDegrees(Math.asin(x)); }
    private static double acos(double x) { return Math.toDegrees(Math.acos(x)); }
    private static double atan2(double y, double x) { return Math.toDegrees(Math.atan2(y, x)); }
    private static double acot(double x) { return Math.toDegrees(Math.atan(1 / x)); }
    private static double fix(double a, double b) { a = a - b * Math.floor(a / b); return a < 0 ? a + b : a; }

    static double julian(int y, int m, int d) {
        if (m <= 2) { y -= 1; m += 12; }
        double A = Math.floor(y / 100.0), B = 2 - A + Math.floor(A / 4);
        return Math.floor(365.25 * (y + 4716)) + Math.floor(30.6001 * (m + 1)) + d + B - 1524.5;
    }

    /** returns {decl, eqt} */
    private static double[] sun(double jd) {
        double D = jd - 2451545.0;
        double g = fix(357.529 + 0.98560028 * D, 360), q = fix(280.459 + 0.98564736 * D, 360);
        double L = fix(q + 1.915 * sin(g) + 0.020 * sin(2 * g), 360), e = 23.439 - 0.00000036 * D;
        double RA = atan2(cos(e) * sin(L), cos(L)) / 15;
        return new double[]{asin(sin(e) * sin(L)), q / 15 - fix(RA, 24)};
    }

    /**
     * @param fajrAngle twilight angle for Fajr
     * @param ishaAngle twilight angle for Isha, or 0 to use ishaMin minutes after Maghrib
     * @param asrFactor 1 (standard) or 2 (Hanafi)
     * @param adj minutes added per prayer in KEYS order (may be null)
     * @return epoch ms (UTC) per KEYS, rounded to the minute; Long.MIN_VALUE when undefined
     */
    static long[] day(int y, int m, int d, double lat, double lng, double fajrAngle, double ishaAngle, double ishaMin, int asrFactor, int[] adj) {
        final double jDate = julian(y, m, d) - lng / (15 * 24);
        double[] t = {5, 6, 12, 13, 18, 18}; // fajr sunrise dhuhr asr sunset isha
        for (int it = 0; it < 2; it++) {
            double[] k = new double[6];
            for (int i = 0; i < 6; i++) k[i] = t[i] / 24;
            t = new double[]{
                angleTime(jDate, lat, fajrAngle, k[0], true),
                angleTime(jDate, lat, 0.833, k[1], true),
                midDay(jDate, k[2]),
                asr(jDate, lat, asrFactor, k[3]),
                angleTime(jDate, lat, 0.833, k[4], false),
                ishaAngle > 0 ? angleTime(jDate, lat, ishaAngle, k[5], false) : 18};
        }
        double night = fix(t[1] - t[4], 24), portion = night / 2;
        if (Double.isNaN(t[0]) || fix(t[1] - t[0], 24) > portion) t[0] = t[1] - portion;
        if (ishaAngle > 0 && (Double.isNaN(t[5]) || fix(t[5] - t[4], 24) > portion)) t[5] = t[4] + portion;
        if (ishaAngle <= 0) t[5] = t[4] + ishaMin / 60.0;
        double[] h = {t[0], t[1], t[2], t[3], t[4], t[5]};
        long base = java.time.LocalDate.of(y, m, d).atStartOfDay(java.time.ZoneOffset.UTC).toInstant().toEpochMilli();
        long[] out = new long[6];
        for (int i = 0; i < 6; i++) {
            double hh = h[i] - lng / 15 + (adj == null ? 0 : adj[i]) / 60.0;
            out[i] = Double.isNaN(hh) ? Long.MIN_VALUE : Math.round((base + hh * 3600000.0) / 60000.0) * 60000L;
        }
        return out;
    }

    private static double midDay(double jDate, double t) { return fix(12 - sun(jDate + t)[1], 24); }

    private static double angleTime(double jDate, double lat, double angle, double t, boolean ccw) {
        double decl = sun(jDate + t)[0], noon = midDay(jDate, t);
        double x = acos((-sin(angle) - sin(decl) * sin(lat)) / (cos(decl) * cos(lat))) / 15;
        return noon + (ccw ? -x : x);
    }

    private static double asr(double jDate, double lat, int factor, double t) {
        double decl = sun(jDate + t)[0];
        return angleTime(jDate, lat, -acot(factor + tan(Math.abs(lat - decl))), t, false);
    }
}
