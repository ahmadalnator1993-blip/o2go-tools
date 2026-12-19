// The play study's street (research/runner-study-deep-2026-12-18.md section 4): Mom's arsenal that grows with the run, the new
// set pieces (a staircase street, a parked gas-cylinder lorry, a crowded souk), the street cats, Teta's house, the golden letter
// and the spotter aunties at their windows. Pure C#, a function of the seed like the rest of the plan. The new pieces draw
// their own random numbers (Play), so the streets they are not in stay as close to the old ones as they can.
using System;
using System.Collections.Generic;

namespace MomNext.Core
{
    public sealed partial class EndlessPlanner
    {
        Rng _playRng;
        Rng Play => _playRng ??= new Rng(Seed * 0x9E3779B1u ^ 0x5EED5u);

        // ---------------------------------------------------------------- Mom's arsenal (#25)

        /// Endless: metres where the double slipper, the boomerang slipper, the wooden spoons and the pillow join Mom's hand.
        public static readonly double[] ArsenalMetres = { 400, 800, 1200, 1700 };
        /// Stages: the stage from which each of them is in her hand (the stage it first comes in introduces it).
        public static readonly int[] ArsenalStage = { 3, 7, 12, 18 };
        /// Share of Mom's plain-street throws that are one of the weapons she has so far.
        public const float ArsenalChance = 0.2f;
        /// The boomerang's second lane comes this long after its first; the spoons come this far apart.
        public const double BoomerangLag = 0.55, SpoonLag = 0.85;
        public const float PillowWarn = 1.9f, DoubleWarn = 1.4f;
        /// Clock times of the calm throws that introduced each new weapon, in order.
        public readonly List<double> WeaponIntros = new List<double>();
        int _introduced = -1;

        /// How many of the arsenal's weapons Mom has at clock t (0: only her slipper).
        public int ArsenalTier(double t)
        {
            int k = 0;
            if (Level != null) { foreach (var s in ArsenalStage) if (Level.Def.Id >= s) k++; return k; }
            if (!AfterStory && t < WeaponsFrom) return 0;
            double m = Kin.Dist(t);
            foreach (var a in ArsenalMetres) if (m >= a) k++;
            return k;
        }

        /// Weapons already shown in this run (a stage starts with all but its own new one).
        public int Introduced
        {
            get
            {
                if (_introduced < 0)
                {
                    int k = Level != null ? ArsenalTier(0) : 0;
                    _introduced = Level != null && k > 0 && Level.Def.Id == ArsenalStage[k - 1] ? k - 1 : k;
                }
                return _introduced;
            }
        }

        /// The first time a weapon is in her hand it comes alone at the start of a plain street, with the street held clear
        /// round it: the seconds the rest of the street moves on by (0 when nothing new is due).
        double WeaponIntro(List<Slot> slots, double t0)
        {
            int have = Introduced, tier = ArsenalTier(t0 + 1.8);
            if (have >= tier) return 0;
            if (MomThrows == 0) return 0;   // her very first throw of a run is a plain slipper, a warning shot (then her arsenal)
            string w = Cast.Arsenal[have]; _introduced = have + 1;
            AddWeapon(slots, t0 + 1.8, Play.Range(0, 3), w, true);
            WeaponIntros.Add(t0 + 1.8);
            return 2.9;
        }

        /// Mom throws one of her weapons. Each keeps a lane free and is marked at least 1.3 s ahead:
        /// double: two slippers at once in two lanes; boomerang: one lane, then curving into the next lane (both marked at
        /// once); spoons: two quick ones in two lanes; pillow: wide (two side-by-side lanes) but slow and soft.
        void AddWeapon(List<Slot> slots, double t, int lane, string w, bool intro)
        {
            string tag = "mom:" + w + (intro ? ":new" : "");
            switch (w)
            {
                case "double":
                    {
                        var r = new Row(); r.Lanes[lane] = HazType.Throw; r.Lanes[(lane + 1 + Play.Range(0, 2)) % 3] = HazType.Throw;
                        slots.Add(Authored(t, r, tag, warn: DoubleWarn));
                        break;
                    }
                case "boomerang":
                    {
                        int b = lane == 1 ? (Play.Value() < 0.5f ? 0 : 2) : 1;
                        slots.Add(Authored(t, One(lane, HazType.Throw), tag, warn: 1.3f));
                        slots.Add(Authored(t + BoomerangLag, One(b, HazType.Throw), tag, warn: 1.3f + (float)BoomerangLag));
                        break;
                    }
                case "spoon":
                    {
                        int b = (lane + 1 + Play.Range(0, 2)) % 3;
                        slots.Add(Authored(t, One(lane, HazType.Throw), tag, warn: 1.3f));
                        slots.Add(Authored(t + SpoonLag, One(b, HazType.Throw), tag, warn: 1.3f));
                        break;
                    }
                case "pillow":
                    {
                        int a = lane == 2 ? 1 : lane;
                        var r = new Row(); r.Lanes[a] = HazType.Throw; r.Lanes[a + 1] = HazType.Throw;
                        slots.Add(Authored(t, r, tag, warn: PillowWarn));
                        break;
                    }
                default:
                    slots.Add(Authored(t, One(lane, HazType.Throw), tag, warn: 1.3f));
                    break;
            }
        }

