// The kid's verbs (Ahmad 19 Dec: «دبل جمب»، «لما يتشعلق بالحبل يمسكه بإيديه التنتين»; his fifty-list items 12-18): everyone's
// double jump, flips in the air, a short run along a house wall, a trampoline mattress on a bus roof, a wire from a bus roof
// down over the street, a handrail to grind on a ride, a perfect landing on a car roof, and the trick chain that all of them
// (with jumps, slides and coins) build up and a knock breaks. Pure C# on the director's fixed tick: every prop is placed from
// the plan the moment its vehicle or obstacle comes into view, only where its lane has nothing to hit while it is used, so
// the street stays fair for a kid who never touches one (the bots), and 30/60/120 Hz frames and ghosts give the same run.
using System;
using System.Collections.Generic;

namespace MomNext.Core
{
    public enum MoveKind { Wall, Trampoline, Wire, Rail }

    /// One of the street's move props. At is the metre along the run where it starts, Length how far it goes. A wall stands
    /// beside an outer lane (Side -1 left of lane 0, +1 right of lane 2); the trampoline sits on a bus roof (Height is the
    /// roof); the wire runs from hands height H0 at its start down to H1 at its end; the rail is RailY high along its lane.
    public sealed class MoveProp
    {
        public int Id; public MoveKind Kind; public int Lane, Side;
        public double At, T; public float Length, Height, H0, H1;
        public bool Used;
        /// Hands height along the wire rel metres past its start.
        public float WireHands(double rel) => (float)(H0 + (H1 - H0) * Math.Max(0, Math.Min(1, rel / Math.Max(0.1, Length))));
    }

    /// The numbers of the new verbs and props.
    public static class MovesRules
    {
        // first stage each one comes in (endless: the stage it plays like, Street.EndlessStage); rails come with any ride
        public const int WallFrom = 5, WireFrom = 6, TrampolineFrom = 9;
        /// Share of the eligible obstacles (a cart or stall alone in an outer lane) that get a wall beside them, and of the
        /// eligible bus runs that get a trampoline or a wire.
        public const float WallShare = .6f, TrampolineShare = .3f, WireShare = .35f;
        /// The wall starts this far before the obstacle and ends this far after it; walls stand at least WallSpacing apart.
        public const float WallBefore = 14f, WallAfter = 4f, WallSpacing = 110f;
        /// The trampoline on the last bus of a run: up to about four and a half metres, for a long flight full of flips.
        public const float TrampolineHeight = 3.4f, TrampolineTime = 1.6f;
        /// The wire: seconds of slide (its length follows the speed), and the gap Mom loses each second he zips.
        public const float WireSeconds = 1.5f, WireMin = 16f, WireMax = 34f, WireGap = 3f;
        /// The handrail: its height and length; it comes once per ride, a couple of seconds ahead of the rider.
        public const float RailY = .62f, RailLength = 18f;
        // score and coins
        public const int FlipScore = 40, WallScore = 30, WallJumpScore = 20, TrampolineScore = 30, WireScore = 40, GrindScore = 3,
            PerfectScore = 60, PerfectCoins = 3, AirJumpScore = 10;
        /// The trick chain: every ChainStep links the multiplier goes up by one, to ChainMax; each link is worth 2 x it.
        public const int ChainStep = 20, ChainMax = 5;
        public static int ChainMul(int chain) => Math.Min(ChainMax, 1 + Math.Max(0, chain) / ChainStep);
        /// 0..1 of the way to the next multiplier (1 at the top).
        public static float ChainFraction(int chain) => ChainMul(chain) >= ChainMax ? 1f : (chain % ChainStep) / (float)ChainStep;

        /// A landing on the flat top of a parked car (its roof, not the bonnet or the boot) or anywhere on a bus roof.
        public static bool FlatTop(bool bus, double rel)
        {
            if (rel < 0) return false;
            if (bus) return rel % Upper.BusPeriod < Upper.BusLength;
            double u = rel % Upper.CarPeriod;
            return u >= 1.55 && u <= 3.25;
        }

