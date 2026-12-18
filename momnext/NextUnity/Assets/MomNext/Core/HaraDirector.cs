using System;
using System.Collections.Generic;

namespace MomNext.Core
{
    public sealed class Hazard
    {
        public int Id; public HazType Type; public int Lane; public float Dist; public bool AllLanes;
        public bool Resolved, Cleared, Training; public string Tag = "";
        public float Warn;   // seconds of visible warning before arrival (throws)
        // endless only: planned arrival on the endless clock and along the run, and blackout lighting
        public double T, At; public bool Lit;
        public string Move = "";   // endless surprise (MoveKinds): how it arrives, picture only
        /// The upper level (Moves.Span): metres the thing runs on along the lane from its front, the line's height, the plank
        /// ramp's length before the front. A coin's height above the street (0 on the street).
        public float Length, Height, RampLen;
        /// A run of parked buses rather than cars (Upper.BusProfile).
        public bool Bus;
    }

    public enum Phase { Training, Story, Grandma, Result }

    /// ONE director owns every source of damage, timer and event in the Hara demo (Design/01-Port.md, 02-Play.md).
    /// It is stepped at a fixed tick, so the same inputs at 30, 60, 90 or 120 Hz give the same outcome.
    public sealed class HaraDirector
    {
        public const float Tick = 1f / 120f;
        public readonly HaraData Data;
        public readonly RunnerSim Runner = new RunnerSim();
        public readonly InputBuffer Buffer = new InputBuffer();
        public readonly List<Hazard> Hazards = new List<Hazard>();
        public readonly List<string> Events = new List<string>();      // drained by presentation (voice, UI, camera)
        public readonly List<string> Log = new List<string>();         // seed + inputs + results, for repro
        public readonly FairGenerator Gen;

        public float Clock;            // authored gameplay seconds (held during failed training)
        public int Ticks;              // fixed ticks simulated, including training holds
        public float Real => (float)(Ticks / 120.0);
        public Phase Phase = Phase.Training;
        public int Step;               // training step 0..3: move, jump, slide, dodge
        public bool StepDone;
        public int TrainingRetries;
        public bool TutorialComplete;
        public float Gap = RunRules.StartGap;
        public float Anger;            // 0..100
        public int AngerBand => Math.Min(4, (int)(Anger / 20f));
        public int Score, Coins, Combo, BestCombo;
        public float ComboIdle;
        public string RouteId = "";
        public bool RouteClean = true, RouteBonusPaid, BellTaken;
        public bool Caught; public string LossCause = "", PrankCause = "";
        public bool Girl;
        double _accum;
        float _reprompt, _nextRow = 64f, _stepStartLanes;
        int _nextId = 1;
        readonly HashSet<string> _fired = new HashSet<string>();

        static readonly string[] Steps = { "move", "jump", "slide", "dodge" };

        public HaraDirector(HaraData data, uint seed, bool skipTraining = false)
        {
            Data = data; Gen = new FairGenerator(seed, 0.35f);
            Log.Add("seed " + seed);
            if (skipTraining) { Clock = 20f - Tick * 0.5f; Phase = Phase.Story; Fire("countdown"); }
            else BeginStep(0);
        }

        public float Speed => Phase == Phase.Training || Clock < 20 ? RunRules.StartSpeed : RunRules.Speed(Clock - 20);
        /// Where the demo is on the RunRules speed curve; endless after the story carries on from here.
        public float SpeedCurveTime => Phase == Phase.Training || Clock < 20 ? 0f : Clock - 20f;
        public bool Finished => Phase == Phase.Result;
        public float Multiplier => 1f + Math.Min(4, Combo / 5);

