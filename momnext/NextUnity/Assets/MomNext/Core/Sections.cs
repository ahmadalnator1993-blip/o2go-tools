// Endless street plan: modular sections, intense/breathing alternation and the event rotation (Design/04-Roadmap.md, step 1).
// Pure C#, no engine types. Everything is a function of the seed and the start state, never of the frame rate or of play.
using System;
using System.Collections.Generic;

namespace MomNext.Core
{
    /// Parking (Ahmad 18 Dec): a street of parked cars to run across, plank ramps up onto them, a washing line to hang from
    /// and balloons; the upper level (Upper.cs).
    /// Stairs, GasTruck and Souk (deep study #26): a stepped street going down, a parked gas-cylinder lorry to run along the
    /// top of, and a crowded market (Sections.Play.cs).
    public enum SectionKind { Straight, Bend, Courtyard, Rooftop, Restaurant, Clothesline, Parking, Stairs, GasTruck, Souk }
    public enum Intensity { Breathing, Intense }
    /// Aunt and Uncle are not in the rotation: they join the chase once (aunt from 26 s, uncle from 42 s) and stay behind Mom.
    public enum EventKind { None, Wedding, Cat, Aunt, Uncle, Dad, School, Rain, Blackout, Fruit, Hide, Sister, Chips, Football, Neighbour, Teta, Storm, TetaHouse }

    /// Speed and distance on the run's clock in closed form, so a planned arrival time maps to one exact spot on the street
    /// at every frame rate. Piecewise-constant acceleration (runner study v3 d): endless runs through three speed bands
    /// (13 -> 18 -> 24 -> 30 m/s, quick then slower, like Canabalt's tiers); a stage starts at its own speed and speeds up
    /// 0.20 m/s every second to its start + 6 m/s. Never above RunRules.MaxSpeed.
    public sealed class Kinematics
    {
        public readonly double V0, A, CapT, Top;
        readonly double[] _t0, _v0, _a, _d0;   // each segment: start time, start speed, acceleration, distance at its start

        /// Endless. carryT: where on the Hara demo's curve (RunRules.Speed) the run starts (0 from the menu, the story's
        /// curve time after the demo); the endless bands go on from that speed. hold: keep the start speed (used to measure
        /// the start difficulty).
        public Kinematics(double carryT, bool hold)
            : this(Math.Max(GameConfig.EndlessStartSpeed, Math.Min(RunRules.DemoMaxSpeed, RunRules.StartSpeed + RunRules.Accel * Math.Max(0, carryT))),
                   hold ? new double[0] : new double[] { GameConfig.EndlessBand1, GameConfig.EndlessBand2, GameConfig.EndlessTopSpeed },
                   hold ? new double[0] : new double[] { GameConfig.EndlessAccel1, GameConfig.EndlessAccel2, GameConfig.EndlessAccel3 }) { }

        /// A curve from v0 that accelerates at accel[i] until it reaches top[i], band after band, then holds.
        public Kinematics(double v0, double[] tops, double[] accel)
        {
            V0 = Math.Min(RunRules.MaxSpeed, v0);
            var t0 = new List<double>(); var vs = new List<double>(); var a = new List<double>(); var d0 = new List<double>();
            double t = 0, v = V0, d = 0;
            for (int i = 0; i < tops.Length; i++)
            {
                double top = Math.Min(RunRules.MaxSpeed, tops[i]);
                if (accel[i] <= 0 || v >= top - 1e-9) continue;
                double dur = (top - v) / accel[i];
                t0.Add(t); vs.Add(v); a.Add(accel[i]); d0.Add(d);
                d += v * dur + 0.5 * accel[i] * dur * dur; t += dur; v = top;
            }
            t0.Add(t); vs.Add(v); a.Add(0); d0.Add(d);   // the last one holds the top speed for ever
            _t0 = t0.ToArray(); _v0 = vs.ToArray(); _a = a.ToArray(); _d0 = d0.ToArray();
            A = _a[0]; CapT = t; Top = v;
        }

        /// A campaign stage: its own start speed, +GameConfig.StageAccel per second up to GameConfig.StageTopSpeed.
        public static Kinematics ForStage(double start)
            => new Kinematics(start, new double[] { GameConfig.StageTopSpeed((float)start) }, new double[] { GameConfig.StageAccel });

        int Seg(double t) { int i = _t0.Length - 1; while (i > 0 && t < _t0[i]) i--; return i; }

        public double Speed(double t)
        {
            if (t <= 0) return V0;
            int i = Seg(t); return _v0[i] + _a[i] * (t - _t0[i]);
        }

        public double Dist(double t)
        {
            if (t <= 0) return V0 * t;
            int i = Seg(t); double u = t - _t0[i];
            return _d0[i] + _v0[i] * u + 0.5 * _a[i] * u * u;
        }

        /// 0 at the endless start speed, 1 at the curve's top (the endless difficulty's speed half).
        public double SpeedFrac(double t)
        {
            double lo = GameConfig.EndlessStartSpeed, hi = Math.Max(lo + 1, Top);
            return Math.Max(0, Math.Min(1, (Speed(t) - lo) / (hi - lo)));
        }
    }

    public sealed class Section
    {
        public const float RoofHeight = 4.5f;
        public int Index; public SectionKind Kind; public Intensity Intensity;
        public double T0, T1, M0, M1;      // endless clock seconds, metres along the run
        public int Side;                     // bend: -1 left / +1 right (visual only). restaurant: shortcut lane 0 or 2
        public EventKind Event = EventKind.None;
        public int ShortcutRows;             // restaurant: rows actually placed in the shortcut lane
        public double RampUp, RampDown;      // rooftop: metres where the climb ends and the drop starts

        /// Visual ground height at a point of the run. Lanes stay at the same logical height; only the picture climbs.
        public float VisualHeight(double m)
        {
            if (Kind == SectionKind.Stairs)
            {   // the staircase street: a climb, a landing, then the flight goes down step by step (picture only)
                if (m <= M0 || m >= M1) return 0f;
                float top = EndlessPlanner.StairTop; int n = EndlessPlanner.StairSteps;
                if (m < RampUp) return (float)(top * (m - M0) / Math.Max(1e-3, RampUp - M0));
                if (m < RampDown) return top;
                int k = Math.Min(n - 1, (int)Math.Floor(n * (m - RampDown) / Math.Max(1e-3, M1 - RampDown)));
                return top * (n - 1 - k) / n;
            }
            if (Kind != SectionKind.Rooftop || m <= M0 || m >= M1) return 0f;
            if (m < RampUp) return (float)(RoofHeight * (m - M0) / Math.Max(1e-3, RampUp - M0));
            if (m > RampDown) return (float)(RoofHeight * (M1 - m) / Math.Max(1e-3, M1 - RampDown));
            return RoofHeight;
        }

        public override string ToString() => string.Format(System.Globalization.CultureInfo.InvariantCulture, "#{0} {1} {2} {3:0.00}-{4:0.00}s", Index, Intensity, Kind, T0, T1);
    }

    public sealed class PlannedRow
    {
        public double T, M;          // arrival on the endless clock and along the run
        public Row Row;
        public bool AllLanes;        // one wide object (roof gap, full washing line)
        public string Tag = "";
        public int TagLane = -1;     // >= 0: the tag belongs to that lane only (restaurant shortcut)
        public int Section;
        public float Warn;           // throws: seconds the slipper is in the air
        /// A surprise: one lane's hazard arrives on the move (Moves.Kinds). The lane and the answer are the same as a still
        /// one; only the picture differs, and it shows up at least MoveTell seconds before it reaches the kid.
        public string Move = ""; public int MoveLane = -1;
        /// The upper level (Moves.Span): metres a run of cars or a washing line goes on along its lane from this row.
        public float Length;
        /// A thing standing on a bus roof (runner study v3: the dish, the water tank, the roof sign): the roof's height.
        public float Height;
        /// Lanes under a parked run (or kept for a line, a prop or a minibus) when this row arrives: the street kid's lanes are the others.
        public bool[] Covered = new bool[3];
        public bool Mandatory => FairGenerator.Mandatory(Row);
    }

    /// The kinds of surprise a plain row's hazard can arrive as. Pure names for the picture and the sound; the rules stay
    /// those of the hazard type (Wall: change lane, Box: jump, Rug: slide).
    public static class MoveKinds
    {
        public const string Cart = "cart";        // the vegetable seller's cart rolls in from the pavement and stops across the lane
        public const string Walker = "walker";    // a neighbour crosses with her shopping bags
        public const string Oncoming = "oncoming";// a handcart of gas cylinders coming the wrong way down the lane
        public const string Drop = "drop";        // a flower pot or a melon falls off a balcony and lands in the lane (jump it)
        public const string Sheet = "sheet";      // a blanket drops from a washing line and hangs low (slide under)
        // runner study v3 (c), the introduction schedule: a gas cylinder rolling down Watermelon Hill (stage 9), a taxi door
        // swinging open (stage 10), a handcart slowing down in the kid's lane (stage 17). Same answer as a cart: change lane.
        public const string Roll = "roll", Door = "door", SlowCart = "slowcart";
        public static string For(HazType t, float r)
        {
            switch (t)
            {
                case HazType.Wall: return r < 0.4f ? Cart : r < 0.7f ? Walker : Oncoming;
                case HazType.Box: return Drop;
                case HazType.Rug: return r < 0.5f ? Sheet : null;
            }
            return null;
        }
    }

