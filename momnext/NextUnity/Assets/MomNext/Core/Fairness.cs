using System;
using System.Collections.Generic;

namespace MomNext.Core
{
    /// Car, Ramp, Line and Balloon are the street's upper level (Ahmad 18 Dec: "we can't just keep running on the ground"):
    /// a row of parked cars to jump onto and run across, the same with a plank ramp up to it, a washing line to jump and hang
    /// from, and a bunch of balloons that lifts the kid over everything for a few seconds.
    /// Auntie: a neighbour leaning out of her window over a side lane (EndlessDirector.Play.cs); Letter: the golden letter token.
    /// Minibus (runner study v3 a): an oncoming minibus driving at the kid in its lane, never climbable (change lane, or be up on
    /// the parked run the plan always puts beside it). RoofThing: a satellite dish, a water tank or a roof sign standing on a
    /// bus roof (its Height): the kid up there jumps it.
    public enum HazType { Box, Rug, Wall, Throw, Melon, Pickup, Bell, RoofGap, Laundry, Cat, Stall, Crowd, Power, Puddle, Ride, Dabke, Hide, Dad, Ball, Food, Car, Ramp, Line, Balloon, Spring, Auntie, Letter, Minibus, RoofThing }

    /// What each hazard asks of the runner. New endless types map onto the same three answers as the Hara ones,
    /// so the fairness model and the bot read them the same way.
    public static class Moves
    {
        /// Cleared by having the feet above RunRules.BoxClear: amber box, gap between roofs.
        public static bool Jump(HazType t) => t == HazType.Box || t == HazType.RoofGap || t == HazType.Puddle || t == HazType.Car || t == HazType.RoofThing;
        /// Cleared by having the head below RunRules.RugClear: plum rug, low laundry.
        public static bool Slide(HazType t) => t == HazType.Rug || t == HazType.Laundry;
        /// Harmless markers (pickups, the optional doorbell) and the cast's optional spots: a hiding place, Dad, the football,
        /// food. Running into them helps; missing them costs nothing.
        public static bool Harmless(HazType t) => t == HazType.Pickup || t == HazType.Bell || t == HazType.Power || t == HazType.Ride
            || t == HazType.Hide || t == HazType.Dad || t == HazType.Ball || t == HazType.Food
            || t == HazType.Ramp || t == HazType.Line || t == HazType.Balloon || t == HazType.Spring
            || t == HazType.Auntie || t == HazType.Letter;   // the auntie at her window and the golden letter: nothing to dodge
        /// The upper level's long things: a run of parked cars (Car, or Ramp when a plank leads up onto it) and a washing line.
        public static bool Span(HazType t) => t == HazType.Car || t == HazType.Ramp || t == HazType.Line;
        /// Only a lane change avoids it: cart, slipper, melon, cat, wedding stall, school barrier.
        public static bool Blocks(HazType t) => !Jump(t) && !Slide(t) && !Harmless(t);
    }

    /// Deterministic random numbers (xorshift32) so a seed always gives the same course on every device.
    public sealed class Rng
    {
        uint _s;
        public Rng(uint seed) { _s = seed == 0 ? 0x9E3779B9u : seed; }
        public uint Next() { _s ^= _s << 13; _s ^= _s >> 17; _s ^= _s << 5; return _s; }
        public float Value() => (Next() >> 8) / 16777216f;
        public int Range(int min, int maxExclusive) => min + (int)(Next() % (uint)(maxExclusive - min));
    }

    /// One row across the three lanes. null = empty lane.
    public sealed class Row
    {
        public readonly HazType?[] Lanes = new HazType?[3];
        public bool Recovery;
        public override string ToString() => string.Join("|", Array.ConvertAll(Lanes, l => l.HasValue ? l.Value.ToString() : "-")) + (Recovery ? " (recovery)" : "");
    }

    /// Procedural rows that are always survivable within the modeled move set (lane change, jump, slide, recovery time).
    /// The street's upper layer (runner study v3): lanes under a parked run are Covered while it lasts. Nothing is placed in
    /// them and the street kid cannot be in them; a kid who went up stays on top. When a run ends the kid on its roof comes
    /// down in its lane, so the generator also follows that kid (a track) and every row after it has to leave him a way too.
    public sealed class FairGenerator
    {
        public readonly uint Seed;
        public int Fallbacks, Retries;
        readonly Rng _rng;
        bool[] _reach = { false, true, false };   // lanes the runner can be in at the previous row
        public float Difficulty;                    // 0..1
        /// Lanes under a parked car or bus run right now (set by the planner before each row); null or all false: none.
        public bool[] Covered;
        /// Other kids to keep alive besides the street kid: the ones who came down off a roof (each the lanes he can be in).
        readonly List<bool[]> _tracks = new List<bool[]>();
        public int Tracks => _tracks.Count;

