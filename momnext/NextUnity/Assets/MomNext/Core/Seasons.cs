// Seasonal events (V5 spec, Phase 1 item 09): Ramadan, Eid, summer holidays, winter, Christmas, New Year, a football
// tournament and wedding season. Each one dresses the street (its own decorations), puts its own collectible on the
// coin trails (one coin in nine becomes the season's token), and runs three goals of its own with a reward at the end.
// The calendar is a table, so a new season or a corrected date is one line. Everything here is pure data and rules;
// the pictures are Runtime/SeasonDecor.cs.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace MomNext.Core
{
    public enum Season { None, Ramadan, Eid, Summer, Winter, Christmas, NewYear, Football, Wedding, SnowDay, BackToSchool }

    /// What a season brings: the decorations' kind, the token's id (also its model and its text key) and three goals.
    public sealed class SeasonDef
    {
        public Season Id; public string Decor, Token; public int TokenGoalRun, TokenGoalTotal, MetresGoal, RewardCoins, RewardGems;
        public string Key => "season_" + Id.ToString().ToLowerInvariant();
    }

    public sealed class SeasonWindow { public Season Id; public DateTime From, To; }   // To is inclusive

    public static class Seasons
    {
        public static readonly SeasonDef[] Defs =
        {
            new SeasonDef { Id = Season.Ramadan,   Decor = "lanterns",  Token = "lantern",   TokenGoalRun = 5, TokenGoalTotal = 45, MetresGoal = 1500, RewardCoins = 600, RewardGems = 15 },
            new SeasonDef { Id = Season.Eid,       Decor = "balloons",  Token = "maamoul",   TokenGoalRun = 4, TokenGoalTotal = 30,  MetresGoal = 1000, RewardCoins = 500, RewardGems = 12 },
            new SeasonDef { Id = Season.Summer,    Decor = "beach",     Token = "icecream",  TokenGoalRun = 5, TokenGoalTotal = 50, MetresGoal = 2000, RewardCoins = 600, RewardGems = 15 },
            new SeasonDef { Id = Season.Winter,    Decor = "snow",      Token = "snowflake", TokenGoalRun = 5, TokenGoalTotal = 50, MetresGoal = 2000, RewardCoins = 600, RewardGems = 15 },
            new SeasonDef { Id = Season.Christmas, Decor = "lights",    Token = "gift",      TokenGoalRun = 4, TokenGoalTotal = 35,  MetresGoal = 1200, RewardCoins = 500, RewardGems = 12 },
            new SeasonDef { Id = Season.NewYear,   Decor = "fireworks", Token = "firework",  TokenGoalRun = 4, TokenGoalTotal = 30,  MetresGoal = 1000, RewardCoins = 500, RewardGems = 12 },
            new SeasonDef { Id = Season.Football,  Decor = "flags",     Token = "football",  TokenGoalRun = 5, TokenGoalTotal = 45, MetresGoal = 1500, RewardCoins = 600, RewardGems = 15 },
            new SeasonDef { Id = Season.Wedding,   Decor = "wedding",   Token = "rose",      TokenGoalRun = 5, TokenGoalTotal = 45, MetresGoal = 1500, RewardCoins = 600, RewardGems = 15 },
            // a snow day (deep study #18): rare and one day long, school is off, so the goals are small and quick
            new SeasonDef { Id = Season.SnowDay,   Decor = "snow",      Token = "snowball",  TokenGoalRun = 3, TokenGoalTotal = 12, MetresGoal = 600,  RewardCoins = 300, RewardGems = 8 },
            new SeasonDef { Id = Season.BackToSchool, Decor = "school", Token = "pencil",    TokenGoalRun = 4, TokenGoalTotal = 30, MetresGoal = 1200, RewardCoins = 450, RewardGems = 10 },
        };

        /// About one winter day in nine is a snow day (the same days for everyone): a short, surprising season of its own.
        public static bool IsSnowDay(DateTime day)
        {
            uint h = (uint)(day.Year * 400 + day.Month * 32 + day.Day) * 2654435761u;
            h ^= h >> 13; h *= 0x5bd1e995u; h ^= h >> 15;
            return h % 9 == 4;
        }

        static DateTime D(int y, int m, int d) => new DateTime(y, m, d);
        static SeasonWindow W(Season s, DateTime a, DateTime b) => new SeasonWindow { Id = s, From = a, To = b };

        /// Dated seasons, most specific first. Ramadan and the Eids follow the moon, so their dates are the expected ones
        /// (they can move by a day); the tournaments are the published ones. Undated seasons come after: see Current.
        public static readonly List<SeasonWindow> Calendar = new List<SeasonWindow>
        {
            W(Season.Ramadan, D(2026, 2, 18), D(2026, 3, 19)), W(Season.Eid, D(2026, 3, 20), D(2026, 3, 23)), W(Season.Eid, D(2026, 5, 26), D(2026, 5, 30)),
            W(Season.Ramadan, D(2027, 2, 8), D(2027, 3, 9)),   W(Season.Eid, D(2027, 3, 10), D(2027, 3, 13)), W(Season.Eid, D(2027, 5, 16), D(2027, 5, 20)),
            W(Season.Ramadan, D(2028, 1, 28), D(2028, 2, 25)), W(Season.Eid, D(2028, 2, 26), D(2028, 2, 29)), W(Season.Eid, D(2028, 5, 4), D(2028, 5, 8)),
            W(Season.Ramadan, D(2029, 1, 16), D(2029, 2, 13)), W(Season.Eid, D(2029, 2, 14), D(2029, 2, 17)), W(Season.Eid, D(2029, 4, 23), D(2029, 4, 27)),
            W(Season.Football, D(2027, 1, 7), D(2027, 2, 5)),    // the Asian Cup
            W(Season.Football, D(2028, 6, 9), D(2028, 7, 9)),    // the European championship
            W(Season.Football, D(2030, 6, 8), D(2030, 7, 21)),   // the World Cup
        };

        public static SeasonDef Def(Season s) { foreach (var d in Defs) if (d.Id == s) return d; return null; }

        /// The season on a given day: a dated one if any, else Christmas (18 to 26 Dec), New Year (27 Dec to 2 Jan),
        /// wedding season (15 Jul to 31 Aug), summer holidays (10 Jun to 14 Jul), back to school (1 to 15 Sep) and winter
        /// (rest of Dec, Jan, Feb), where a rare snow day comes instead.
        public static Season Current(DateTime day)
        {
            day = day.Date;
            foreach (var w in Calendar) if (day >= w.From.Date && day <= w.To.Date) return w.Id;
            int m = day.Month, d = day.Day;
            if (m == 12 && d >= 18 && d <= 26) return Season.Christmas;
            if (m == 12 && d >= 27 || m == 1 && d <= 2) return Season.NewYear;
            if (m == 7 && d >= 15 || m == 8) return Season.Wedding;
            if (m == 6 && d >= 10 || m == 7) return Season.Summer;
            if (m == 9 && d <= 15) return Season.BackToSchool;
            if (m == 12 || m == 1 || m == 2) return IsSnowDay(day) ? Season.SnowDay : Season.Winter;
            return Season.None;
        }

        /// When the season that holds this day ends (inclusive), for the "ends in" line on the menu.
        public static DateTime Ends(DateTime day)
        {
            var s = Current(day); if (s == Season.None) return day.Date;
            var e = day.Date; while (Current(e.AddDays(1)) == s && (e - day.Date).TotalDays < 120) e = e.AddDays(1);
            return e;
        }

        /// The festive street (rush5, Runtime/FestiveStreet.cs): Ramadan and the Eids string crescent and star lanterns across
        /// the street, hang fanous lanterns on the houses, light them up, put out a dates and qatayef stall and dress the cart
        /// ride as the lantern cart. Normal endless runs only (daily routes and challenge codes have no season).
        public static bool Festive(Season s) => s == Season.Ramadan || s == Season.Eid;
        public static bool FestiveOn(DateTime day) => Festive(Current(day));

        /// One coin in nine on the street is the season's token (by the pickup's id, so the picture and the count agree).
        public static bool IsToken(int pickupId) => pickupId % 3 == 1;

        /// The save key of a season's progress: one per season and year, so next year's Ramadan starts fresh.
        public static string SaveKey(Season s, DateTime day) => "momnext_season_" + s.ToString().ToLowerInvariant() + "_" + SeasonYear(s, day).ToString(CultureInfo.InvariantCulture);
        static int SeasonYear(Season s, DateTime day) => s == Season.NewYear && day.Month == 1 ? day.Year - 1 : day.Year;
    }

    /// A player's progress in one season: tokens in total, the best in one run, metres run, and whether the reward was taken.
    public sealed class SeasonProgress
    {
        public int Tokens, BestRun, Metres; public bool Claimed;

        public bool RunGoal(SeasonDef d) => BestRun >= d.TokenGoalRun;
        public bool TotalGoal(SeasonDef d) => Tokens >= d.TokenGoalTotal;
        public bool MetresGoal(SeasonDef d) => Metres >= d.MetresGoal;
        public int GoalsMet(SeasonDef d) => (RunGoal(d) ? 1 : 0) + (TotalGoal(d) ? 1 : 0) + (MetresGoal(d) ? 1 : 0);
        public bool CanClaim(SeasonDef d) => !Claimed && GoalsMet(d) == 3;

        /// Adds a finished run. Returns the goals that this run completed (0 to 3), for the result screen.
        public int AddRun(SeasonDef d, int tokens, int metres)
        {
            int before = GoalsMet(d);
            Tokens += Math.Max(0, tokens); Metres += Math.Max(0, metres); BestRun = Math.Max(BestRun, tokens);
            return GoalsMet(d) - before;
        }

        public string Serialize() => string.Join(",", Tokens, BestRun, Metres, Claimed ? 1 : 0);

        public static SeasonProgress Parse(string s)
        {
            var p = new SeasonProgress();
            if (string.IsNullOrEmpty(s)) return p;
            var a = s.Split(',');
            if (a.Length < 4) return p;
            int.TryParse(a[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out p.Tokens);
            int.TryParse(a[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out p.BestRun);
            int.TryParse(a[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out p.Metres);
            p.Claimed = a[3] == "1";
            return p;
        }
    }

    /// The named combo tiers on the run (V5 item 24): every 5 clean actions climbs one step, the top one stays.
    public static class ComboTiers
    {
        public static readonly string[] Keys = { "combo_good", "combo_great", "combo_amazing", "combo_incredible", "combo_unstoppable", "combo_legendary" };
        static readonly int[] At = { 5, 10, 15, 20, 30, 40 };
        /// -1 below the first tier.
        public static int Tier(int combo) { int t = -1; for (int i = 0; i < At.Length; i++) if (combo >= At[i]) t = i; return t; }
        public static string Key(int combo) { int t = Tier(combo); return t < 0 ? null : Keys[t]; }
        /// True on the action that reaches a new tier.
        public static bool NewTier(int combo) { foreach (var a in At) if (combo == a) return true; return false; }
    }
}