        /// Type of obstacle a wall can stand beside: one that only a lane change answers and stays where it is.
        public static bool WallObstacle(HazType t) => t == HazType.Wall || t == HazType.Stall || t == HazType.Crowd;
        /// What a wall can stand beside: a cart or a stall to run over, or a low box.
        public static bool WallBeside(HazType t) => WallObstacle(t) || t == HazType.Box;
        /// What a kid running along a wall (feet at RunRules.WallY) goes over: low boxes, puddles, carts and stalls.
        public static bool WallPasses(HazType t) => Moves.Harmless(t) || t == HazType.Box || t == HazType.Puddle || WallObstacle(t);
    }

    public sealed partial class EndlessDirector
    {
        /// The new verbs and props (off: the classic kid, no props placed).
        public bool MovesOn = true;
        public readonly List<MoveProp> MoveProps = new List<MoveProp>();
        public int WallRunsDone, WallJumpsDone, TrampolineJumps, WireRides, Grinds, FlipsDone, FlipsMissed, PerfectLandings, AirJumpsDone;
        /// The trick chain: jumps, slides, coins and every trick add a link; a knock breaks it.
        public int Chain, BestChain, ChainBreaks;
        public int ChainMul => MovesRules.ChainMul(Chain);
        /// The wire he is zipping down, the rail he is grinding (null when not).
        public MoveProp OnWire, OnRail;
        public bool Grinding => OnRail != null;

        Rng _mvRng; int _mvSeen, _mvId = 1, _mvJumps, _mvSlides, _mvCoins, _mvHits, _mvFlips, _mvMissed, _mvAir, _mvWalls, _mvWallJumps, _mvCrash;
        double _lastWallM = -1e9; bool _mvWasAir, _mvWasWall, _railForRide; int _railTries; double _railNext;
        float _grindPay, _mvTakeOff;

        /// After Supports, every tick: the props' placement, the verbs' state, the chain.
        void MovesTick(double now)
        {
            var r = Runner;
            r.AirJumps = MovesOn ? 1 : 0; r.FlipsOn = MovesOn;
            if (!MovesOn) { r.WallSide = 0; r.WallTime = 0; return; }
            if (_mvRng == null) _mvRng = new Rng(Plan.Seed ^ 0x40E5A11u);
            PlaceMoves(now);
            WallTick();
            TrampolineTick();
            WireTick();
            RailTick(now);
            LandingTick();
            ChainTick();
            for (int i = MoveProps.Count - 1; i >= 0; i--) if (MoveProps[i].At + MoveProps[i].Length < Distance - 30) MoveProps.RemoveAt(i);
        }

        // ---------------------------------------------------------------- placement

        void PlaceMoves(double now)
        {
            int top = _mvSeen;
            foreach (var h in Hazards)
            {
                if (h.Id <= _mvSeen) continue;
                if (h.Id > top) top = h.Id;
                if (h.Dist < 30 || h.Resolved) continue;
                if ((h.Type == HazType.Car || h.Type == HazType.Ramp) && h.Bus && h.Tag != "truck") BusProp(h);
                else if (MovesRules.WallBeside(h.Type) && !h.AllLanes && (h.Lane == 0 || h.Lane == 2) && h.Move.Length == 0 && h.Length <= 0) WallProp(h);
            }
            _mvSeen = top;
        }

        /// Nothing in this lane between t0 and t1 that could hurt (rows planned there, a wide row), except the row at skipM;
        /// with along, only what would hurt a kid running along a wall (MovesRules.WallPasses).
        bool LaneClean(int lane, double t0, double t1, double skipM = double.NaN, bool along = false)
        {
            for (int i = Math.Max(0, _rowCur - 40); i < Plan.Rows.Count; i++)
            {
                var row = Plan.Rows[i];
                if (row.T > t1) break;
                if (row.T < t0) continue;
                if (!double.IsNaN(skipM) && Math.Abs(row.M - skipM) < 0.01) continue;
                var x = row.Row.Lanes[lane];
                if (row.AllLanes || (x.HasValue && !(along ? MovesRules.WallPasses(x.Value) : Moves.Harmless(x.Value)))) return false;
            }
            return true;
        }