        public FairGenerator(uint seed, float difficulty) { Seed = seed; _rng = new Rng(seed); Difficulty = difficulty; _reach = new[] { false, true, false }; }

        public void Reset(int lane) { _reach = new bool[3]; _reach[lane] = true; _tracks.Clear(); }

        /// A kid who was up on a run in this lane comes down here: rows from now on must leave him a way as well.
        public void Land(int lane)
        {
            lane = Math.Max(0, Math.Min(2, lane));
            if (Covers(lane)) return;   // the next run in the same lane carries him on
            var t = new bool[3]; t[lane] = true;
            AddTrack(t);
        }

        void AddTrack(bool[] t)
        {
            if (Contains(t, _reach)) return;                       // the street kid's own lanes already cover him
            foreach (var o in _tracks) if (Contains(t, o)) return; // a kid with fewer lanes is already followed
            _tracks.RemoveAll(o => Contains(o, t));
            _tracks.Add(t);
        }

        static bool Contains(bool[] big, bool[] small) { for (int i = 0; i < 3; i++) if (small[i] && !big[i]) return false; return true; }

        bool Covers(int lane) => Covered != null && Covered[lane];

        /// rowGap: seconds between this row and the previous one at the current speed.
        public Row NextRow(float rowGap)
        {
            for (int attempt = 0; attempt <= 8; attempt++)
            {
                var r = Random();
                if (Accept(r, rowGap)) return r;
                Retries++;
            }
            Fallbacks++;
            var empty = new Row { Recovery = true };
            Accept(empty, rowGap, force: true);
            return empty;
        }

        Row Random()
        {
            var r = new Row();
            int filled = 1 + (_rng.Value() < 0.55f + 0.35f * Difficulty ? 1 : 0) + (_rng.Value() < 0.15f + 0.4f * Difficulty ? 1 : 0);
            for (int i = 0; i < filled; i++)
            {
                int lane = _rng.Range(0, 3);
                float p = _rng.Value();
                r.Lanes[lane] = p < 0.38f ? HazType.Box : p < 0.7f ? HazType.Rug : HazType.Wall;
            }
            Uncover(r);
            return r;
        }

        /// Nothing goes into a covered lane (the same random numbers are drawn either way).
        void Uncover(Row r) { for (int l = 0; l < 3; l++) if (Covers(l)) r.Lanes[l] = null; }

        static bool Any(bool[] a) => a[0] || a[1] || a[2];

        /// Lanes the runner can be alive in at the last accepted row (copy).
        public bool[] Reach => (bool[])_reach.Clone();

        /// Accepts an authored row (section set piece or event) only if some lane still survives; nothing changes otherwise.
        public bool TryAccept(Row r, float rowGap) => Accept(r, rowGap);

        /// Every kid followed (the street kid and the ones who came down off a roof) must keep a lane; then all move on.
        bool Accept(Row r, float rowGap, bool force = false)
        {
            // every lane the street kid could be in is now under a parked run: he walked up its plank (he is followed as a
            // track when it ends) or was knocked aside onto the street, so the street kid can be in any open lane
            var from = _reach;
            if (Covered != null && Any(_reach))
            {
                bool allUnder = true; for (int l = 0; l < 3; l++) if (_reach[l] && !Covers(l)) allUnder = false;
                if (allUnder) { from = new bool[3]; for (int l = 0; l < 3; l++) from[l] = !Covers(l); }
            }
            var reach = Survivors(from, r, rowGap, Covered);
            if (!Any(reach))
            {
                if (!force) return false;
                reach = new bool[3]; for (int l = 0; l < 3; l++) reach[l] = !Covers(l) && !Hurts(r.Lanes[l]);   // a fallback never leaves nobody
            }
            var next = new List<bool[]>(_tracks.Count);
            foreach (var t in _tracks)
            {
                var o = Survivors(t, r, rowGap, Covered);
                if (!Any(o))
                {   // a kid whose lane is now under the next parked run went up onto it again (or was never there)
                    bool under = false; for (int l = 0; l < 3; l++) under |= t[l] && Covers(l);
                    if (force || under) continue;
                    return false;
                }
                next.Add(o);
            }
            _reach = reach; _tracks.Clear();
            foreach (var t in next) AddTrack(t);
            return true;
        }

