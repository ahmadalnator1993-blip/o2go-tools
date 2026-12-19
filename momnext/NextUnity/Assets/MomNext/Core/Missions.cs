// Missions (Design/04-Roadmap.md step 1, "missions and rewards"; deep study #10): three goals at a time, one from each of the
// family. Dad gives a short one, the older sister a medium one and Teta a long one; each is met inside one run (endless or a
// campaign stage) and pays coins and sweets. When one is met the same family member's next goal takes the slot, so the same
// save always shows the same goals. Every three goals met raise the lasting mischief level (a score bonus).
// A few goals turn a mistake into the aim ("get hit by exactly three slippers"), so the run is still played on purpose.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace MomNext.Core
{
    public enum MissionKind { Metres, Coins, Combo, Powers, Mischief, Clean, Storms, Stage, Roofs, Lines, Balloons, Dodges, ExactHits, Buses, Springs, RoofDodges, CleanCoins, Kaak, SandalJumps, EidFlights }

    /// Who gives a goal: one slot each, a short, a medium and a long goal.
    public enum FamilyMember { Dad, Sister, Teta }

    public static class Family
    {
        public static readonly FamilyMember[] All = { FamilyMember.Dad, FamilyMember.Sister, FamilyMember.Teta };
        /// UiText key of the name ("fam_dad", "fam_sister", "fam_teta").
        public static string Key(FamilyMember f) => "fam_" + f.ToString().ToLowerInvariant();
        /// Each one's colour on the mission cards (0xRRGGBB): Dad's blue shirt, the sister's pink scarf, Teta's green dress.
        public static uint Colour(FamilyMember f) => f == FamilyMember.Dad ? 0x3E7CC9u : f == FamilyMember.Sister ? 0xE5609Au : 0x4FA35Au;
        /// The size of the goal ("fam_short", "fam_medium", "fam_long").
        public static string SizeKey(FamilyMember f) => f == FamilyMember.Dad ? "fam_short" : f == FamilyMember.Sister ? "fam_medium" : "fam_long";
    }

    public sealed class Mission
    {
        public MissionKind Kind; public FamilyMember Giver; public int Target, Reward, Sweets, Index;
        public string Key => "mission_" + Kind;   // UiText: "{0}" is the target
        public string GiverKey => Family.Key(Giver);
        /// Met only on the exact number, not on more (exactly three slipper hits).
        public bool Exact => Kind == MissionKind.ExactHits;
    }

    /// What one finished run achieved, as the missions see it.
    public struct RunStats
    {
        public int Metres, Coins, BestCombo, Powers, Mischief, CleanMetres, Storms, Stage, Roofs, Lines, Balloons, Dodges;
        public int SlipperHits, Buses, Springs, RoofDodges, CleanCoins;
        /// Round v5: ka'ek rings tossed to Mom (EndlessDirector.Bribe.cs).
        public int Kaak;
        public int SandalJumps, EidFlights;   // rush5: jumps in the spring sandals, flights with the Eid balloons

        public static RunStats From(EndlessDirector e) => new RunStats
        {
            Metres = e.DistanceMetres, Coins = e.Coins, BestCombo = e.BestCombo, Powers = e.PowersTaken, Mischief = e.Mischief, CleanMetres = e.CleanMetres,
            Storms = e.StormsSurvived, Stage = e.Stage,
            Roofs = e.RoofRuns, Lines = e.Runner.Hangs, Balloons = e.Runner.Balloons, Dodges = e.SlipperDodges,
            Buses = e.BusRuns, Springs = e.SpringJumps, Kaak = e.KaakBribes,
            SandalJumps = e.SandalJumps, EidFlights = e.EidFlights,
            CleanCoins = e.Hits == 0 ? e.Coins : 0,   // without a watcher only a run with no hit at all counts its coins
        };

        /// The run's numbers plus what the run's watcher saw (slipper hits, dodges up on the cars, coins without a hit).
        public static RunStats From(EndlessDirector e, RunWatch w)
        {
            var r = From(e);
            if (w != null) { r.SlipperHits = w.SlipperHits; r.RoofDodges = w.RoofDodges; r.CleanCoins = Math.Max(r.CleanCoins, w.BestCleanCoins); }
            return r;
        }
    }

    public sealed class MissionBook
    {
        public const int Version = 3, Slots = 3;   // 3: one slot per family member; a version 2 save keeps its count
        /// Each family member's goals, in turn; the first of each is what a new player sees.
        static readonly MissionKind[][] Pools =
        {
            new[] { MissionKind.Metres, MissionKind.Coins, MissionKind.Buses, MissionKind.Powers, MissionKind.Springs, MissionKind.Mischief, MissionKind.Lines, MissionKind.SandalJumps },   // Dad: short
            new[] { MissionKind.Roofs, MissionKind.ExactHits, MissionKind.Combo, MissionKind.Dodges, MissionKind.Balloons, MissionKind.Clean, MissionKind.Kaak, MissionKind.EidFlights },   // the sister: medium
            new[] { MissionKind.Metres, MissionKind.RoofDodges, MissionKind.CleanCoins, MissionKind.Storms, MissionKind.Coins, MissionKind.Stage },                 // Teta: long
        };
        public static int PoolSize(FamilyMember f) => Pools[(int)f].Length;
        /// Goals before a family member's bar goes up a step.
        public const int Round = 12;

        public readonly int[] Active = new int[Slots];   // goal numbers in the slots (slot s is Family.All[s])
        public int Next = Slots, Done;

        public MissionBook() { for (int i = 0; i < Slots; i++) Active[i] = i; }

        /// The mischief level (deep study: sets of three goals raise a lasting multiplier): one level for every three goals met.
        public int Level => Done / Slots;
        /// The level's score bonus for a run: 10% a level, up to double.
        public static float BonusFor(int level) => Math.Min(1f, 0.1f * Math.Max(0, level));
        /// Goals still to meet before the next level.
        public int ToNextLevel => Slots - Done % Slots;

        /// A family member's goal number n (0 = their first): the kind turns with n, every Round goals the bar goes up a step.
        public static Mission At(FamilyMember giver, int n)
        {
            n = Math.Max(0, n);
            var pool = Pools[(int)giver];
            var k = pool[n % pool.Length]; int t = n / Round;
            return new Mission { Kind = k, Giver = giver, Target = Target(k, giver, t), Reward = Coins(giver, t), Sweets = giver == FamilyMember.Teta ? 2 : 1, Index = n };
        }

        static int Coins(FamilyMember g, int t) => g == FamilyMember.Dad ? 40 + 20 * t : g == FamilyMember.Sister ? 70 + 25 * t : 120 + 30 * t;

        static int Target(MissionKind k, FamilyMember g, int t)
        {
            bool big = g == FamilyMember.Teta;
            switch (k)
            {
                case MissionKind.Metres: return big ? 1200 + 400 * t : 300 + 250 * t;
                case MissionKind.Coins: return big ? 60 + 20 * t : 15 + 10 * t;
                case MissionKind.Combo: return 15 + 5 * t;
                case MissionKind.Powers: return 1 + t;
                case MissionKind.Mischief: return 1 + t;
                case MissionKind.Storms: return 1 + t;
                case MissionKind.Stage: return 2 + t;
                case MissionKind.Roofs: return 4 + 2 * t;
                case MissionKind.Lines: return 1 + t;
                case MissionKind.Balloons: return 1 + t;
                case MissionKind.Dodges: return 4 + 2 * t;
                case MissionKind.ExactHits: return 3;                 // always exactly three slippers
                case MissionKind.Buses: return 3 + t;
                case MissionKind.Springs: return 5 + t;
                case MissionKind.RoofDodges: return 5 + 2 * t;
                case MissionKind.CleanCoins: return 200 + 50 * t;
                case MissionKind.Kaak: return 2 + t;                    // ka'ek tossed to Mom in one run
                case MissionKind.SandalJumps: return 6 + 2 * t;
                case MissionKind.EidFlights: return 1 + t;
                default: return 300 + 150 * t;                        // Clean: metres in a row without a hit
            }
        }

        /// The goal in slot s. Slot s started at goal number s, so its own count is Active[s] - s.
        public Mission Slot(int s) => At(Family.All[s], Math.Max(0, Active[s] - s));
        public static FamilyMember GiverOf(int slot) => Family.All[Math.Max(0, Math.Min(Slots - 1, slot))];

        public static int Value(MissionKind k, RunStats r)
        {
            switch (k)
            {
                case MissionKind.Metres: return r.Metres;
                case MissionKind.Coins: return r.Coins;
                case MissionKind.Combo: return r.BestCombo;
                case MissionKind.Powers: return r.Powers;
                case MissionKind.Mischief: return r.Mischief;
                case MissionKind.Storms: return r.Storms;
                case MissionKind.Stage: return r.Stage;
                case MissionKind.Roofs: return r.Roofs;
                case MissionKind.Lines: return r.Lines;
                case MissionKind.Balloons: return r.Balloons;
                case MissionKind.Dodges: return r.Dodges;
                case MissionKind.ExactHits: return r.SlipperHits;
                case MissionKind.Buses: return r.Buses;
                case MissionKind.Springs: return r.Springs;
                case MissionKind.RoofDodges: return r.RoofDodges;
                case MissionKind.CleanCoins: return r.CleanCoins;
                case MissionKind.Kaak: return r.Kaak;
                case MissionKind.SandalJumps: return r.SandalJumps;
                case MissionKind.EidFlights: return r.EidFlights;
                default: return r.CleanMetres;
            }
        }

        public static bool Met(Mission m, RunStats r) { int v = Value(m.Kind, r); return m.Exact ? v == m.Target : v >= m.Target; }

        /// Checks a finished run (endless or a stage) against the three goals; met ones pay their coins into the wallet and the
        /// same family member's next goal takes the slot. The sweets (Mission.Sweets) are the caller's to add to the jar.
        public List<Mission> Apply(RunStats r, EndlessProgress wallet)
        {
            var met = new List<Mission>();
            for (int s = 0; s < Slots; s++)
            {
                var m = Slot(s);
                if (!Met(m, r)) continue;
                met.Add(m); wallet.BankedCoins += m.Reward; Done++; Active[s] = Next++;
            }
            return met;
        }

        public static int SweetsOf(List<Mission> met) { int n = 0; if (met != null) foreach (var m in met) n += m.Sweets; return n; }

        public string Serialize() => string.Format(CultureInfo.InvariantCulture, "m{0};{1},{2},{3};{4};{5}", Version, Active[0], Active[1], Active[2], Next, Done);

        /// Reads a save. A version 2 save keeps its goal numbers and its count, so its mischief level stays.
        public static MissionBook Parse(string s)
        {
            var b = new MissionBook();
            if (string.IsNullOrEmpty(s)) return b;
            var p = s.Split(';');
            if (p.Length != 4 || (p[0] != "m" + Version && p[0] != "m2")) return b;
            var a = p[1].Split(',');
            if (a.Length != Slots) return b;
            var act = new int[Slots];
            for (int i = 0; i < Slots; i++) if (!int.TryParse(a[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out act[i]) || act[i] < 0) return b;
            if (!int.TryParse(p[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var next) || !int.TryParse(p[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out var done)) return b;
            Array.Copy(act, b.Active, Slots); b.Next = Math.Max(next, Slots); b.Done = Math.Max(0, done);
            for (int i = 0; i < Slots; i++) b.Active[i] = Math.Max(b.Active[i], i);
            return b;
        }
    }
}
