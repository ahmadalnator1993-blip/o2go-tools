// Daily tasks (3 a day), weekly challenges (3 a week) and long achievements, plus the item stash (magnets, shields, vehicle
// trials, premium chests) and the garage (owned vehicles). Every goal counts what a player does on purpose, across runs;
// each reward is paid once (claimed flags are saved), and a clock moved backwards never re-opens a claim.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace MomNext.Core
{
    public enum GoalKind { Metres, Coins, Stages, Stars, Jumps, Slides, NearMiss, Clean, Rides, Combo, Storms, ThreeStar, HardStages, Heroes }

    public sealed class Goal
    {
        public string Id; public GoalKind Kind; public int Target, Coins, Gems;
        public string Key => "goal_" + Kind;   // UiText: "{0}" is the target
    }

    /// What one run added to the counters (any mode).
    public struct RunTally
    {
        public int Metres, Coins, StagesWon, Stars, Jumps, Slides, NearMiss, CleanMetres, Rides, BestCombo, Storms, ThreeStars, HardWon;
        public static RunTally From(EndlessDirector e) => new RunTally
        {
            Metres = e.DistanceMetres, Coins = e.Coins, Jumps = e.Runner.Jumps, Slides = e.Runner.Slides, NearMiss = e.NearMisses,
            CleanMetres = e.CleanMetres, Rides = e.RidesTaken, BestCombo = e.BestCombo, Storms = e.StormsSurvived,
        };
    }

    public sealed class GoalBook
    {
        public const int Version = 1, DailyCount = 3, WeeklyCount = 3;
        public int Day = -1, Week = -1;
        public readonly int[] DailyProgress = new int[DailyCount], WeeklyProgress = new int[WeeklyCount];
        public int DailyClaimed, WeeklyClaimed; public bool DailyAllClaimed;
        public readonly Dictionary<string, int> Lifetime = new Dictionary<string, int>();
        public readonly HashSet<string> AchievementsClaimed = new HashSet<string>();
        public int BonusDay = -1, BonusProgress; public bool BonusClaimed;   // the extra daily task a rewarded ad adds

        static readonly GoalKind[] DailyPool = { GoalKind.Metres, GoalKind.Coins, GoalKind.Stages, GoalKind.Jumps, GoalKind.Slides, GoalKind.NearMiss, GoalKind.Clean, GoalKind.Rides, GoalKind.Combo };
        static readonly GoalKind[] WeeklyPool = { GoalKind.Stars, GoalKind.Metres, GoalKind.Coins, GoalKind.Stages, GoalKind.Storms, GoalKind.ThreeStar, GoalKind.NearMiss };

        static int DailyTarget(GoalKind k) => k switch
        {
            GoalKind.Metres => 1500, GoalKind.Coins => 60, GoalKind.Stages => 2, GoalKind.Jumps => 40, GoalKind.Slides => 30,
            GoalKind.NearMiss => 8, GoalKind.Clean => 300, GoalKind.Rides => 2, GoalKind.Combo => 15, _ => 1,
        };
        static int WeeklyTarget(GoalKind k) => k switch
        {
            GoalKind.Stars => 12, GoalKind.Metres => 15000, GoalKind.Coins => 600, GoalKind.Stages => 10, GoalKind.Storms => 3,
            GoalKind.ThreeStar => 4, GoalKind.NearMiss => 60, _ => 5,
        };

        static GoalKind Pick(GoalKind[] pool, int seed, int slot, GoalKind[] taken)
        {
            uint x = (uint)(seed * 2654435761u + (uint)slot * 40503u);
            for (int t = 0; t < pool.Length; t++)
            {
                var k = pool[(int)((x + (uint)t) % (uint)pool.Length)];
                if (Array.IndexOf(taken, k, 0, slot) < 0) return k;
            }
            return pool[0];
        }

        public static Goal[] DailyFor(int day)
        {
            var g = new Goal[DailyCount]; var taken = new GoalKind[DailyCount];
            for (int i = 0; i < DailyCount; i++)
            {
                var k = Pick(DailyPool, day, i, taken); taken[i] = k;
                g[i] = new Goal { Id = "d" + i, Kind = k, Target = DailyTarget(k), Coins = GameConfig.DailyTaskCoins + 20 * i };
            }
            return g;
        }

        public static Goal[] WeeklyFor(int week)
        {
            var g = new Goal[WeeklyCount]; var taken = new GoalKind[WeeklyCount];
            for (int i = 0; i < WeeklyCount; i++)
            {
                var k = Pick(WeeklyPool, week * 7 + 3, i, taken); taken[i] = k;
                g[i] = new Goal { Id = "w" + i, Kind = k, Target = WeeklyTarget(k), Coins = GameConfig.WeeklyChallengeCoins + 100 * i, Gems = i == 2 ? 3 : 0 };
            }
            return g;
        }

        public static Goal BonusFor(int day)
        {
            var k = DailyPool[(day * 5 + 2) % DailyPool.Length];
            return new Goal { Id = "bonus", Kind = k, Target = DailyTarget(k) * 3 / 4, Coins = 150 };
        }

        /// Long achievements: tiers of lifetime counters.
        public static readonly Goal[] Achievements = Build();
        static Goal[] Build()
        {
            var a = new List<Goal>();
            void Tier(GoalKind k, int[] targets, int coins0, int gems0)
            {
                for (int i = 0; i < targets.Length; i++)
                    a.Add(new Goal { Id = "a_" + k + "_" + i, Kind = k, Target = targets[i], Coins = coins0 * (i + 1), Gems = gems0 * (i + 1) });
            }
            Tier(GoalKind.Stages, new[] { 6, 12, 18, 24, 30 }, 200, 1);
            Tier(GoalKind.Stars, new[] { 15, 30, 60, 90 }, 250, 2);
            Tier(GoalKind.Metres, new[] { 5000, 25000, 100000 }, 200, 1);
            Tier(GoalKind.Coins, new[] { 1000, 5000, 20000 }, 150, 1);
            Tier(GoalKind.ThreeStar, new[] { 5, 15, 30 }, 300, 2);
            Tier(GoalKind.HardStages, new[] { 6, 18, 30 }, 500, 5);
            Tier(GoalKind.Rides, new[] { 10, 50 }, 200, 1);
            Tier(GoalKind.NearMiss, new[] { 50, 250 }, 200, 1);
            Tier(GoalKind.Heroes, new[] { 3, 8, 17 }, 300, 3);
            return a.ToArray();
        }

        public static int WeekOf(int day) => (int)Math.Floor((day + 3) / 7.0);   // weeks start on Saturday (2020-01-01 was a Wednesday)

        /// Moves to today's tasks and this week's challenges (a new day or week clears that side's progress).
        public void Roll(int today)
        {
            if (today > Day) { Day = today; Array.Clear(DailyProgress, 0, DailyCount); DailyClaimed = 0; DailyAllClaimed = false; }
            int w = WeekOf(today);
            if (w > Week) { Week = w; Array.Clear(WeeklyProgress, 0, WeeklyCount); WeeklyClaimed = 0; }
            if (BonusDay >= 0 && BonusDay < today) { BonusDay = -1; BonusProgress = 0; BonusClaimed = false; }
        }

        public static int Value(GoalKind k, RunTally t) => k switch
        {
            GoalKind.Metres => t.Metres, GoalKind.Coins => t.Coins, GoalKind.Stages => t.StagesWon, GoalKind.Stars => t.Stars,
            GoalKind.Jumps => t.Jumps, GoalKind.Slides => t.Slides, GoalKind.NearMiss => t.NearMiss, GoalKind.Rides => t.Rides,
            GoalKind.Storms => t.Storms, GoalKind.ThreeStar => t.ThreeStars, GoalKind.HardStages => t.HardWon,
            GoalKind.Clean => t.CleanMetres, GoalKind.Combo => t.BestCombo, _ => 0,
        };

        /// Best-of goals (one run must reach it) against counters that add up across runs.
        static bool Best(GoalKind k) => k == GoalKind.Clean || k == GoalKind.Combo;

        static int Add(GoalKind k, int have, int v) => Best(k) ? Math.Max(have, v) : have + v;

        /// Adds a finished run to today's tasks, the week's challenges and the lifetime counters.
        public void Count(int today, RunTally t)
        {
            Roll(today);
            var d = DailyFor(Day); var w = WeeklyFor(Week);
            for (int i = 0; i < DailyCount; i++) DailyProgress[i] = Math.Min(d[i].Target, Add(d[i].Kind, DailyProgress[i], Value(d[i].Kind, t)));
            for (int i = 0; i < WeeklyCount; i++) WeeklyProgress[i] = Math.Min(w[i].Target, Add(w[i].Kind, WeeklyProgress[i], Value(w[i].Kind, t)));
            if (BonusDay == today) { var b = BonusFor(today); BonusProgress = Math.Min(b.Target, Add(b.Kind, BonusProgress, Value(b.Kind, t))); }
            foreach (GoalKind k in Enum.GetValues(typeof(GoalKind)))
            {
                if (k == GoalKind.Heroes || k == GoalKind.Stars) continue;   // set from the saves (SetLifetime)
                int v = Value(k, t); if (v <= 0) continue;
                Lifetime[k.ToString()] = Add(k, Life(k), v);
            }
        }

        public int Life(GoalKind k) => Lifetime.TryGetValue(k.ToString(), out var v) ? v : 0;
        public void SetLifetime(GoalKind k, int v) => Lifetime[k.ToString()] = Math.Max(Life(k), v);

        public bool DailyDone(int i) => i >= 0 && i < DailyCount && DailyProgress[i] >= DailyFor(Day)[i].Target;
        public bool DailyTaken(int i) => (DailyClaimed & (1 << i)) != 0;
        public bool WeeklyDone(int i) => i >= 0 && i < WeeklyCount && WeeklyProgress[i] >= WeeklyFor(Week)[i].Target;
        public bool WeeklyTaken(int i) => (WeeklyClaimed & (1 << i)) != 0;
        public bool AchievementDone(Goal a) => Life(a.Kind) >= a.Target;

        public bool ClaimDaily(int today, int i, out Reward r)
        {
            r = default; Roll(today);
            if (!DailyDone(i) || DailyTaken(i)) return false;
            DailyClaimed |= 1 << i; var g = DailyFor(Day)[i]; r = new Reward(g.Coins, g.Gems); return true;
        }

        /// All three of today's tasks claimed: a small gem bonus, once a day.
        public bool ClaimAllDaily(int today, out Reward r)
        {
            r = default; Roll(today);
            if (DailyAllClaimed || DailyClaimed != (1 << DailyCount) - 1) return false;
            DailyAllClaimed = true; r = new Reward(0, GameConfig.AllDailyBonusGems); return true;
        }

        public bool ClaimWeekly(int today, int i, out Reward r)
        {
            r = default; Roll(today);
            if (!WeeklyDone(i) || WeeklyTaken(i)) return false;
            WeeklyClaimed |= 1 << i; var g = WeeklyFor(Week)[i]; r = new Reward(g.Coins, g.Gems); return true;
        }

        public bool ClaimAchievement(string id, out Reward r)
        {
            r = default;
            var a = Array.Find(Achievements, x => x.Id == id);
            if (a == null || AchievementsClaimed.Contains(id) || !AchievementDone(a)) return false;
            AchievementsClaimed.Add(id); r = new Reward(a.Coins, a.Gems); return true;
        }

        /// The bonus task (after a rewarded ad): one a day.
        public bool OpenBonus(int today) { Roll(today); if (BonusDay == today) return false; BonusDay = today; BonusProgress = 0; BonusClaimed = false; return true; }
        public bool BonusDone => BonusDay == Day && BonusDay >= 0 && BonusProgress >= BonusFor(BonusDay).Target;
        public bool ClaimBonus(out Reward r)
        {
            r = default;
            if (!BonusDone || BonusClaimed) return false;
            BonusClaimed = true; r = new Reward(BonusFor(BonusDay).Coins, 0); return true;
        }

        public int Claimable(int today)
        {
            Roll(today); int n = 0;
            for (int i = 0; i < DailyCount; i++) if (DailyDone(i) && !DailyTaken(i)) n++;
            for (int i = 0; i < WeeklyCount; i++) if (WeeklyDone(i) && !WeeklyTaken(i)) n++;
            foreach (var a in Achievements) if (AchievementDone(a) && !AchievementsClaimed.Contains(a.Id)) n++;
            if (BonusDone && !BonusClaimed) n++;
            return n;
        }

        public string Serialize()
        {
            var sb = new StringBuilder();
            sb.Append('g').Append(Version).Append(';').Append(Day).Append(';').Append(Week).Append(';');
            sb.Append(string.Join(",", Array.ConvertAll(DailyProgress, x => x.ToString(CultureInfo.InvariantCulture)))).Append(';');
            sb.Append(string.Join(",", Array.ConvertAll(WeeklyProgress, x => x.ToString(CultureInfo.InvariantCulture)))).Append(';');
            sb.Append(DailyClaimed).Append(';').Append(WeeklyClaimed).Append(';').Append(DailyAllClaimed ? 1 : 0).Append(';');
            var life = new List<string>(); foreach (var kv in Lifetime) life.Add(kv.Key + ":" + kv.Value.ToString(CultureInfo.InvariantCulture));
            sb.Append(string.Join(",", life)).Append(';').Append(string.Join(",", AchievementsClaimed)).Append(';');
            sb.Append(BonusDay).Append(',').Append(BonusProgress).Append(',').Append(BonusClaimed ? 1 : 0);
            return sb.ToString();
        }

        public static GoalBook Parse(string s)
        {
            var b = new GoalBook();
            try
            {
                var p = (s ?? "").Split(';');
                if (p.Length != 11 || p[0] != "g" + Version) return b;
                b.Day = I(p[1]); b.Week = I(p[2]);
                Fill(p[3], b.DailyProgress); Fill(p[4], b.WeeklyProgress);
                b.DailyClaimed = I(p[5]) & 7; b.WeeklyClaimed = I(p[6]) & 7; b.DailyAllClaimed = p[7] == "1";
                foreach (var kv in p[8].Split(',')) { int c = kv.IndexOf(':'); if (c > 0) b.Lifetime[kv.Substring(0, c)] = Math.Max(0, I(kv.Substring(c + 1))); }
                foreach (var id in p[9].Split(',')) if (id.Length > 0) b.AchievementsClaimed.Add(id);
                var bo = p[10].Split(',');
                if (bo.Length == 3) { b.BonusDay = I(bo[0]); b.BonusProgress = Math.Max(0, I(bo[1])); b.BonusClaimed = bo[2] == "1"; }
            }
            catch { return new GoalBook(); }
            return b;
        }

        static int I(string s) => int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : 0;
        static void Fill(string s, int[] into) { var a = s.Split(','); for (int i = 0; i < into.Length && i < a.Length; i++) into[i] = Math.Max(0, I(a[i])); }
    }

    /// Items held for later runs: magnets, shields, vehicle trials and premium chests (from the 7-day gift, chests, ads).
    public sealed class Stash
    {
        public const string Magnet = "magnet", Shield = "shield", RideTrial = "ride_trial", PremiumChest = "chest_premium";
        public static readonly string[] Kinds = { Magnet, Shield, RideTrial, PremiumChest };
        public readonly Dictionary<string, int> Count = new Dictionary<string, int>();
        public int Of(string k) => Count.TryGetValue(k, out var n) ? n : 0;
        public void Add(string k, int n = 1) { if (Array.IndexOf(Kinds, k) >= 0 && n > 0) Count[k] = Math.Min(99, Of(k) + n); }
        public bool Use(string k) { if (Of(k) <= 0) return false; Count[k] = Of(k) - 1; return true; }
        public string Serialize() { var l = new List<string>(); foreach (var kv in Count) l.Add(kv.Key + ":" + kv.Value.ToString(CultureInfo.InvariantCulture)); return "i1;" + string.Join(",", l); }
        public static Stash Parse(string s)
        {
            var st = new Stash();
            if (string.IsNullOrEmpty(s) || !s.StartsWith("i1;")) return st;
            foreach (var kv in s.Substring(3).Split(','))
            {
                int c = kv.IndexOf(':');
                if (c > 0 && int.TryParse(kv.Substring(c + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out var n)) st.Add(kv.Substring(0, c), n);
            }
            return st;
        }

        /// What a premium chest holds: coins, gems and an item, picked by one roll (the shown odds in the chest screen).
        public static Reward OpenPremium(double roll, out string item)
        {
            item = roll < .35 ? Magnet : roll < .7 ? Shield : RideTrial;
            int coins = roll < .5 ? 300 : roll < .9 ? 500 : 1000;
            return new Reward(coins, roll >= .8 ? 5 : 2);
        }
    }

    /// The garage: owned vehicles (bought with coins, or a world prize), the equipped one, and what each does when used.
    public sealed class Garage
    {
        public readonly HashSet<string> Owned = new HashSet<string> { "Skate" };
        public string Equipped = "Skate";
        public readonly HashSet<string> Skins = new HashSet<string>();   // world prizes: gold bike, star skate, gold scooter

        public static readonly RideKind[] Order = { RideKind.Skate, RideKind.Bike, RideKind.Scooter, RideKind.Roller, RideKind.Cart, RideKind.EScooter };
        public static int Price(RideKind k) => GameConfig.VehiclePrice.TryGetValue(k.ToString(), out var p) ? p : 0;
        public bool Owns(RideKind k) => Owned.Contains(k.ToString());

        /// What each vehicle does while it's on (all of them keep Mom further back and take the first knock instead of a hit).
        public static float Seconds(RideKind k) => Rides.Seconds(k) + (k == RideKind.EScooter ? 2 : 0);
        public static bool Shielded(RideKind k) => k == RideKind.EScooter || k == RideKind.Cart || k == RideKind.Bike;   // crash-proof for the ride
        public static bool Magnetic(RideKind k) => k == RideKind.Scooter || k == RideKind.EScooter;                    // coins from every lane
        public static bool HighJump(RideKind k) => k == RideKind.Skate;                                                 // a higher ollie
        public static bool QuickLanes(RideKind k) => k == RideKind.Roller;                                              // faster lane changes
        public static bool Smash(RideKind k) => k == RideKind.Cart;                                                     // boxes and stalls fly

        public bool Buy(RideKind k, ref int coins)
        {
            if (Owns(k)) return false;   // never charged twice
            int p = Price(k);
            if (p <= 0 || coins < p) return false;
            coins -= p; Owned.Add(k.ToString()); return true;
        }

        public bool Equip(RideKind k) { if (!Owns(k)) return false; Equipped = k.ToString(); return true; }
        public RideKind EquippedKind => Enum.TryParse<RideKind>(Equipped, out var k) && Owns(k) ? k : RideKind.Skate;

        public string Serialize() => "r1;" + string.Join(",", Owned) + ";" + Equipped + ";" + string.Join(",", Skins);
        public static Garage Parse(string s)
        {
            var g = new Garage();
            var p = (s ?? "").Split(';');
            if (p.Length != 4 || p[0] != "r1") return g;
            foreach (var o in p[1].Split(',')) if (Enum.TryParse<RideKind>(o, out var k) && k != RideKind.None) g.Owned.Add(o);
            if (g.Owned.Contains(p[2])) g.Equipped = p[2];
            foreach (var sk in p[3].Split(',')) if (sk.Length > 0) g.Skins.Add(sk);
            return g;
        }
    }
}