        public void Input(Act a)
        {
            if (a == Act.None || Finished) return;
            Buffer.Push(a, Real);
            Log.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture, "in {0:0.000} {1}", Real, a));
        }

        /// Advance by real frame time; runs as many fixed ticks as fit.
        public void Update(float dt)
        {
            _accum += Math.Min(dt, 0.25);
            while (_accum >= 1.0 / 120.0 - 1e-9 && !Finished) { _accum -= 1.0 / 120.0; Tick1(); }
        }

        void Tick1()
        {
            Ticks++;
            var a = Buffer.Take(Real, Runner.CanDo);
            if (a != Act.None) Runner.Do(a);
            Runner.Step(Tick);

            float v = Speed;
            for (int i = Hazards.Count - 1; i >= 0; i--)
            {
                var h = Hazards[i];
                h.Dist -= v * Tick;
                if (!h.Resolved && h.Dist <= 0) Resolve(h);
                if (h.Dist < -12) Hazards.RemoveAt(i);
            }

            ComboIdle += Tick;
            if (ComboIdle >= RunRules.ComboIdle && Combo > 0) { Combo = 0; Fire("combo_reset"); }

            if (Phase == Phase.Training) TrainingTick();
            else StoryTick();
        }

        // ---------- training: one prompt, one target, clock held at the boundary until success ----------
        void BeginStep(int s)
        {
            Step = s; StepDone = false; _reprompt = 0; _stepStartLanes = Runner.LaneChanges;
            Clock = s * 5f;
            Fire("prompt:" + Steps[s]);
            SpawnTrainingProp();
        }

        void SpawnTrainingProp()
        {
            Hazards.RemoveAll(h => h.Training);
            float d = RunRules.StartSpeed * 2.5f;
            switch (Steps[Step])
            {
                case "move": Add(HazType.Pickup, Runner.Lane == 1 ? 2 : 1, d, true); break;
                case "jump": Add(HazType.Box, Runner.Lane, d, true); break;
                case "slide": Add(HazType.Rug, Runner.Lane, d, true); break;
                case "dodge": var t = Add(HazType.Throw, Runner.Lane, d, true); t.Warn = 2.5f; Fire("throw_warning"); break;
            }
        }

        void TrainingTick()
        {
            var beat = Data.Beats[Step];
            if (Steps[Step] == "move" && !StepDone && Runner.LaneChanges > _stepStartLanes) Succeed();
            if (Clock < beat.End - Tick) { Clock += Tick; }
            else if (!StepDone)
            {
                // held at the boundary: re-prompt every 2 s and reset the prop; input stays live
                Clock = beat.End - Tick;
                _reprompt += Tick;
                if (_reprompt >= 2f) { _reprompt = 0; Fire("prompt:" + Steps[Step]); if (!Hazards.Exists(h => h.Training && !h.Resolved)) { TrainingRetries++; SpawnTrainingProp(); } }
            }
            if (StepDone && Clock >= beat.End - Tick)
            {
                if (Step < 3) BeginStep(Step + 1);
                else
                {
                    TutorialComplete = true; Fire("tutorial_complete");
                    Clock = 20f - Tick * 0.5f; Phase = Phase.Story; Hazards.RemoveAll(h => h.Training);
                }
            }
        }

        void Succeed() { if (StepDone) return; StepDone = true; Fire("success:" + Steps[Step]); Hazards.RemoveAll(h => h.Training && !h.Resolved); }

        // ---------- story beats 20..90 ----------
        void StoryTick()
        {
            float prev = Clock; Clock += Tick;
            bool At(float t) => prev < t && Clock >= t;
            float lead(float sec) => Speed * sec;   // distance that arrives in `sec` seconds

            if (At(20)) { Fire("beat:bakery"); Fire("cue:" + Data.Get("bakery").Cue); }
            // bakery: single obstacles with 1.5 s visible approach, pickups along a reachable lane
            if (At(20.5f)) Add(HazType.Box, 1, lead(1.5f));
            if (At(23.5f)) Add(HazType.Rug, 0, lead(1.5f));
            if (At(26.5f)) Add(HazType.Box, 2, lead(1.5f));
            for (int i = 0; i < 3; i++) if (At(21f + i * 2.5f)) Add(HazType.Pickup, 1, lead(2f));

            if (At(30)) { Fire("beat:fork"); Fire("cue:" + Data.Get("fork").Cue); }
            if (At(35))
            {
                var route = Runner.Lane == 0 ? Data.Routes[0] : Data.Routes[1];   // left = stairs; middle or right = market
                RouteId = route.Id; Fire("route:" + RouteId); Fire("voice:" + (RouteId == "stairs" ? "stairs" : "market"));
            }
            if (RouteId.Length > 0 && Clock >= 35 && Clock < 55)
            {
                var route = Data.RouteById(RouteId);
                float[] times = { 4, 10, 16 };
                for (int i = 0; i < 3; i++)
                {
                    if (!At(35 + times[i] - 1.5f)) continue;
                    var act = route.Actions[i];
                    if (act == Act.Jump) { var h = Add(HazType.Box, 1, lead(1.5f)); h.AllLanes = true; h.Tag = "route"; }
                    else if (act == Act.Slide) { var h = Add(HazType.Rug, 1, lead(1.5f)); h.AllLanes = true; h.Tag = "route"; }
                    else { var h = Add(HazType.Melon, Runner.Lane, lead(1.5f)); h.Tag = "route"; h.Warn = 1.5f; }   // rolling melon, clear opening
                    if (act == Act.Jump && RouteId == "stairs") Fire("rail_slide_after_jump");
                }
            }
            if (At(55))
            {
                if (RouteClean && !RouteBonusPaid && RouteId.Length > 0) { RouteBonusPaid = true; Score += Data.RouteById(RouteId).Bonus; Fire("route_bonus:" + RouteId); }
                Fire("beat:merge"); Fire("voice:merge");
            }
            if (At(57f)) Add(HazType.Bell, 2, lead(2.5f));   // optional doorbell on the outside lane, after 2 clear seconds
            if (At(62)) { Fire("beat:prank"); Gen.Reset(Runner.Lane); _nextRow = 63f; }
            // procedural rows 63..73 and 76..83, never over the authored throw or the ending
            if (Clock >= _nextRow && ((Clock >= 63 && Clock < 72.5f) || (Clock >= 76 && Clock < 83)))
            {
                float gapSec = 1.35f - 0.1f * AngerBand * 0.5f;
                var row = Gen.NextRow(gapSec);
                for (int l = 0; l < 3; l++) if (row.Lanes[l].HasValue) Add(row.Lanes[l].Value, l, lead(1.6f)).Tag = "row";
                Log.Add("row " + Clock.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " " + row);
                _nextRow = Clock + gapSec;
            }
            if (At(74)) { Fire("beat:chase"); Fire("voice:first_throw"); var t = Add(HazType.Throw, Runner.Lane, lead(1.2f)); t.Warn = 1.2f; Fire("throw_warning"); }
            if (At(85)) { Phase = Phase.Grandma; Fire("beat:grandma"); Fire(Girl ? "voice:finish_girl" : "voice:finish"); Hazards.RemoveAll(h => !h.Resolved && h.Type != HazType.Pickup); }
            if (Clock >= Data.Duration) { Phase = Phase.Result; Fire("result"); }

            Gap = Math.Min(RunRules.MaxGap, Gap + 0.6f * Tick);
        }

        // ---------- hazards ----------
        Hazard Add(HazType t, int lane, float dist, bool training = false)
        {
            var h = new Hazard { Id = _nextId++, Type = t, Lane = lane, Dist = dist, Training = training };
            Hazards.Add(h); return h;
        }

        bool InLane(Hazard h) => h.AllLanes || Math.Abs(Runner.X - RunRules.LaneX(h.Lane)) < 0.95f;

        void Resolve(Hazard h)
        {
            h.Resolved = true;
            bool inLane = InLane(h);
            switch (h.Type)
            {
                case HazType.Pickup:
                    if (inLane) { Coins++; Fire("coin"); }
                    return;
                case HazType.Bell:
                    if (inLane && !BellTaken) { BellTaken = true; Anger = Math.Min(100, Anger + 20); Score += 100; PrankCause = "bell"; Fire("bell"); Fire("voice:bell"); }
                    return;
            }
            bool clear;
            switch (h.Type)
            {
                case HazType.Box: clear = !inLane || Runner.FeetY >= RunRules.BoxClear; break;
                case HazType.Rug: clear = !inLane || Runner.HeadY <= RunRules.RugClear; break;
                default: clear = !inLane; break;   // wall, throw, melon: change lane
            }
            h.Cleared = clear;
            if (h.Training)
            {
                if (clear && inLaneAtSpawnMatters(h)) Succeed();
                else if (!clear) { TrainingRetries++; _reprompt = 0; Fire("retry:" + Steps[Step]); SpawnTrainingProp(); }
                return;
            }
            if (clear)
            {
                Combo++; BestCombo = Math.Max(BestCombo, Combo); ComboIdle = 0;
                Score += (int)(10 * Multiplier);
                if (h.Type == HazType.Throw) { Anger = Math.Max(0, Anger - 5); Fire("perfect_dodge"); }
                else if (h.Type == HazType.Box || h.Type == HazType.Rug) { if (inLane) { Anger = Math.Max(0, Anger - 5); Fire("skill"); } }
            }
            else
            {
                Combo = 0; ComboIdle = 0;
                if (h.Tag == "route") RouteClean = false;
                Gap -= RunRules.HitGapLoss; LossCause = h.Type.ToString(); Anger = Math.Min(100, Anger + 5);
                Fire("hit:" + h.Type);
                if (Gap <= 0) { Gap = 0; Caught = true; Phase = Phase.Result; Fire("caught"); }
            }
        }

        // a training prop counts only when the runner actually performed the move it teaches
        bool inLaneAtSpawnMatters(Hazard h)
        {
            switch (h.Type)
            {
                case HazType.Box: return InLane(h);       // jumped over it, not walked round it
                case HazType.Rug: return InLane(h);
                case HazType.Throw: return true;          // dodged after the marked warning
                default: return true;
            }
        }

        void Fire(string e)
        {
            Events.Add(e);
            Log.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture, "ev {0:0.000} {1:0.00} {2}", Real, Clock, e));
        }

        public bool Fired(string prefix) { foreach (var l in Log) if (l.Contains(" " + prefix)) return true; return false; }
    }
}
