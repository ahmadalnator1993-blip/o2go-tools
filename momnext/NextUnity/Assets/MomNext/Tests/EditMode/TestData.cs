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
        public int Hits;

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
