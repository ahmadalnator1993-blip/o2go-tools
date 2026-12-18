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

    /// Speed and distance on the endless clock in closed form (the RunRules speed curve), so a planned arrival time maps
    /// to one exact spot on the street at every frame rate.
    public sealed class Kinematics
    {
        public readonly double V0, A, CapT;

        /// carryT: where on the RunRules curve the run starts (0 from the menu, the story's curve time after the Hara demo).
        /// hold: keep the start speed (used to measure the start difficulty).
        public Kinematics(double carryT, bool hold)
        {
            V0 = Math.Min(RunRules.MaxSpeed, RunRules.StartSpeed + RunRules.Accel * Math.Max(0, carryT));
            A = hold ? 0 : RunRules.Accel;
            CapT = A <= 0 ? double.PositiveInfinity : Math.Max(0, (RunRules.MaxSpeed - V0) / A);
        }

        public double Speed(double t) => t >= CapT ? RunRules.MaxSpeed : V0 + A * Math.Max(0, t);

        public double Dist(double t)
        {
            if (t <= 0) return V0 * t;
            if (t <= CapT) return V0 * t + 0.5 * A * t * t;
            return V0 * CapT + 0.5 * A * CapT * CapT + RunRules.MaxSpeed * (t - CapT);
        }

        public double SpeedFrac(double t) => (Speed(t) - RunRules.StartSpeed) / (RunRules.MaxSpeed - RunRules.StartSpeed);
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
        public int DroppedRows;              // authored or event rows left out because they would have been unfair
        public double PlannedUntil => _end;

        readonly Rng _rng;
        readonly float _heldDifficulty;
        double _end, _lastRowT = -100;
        bool _nextIntense;
        SectionKind _pendingIntense = SectionKind.Straight, _lastSpecial = SectionKind.Straight;
        int _pendingSide = 2, _breathingCount, _intenseCount;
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
        {
            Seed = seed; Hold = hold; AfterStory = afterStory;
            Kin = new Kinematics(carryT, hold);
            _rng = new Rng(seed * 2654435761u ^ 0x5bd1e995u);
            Gen = new FairGenerator(seed ^ 0x27d4eb2fu, 0f);
            Gen.Reset(Math.Max(0, Math.Min(2, startLane))); _startLane = Math.Max(0, Math.Min(2, startLane));
            _heldDifficulty = (float)LiveDifficulty(0);
        }

        /// A campaign stage (Campaign.cs): its own seed, start speed, difficulty from D0 to D1 over its length, its set pieces
        /// and its events in order, and a clear run-in before the finish line.
        public readonly StagePlan Level;
        public EndlessPlanner(StagePlan level, int startLane = 1)
            : this(level.Def.Seed(level.Hard), Math.Max(0, (level.Def.StartSpeed(level.Hard) - RunRules.StartSpeed) / RunRules.Accel), startLane)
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
                if (_nextIntense) PlanIntense(); else PlanBreathing();
                _nextIntense = !_nextIntense;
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
        }

        static Slot Authored(double t, Row r, string tag, bool allLanes = false, int tagLane = -1, float warn = 0)
            => new Slot { T = t, Row = r, Tag = tag, AllLanes = allLanes, TagLane = tagLane, Warn = warn };

        static Row One(int lane, HazType t) { var r = new Row(); r.Lanes[lane] = t; return r; }
        static Row All(HazType t) { var r = new Row(); r.Lanes[0] = r.Lanes[1] = r.Lanes[2] = t; return r; }

        int _setIdx;   // the next entry of a stage's own set list

        SectionKind ChooseIntense()
        {
            if (Level != null && Level.Def.Sets != null && Level.Def.Sets.Length > 0)
            {   // the stages are where Play goes first: the parked cars (roofs, plank, washing line, balloons) come straight
                // after the stage's longer warm-up and every third stretch after it (Ahmad 18 Dec: «وين البساط وين العمودي»),
                // so even the shortest stage has them before its finish line
                if (_intenseCount % 3 == 0) return SectionKind.Parking;
                // the third stretch of each three: the staircase street, the gas lorry or the souk, in turn from stage to stage
                if (_intenseCount % 3 == 2) return NewSets[(Level.Def.Id + _intenseCount / 3) % NewSets.Length];
                return Level.Def.Sets[_setIdx++ % Level.Def.Sets.Length];
            }
            if (_intenseCount == 0) return SectionKind.Straight;   // the first intense stretch is a plain street
            if (_intenseCount == 1) { _lastSpecial = SectionKind.Parking; return SectionKind.Parking; }   // the cars come early
            int roll = _rng.Range(0, 100);
            var k = roll < 10 ? SectionKind.Straight : roll < 18 ? SectionKind.Bend : roll < 28 ? SectionKind.Rooftop : roll < 37 ? SectionKind.Clothesline
                  : roll < 45 ? SectionKind.Restaurant : roll < 80 ? SectionKind.Parking : roll < 87 ? SectionKind.Stairs : roll < 94 ? SectionKind.GasTruck
                  : SectionKind.Souk;   // the upper level is the most common set piece; the stairs, the gas lorry and the souk (#26)
            if (k >= SectionKind.Rooftop)
            {
                if (k == _lastSpecial) k = SectionKind.Straight;     // never the same set piece twice running
                else _lastSpecial = k;
            }
            return k;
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
            double len = idx == 0 ? (AfterStory ? 4 : warm ? (Level != null ? StageWarmUp + 0.4 : 5) : 3) : 4 + _rng.Value() * 1.5;   // short breaths: the street never goes quiet for long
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

            int first = Rows.Count;
            Process(slots, idx, sparse: true);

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
            if ((kind == SectionKind.Parking || kind == SectionKind.GasTruck) && Kin.Dist(t0 + 14) >= QuietFrom) kind = SectionKind.Straight;   // no cars over a stage's finish line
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
                    len = PlanParking(slots, t0, D);
                    fillTo = t0 - 1;   // every row here is placed by hand: the car lanes stay clear while the cars go on
                    break;
                case SectionKind.Stairs:
                    len = PlanStairs(s, slots, t0, D);
                    fillFrom = t0 + 2.2; fillTo = t0 + len - 0.4;
                    break;
                case SectionKind.GasTruck:
                    len = PlanGasTruck(slots, t0, D);
                    fillTo = t0 - 1;   // placed by hand like the parked cars: the lorry's lane stays clear along it
                    break;
                case SectionKind.Souk:
                    len = PlanSouk(slots, t0, D);
                    fillTo = t0 - 1;
                    break;
                default:
                    {
                        len = 11 + 4 * D + _rng.Value() * 1.5;
                        if (kind == SectionKind.Bend) s.Side = _rng.Value() < 0.5f ? -1 : 1;
                        double shift = WeaponIntro(slots, t0);   // a new weapon comes alone first (#25)
                        double tp = t0 + shift;
                        if (shift > 0) fillFrom = tp + 0.7;
                        fillTo = tp + len - 0.4;
                        PlanMomThrows(slots, tp, len, D);
                        Chunks(slots, tp, len, D);
                        Springs(slots, tp, len, D);
                        Cats(slots, tp, len, D);
                        len += shift;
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
            if (kind == SectionKind.Restaurant)
                for (int i = first; i < Rows.Count; i++) if (Rows[i].Tag == "shortcut") s.ShortcutRows++;

            var coins = new List<PlannedPickup>();
            if (kind == SectionKind.Restaurant) Trail(coins, t0 + 0.8, 12, 0.35, s.Side, idx, first);
            else if (kind == SectionKind.Parking || kind == SectionKind.GasTruck) UpperCoins(coins, first, idx);
            else { Trail(coins, t0 + 1.0 + _rng.Value() * Math.Max(0, len - 3), 4, 0.3, -1, idx, first); SpringCoins(coins, first, idx); }
            Specials(coins, s, idx, first);   // the golden letter and the spotter aunties
            Commit(coins);
            StageTopUp(t0, s.T1, idx, first);   // stages: keep pace with the coin star

            _intenseCount++;
            _end = s.T1; s.M0 = Kin.Dist(s.T0); s.M1 = Kin.Dist(s.T1);
            Sections.Add(s);
        }

        // ---------------------------------------------------------------- the upper level (Upper.cs)

        /// A street of parked cars (Ahmad, 18 Dec): one lane always has no cars; one or two lanes have runs of cars to jump
        /// onto and run across (the first with a plank up to it, and a long run split so the kid jumps from roof to roof);
        /// the free lane has a washing line to jump and hang from over two boxes, and a bunch of balloons. Returns the length.
        double PlanParking(List<Slot> slots, double t0, float D)
        {
            double len = 11 + 3 * D;
            int free = _rng.Range(0, 3), a = (free + 1) % 3, b = (free + 2) % 3;
            if (_rng.Value() < 0.5f) { int x = a; a = b; b = x; }
            bool two = D > 0.2f || _rng.Value() < 0.6f, rampB = _rng.Value() < 0.35f, line = _rng.Value() < 0.7f;
            float split = _rng.Value(), offB = _rng.Value(), busRoll = _rng.Value(), padRoll = _rng.Value();
            Cars(slots, a, t0 + 1.0, t0 + len - 1.6, true, split);
            // the second lane: a bus most of the time (Ahmad 18 Dec: «وين الباصات»). Up onto it from a car roof (cars
            // stepping up to a bus), from its own ladder-ramp, or flung up by a spring mattress in front of it.
            bool bus = two && busRoll < 0.85f;
            if (bus)
            {
                double c0 = t0 + 2.3 + 0.6 * offB, end = t0 + len - 1.0;
                if (busRoll < 0.35f)
                {
                    Run(slots, b, c0, c0 + 1.15, true);              // plank, cars...
                    BusRun(slots, b, c0 + 1.15 + 0.14, end, false);  // ...and the bus right behind: jump from the last roof
                }
                else if (padRoll < 0.5f)
                {
                    slots.Add(Authored(c0 - 0.55, One(b, HazType.Spring), "spring"));
                    BusRun(slots, b, c0, end, false);
                }
                else BusRun(slots, b, c0 + 0.4, end, true);
            }
            else if (two) Cars(slots, b, t0 + 2.3 + 0.6 * offB, t0 + len - 1.2, rampB, 1 - split);
            else
            {   // no second run of cars: the lane gets a box and a rug
                slots.Add(Authored(t0 + 2.6, One(b, HazType.Box), "street"));
                slots.Add(Authored(t0 + 4.6, One(b, HazType.Rug), "street"));
            }
            double tb = t0 + 2.0;
            if (line)
            {
                double l0 = t0 + 1.5, l1 = l0 + 2.6;
                slots.Add(new Slot { T = l0, Row = One(free, HazType.Line), Tag = "line", TagLane = -1, Length = (float)(Kin.Dist(l1) - Kin.Dist(l0)) });
                slots.Add(Authored(l0 + 0.95, One(free, HazType.Box), "under_line"));
                slots.Add(Authored(l0 + 2.0, One(free, HazType.Box), "under_line"));
                tb = l1 + 0.9;
            }
            slots.Add(Authored(Math.Min(tb, t0 + len - 4.2), One(free, HazType.Balloon), "balloon"));
            // Mom keeps throwing over the cars: her slipper comes down the first car lane just after its last car, marked
            // while the kid is still up on the roofs, so he can jump to another roof or the free lane (no random draw added)
            slots.Add(Authored(t0 + len - 0.7, One(a, HazType.Throw), "mom", warn: 1.3f));
            MomThrows++;
            return len;
        }

        /// Runs of parked cars in one lane from t0 to t1: one run, or two with a gap to jump when it is long.
        void Cars(List<Slot> slots, int lane, double t0, double t1, bool ramp, float split)
        {
            if (t1 - t0 < 1.2) return;
            if (t1 - t0 > 4.2)
            {
                double mid = t0 + (t1 - t0) * (0.42 + 0.16 * split);
                Run(slots, lane, t0, mid - 0.45, ramp);
                Run(slots, lane, mid + 0.45, t1, false);   // a gap between two runs: jump from roof to roof
            }
            else Run(slots, lane, t0, t1, ramp);
        }

        void Run(List<Slot> slots, int lane, double t0, double t1, bool ramp)
        {
            float metres = (float)(Kin.Dist(t1) - Kin.Dist(t0));
            float length = Upper.Length(Upper.Cars(metres));
            slots.Add(new Slot { T = t0, Row = One(lane, ramp ? HazType.Ramp : HazType.Car), Tag = "cars", TagLane = -1, Length = length });
        }

        /// A run of parked buses in one lane from t0 (the first bus's front) to about t1, with its ladder-ramp if asked.
        void BusRun(List<Slot> slots, int lane, double t0, double t1, bool ramp)
        {
            if (t1 - t0 < 0.8) return;
            float metres = (float)(Kin.Dist(t1) - Kin.Dist(t0));
            float length = Upper.BusRun(Upper.Buses(metres));
            slots.Add(new Slot { T = t0, Row = One(lane, ramp ? HazType.Ramp : HazType.Car), Tag = "bus", TagLane = -1, Length = length });
        }

        /// Smarter streets (Ahmad 18 Dec: «الحواجز حاسة كتير غبية... ما في تنوع»): short authored patterns that ask for two
        /// or three moves in a row, as the big runners do, more of them as the street gets harder. Each row still has to pass
        /// the generator's reach (TryAccept), so a pattern that would trap the kid is dropped, never forced.
        void Chunks(List<Slot> slots, double t0, double len, float D)
        {
            int n = D < 0.2f ? 1 : D < 0.55f ? 2 : 3;
            for (int k = 0; k < n; k++)
            {
                double t = t0 + 1.6 + (len - 4.2) * (k + _rng.Value() * 0.6) / n;
                if (t > t0 + len - 2.6) break;
                int kind = _rng.Range(0, 8), l = _rng.Range(0, 3), o = (l + 1 + _rng.Range(0, 2)) % 3;
                if (NearThrow(slots, t - 0.9, t + 2.9)) continue;   // her slipper keeps its clear street
                var r1 = new Row(); var r2 = new Row(); var r3 = new Row();
                switch (kind)
                {
                    case 0:   // zigzag: walls leave one lane, then the opposite one
                        for (int i = 0; i < 3; i++) { if (i != l) r1.Lanes[i] = HazType.Wall; if (i != o) r2.Lanes[i] = HazType.Wall; }
                        break;
                    case 1:   // hurdles: a low fence across the street, twice
                        r1 = All(HazType.Box); r2 = All(HazType.Box);
                        break;
                    case 2:   // over then under: jump the fence, duck the banner
                        r1 = All(HazType.Box); r2 = All(HazType.Rug);
                        break;
                    case 3:   // the squeeze: one lane left, and it has a box in it
                        for (int i = 0; i < 3; i++) r1.Lanes[i] = i == l ? HazType.Box : HazType.Wall;
                        r2.Lanes[o] = HazType.Rug;
                        break;
                    case 4:   // the slalom: three rows, the free lane moves each time
                        for (int i = 0; i < 3; i++) { if (i != l) r1.Lanes[i] = HazType.Wall; if (i != 1) r2.Lanes[i] = HazType.Wall; if (i != o) r3.Lanes[i] = HazType.Wall; }
                        break;
                    case 6:   // over, then pick the side: a fence across, then carts leaving one lane (play study: two moves)
                        r1 = All(HazType.Box);
                        for (int i = 0; i < 3; i++) if (i != o) r2.Lanes[i] = HazType.Wall;
                        break;
                    case 7:   // the low arch: carts leave one lane with a banner over it, then a box where you come out
                        for (int i = 0; i < 3; i++) r1.Lanes[i] = i == l ? HazType.Rug : HazType.Wall;
                        r2.Lanes[l] = HazType.Box;
                        break;
                    default:  // duck, then pick the side: a banner across, then carts leaving one lane
                        r1 = All(HazType.Rug);
                        for (int i = 0; i < 3; i++) if (i != o) r2.Lanes[i] = HazType.Wall;
                        break;
                }
                double step = 0.92 - 0.12 * D;
                slots.Add(Authored(t, r1, "chunk", allLanes: false));
                slots.Add(Authored(t + step, r2, "chunk"));
                if (!FairGenerator.Empty(r3)) slots.Add(Authored(t + 2 * step, r3, "chunk"));
            }
        }

        static bool NearThrow(List<Slot> slots, double a, double b)
        {
            foreach (var x in slots)
                if (x.T >= a && x.T <= b && x.Row != null && (x.Row.Lanes[0] == HazType.Throw || x.Row.Lanes[1] == HazType.Throw || x.Row.Lanes[2] == HazType.Throw)) return true;
            return false;
        }

        /// Spring mattresses on the pavement in plain streets: run over one and fly up into a high arc of coins, over
        /// whatever is below (Ahmad 18 Dec: «وين النط العمودي»). About one street in two, more as it gets harder.
        void Springs(List<Slot> slots, double t0, double len, float D)
        {
            if (_rng.Value() > 0.45f + 0.3f * D) return;
            double t = t0 + 1.2 + _rng.Value() * Math.Max(0.5, len - 4.0);
            slots.Add(Authored(t, One(_rng.Range(0, 3), HazType.Spring), "spring"));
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
                if ((t == HazType.Car || t == HazType.Ramp) && (r.Tag == "bus" || r.Tag == "truck"))
                {   // a long line of coins all along the bus roofs: the reward for getting up there
                    double end = TimeAt(r.M + r.Length - 1.0);
                    for (double c = r.T + 0.2; c <= end; c += 0.24) into.Add(new PlannedPickup { T = c, M = Kin.Dist(c), Lane = lane, Section = idx, Y = Upper.BusTop });
                }
                else if (t == HazType.Car || t == HazType.Ramp)
                {
                    double end = TimeAt(r.M + r.Length - 1.0);
                    for (double c = r.T + 0.32; c <= end; c += 0.3) into.Add(new PlannedPickup { T = c, M = Kin.Dist(c), Lane = lane, Section = idx, Y = Upper.CarTop });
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

        /// Feeds the section's slots to the generator in time order; the generator's reach decides every row.
        void Process(List<Slot> slots, int idx, bool sparse)
        {
            slots.Sort((a, b) => { int c = a.T.CompareTo(b.T); return c != 0 ? c : a.Base.CompareTo(b.Base); });
            foreach (var sl in slots)
            {
                // the gap actually seen can be one fixed tick shorter than planned (arrivals land on 120 Hz ticks)
                float gap = (float)(sl.T - _lastRowT - Tick);
                if (sl.Base)
                {
                    Gen.Difficulty = Difficulty(sl.T);
                    var r = sparse ? Gen.NextSparseRow(gap) : Gen.NextRow(gap);
                    _lastRowT = sl.T;
                    if (!FairGenerator.Empty(r)) Add(sl.T, r, false, "", -1, idx, 0);
                }
                else if (Gen.TryAccept(sl.Row, gap))
                {
                    _lastRowT = sl.T;
                    Add(sl.T, sl.Row, sl.AllLanes, sl.Tag, sl.TagLane, idx, sl.Warn, sl.Length, sl.Move, sl.MoveLane);
                }
                else DroppedRows++;
            }
        }

        void Add(double t, Row r, bool allLanes, string tag, int tagLane, int idx, float warn, float length = 0, string move = null, int moveLane = -1)
        {
            if (Kin.Dist(t) >= QuietFrom) return;   // a stage's run-in to the finish line stays clear
            var pr = new PlannedRow { T = t, M = Kin.Dist(t), Row = r, AllLanes = allLanes, Tag = tag ?? "", TagLane = tagLane, Section = idx, Warn = warn, Length = length };
            if (!string.IsNullOrEmpty(move) && moveLane >= 0) { pr.Move = move; pr.MoveLane = moveLane; }
            if (string.IsNullOrEmpty(tag) && !allLanes) Surprise(pr);
            Rows.Add(pr);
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
            int have = CoinsBeforeFinish;
            for (int k = 0; k < 10 && have < need; k++)
            {
                var extra = new List<PlannedPickup>();
                double t = t0 + 0.5 + _rng.Value() * Math.Max(0, (t1 - t0) - 2.0);
                Trail(extra, t, 5, 0.3, -1, idx, first);
                extra.RemoveAll(c => Pickups.Exists(p => p.Lane == c.Lane && Math.Abs(p.T - c.T) < 0.25));
                Commit(extra);
                have = CoinsBeforeFinish;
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