        /// No parked run, plank, washing line or other move prop along this lane between metres m0 and m1, and the street flat
        /// there (no rooftop or stairs picture).
        bool LaneFree(int lane, double m0, double m1, Hazard except = null)
        {
            foreach (var h in Hazards)
            {
                if (h == except || h.Lane != lane && !h.AllLanes || !Moves.Span(h.Type)) continue;
                if (h.At - h.RampLen < m1 && h.At + h.Length > m0) return false;
            }
            for (int i = Math.Max(0, _rowCur - 40); i < Plan.Rows.Count; i++)
            {
                var row = Plan.Rows[i];
                if (row.M > m1) break;
                if (except != null && Math.Abs(row.M - except.At) < 0.01 && except.Lane == lane) continue;   // the run itself
                if (row.Length > 0 && row.Row.Lanes[lane].HasValue && Moves.Span(row.Row.Lanes[lane].Value) && row.M + row.Length > m0) return false;
            }
            foreach (var p in MoveProps) if (p.Lane == lane && p.At < m1 + 8 && p.At + p.Length > m0 - 8) return false;
            for (double m = m0; m <= m1 + 1e-6; m += Math.Max(1, (m1 - m0) / 4)) if (Plan.VisualHeightAt(m) > 0.01f) return false;
            return true;
        }

        double TimeAt(Hazard h, double m) => h.T + (m - h.At) / Math.Max(1, Plan.Kin.Speed(h.T));

        MoveProp AddProp(MoveKind k, int lane, double at, double t, float len)
        {
            var p = new MoveProp { Id = _mvId++, Kind = k, Lane = lane, At = at, T = t, Length = len };
            MoveProps.Add(p);
            Fire("move_prop:" + k.ToString().ToLowerInvariant() + ":" + p.Id);
            return p;
        }

        /// A bus run as it comes into view: a trampoline on its last roof or a wire from its end, when its lane is clear where
        /// the kid comes down.
        void BusProp(Hazard h)
        {
            double stage = Plan.StageAtM(h.At);
            float roll = _mvRng.Value();   // dealt for every bus run, so the props never change which later run gets one
            if (h.Length < Upper.BusLength - 0.1f) return;
            double v = Math.Max(1, Plan.Kin.Speed(h.T));
            int last = Upper.Buses(h.Length) - 1;
            if (stage >= MovesRules.TrampolineFrom && roll < MovesRules.TrampolineShare)
            {
                double m = h.At + last * Upper.BusPeriod + Upper.BusLength * 0.55, t = TimeAt(h, m), land = t + MovesRules.TrampolineTime;
                if (!LaneClean(h.Lane, t - 0.4, t + 0.3) || !LaneClean(h.Lane, land - 0.7, land + 0.6)) return;
                if (!LaneFree(h.Lane, m + 4, m + v * (MovesRules.TrampolineTime + 0.6), h)) return;
                var p = AddProp(MoveKind.Trampoline, h.Lane, m, t, 1.6f); p.Height = Upper.BusTop;
                return;
            }
            if (stage >= MovesRules.WireFrom && roll < MovesRules.TrampolineShare + MovesRules.WireShare)
            {
                float len = (float)Math.Max(MovesRules.WireMin, Math.Min(MovesRules.WireMax, v * MovesRules.WireSeconds));
                double m0 = h.At + h.Length - 1.2, t0 = TimeAt(h, m0), t1 = t0 + len / v;
                if (!LaneClean(h.Lane, t0, t1 + 0.8) || !LaneFree(h.Lane, h.At + h.Length + 0.5, m0 + len + 8, h)) return;
                var p = AddProp(MoveKind.Wire, h.Lane, m0, t0, len);
                p.H0 = Upper.BusTop + RunRules.LineReach; p.H1 = Upper.LineHeight; p.Height = Upper.BusTop;
            }
        }

        /// A cart, a stall or a box in an outer lane: sometimes a house wall stands beside it to run along, over the obstacle.
        void WallProp(Hazard h)
        {
            if (Plan.StageAtM(h.At) < MovesRules.WallFrom) return;
            float roll = _mvRng.Value();
            if (roll >= MovesRules.WallShare || h.At - _lastWallM < MovesRules.WallSpacing) return;
            double m0 = h.At - MovesRules.WallBefore, len = MovesRules.WallBefore + MovesRules.WallAfter;
            double v = Math.Max(1, Plan.Kin.Speed(h.T)), t0 = h.T - MovesRules.WallBefore / v, t1 = h.T + MovesRules.WallAfter / v;
            // up on the wall only a hanging rug or a slipper could reach him; where he drops off at its end, nothing at all
            if (!LaneClean(h.Lane, t0 - 0.2, t1, h.At, true) || !LaneClean(h.Lane, t1, t1 + 0.9)) return;
            if (!LaneFree(h.Lane, m0 - 2, m0 + len + 6)) return;
            var p = AddProp(MoveKind.Wall, h.Lane, m0, TimeAt(h, m0), (float)len);
            p.Side = h.Lane == 0 ? -1 : 1; _lastWallM = h.At;
        }