    /// A run of parked cars or buses in one lane (runner study v3 a), as the plan placed it.
    public sealed class PlannedRun
    {
        public int Lane, Section; public string Kind = "cars";   // cars | bus
        public bool Bus, Ramp, Hop, RoofHazard;                  // Hop: a bus stretch after a roof gap (jump onto it from the last roof)
        public Street.Way Way;                                   // a bus run's way up
        public double T, M, EndT, EndM, WayT, WayM;              // front bumper; last bumper; where the way up starts
        public float Length;
        public int Beside = -1;                                  // the lane of the oncoming minibus that comes beside it, or -1
        public override string ToString() => string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0} lane {1} {2:0.0}-{3:0.0} m {4}", Kind, Lane, M, EndM, Bus ? Way.ToString() : Ramp ? "ramp" : "plain");
    }

    public sealed class PlannedPickup
    {
        public double T, M; public int Lane; public int Section;
        /// Height above the street: 0 on the street, a car roof, along a washing line, up with the balloons.
        public float Y;
        /// null: a coin. Otherwise a food (Core/Cast.cs Foods): the sister's bribes, Abu Samir's chips.
        public string Food;
        /// Not a coin: "letter" (the golden letter token) or "auntie" (a spotter at her window), Sections.Play.cs.
        public string Special;
    }

    public sealed class PlannedEvent
    {
        public EventKind Kind; public double T0, T1; public int Variant; public int Section;
        public string Id => Kind.ToString().ToLowerInvariant();
        /// Dad's event: Variant = Dad's lane (0..2), +4 when he will hand the kid over to Mom after 3 s (35 %).
        public bool DadHelps => Kind == EventKind.Dad && Variant < 4;
        /// The lane the event's spot is in (Dad, the hiding place, the football, the wedding's free lane, chips), or -1.
        public int Lane => Kind == EventKind.Dad ? Variant % 4 : Kind == EventKind.Hide ? Variant % 3
            : Kind == EventKind.Football || Kind == EventKind.Wedding || Kind == EventKind.Chips ? Variant : -1;
        /// Hide: 0 behind a water tank, 1 inside a cardboard box.
        public int HideKind => Kind == EventKind.Hide ? Variant / 3 : 0;
    }

    /// Lays the street out ahead of the runner, section by section, from a seed.
    /// Intense and breathing-room sections alternate. Events only run inside breathing sections, with clear seconds on both
    /// sides, so no event ever overlaps a mandatory manoeuvre. Every row that can hurt passes FairGenerator.Survivors.
    public sealed partial class EndlessPlanner
    {
        public const double Tick = 1.0 / 120.0;
        public const double EventLead = 1.2, EventTail = 1.5;   // clear seconds between an event and the intense sections round it
        public const double RampMetres = 2200;                   // density keeps rising over the first 2.2 km
        public const double EndlessFloor = 0.14;                 // the first street is never empty
        public const double StageWarmUp = 6.6;                   // a stage's opening seconds with nothing to hit
        public const double AuthoredSpacing = 1.05;             // generated rows keep this far from set-piece rows

        public readonly uint Seed;
        public readonly Kinematics Kin;
        public readonly bool Hold, AfterStory;
        public readonly FairGenerator Gen;
        public readonly List<Section> Sections = new List<Section>();
        public readonly List<PlannedRow> Rows = new List<PlannedRow>();
        public readonly List<PlannedPickup> Pickups = new List<PlannedPickup>();
        public readonly List<PlannedEvent> Events = new List<PlannedEvent>();
        /// The rows with an oncoming minibus, in order (EndlessDirector honks for each).
        public readonly List<PlannedRow> MinibusRows = new List<PlannedRow>();
        public int DroppedRows;              // authored or event rows left out because they would have been unfair
        public double PlannedUntil => _end;

        readonly Rng _rng;
        readonly float _heldDifficulty;
        double _end, _lastRowT = -100;
        bool _nextIntense;
        SectionKind _pendingIntense = SectionKind.Straight, _lastSpecial = SectionKind.Straight;
        int _pendingSide = 2, _breathingCount, _intenseCount, _choices, _lastStairsIdx = -10; bool _streetAfter;
        readonly List<EventKind> _bag = new List<EventKind>();
        EventKind _lastEvent = EventKind.None;

        static readonly EventKind[] AllEvents =
        {
            EventKind.Wedding, EventKind.Cat, EventKind.Dad, EventKind.School, EventKind.Rain, EventKind.Blackout, EventKind.Fruit,
            EventKind.Hide, EventKind.Sister, EventKind.Chips, EventKind.Football, EventKind.Neighbour, EventKind.Teta,
        };

        /// From the menu nothing happens before 26 s (the first event is the aunt joining); the uncle joins from 42 s.
        /// After the story the run is already 90 s old, so they join at the first two events.
        public const double FirstEventAt = 26, UncleFrom = 42;
        /// Clock when the aunt and the uncle joined the chase (their event's start), -1 until then.
        public double AuntAt = -1, UncleAt = -1;
        /// Mom's throws in plain intense streets: thrower and weapon chances (web game: weapons 22 % after 25 s).
        public const float AuntThrows = 0.25f, UncleThrows = 0.2f, WeaponChance = 0.22f; public const double WeaponsFrom = 25;
        public int MomThrows;
        /// The flying-slipper storm: Mom's boss moment. From 70 s (or the second event after the story), then every 75 s or so,
        /// she throws five marked slippers in a row and a double one at the end; one lane is always clear. Get through it
        /// untouched and the run pays a bonus (EndlessDirector.StormBonus).
        public const double StormFrom = 70, StormEvery = 75, StormLength = 7.5;
        public double LastStormAt = -1; public int Storms;

        int _startLane = 1;
        public EndlessPlanner(uint seed, double carryT, int startLane, bool hold = false, bool afterStory = false)
            : this(seed, new Kinematics(carryT, hold), startLane, hold, afterStory) { }

        EndlessPlanner(uint seed, Kinematics kin, int startLane, bool hold, bool afterStory)
        {
            Seed = seed; Hold = hold; AfterStory = afterStory;
            Kin = kin;
            _rng = new Rng(seed * 2654435761u ^ 0x5bd1e995u);
            Gen = new FairGenerator(seed ^ 0x27d4eb2fu, 0f);
            Gen.Reset(Math.Max(0, Math.Min(2, startLane))); _startLane = Math.Max(0, Math.Min(2, startLane));
            _heldDifficulty = (float)LiveDifficulty(0);
        }

        /// A campaign stage (Campaign.cs): its own seed, start speed, difficulty from D0 to D1 over its length, its set pieces
        /// and its events in order, and a clear run-in before the finish line.
        public readonly StagePlan Level;
        public EndlessPlanner(StagePlan level, int startLane = 1)
            : this(level.Def.Seed(level.Hard), Kinematics.ForStage(level.Def.StartSpeed(level.Hard)), startLane, false, false)
        { Level = level; }
        /// Metres where the street stops getting rows or coins (the finish line minus its run-in).
        public double QuietFrom => Level == null ? double.PositiveInfinity : Level.Metres - StagePlan.RunIn;
        public int CoinsBeforeFinish { get { int n = 0; foreach (var p in Pickups) if (p.Food == null && p.Special == null && p.M < QuietFrom) n++; return n; } }

        /// 0..1. Half from the RunRules speed curve, half from distance run, so it keeps rising after the top speed.
        public float Difficulty(double t) => Hold ? _heldDifficulty : (float)LiveDifficulty(t);

        double LiveDifficulty(double t)
        {
            if (Level != null)
                return Math.Max(0, Math.Min(1, Level.D0 + (Level.D1 - Level.D0) * Math.Min(1.0, Math.Max(0, Kin.Dist(t)) / Math.Max(1, Level.Metres))));
            // Ahmad 18 Dec («اللعبة كتير سهلة... شوف كيف المراحل بتصعب»): the street starts already busy and is at full
            // pressure after about 2 km, the way the big runners tighten within the first minutes
            double d = EndlessFloor + (1 - EndlessFloor) * (0.5 * Kin.SpeedFrac(t) + 0.5 * Math.Min(1.0, Math.Max(0, Kin.Dist(t)) / RampMetres));
            return Math.Max(0, Math.Min(1, d));
        }

        public static double EventDuration(EventKind e)
        {
            switch (e)
            {
                case EventKind.Wedding: return 5;
                case EventKind.Cat: return 3;
                case EventKind.Aunt: return 5;
                case EventKind.Uncle: return 5;
                case EventKind.Dad: return 4;
                case EventKind.School: return 5.5;
                case EventKind.Rain: return 6;
                case EventKind.Blackout: return 6;
                case EventKind.Fruit: return 4.5;
                case EventKind.Hide: return 4.5;
                case EventKind.Sister: return 3;
                case EventKind.Chips: return 3.5;
                case EventKind.Football: return 4;
                case EventKind.Neighbour: return 5;
                case EventKind.Teta: return 4;
                case EventKind.Storm: return StormLength;
                case EventKind.TetaHouse: return TetaHouseLength;
            }
            return 0;
        }

        public void PlanUntil(double t)
        {
            while (_end < t)
            {
                if (_nextIntense) { PlanIntense(); _nextIntense = false; }
                else if (_streetAfter && (Level == null || Kin.Dist(_end) < QuietFrom - 160))
                {   // runner study v3 a: down the stairs or out of the souk, the street with its parked runs goes straight on
                    // (no rest in between: the stairs and the souk have nothing to climb along them)
                    _streetAfter = false; _pendingIntense = SectionKind.Straight; PlanIntense();
                }
                else { _streetAfter = false; PlanBreathing(); _nextIntense = true; }
            }
        }

        public Section SectionAtTime(double t)
        {
            for (int i = Sections.Count - 1; i >= 0; i--) if (Sections[i].T0 <= t) return Sections[i];
            return Sections.Count > 0 ? Sections[0] : null;
        }

        public float VisualHeightAt(double m)
        {
            for (int i = Sections.Count - 1; i >= 0; i--)
            {
                var s = Sections[i];
                if (s.M0 <= m) return m < s.M1 ? s.VisualHeight(m) : 0f;
            }
            return 0f;
        }

        // ---------------------------------------------------------------- sections

        struct Slot
        {
            public double T; public bool Base; public Row Row; public bool AllLanes; public string Tag; public int TagLane; public float Warn; public float Length;
            public string Move; public int MoveLane;   // a set piece's own surprise (the souk's shoppers): MoveKinds
            public int Own;              // lane + 1 of the parked run (or bonus prop) this row belongs to: not covered for it; 0 none
            public PlannedRun Run;       // the run whose front this row is
            public object Key, Need;     // Need: a row (by its Key) that must be in the plan for this one to be (the bus's way up, the minibus's ramp)
            public bool Beat, Filler;    // made when processed: a row that needs an answer, or one thing in one lane
            public float Height;         // a roof thing's height
        }

        static Slot Authored(double t, Row r, string tag, bool allLanes = false, int tagLane = -1, float warn = 0)
            => new Slot { T = t, Row = r, Tag = tag, AllLanes = allLanes, TagLane = tagLane, Warn = warn };

        static Row One(int lane, HazType t) { var r = new Row(); r.Lanes[lane] = t; return r; }
        static Row All(HazType t) { var r = new Row(); r.Lanes[0] = r.Lanes[1] = r.Lanes[2] = t; return r; }

        int _setIdx;   // the next entry of a stage's own set list
        readonly HashSet<SectionKind> _setsUsed = new HashSet<SectionKind>();

        SectionKind ChooseIntense()
        {
            double t = _end, m = Kin.Dist(t), stage = StageAt(t);
            float maxGap = Street.MaxGap(stage);
            int nth = _choices++;   // the streets straight after the stairs and the souk are not chosen here
            if (nth == 0) return SectionKind.Parking;   // the first plank and the first bus come straight after the warm-up
            if (Level != null && Level.Def.Sets != null && Level.Def.Sets.Length > 0)
            {   // the stages (runner study v3): the street with its parked cars and buses most of the time, the stairs streets
                // spread over the stage (one from stage 3, up to three), the stage's own set pieces every third stretch, and the
                // gas lorry or the souk now and then
                int id = Level.Def.Id, want = Street.StairsStreets(id) + (Level.Hard && id >= 3 ? 1 : 0);
                // from tier 3 one stairs set piece a stage (two when hard): the others are stairs up the back of a bus
                int setWant = Street.Tier(id) >= 2 ? Math.Min(want, Level.Hard ? 2 : 1) : want;
                if (StairsPlanned < setWant && StairsPlanned + BusStairsPlanned < want && m >= 60 + (QuietFrom - 160) * (StairsPlanned + BusStairsPlanned + 0.15) / want && m < QuietFrom - 110) { StairsPlanned++; return SectionKind.Stairs; }
                if (nth % 4 == 2)
                {   // the stage's own set pieces, each once (its streets are the stage's look); the rest is the street
                    while (_setIdx < Level.Def.Sets.Length)
                    {
                        var k = Level.Def.Sets[_setIdx++];
                        if ((k == SectionKind.Straight || k == SectionKind.Bend) || Long(k, maxGap) || _setsUsed.Contains(k)) continue;
                        _setsUsed.Add(k); return k;
                    }
                }
                if (nth == 1 && (id % 3 == 0 || Level.Hard)) { var k = NewSets[1 + (id / 3) % 2]; return Long(k, maxGap) ? SectionKind.Bend : k; }
                return nth % 2 == 0 ? SectionKind.Parking : (id % 2 == 0 ? SectionKind.Bend : SectionKind.Straight);
            }
            if (m >= _nextStairsM && m > 300 && t - _lastStairsT >= 22 && _intenseCount - _lastStairsIdx >= 3)
            {
                _lastStairsIdx = _intenseCount;   // endless: a stairs street about every 500 m (and never within 22 s of the last one)
                _nextStairsM = m + Street.EndlessStairsEvery * (0.8 + 0.4 * _rng.Value()); StairsPlanned++; _lastStairsT = t;
                _lastSpecial = SectionKind.Stairs; return SectionKind.Stairs;
            }
            int roll = _rng.Range(0, 100);
            var kk = roll < 14 ? SectionKind.Straight : roll < 26 ? SectionKind.Bend : roll < 34 ? SectionKind.Rooftop : roll < 41 ? SectionKind.Clothesline
                  : roll < 48 ? SectionKind.Restaurant : roll < 86 ? SectionKind.Parking : roll < 93 ? SectionKind.GasTruck
                  : SectionKind.Souk;   // the street with its parked runs is the most common; the set pieces in between
            if (kk >= SectionKind.Rooftop && kk != SectionKind.Parking)
            {   // the first 800 m are the street with its buses (runner study v3 a: the vehicles first); set pieces after
                if (kk == _lastSpecial || Long(kk, maxGap) || m < 800) kk = SectionKind.Parking;     // never the same set piece twice running
                else _lastSpecial = kk;
            }
            return kk;
        }

        /// A set piece with nothing to climb that would run past the tier's longest stretch without a parked vehicle.
        static bool Long(SectionKind k, float maxGap)
        {
            switch (k)
            {
                case SectionKind.Souk: return 6 > maxGap - 1.5;
                case SectionKind.Clothesline: return 7.5 > maxGap - 1.5;
                case SectionKind.Restaurant: return 7 > maxGap - 1.5;
            }
            return false;
        }

        EventKind NextEvent()
        {
            if (_bag.Count == 0)
            {
                _bag.AddRange(AllEvents);
                for (int i = _bag.Count - 1; i > 0; i--) { int j = _rng.Range(0, i + 1); var x = _bag[i]; _bag[i] = _bag[j]; _bag[j] = x; }
                if (_bag[0] == _lastEvent) { var x = _bag[0]; _bag[0] = _bag[_bag.Count - 1]; _bag[_bag.Count - 1] = x; }
            }
            var e = _bag[0]; _bag.RemoveAt(0); _lastEvent = e; return e;
        }

        void PlanBreathing()
        {
            double t0 = _end; int idx = Sections.Count;
            _pendingIntense = ChooseIntense();
            if (_pendingIntense == SectionKind.Restaurant) _pendingSide = _rng.Value() < 0.5f ? 0 : 2;

            SectionKind kind;
            if (_pendingIntense == SectionKind.Restaurant) kind = SectionKind.Bend;          // the shortcut is visible from the bend before it
            else if (idx == 0 && AfterStory) kind = SectionKind.Courtyard;                     // grandma's courtyard
            else { int r = _rng.Range(0, 3); kind = r == 0 ? SectionKind.Straight : r == 1 ? SectionKind.Bend : SectionKind.Courtyard; }

            var s = new Section { Index = idx, Kind = kind, Intensity = Intensity.Breathing, T0 = t0 };
            if (kind == SectionKind.Bend) s.Side = _pendingIntense == SectionKind.Restaurant ? (_pendingSide == 0 ? -1 : 1) : (_rng.Value() < 0.5f ? -1 : 1);

            // deep study: a safe warm-up - the first street opens with a coin trail and nothing to hit for three seconds
            // play study #4: every stage opens with a longer warm-up (about 7 s) while Mom winds up
            bool warm = idx == 0 && !AfterStory;
            double warmClear = Level != null ? StageWarmUp : 3.2;
            // short breaths: the street never goes quiet for long; rests get shorter with the tier (runner study v3 c: 5 s -> 3.5 s)
            double len = idx == 0 ? (AfterStory ? 4 : warm ? (Level != null ? StageWarmUp + 0.4 : 5) : 3) : Street.RestSeconds[TierAt(t0)] + _rng.Value() * 0.7;
            if (kind == SectionKind.Courtyard) len = Math.Max(len, 7);
            var ev = ChooseEvent(t0);
            double dur = EventDuration(ev);
            if (ev != EventKind.None) len = Math.Max(len, EventLead + dur + EventTail);
            s.T1 = t0 + len;
            s.Event = ev;

            var slots = new List<Slot>();
            PlannedEvent pe = null;
            if (ev != EventKind.None)
            {
                pe = new PlannedEvent { Kind = ev, T0 = t0 + EventLead, T1 = t0 + EventLead + dur, Section = idx };
                double e0 = pe.T0;
                switch (ev)
                {
                    case EventKind.Wedding:
                        {   // the dabke line fills two lanes; the free lane is where the coins run (the green circle)
                            int free = _rng.Range(0, 3); pe.Variant = free;
                            var r = new Row(); for (int l = 0; l < 3; l++) if (l != free) r.Lanes[l] = HazType.Dabke;
                            slots.Add(Authored(e0 + 1.6, r, "wedding"));
                            break;
                        }
                    case EventKind.Cat:
                        // the street cat runs between the kid and Mom and trips her: nothing in the kid's lanes
                        pe.Variant = _rng.Value() < 0.5f ? 0 : 2;
                        break;
                    case EventKind.Aunt:
                    case EventKind.Uncle:
                        {   // a relative joins Mom and throws, with the same marked warning as hers
                            string tag = ev == EventKind.Aunt ? "aunt" : "uncle"; double off = ev == EventKind.Aunt ? 0 : 0.1;
                            int a = _rng.Range(0, 3), b = (a + 1 + _rng.Range(0, 2)) % 3;
                            slots.Add(Authored(e0 + 1.5 + off, One(a, HazType.Throw), tag, warn: 1.5f));
                            slots.Add(Authored(e0 + 3.3 + off, One(b, HazType.Throw), tag, warn: 1.5f));
                            if (ev == EventKind.Aunt) AuntAt = e0; else UncleAt = e0;
                            break;
                        }
                    case EventKind.Dad:
                        {   // Dad waits in one lane; run into him and he grabs your hand (35 %: he hands you over after 3 s)
                            int lane = _rng.Range(0, 3); bool betray = _rng.Value() < 0.35f;
                            pe.Variant = lane + (betray ? 4 : 0);
                            slots.Add(Authored(e0 + 2.0, One(lane, HazType.Dad), "dad"));
                            break;
                        }
                    case EventKind.School:
                        for (int k = 0; k < 3; k++)
                        {   // the school gate's barriers (bags and bikes, no people) always leave at least one lane open
                            var r = new Row(); int l = _rng.Range(0, 3); r.Lanes[l] = HazType.Crowd;
                            if (_rng.Value() < 0.5f) r.Lanes[(l + 1 + _rng.Range(0, 2)) % 3] = HazType.Crowd;
                            slots.Add(Authored(e0 + 1.0 + 1.4 * k, r, "school"));
                        }
                        break;
                    case EventKind.Fruit:
                        for (int k = 0; k < 3; k++) slots.Add(Authored(e0 + 1.2 + 1.1 * k, One(_rng.Range(0, 3), HazType.Melon), "fruit"));
                        break;
                    case EventKind.Hide:
                        {   // a water tank or a cardboard box in one lane: be in that lane and you hide while Mom walks past
                            int lane = _rng.Range(0, 3), spot = _rng.Value() < 0.5f ? 0 : 1;
                            pe.Variant = lane + 3 * spot;
                            slots.Add(Authored(e0 + 1.0, One(lane, HazType.Hide), spot == 0 ? "tank" : "box"));
                            break;
                        }
                    case EventKind.Football:
                        {   // the street kids kick the ball down one lane; meet it and it flies back at the chasers
                            int lane = _rng.Range(0, 3); pe.Variant = lane;
                            slots.Add(Authored(e0 + 2.0, One(lane, HazType.Ball), "football"));
                            break;
                        }
                    case EventKind.Teta:
                        {   // grandma throws her sandal from her door (a marked throw); a hit means kisses, not a stumble
                            pe.Variant = _rng.Value() < 0.5f ? 0 : 2;
                            slots.Add(Authored(e0 + 2.2, One(_rng.Range(0, 3), HazType.Throw), "sandal", warn: 1.5f));
                            break;
                        }
                    case EventKind.Storm:
                        {   // five single slippers, each in a new lane, then two at once with one lane left; all marked 1.3 s ahead
                            int lane = _rng.Range(0, 3);
                            for (int k = 0; k < 5; k++)
                            {
                                slots.Add(Authored(e0 + 1.1 + 1.05 * k, One(lane, HazType.Throw), "storm", warn: 1.3f));
                                lane = (lane + 1 + _rng.Range(0, 2)) % 3;
                            }
                            int free = _rng.Range(0, 3); pe.Variant = free;
                            var r = new Row(); for (int l = 0; l < 3; l++) if (l != free) r.Lanes[l] = HazType.Throw;
                            slots.Add(Authored(e0 + 6.6, r, "storm", warn: 1.4f));
                            break;
                        }
                    case EventKind.Sister:
                    case EventKind.Neighbour:
                        pe.Variant = _rng.Value() < 0.5f ? 0 : 2;   // the side she comes from (picture only)
                        break;
                    case EventKind.Chips:
                        pe.Variant = _rng.Value() < 0.5f ? 0 : 2;   // Abu Samir's shop side; the chips bag lies in that lane
                        break;
                    // rain and blackout change the picture only; the rows stay what they are
                }
                Events.Add(pe);
            }

            for (double t = t0 + (warm ? warmClear : 0.9); t <= s.T1 - 0.6; t += 1.45 + _rng.Value() * 0.35)
            {
                if (pe != null && t >= pe.T0 - 0.8 && t <= pe.T1 + 0.8) continue;   // the event is the content
                slots.Add(new Slot { T = t, Base = true });
            }

            if (idx > 0 && _showcase && (pe == null || AlleyFits(pe.Kind))) LiveSlots(slots, t0 + 0.8, s.T1 - 0.6, StageAt(t0));   // the capture's showcase: the quiet rests have room for all of them
            if (idx > 0 && (pe == null || AlleyFits(pe.Kind))) Alley(slots, t0, s.T1, idx);   // the narrow alley (EndlessDirector.Live.cs): one lane at the rest's end
            if (idx > 0) Bridge(slots, s, t0, s.T1, idx);   // parked cars at its edges when nothing to climb would last too long
            // a rest that got no parked run (its event keeps the lanes): the next stretch is the street, not a set piece with
            // nothing to climb (runner study v3 a: never too long without a vehicle)
            bool parked = false; foreach (var x in slots) if (x.Run != null) { parked = true; break; }
            if (idx > 0 && !parked && (_pendingIntense == SectionKind.Souk || _pendingIntense == SectionKind.Clothesline || _pendingIntense == SectionKind.Restaurant))
                _pendingIntense = SectionKind.Parking;
            if (idx > 0 && pe == null && Level != null) Lines(slots, t0 + 0.4, s.T1 - 0.2, StageAt(t0));   // a washing line over a quiet rest
            if (idx > 0 && pe == null && s.T1 - t0 >= 4) Cats(slots, t0, s.T1 - t0, Difficulty(t0));   // a stray cat crossing a quiet rest
            int first = Rows.Count;
            _liveRest = idx > 0 && !warm;   // the rest's own rows may come alive too (EndlessDirector.Live.cs)
            Process(slots, idx, sparse: true);
            _liveRest = false;

            var coins = new List<PlannedPickup>();
            if (warm) Trail(coins, t0 + 0.6, 6, 0.3, _startLane, idx, first);
            if (warm && Level != null) Trail(coins, t0 + 3.4, 8, 0.3, -1, idx, first);
            if (ev == EventKind.TetaHouse)   // Teta's street: coins in every lane while Mom chats at her door
                for (int l = 0; l < 3; l++) Trail(coins, pe.T0 + 0.5, 12, 0.32, l, idx, first);
            if (ev == EventKind.Wedding) Trail(coins, pe.T0 + 0.6, 6, 0.35, pe.Variant, idx, first);
            if (ev == EventKind.Chips) AddFood(coins, pe.T0 + 1.6, pe.Variant, "chips", idx, first);
            if (ev == EventKind.Sister)
                for (int k = 0; k < 2; k++) AddFood(coins, pe.T0 + 1.2 + 1.3 * k, _rng.Range(0, 3), Cast.Bribes[_rng.Range(0, Cast.Bribes.Length)], idx, first);
            double ts = t0 + 0.8 + _rng.Value() * Math.Max(0, len - 3.2);
            Trail(coins, ts, Level != null ? 7 : 5, 0.3, -1, idx, first);
            if (Level != null && len > 4.5) Trail(coins, Math.Min(s.T1 - 1.8, ts + 2.4), 6, 0.3, -1, idx, first);   // stages: enough coins for the coin star
            UnderCoins(coins, first, idx);
            foreach (var al in AlleySpans) if (al[0] >= t0 && al[1] <= s.T1) Trail(coins, al[0] + 0.25, (int)((al[1] - al[0]) / 0.3), 0.3, (int)al[2], idx, first);   // coins along the alley
            Commit(coins);
            StageTopUp(t0, s.T1, idx, first);   // stages: keep pace with the coin star

            _breathingCount++;
            _end = s.T1; s.M0 = Kin.Dist(s.T0); s.M1 = Kin.Dist(s.T1);
            Sections.Add(s);
        }

        void PlanIntense()
        {
            double t0 = _end; int idx = Sections.Count;
            var kind = _pendingIntense;
            if (kind == SectionKind.GasTruck && Kin.Dist(t0 + 14) >= QuietFrom) kind = SectionKind.Straight;   // no lorry over a stage's finish line
            float D = Difficulty(t0);
            var s = new Section { Index = idx, Kind = kind, Intensity = Intensity.Intense, T0 = t0 };
            var slots = new List<Slot>();
            double len, fillFrom = t0 + 0.7, fillTo;
            switch (kind)
            {
                case SectionKind.Rooftop:
                    {   // up a stair ramp, two or three gaps between roofs (jump; the far roof shows the landing), then down
                        len = 8 + (D > 0.5f ? 2 : 0);
                        s.RampUp = Kin.Dist(t0 + 1.2); s.RampDown = Kin.Dist(t0 + len - 1.2);
                        slots.Add(Authored(t0 + 2.0, All(HazType.RoofGap), "roof", allLanes: true));
                        slots.Add(Authored(t0 + 4.4, All(HazType.RoofGap), "roof", allLanes: true));
                        if (D > 0.5f) slots.Add(Authored(t0 + 6.8, All(HazType.RoofGap), "roof", allLanes: true));
                        fillFrom = t0 + 1.6; fillTo = t0 + len - 1.4;
                        break;
                    }
                case SectionKind.Clothesline:
                    {   // low washing lines across the alley: full lines must be slid under, partial ones slid under or passed
                        len = 7.5;
                        slots.Add(Authored(t0 + 1.6, All(HazType.Laundry), "laundry", allLanes: true));
                        slots.Add(Authored(t0 + 2.95, Partial(HazType.Laundry), "laundry"));
                        slots.Add(Authored(t0 + 4.3, All(HazType.Laundry), "laundry", allLanes: true));
                        slots.Add(Authored(t0 + 5.65, Partial(HazType.Laundry), "laundry"));
                        fillTo = t0 + len - 0.4;
                        break;
                    }
                case SectionKind.Restaurant:
                    {   // optional shortcut through a restaurant on one side lane: table, hanging lamp, table, coins between
                        len = 7; int sc = _pendingSide; s.Side = sc;
                        int o1 = sc == 0 ? _rng.Range(1, 3) : _rng.Range(0, 2), o2 = sc == 0 ? _rng.Range(1, 3) : _rng.Range(0, 2);
                        var r1 = One(sc, HazType.Box);
                        var r2 = One(sc, HazType.Rug); r2.Lanes[o1] = HazType.Wall;
                        var r3 = One(sc, HazType.Box); r3.Lanes[o2] = HazType.Wall;
                        slots.Add(Authored(t0 + 1.6, r1, "shortcut", tagLane: sc));
                        slots.Add(Authored(t0 + 3.1, r2, "shortcut", tagLane: sc));
                        slots.Add(Authored(t0 + 4.6, r3, "shortcut", tagLane: sc));
                        fillTo = t0 + len - 0.4;
                        break;
                    }
                case SectionKind.Parking:
                case SectionKind.Straight:
                case SectionKind.Bend:
                    // the street (runner study v3): parked cars and buses along the lanes, the tier's rhythm on the open ones
                    len = PlanStreet(s, slots, t0, D, kind == SectionKind.Parking);
                    fillTo = t0 - 1;   // every row is placed by the street itself
                    _streetSection = true;
                    break;
                case SectionKind.Stairs:
                    len = PlanStairs(s, slots, t0, D);
                    fillFrom = t0 + 2.2; fillTo = t0 + len - 0.4;
                    _streetAfter = true;
                    break;
                case SectionKind.GasTruck:
                    len = PlanGasTruck(slots, t0, D);
                    fillTo = t0 - 1;   // placed by hand like the parked cars: the lorry's lane stays clear along it
                    break;
                case SectionKind.Souk:
                    len = PlanSouk(slots, t0, D);
                    fillTo = t0 - 1;
                    _streetAfter = true;
                    break;
                default:
                    {   // the courtyard is only a breathing section; anything else unknown is a plain street
                        len = 11 + 4 * D + _rng.Value() * 1.5;
                        fillTo = t0 + len - 0.4;
                        PlanMomThrows(slots, t0, len, D);
                        break;
                    }
            }
            s.T1 = t0 + len;

            double g0 = 1.04 - 0.34 * D;   // a row every 1.0 s at the start, every 0.7 s at full pace
            for (double t = fillFrom; t <= fillTo; t += g0 + _rng.Value() * 0.1)
            {
                bool near = false;
                foreach (var a in slots) if (!a.Base && Math.Abs(a.T - t) < AuthoredSpacing) { near = true; break; }
                if (!near) slots.Add(new Slot { T = t, Base = true });
            }

            int first = Rows.Count;
            Process(slots, idx, sparse: false);
            _streetSection = false;
            if (kind == SectionKind.Restaurant)
                for (int i = first; i < Rows.Count; i++) if (Rows[i].Tag == "shortcut") s.ShortcutRows++;

            var coins = new List<PlannedPickup>();
            bool street = kind == SectionKind.Parking || kind == SectionKind.Straight || kind == SectionKind.Bend;
            if (kind == SectionKind.Restaurant) Trail(coins, t0 + 0.8, 12, 0.35, s.Side, idx, first);
            else if (street || kind == SectionKind.GasTruck)
            {   // up on the roofs, along the lines, in the sky, and a trail or two down on the open street
                UpperCoins(coins, first, idx);
                if (street) { Trail(coins, t0 + 1.0 + _rng.Value() * Math.Max(0, len - 3), 5, 0.3, -1, idx, first); BaitCoins(coins, idx, first); }
            }
            else { Trail(coins, t0 + 1.0 + _rng.Value() * Math.Max(0, len - 3), 4, 0.3, -1, idx, first); if (kind == SectionKind.Souk) UpperCoins(coins, first, idx); else SpringCoins(coins, first, idx); }   // the souk's vans carry roof coins
            Specials(coins, s, idx, first);   // the golden letter and the spotter aunties
            UnderCoins(coins, first, idx);    // coins under every rug, sheet, shutter and barrier (EndlessDirector.Live.cs)
            if (street) Secret(s, first);     // a secret side alley now and then
            Commit(coins);
            StageTopUp(t0, s.T1, idx, first);   // stages: keep pace with the coin star

            _intenseCount++;
            _end = s.T1; s.M0 = Kin.Dist(s.T0); s.M1 = Kin.Dist(s.T1);
            if (kind == SectionKind.Rooftop || kind == SectionKind.Stairs)
            {   // up on the roofs, or up the stairs street to the roof-level landing: somewhere up all along
                UpSpans.Add(new[] { t0 + 0.6, s.T1 - 0.4 }); _lastUpEnd = Math.Max(_lastUpEnd, s.T1 - 0.4);
            }
            Sections.Add(s);
        }

        // ---------------------------------------------------------------- the street's upper layer (runner study v3, Upper.cs Street)

        /// A lane kept for a parked run: nothing else goes into it from just before its way up until LandClear seconds after its
        /// last bumper (the kid up on top comes down there), and the street kid is never counted in it (FairGenerator.Covered).
        sealed class Cover { public int Lane; public double From, To; public bool Landed, NoLand; }
        readonly List<Cover> _covers = new List<Cover>();
        public const double LandClear = 0.9;
        /// The parked runs whose front made it into the plan, in order.
        public readonly List<PlannedRun> Runs = new List<PlannedRun>();
        /// Clock spans with something to be up on: parked runs, the gas lorry, the roofs, the stairs streets.
        public readonly List<double[]> UpSpans = new List<double[]>();
        double _lastUpEnd;          // planning: clock when the last thing to climb ends
        double _busDebt, _rampDebt, _springDebt, _minibusDebt, _owedTo;
        public int BusRunsPlanned, MinibusesPlanned, LinesPlanned, BalloonsPlanned, StairsPlanned, RoofHazards, Beats, PatternsPlanned;
        public readonly Dictionary<Street.Pattern, int> PatternCount = new Dictionary<Street.Pattern, int>();
        /// Every new element's first time on the street (its clock), for the introduction schedule.
        public readonly Dictionary<Street.Element, double> FirstSeen = new Dictionary<Street.Element, double>();
        double _nextLineM = 300, _nextBalloonM = 420, _nextStairsM = 380, _lastStairsT = -100;
        /// What the street placed, for the tests' reports.
        public readonly List<string> Trace = new List<string>();
        readonly List<double[]> _quiet = new List<double[]>();   // windows round a new thing shown alone: nothing else there
        int _lastRunLane = -1;

        /// The stage the street plays like at clock t (endless: by distance, one stage per 80 m; hard mode: one tier up).
        public double StageAt(double t) => StageAtM(Kin.Dist(t));
        public double StageAtM(double m) => Level != null ? Math.Min(30, Level.Def.Id + (Level.Hard ? 5 : 0)) : Hold ? 1 : Street.EndlessStage(m);
        /// The stage whose new elements are open (hard mode: all of them).
        double ElemStage(double t) => Level != null ? (Level.Hard ? 30 : Level.Def.Id) : Hold ? 1 : Street.EndlessStage(Kin.Dist(t));
        public int TierAt(double t) => Street.Tier(StageAt(t));
        /// How long Mom's slipper is marked before it lands here.
        public float LeadAt(double t) => Street.Lead(StageAt(t), Level != null && Level.Hard ? .1f : 0f);

        /// What is owed for the metres up to toM: bus runs, plank ramps, springs and minibuses per 100 m by the stage's tier.
        void Owe(double toM)
        {
            if (toM <= _owedTo) return;
            for (double m = _owedTo; m < toM; m += 20)
            {
                double step = Math.Min(20, toM - m), st = StageAtM(m + step / 2); int k = Street.Tier(st);
                double bus = Street.BusRunsPer100(st);
                if (Level != null && Level.Def.Id == 1 && !Level.Hard)   // stage 1 shows the buses off: three before the finish
                    bus = Math.Max(bus, (Street.StageOneBusRuns + 0.6) * 100.0 / Math.Max(200, QuietFrom - 120));
                _busDebt += bus * step / 100;
                _rampDebt += Street.RampsPer100[k] * step / 100;
                _springDebt += Street.Springs100(ElemStageM(m)) * step / 100;
                if (ElemStageM(m) >= Street.MinibusFrom) _minibusDebt += Street.MinibusPer100[k] * step / 100;
            }
            _owedTo = toM;
        }
        double ElemStageM(double m) => Level != null ? (Level.Hard ? 30 : Level.Def.Id) : Hold ? 1 : Street.EndlessStage(m);

        bool[] CoverAt(double t, int own)
        {
            var c = new bool[3];
            foreach (var k in _covers) if (k.Lane != own && t >= k.From && t <= k.To) c[k.Lane] = true;
            return c;
        }

        /// No cover in this lane over [from, to], and no moment in it with all three lanes taken.
        readonly List<double[]> _keepOpen = new List<double[]>();   // lane, from, to: a lane that must stay open (beside a minibus)
        bool CanCover(int lane, double from, double to)
        {
            foreach (var k in _keepOpen) if ((int)k[0] == lane && k[2] >= from && k[1] <= to) return false;
            // never all three lanes at once: no moment in the window where both other lanes are covered together (covers
            // that follow one another in the other two lanes are fine: the street is full of runs one after another)
            _near.Clear();
            foreach (var k in _covers)
            {
                if (k.To < from || k.From > to) continue;
                if (k.Lane == lane) return false;
                _near.Add(k);
            }
            for (int i = 0; i < _near.Count; i++)
                for (int j = i + 1; j < _near.Count; j++)
                {
                    var x = _near[i]; var y = _near[j];
                    if (x.Lane == y.Lane) continue;
                    double lo = Math.Max(Math.Max(x.From, y.From), from), hi = Math.Min(Math.Min(x.To, y.To), to);
                    if (hi >= lo) return false;
                }
            return true;
        }
        readonly List<Cover> _near = new List<Cover>();

        bool Covered(int lane, double from, double to)
        {
            foreach (var k in _covers) if (k.Lane == lane && k.To >= from && k.From <= to) return true;
            return false;
        }

        bool Quiet(double t, double r)
        {
            foreach (var q in _quiet) if (t > q[0] - r && t < q[1] + r) return true;
            return false;
        }

        /// The first time an element is on the street: at its own stage it comes alone (nothing else within 1.5 s); before it
        /// is mixed (two stages later) every time it comes it keeps 1 s clear round it.
        bool ShowAlone(Street.Element e, double t, double len = 0)
        {
            double st = ElemStage(t);
            if (!Street.Has(st, e)) return false;
            bool first = !FirstSeen.ContainsKey(e);
            if (first) FirstSeen[e] = t;
            if (!Street.Combines(st, e)) _quiet.Add(new[] { t - (first ? 1.5 : 1.0), t + len + (first ? 1.5 : 1.0) });
            return true;
        }

        /// The street (Ahmad 19 Dec: «ما في باصات... الحواجز غبية... اللعبة سهلة»): parked cars and buses are the normal street,
        /// not a set piece. Runs of cars and buses one after another along the lanes (with their ways up: plank ramps, a step
        /// up from a car roof, a spring mattress, a stairs street), sometimes two lanes side by side, buses split by roof gaps to
        /// jump, oncoming minibuses beside a ramp, and on the open lanes the tier's rhythm of rows that need an answer, Mom's
        /// throws at the tier's rate and warning, and the named chunk patterns. Returns the section's length.
        double PlanStreet(Section s, List<Slot> slots, double t0, float D, bool parking, int chunksOverride = 0)
        {
            double stage = StageAt(t0); int tier = Street.Tier(stage), chunks = chunksOverride > 0 ? chunksOverride : Street.ChunksPerRest(stage);
            double len = chunks * (5.0 + 0.6 * _rng.Value());
            if (s.Kind == SectionKind.Bend) s.Side = _rng.Value() < 0.5f ? -1 : 1;
            Owe(Kin.Dist(t0 + len));
            double a = t0 + 0.3, b = t0 + len - 0.5;
            double shift = WeaponIntro(slots, t0);   // a new weapon comes alone first (#25)
            if (shift > 0) _quiet.Add(new[] { t0 + 1.2, t0 + shift });
            ForceIntro(stage);
            // the ways up that take a lane for a while come first, then the stage's new thing alone, then the parked runs
            double ways = !_firstRunLaid ? a + 4.5 : a + shift;   // the first plank comes first
            IntroMover(slots, a + shift, b);
            Balloons(slots, ways, b);
            Lines(slots, ways, b, stage);
            Minibuses(slots, !_firstRunLaid ? a + 5.5 : a + shift, b, stage, s.Index);
            IntroCat(slots, a + shift, b);
            for (int k = 0; k < 4 && Introducing(Street.Element.Funnel); k++)   // stage 11 shows its funnel alone: a few spots
                Patterns(slots, a + shift + 1.2 + 1.6 * k, Math.Min(b, a + shift + 6.8 + 1.6 * k), stage, 1);
            LayRuns(slots, s.Index, Runs.Count == 0 && BusRunsPlanned == 0 ? a : a + shift, b, stage, parking);
            FreeSprings(slots, a + shift, b, stage);
            Patterns(slots, a + shift + 0.6, b, stage, chunks);
            StreetThrows(slots, a + shift + 1.4, b - 0.6, stage, len);
            Cats(slots, t0 + shift, len - shift, D);
            if (len - shift >= 9) Cats(slots, t0 + shift + (len - shift) / 2, (len - shift) / 2, D);   // a long street: a second cat's chance
            LiveSlots(slots, a + shift + 0.8, b - 0.4, stage);   // the live street (EndlessDirector.Live.cs): doors, carts, a crossing car
            BeatSlots(slots, a + shift + 0.5, b, stage);
            return len;
        }

        /// At a stage that brings in a new thing, make sure it comes in its first streets: the bus reached from car roofs
        /// (stage 2), a spring and a washing line (4), the minibus (7), roof things (13).
        void ForceIntro(double stage)
        {
            if (Level == null || Level.Hard) return;
            var e = Street.NewAt(Level.Def.Id);
            if (FirstSeen.ContainsKey(e)) return;
            if (e == Street.Element.SpringAndLine) _springDebt = Math.Max(_springDebt, 1);
            if (e == Street.Element.Minibus) _minibusDebt = Math.Max(_minibusDebt, 1);
            if (e == Street.Element.BusFromCars || e == Street.Element.RoofHazards || e == Street.Element.BalloonAndRoofHop) _busDebt = Math.Max(_busDebt, 1);
        }
        bool Introducing(Street.Element e) => Level != null && !Level.Hard && Street.NewAt(Level.Def.Id) == e && !FirstSeen.ContainsKey(e);

        /// Stage 5's crossing cat, the first time: alone, early, in an open lane.
        void IntroCat(List<Slot> slots, double a, double b)
        {
            if (!Introducing(Street.Element.CrossingCat)) return;
            double t = a + 1.2 + _rng.Value() * 1.5;
            if (t > b - 1.5 || Quiet(t, 0.2) || Busy(slots, t - 1.6, t + 1.6)) return;
            int lane = OpenLane(t - 0.6, t + 0.6, _rng.Value());
            if (lane < 0) return;
            slots.Add(Authored(t, One(lane, HazType.Cat), "cat"));
            ShowAlone(Street.Element.CrossingCat, t);
            CatRows++;
        }

        /// Runs of parked cars and buses one after another along the lanes, the next one's way up starting as the last one
        /// ends (in another lane): bus runs as owed (2-4 buses, their way up by the tier's mix), cars between them, the gaps
        /// from the tier's coverage, never longer than its max stretch with nothing to climb.
        void LayRuns(List<Slot> slots, int idx, double a, double b, double stage, bool parking)
        {
            int tier = Street.Tier(stage); float maxGap = Street.MaxGap(stage);
            // the street carries the coverage of the whole run (rests and set pieces have none): about 1 / 0.62 of the target
            double cov = Math.Min(0.92, Street.Coverage[tier] / 0.62 * (parking ? 1.08 : 0.95));
            double cursor = Math.Max(a, Math.Min(a + 2.0, _lastUpEnd + maxGap - 2.5));
            bool first = !_firstRunLaid;
            if (first) cursor = a;
            for (int guard = 0; guard < 30 && cursor < b - 1.4; guard++)
            {
                if (Kin.Dist(cursor) > QuietFrom - 70) break;   // nothing parked over a stage's finish line
                float r1 = _rng.Value(), r2 = _rng.Value(), r3 = _rng.Value(), r4 = _rng.Value();
                // most runs are buses (runner study v3 a: 0.35 to 1.2 bus runs per 100 m): whenever one is owed, and most of
                // the other times too; parked cars fill in between
                bool bus = !first && (_busDebt >= 0.35 || (BusRunsPlanned == 0 && cursor > 8.5) || r4 < 0.7f + 0.05f * tier); int busBefore = BusRunsPlanned;
                int lane = PickRunLane(cursor, Math.Min(b, cursor + 2.2), r1);
                if (lane < 0)
                {
                    Why("run:nolane");
                    if (_nolaneTrace < 12 && Kin.Dist(cursor) < QuietFrom)
                    {
                        _nolaneTrace++;
                        var sb = new System.Text.StringBuilder(string.Format(System.Globalization.CultureInfo.InvariantCulture, "nolane {0:0.0}-{1:0.0}s:", cursor, Math.Min(b, cursor + 2.2)));
                        foreach (var k in _covers) if (k.To >= cursor - 0.3 && k.From <= Math.Min(b, cursor + 2.2) + LandClear)
                            sb.Append(string.Format(System.Globalization.CultureInfo.InvariantCulture, " L{0}[{1:0.0},{2:0.0}]{3}", k.Lane, k.From, k.To, k.NoLand ? "n" : ""));
                        foreach (var k in _keepOpen) if (k[2] >= cursor - 0.3 && k[1] <= cursor + 3.1) sb.Append(string.Format(System.Globalization.CultureInfo.InvariantCulture, " K{0}[{1:0.0},{2:0.0}]", (int)k[0], k[1], k[2]));
                        Trace.Add(sb.ToString());
                    }
                    cursor += 0.5; continue;
                }
                double end = -1;
                for (int k = 0; bus && end < 0 && k < 3; k++)
                {   // a bus wants a long free lane: try the others before falling back to cars
                    int l = (lane + k) % 3;
                    if (k > 0 && !CanCover(l, cursor - 0.6, cursor + 2.5)) continue;
                    end = LayBus(slots, idx, l, cursor, b, stage, r2, r3, r4);
                    if (end >= 0) lane = l;
                }
                if (end < 0)
                {   // parked cars: the very first run of all has its plank and three cars (the first thing to climb)
                    int cars = first ? 3 : 3 + (int)(r2 * 3.99);
                    bool ramp = first || _rampDebt >= 1 || r3 < 0.5f;
                    double front = cursor + (ramp ? Upper.RampLen / Kin.Speed(cursor) + 0.1 : 0.15);
                    double m = Kin.Dist(front), metres = Upper.Length(cars);
                    double e = TimeAt(m + metres);
                    if (e > b) { metres = Math.Max(Upper.Length(2), Kin.Dist(b) - m); e = TimeAt(m + metres); }
                    if (e > b + 0.3 || !CanCover(lane, cursor - 0.3, e + LandClear)) { Why(e > b + 0.3 ? "cars:long" : "cars:cover"); cursor += 0.5; continue; }
                    var run = Cars(slots, idx, lane, front, (float)metres, ramp, true);
                    end = run.EndT;
                    if (ramp) _rampDebt -= 1;
                }
                Why(bus ? (BusRunsPlanned > busBefore ? "run:bus" : "run:cars-for-bus") : "run:cars");
                first = false; _firstRunLaid = true;
                _lastRunLane = lane; _lastUpEnd = Math.Max(_lastUpEnd, end);
                // a second lane of parked cars beside it now and then (two lanes side by side)
                if (_rng.Value() < Street.TwoLanes[tier] && end - cursor > 1.2)
                {
                    int o = (lane + 1 + (_rng.Value() < 0.5f ? 0 : 1)) % 3; double f2 = cursor + 0.3 + 0.3 * _rng.Value();
                    bool ramp2 = _rng.Value() < 0.5f; double fr = f2 + (ramp2 ? Upper.RampLen / Kin.Speed(f2) : 0);
                    double m2 = Kin.Dist(fr), e2 = Math.Min(end, b);
                    if (e2 - fr > 0.5 && CanCover(o, f2 - 0.3, e2 + LandClear))
                    {
                        Cars(slots, idx, o, fr, (float)Math.Max(Upper.Length(2), Kin.Dist(e2) - m2), ramp2, true);
                        if (ramp2) _rampDebt -= 1;
                    }
                }
                // the next run's front comes `gap` after this one's last bumper (its way up already under way beside it): the
                // gap follows the coverage
                double on = Math.Max(0.5, end - cursor - 0.5), gap = on * (1 - cov) / cov * (0.7 + 0.6 * _rng.Value());
                gap = Math.Max(0.1, Math.Min(maxGap - 2.5, gap));
                cursor = end + gap - 0.75;
            }
        }

        /// A lane for the next run: free of covers over the window, not the last run's lane when another is free.
        int PickRunLane(double from, double to, float roll)
        {
            int start = (int)(roll * 2.999f), fallback = -1;
            for (int k = 0; k < 3; k++)
            {
                int l = (start + k) % 3;
                if (!CanCover(l, from - 0.3, to + LandClear)) continue;
                if (l == _lastRunLane) { if (fallback < 0) fallback = l; continue; }
                return l;
            }
            return fallback;
        }

        /// A run of cars: one row at its front (with its plank, or jumped onto from the street).
        PlannedRun Cars(List<Slot> slots, int idx, int lane, double front, float metres, bool ramp, bool cover)
        {
            float length = Upper.Length(Upper.Cars(metres));
            var run = new PlannedRun { Lane = lane, Section = idx, T = front, M = Kin.Dist(front), Length = length, Ramp = ramp, Kind = "cars" };
            run.EndM = run.M + length; run.EndT = TimeAt(run.EndM);
            run.WayM = ramp ? run.M - Upper.RampLen : run.M; run.WayT = TimeAt(run.WayM);
            slots.Add(new Slot { T = front, Row = One(lane, ramp ? HazType.Ramp : HazType.Car), Tag = "cars", TagLane = -1, Length = length, Own = lane + 1, Run = run, Key = run });
            if (cover) AddCover(lane, run.WayT - 0.3, run.EndT + LandClear);
            return run;
        }

        void AddCover(int lane, double from, double to, bool noLand = false) => _covers.Add(new Cover { Lane = lane, From = from, To = to, NoLand = noLand });

        /// A bus run (2-4 buses) and its way up, from cursor; split by roof gaps to jump from the roof-hop stage. Returns the
        /// clock of its last bumper, or -1 when it does not fit before b.
        double LayBus(List<Slot> slots, int idx, int lane, double cursor, double b, double stage, float r2, float r3, float r4, bool rest = false)
        {
            double es = ElemStage(cursor); int tier = Street.Tier(stage);
            var way = Street.PickWay(stage, r2);
            if (rest && way != Street.Way.Stairs) way = Street.Way.Ramp;   // a rest's only rows are single, harmless fronts
            if (BusRunsPlanned == 0) way = Street.Way.Ramp;   // the first bus of a run: up its plank, the surest way up
            if (StairsOwed(es, cursor) && way != Street.Way.CarStep) way = Street.Way.Stairs;   // the stage's stairs streets, up to a bus roof
            if (Introducing(Street.Element.BusFromCars)) way = Street.Way.CarStep;   // stage 2's new way up, in its first bus run
            if (way == Street.Way.CarStep && !Street.Has(es, Street.Element.BusFromCars)) way = Street.Way.Ramp;
            if (way == Street.Way.Spring && !Street.Has(es, Street.Element.SpringAndLine)) way = Street.Way.Ramp;
            if (way == Street.Way.Stairs && !Street.Has(es, Street.Element.StairsStreet)) way = Street.Way.Ramp;
            int buses = 2 + (r3 < 0.35f + 0.1f * tier ? 1 : 0) + (r4 < 0.12f * tier ? 1 : 0);
            bool hop = !rest && buses >= 3 && Street.PatternOpen(Street.Pattern.RoofHop, es) && r4 > 0.45f;
            if (hop && !FirstSeen.ContainsKey(Street.Element.BalloonAndRoofHop) && !Street.Combines(es, Street.Element.BalloonAndRoofHop)
                && HurtNear(slots, cursor + Upper.BusRampLen / Kin.Speed(cursor) + 0.12, 1.2)) hop = false;   // its first showing comes alone
            double v = Kin.Speed(cursor), lead;
            switch (way)
            {
                case Street.Way.CarStep: lead = Upper.Length(2) / v + 0.14 + 0.15; break;
                case Street.Way.Spring: lead = 0.55 + 0.2; break;
                default: lead = Upper.BusRampLen / v + 0.12; break;
            }
            double front = cursor + lead, m = Kin.Dist(front);
            double total = Upper.BusRun(buses) + (hop ? Street.RoofGap(v) * 1.2 : 0);
            double end = TimeAt(m + total);
            if (end > b && buses > 2) { buses = 2; hop = false; total = Upper.BusRun(2); end = TimeAt(m + total); }
            if (end > b + 0.2) { Why("bus:long"); return -1; }
            if (Kin.Dist(end) > QuietFrom - 30) { Why("bus:finish"); return -1; }
            if (!CanCover(lane, cursor - 0.3, end + LandClear)) { Why("bus:cover"); return -1; }
            AddCover(lane, cursor - 0.3, end + LandClear);
            if (way == Street.Way.CarStep) ShowAlone(Street.Element.BusFromCars, cursor, end - cursor);
            object access = null;
            switch (way)
            {
                case Street.Way.CarStep:
                    {   // two parked cars (with their plank, or jumped onto) and the bus right behind: jump from the last roof
                        double cf = front - 0.14 - Upper.Length(2) / v;
                        access = Cars(slots, idx, lane, cf, Upper.Length(2), r3 < 0.6f, false);
                        break;
                    }
                case Street.Way.Spring:
                    access = new object();
                    slots.Add(new Slot { T = front - 0.55, Row = One(lane, HazType.Spring), Tag = "spring", TagLane = -1, Own = lane + 1, Key = access });
                    ShowAlone(Street.Element.SpringAndLine, front - 0.55);
                    break;
            }
            bool ramp = way == Street.Way.Ramp || way == Street.Way.Stairs;
            string tag = way == Street.Way.Stairs ? "bus_stairs" : "bus";
            // the run itself: one stretch, or (roof hop) two or three stretches with a gap to jump that grows with the speed
            int parts = hop ? (buses >= 4 ? 3 : 2) : 1, left = buses; double f = front; PlannedRun firstRun = null;
            for (int p = 0; p < parts; p++)
            {
                int n = p == parts - 1 ? left : Math.Max(1, buses / parts); left -= n;
                float length = Upper.BusRun(n);
                var run = new PlannedRun { Lane = lane, Section = idx, T = f, M = Kin.Dist(f), Length = length, Ramp = p == 0 && ramp, Kind = "bus", Bus = true, Way = way, Hop = p > 0 };
                run.EndM = run.M + length; run.EndT = TimeAt(run.EndM);
                run.WayM = run.Ramp ? run.M - Upper.BusRampLen : run.M; run.WayT = TimeAt(run.WayM);
                var type = run.Ramp ? HazType.Ramp : HazType.Car;
                // only a plank or stairs front is the street kid's way in; a bus front past cars, a spring or a roof gap is
                // reached from above (its lane stays covered for it), and it needs what leads up to it
                slots.Add(new Slot { T = f, Row = One(lane, type), Tag = tag, TagLane = -1, Length = length, Own = run.Ramp ? lane + 1 : 0, Run = run, Key = run,
                                     Need = p == 0 ? access : firstRun == null ? null : (object)_prevPart,
                                     Move = p == 0 && !rest ? StopBus(lane, way, f) : null, MoveLane = lane });   // fifty list #5: now and then it pulls out of its stop
                _prevPart = run;
                if (firstRun == null) firstRun = run;
                if (p > 0) Count(Street.Pattern.RoofHop);
                if (p == 0 && hop) ShowAlone(Street.Element.BalloonAndRoofHop, f, run.EndT - f);
                // a roof thing to jump (the dish, the water tank, the roof sign): one at stage 13 on, one bus run in four from 16
                double dur = run.EndT - f;
                bool roofOn = !rest && Street.Has(es, Street.Element.RoofHazards) && dur >= 0.85 && f + Math.Max(0.35, 0.4 * dur) <= run.EndT - 0.5
                    && (es >= Street.RoofHazardFrom ? _rng.Value() < Street.RoofHazardShare * 1.8f : !FirstSeen.ContainsKey(Street.Element.RoofHazards));
                if (roofOn)
                {
                    double rt = f + Math.Max(0.35, 0.4 * dur);
                    if (Street.Has(es, Street.Element.RoofHazards)) ShowAlone(Street.Element.RoofHazards, rt);
                    string what = RoofThings[(int)(_rng.Value() * 2.999f)];
                    slots.Add(new Slot { T = rt, Row = One(lane, HazType.RoofThing), Tag = "roof_" + what, TagLane = -1, Height = Upper.BusTop, Length = RoofThingLength, Need = run });
                    run.RoofHazard = true;
                }
                f = run.EndT + Street.RoofGap(Kin.Speed(run.EndT)) / Kin.Speed(run.EndT);
                end = run.EndT;
            }
            _busDebt -= 1; BusRunsPlanned++;
            if (way == Street.Way.Stairs) BusStairsPlanned++;
            return end;
        }

        /// The stage still owes stairs streets (runner study v3 b: one from stage 3, up to three): the set piece and the
        /// stairs up the back of a bus both count, the bus ones laid once the stage is a third of the way in.
        bool StairsOwed(double es, double t)
        {
            if (Level == null || !Street.Has(es, Street.Element.StairsStreet) || Street.Tier(es) < 2) return false;   // the stairs way onto a bus from tier 3
            int want = Street.StairsStreets(Level.Def.Id) + (Level.Hard && Level.Def.Id >= 3 ? 1 : 0);
            return StairsPlanned + BusStairsPlanned < want && Kin.Dist(t) > QuietFrom * (StairsPlanned + BusStairsPlanned + 0.5) / (want + 1.0);
        }
        public int BusStairsPlanned;

        static readonly string[] RoofThings = { "dish", "tank", "sign" };
        PlannedRun _prevPart; bool _firstRunLaid; int _nolaneTrace;
        public const float RoofThingLength = 1.2f;

        /// Oncoming minibuses as owed (from stage 7): each comes with its own parked run with a plank in the lane beside it,
        /// so the way out is up, and the third lane is kept open; it honks and flashes its lights 1.5 s before it drives into
        /// view (EndlessDirector). Laid before the street's other runs, which go round them.
        void Minibuses(List<Slot> slots, double a, double b, double stage, int idx)
        {
            if (ElemStage(a) < Street.MinibusFrom) return;
            _minibusDebt = Math.Min(_minibusDebt, 1.6);   // what could not be placed is not carried on and on (it would fill the streets)
            for (int guard = 0; guard < 3 && (_minibusDebt >= 1 || (_minibusDebt > 0.25 && _rng.Value() < _minibusDebt)); guard++)
            {
                bool placed = false;
                for (int k = 0; k < 8 && !placed; k++)
                {   // a few spots along the street, and the lanes round
                    double t = a + 0.6 + _rng.Value() * Math.Max(0, b - a - 2.4);
                    int rl = (int)(_rng.Value() * 2.999f), side = _rng.Value() < 0.5f ? -1 : 1, ml = rl + side;
                    if (ml < 0 || ml > 2) ml = rl - side;
                    int third = 3 - rl - ml;
                    double v = Kin.Speed(t), front = t + Upper.RampLen / v + 0.1, tm = front + 0.25 + 0.3 * _rng.Value();
                    if (tm > b || (Level != null && Kin.Dist(tm) > QuietFrom - 40)) { Why("mb:late"); continue; }
                    if (Quiet(tm, 1.0)) { Why("mb:quiet"); continue; }
                    if (HurtNear(slots, tm, 0.9)) { Why("mb:hurt"); continue; }
                    if (!CanCover(rl, t - 0.3, front + Upper.Length(4) / v + LandClear)) { Why("mb:run"); continue; }
                    if (Covered(ml, tm - 1.6, tm + 0.4)) { Why("mb:lane"); continue; }
                    if (Covered(third, tm - 0.7, tm + 0.4)) { Why("mb:third"); continue; }
                    // beside it a bus run up its plank when one fits (the buses are the street), else four parked cars
                    var run = Cars(slots, idx, rl, front, Upper.Length(4), true, true);
                    slots.Add(new Slot { T = tm, Row = One(ml, HazType.Minibus), Tag = "minibus", TagLane = -1, Length = MinibusLength, Need = run });   // and the rule (StreetFairness)
                    AddCover(ml, tm - 1.6, tm - 0.25, true);   // nothing else in its lane while it drives in
                    _keepOpen.Add(new double[] { third, tm - 0.8, tm + 0.5 });
                    _lastUpEnd = Math.Max(_lastUpEnd, run.EndT);
                    ShowAlone(Street.Element.Minibus, tm);
                    run.Beside = ml; MinibusesPlanned++; _rampDebt -= 1; Why("mb:ok");
                    placed = true;
                }
                _minibusDebt -= placed ? 1 : 0.4;
            }
        }
        public const float MinibusLength = 6.5f;

        /// A stage's own new thing on the move (the rolling gas cylinder, the taxi door, the slowing handcart) comes once,
        /// alone, early in the stage; from two stages later it is part of the street's rhythm (BeatRow).
        void IntroMover(List<Slot> slots, double a, double b)
        {
            if (Level == null || Level.Hard) return;
            var e = Street.NewAt(Level.Def.Id);
            string mv = e == Street.Element.RollingCylinder ? MoveKinds.Roll : e == Street.Element.TaxiDoor ? MoveKinds.Door : e == Street.Element.SlowCart ? MoveKinds.SlowCart : null;
            if (mv == null || FirstSeen.ContainsKey(e)) return;
            double t = 0; int lane = -1;
            for (int k = 0; k < 8 && lane < 0; k++)
            {
                t = k == 0 ? a + 1.4 + _rng.Value() * 1.2 : a + 1.0 + _rng.Value() * Math.Max(0, b - a - 2.5);
                if (t > b - 1.5 || Quiet(t, 0.2) || Busy(slots, t - 1.15, t + 1.15)) continue;
                lane = OpenLane(t - 0.6, t + 0.6, _rng.Value());
            }
            if (lane < 0) return;
            slots.Add(new Slot { T = t, Row = One(lane, HazType.Wall), Tag = "new_" + mv, TagLane = -1, Move = mv, MoveLane = lane });
            ShowAlone(e, t);
        }

        /// Something to hit (a parked run's own front aside) among the authored rows in [from, to].
        static bool Busy(List<Slot> slots, double from, double to)
        {
            foreach (var sl in slots)
            {
                if (sl.Base || sl.Row == null || sl.T < from || sl.T > to) continue;
                for (int l = 0; l < 3; l++)
                {
                    var h = sl.Row.Lanes[l];
                    if (h.HasValue && !Moves.Harmless(h.Value) && h != HazType.Car) return true;
                }
            }
            return false;
        }

        /// Washing lines to hang from (from stage 4, one to three a stage; endless about one every 300 m): in an open lane,
        /// with two boxes below to jump while hanging (or to jump on the street).
        void Lines(List<Slot> slots, double a, double b, double stage)
        {
            if (!Street.Has(ElemStage(a), Street.Element.SpringAndLine) && Level != null) return;
            for (int n = 0; n < 3; n++)
            {   // a stage spreads its lines over its length (two in one street when it is behind), with a few tries each
                if (!Due(ref _nextLineM, Level != null ? b - 3 : a, Level != null ? Street.Lines(Level.Def.Id) : 0, Level != null ? CountTag("line") + n : LinesPlanned, 300)) return;
                bool done = false;
                for (int k = 0; k < 16 && !done; k++) done = Line(slots, a, b);
                if (!done) { if (Level == null) _nextLineM = Kin.Dist(a); return; }
                a = _lastLineEnd + 1.0;
            }
        }
        double _lastLineEnd;
        /// Rows already in the plan with this tag (a line or a balloon left out is placed again in a later street).
        int CountTag(string tag) { int n = 0; foreach (var r in Rows) if (r.Tag == tag) n++; return n; }

        bool Line(List<Slot> slots, double a, double b)
        {
            double l0 = a + 0.6 + _rng.Value() * Math.Max(0, b - a - 4.5), l1 = l0 + 2.6;
            if (l1 > b || Kin.Dist(l1) > QuietFrom - 40) return false;
            int lane = OpenLane(l0 - 0.2, l1 + 0.5, _rng.Value());
            if (lane < 0 || Quiet(l0 + 1.0, 1.0)) return false;
            _lastLineEnd = l1;
            slots.Add(new Slot { T = l0, Row = One(lane, HazType.Line), Tag = "line", TagLane = -1, Length = (float)(Kin.Dist(l1) - Kin.Dist(l0)), Own = lane + 1 });
            slots.Add(Authored(l0 + 0.95, One(lane, HazType.Box), "under_line"));
            slots.Add(Authored(l0 + 2.0, One(lane, HazType.Box), "under_line"));
            AddCover(lane, l0 - 0.2, l1 + 0.5);   // the line's lane is the line's: no other rows under it
            ShowAlone(Street.Element.SpringAndLine, l0, 2.6);
            LinesPlanned++; Trace.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture, "line {0:0.0}s {1:0}m lane {2}", l0, Kin.Dist(l0), lane));
            return true;
        }

        /// Balloon lifts (from stage 8, one or two a stage; endless about one every 700 m), never just before a hazard.
        void Balloons(List<Slot> slots, double a, double b)
        {
            double st = ElemStage(a);
            if (Level != null && !Street.Has(st, Street.Element.BalloonAndRoofHop)) return;
            if (!Due(ref _nextBalloonM, Level != null ? b - 2 : a, Level != null ? Street.Balloons(Level.Def.Id) : 0, Level != null ? CountTag("balloon") : BalloonsPlanned, Street.EndlessBalloonEvery)) return;
            double t = 0; int lane = -1;
            for (int k = 0; k < 12 && lane < 0; k++)
            {
                t = a + 0.8 + _rng.Value() * Math.Max(0, b - a - 2.5);
                if (Kin.Dist(t) > QuietFrom - 40 || Quiet(t, 0.2)) continue;
                if (!FirstSeen.ContainsKey(Street.Element.BalloonAndRoofHop) && HurtNear(slots, t, 1.2)) continue;   // the first one: alone
                lane = OpenLane(t - 0.3, t + 1.2, _rng.Value());
            }
            if (lane < 0) { if (Level == null) _nextBalloonM = Kin.Dist(a); return; }
            slots.Add(new Slot { T = t, Row = One(lane, HazType.Balloon), Tag = "balloon", TagLane = -1, Own = lane + 1 });
            AddCover(lane, t - 0.1, t + Street.BonusClear + 0.1, true);
            ShowAlone(Street.Element.BalloonAndRoofHop, t);
            BalloonsPlanned++;
        }

        /// Free-standing spring mattresses as owed (from stage 4): an arc of coins high over the street.
        void FreeSprings(List<Slot> slots, double a, double b, double stage)
        {
            for (int guard = 0; guard < 3 && _springDebt >= 1; guard++)
            {
                double t = a + 0.8 + _rng.Value() * Math.Max(0, b - a - 2.2);
                int lane = OpenLane(t - 0.3, t + Street.BonusClear + 0.1, _rng.Value());
                if (lane < 0) { _springDebt -= 0.5; continue; }
                slots.Add(new Slot { T = t, Row = One(lane, HazType.Spring), Tag = "spring", TagLane = -1, Own = lane + 1 });
                AddCover(lane, t - 0.1, t + Street.BonusClear + 0.1);   // nothing to hit straight after it in its lane
                ShowAlone(Street.Element.SpringAndLine, t);
                _springDebt -= 1;
            }
        }

        /// Due by distance: a stage spreads its count over its length; endless puts one about every `every` metres.
        bool Due(ref double nextM, double t, int stageCount, int placed, double every)
        {
            double m = Kin.Dist(t);
            if (Level != null)
            {
                if (placed >= stageCount || stageCount <= 0) return false;
                double at = 70 + (QuietFrom - 170) * (placed + 0.1) / (stageCount + 0.6);   // the last one well before the finish
                return m >= at;
            }
            if (m < nextM) return false;
            nextM = m + every * (0.8 + 0.4 * _rng.Value());
            return true;
        }

        /// A lane with no cover over [from, to], from a seeded start; -1 when none.
        int OpenLane(double from, double to, float roll)
        {
            int start = (int)(roll * 2.999f);
            for (int k = 0; k < 3; k++) { int l = (start + k) % 3; if (!Covered(l, from, to)) return l; }
            return -1;
        }

        /// Lanes with no cover over the whole window.
        List<int> OpenLanes(double from, double to)
        {
            var o = new List<int>();
            for (int l = 0; l < 3; l++) if (!Covered(l, from, to)) o.Add(l);
            return o;
        }

        void Count(Street.Pattern p) { PatternCount[p] = PatternCount.TryGetValue(p, out var n) ? n + 1 : 1; }

        /// The named chunk patterns (runner study v3 c), one per chunk when its lanes are open; each row still has to pass the
        /// fairness check (TryAccept), so a pattern that would trap the kid loses that row, never forces it.
        void Patterns(List<Slot> slots, double a, double b, double stage, int chunks)
        {
            double es = ElemStage(a); int tier = Street.Tier(stage);
            float gap = Street.MinInputGap[tier];
            double span = (b - a) / chunks;
            for (int c = 0; c < chunks; c++)
            {
                double t = a + c * span + 0.3 + _rng.Value() * Math.Max(0, span - 3.6);
                if (t > b - 2.4 || Quiet(t + 1.3, 2.0) || NearThrow(slots, t - 1.0, t + 3.0)) continue;
                var pat = (Street.Pattern)(int)(_rng.Value() * 7.999f);
                if (Introducing(Street.Element.Funnel)) pat = Street.Pattern.Funnel;   // stage 11 shows its funnel in its first streets
                if (!Street.PatternOpen(pat, es) || pat == Street.Pattern.RoofHop || pat == Street.Pattern.StairRhythm) pat = Street.Pattern.Zigzag;
                var open = OpenLanes(t - 0.4, t + 3.2);
                int l = (int)(_rng.Value() * 2.999f), o = (l + 1 + (_rng.Value() < 0.5f ? 0 : 1)) % 3;
                bool done = false;
                switch (pat)
                {
                    case Street.Pattern.Zigzag:
                        if (open.Count < 3) break;
                        {   // full blocks leaving one side, then the other side, then back: 1.0 s apart, 0.7 s at the top tier
                            double step = Math.Max(gap, 1.0 - 0.06 * tier); int free = l == 1 ? 0 : l;
                            for (int k = 0; k < 3; k++)
                            {
                                var r = new Row(); for (int i = 0; i < 3; i++) if (i != free) r.Lanes[i] = HazType.Wall;
                                slots.Add(Authored(t + k * step, r, "zigzag")); free = 2 - free;
                            }
                            done = true;
                        }
                        break;
                    case Street.Pattern.Gate:
                        if (!open.Contains(l)) break;
                        {   // low, high, low in one lane, walls in the others: stay and jump, duck, jump (a swing beat)
                            double s1 = Math.Max(gap, 0.85), s2 = Math.Max(gap, 1.15);
                            var kinds = new[] { HazType.Box, HazType.Rug, HazType.Box }; double tt = t;
                            for (int k = 0; k < 3; k++)
                            {
                                var r = new Row(); r.Lanes[l] = kinds[k];
                                foreach (int i in open) if (i != l && k != 1) r.Lanes[i] = HazType.Wall;
                                slots.Add(Authored(tt, r, "gate")); tt += k % 2 == 0 ? s1 : s2;
                            }
                            done = true;
                        }
                        break;
                    case Street.Pattern.Funnel:
                        {   // two lanes closed, the third has the plank: up you go
                            if (!FirstSeen.ContainsKey(Street.Element.Funnel) && Busy(slots, t - 1.6, t + 3.0)) break;
                            int ramp = l; if (!CanCover(ramp, t - 0.6, t + 3.0) || Covered(o, t - 0.6, t + 1.6) || Covered(3 - ramp - o, t - 0.6, t + 1.6)) break;
                            double front = t + Upper.RampLen / Kin.Speed(t) + 0.1;
                            var run = Cars(slots, SectionIndexHint, ramp, front, Upper.Length(3), true, true);
                            var r1 = new Row(); for (int i = 0; i < 3; i++) if (i != ramp) r1.Lanes[i] = HazType.Wall;
                            slots.Add(new Slot { T = front - 0.95, Row = r1, Tag = "funnel", TagLane = -1, Own = ramp + 1 });
                            var r2 = new Row(); for (int i = 0; i < 3; i++) if (i != ramp) r2.Lanes[i] = HazType.Wall;
                            slots.Add(new Slot { T = front + 0.45, Row = r2, Tag = "funnel", TagLane = -1, Own = ramp + 1 });
                            ShowAlone(Street.Element.Funnel, front);
                            _lastUpEnd = Math.Max(_lastUpEnd, run.EndT);
                            done = true;
                        }
                        break;
                    case Street.Pattern.CrossTraffic:
                        if (open.Count < 3) break;
                        {   // a cat (or a rolling gas cylinder) crosses one lane while a cart comes the wrong way down another
                            bool roll = Street.Combines(es, Street.Element.RollingCylinder);
                            slots.Add(roll ? new Slot { T = t, Row = One(l, HazType.Wall), Tag = "cross", TagLane = -1, Move = MoveKinds.Roll, MoveLane = l }
                                           : Authored(t, One(l, HazType.Cat), "cat"));
                            slots.Add(new Slot { T = t + Math.Max(gap, 0.9), Row = One(o, HazType.Wall), Tag = "cross", TagLane = -1, Move = MoveKinds.Oncoming, MoveLane = o });
                            done = true;
                        }
                        break;
                    case Street.Pattern.Bait:
                        if (open.Count < 3) break;
                        {   // coins lead into the safe lane; the other side has a shiny row of coins that runs into a cart
                            int safe = l, bad = o;
                            var r = new Row(); r.Lanes[bad] = HazType.Wall; r.Lanes[3 - safe - bad] = HazType.Box;
                            slots.Add(new Slot { T = t + 1.3, Row = r, Tag = "bait", TagLane = -1 });
                            _baits.Add(new[] { t, safe, bad });
                            done = true;
                        }
                        break;
                    case Street.Pattern.Squeeze:
                        {   // a parked run pushes the street kid to the lane beside it, and that is where Mom throws (1.0 s mark)
                            Slot? sq = null;
                            foreach (var sl in slots)
                            {
                                if (sl.Run == null || sl.Run.T < t - 0.5 || sl.Run.T > t + 2.5) continue;
                                int to = sl.Run.Lane == 1 ? (o == 1 ? 0 : o) : 1;
                                if (Covered(to, sl.Run.T, sl.Run.T + 1.2)) continue;
                                sq = Authored(sl.Run.T + 0.75, One(to, HazType.Throw), "mom", warn: Math.Max(Street.LeadFloor, 1.0f));
                                break;
                            }
                            if (sq.HasValue) { slots.Add(sq.Value); MomThrows++; done = true; }
                        }
                        break;
                }
                if (done) { Count(pat); PatternsPlanned++; }
            }
        }
        readonly List<double[]> _baits = new List<double[]>();
        int SectionIndexHint => Sections.Count;

        /// Mom's slippers in the street at the tier's rate and warning (runner study v3 c); the aunt and the uncle throw some
        /// once they have joined, and after 25 s some are one of her weapons. Never into a parked run's lane.
        void StreetThrows(List<Slot> slots, double a, double b, double stage, double len)
        {
            int tier = Street.Tier(stage);
            // the rate is per 10 s of the run: the street carries the rest block's share too (events bring their own)
            double want = Street.ThrowsPer10[tier] * (len + 4.0 * Street.RestSeconds[tier]) / 10 + _rng.Value();
            int n = Math.Max(1, (int)Math.Floor(want));
            float lead = LeadAt(a);
            for (int k = 0; k < n; k++)
            {
                double tt = a + (b - a) * (k + 0.2 + 0.6 * _rng.Value()) / n;
                int lane = (int)(_rng.Value() * 2.999f);
                float who = _rng.Value(), wv = _rng.Value();
                bool roofNew = !Street.Combines(ElemStage(a), Street.Element.RoofHazards);
                for (int tries = 0; tries < 30 && (Quiet(tt, 0.4) || NearThrow(slots, tt - 0.9, tt + 0.9) || HurtNear(slots, tt, 0.35) || OpenLanes(tt - 0.5, tt + 0.3).Count < 2 || (roofNew && NearTag(slots, tt, 1.2, "roof_"))); tries++)
                    tt = a + (b - a) * _rng.Value();
                if (tt > b || Quiet(tt, 0.4) || NearThrow(slots, tt - 0.9, tt + 0.9) || (roofNew && NearTag(slots, tt, 1.2, "roof_"))) continue;
                if (OpenLanes(tt - 0.5, tt + 0.3).Count < 2) continue;   // she throws into an open lane and leaves another open
                if (Covered(lane, tt - 0.3, tt + 0.3)) { lane = OpenLane(tt - 0.3, tt + 0.3, who); if (lane < 0) continue; }
                string tag = "mom";
                if (AuntAt >= 0 && tt > AuntAt + 3 && who < AuntThrows) tag = "aunt";
                else if (UncleAt >= 0 && tt > UncleAt + 3 && who >= 1 - UncleThrows) tag = "uncle";
                // the arsenal she has by now (#25); her very first throw of a run is a plain slipper (a warning shot)
                string arm = tag == "mom" && MomThrows > 0 ? PickWeapon(tt, Math.Min(0.999f, wv * 1.6f)) : null;
                if (arm != null) AddWeapon(slots, tt, lane, arm, false);
                else slots.Add(Authored(tt, One(lane, HazType.Throw), tag, warn: lead));
                MomThrows++;
            }
        }

        /// Something to hit among the authored rows within r seconds of t (vehicle fronts and bonus props aside).
        static bool HurtNear(List<Slot> slots, double t, double r)
        {
            foreach (var sl in slots)
            {
                if (sl.Base || sl.Row == null || Math.Abs(sl.T - t) >= r) continue;
                for (int l = 0; l < 3; l++) { var h = sl.Row.Lanes[l]; if (h.HasValue && !Moves.Harmless(h.Value) && h != HazType.Car) return true; }
            }
            return false;
        }

        /// The street's rhythm: rows that need an answer at the tier's rate per 10 s, never closer than its minimum gap to
        /// another such row, kept off any authored row; between them now and then one thing in one lane.
        void BeatSlots(List<Slot> slots, double a, double b, double stage)
        {
            int tier = Street.Tier(stage);
            // tried more often than the rate: a try next to an authored row, or too soon after an answer, gives nothing
            double every = 0.7 * 10.0 / Street.Inputs(stage), gap = Street.MinInputGap[tier];
            for (double t = a; t <= b - 0.3; t += every * (0.88 + 0.24 * _rng.Value()))
            {
                if (Quiet(t, 0)) { Why("beat:quiet"); continue; }
                if (HurtNear(slots, t, gap)) { Why("beat:authored"); continue; }   // off any authored row with something to hit (parked fronts and props aside)
                slots.Add(new Slot { T = t, Beat = true });
                _rng.Value();   // (the old filler roll, kept so the sequence does not shift)
            }
        }

        /// One row that needs an answer, by the tier's mix: low (jump), high (slide), full block (change lane), now and then two
        /// kinds in one row, a moving one now and then (from tier 1). Built for the lanes not under a parked run.
        Row BeatRow(double t, bool[] covered, out string move, out int moveLane)
        {
            move = ""; moveLane = -1;
            double st = StageAt(t), es = ElemStage(t); int tier = Street.Tier(st);
            var open = new List<int>(); for (int l = 0; l < 3; l++) if (!covered[l] && !BonusBefore(l, t)) open.Add(l);
            var r = new Row();
            if (open.Count == 0) return r;
            float lo = Street.Low[tier], hi = Street.High[tier], bl = Street.Block[tier], sum = lo + hi + bl;
            float p = _rng.Value() * sum, cr = _rng.Value(), q = _rng.Value(), mv = _rng.Value(), mk = _rng.Value();
            var kind = p < lo ? HazType.Box : p < lo + hi ? HazType.Rug : HazType.Wall;
            // too soon after the last row for a jump or a slide to have ended: this one asks for a lane change instead
            if (t - _lastRowT - Tick < Math.Max(RunRules.JumpTime, RunRules.SlideTime) + 0.06 && open.Count >= 2) kind = HazType.Wall;
            bool combo = cr < Street.Combo[tier] * 1.8f;   // only rows with two open lanes can mix: the share is over all of them
            int pick = open[(int)(q * (open.Count - 0.001f))];
            if (open.Count == 1) { r.Lanes[open[0]] = kind == HazType.Wall ? (q < 0.5f ? HazType.Box : HazType.Rug) : kind; }
            else if (combo)
            {   // two kinds in one row: a box and a rug side by side, or a cart beside a box (the free lane has to be read)
                var other = kind == HazType.Box ? HazType.Rug : HazType.Box;
                foreach (int l in open) r.Lanes[l] = l == pick ? (kind == HazType.Wall ? HazType.Wall : other) : (kind == HazType.Wall ? HazType.Box : kind);
                if (open.Count == 3 && q < 0.4f) { r.Lanes[open[0]] = HazType.Box; r.Lanes[open[1]] = HazType.Rug; r.Lanes[open[2]] = HazType.Wall; }
            }
            else if (kind == HazType.Wall)
            {   // full blocks: every open lane but one
                foreach (int l in open) if (l != pick) r.Lanes[l] = HazType.Wall;
            }
            else
            {   // across the street, or all but one lane
                foreach (int l in open) r.Lanes[l] = kind;
                if (open.Count == 3 && q < 0.45f) r.Lanes[pick] = null;
            }
            if (mv < Street.Moving[tier] * 3.0f)   // only a cart lane can move: the share is over the rows that have one
                for (int k = 0; k < 3; k++)
                {
                    int l = (pick + k) % 3;
                    if (r.Lanes[l] != HazType.Wall) continue;
                    move = Street.Combines(es, Street.Element.SlowCart) && mk < 0.2f ? MoveKinds.SlowCart
                         : Street.Combines(es, Street.Element.TaxiDoor) && mk < 0.35f ? MoveKinds.Door
                         : Street.Combines(es, Street.Element.RollingCylinder) && mk < 0.55f ? MoveKinds.Roll
                         : MoveKinds.For(HazType.Wall, mk);
                    moveLane = l; break;
                }
            return r;
        }

        /// One thing in one open lane, never a row that needs an answer (only when all three lanes are open).
        Row FillerRow(double t, bool[] covered)
        {
            var r = new Row();
            if (covered[0] || covered[1] || covered[2]) return r;
            int l = (int)(_rng.Value() * 2.999f); float p = _rng.Value();
            if (BonusBefore(l, t)) return r;
            r.Lanes[l] = p < 0.4f ? HazType.Box : p < 0.75f ? HazType.Rug : HazType.Wall;
            return r;
        }

        /// Something to hit (a parked front aside) in a lane with a bonus prop in the second before t.
        bool AfterBonus(Row r, double t)
        {
            if (r == null) return false;
            for (int l = 0; l < 3; l++)
            {
                var h = r.Lanes[l];
                if (!h.HasValue || Moves.Harmless(h.Value) || h == HazType.Car || h == HazType.Ramp) continue;
                if (BonusBefore(l, t)) return true;
            }
            return false;
        }

        /// A bonus prop (spring, balloon) in this lane within the second before t: nothing to hit right after it.
        bool BonusBefore(int lane, double t)
        {
            for (int i = Rows.Count - 1; i >= 0 && Rows[i].T > t - Street.BonusClear - 0.01; i--)
            {
                var h = Rows[i].Row.Lanes[lane];
                if (h == HazType.Spring || h == HazType.Balloon) return true;
            }
            return false;
        }

        /// Rests have parked cars too (runner study v3 a: the vehicles are the normal street, and the longest stretch with
        /// nothing to climb is short): a run or two along a lane, with a plank or a bus with its ladder when buses are owed,
        /// kept clear of the event's own rows and spot and a second away from any other row (rest rows stay apart). Teta's
        /// street and the wedding keep their lanes for their coins and dancers.
        void Bridge(List<Slot> slots, Section s, double t0, double t1, int idx)
        {
            double stage = StageAt(t0); float maxGap = Street.MaxGap(stage);
            if (Level != null && Kin.Dist(t1) > QuietFrom - 60) return;
            var ev = Events.Count > 0 && Events[Events.Count - 1].Section == idx ? Events[Events.Count - 1] : null;
            if (ev != null && (ev.Kind == EventKind.TetaHouse || ev.Kind == EventKind.Wedding)) return;
            _rng.Value();   // (the old skip roll: a rest now always gets its parked run when one fits)
            double cursor = t0 + 0.15;
            for (int guard = 0; guard < 4 && cursor < t1 - 0.3; guard++)
            {
                float roll = _rng.Value(); int pick = -1; double bestEnd = 0, bestFront = 0;
                for (int k = 0; k < 3; k++)
                {
                    int l = ((int)(roll * 2.999f) + k) % 3;
                    if (ev != null && ev.Lane == l) continue;
                    double front = cursor + Upper.RampLen / Kin.Speed(cursor) + 0.05;
                    while (front < t1 && NearAuthored(slots, front, 1.05)) front += 0.25;   // rest rows stay a second apart
                    double first = t1 + 2.5;
                    foreach (var sl in slots) if (!sl.Base && sl.Row != null && sl.Row.Lanes[l].HasValue && sl.T > front - 0.5 && sl.T < first) first = sl.T;
                    double end = Math.Min(t1 + 1.8, first - 1.0 - LandClear);
                    if (ev != null && ev.Lane >= 0 && front < ev.T1 + 0.3) end = Math.Min(end, ev.T0 - 0.6 - LandClear);   // its spot's whole street stays as it was
                    if (end - front < 0.7 || front > t1 - 0.2 || !CanCover(l, front - 0.8, end + LandClear)) continue;
                    if (end - front > bestEnd - bestFront) { pick = l; bestEnd = end; bestFront = front; }
                }
                if (pick < 0)
                {
                    if (ev != null && ev.Lane >= 0 && cursor < ev.T1 + 0.3) { cursor = ev.T1 + 0.3; continue; }   // after the event, then
                    break;
                }
                double m0 = Kin.Dist(bestFront), metres = Kin.Dist(bestEnd) - m0;
                double endT = -1;
                if ((_busDebt >= 0.35 || _rng.Value() < 0.5f) && metres >= Upper.BusRun(2) + 2)
                {   // a bus with its ladder (or the stairs) up the back
                    double cur = bestFront - Upper.BusRampLen / Kin.Speed(bestFront) - 0.12;
                    if (cur > t0 + 0.05) endT = LayBus(slots, idx, pick, cur, bestEnd + 0.1, stage, _rng.Value(), _rng.Value(), _rng.Value(), rest: true);
                }
                if (endT < 0)
                {
                    var run = Cars(slots, idx, pick, bestFront, (float)Math.Min(metres, Upper.Length(6)), true, true);
                    endT = run.EndT; _rampDebt -= 1;
                }
                slots.RemoveAll(x => x.Base && Math.Abs(x.T - bestFront) < 1.05);
                _lastUpEnd = Math.Max(_lastUpEnd, endT);
                cursor = endT + 0.4;
            }
        }

        static bool NearTag(List<Slot> slots, double t, double r, string prefix)
        {
            foreach (var sl in slots) if (sl.Tag != null && sl.Tag.StartsWith(prefix, StringComparison.Ordinal) && Math.Abs(sl.T - t) < r) return true;
            return false;
        }

        static bool NearAuthored(List<Slot> slots, double t, double r)
        {
            foreach (var sl in slots) if (!sl.Base && sl.Row != null && Math.Abs(sl.T - t) < r) return true;
            return false;
        }

        static bool NearThrow(List<Slot> slots, double a, double b)
        {
            foreach (var x in slots)
                if (x.T >= a && x.T <= b && x.Row != null && (x.Row.Lanes[0] == HazType.Throw || x.Row.Lanes[1] == HazType.Throw || x.Row.Lanes[2] == HazType.Throw)) return true;
            return false;
        }

        /// The coins along a spring's flight: the arc the kid flies, from the pad to where he comes down.
        void SpringCoins(List<PlannedPickup> into, int first, int idx)
        {
            for (int i = first; i < Rows.Count; i++)
            {
                var r = Rows[i]; if (r.Tag != "spring") continue;
                int lane = -1; for (int l = 0; l < 3; l++) if (r.Row.Lanes[l] == HazType.Spring) lane = l;
                if (lane < 0) continue;
                for (int c = 1; c <= 8; c++)
                {
                    double u = c / 9.0, t = r.T + u * Upper.SpringTime;
                    float y = (float)(4 * Upper.SpringHeight * u * (1 - u));
                    into.Add(new PlannedPickup { T = t, M = Kin.Dist(t), Lane = lane, Section = idx, Y = Math.Max(0.6f, y) });
                }
            }
        }

        /// The clock time at m metres along the run (inverse of Kin.Dist).
        double TimeAt(double m)
        {
            double lo = 0, hi = 1;
            while (Kin.Dist(hi) < m && hi < 1e6) hi *= 2;
            for (int i = 0; i < 48; i++) { double mid = (lo + hi) / 2; if (Kin.Dist(mid) < m) lo = mid; else hi = mid; }
            return hi;
        }

        /// Coins up high: along each run of car roofs, along the washing line at the hanging kid's height, and up in the sky
        /// where the balloons carry him. Only for the rows that made it into the plan.
        void UpperCoins(List<PlannedPickup> into, int first, int idx)
        {
            for (int i = first; i < Rows.Count; i++)
            {
                var r = Rows[i]; int lane = -1;
                for (int l = 0; l < 3; l++) if (r.Row.Lanes[l].HasValue) { lane = l; break; }
                if (lane < 0) continue;
                var t = r.Row.Lanes[lane].Value;
                if ((t == HazType.Car || t == HazType.Ramp) && (r.Tag == "bus" || r.Tag == "bus_stairs" || r.Tag == "truck"))
                {   // a long line of coins all along the bus roofs, twice as thick as on the street: the reward for getting up there
                    double end = TimeAt(r.M + r.Length - 1.0), step = 0.3 / Street.RoofCoinMul;
                    for (double c = r.T + 0.2; c <= end; c += step)
                        if (!RoofThingNear(lane, c)) into.Add(new PlannedPickup { T = c, M = Kin.Dist(c), Lane = lane, Section = idx, Y = Upper.BusTop });
                }
                else if (t == HazType.Car || t == HazType.Ramp)
                {
                    double end = TimeAt(r.M + r.Length - 1.0);
                    for (double c = r.T + 0.32; c <= end; c += 0.2) into.Add(new PlannedPickup { T = c, M = Kin.Dist(c), Lane = lane, Section = idx, Y = Upper.CarTop });
                }
                else if (t == HazType.Spring)
                {
                    for (int c = 1; c <= 8; c++)
                    {
                        double u = c / 9.0, tc = r.T + u * Upper.SpringTime;
                        into.Add(new PlannedPickup { T = tc, M = Kin.Dist(tc), Lane = lane, Section = idx, Y = (float)Math.Max(0.6, 4 * Upper.SpringHeight * u * (1 - u)) });
                    }
                }
                else if (t == HazType.Line)
                {
                    double end = TimeAt(r.M + r.Length - 0.8);
                    for (double c = r.T + 0.3; c <= end; c += 0.25) into.Add(new PlannedPickup { T = c, M = Kin.Dist(c), Lane = lane, Section = idx, Y = Upper.HangFeet });
                }
                else if (t == HazType.Balloon)
                    for (double c = r.T + 0.55; c <= r.T + RunRules.BalloonTime - 0.2; c += 0.28) into.Add(new PlannedPickup { T = c, M = Kin.Dist(c), Lane = lane, Section = idx, Y = RunRules.BalloonY });
            }
        }

        bool RoofThingNear(int lane, double t)
        {
            for (int i = Rows.Count - 1; i >= 0 && Rows[i].T > t - 0.5; i--)
                if (Rows[i].Height > 0 && Rows[i].Row.Lanes[lane].HasValue && Math.Abs(Rows[i].T - t) < 0.3) return true;
            return false;
        }

        /// The bait: coins lead into the safe lane, and a shinier row of them runs into the cart on the other side.
        void BaitCoins(List<PlannedPickup> into, int idx, int first)
        {
            foreach (var b in _baits)
            {
                Trail(into, b[0], 6, 0.24, (int)b[1], idx, first);
                Trail(into, b[0] + 0.2, 4, 0.18, (int)b[2], idx, first);
            }
            _baits.Clear();
        }

        /// Which breathing section gets which event: nothing before 26 s from the menu, then the aunt, then the uncle (from 42 s),
        /// then the rotation bag.
        EventKind ChooseEvent(double t0)
        {
            if (_breathingCount < 1) return EventKind.None;
            double e0 = t0 + EventLead;
            if (Level != null)
            {   // the stage's own events, in order, one per breathing section; none that would still run at the finish line
                int i = _breathingCount - 1;
                var evs = Level.Def.Events ?? new EventKind[0];
                if (i >= evs.Length) return EventKind.None;
                var ev = evs[i];
                if (Kin.Dist(e0 + EventDuration(ev) + EventTail) >= QuietFrom) return EventKind.None;
                if (ev == EventKind.Storm) { LastStormAt = e0; Storms++; }
                _lastEvent = ev; return ev;
            }
            if (!AfterStory && e0 < FirstEventAt) return EventKind.None;
            if (AuntAt < 0) return EventKind.Aunt;
            if (UncleAt < 0 && (AfterStory || e0 >= UncleFrom)) return EventKind.Uncle;
            if (e0 >= (AfterStory ? 0 : StormFrom) && (LastStormAt < 0 || e0 - LastStormAt >= StormEvery) && _lastEvent != EventKind.Storm)
            {   // the storm never follows itself and never steals the first two events (aunt, uncle)
                LastStormAt = e0; Storms++; _lastEvent = EventKind.Storm; return EventKind.Storm;
            }
            var th = MaybeTetaHouse(e0); if (th != EventKind.None) return th;
            return NextEvent();
        }

        /// Mom's own slippers in plain intense streets (one, two once it gets busier), each with its marked warning.
        /// Once they have joined, the aunt or the uncle throws some of them; after 25 s Mom sometimes throws a spoon, a pot or
        /// a broom instead. The same random numbers are drawn whatever happens, so later sections never depend on it.
        void PlanMomThrows(List<Slot> slots, double t0, double len, float D)
        {
            int n = 1 + (_intenseCount > 0 && D > 0.2f ? 1 : 0);   // Ahmad, 18 Dec: she throws from the first busy street
            for (int k = 0; k < 2; k++)
            {
                double tt = t0 + 2.2 + k * Math.Max(2.4, (len - 4.4) / 2) + _rng.Value() * 0.8;
                int lane = _rng.Range(0, 3);
                float who = _rng.Value(), wv = _rng.Value(); int weapon = _rng.Range(0, Cast.Weapons.Length);
                if (k >= n || tt > t0 + len - 1.6) continue;
                string tag = "mom";
                if (AuntAt >= 0 && tt > AuntAt + 3 && who < AuntThrows) tag = "aunt";
                else if (UncleAt >= 0 && tt > UncleAt + 3 && who >= 1 - UncleThrows) tag = "uncle";
                string arm = tag == "mom" ? PickWeapon(tt, wv) : null;   // the arsenal she has by now (#25)
                if (arm != null) AddWeapon(slots, tt, lane, arm, false);
                else slots.Add(Authored(tt, One(lane, HazType.Throw), tag, warn: 1.3f));
                MomThrows++;
            }
        }

        void AddFood(List<PlannedPickup> into, double t, int lane, string food, int idx, int firstRow)
        {
            if (LaneFree(lane, t, firstRow)) into.Add(new PlannedPickup { T = t, M = Kin.Dist(t), Lane = lane, Section = idx, Food = food });
        }

        Row Partial(HazType t)
        {
            var r = new Row(); int l = _rng.Range(0, 3); r.Lanes[l] = t;
            if (_rng.Value() < 0.5f) r.Lanes[(l + 1 + _rng.Range(0, 2)) % 3] = t;
            return r;
        }

        /// Feeds the section's slots to the generator in time order; the generator's reach decides every row. Lanes under a
        /// parked run are covered for each row (but a run's own rows), and a kid up on a run is followed once he comes down.
        void Process(List<Slot> slots, int idx, bool sparse)
        {
            slots.Sort((a, b) => { int c = a.T.CompareTo(b.T); return c != 0 ? c : a.Base.CompareTo(b.Base); });
            foreach (var sl in slots)
            {
                // the gap actually seen can be one fixed tick shorter than planned (arrivals land on 120 Hz ticks)
                float gap = (float)(sl.T - _lastRowT - Tick);
                var cov = CoverAt(sl.T, sl.Own - 1);
                Gen.Covered = cov;
                LandDue(sl.T);
                if (sl.Base)
                {
                    Gen.Difficulty = Difficulty(sl.T);
                    var r = sparse ? Gen.NextSparseRow(gap) : Gen.NextRow(gap);
                    _lastRowT = sl.T;
                    if (!FairGenerator.Empty(r)) Add(sl.T, r, false, "", -1, idx, 0);
                }
                else if (sl.Beat || sl.Filler)
                {   // the street's rhythm: built here, for the lanes open at this moment; a few tries, else nothing
                    for (int k = 0; k < 4; k++)
                    {
                        string mv = ""; int ml = -1;
                        var c = sl.Beat ? BeatRow(sl.T, cov, out mv, out ml) : FillerRow(sl.T, cov);
                        if (FairGenerator.Empty(c)) { Why("beat:empty"); break; }
                        if (FairGenerator.NeedsAnswer(c, cov) && sl.T - _lastAnswerT < Street.MinInputGap[TierAt(sl.T)] - 0.02) { Why("beat:gap"); break; }
                        if (!Gen.TryAccept(c, gap)) { Why(k == 3 ? "beat:unfair" : "beat:retry"); continue; }
                        if (!FairGenerator.NeedsAnswer(c, cov)) Why("beat:noanswer");
                        if (FairGenerator.NeedsAnswer(c, cov)) _lastAnswerT = sl.T;
                        _lastRowT = sl.T;
                        Add(sl.T, c, false, sl.Beat ? "beat" : "fill", -1, idx, 0, 0, mv, ml);
                        MarkCovered(sl.T, cov);
                        if (sl.Beat) Beats++;
                        break;
                    }
                }
                else if (sl.Need != null && !_accepted.Contains(sl.Need)) Drop(sl, "need");
                else if (sl.Height <= 0 && AfterBonus(sl.Row, sl.T)) Drop(sl, "bonus");
                else if (sl.Need != null && MinibusLane(sl.Row) >= 0 && !StreetFairness.MinibusHasRampBeside(MinibusLane(sl.Row), Kin.Dist(sl.T), Runs))
                {
                    if (Trace.Count < 30)
                    {
                        var nr = sl.Need as PlannedRun;
                        Trace.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture, "minibus lane {0} at {1:0.0} m: its run {2}", MinibusLane(sl.Row), Kin.Dist(sl.T),
                            nr == null ? "?" : $"lane {nr.Lane} ramp {nr.Ramp} way {nr.WayM:0.0} end {nr.EndM:0.0} listed {Runs.Contains(nr)}"));
                    }
                    Drop(sl, "ramp");
                }
                else if (_streetSection && sl.Run == null && FairGenerator.NeedsAnswer(sl.Row, cov) && sl.T - _lastAnswerT < Street.MinInputGap[TierAt(sl.T)] - 0.02) Drop(sl, "gap");
                else if (Gen.TryAccept(sl.Row, gap))
                {
                    _lastRowT = sl.T;
                    if (FairGenerator.NeedsAnswer(sl.Row, cov)) _lastAnswerT = sl.T;
                    Add(sl.T, sl.Row, sl.AllLanes, sl.Tag, sl.TagLane, idx, sl.Warn, sl.Length, sl.Move, sl.MoveLane, sl.Height);
                    MarkCovered(sl.T, cov);
                    if (sl.Run != null && Kin.Dist(sl.T) < QuietFrom) Runs.Add(sl.Run);
                    if (sl.Key != null) _accepted.Add(sl.Key);
                    if (sl.Length > 0 && Kin.Dist(sl.T) < QuietFrom)
                        for (int l = 0; l < 3; l++)
                            if (sl.Row.Lanes[l] == HazType.Car || sl.Row.Lanes[l] == HazType.Ramp) { UpSpans.Add(new[] { sl.T, TimeAt(Kin.Dist(sl.T) + sl.Length) }); break; }
                }
                else Drop(sl, "unfair");
            }
            Gen.Covered = null;
        }

        readonly HashSet<object> _accepted = new HashSet<object>();
        double _lastAnswerT = -100; bool _streetSection;
        void MarkCovered(double t, bool[] cov)
        {
            if (Rows.Count == 0 || Math.Abs(Rows[Rows.Count - 1].T - t) > 1e-9) return;   // past the finish line: not added
            var c = new bool[3]; for (int l = 0; l < 3; l++) c[l] = cov[l];
            Rows[Rows.Count - 1].Covered = c;
        }
        /// Authored rows left out, by tag (for tuning: the tests print them).
        public readonly Dictionary<string, int> DropsByTag = new Dictionary<string, int>();
        /// How the street's parked runs came out (for tuning: the tests print them).
        public readonly Dictionary<string, int> RunTries = new Dictionary<string, int>();
        void Why(string k) => RunTries[k] = RunTries.TryGetValue(k, out var n) ? n + 1 : 1;
        void Drop(Slot sl, string why = "")
        {
            DroppedRows++;
            string k = string.IsNullOrEmpty(sl.Tag) ? "?" : sl.Tag;
            if (why.Length > 0) Why("drop:" + k + ":" + why);
            // a new thing first shown by this row, which was left out: it is shown again in a later street
            Street.Element? gone = null;
            foreach (var e in FirstSeen) if (Math.Abs(e.Value - sl.T) < 1e-9) { gone = e.Key; break; }
            if (gone.HasValue) FirstSeen.Remove(gone.Value);
            DropsByTag[k] = DropsByTag.TryGetValue(k, out var n) ? n + 1 : 1;
        }

        static int MinibusLane(Row r) { for (int l = 0; l < 3; l++) if (r.Lanes[l] == HazType.Minibus) return l; return -1; }

        /// Covers that ended by t: a kid who was up there comes down in its lane, and the generator follows him from now on.
        void LandDue(double t)
        {
            foreach (var k in _covers)
                if (!k.Landed && k.To <= t) { k.Landed = true; if (!k.NoLand) Gen.Land(k.Lane); }
            if (_covers.Count > 64) _covers.RemoveAll(k => k.Landed && k.To < t - 30);
        }

        void Add(double t, Row r, bool allLanes, string tag, int tagLane, int idx, float warn, float length = 0, string move = null, int moveLane = -1, float height = 0)
        {
            if (Kin.Dist(t) >= QuietFrom) return;   // a stage's run-in to the finish line stays clear
            var pr = new PlannedRow { T = t, M = Kin.Dist(t), Row = r, AllLanes = allLanes, Tag = tag ?? "", TagLane = tagLane, Section = idx, Warn = warn, Length = length, Height = height };
            for (int l = 0; l < 3; l++) if (r.Lanes[l] == HazType.Minibus) { MinibusRows.Add(pr); break; }
            if (!string.IsNullOrEmpty(move) && moveLane >= 0) { pr.Move = move; pr.MoveLane = moveLane; }
            if (string.IsNullOrEmpty(tag) && !allLanes) Surprise(pr);
            LiveUpgrade(pr);   // round v4: the street's own walls, crates and rugs come alive now and then (EndlessDirector.Live.cs)
            Rows.Add(pr);
            LiveAdded(pr);   // the live street's own list (EndlessDirector.Live.cs)
        }

        /// Street surprises on plain rows (Ahmad, 18 Dec): the vegetable seller pushing his cart across the road, a flower pot
        /// knocked off a balcony, a neighbour crossing with her shopping, the gas truck's cylinders rolling the wrong way.
        /// Never in the first three seconds, at most one lane per row, and never two in a row too close for the tell.
        public const double SurpriseFrom = 3, MoveTell = 1.0;
        double _lastSurpriseT = -100;
        public int Surprises;
        void Surprise(PlannedRow pr)
        {
            if (pr.T < SurpriseFrom || pr.T - _lastSurpriseT < 1.6) return;
            if (Street.Moving[TierAt(pr.T)] <= 0) return;   // runner study v3 c: nothing on the move in the first tier
            float D = Difficulty(pr.T);
            if (_rng.Value() >= 0.3f + 0.3f * D) return;
            int start = _rng.Range(0, 3);
            for (int k = 0; k < 3; k++)
            {
                int l = (start + k) % 3; var h = pr.Row.Lanes[l];
                if (!h.HasValue) continue;
                string m = MoveKinds.For(h.Value, _rng.Value());
                if (m == null) continue;
                pr.Move = m; pr.MoveLane = l; _lastSurpriseT = pr.T; Surprises++;
                return;
            }
        }

        /// A coin trail in one lane, skipping any coin that would sit within 0.45 s of a hazard in that lane.
        /// lane < 0: the first lane (from a seeded start) that has no hazard along the whole trail.
        void Trail(List<PlannedPickup> into, double t0, int count, double step, int lane, int idx, int firstRow)
        {
            if (lane < 0)
            {
                int start = _rng.Range(0, 3);
                for (int k = 0; k < 3 && lane < 0; k++)
                {
                    int l = (start + k) % 3; bool free = true;
                    for (int c = 0; c < count && free; c++) free = LaneFree(l, t0 + c * step, firstRow);
                    if (free) lane = l;
                }
                if (lane < 0) return;
            }
            for (int c = 0; c < count; c++)
            {
                double t = t0 + c * step;
                if (LaneFree(lane, t, firstRow)) into.Add(new PlannedPickup { T = t, M = Kin.Dist(t), Lane = lane, Section = idx });
            }
        }

        bool LaneFree(int lane, double t, int firstRow)
        {
            foreach (var k in _covers) if (k.Lane == lane && t >= k.From && t <= k.To && !k.NoLand) return false;   // not under a parked run
            for (int i = Math.Max(0, firstRow - 2); i < Rows.Count; i++)
                if (Rows[i].Row.Lanes[lane].HasValue && Math.Abs(Rows[i].T - t) < 0.45) return false;
            return true;
        }

        /// A stage's coin star asks for its goal (stage + 4) and the street should offer half again as many before the run-in.
        /// After each section, if the coins planted so far are behind that pace for the distance covered, more trails go in
        /// free lanes of the same section (never on a row, never on a coin already there). Endless runs are untouched.
        void StageTopUp(double t0, double t1, int idx, int first)
        {
            if (Level == null) return;
            double quiet = QuietFrom, end = Math.Min(Kin.Dist(t1), quiet);
            if (quiet <= 0 || end <= 0) return;
            double need = 1.6 * Level.Def.CoinGoal * Math.Min(1.0, end / quiet) + 1;
            int have = CoinsBeforeFinish - UnderCoinsPlanned;   // the coins under the rugs come on top of the star's pace
            for (int k = 0; k < 10 && have < need; k++)
            {
                var extra = new List<PlannedPickup>();
                double t = t0 + 0.5 + _rng.Value() * Math.Max(0, (t1 - t0) - 2.0);
                Trail(extra, t, 5, 0.3, -1, idx, first);
                extra.RemoveAll(c => Pickups.Exists(p => p.Lane == c.Lane && Math.Abs(p.T - c.T) < 0.25));
                Commit(extra);
                have = CoinsBeforeFinish - UnderCoinsPlanned;
            }
        }

        void Commit(List<PlannedPickup> coins)
        {
            coins.RemoveAll(c => c.M >= QuietFrom);
            coins.Sort((a, b) => a.T.CompareTo(b.T));
            Pickups.AddRange(coins);
        }
    }
}