        /// A breathing-room row: one hazard in one lane, never a mandatory move. Same retry and recovery rule as NextRow.
        public Row NextSparseRow(float rowGap)
        {
            for (int attempt = 0; attempt <= 8; attempt++)
            {
                var r = new Row();
                int lane = _rng.Range(0, 3);
                float p = _rng.Value();
                r.Lanes[lane] = p < 0.4f ? HazType.Box : p < 0.75f ? HazType.Rug : HazType.Wall;
                if (_rng.Value() < 0.35f + 0.35f * Difficulty)
                {   // a second thing in another lane: still never a mandatory move, but the free lane has to be found
                    int l2 = (lane + 1 + _rng.Range(0, 2)) % 3; float q = _rng.Value();
                    r.Lanes[l2] = q < 0.4f ? HazType.Box : q < 0.7f ? HazType.Rug : HazType.Wall;
                }
                Uncover(r);
                if (Accept(r, rowGap)) return r;
                Retries++;
            }
            Fallbacks++;
            var empty = new Row { Recovery = true };
            Accept(empty, rowGap, force: true);
            return empty;
        }

        /// No lane is free: the runner has to jump, slide or reach a particular lane.
        public static bool Mandatory(Row r) => Hurts(r.Lanes[0]) && Hurts(r.Lanes[1]) && Hurts(r.Lanes[2]);
        static bool Hurts(HazType? t) => t.HasValue && !Moves.Harmless(t.Value);
        public static bool Empty(Row r) => !r.Lanes[0].HasValue && !r.Lanes[1].HasValue && !r.Lanes[2].HasValue;
        /// A row that needs an answer from the street kid: at most one of the lanes not under a parked run is free (with one
        /// such lane, it holds something). Runner study v3 (c) counts these per 10 s.
        public static bool NeedsAnswer(Row r, bool[] covered)
        {
            int open = 0, free = 0;
            for (int l = 0; l < 3; l++)
            {
                if (covered != null && covered[l]) continue;
                open++; if (!Hurts(r.Lanes[l]) || r.Lanes[l] == HazType.Car) free++;   // a parked car's front is a way up, not an obstacle
            }
            return open > 0 && (open == 1 ? free == 0 : free <= 1) && free < open;
        }

        public static bool[] Survivors(bool[] from, Row row, float rowGap) => Survivors(from, row, rowGap, null);

        /// Lanes in which the runner can be standing alive when the row passes, given where it could be at the previous row.
        /// covered: lanes under a parked run. Nobody on the street is in one (stepping in is a knock on the bumper); a kid up
        /// on the roof is safe there (nothing is placed in its lane) and is followed as a track once he comes down.
        public static bool[] Survivors(bool[] from, Row row, float rowGap, bool[] covered)
        {
            var o = new bool[3];
            // The runner must also have finished a jump or slide begun at the previous row before acting again.
            bool canAct = rowGap >= Math.Max(RunRules.JumpTime, RunRules.SlideTime) + 0.05f;
            for (int to = 0; to < 3; to++)
            {
                var h = row.Lanes[to];
                bool harmless = h.HasValue && Moves.Harmless(h.Value);
                bool passable = !h.HasValue || harmless || ((Moves.Jump(h.Value) || Moves.Slide(h.Value)) && canAct);
                if (!passable) continue;
                if (covered != null && covered[to]) continue;   // the street kid is never in a run's lane (a kid on top is a track)
                if (from[to] && (!h.HasValue || harmless)) { o[to] = true; continue; }   // already there and nothing in the way: no move needed
                for (int f = 0; f < 3; f++)
                {
                    if (!from[f]) continue;
                    int steps = Math.Abs(to - f);
                    // reaction 0.35 s + lane change time per lane, plus time to jump or slide if the lane holds one
                    float need = 0.35f + steps * RunRules.LaneChangeTime * 1.6f + (h.HasValue && !harmless ? 0.25f : 0f);
                    // walls between lanes block the sideways path at this row only, not before it
                    if (need <= rowGap) { o[to] = true; break; }
                }
            }
            return o;
        }
    }

    /// The street's own fairness rules (runner study v3).
    public static class StreetFairness
    {
        /// An oncoming minibus in this lane at these metres is fair only with a parked run that has a ramp in a lane right
        /// beside it: its plank starts at least MinibusRampLead metres before the minibus gets to the kid, and the run is
        /// still there when it passes. The escape is up.
        public const double MinibusRampLead = 2;
        public static bool MinibusHasRampBeside(int lane, double metres, IEnumerable<PlannedRun> runs)
        {
            if (lane < 0) return false;
            foreach (var r in runs)
                if (r.Ramp && Math.Abs(r.Lane - lane) == 1 && r.WayM <= metres - MinibusRampLead && r.EndM >= metres - 1) return true;
            return false;
        }

        /// A bus roof gap is fair at this speed when a jump from the roof edge still lands on the next roof with a quarter of
        /// a second to spare (Street.RoofHopReach is how long the jump stays within the step-up height of the roof).
        public static bool RoofGapInReach(double gapMetres, double speed) => gapMetres / Math.Max(1, speed) + 0.2 <= Street.RoofHopReach;
    }
}
