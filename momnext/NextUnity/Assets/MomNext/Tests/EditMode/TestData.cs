using System;
using System.IO;
using MomNext.Core;

namespace MomNext.Tests
{
    /// Finds the data files from the Unity project root (Editor) or from the .NET test runner folder (CI).
    static class TestData
    {
        static string Find(string name)
        {
            var dir = new DirectoryInfo(Environment.CurrentDirectory);
            for (int i = 0; i < 8 && dir != null; i++, dir = dir.Parent)
            {
                foreach (var rel in new[] { "Assets/MomNext/Data/", "momnext/NextUnity/Assets/MomNext/Data/", "NextUnity/Assets/MomNext/Data/" })
                {
                    var p = Path.Combine(dir.FullName, rel + name);
                    if (File.Exists(p)) return p;
                }
            }
            var env = Environment.GetEnvironmentVariable("MOMNEXT_DATA");
            if (env != null && File.Exists(Path.Combine(env, name))) return Path.Combine(env, name);
            throw new FileNotFoundException(name + " not found from " + Environment.CurrentDirectory);
        }
        public static string HaraJson => File.ReadAllText(Find("Hara.json"));
        public static string VoicesCsv => File.ReadAllText(Find("Voices.csv"));
        public static HaraData Hara => HaraData.FromJson(HaraJson);
    }

    /// A simple player used by the tests: reads the hazards the way a person reads the street and reacts in time.
    sealed class Bot
    {
        public int WantLane = 1;          // lane to drift to when nothing is coming
        public bool TakeBell;
        public bool Lazy;                 // does nothing at all
        public bool NeverJumpOrSlide;     // endless only: changes lanes but never jumps or slides
        public int Hits;
        public float DodgeAt = 0.55f;     // seconds before a wall the bot changes lane (a late dodge is a near miss)

