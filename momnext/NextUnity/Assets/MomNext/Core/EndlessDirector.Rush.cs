// Rush study (Ahmad 19 Dec: a rival runner with the same idea, studied from its public store page only; built our own way):
// a slipper dodged at the last moment bounces on and knocks the next crate, cart, melon or stall out of the kid's lane
// (the "smash"), and every obstacle passed by a late lane change is a close call that links into the trick chain. Pure C#
// on the director's fixed tick, reading only the run's own state, so 30/60/120 Hz frames, ghosts and replays stay the same.
using System;
using System.Collections.Generic;

namespace MomNext.Core
{
    /// The numbers of the slipper smash and the close call.
    public static class RushRules
    {
        /// A slipper counts as dodged at the last moment when the kid left its lane at most this long before it landed.
        public const float SmashWindow = .45f;
        /// The bounced slipper reaches things in the kid's lane from this far ahead of him up to SmashReach metres.
        public const float SmashMin = 2f, SmashReach = 25f;
        /// The smash pays this, times the trick chain's multiplier, and two links of the chain.
        public const int SmashScore = 50, SmashLinks = 2;
        /// A close call: the obstacle he stepped out of reached him at most CloseWindow seconds after he left its lane.
        public const float CloseWindow = .3f, CloseCooldown = .6f;
        public const int CloseScore = 20;

        /// What a bounced slipper can knock out of a lane: things that only stand there (a crate, a cart or wall, a melon, a
        /// stall). Never a parked run (it carries the kid), the minibus, people, animals, Mom herself or anything moving.
        public static bool Smashable(HazType t) => t == HazType.Box || t == HazType.Wall || t == HazType.Melon || t == HazType.Stall;

        /// What a close call can be had on: anything that would have hurt, except a slipper (that is the near miss and the
        /// smash) and the long parked runs, which a lane change does not pass.
        public static bool CloseKind(HazType t) => !Moves.Harmless(t) && t != HazType.Throw && !Moves.Span(t);
    }

    public sealed partial class EndlessDirector
    {
        public int SlipperSmashes, CloseCalls;
        /// Ids of the things a bounced slipper knocked away, and for each slipper that bounced the id of what it hit
        /// (for the picture: the slipper flies on to it and it flies out of the lane).
        public readonly HashSet<int> Smashed = new HashSet<int>();
        public readonly Dictionary<int, int> SmashTarget = new Dictionary<int, int>();
        public bool IsSmashed(int id) => Smashed.Contains(id);
        readonly Queue<int> _smashOrder = new Queue<int>();
        double _closeAt = -100;

        /// After a hazard was passed cleanly (ResolveCore): the smash for a slipper, the close call for the rest.
        void RushClear(Hazard h, bool inLane)
        {
            if (inLane || h.AllLanes || Grace > 0 || Finished) return;
            bool late = Runner.FromLane == h.Lane && Runner.SinceLane <= (h.Type == HazType.Throw ? RushRules.SmashWindow : RushRules.CloseWindow);
            if (!late) return;
            if (h.Type == HazType.Throw) { SlipperSmash(h); return; }
            if (!RushRules.CloseKind(h.Type) || (h.Height > 0.5f && !Moves.Span(h.Type))) return;   // a thing up on a bus roof is not passed from the street
            if (Real - _closeAt < RushRules.CloseCooldown) return;   // mashing left and right does not farm it
            _closeAt = Real; CloseCalls++;
            Score += (int)(RushRules.CloseScore * Multiplier);
            if (MovesOn) Link(1);
            Fire("close_call:" + h.Type);
        }

        /// A slipper that landed in the lane he just left bounces on along his new lane and knocks away the first thing it
        /// can there. The thing is done with (passed, nothing to hit), so this only ever makes the street easier.
        void SlipperSmash(Hazard slipper)
        {
            if (Cast.Weapon(slipper.Tag) == "pillow") return;   // a cushion does not knock anything over
            Hazard best = null;
            foreach (var o in Hazards)
            {
                if (o == slipper || o.Resolved || o.AllLanes || o.Lane != Runner.Lane || !RushRules.Smashable(o.Type)) continue;
                if (o.Move.Length > 0 || o.Length > 0 || o.Height > 0.2f || o.Tag == AheadTag || o == Ahead) continue;   // moving, long, up on a roof, or Mom standing ahead
                double ahead = o.At - Distance;
                if (ahead < RushRules.SmashMin || ahead > RushRules.SmashReach) continue;
                if (best == null || o.At < best.At) best = o;
            }
            if (best == null) return;
            best.Resolved = true; best.Cleared = true; Uncount(best); ResolvedHazards++;
            if (best.Tag == "shortcut") _shortcutCleared++;
            Smashed.Add(best.Id); SmashTarget[slipper.Id] = best.Id; _smashOrder.Enqueue(best.Id); _smashOrder.Enqueue(slipper.Id);
            while (_smashOrder.Count > 64) { Smashed.Remove(_smashOrder.Dequeue()); SmashTarget.Remove(_smashOrder.Dequeue()); }
            SlipperSmashes++;
            Score += RushRules.SmashScore * ChainMul;
            if (MovesOn) Link(RushRules.SmashLinks);
            Fire("slipper_smash:" + best.Type);
        }

        /// For the capture only (never in play): "ring" puts a slipper in flight in the lane next to the kid, "smash" a slipper
        /// that has just landed beside him with a crate in his lane that it knocks away, "close" a close call.
        public bool RushDemo(string what)
        {
            if (Finished) return false;
            var r = Runner; int side = r.Lane == 0 ? 1 : r.Lane - 1;
            double v = Math.Max(1, Speed);
            switch (what)
            {
                case "ring":
                    {
                        double t = Clock + 0.75, m = Plan.Kin.Dist(t);
                        Hazards.Add(new Hazard { Id = _nextId++, Type = HazType.Throw, Lane = side, T = t, At = m, Dist = (float)(m - Distance), Warn = LiveWarn, Lit = Blackout, Tag = "street" });
                        return true;
                    }
                case "smash":
                    {
                        var s = new Hazard { Id = _nextId++, Type = HazType.Throw, Lane = side, T = Clock, At = Distance + 0.5, Dist = 0.5f, Warn = LiveWarn, Lit = Blackout, Tag = "street", Resolved = true, Cleared = true };
                        double bm = Distance + Math.Min(RushRules.SmashReach - 2, Math.Max(10, v * 0.9));
                        var box = new Hazard { Id = _nextId++, Type = HazType.Box, Lane = r.Lane, T = Clock + (bm - Distance) / v, At = bm, Dist = (float)(bm - Distance), Lit = Blackout, Tag = "demo" };
                        Hazards.Add(s); Hazards.Add(box);
                        r.FromLane = side; r.SinceLane = 0.1f;
                        SlipperSmash(s);
                        return IsSmashed(box.Id);
                    }
                case "close":
                    {
                        _closeAt = -100; CloseCalls++; Score += (int)(RushRules.CloseScore * Multiplier);
                        if (MovesOn) Link(1);
                        Fire("close_call:Wall"); return true;
                    }
            }
            return false;
        }
    }
}
