// Endless street plan: modular sections, intense/breathing alternation and the event rotation (Design/04-Roadmap.md, step 1).
// Pure C#, no engine types. Everything is a function of the seed and the start state, never of the frame rate or of play.
using System;
using System.Collections.Generic;

namespace MomNext.Core
{
    public enum SectionKind { Straight, Bend, Courtyard, Rooftop, Restaurant, Clothesline }
    public enum Intensity { Breathing, Intense }
    public enum EventKind { None, Wedding, Cat, Aunt, Uncle, Dad, School, Rain, Blackout, Fruit }

    /// Speed and distance on the endless clock in closed form (the RunRules speed curve), so a planned arrival time maps
    /// to one exact spot on the street at every frame rate.
    public sealed class Kinematics
    {
        public readonly double V0, A, CapT;

        /// carryT: where on the RunRules curve the run starts (0 from the menu, the story's curve time after the Hara demo).
        /// hold: keep the start speed (used to measure the start difficulty).
        public Kinematics(double carryT, bool hold, float factor = 1)
        {
            V0 = Math.Min(RunRules.MaxSpeed, RunRules.StartSpeed + (RunRules.StartSpeed + RunRules.Accel * Math.Max(0, carryT)) * factor - RunRules.StartSpeed);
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
        public MarketRoute Route;
        public int Index; public SectionKind Kind; public Intensity Intensity;
        public double T0, T1, M0, M1;      // endless clock seconds, metres along the run
        public int Side;                     // bend: -1 left / +1 right (visual only). restaurant: shortcut lane 0 or 2
        public EventKind Event = EventKind.None;
        public int ShortcutRows;             // restaurant: rows actually placed in the shortcut lane
        public double RampUp, RampDown;      // rooftop: metres where the climb ends and the drop starts

        /// Visual ground height at a point of the run. Lanes stay at the same logical height; only the picture climbs.
        public float VisualHeight(double m)
        {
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
        public bool Mandatory => FairGenerator.Mandatory(Row);
    }

    public sealed class PlannedPickup { public double T, M; public int Lane; public int Section; }

    public sealed class PlannedEvent
    {
        public EventKind Kind; public double T0, T1; public int Variant; public int Section;
        public string Id => Kind.ToString().ToLowerInvariant();
        /// Dad's event: 0 helper (holds Mom back), 1 betrayal (points the kid out, one extra telegraphed throw).
        public bool DadHelps => Kind == EventKind.Dad && Variant == 0;
    }

    /// Lays the street out ahead of the runner, section by section, from a seed.
    /// Intense and breathing-room sections alternate. Events only run inside breathing sections, with clear seconds on both
    /// sides, so no event ever overlaps a mandatory manoeuvre. Every row that can hurt passes FairGenerator.Survivors.
    public sealed class EndlessPlanner
    {
        public const double Tick = 1.0 / 120.0;
        public const double EventLead = 1.2, EventTail = 1.5;   // clear seconds between an event and the intense sections round it
        public const double RampMetres = 4000;                   // density keeps rising over the first 4 km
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
            { EventKind.Wedding, EventKind.Cat, EventKind.Aunt, EventKind.Uncle, EventKind.Dad, EventKind.School, EventKind.Rain, EventKind.Blackout, EventKind.Fruit };

        public EndlessPlanner(uint seed, double carryT, int startLane, bool hold = false, bool afterStory = false, float factor = 1)
        {
            Seed = seed; Hold = hold; AfterStory = afterStory;
            Kin = new Kinematics(carryT, hold, factor);
            _rng = new Rng(seed * 2654435761u ^ 0x5bd1e995u);
            Gen = new FairGenerator(seed ^ 0x27d4eb2fu, 0f);
            Gen.Reset(Math.Max(0, Math.Min(2, startLane)));
            _heldDifficulty = (float)LiveDifficulty(0);
        }

        /// 0..1. Half from the RunRules speed curve, half from distance run, so it keeps rising after the top speed.
        public float Difficulty(double t) => Hold ? _heldDifficulty : (float)LiveDifficulty(t);

        double LiveDifficulty(double t)
        {
            double d = 0.5 * Kin.SpeedFrac(t) + 0.5 * Math.Min(1.0, Math.Max(0, Kin.Dist(t)) / RampMetres);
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
            }
            return 0;
        }

        public MapStage Stage;
        public void PlanUntil(double t)
        {
            if(Stage!=null)return;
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
            public double T; public bool Base; public Row Row; public bool AllLanes; public string Tag; public int TagLane; public float Warn;
        }

        static Slot Authored(double t, Row r, string tag, bool allLanes = false, int tagLane = -1, float warn = 0)
            => new Slot { T = t, Row = r, Tag = tag, AllLanes = allLanes, TagLane = tagLane, Warn = warn };

        static Row One(int lane, HazType t) { var r = new Row(); r.Lanes[lane] = t; return r; }
        static Row All(HazType t) { var r = new Row(); r.Lanes[0] = r.Lanes[1] = r.Lanes[2] = t; return r; }

        SectionKind ChooseIntense()
        {
            if (_intenseCount == 0) return SectionKind.Straight;   // the first intense stretch is a plain street
            int roll = _rng.Range(0, 100);
            var k = roll < 28 ? SectionKind.Straight : roll < 46 ? SectionKind.Bend : roll < 64 ? SectionKind.Rooftop : roll < 82 ? SectionKind.Clothesline : SectionKind.Restaurant;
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

            double len = idx == 0 ? (AfterStory ? 6 : 5) : 6 + _rng.Value() * 2;
            if (kind == SectionKind.Courtyard) len = Math.Max(len, 7);
            var ev = _breathingCount >= 1 ? NextEvent() : EventKind.None;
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
                        {   // a dance stall on one side lane; the middle stays open for the dabke trail of coins
                            int side = _rng.Value() < 0.5f ? 0 : 2; pe.Variant = side;
                            slots.Add(Authored(e0 + 1.2, One(side, HazType.Stall), "wedding"));
                            slots.Add(Authored(e0 + 3.2, One(side, HazType.Stall), "wedding"));
                            break;
                        }
                    case EventKind.Cat:
                        slots.Add(Authored(e0 + 1.5, One(_rng.Range(0, 3), HazType.Cat), "cat"));
                        break;
                    case EventKind.Aunt:
                    case EventKind.Uncle:
                        {   // a relative joins Mom and throws, with the same marked warning as hers
                            string tag = ev == EventKind.Aunt ? "aunt" : "uncle"; double off = ev == EventKind.Aunt ? 0 : 0.1;
                            int a = _rng.Range(0, 3), b = (a + 1 + _rng.Range(0, 2)) % 3;
                            slots.Add(Authored(e0 + 1.5 + off, One(a, HazType.Throw), tag, warn: 1.5f));
                            slots.Add(Authored(e0 + 3.3 + off, One(b, HazType.Throw), tag, warn: 1.5f));
                            break;
                        }
                    case EventKind.Dad:
                        pe.Variant = _rng.Value() < 0.55f ? 0 : 1;
                        if (pe.Variant == 1) slots.Add(Authored(e0 + 2.0, One(_rng.Range(0, 3), HazType.Throw), "dad", warn: 1.5f));
                        break;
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
                    // rain and blackout change the picture only; the rows stay what they are
                }
                Events.Add(pe);
            }