        // ---------------------------------------------------------------- the verbs

        MoveProp PropHere(MoveKind k, int lane, double rel0 = 0)
        {
            foreach (var p in MoveProps)
            {
                if (p.Kind != k || p.Lane != lane) continue;
                double rel = Distance - p.At;
                if (rel >= rel0 && rel <= p.Length) return p;
            }
            return null;
        }

        void WallTick()
        {
            var r = Runner;
            var w = r.Lane == 0 || r.Lane == 2 ? PropHere(MoveKind.Wall, r.Lane) : null;
            r.WallSide = w != null ? w.Side : 0;
            r.WallTime = w != null ? (float)((w.At + w.Length - Distance) / Math.Max(1, Speed)) : 0;
            if (r.WallRuns != _mvWalls)
            {
                _mvWalls = r.WallRuns; WallRunsDone++; if (w != null) w.Used = true;
                Score += MovesRules.WallScore * ChainMul; Link(2); Fire("wall_run:" + r.WallRunSide);
            }
            if (r.WallJumps != _mvWallJumps) { _mvWallJumps = r.WallJumps; WallJumpsDone++; Score += MovesRules.WallJumpScore * ChainMul; Link(1); Fire("wall_jump"); }
            if (_mvWasWall && !r.WallRunning) Fire("wall_end");
            _mvWasWall = r.WallRunning;
        }

        void TrampolineTick()
        {
            var r = Runner;
            if (r.Hanging || r.Floating || Finished) return;
            foreach (var p in MoveProps)
            {
                if (p.Kind != MoveKind.Trampoline || p.Used || p.Lane != r.Lane) continue;
                double rel = Distance - p.At;
                if (rel < 0 || rel > p.Length) continue;
                if (Math.Abs(r.X - RunRules.LaneX(p.Lane)) >= 0.95f || r.Y < p.Height - 0.3f || r.Y > p.Height + 0.6f) continue;
                p.Used = true; TrampolineJumps++;
                r.Launch(MovesRules.TrampolineHeight, MovesRules.TrampolineTime);
                Score += MovesRules.TrampolineScore * ChainMul; Link(2); Fire("trampoline");
                return;
            }
        }

        void WireTick()
        {
            var r = Runner;
            if (OnWire != null)
            {
                double rel = Distance - OnWire.At;
                bool stay = r.Hanging && rel <= OnWire.Length && Math.Abs(r.X - RunRules.LaneX(OnWire.Lane)) < 0.95f && !Finished;
                if (stay)
                {
                    r.HangY = OnWire.WireHands(rel) - RunRules.LineReach;
                    Gap = Math.Min(RunRules.MaxGap, Gap + MovesRules.WireGap * Tick);
                    return;
                }
                bool done = rel > OnWire.Length - 0.6;
                r.Release(); OnWire = null;
                if (done) { Score += MovesRules.WireScore * ChainMul; Link(2); }
                Fire(done ? "wire_end" : "wire_off");
                return;
            }
            if (r.Hanging || r.Floating || Finished) return;
            foreach (var p in MoveProps)
            {
                if (p.Kind != MoveKind.Wire || p.Lane != r.Lane) continue;
                double rel = Distance - p.At;
                if (rel < 0 || rel > p.Length - 1) continue;
                if (Math.Abs(r.X - RunRules.LaneX(p.Lane)) >= 0.95f) continue;
                float hands = p.WireHands(rel), reach = r.Y + RunRules.LineReach;
                if (reach < hands - 0.15f || reach > hands + 0.8f) continue;   // his hands meet it: from its roof, or jumping up to it
                p.Used = true; OnWire = p; WireRides++;
                r.Hang(hands - RunRules.LineReach); Link(1);
                Fire("wire");
                return;
            }
        }