        /// Which weapon a plain-street throw is, or null for the slipper.
        string PickWeapon(double tt, float wv)
        {
            int have = Introduced;
            if (have <= 0 || wv >= ArsenalChance || !(AfterStory || tt >= WeaponsFrom)) return null;
            return Cast.Arsenal[Play.Range(0, have)];
        }

        // ---------------------------------------------------------------- the street cats (#28)

        /// A stray cat crossing a plain street now and then from 15 s (a moving thing to step round; one lane only).
        public int CatRows;
        void Cats(List<Slot> slots, double t0, double len, float D)
        {
            float roll = Play.Value(); double u = Play.Value(); int lane = Play.Range(0, 3);
            if (t0 < 15 || roll > 0.95f + 0.05f * D) return;
            if (!Street.Has(ElemStage(t0), Street.Element.CrossingCat)) return;   // runner study v3: the crossing cat is stage 5's new thing
            double t = t0 + 1.5 + u * Math.Max(0.5, len - 3.5);
            for (int k = 0; k < 4 && (NearThrow(slots, t - 1.2, t + 1.2) || Quiet(t, 0.3) || OpenLane(t - 0.5, t + 0.5, roll) < 0); k++)
                t = t0 + 1.5 + Play.Value() * Math.Max(0.5, len - 3.5);   // the busy street: look for a quiet moment in it
            if (NearThrow(slots, t - 1.2, t + 1.2) || Quiet(t, 0.3)) return;
            if (Covered(lane, t - 0.5, t + 0.5)) { lane = OpenLane(t - 0.5, t + 0.5, roll); if (lane < 0) return; }
            if (Level != null && !Street.Combines(ElemStage(t0), Street.Element.CrossingCat))   // in the stages, until it is mixed, a cat comes alone
                foreach (var sl in slots) if (!sl.Base && Math.Abs(sl.T - t) < 1.05) return;
            slots.Add(Authored(t, One(lane, HazType.Cat), "cat"));
            ShowAlone(Street.Element.CrossingCat, t);
            CatRows++;
        }

        // ---------------------------------------------------------------- set pieces (#26)

        public const float StairTop = 3.0f; public const int StairSteps = 6;
        public static readonly SectionKind[] NewSets = { SectionKind.Stairs, SectionKind.GasTruck, SectionKind.Souk };

        /// A staircase street: up a lane of steps, then down a long flight with low walls to jump and arches to duck under.
        /// The lanes stay level for the rules; only the picture steps down (Section.VisualHeight).
        double PlanStairs(Section s, List<Slot> slots, double t0, float D)
        {
            double len = 9 + 2 * D;
            s.RampUp = Kin.Dist(t0 + 1.3); s.RampDown = Kin.Dist(t0 + 2.1);
            if (Street.PatternOpen(Street.Pattern.StairRhythm, ElemStage(t0)) && Play.Value() < 0.5f)
            {   // the stair rhythm (runner study v3 c): down the flight, three low walls on the beat, then an arch to duck
                double beat = Math.Max(0.9, Street.MinInputGap[TierAt(t0)]);
                for (int k = 0; k < 3; k++) slots.Add(Authored(t0 + 2.8 + k * beat, All(HazType.Box), "stairs", allLanes: false));
                slots.Add(Authored(t0 + 2.8 + 3 * beat + 0.2, PlayPartial(HazType.Rug), "stairs"));
                Count(Street.Pattern.StairRhythm); PatternsPlanned++;
                return Math.Max(2.8 + 3 * beat + 1.4, Math.Min(len, StairsMax(t0)));
            }
            slots.Add(Authored(t0 + 2.8, All(HazType.Box), "stairs", allLanes: false));
            slots.Add(Authored(t0 + 4.0, PlayPartial(HazType.Rug), "stairs"));
            slots.Add(Authored(t0 + 5.2, All(HazType.Rug), "stairs"));
            slots.Add(Authored(t0 + 6.4, PlayPartial(HazType.Box), "stairs"));
            if (D > 0.4f) slots.Add(Authored(t0 + 7.6, All(HazType.Box), "stairs"));
            return Math.Max(D > 0.4f ? 8.8 : 7.6, Math.Min(len, StairsMax(t0)));
        }

