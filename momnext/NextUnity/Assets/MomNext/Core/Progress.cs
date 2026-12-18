// The deep study's progress loop (#8, #24, #29): sweets (حلوى) are a soft token earned from the family's goals, the daily
// gift, the daily restriction challenge and Mom's mood wheel. One sweet or two buys the "kiss Mom's hand" revive (never
// more than two), and each sweet earned in a run gives one spin of the mood wheel on the result screen. A RunWatch follows
// one run (endless or a stage) for the numbers the director does not keep: slipper hits, dodges up on the cars, metres on
// the roofs, the longest stretch without a coin or without a jump. Everything here is local, deterministic and free:
// no run ever costs anything to start (no energy, no lives).
using System;
using System.Globalization;

namespace MomNext.Core
{
    /// Follows one run for the goals and the daily challenge. Feed it every director event (Event) and one Sample a frame;
    /// Observe does both from the director's own event list (the tests and the headless runs).
    public sealed class RunWatch
    {
        public int SlipperHits, RoofDodges, BestCleanCoins;
        public double RoofMetres, NoCoinMetres, NoJumpMetres;
        int _cleanCoins, _lastCoins, _lastJumps; double _lastD, _noCoinFrom, _noJumpFrom; bool _started;

        public static bool OnRoof(EndlessDirector e) => e.Runner.Floor > RunRules.StepUp && e.Runner.Y >= e.Runner.Floor - 0.05f;

        /// One director event, split at the colon ("hit:Throw" is "hit", "Throw").
        public void Event(string kind, string arg, bool onRoof)
        {
            if (kind == "hit") { if (arg == "Throw") SlipperHits++; _cleanCoins = 0; }
            else if (kind == "perfect_dodge" && onRoof) RoofDodges++;
        }

        public void Sample(EndlessDirector e)
        {
            int jumps = e.Runner.Jumps + e.Runner.DoubleJumps;
            if (!_started) { _started = true; _lastD = _noCoinFrom = _noJumpFrom = e.Distance; _lastCoins = e.Coins; _lastJumps = jumps; return; }
            double d = e.Distance, step = Math.Max(0, d - _lastD);
            if (OnRoof(e)) RoofMetres += step;
            if (e.Coins > _lastCoins) { _cleanCoins += e.Coins - _lastCoins; BestCleanCoins = Math.Max(BestCleanCoins, _cleanCoins); _noCoinFrom = d; }
            if (jumps != _lastJumps) _noJumpFrom = d;
            NoCoinMetres = Math.Max(NoCoinMetres, d - _noCoinFrom);
            NoJumpMetres = Math.Max(NoJumpMetres, d - _noJumpFrom);
            _lastD = d; _lastCoins = e.Coins; _lastJumps = jumps;
        }

        public void Observe(EndlessDirector e)
        {
            bool roof = OnRoof(e);
            foreach (var ev in e.Events)
            {
                int c = ev.IndexOf(':');
                Event(c < 0 ? ev : ev.Substring(0, c), c < 0 ? "" : ev.Substring(c + 1), roof);
            }
            Sample(e);
        }
    }

    /// The jar of sweets and what the mood wheel left in it for later runs.
    public sealed class SweetJar
    {
        public const string Key = "momnext_sweets_v1";
        public const int Version = 1, Max = 99, MaxTokens = 9;
        public int Sweets, Earned, FreeRevives, HeadStarts, Forgiven, Spins;

        /// Adds sweets; with spins, each sweet earned also gives one spin of the wheel (up to MoodWheel.MaxSpins waiting).
        public void Add(int n, bool spins = true)
        {
            if (n <= 0) return;
            Sweets = Math.Min(Max, Sweets + n); Earned += n;
            if (spins) Spins = Math.Min(MoodWheel.MaxSpins, Spins + n);
        }

        public bool Spend(int n) { if (n <= 0 || Sweets < n) return false; Sweets -= n; return true; }

        public string Serialize() => string.Format(CultureInfo.InvariantCulture, "s{0};{1};{2};{3};{4};{5};{6}", Version, Sweets, Earned, FreeRevives, HeadStarts, Forgiven, Spins);