            for (double t = t0 + 0.9; t <= s.T1 - 0.6; t += 1.81 + _rng.Value() * 0.51)
            {
                if (pe != null && t >= pe.T0 - 0.8 && t <= pe.T1 + 0.8) continue;   // the event is the content
                slots.Add(new Slot { T = t, Base = true });
            }

            int first = Rows.Count;
            Process(slots, idx, sparse: true);

            var coins = new List<PlannedPickup>();
            if (ev == EventKind.Wedding) Trail(coins, pe.T0 + 0.8, 8, 0.35, 1, idx, first);
            double ts = t0 + 0.8 + _rng.Value() * Math.Max(0, len - 3.2);
            Trail(coins, ts, 5, 0.3, -1, idx, first);
            Commit(coins);

            _breathingCount++;
            _end = s.T1; s.M0 = Kin.Dist(s.T0); s.M1 = Kin.Dist(s.T1);
            Sections.Add(s);
        }

        void PlanIntense()
        {
            double t0 = _end; int idx = Sections.Count;
            var kind = _pendingIntense;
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
                default:
                    len = 9 + 4 * D + _rng.Value() * 1.5;
                    if (kind == SectionKind.Bend) s.Side = _rng.Value() < 0.5f ? -1 : 1;
                    fillTo = t0 + len - 0.4;
                    break;
            }
            s.T1 = t0 + len;

            double g0 = 1.20 - 0.20 * D;
            for (double t = fillFrom; t <= fillTo; t += g0 + _rng.Value() * 0.12)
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
            else Trail(coins, t0 + 1.0 + _rng.Value() * Math.Max(0, len - 3), 4, 0.3, -1, idx, first);
            Commit(coins);

            _intenseCount++;
            _end = s.T1; s.M0 = Kin.Dist(s.T0); s.M1 = Kin.Dist(s.T1);
            Sections.Add(s);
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
                    Add(sl.T, sl.Row, sl.AllLanes, sl.Tag, sl.TagLane, idx, sl.Warn);
                }
                else DroppedRows++;
            }
        }

        void Add(double t, Row r, bool allLanes, string tag, int tagLane, int idx, float warn)
            => Rows.Add(new PlannedRow { T = t, M = Kin.Dist(t), Row = r, AllLanes = allLanes, Tag = tag ?? "", TagLane = tagLane, Section = idx, Warn = warn });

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

        void Commit(List<PlannedPickup> coins)
        {
            coins.Sort((a, b) => a.T.CompareTo(b.T));
            Pickups.AddRange(coins);
        }
    }
}
