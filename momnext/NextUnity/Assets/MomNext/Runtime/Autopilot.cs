using System;
using MomNext.Core;

namespace MomNext
{
    /// Plays the run by reading the street the way the EditMode test bot does. Used for the CI gameplay capture
    /// and the menu's attract mode only; a person's swipes always win over it.
    public sealed class Autopilot
    {
        public int WantLane = 1;
        public bool TakeBell = true;

        public void Drive(HaraDirector d)
        {
            var r = d.Runner; float v = Math.Max(1f, d.Speed);
            if (d.Phase == Phase.Training && d.Step == 0 && !d.StepDone && r.LaneChanges == 0) { d.Input(r.Lane < 2 ? Act.Right : Act.Left); return; }
            Hazard next = null; float bestT = 9;
            foreach (var h in d.Hazards)
            {
                if (h.Resolved || h.Type == HazType.Pickup) continue;
                if (h.Type == HazType.Bell) { if (TakeBell && r.Lane != h.Lane && h.Dist / v < 1.2f) d.Input(h.Lane > r.Lane ? Act.Right : Act.Left); continue; }
                if (!(h.AllLanes || h.Lane == r.Lane)) continue;
                float t = h.Dist / v;
                if (t < bestT) { bestT = t; next = h; }
            }
            if (next != null)
            {
                switch (next.Type)
                {
                    case HazType.Box: if (bestT < 0.30f && !r.Airborne) d.Input(Act.Jump); return;
                    case HazType.Rug: if (bestT < 0.25f && !r.Sliding) d.Input(Act.Slide); return;
                    default: if (bestT < 0.55f) { int to = SafeLane(d, r.Lane); if (to != r.Lane) d.Input(to > r.Lane ? Act.Right : Act.Left); } return;
                }
            }
            if (d.Phase != Phase.Training && r.Lane != WantLane && !r.Airborne)
            {
                int to = r.Lane + Math.Sign(WantLane - r.Lane);
                if (Clear(d, to, 0.8f)) d.Input(to > r.Lane ? Act.Right : Act.Left);
            }
        }

        static bool Clear(HaraDirector d, int lane, float within)
        {
            foreach (var h in d.Hazards)
                if (!h.Resolved && h.Type != HazType.Pickup && h.Type != HazType.Bell && (h.Lane == lane || h.AllLanes) && h.Dist / Math.Max(1f, d.Speed) < within
                    && (h.Type == HazType.Wall || h.Type == HazType.Throw || h.Type == HazType.Melon)) return false;
            return true;
        }

        static int SafeLane(HaraDirector d, int from)
        {
            foreach (int to in new[] { from - 1, from + 1 })
                if (to >= 0 && to <= 2 && Clear(d, to, 0.9f)) return to;
            return from;
        }

        public void Drive(EndlessDirector d)
        {
            var r = d.Runner; float v = Math.Max(1f, d.Speed);
            Hazard next = null; float bestT = 9;
            foreach (var h in d.Hazards)
            {
                if (h.Resolved || Moves.Harmless(h.Type)) continue;
                if (!(h.AllLanes || h.Lane == r.Lane)) continue;
                float t = h.Dist / v;
                if (t < bestT) { bestT = t; next = h; }
            }
            if (next != null)
            {
                if (next.Type == HazType.Car && next.Bus && r.Floor <= .01f && r.AirJumps > 0)
                {   // a bus with no way up: jump early and double jump at the top, onto its roof (Ahmad 19 Dec: «دبل جمب»)
                    if (!r.Airborne && !r.InAir) { if (bestT < 0.5f) d.Input(Act.Jump); }
                    else if (r.Airborne && r.AirJumpReady && r.JumpT > 0.18f) d.Input(Act.Jump);
                    return;
                }
                if (Moves.Jump(next.Type)) { if (bestT < 0.30f && !r.Airborne) d.Input(Act.Jump); return; }
                if (Moves.Slide(next.Type)) { if (bestT < 0.25f && !r.Sliding) d.Input(Act.Slide); return; }
                if (bestT < 0.6f) { int to = Escape(d, r.Lane); if (to != r.Lane) d.Input(to > r.Lane ? Act.Right : Act.Left); return; }
            }
            if (r.Lane != WantLane && !r.Airborne && !r.Sliding)
            {
                int to = r.Lane + Math.Sign(WantLane - r.Lane);
                if (Quiet(d, to, 1.0f) && Quiet(d, r.Lane, 0.35f)) d.Input(to > r.Lane ? Act.Right : Act.Left);
            }
        }

        static bool NoBlocker(EndlessDirector d, int lane, float within)
        {
            if (d.Runner.Floor <= 0 && Parked(d, lane, within)) return false;
            foreach (var h in d.Hazards)
            {
                if (h.Resolved || !Moves.Blocks(h.Type) || !(h.AllLanes || h.Lane == lane)) continue;
                float t = h.Dist / Math.Max(1f, d.Speed);
                if (t > -0.05f && t < within) return false;
            }
            return true;
        }

        /// A run of parked cars (or its plank) along this lane between now and `within` seconds ahead: changing into it on the
        /// street would only knock him back off the bumper.
        static bool Parked(EndlessDirector d, int lane, float within)
        {
            float v = Math.Max(1f, d.Speed);
            foreach (var h in d.Hazards)
                if ((h.Type == HazType.Car || h.Type == HazType.Ramp) && h.Lane == lane && h.Dist - h.RampLen < within * v && h.Dist + h.Length > -0.5f) return true;
            return false;
        }

        static bool Quiet(EndlessDirector d, int lane, float within)
        {
            if (d.Runner.Floor <= 0 && Parked(d, lane, within)) return false;
            foreach (var h in d.Hazards)
            {
                if (h.Resolved || Moves.Harmless(h.Type) || !(h.AllLanes || h.Lane == lane)) continue;
                float t = h.Dist / Math.Max(1f, d.Speed);
                if (t > -0.05f && t < within) return false;
            }
            return true;
        }

        static int Escape(EndlessDirector d, int from)
        {
            foreach (int to in new[] { from - 1, from + 1, from - 2, from + 2 })
            {
                if (to < 0 || to > 2 || !NoBlocker(d, to, 0.9f)) continue;
                if (Math.Abs(to - from) == 2 && !NoBlocker(d, 1, 0.3f)) continue;
                return to;
            }
            return from;
        }
    }
}
