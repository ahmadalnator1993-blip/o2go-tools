/* Prayer-time astronomy (after the public PrayTimes.org v2.3 algorithm, by Hamid Zarrabi-Zadeh, LGPL).
   computeDay(y, m, d, lat, lng, p) -> { fajr, sunrise, dhuhr, asr, maghrib, isha } as UTC epoch ms
   p = { fajr: angle, isha: angle | null, ishaMin: minutes after maghrib | null, asr: 1|2, adj: {fajr:min,...} } */
(function (g) {
  'use strict';
  var D2R = Math.PI / 180;
  function sin(d) { return Math.sin(d * D2R); }
  function cos(d) { return Math.cos(d * D2R); }
  function tan(d) { return Math.tan(d * D2R); }
  function asin(x) { return Math.asin(x) / D2R; }
  function acos(x) { return Math.acos(x) / D2R; }
  function atan2(y, x) { return Math.atan2(y, x) / D2R; }
  function acot(x) { return Math.atan(1 / x) / D2R; }
  function fix(a, b) { a = a - b * Math.floor(a / b); return a < 0 ? a + b : a; }

  var METHODS = {
    umm_al_qura: { fajr: 18.5, ishaMin: 90, ramadanIshaMin: 120 },
    mwl: { fajr: 18, isha: 17 },
    egypt: { fajr: 19.5, isha: 17.5 },
    karachi: { fajr: 18, isha: 18 },
    isna: { fajr: 15, isha: 15 },
    kuwait: { fajr: 18, isha: 17.5 },
    qatar: { fajr: 18, ishaMin: 90 }
  };

  function julian(y, m, d) {
    if (m <= 2) { y -= 1; m += 12; }
    var A = Math.floor(y / 100), B = 2 - A + Math.floor(A / 4);
    return Math.floor(365.25 * (y + 4716)) + Math.floor(30.6001 * (m + 1)) + d + B - 1524.5;
  }

  function sunPosition(jd) {
    var D = jd - 2451545.0;
    var gg = fix(357.529 + 0.98560028 * D, 360);
    var q = fix(280.459 + 0.98564736 * D, 360);
    var L = fix(q + 1.915 * sin(gg) + 0.020 * sin(2 * gg), 360);
    var e = 23.439 - 0.00000036 * D;
    var RA = atan2(cos(e) * sin(L), cos(L)) / 15;
    return { decl: asin(sin(e) * sin(L)), eqt: q / 15 - fix(RA, 24) };
  }

  function computeDay(y, m, d, lat, lng, p) {
    var jDate = julian(y, m, d) - lng / (15 * 24);
    function midDay(t) { return fix(12 - sunPosition(jDate + t).eqt, 24); }
    function sunAngleTime(angle, t, ccw) {
      var decl = sunPosition(jDate + t).decl, noon = midDay(t);
      var x = acos((-sin(angle) - sin(decl) * sin(lat)) / (cos(decl) * cos(lat))) / 15;
      return noon + (ccw ? -x : x);
    }
    function asrTime(factor, t) {
      var decl = sunPosition(jDate + t).decl;
      return sunAngleTime(-acot(factor + tan(Math.abs(lat - decl))), t);
    }
    var t = { fajr: 5, sunrise: 6, dhuhr: 12, asr: 13, sunset: 18, isha: 18 };
    for (var i = 0; i < 2; i++) {
      var k = {}; for (var n in t) k[n] = t[n] / 24;
      t = {
        fajr: sunAngleTime(p.fajr, k.fajr, true),
        sunrise: sunAngleTime(0.833, k.sunrise, true),
        dhuhr: midDay(k.dhuhr),
        asr: asrTime(p.asr || 1, k.asr),
        sunset: sunAngleTime(0.833, k.sunset),
        isha: p.isha ? sunAngleTime(p.isha, k.isha) : 18
      };
    }
    // high latitudes: "middle of the night" rule when twilight never ends / starts
    var night = fix(t.sunrise - t.sunset, 24), portion = night / 2;
    if (isNaN(t.fajr) || fix(t.sunrise - t.fajr, 24) > portion) t.fajr = t.sunrise - portion;
    if (p.isha && (isNaN(t.isha) || fix(t.isha - t.sunset, 24) > portion)) t.isha = t.sunset + portion;
    var maghrib = t.sunset;
    if (!p.isha) t.isha = maghrib + (p.ishaMin || 90) / 60;
    var out = { fajr: t.fajr, sunrise: t.sunrise, dhuhr: t.dhuhr, asr: t.asr, maghrib: maghrib, isha: t.isha };
    var base = Date.UTC(y, m - 1, d), adj = p.adj || {};
    for (var key in out) {
      var h = out[key] - lng / 15 + (adj[key] || 0) / 60;
      // round to the nearest minute
      out[key] = isNaN(h) ? NaN : Math.round((base + h * 3600000) / 60000) * 60000;
    }
    return out;
  }

  /** Qibla bearing (degrees from true north) */
  function qibla(lat, lng) {
    var kLat = 21.4225, kLng = 39.8262;
    return fix(atan2(sin(kLng - lng), cos(lat) * tan(kLat) - sin(lat) * cos(kLng - lng)), 360);
  }

  g.PrayerCalc = { METHODS: METHODS, computeDay: computeDay, qibla: qibla };
  if (typeof module !== 'undefined') module.exports = g.PrayerCalc;
})(typeof window !== 'undefined' ? window : globalThis);