        /// The flight is never longer than the tier's longest stretch with nothing to climb (runner study v3 a) allows: the
        /// street with its parked runs comes straight after it.
        double StairsMax(double t0) => Street.MaxGap(StageAt(t0)) + 0.9;

        /// A gas-cylinder lorry parked on one side: up its tail ramp and along the top of the cylinders (the bus profile),
        /// while the cylinders it dropped and the crates beside it make the street a jump-and-zigzag. The middle lane and
        /// the far side always leave a way through on the street.
        double PlanGasTruck(List<Slot> slots, double t0, float D)
        {
            double len = 10 + 2 * D;
            int a = Play.Value() < 0.5f ? 0 : 2, b = 1, c = 2 - a;
            double c0 = t0 + 1.4, end = t0 + len - 1.2;
            float metres = (float)(Kin.Dist(end) - Kin.Dist(c0));
            var run = new PlannedRun { Lane = a, Section = SectionIndexHint, T = c0, M = Kin.Dist(c0), Length = Upper.BusRun(Upper.Buses(metres)), Ramp = true, Kind = "truck" };
            run.EndM = run.M + run.Length; run.EndT = TimeAt(run.EndM); run.WayM = run.M - Upper.BusRampLen; run.WayT = TimeAt(run.WayM);
            slots.Add(new Slot { T = c0, Row = One(a, HazType.Ramp), Tag = "truck", TagLane = -1, Length = run.Length, Own = a + 1, Run = run, Key = run });
            AddCover(a, run.WayT - 0.3, run.EndT + LandClear);   // runner study v3: its lane is the lorry's (the kid up top comes down there)
            int k = 0;
            for (double t = t0 + 2.3; t < t0 + len - 1.9; t += 1.25 - 0.1 * D, k++)
            {
                var r = new Row();
                if (k % 2 == 0) { r.Lanes[b] = HazType.Box; r.Lanes[c] = HazType.Wall; }
                else { r.Lanes[b] = HazType.Wall; r.Lanes[c] = HazType.Box; }
                var roll = LorryRoll(t, k);   // fifty list #9: now and then a cylinder rolls off the lorry into the far lane
                if (roll != null) slots.Add(new Slot { T = t, Row = r, Tag = "cylinders", TagLane = -1, Move = roll, MoveLane = c });
                else slots.Add(Authored(t, r, "cylinders"));
            }
            slots.Add(Authored(t0 + len - 0.7, One(a, HazType.Throw), "mom", warn: 1.3f));
            MomThrows++;
            return len;
        }

        /// The souk: stalls take one side of the street all the way, shoppers with their bags cross the other lanes and the
        /// awnings hang low; one lane is always open.
        double PlanSouk(List<Slot> slots, double t0, float D)
        {
            double len = Math.Max(6.5, Math.Min(9 + 2 * D, Street.MaxGap(StageAt(t0)) - 1.5));   // never a stretch too long with nothing to climb
            int stall = Play.Value() < 0.5f ? 0 : 2, mid = 1, other = 2 - stall, k = 0;
            SoukVans(slots, stall, t0, len);   // round v4: now and then delivery vans parked along the stall side, to run over the crowd
            for (double t = t0 + 1.2; t < t0 + len - 1.0; t += 1.2 - 0.1 * D, k++)
            {
                var r = new Row(); if (!Covered(stall, t - 0.3, t + 0.3)) r.Lanes[stall] = HazType.Stall;
                switch (k % 3)
                {
                    case 0: r.Lanes[mid] = HazType.Wall; slots.Add(Moving(t, r, mid)); break;     // a shopper crosses the middle
                    case 1: r.Lanes[other] = HazType.Rug; slots.Add(Authored(t, r, "souk")); break; // a low awning
                    default: r.Lanes[other] = HazType.Wall; slots.Add(Moving(t, r, other)); break;  // a shopper crosses the far side
                }
            }
            return len;
        }

        static Slot Moving(double t, Row r, int lane) => new Slot { T = t, Row = r, Tag = "souk", TagLane = -1, Move = MoveKinds.Walker, MoveLane = lane };