        public void Drive(HaraDirector d)
        {
            if (Lazy) return;
            var r = d.Runner; float v = d.Speed;
            if (d.Phase == Phase.Training && d.Step == 0 && !d.StepDone && r.LaneChanges == 0) { d.Input(r.Lane < 2 ? Act.Right : Act.Left); return; }
            Hazard next = null; float bestT = 9;
            foreach (var h in d.Hazards)
            {
                if (h.Resolved || h.Type == HazType.Pickup) continue;
                if (h.Type == HazType.Bell) { if (TakeBell && r.Lane != h.Lane && h.Dist / v < 1.2f) d.Input(h.Lane > r.Lane ? Act.Right : Act.Left); continue; }
                bool mine = h.AllLanes || h.Lane == r.Lane;
                if (!mine) continue;
                float t = h.Dist / v;
                if (t < bestT) { bestT = t; next = h; }
            }
            if (next != null)
            {
                switch (next.Type)
                {
                    case HazType.Box: if (bestT < 0.30f && !r.Airborne) d.Input(Act.Jump); return;
                    case HazType.Rug: if (bestT < 0.25f && !r.Sliding) d.Input(Act.Slide); return;
                    default: if (bestT < DodgeAt) { int to = SafeLane(d, r.Lane); if (to != r.Lane) d.Input(to > r.Lane ? Act.Right : Act.Left); } return;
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
                if (!h.Resolved && h.Type != HazType.Pickup && h.Type != HazType.Bell && (h.Lane == lane || h.AllLanes) && h.Dist / d.Speed < within
                    && (h.Type == HazType.Wall || h.Type == HazType.Throw || h.Type == HazType.Melon)) return false;
            return true;
        }

        static int SafeLane(HaraDirector d, int from)
        {
            foreach (int to in new[] { from - 1, from + 1 })
                if (to >= 0 && to <= 2 && Clear(d, to, 0.9f)) return to;
            return from;
        }

        // ---------------- endless: same reading of the street, plus a two-lane escape and a careful drift ----------------

        /// One decision for the endless director: jump boxes and roof gaps, slide rugs and washing lines,
        /// step out of the lane of anything that only a lane change avoids.
        public void Drive(EndlessDirector d)
        {
            var r = d.Runner; float v = d.Speed;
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
                if (Moves.Jump(next.Type)) { if (bestT < 0.30f && !r.Airborne && !NeverJumpOrSlide) d.Input(Act.Jump); return; }
                if (Moves.Slide(next.Type)) { if (bestT < 0.25f && !r.Sliding && !NeverJumpOrSlide) d.Input(Act.Slide); return; }
                if (bestT < (DodgeAt < 0.55f ? DodgeAt : 0.6f))
                {
                    int to = Escape(d, r.Lane);
                    if (to != r.Lane) d.Input(to > r.Lane ? Act.Right : Act.Left);
                    return;
                }
            }
            if (r.Lane != WantLane && !r.Airborne && !r.Sliding)
            {
                int to = r.Lane + Math.Sign(WantLane - r.Lane);
                if (Quiet(d, to, 1.0f) && Quiet(d, r.Lane, 0.35f)) d.Input(to > r.Lane ? Act.Right : Act.Left);
            }
        }

        /// A run of parked cars along this lane soon: changing into it on the street only knocks him off the bumper.
        static bool Parked(EndlessDirector d, int lane, float within)
        {
            float v = Math.Max(1f, d.Speed);
            foreach (var h in d.Hazards)
            {
                if ((h.Type != HazType.Car && h.Type != HazType.Ramp) || h.Lane != lane) continue;
                // runner study v3: the street is full of parked runs; one whose plank (or a low car's front) is still ahead can
                // be stepped into and walked up (or jumped onto)
                if (h.Type == HazType.Ramp && h.Dist - h.RampLen > 0.25f * v) continue;
                if (h.Type == HazType.Car && !h.Bus && h.Dist > 0.45f * v) continue;
                if (h.Dist - h.RampLen < within * v && h.Dist + h.Length > -0.5f) return true;
            }
            return false;
        }

        static bool NoBlocker(EndlessDirector d, int lane, float within)
        {
            if (d.Runner.Floor <= 0 && Parked(d, lane, within)) return false;
            foreach (var h in d.Hazards)
            {
                if (h.Resolved || !Moves.Blocks(h.Type) || !(h.AllLanes || h.Lane == lane)) continue;
                float t = h.Dist / d.Speed;
                if (t > -0.05f && t < within) return false;
            }
            return true;
        }

        static bool Quiet(EndlessDirector d, int lane, float within)
        {
            if (d.Runner.Floor <= 0 && Parked(d, lane, within)) return false;
            foreach (var h in d.Hazards)
            {
                if (h.Resolved || Moves.Harmless(h.Type) || !(h.AllLanes || h.Lane == lane)) continue;
                float t = h.Dist / d.Speed;
                if (t > -0.05f && t < within) return false;
            }
            return true;
        }

        static int Escape(EndlessDirector d, int from)
        {
            foreach (int to in new[] { from - 1, from + 1, from - 2, from + 2 })
            {
                if (to < 0 || to > 2 || !NoBlocker(d, to, 0.9f)) continue;
                if (Math.Abs(to - from) == 2 && !NoBlocker(d, 1, 0.3f)) continue;   // the middle lane is crossed quickly
                return to;
            }
            return from;
        }

        /// Plays endless until `seconds` on its clock or until caught. decideEveryTicks > 0 makes decisions only on those
        /// fixed ticks, so 30, 60 and 120 Hz frames see the same states (the frame-rate test).
        public EndlessDirector PlayEndless(EndlessDirector d, double seconds, float frame = 1f / 60f, int decideEveryTicks = 0)
        {
            while (!d.Finished && d.Clock < seconds - 1e-9)
            {
                if (decideEveryTicks <= 0 || d.Ticks % decideEveryTicks == 0) Drive(d);
                d.Update(frame);
                d.Events.Clear();
            }
            Hits = d.Hits;
            return d;
        }

        /// Runs a whole demo with frames of `frame` seconds; returns the director.
        public HaraDirector Play(uint seed, float frame = 1f / 60f, bool skip = false, Func<HaraDirector, int> laneAt = null, float maxSeconds = 400)
        {
            var d = new HaraDirector(TestData.Hara, seed, skip);
            while (!d.Finished && d.Real < maxSeconds)
            {
                if (laneAt != null) WantLane = laneAt(d);
                Drive(d);
                d.Update(frame);
            }
            foreach (var e in d.Events) if (e.StartsWith("hit:")) Hits++;
            return d;
        }
    }
}