        void RailTick(double now)
        {
            var r = Runner;
            // one handrail for each ride, a couple of seconds ahead of the rider in a lane with nothing in the way
            if (Ride == RideKind.None) { _railForRide = false; _railTries = 0; }
            else if (!_railForRide && now >= _railNext && RideTotal - RideLeft >= 0.3f && RideLeft > 1.8f)
            {
                double v = Math.Max(1, Speed), m0 = Distance + Math.Max(28, Math.Min(70, v * 2.2)), t0 = now + (m0 - Distance) / v, t1 = t0 + MovesRules.RailLength / v;
                foreach (int lane in new[] { r.Lane, r.Lane == 1 ? 0 : 1, r.Lane == 1 ? 2 : 2 - r.Lane })
                {
                    if (!LaneClean(lane, t0 - 0.6, t1 + 0.7) || !LaneFree(lane, m0 - 4, m0 + MovesRules.RailLength + 6)) continue;
                    AddProp(MoveKind.Rail, lane, m0, t0, MovesRules.RailLength).Height = MovesRules.RailY;
                    _railForRide = true; break;
                }
                if (!_railForRide) { _railNext = now + 0.5; if (++_railTries >= 4) _railForRide = true; }
            }
            // grinding: a rider who comes down onto it rides along it at its height
            MoveProp on = null;
            if (Ride != RideKind.None && !r.Hanging && !r.Floating && !Finished)
            {
                var p = PropHere(MoveKind.Rail, r.Lane);
                if (p != null && Math.Abs(r.X - RunRules.LaneX(p.Lane)) < 0.95f && r.Y >= MovesRules.RailY - RunRules.StepUp && (r.InAir || OnRail == p))
                {
                    r.Floor = Math.Max(r.Floor, MovesRules.RailY);
                    if (!r.Airborne && Math.Abs(r.Y - MovesRules.RailY) < 0.02f) on = p;
                }
            }
            if (on != null && OnRail == null) { on.Used = true; Grinds++; Link(1); Fire("grind"); _grindPay = 0; }
            if (on == null && OnRail != null) Fire("grind_end");
            OnRail = on;
            if (on != null && (_grindPay += Tick) >= 0.1f) { _grindPay -= 0.1f; Score += MovesRules.GrindScore * ChainMul; }
        }

        void LandingTick()
        {
            var r = Runner;
            bool air = r.Airborne;
            if (air && !_mvWasAir) _mvTakeOff = Math.Min(r.Y, r.Floor + 0.05f);
            // came up from lower down (the street, a bonnet, a car roof onto a bus): hopping along one roof is no landing
            if (_mvWasAir && !air && r.Floor >= Upper.CarTop - 0.01f && Math.Abs(r.Y - r.Floor) < 0.01f && !r.Hanging && _mvTakeOff < r.Floor - 0.3f)
            {   // came down out of a jump onto a roof: on the flat of a car's roof, or a bus's, it is a perfect landing
                foreach (var h in Hazards)
                {
                    if ((h.Type != HazType.Car && h.Type != HazType.Ramp) || h.Lane != r.Lane) continue;
                    double rel = Distance - h.At;
                    if (rel < 0 || rel > h.Length || !MovesRules.FlatTop(h.Bus, rel)) continue;
                    PerfectLandings++; Score += MovesRules.PerfectScore * ChainMul; GainCoins(MovesRules.PerfectCoins); Link(2);
                    Fire("perfect_land:" + (h.Bus ? "bus" : "car"));
                    break;
                }
            }
            _mvWasAir = air;
        }