        public static SweetJar Parse(string s)
        {
            var j = new SweetJar();
            var p = (s ?? "").Split(';');
            if (p.Length != 7 || p[0] != "s" + Version) return j;
            var v = new int[6];
            for (int i = 0; i < 6; i++) if (!int.TryParse(p[i + 1], NumberStyles.Integer, CultureInfo.InvariantCulture, out v[i]) || v[i] < 0) return new SweetJar();
            j.Sweets = Math.Min(Max, v[0]); j.Earned = v[1]; j.FreeRevives = Math.Min(MaxTokens, v[2]); j.HeadStarts = Math.Min(MaxTokens, v[3]);
            j.Forgiven = Math.Min(MaxTokens, v[4]); j.Spins = Math.Min(MoodWheel.MaxSpins, v[5]);
            return j;
        }
    }

    /// «بوس إيد أمك»: the run's one second chance, paid with a free revive from the wheel, sweets or one rewarded ad.
    public static class SorryRevive
    {
        public const int PerRun = 1, MaxPrice = 2;
        /// One sweet, two after a long run; never more than two.
        public static int Price(int metres) => metres >= 1000 ? MaxPrice : 1;
        public static bool CanPay(SweetJar j, int price) => j != null && (j.FreeRevives > 0 || j.Sweets >= Math.Min(MaxPrice, price));
        /// Takes a free revive first, then sweets. False (and nothing taken) when the jar can't pay.
        public static bool Pay(SweetJar j, int price)
        {
            if (j == null) return false;
            if (j.FreeRevives > 0) { j.FreeRevives--; return true; }
            return j.Spend(Math.Max(1, Math.Min(MaxPrice, price)));
        }
    }

    public enum MoodPrize { Coins50, Coins120, Coins250, HeadStart, FreeRevive, Forgiven, Sweet }

    /// «دولاب مزاج الماما»: eight segments, spun once for each sweet earned in the run.
    public static class MoodWheel
    {
        public const int MaxSpins = 3, HeadStartGap = 15;
        public static readonly MoodPrize[] Segments = { MoodPrize.Coins50, MoodPrize.HeadStart, MoodPrize.Coins120, MoodPrize.FreeRevive, MoodPrize.Coins50, MoodPrize.Forgiven, MoodPrize.Coins250, MoodPrize.Sweet };
        static readonly int[] Weights = { 22, 14, 16, 10, 22, 8, 4, 4 };

        /// The segment for a uniform number u in [0, 1).
        public static int Pick(double u)
        {
            int total = 0; foreach (var w in Weights) total += w;
            double x = Math.Max(0, Math.Min(0.999999, u)) * total;
            for (int i = 0; i < Weights.Length; i++) { if (x < Weights[i]) return i; x -= Weights[i]; }
            return 0;
        }
        public static double Chance(int segment) { int total = 0; foreach (var w in Weights) total += w; return (double)Weights[segment] / total; }

        public static int CoinsOf(MoodPrize p) => p == MoodPrize.Coins50 ? 50 : p == MoodPrize.Coins120 ? 120 : p == MoodPrize.Coins250 ? 250 : 0;
        public static string Key(MoodPrize p) => "mood_" + p.ToString().ToLowerInvariant();

        /// Pays one spin's prize. Coins go to the wallet now; the rest waits in the jar for a later run.
        public static void Grant(MoodPrize p, EndlessProgress wallet, SweetJar jar)
        {
            int c = CoinsOf(p);
            if (c > 0) { if (wallet != null) wallet.BankedCoins += c; return; }
            if (jar == null) return;
            switch (p)
            {
                case MoodPrize.HeadStart: jar.HeadStarts = Math.Min(SweetJar.MaxTokens, jar.HeadStarts + 1); break;
                case MoodPrize.FreeRevive: jar.FreeRevives = Math.Min(SweetJar.MaxTokens, jar.FreeRevives + 1); break;
                case MoodPrize.Forgiven: jar.Forgiven = Math.Min(SweetJar.MaxTokens, jar.Forgiven + 1); break;
                case MoodPrize.Sweet: jar.Add(1, false); break;
            }
        }

        /// Spends one waiting spin; returns the segment, or -1 when no spin is waiting.
        public static int Spin(SweetJar jar, EndlessProgress wallet, double u)
        {
            if (jar == null || jar.Spins <= 0) return -1;
            jar.Spins--;
            int s = Pick(u); Grant(Segments[s], wallet, jar);
            return s;
        }

