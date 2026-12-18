// When the one forced ad (an interstitial) may show: once every 3 finished runs, never on the player's first day of play,
// never for a player who bought no_ads, and never right after the player chose to watch a rewarded ad (a player who
// watches rewarded ads already pays the game with them, so the count starts over). Pure and deterministic; the day is
// passed in so tests can move the clock.
using System;
using System.Globalization;

namespace MomNext.Core
{
    public sealed class AdPacer
    {
        public const string Key = "momnext.adpacer";
        public const int Every = 3;
        static readonly DateTime Day0 = new DateTime(2026, 1, 1);

        public int FirstDay = int.MinValue;   // the local day of the first finished run
        public int Runs;                      // finished runs counted since the last forced ad (first day not counted)
        /// Set by RunEnded: the skippable "bonus" rewarded interstitial may be offered on leaving this run's result screen.
        /// It comes on the first run after a forced ad (Runs == 1), so a player sees at most one full-screen ad in three runs
        /// that he didn't ask for, plus one he can skip; never on the first day, after no_ads or a watched rewarded ad.
        public bool BonusDue;

        public static int DayOf(DateTime local) => (int)Math.Floor((local.Date - Day0).TotalDays);

        /// Counts one finished run and says whether the forced ad is due now. watchedRewarded: the player watched a
        /// rewarded ad during this run or on its result screen.
        public bool RunEnded(int today, bool noAds, bool watchedRewarded)
        {
            BonusDue = false;
            if (FirstDay == int.MinValue) FirstDay = today;
            if (noAds || today <= FirstDay) return false;
            if (watchedRewarded) { Runs = 0; return false; }
            Runs++;
            if (Runs < Every) { BonusDue = Runs == 1; return false; }
            Runs = 0;
            return true;
        }

        /// The player's first day of play (no forced ads yet): no finished run counted, or today is that day.
        public bool IsFirstDay(int today) => FirstDay == int.MinValue || today <= FirstDay;

        public string Serialize() => "p1;" + FirstDay.ToString(CultureInfo.InvariantCulture) + ";" + Runs.ToString(CultureInfo.InvariantCulture);

        public static AdPacer Parse(string s)
        {
            var p = new AdPacer();
            if (string.IsNullOrEmpty(s)) return p;
            var f = s.Split(';');
            if (f.Length < 3 || f[0] != "p1") return p;
            if (int.TryParse(f[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var d)) p.FirstDay = d;
            if (int.TryParse(f[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var r)) p.Runs = Math.Max(0, Math.Min(r, Every));
            return p;
        }
    }

    /// When the app-open ad may show: when the player comes back after at least MinAwaySeconds (or at a cold start), not
    /// within GapSeconds of the last one, never on the first day, after no_ads or while a run or another ad is going.
    public sealed class AppOpenPacer
    {
        public const double MinAwaySeconds = 30, GapSeconds = 240;
        public double Last = double.NegativeInfinity;

        public bool Due(double now, double away, bool cold, bool firstDay, bool noAds, bool busy)
        {
            if (noAds || firstDay || busy) return false;
            if (!cold && away < MinAwaySeconds) return false;
            return now - Last >= GapSeconds;
        }

        public void Shown(double now) => Last = now;
    }
}
