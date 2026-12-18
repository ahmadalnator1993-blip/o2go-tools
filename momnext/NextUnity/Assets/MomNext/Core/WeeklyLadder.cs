// The weekly "street legends" board: eight people of the neighbourhood (the game's own cast, named as such, never shown as
// other players) each hold a distance for the week; passing one in any endless run pays coins once that week. The targets
// move a little every week (seeded by the week number, the same on every phone) and the board is local: nothing is sent.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace MomNext.Core
{
    public sealed class Rival
    {
        public int Index; public string Cast, NameKey; public int Metres, Coins;
    }

    public sealed class WeeklyLadder
    {
        public const string Key = "momnext.ladder";
        public const int Count = 8;
        static readonly string[] CastIds = { "pet_cat", "grandma", "neighbor", "kaak_seller", "uncle", "aunt", "dad", "mom" };
        static readonly int[] Base = { 250, 450, 700, 1000, 1400, 1900, 2600, 3500 };
        static readonly DateTime Monday0 = new DateTime(2026, 1, 5, 0, 0, 0, DateTimeKind.Utc);

        public int Week = int.MinValue, Best, Beaten;
        public bool Doubled;   // the week's prizes were doubled once with a rewarded ad

        public static int WeekOf(DateTime utc) => (int)Math.Floor((utc - Monday0).TotalDays / 7.0);
        public static int ThisWeek() => WeekOf(DateTime.UtcNow);

        /// The eight targets of a week, always rising, each within about 12% of its base and rounded to 10 m.
        public static Rival[] For(int week)
        {
            var r = new Rival[Count];
            uint h = 2166136261u ^ (uint)(week * 7919 + 0x4C4144);
            int last = 0;
            for (int i = 0; i < Count; i++)
            {
                h ^= h << 13; h ^= h >> 17; h ^= h << 5; if (h == 0) h = 1;
                double f = .88 + .24 * ((h & 0xFFFF) / 65535.0);
                int m = (int)Math.Round(Base[i] * f / 10.0) * 10;
                if (m <= last) m = last + 50;
                last = m;
                r[i] = new Rival { Index = i, Cast = CastIds[i], NameKey = "ladder_r" + i, Metres = m, Coins = 40 + 30 * i };
            }
            return r;
        }

        public Rival[] Rivals => For(Week);

        /// A new week starts the board over.
        public void Roll(int week) { if (week != Week) { Week = week; Best = 0; Beaten = 0; Doubled = false; } }

        /// Coins paid by the neighbours passed so far this week.
        public int EarnedCoins { get { int c = 0; var rs = Rivals; for (int i = 0; i < Beaten; i++) c += rs[i].Coins; return c; } }
        public bool CanDouble => Beaten > 0 && !Doubled;

        /// Records a run's distance; returns the rivals passed for the first time this week (each paid once).
        public List<Rival> Apply(int metres, int week)
        {
            Roll(week);
            var won = new List<Rival>();
            if (metres > Best) Best = metres;
            var rs = Rivals;
            while (Beaten < Count && rs[Beaten].Metres <= Best) won.Add(rs[Beaten++]);
            return won;
        }

        /// Simple anti-cheat (idea 40): a distance this board takes must fit the run that made it. The street's distance is a
        /// closed-form function of the run's clock, which never runs faster than its ticks and never above RunRules.MaxSpeed,
        /// so a run of `ticks` cannot cover more than MaxSpeed * ticks / 120 metres (plus a metre of rounding). A top speed
        /// above MaxSpeed is just as impossible.
        public static bool Plausible(int metres, int ticks, float topSpeed)
        {
            if (metres < 0 || ticks < 0) return false;
            if (metres == 0) return true;
            if (float.IsNaN(topSpeed) || topSpeed > RunRules.MaxSpeed + .01f) return false;
            return metres <= Math.Ceiling(RunRules.MaxSpeed * (ticks / 120.0)) + 1;
        }

        /// Apply, but only for a plausible run: an impossible one changes nothing and wins nothing.
        public List<Rival> ApplyChecked(int metres, int ticks, float topSpeed, int week)
        {
            if (!Plausible(metres, ticks, topSpeed)) { Roll(week); return new List<Rival>(); }
            return Apply(metres, week);
        }

        /// Place on the board this week, 1 = top, out of Count + 1.
        public int Rank { get { int n = 1; foreach (var r in Rivals) if (r.Metres > Best) n++; return n; } }

        public string Serialize() => string.Format(CultureInfo.InvariantCulture, "l1;{0};{1};{2};{3}", Week, Best, Beaten, Doubled ? 1 : 0);

        public static WeeklyLadder Parse(string s)
        {
            var l = new WeeklyLadder();
            if (string.IsNullOrEmpty(s) || !s.StartsWith("l1;", StringComparison.Ordinal)) return l;
            var p = s.Split(';');
            if (p.Length < 4) return l;
            if (int.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int w) &&
                int.TryParse(p[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int b) &&
                int.TryParse(p[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) && b >= 0 && n >= 0 && n <= Count)
            { l.Week = w; l.Best = b; l.Beaten = n; l.Doubled = p.Length > 4 && p[4] == "1"; }
            return l;
        }
    }
}