        /// The head start: Mom further back and the shawarma pull from the first step.
        public static void ApplyHeadStart(EndlessDirector e)
        {
            e.Gap = Math.Min(RunRules.MaxGap, e.Gap + HeadStartGap);
            e.StartWith(Stash.Magnet);
        }
    }

    public enum ChallengeKind { RoofMetres, NoCoinMetres, NoJumpMetres }

    /// One restriction challenge a day (deep study #29): run on the roofs and the buses, go without coins, go without
    /// jumping. The roof metres add up over the day's runs; the other two must be one stretch of one run.
    public sealed class DailyChallenge
    {
        public const string Key = "momnext_challenge_v1";
        public const int Version = 1, Coins = 150, Sweets = 1;
        public int Day = -1, Progress; public bool Paid;

        public static ChallengeKind KindFor(int day) => (ChallengeKind)(((day % 3) + 3) % 3);
        public static int Target(ChallengeKind k) => k == ChallengeKind.RoofMetres ? 500 : k == ChallengeKind.NoCoinMetres ? 300 : 150;
        public static string TextKey(ChallengeKind k) => k == ChallengeKind.RoofMetres ? "chal_roofs" : k == ChallengeKind.NoCoinMetres ? "chal_nocoin" : "chal_nojump";
        public ChallengeKind Kind => KindFor(Day);

        /// Starts a new day's challenge when the day changes.
        public void Roll(int today) { if (today == Day) return; Day = today; Progress = 0; Paid = false; }

        public static int ValueOf(ChallengeKind k, RunWatch w)
        {
            if (w == null) return 0;
            double v = k == ChallengeKind.RoofMetres ? w.RoofMetres : k == ChallengeKind.NoCoinMetres ? w.NoCoinMetres : w.NoJumpMetres;
            return (int)Math.Floor(v + 1e-6);
        }

        /// Adds a finished run; pays the coins and a sweet the first time today's target is reached. Returns true then.
        public bool Apply(int today, RunWatch w, EndlessProgress wallet, SweetJar jar)
        {
            Roll(today);
            if (Paid) return false;
            var k = Kind; int v = ValueOf(k, w), t = Target(k);
            Progress = Math.Min(t, k == ChallengeKind.RoofMetres ? Progress + v : Math.Max(Progress, v));
            if (Progress < t) return false;
            Paid = true;
            if (wallet != null) wallet.BankedCoins += Coins;
            jar?.Add(Sweets);
            return true;
        }

        public string Serialize() => string.Format(CultureInfo.InvariantCulture, "c{0};{1};{2};{3}", Version, Day, Progress, Paid ? 1 : 0);

        public static DailyChallenge Parse(string s)
        {
            var c = new DailyChallenge();
            var p = (s ?? "").Split(';');
            if (p.Length != 4 || p[0] != "c" + Version) return c;
            if (!int.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var day) || !int.TryParse(p[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var pr)) return c;
            c.Day = day; c.Progress = Math.Max(0, pr); c.Paid = p[3] == "1";
            return c;
        }
    }

    /// Sweets from the seven-day gift: one a day, three on the seventh.
    public static class GiftSweets
    {
        public static int For(int calendarDay) => calendarDay >= DailyGift.Days ? 3 : 1;
    }

    /// How an upgrade looks at each level (deep study #14): five pips, and a name and colour that change at levels 1, 3
    /// and 5 (bronze, silver, gold), so a bought level is something the player sees.
    public static class UpgradeLook
    {
        public static int Tier(int level) => level <= 0 ? 0 : level <= 2 ? 1 : level <= 4 ? 2 : 3;
        /// UiText key of the upgrade's name at this level: "upl_none" before the first level, else "upl_magnet_2" and so on.
        public static string NameKey(string id, int level) => Tier(level) == 0 ? "upl_none" : "upl_" + id + "_" + Tier(level);
        public static readonly uint[] TierColours = { 0xB8B0A8u, 0xCD7F32u, 0xC0C7D0u, 0xF2C14Eu };
        public static uint Colour(int level) => TierColours[Tier(level)];
        /// The pips filled at this level, out of Economy.UpgradeMax.
        public static bool[] Pips(int level)
        {
            var p = new bool[Economy.UpgradeMax];
            for (int i = 0; i < p.Length; i++) p[i] = i < level;
            return p;
        }
    }
}