        Row PlayPartial(HazType t)
        {
            var r = new Row(); int l = Play.Range(0, 3); r.Lanes[l] = t;
            if (Play.Value() < 0.5f) r.Lanes[(l + 1 + Play.Range(0, 2)) % 3] = t;
            return r;
        }

        // ---------------------------------------------------------------- Teta's house (#7)

        /// Now and then (never in the first 30 s) Mom stops at Teta's door to greet her: no throws, the gap grows and the
        /// street is full of coins. From 45 s, then every 95 s or so; never right after the storm.
        public const double TetaHouseFrom = 45, TetaHouseEvery = 95, TetaHouseLength = 5;
        public double LastTetaHouseAt = -1; public int TetaHouses;
        EventKind MaybeTetaHouse(double e0)
        {
            if (e0 < TetaHouseFrom || _lastEvent == EventKind.Storm || _lastEvent == EventKind.TetaHouse) return EventKind.None;
            if (LastTetaHouseAt >= 0 && e0 - LastTetaHouseAt < TetaHouseEvery) return EventKind.None;
            LastTetaHouseAt = e0; TetaHouses++; _lastEvent = EventKind.TetaHouse;
            return EventKind.TetaHouse;
        }

        // ---------------------------------------------------------------- the letter and the aunties (#21, #27)

        /// The golden letter: about one every 50-70 s from 15 s, up over a lane where nothing else is.
        /// The spotter auntie: about one every 35-50 s from 20 s, at her window over a side lane of a plain street.
        public int LettersPlanned, AuntiesPlanned;
        double _nextLetter = -1, _nextAuntie = -1;
        public const float LetterY = 1.0f, AuntieY = 3.0f;

        void Specials(List<PlannedPickup> coins, Section s, int idx, int firstRow)
        {
            if (_nextLetter < 0) { _nextLetter = 15 + Play.Value() * 12; _nextAuntie = 20 + Play.Value() * 15; }
            double len = s.T1 - s.T0;
            if (s.T1 - 1.2 >= _nextLetter)
            {
                double t = Math.Max(s.T0 + 1.2, Math.Min(s.T1 - 1.2, _nextLetter + Play.Value() * 2));
                int lane = FreeSpot(coins, t, firstRow);
                if (lane >= 0 && Kin.Dist(t) < QuietFrom)
                {
                    coins.Add(new PlannedPickup { T = t, M = Kin.Dist(t), Lane = lane, Section = idx, Y = LetterY, Special = "letter" });
                    LettersPlanned++;
                    _nextLetter = t + 50 + Play.Value() * 20;
                }
                else _nextLetter = s.T1 + 2;
            }
            bool street = s.Kind == SectionKind.Straight || s.Kind == SectionKind.Bend || s.Kind == SectionKind.Souk || s.Kind == SectionKind.Stairs;
            if (street && s.T1 - 1.5 >= _nextAuntie && len > 4)
            {
                double t = Math.Max(s.T0 + 1.5, Math.Min(s.T1 - 1.5, _nextAuntie + Play.Value() * 3));
                int lane = Play.Value() < 0.5f ? 0 : 2;
                if (Kin.Dist(t) < QuietFrom)
                {
                    coins.Add(new PlannedPickup { T = t, M = Kin.Dist(t), Lane = lane, Section = idx, Y = AuntieY, Special = "auntie" });
                    AuntiesPlanned++;
                }
                _nextAuntie = t + 35 + Play.Value() * 15;
            }
        }

        /// A lane with nothing in it within 0.6 s of t and no coin there either; -1 when every lane is busy.
        int FreeSpot(List<PlannedPickup> coins, double t, int firstRow)
        {
            int start = Play.Range(0, 3);
            for (int k = 0; k < 3; k++)
            {
                int l = (start + k) % 3; bool free = true;
                for (int i = Math.Max(0, firstRow - 2); i < Rows.Count && free; i++)
                {
                    var r = Rows[i];
                    if (Math.Abs(r.T - t) < 0.6 && (r.Row.Lanes[l].HasValue || r.AllLanes)) free = false;
                    if (r.Length > 0 && r.Row.Lanes[l].HasValue && Kin.Dist(t) > r.M - 12 && Kin.Dist(t) < r.M + r.Length + 2) free = false;
                }
                foreach (var c in coins) if (c.Lane == l && Math.Abs(c.T - t) < 0.35) free = false;
                if (free) return l;
            }
            return -1;
        }
    }
}