        void ChainTick()
        {
            var r = Runner;
            if (r.AirJumpsDone != _mvAir) { _mvAir = r.AirJumpsDone; AirJumpsDone++; Score += MovesRules.AirJumpScore * ChainMul; Link(1); Fire("air_jump"); }
            if (r.Flips != _mvFlips) { int n = r.Flips - _mvFlips; _mvFlips = r.Flips; FlipsDone += n; Score += MovesRules.FlipScore * ChainMul * n; Link(n); Fire("flip:" + FlipsDone); }
            if (r.FlipsMissed != _mvMissed) { _mvMissed = r.FlipsMissed; FlipsMissed++; Fire("flip_miss"); BreakTricks(); }
            if (r.Jumps != _mvJumps) { Link(r.Jumps - _mvJumps); _mvJumps = r.Jumps; }
            if (r.Slides != _mvSlides) { Link(r.Slides - _mvSlides); _mvSlides = r.Slides; }
            if (Coins > _mvCoins) Link(1);   // a coin (or a handful at once) is one link
            _mvCoins = Coins;
            if (Hits > _mvHits || RideCrashes != _mvCrash) BreakTricks();
            _mvHits = Hits; _mvCrash = RideCrashes;
        }

        void Link(int n)
        {
            if (n <= 0) return;
            for (int i = 0; i < n; i++)
            {
                int before = ChainMul;
                Chain++; Score += 2 * ChainMul;
                if (ChainMul > before) Fire("chain_up:" + ChainMul);
            }
            if (Chain > BestChain) BestChain = Chain;
        }

        void BreakTricks()
        {
            if (Chain >= 10) { ChainBreaks++; Fire("chain_lost:" + Chain); }
            Chain = 0;
        }

        // ---------------------------------------------------------------- for the capture

        /// Puts the kid into one of the new moves right where he is, for the screenshots a normal capture run would not reach:
        /// "line" (hanging from a washing line), "wire", "wall", "trampoline", "grind", "flip", "double", "perfect", "chain".
        /// Never used in play.
        public bool MovesDemo(string what)
        {
            var r = Runner; if (Finished) return false;
            MovesOn = true; r.AirJumps = 1; r.FlipsOn = true;
            double v = Math.Max(1, Speed);
            switch (what)
            {
                case "line":
                    {
                        var h = new Hazard { Id = _nextId++, Type = HazType.Line, Lane = r.Lane, T = Clock - 0.1, At = Distance - 1, Length = (float)(v * 4), Height = Upper.LineHeight, Resolved = true, Tag = "demo" };
                        Hazards.Add(h); r.Hang(Upper.LineHeight - RunRules.LineReach); Fire("hang"); return true;
                    }
                case "wire":
                    {
                        var p = AddProp(MoveKind.Wire, r.Lane, Distance - 0.5, Clock, (float)Math.Min(MovesRules.WireMax, v * 2.5));
                        p.H0 = Upper.BusTop + RunRules.LineReach; p.H1 = Upper.LineHeight; p.Used = true;
                        OnWire = p; WireRides++; r.Hang(p.H0 - RunRules.LineReach); Fire("wire"); return true;
                    }
                case "wall":
                    {
                        int lane = r.Lane >= 1 ? 2 : 0;
                        r.Lane = lane; r.X = RunRules.LaneX(lane);
                        var p = AddProp(MoveKind.Wall, lane, Distance - 1, Clock, (float)(v * 1.6)); p.Side = lane == 0 ? -1 : 1;
                        r.WallSide = p.Side; r.WallTime = (float)(p.Length / v);
                        r.Do(lane == 0 ? Act.Left : Act.Right); WallTick(); return r.WallRunning;
                    }
                case "trampoline": r.Y = Math.Max(r.Y, Upper.BusTop); r.Launch(MovesRules.TrampolineHeight, MovesRules.TrampolineTime); TrampolineJumps++; Fire("trampoline"); return true;   // as from a bus roof
                case "grind":
                    {
                        StartRide(RideKind.Skate);
                        var p = AddProp(MoveKind.Rail, r.Lane, Distance - 1, Clock, (float)(v * 2)); p.Height = MovesRules.RailY;
                        _railForRide = true; r.Floor = MovesRules.RailY; r.Y = MovesRules.RailY; return true;
                    }
                case "flip": if (!r.Airborne) r.Launch(2.6f, 1.2f); r.FlipT = 0; return true;
                case "double": if (!r.Airborne) r.Do(Act.Jump); for (int i = 0; i < 30; i++) r.Step(Tick); r.Do(Act.Jump); return true;
                case "perfect": PerfectLandings++; Fire("perfect_land:car"); return true;
                case "chain": Link(MovesRules.ChainStep * 2 + 7); return true;
            }
            return false;
        }
    }
}
