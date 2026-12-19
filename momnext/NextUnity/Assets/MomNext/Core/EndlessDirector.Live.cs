// The live street (Ahmad, 19 Dec: «خلي الحواجز أذكى... بدي إياه يكون فيها شغلات لايف، يعني بائع خضار ماشي، سيارة قاطعة»,
// «ودائما الحواجز تحتيها خلي في كوين أو في جائزة»): things that really move on the street, each with its own warning; coins
// under the things you slide under; the named districts every 500 m with their own obstacles; the narrow alley, the secret
// side alley and the two-way stall (round v4, fifty list 1-11 and 23).
// Pure C#, a function of the seed like the rest of the plan. The rules stay the three answers (jump, slide, change lane) in the
// lane the thing is in when it reaches the kid, and every live thing is in that lane at least LiveMotion.Settle seconds
// before; how it gets there is a function of the seconds left before it reaches him, the same at every frame rate.
using System;
using System.Collections.Generic;

namespace MomNext.Core
{
    /// The live things. A move string may carry the side it comes from ("seller_l": it starts one lane to the left).
    public static class LiveKinds
    {
        public const string HouseDoor = "housedoor";  // a house door creaks, then swings open and a neighbour steps out (change lane)
        public const string Seller = "seller";        // the vegetable seller walks his cart up the street and changes lane once (change lane)
        public const string Ball = "kickball";        // a boy kicks his ball; it rolls across and stops in the lane (jump it)
        public const string Wash = "washstep";        // a neighbour washing her steps: soapy water spreads into the lane (jump it, or slip)
        public const string Bus = "stopbus";          // a bus at its stop pulls out into its lane (climb its ladder, or change lane)
        public const string TwoWay = "twoway";        // a stall: slide under its table, or jump up onto it where its coins are
        public const string Shutter = "shutter";      // a shop's shutter rolls down to head height (slide under)
        public const string Barrier = "barrier";      // a parking barrier bobs up and down, then comes down (slide under)
        public const string Car = "carcross";         // a car noses out of a side street and stops across two lanes (change lane)
        public const string CarIn = "carin";          // a car turns in from a side street and stops in the lane (change lane)

        /// Placed as live rows on the street (the bus is a bus run's own look).
        public static readonly string[] All = { HouseDoor, Seller, Ball, Wash, TwoWay, Shutter, Barrier, Car, CarIn };
        /// Round v3's movers, moving now too: the rolling gas cylinder, the taxi door, the handcart that slows down.
        public static readonly string[] Movers = { MoveKinds.Roll, MoveKinds.Door, MoveKinds.SlowCart };

        /// The kind without its side ("seller_l" -> "seller"), and the side it starts on (-1 left, +1 right, 0 none).
        public static string Base(string move, out int dir)
        {
            dir = 0;
            if (string.IsNullOrEmpty(move)) return "";
            if (move.EndsWith("_l", StringComparison.Ordinal)) { dir = -1; return move.Substring(0, move.Length - 2); }
            if (move.EndsWith("_r", StringComparison.Ordinal)) { dir = 1; return move.Substring(0, move.Length - 2); }
            return move;
        }
        public static string Base(string move) => Base(move, out _);
        public static string WithSide(string kind, int dir) => dir < 0 ? kind + "_l" : dir > 0 ? kind + "_r" : kind;

        public static bool Is(string move) { var k = Base(move); return Array.IndexOf(All, k) >= 0 || k == Bus; }
        /// A live thing or one of the movers: something whose picture LiveMotion moves.
        public static bool Moving(string move) { var k = Base(move); return Is(k) || Array.IndexOf(Movers, k) >= 0; }

        /// The answer it asks for once it is in its lane.
        public static HazType Type(string kind)
        {
            switch (Base(kind))
            {
                case Ball: return HazType.Box;
                case Wash: return HazType.Puddle;
                case TwoWay: case Shutter: case Barrier: return HazType.Rug;
                default: return HazType.Wall;   // the door, the seller's cart, the crossing car
            }
        }

        /// Things that belong to the houses and shops beside the street: only in the outside lanes.
        public static bool Side(string kind) { var k = Base(kind); return k == HouseDoor || k == Shutter || k == Wash; }

        /// The stage (a campaign stage, or the stage an endless run plays like) from which each one is on the street.
        public static int From(string kind)
        {
            switch (Base(kind))
            {
                case HouseDoor: case Ball: return 2;
                case Seller: case TwoWay: return 3;
                case Wash: return 4;
                case Shutter: case Bus: return 5;
                case Barrier: return 6;
                case Car: case CarIn: return Street.MinibusFrom;   // a vehicle crossing, with the minibuses
            }
            return 2;
        }
    }

    /// Where a live thing is against its lane at tta seconds before it reaches the kid (the picture; the rules use the lane).
    public struct LivePose
    {
        public float X, Z, Y;   // metres: across (toward the right), further down the street, up
        public float Open;      // 0..1: a door's swing, a shutter or a barrier coming down, the water spreading
        public float Spin;      // radians rolled (the ball, the cylinder)
        public int Arrow;       // the warning arrow on the road: -1 it is moving left, +1 right, 0 none
        public bool Tell;       // its warning is on (the creak, the horn, the blinker, the arrow)
    }

    public static class LiveMotion
    {
        /// Every live thing is in its own lane, and stays there, at least this long before it reaches the kid: time to see it
        /// (0.35 s) and change two lanes (0.51 s) with some to spare.
        public const float Settle = 1.0f;
        /// Its warning starts this long before it reaches him.
        public static float TellAt(string move)
        {
            switch (LiveKinds.Base(move))
            {
                case LiveKinds.Bus: return 4.4f;
                case LiveKinds.Seller: return 2.8f;
                case LiveKinds.HouseDoor: return 2.6f;
                case LiveKinds.Car: case LiveKinds.CarIn: return 2.7f;
            }
            return 2.4f;
        }
        /// The side a thing comes from: the pavement beside an outside lane, else by its id.
        public static int SideOf(int lane, int id) => lane == 0 ? -1 : lane == 2 ? 1 : (id & 1) == 0 ? -1 : 1;
        public const float LaneGap = 1.9f;   // RunRules.Lanes are this far apart

        /// 0 when x is at a (or before it), 1 at b (or after it), smooth in between; a and b in seconds left, a > b.
        static float Ease(double a, double b, double x)
        {
            double u = (a - x) / Math.Max(1e-6, a - b);
            u = Math.Max(0, Math.Min(1, u));
            return (float)(u * u * (3 - 2 * u));
        }
        /// Like Ease, but fast at first and slowing into its place (a thrown ball, a braking car).
        static float Out(double a, double b, double x)
        {
            double u = (a - x) / Math.Max(1e-6, a - b);
            u = Math.Max(0, Math.Min(1, u));
            return (float)(1 - (1 - u) * (1 - u));
        }

        public static LivePose Pose(string move, int lane, int id, double tta)
        {
            var p = new LivePose();
            int dir; string k = LiveKinds.Base(move, out dir);
            const double s = Settle;
            double t = Math.Max(0, tta);
            int side = SideOf(lane, id);
            float tell = TellAt(move);
            p.Tell = tta > 0 && tta <= tell;
            switch (k)
            {
                case LiveKinds.HouseDoor:
                    {   // the creak first (the door ajar, rattling), then it swings right open and she steps out into the lane
                        float ajar = Ease(tell, tell - 0.2, t) * (0.14f + 0.04f * (float)Math.Sin(t * 37));
                        float open = Ease(s + 1.0, s + 0.15, t);
                        p.Open = t <= s ? 1f : Math.Max(ajar * (1 - open) + open, 0f);
                        p.X = side * 1.3f * (1 - Ease(s + 0.7, s, t));   // where she stands: on her step, then in the lane
                        break;
                    }
                case LiveKinds.Seller:
                    {   // walking up the street toward the kid, one lane over, then he steers his cart across into this lane
                        int from = dir != 0 ? dir : side;
                        p.Z = 1.2f * (float)Math.Max(0, t - s);   // he stops once he is across
                        float k2 = Ease(s + 0.95, s, t);
                        p.X = from * LaneGap * (1 - k2);
                        if (tta <= tell && t > s + 0.05) p.Arrow = -from;
                        break;
                    }
                case LiveKinds.Ball:
                    {   // kicked off the pavement, it rolls across and slows to a stop in the lane
                        float k2 = Out(s + 1.3, s, t);
                        p.X = side * 5.0f * (1 - k2);
                        p.Spin = p.X / 0.22f;
                        p.Y = 0.25f * (float)Math.Abs(Math.Sin((1 - k2) * Math.PI * 3)) * (1 - k2);
                        break;
                    }
                case LiveKinds.Wash:
                    { float e = Ease(s + 1.7, s, t); p.Open = t <= s ? 1f : e + (1 - e) * 0.15f * Ease(tell, tell - 0.2, t); }   // the water spreads
                    break;
                case LiveKinds.Bus:
                    {   // at its stop half on the pavement, blinking, then it pulls out into the lane well before its ladder
                        float k2 = Ease(s + 2.6, s + 1.2, t);
                        p.X = side * 1.6f * (1 - k2);
                        p.Tell = tta > s + 1.2 && tta <= tell;   // the blinker, until it is in the lane
                        break;
                    }
                case LiveKinds.Shutter:
                    { float e = Ease(s + 1.1, s, t); p.Open = t <= s ? 1f : e + (1 - e) * 0.1f * Ease(tell, tell - 0.2, t); }
                    break;
                case LiveKinds.Barrier:
                    {   // bobbing up and down (open, shut, open...), then down for good
                        float bob = 0.5f + 0.5f * (float)Math.Cos(t * 2.4);
                        float k2 = Ease(tell, s, t);
                        p.Open = t <= s ? 1f : bob * (1 - k2) + k2;
                        break;
                    }
                case LiveKinds.Car:
                    {   // noses out of a side street and brakes to a stop across two lanes, the horn first
                        int from = dir != 0 ? dir : side;
                        float k2 = Out(s + 1.6, s, t);
                        p.X = from * 7.0f * (1 - k2);
                        break;
                    }
                case LiveKinds.CarIn:
                    {   // turns in out of a side street (across the street at first, then along the lane) and stops
                        int from = dir != 0 ? dir : side;
                        float k2 = Out(s + 1.5, s, t);
                        p.X = from * 6.0f * (1 - k2);
                        p.Open = k2;   // how far it has turned into the lane
                        break;
                    }
                case MoveKinds.Roll:
                    {   // a gas cylinder rolls off the pavement (or off the lorry) and comes to rest in the lane
                        float k2 = Out(s + 1.4, s, t);
                        p.X = side * 6.0f * (1 - k2);
                        p.Spin = p.X / 0.3f;
                        break;
                    }
                case MoveKinds.Door:
                    p.Open = Ease(s + 0.9, s, t);   // the taxi's door swings out, the hazard lights blink first
                    break;
                case MoveKinds.SlowCart:
                    {   // pushed up the lane ahead of him at 5 m/s, then slowing to a stop: it closes slowly, then fast
                        const double u0 = 5, slow = 1.3;
                        double d = t <= s ? 0 : t < s + slow ? 0.5 * u0 / slow * (t - s) * (t - s) : 0.5 * u0 * slow + u0 * (t - s - slow);
                        p.Z = (float)d;
                        break;
                    }
            }
            return p;
        }
    }

    /// The named districts of the endless run (fifty list #23): every 500 m another one (invented names, never a real place),
    /// each with its own live things on the street; a stage's district is its world's.
    public static class LiveDistricts
    {
        public const double Metres = 500;
        public const int Count = 6;
        public static int At(double metres) => metres < 0 ? 0 : (int)(metres / Metres) % Count;
        static readonly int[] WorldDistrict = { 0, 2, 5, 3, 1 };
        public static int ForStage(int id) => WorldDistrict[Math.Max(0, Math.Min(WorldDistrict.Length - 1, (id - 1) / 6))];
        /// UiText keys: the district's name (district_N) and what to look out for there.
        public static string NameKey(int d) => "district_" + ((d % Count) + Count) % Count;
        public static string TipKey(int d) => "live_tip_" + ((d % Count) + Count) % Count;

        /// Each district's live things and how often each comes (out of 10).
        static readonly string[][] Mix =
        {
            new[] { LiveKinds.HouseDoor, LiveKinds.Ball, LiveKinds.Wash, LiveKinds.Seller },     // the old lane: doors, kids, doorsteps
            new[] { LiveKinds.Car, LiveKinds.Ball, LiveKinds.Seller, LiveKinds.Barrier, LiveKinds.CarIn },   // the seaside quarter: traffic
            new[] { LiveKinds.Seller, LiveKinds.TwoWay, LiveKinds.Shutter, LiveKinds.Ball },     // the green market: carts and stalls
            new[] { LiveKinds.TwoWay, LiveKinds.Shutter, LiveKinds.HouseDoor, LiveKinds.Seller },// the lantern bazaar: stalls and shutters
            new[] { LiveKinds.Wash, LiveKinds.HouseDoor, LiveKinds.Barrier, LiveKinds.Ball },    // jasmine quarter: washing day
            new[] { MoveKinds.Roll, LiveKinds.Barrier, LiveKinds.Car, LiveKinds.Wash, LiveKinds.CarIn },     // the stone steps: cylinders rolling down
        };
        static readonly int[][] Weight = { new[] { 4, 3, 2, 1 }, new[] { 2, 2, 3, 1, 3 }, new[] { 4, 3, 2, 1 }, new[] { 4, 3, 2, 1 }, new[] { 4, 3, 2, 1 }, new[] { 4, 2, 1, 1, 3 } };

        public static IList<string> Kinds(int d) => Mix[((d % Count) + Count) % Count];

        /// The district's pick for a roll in [0, 1), among the things already on the street at this stage; null for none.
        public static string Pick(int d, float roll, double stage)
        {
            var mix = Mix[((d % Count) + Count) % Count]; var w = Weight[((d % Count) + Count) % Count];
            int total = 0;
            for (int i = 0; i < mix.Length; i++) if (Open(mix[i], stage)) total += w[i];
            if (total == 0) return stage >= LiveKinds.From(LiveKinds.Ball) ? LiveKinds.Ball : null;
            float x = roll * total, c = 0;
            for (int i = 0; i < mix.Length; i++)
            {
                if (!Open(mix[i], stage)) continue;
                c += w[i];
                if (x < c) return mix[i];
            }
            for (int i = mix.Length - 1; i >= 0; i--) if (Open(mix[i], stage)) return mix[i];
            return null;
        }

        /// Like Pick, among the things of one answer only (null when the district has none open).
        public static string PickOf(int d, float roll, double stage, HazType answer)
        {
            var mix = Mix[((d % Count) + Count) % Count]; var w = Weight[((d % Count) + Count) % Count];
            int total = 0;
            for (int i = 0; i < mix.Length; i++) if (Open(mix[i], stage) && Answer(mix[i]) == answer) total += w[i];
            if (total == 0) return null;
            float x = roll * total, c = 0; string last = null;
            for (int i = 0; i < mix.Length; i++)
            {
                if (!Open(mix[i], stage) || Answer(mix[i]) != answer) continue;
                c += w[i]; last = mix[i];
                if (x < c) return mix[i];
            }
            return last;
        }
        static HazType Answer(string kind) => kind == MoveKinds.Roll ? HazType.Wall : LiveKinds.Type(kind);

        public static bool Open(string kind, double stage)
            => kind == MoveKinds.Roll ? Street.Combines(stage, Street.Element.RollingCylinder) : stage >= LiveKinds.From(kind);
    }

    /// A secret side alley (fifty list #11): jump at its glowing gap while in its lane and the kid cuts through, Mom has to go round.
    public sealed class PlannedSecret { public double T, M; public int Lane; }

    public sealed partial class EndlessPlanner
    {
        Rng _liveRng;
        Rng LiveRng => _liveRng ??= new Rng(Seed * 0x85EBCA6Bu ^ 0x11FE5u);

        /// Live rows per 10 s of street, by tier (Ahmad: «أعطيني حواجز ذكية جدا»).
        public static readonly float[] LivePer10 = { 1.4f, 2.0f, 2.4f, 2.8f, 3.0f, 3.2f };
        /// Endless: the live street starts this far in (the warm-up and the first plank come first).
        public const double LiveFromMetres = 120;
        /// The capture's showcase: every live kind in turn from the first street, whatever the stage (CaptureDriver only).
        public static bool LiveShowcase;
        readonly bool _showcase = LiveShowcase;
        int _showcaseNext;

        /// The planned rows that carry a live thing, in order.
        public readonly List<PlannedRow> LiveRows = new List<PlannedRow>();
        /// How many of each live thing the plan placed (by kind), and the slide-under rows that got coins under them.
        public readonly Dictionary<string, int> LiveCount = new Dictionary<string, int>();
        public int UnderCoinLanes, SlideLanes, Alleys, AlleyRows, TwoWayTops;
        public readonly List<PlannedSecret> Secrets = new List<PlannedSecret>();
        public readonly List<double[]> AlleySpans = new List<double[]>();   // [from, to, open lane]
        double _nextSecretT = -1, _nextAlleyT = -1;

        /// The district the street is in at clock t.
        public int DistrictAt(double t) => Level != null ? LiveDistricts.ForStage(Level.Def.Id) : LiveDistricts.At(Kin.Dist(t));

        bool LiveOn(double t) => _showcase || (Level != null ? (Level.Def.Id >= 2 || Level.Hard) && !StageIntroPending : !Hold && Kin.Dist(t) >= LiveFromMetres);
        /// A stage shows its own new thing first (the Mario rule): the live street keeps out of the way until it has.
        bool StageIntroPending { get { var e = Street.NewAt(Level.Def.Id); return Array.IndexOf(Shown, e) >= 0 && Introducing(e); } }
        /// The new things the street itself shows alone first (the others are a boss, the weather or Mom's hand).
        static readonly Street.Element[] Shown =
        {
            Street.Element.BusFromCars, Street.Element.StairsStreet, Street.Element.SpringAndLine, Street.Element.CrossingCat, Street.Element.Minibus,
            Street.Element.BalloonAndRoofHop, Street.Element.RollingCylinder, Street.Element.TaxiDoor, Street.Element.Funnel, Street.Element.RoofHazards, Street.Element.SlowCart,
        };
        /// Share of the street's own rows (the rhythm's beats, the zigzags and gates) whose wall, crate or rug comes alive, by tier:
        /// the same answer in the same lane, now a door that swings open, a seller who steers in, a ball kicked across.
        public static readonly float[] UpgradeShare = { 0.3f, 0.35f, 0.4f, 0.45f, 0.5f, 0.5f };
        public int Upgrades, RhythmChains;
        bool _liveRest;
        /// Coins under the rugs before a stage's finish line (the coin star's top-up leaves them out of its count).
        public int UnderCoinsPlanned;

        /// Called by Add for each street row as it goes into the plan (after the generator accepted it): now and then one of its
        /// things becomes one of the district's live things of the same answer. The lanes and the answer never change (a crate
        /// can become the soapy doorstep: both are jumped), so the fairness the generator checked still holds.
        void LiveUpgrade(PlannedRow pr)
        {
            if (!(_streetSection || _liveRest) || (pr.Move.Length > 0 && !PlainMover(pr.Move)) || pr.AllLanes || pr.Height > 0 || pr.Length > 0) return;
            if (!(pr.Tag == "beat" || pr.Tag == "zigzag" || pr.Tag == "gate" || pr.Tag == "fill" || pr.Tag == "")) return;
            if (!LiveOn(pr.T)) return;
            int tier = TierAt(pr.T);
            if (pr.Tag == "beat" && tier == 0 && !_showcase) return;   // runner study v3: nothing on the move among the first tier's beats
            var rng = LiveRng; float roll = rng.Value(), pick = rng.Value(), r2 = rng.Value();
            if (!_showcase && roll >= UpgradeShare[tier]) return;
            var cov = CoverAt(pr.T, -1);
            double es = ElemStage(pr.T);
            IList<string> kinds = _showcase ? (IList<string>)LiveKinds.All : LiveDistricts.Kinds(DistrictAt(pr.T));
            int n = kinds.Count, start = _showcase ? _showcaseNext : (int)(pick * (n - 0.001f));
            for (int k = 0; k < n; k++)
            {
                string kind = kinds[(start + k) % n];
                if (!_showcase && !LiveDistricts.Open(kind, es)) continue;
                if (TryUpgrade(pr, kind, cov, r2)) { Upgrades++; if (_showcase) _showcaseNext = start + k + 1; return; }
            }
        }

        /// Round v2's plain surprises (a cart, a neighbour crossing, a pot, a blanket) may become the district's own live thing.
        static bool PlainMover(string m) => m == MoveKinds.Cart || m == MoveKinds.Walker || m == MoveKinds.Oncoming || m == MoveKinds.Drop || m == MoveKinds.Sheet;

        bool TryUpgrade(PlannedRow pr, string kind, bool[] cov, float r2)
        {
            var lanes = pr.Row.Lanes;
            bool Free(int l) => l >= 0 && l <= 2 && !lanes[l].HasValue && !cov[l];
            if (!Free(0) && !Free(1) && !Free(2) && LiveKinds.Type(kind) == HazType.Wall) return false;   // the only street lane is never closed by a live thing
            if (kind == LiveKinds.Car)
            {
                for (int k = 0; k < 2; k++)
                {
                    int l = r2 < 0.5f ? k : 1 - k, o = l == 0 ? 2 : 0;
                    if (lanes[l] != HazType.Wall || lanes[l + 1] != HazType.Wall || cov[l] || cov[l + 1] || !Free(o)) continue;
                    pr.Move = LiveKinds.WithSide(kind, r2 < 0.25f || (r2 >= 0.5f && r2 < 0.75f) ? -1 : 1); pr.MoveLane = l;
                    return true;
                }
                return false;
            }
            var want = kind == MoveKinds.Roll ? HazType.Wall : LiveKinds.Type(kind);
            var from = want == HazType.Puddle ? HazType.Box : want;   // the soapy step is jumped, like a crate
            int s0 = (int)(r2 * 2.999f);
            for (int k = 0; k < 3; k++)
            {
                int l = (s0 + k) % 3;
                if (lanes[l] != from || cov[l] || (LiveKinds.Side(kind) && l == 1)) continue;
                string move = kind == LiveKinds.CarIn ? LiveKinds.WithSide(kind, l == 0 ? -1 : l == 2 ? 1 : (r2 < 0.5f ? -1 : 1)) : kind;
                if (kind == LiveKinds.Seller)
                {   // he starts in a free lane next to his own
                    int f = Free(l - 1) ? l - 1 : Free(l + 1) ? l + 1 : -1;
                    if (f < 0) continue;
                    move = LiveKinds.WithSide(kind, f - l);
                }
                if (want == HazType.Puddle) lanes[l] = HazType.Puddle;
                pr.Move = move; pr.MoveLane = l;
                return true;
            }
            return false;
        }

        /// The alley's rows come this far apart (breathing rows stay a second apart).
        public const double AlleyStep = 1.05;

        void LiveWhy(string k) => Why(k);

        /// Live rows along a street (called by PlanStreet before the rhythm's beats, which then keep clear of them). Each comes
        /// where nothing else is within the tier's answer gap, never near Mom's marked slippers or a new thing shown alone, and
        /// most come with a second, still thing in another lane so the one free lane has to be read.
        void LiveSlots(List<Slot> slots, double a, double b, double stage)
        {
            if (!LiveOn(a) || (Level != null && !_showcase)) return;   // a stage's rows stay its book's: there its own rows come alive (LiveUpgrade)
            int tier = Street.Tier(stage);
            double gap = Street.MinInputGap[tier];
            var rng = LiveRng;
            int n = (int)Math.Floor(LivePer10[tier] * (b - a) / 10 + rng.Value());
            if (_showcase) n = Math.Max(n, (int)((b - a) / 2.5));
            // the moments along the street with room for one more thing: nothing within the answer gap, Mom's marks well clear
            var spots = new List<double>();
            for (double tt = a + 0.6; tt <= b - 0.8; tt += 0.2)
                if (!Quiet(tt, 0.8) && !HurtNear(slots, tt, gap) && !NearThrow(slots, tt - 1.2, tt + 1.2) && !NearTag(slots, tt, 1.7, "new_")
                    && (!_showcase || OpenLanes(tt - 1.2, tt + 0.5).Count >= 2)) spots.Add(tt);   // the capture: room for the seller and the cars too
            for (int k = 0; k < n; k++)
            {
                float roll = rng.Value(), r2 = rng.Value(), r3 = rng.Value(), r4 = rng.Value(), rw = rng.Value(), rp = rng.Value();
                double t = 0; bool ok = false;
                for (int tries = 0; tries < 6 && !ok && spots.Count > 0; tries++)
                {
                    int i = (int)(rp * (spots.Count - 0.001f)); rp = rng.Value();
                    t = spots[i]; spots.RemoveAt(i);
                    ok = !HurtNear(slots, t, gap);   // a thing placed since may sit close
                }
                if (!ok) { LiveWhy("live:busy"); continue; }
                if (tier >= 1 && !_showcase && rng.Value() < 0.3f && RhythmChain(slots, t, tier)) { RhythmChains++; PatternsPlanned++; LiveWhy("live:rhythm"); continue; }   // fifty list #7
                // the district the kid is in when it comes (a long street can run into the next one); where two lanes are open, most
                // often one of its things that closes a lane (a door, the seller, a car), which the street's own rows rarely have
                string kind;
                if (_showcase) kind = LiveKinds.All[_showcaseNext++ % LiveKinds.All.Length];
                else
                {
                    kind = OpenLanes(t - 0.7, t + 0.4).Count >= 2 && rw < 0.65f ? LiveDistricts.PickOf(DistrictAt(t), roll, ElemStage(t), HazType.Wall) : null;
                    kind = kind ?? LiveDistricts.Pick(DistrictAt(t), roll, ElemStage(t));
                }
                if (kind == null) continue;
                if (_showcase)
                {   // the capture: its turn first, else the next one that fits here
                    bool put = false;
                    for (int j = 0; j < LiveKinds.All.Length && !put; j++)
                        if (LiveRow(slots, LiveKinds.All[(_showcaseNext - 1 + j) % LiveKinds.All.Length], t, r2, r3, r4)) { put = true; if (j > 0) _showcaseNext--; }   // a stand-in: the turn stays
                    if (!put) _showcaseNext--;   // its turn comes again
                    continue;
                }
                if (!LiveRow(slots, kind, t, r2, r3, r4)) LiveWhy("live:nolane:" + kind); else LiveWhy("live:ok");
            }
        }

        /// One live row at t: the live thing in its lane and, now and then, a still thing (a crate to jump or a rug to duck) in
        /// another open lane, leaving one lane free. The seller starts in the lane that looks free and steers into his own.
        bool LiveRow(List<Slot> slots, string kind, double t, float r2, float r3, float r4)
        {
            var open = OpenLanes(t - 0.7, t + 0.4);
            var row = new Row(); string move = kind; int lane;
            if (open.Count == 1 && LiveKinds.Type(kind) == HazType.Wall) kind = LiveKinds.Ball;   // a lane to change into is needed: a thing to jump instead
            move = kind;
            if (kind == LiveKinds.Car)
            {   // across two lanes side by side; it comes from the side of the free lane or the other
                if (open.Count < 3) return false;
                lane = r2 < 0.5f ? 0 : 1; int free = lane == 0 ? 2 : 0;
                row.Lanes[lane] = HazType.Wall; row.Lanes[lane + 1] = HazType.Wall;
                int from = r3 < 0.5f ? (free == 2 ? 1 : -1) : (free == 2 ? -1 : 1);
                move = LiveKinds.WithSide(kind, from);
            }
            else
            {
                var cand = new List<int>();
                foreach (int l in open) if (!LiveKinds.Side(kind) || l != 1) cand.Add(l);
                if (cand.Count == 0) return false;
                lane = cand[(int)(r2 * (cand.Count - 0.001f))];
                var type = LiveKinds.Type(kind);
                row.Lanes[lane] = type;
                var others = new List<int>(); foreach (int l in open) if (l != lane) others.Add(l);
                int free;
                if (others.Count == 0)
                {   // the only lane on the street (the others are parked runs): jump it or duck it there, or be up on the roofs
                    slots.Add(new Slot { T = t, Row = row, Tag = "live", TagLane = -1, Move = move, MoveLane = lane });
                    return true;
                }
                if (kind == LiveKinds.Seller)
                {   // he starts in the lane next to his own that looks free
                    free = -1; foreach (int l in others) if (Math.Abs(l - lane) == 1) { free = l; break; }
                    if (free < 0) return false;
                    move = LiveKinds.WithSide(kind, free - lane);
                }
                else free = others[(int)(r3 * (others.Count - 0.001f))];
                if (kind == LiveKinds.CarIn) move = LiveKinds.WithSide(kind, lane == 0 ? -1 : lane == 2 ? 1 : (r3 < 0.5f ? -1 : 1));   // it turns in from the side street nearest its lane
                if (open.Count == 3 && r4 < 0.6f)
                {   // a still thing in the third lane: its free lane has to be read
                    int m = 3 - lane - free;
                    row.Lanes[m] = type == HazType.Rug ? HazType.Box : type == HazType.Box ? HazType.Rug : (r3 < 0.5f ? HazType.Box : HazType.Rug);
                }
            }
            slots.Add(new Slot { T = t, Row = row, Tag = "live", TagLane = -1, Move = move, MoveLane = lane });
            return true;
        }

        /// Delivery vans parked along the souk's stall side now and then (round v4, parked runs inside the set pieces): up on
        /// their roofs the kid runs over the crowd; the stalls stand where the vans are not.
        void SoukVans(List<Slot> slots, int lane, double t0, double len)
        {
            if (Level != null || !LiveOn(t0) || LiveRng.Value() >= 0.6f) return;   // endless only
            double cur = t0 + 0.2, stage = StageAt(t0);
            for (int g = 0; g < 4 && cur < t0 + len - 2.0; g++)
            {
                double end = LayBus(slots, SectionIndexHint, lane, cur, t0 + len + 1.2, stage, LiveRng.Value(), LiveRng.Value(), LiveRng.Value());
                if (end < 0) break;
                _lastUpEnd = Math.Max(_lastUpEnd, end); SoukVanRuns++;
                cur = end + 0.3;
            }
        }
        public int SoukVanRuns;

        /// Gas cylinders rolling off the lorry (fifty list #9): from the stage where the rolling cylinder mixes with other things.
        string LorryRoll(double t, int k) => k % 4 == 0 && Street.Combines(ElemStage(t), Street.Element.RollingCylinder) ? MoveKinds.Roll : null;

        /// The rhythm chain (fifty list #7): jump, slide, jump across the open lanes on the beat. In place of a zigzag now and then.
        static double RhythmBeat(int tier) => Math.Max(Math.Max(RunRules.JumpTime, RunRules.SlideTime) + 0.08, Math.Max(Street.MinInputGap[tier], 0.95 - 0.02 * tier));   // a jump or a duck ends before the next
        bool RhythmChain(List<Slot> slots, double t, int tier)
        {
            double beat = RhythmBeat(tier);
            double end = t + 2 * beat;
            var open = OpenLanes(t - 0.6, end + 0.4);
            if (open.Count < 2 || HurtNear(slots, end, Street.MinInputGap[tier]) || Busy(slots, t - 0.9, end + 0.9) || NearThrow(slots, t - 1.3, end + 1.3) || Quiet(end, 0.8)) return false;
            var kinds = new[] { HazType.Box, HazType.Rug, HazType.Box };
            for (int k = 0; k < 3; k++)
            {
                var r = new Row(); foreach (int l in open) r.Lanes[l] = kinds[k];
                slots.Add(Authored(t + k * beat, r, "rhythm"));
            }
            return true;
        }

        /// The narrow alley (fifty list #10): in a quiet rest, the street squeezes between two houses and only one lane goes on
        /// for a few seconds, coins along it. Its two closed lanes are kept like a parked run's (nothing else goes in them) and
        /// its mouth is one row the generator checks like any other.
        void Alley(List<Slot> slots, double t0, double t1, int idx)
        {
            if (Level != null || !LiveOn(t0) || Kin.Dist(t0) < 300) return;   // endless only: a stage's street stays as its book has it
            if (_nextAlleyT < 0) _nextAlleyT = Level != null ? 20 : 30;
            if (t0 < _nextAlleyT && !_showcase) return;
            var rng = LiveRng;
            double len = 2.6 + 0.2 * Street.Tier(StageAt(t0)) + 0.4 * rng.Value();
            double b = t1 - 1.2, a = b - len;   // near the rest's end: its parked cars come first, in the alley's lanes
            if (a < t0 + 1.6) { a = t0 + 1.6; if (b - a < 2.0) return; }
            if (Level != null && Kin.Dist(b) > QuietFrom - 60) return;
            if (Quiet(a, 1.0) || Busy(slots, a - 1.0, b + 0.6)) return;
            foreach (var sl in slots) if (!sl.Base && sl.Row != null && sl.T > a - 1.06 && sl.T < b + 1.06) return;   // rest rows stay a second apart
            int open = (int)(rng.Value() * 2.999f);
            int x = (open + 1) % 3, y = (open + 2) % 3;
            if (Covered(open, a - 0.5, b + 0.5) || !CanCover(x, a + 0.02, b + 0.2)) return;
            AddCover(x, a + 0.02, b + 0.2, true);
            if (!CanCover(y, a + 0.02, b + 0.2)) { _covers.RemoveAt(_covers.Count - 1); return; }
            AddCover(y, a + 0.02, b + 0.2, true);
            slots.RemoveAll(sl => sl.Base && sl.T > a - 1.0 && sl.T < b + 0.6);
            const double step = AlleyStep;
            for (double t = a; t <= b + 1e-9; t += step)
            {
                var r = new Row(); r.Lanes[x] = HazType.Wall; r.Lanes[y] = HazType.Wall;
                slots.Add(new Slot { T = t, Row = r, Tag = "alley", TagLane = -1 });
            }
            AlleySpans.Add(new[] { a, b, open });
            Alleys++;
            _nextAlleyT = b + (Level != null ? 16 : 18) + 8 * rng.Value();
        }

        /// Events that leave the lanes alone (the picture, a voice, Mom's own feet): a narrow alley can come in their rest.
        static bool AlleyFits(EventKind e) => e == EventKind.Rain || e == EventKind.Blackout || e == EventKind.Neighbour || e == EventKind.Cat;

        /// The secret side alleys (fifty list #11): about one every 40 s from 18 s, in an outside lane where nothing else is.
        void Secret(Section s, int firstRow)
        {
            if (!LiveOn(s.T0)) return;
            if (_nextSecretT < 0) _nextSecretT = 18 + 8 * LiveRng.Value();
            if (s.T1 - 1.2 < _nextSecretT) return;
            var rng = LiveRng;
            for (int tries = 0; tries < 10; tries++)
            {
                double t = Math.Max(s.T0 + 1.0, Math.Min(s.T1 - 1.2, _nextSecretT + rng.Value() * 3));
                int lane = rng.Value() < 0.5f ? 0 : 2;
                if (Level != null && Kin.Dist(t) > QuietFrom - 40) return;
                if (Covered(lane, t - 0.5, t + 0.4) || RowNearLane(lane, t, 0.6, firstRow)) { _nextSecretT += 1.0; continue; }
                Secrets.Add(new PlannedSecret { T = t, M = Kin.Dist(t), Lane = lane });
                _nextSecretT = t + 34 + 14 * rng.Value();
                return;
            }
        }

        bool RowNearLane(int lane, double t, double r, int firstRow)
        {
            for (int i = Math.Max(0, firstRow - 4); i < Rows.Count; i++)
            {
                var x = Rows[i];
                if (Math.Abs(x.T - t) >= r) continue;
                if (x.AllLanes || x.Row.Lanes[lane].HasValue) return true;
            }
            return false;
        }

        /// Coins under the things you slide under (Ahmad: «دائما الحواجز تحتيها خلي في كوين أو في جائزة عشان يضطر يروح من تحت»):
        /// a short line under every rug, sheet, shutter and barrier on the street, a longer one (the prize) every fourth; on a
        /// two-way stall, coins up on its table too, for the kid who jumps.
        void UnderCoins(List<PlannedPickup> into, int first, int idx)
        {
            for (int i = first; i < Rows.Count; i++)
            {
                var r = Rows[i]; if (r.Height > 0) continue;
                for (int l = 0; l < 3; l++)
                {
                    var h = r.Row.Lanes[l];
                    if (h != HazType.Rug && h != HazType.Laundry) continue;
                    if (r.AllLanes && l != 1) continue;   // a full washing line is one wide thing: its coins in the middle
                    if (r.Covered != null && r.Covered[l]) continue;
                    SlideLanes++;
                    if (!LaneClearAround(l, i, 0.38)) continue;
                    bool prize = UnderCoinLanes % 4 == 3; int n = prize ? 5 : 3;
                    for (int c = 0; c < n; c++)
                    {
                        double tc = r.T + (c - (n - 1) / 2.0) * 0.1;
                        into.Add(new PlannedPickup { T = tc, M = Kin.Dist(tc), Lane = l, Section = idx, Y = UnderY });
                        if (tc < (Level != null ? TimeAt(QuietFrom) : double.MaxValue)) UnderCoinsPlanned++;
                    }
                    if (r.Move == LiveKinds.TwoWay && r.MoveLane == l)
                        for (int c = 0; c < 3; c++)
                        {   // up on the stall's table, for the jump
                            double tc = r.T + (c - 1) * 0.1;
                            into.Add(new PlannedPickup { T = tc, M = Kin.Dist(tc), Lane = l, Section = idx, Y = TwoWayCoinY });
                        }
                    UnderCoinLanes++;
                }
            }
        }
        public const float TwoWayCoinY = 1.25f;
        /// The coins under a slide-under sit just off the street: only a kid who slides under them (head down) picks them up;
        /// one who runs into the thing upright knocks them flying.
        public const float UnderY = 0.02f;
        public static bool IsUnder(float height) => Math.Abs(height - UnderY) < 1e-4f;

        /// Nothing else in this lane within r seconds of row i (the coins under it would sit on another thing).
        bool LaneClearAround(int lane, int i, double r)
        {
            var me = Rows[i];
            for (int j = Math.Max(0, i - 6); j < Math.Min(Rows.Count, i + 7); j++)
            {
                if (j == i) continue;
                var x = Rows[j];
                if (Math.Abs(x.T - me.T) >= r) continue;
                if (x.AllLanes || x.Row.Lanes[lane].HasValue) return false;
            }
            return true;
        }

        /// A bus at its stop (fifty list #5): now and then a bus run in an outside lane, up its own ladder, pulls out of its stop.
        string StopBus(int lane, Street.Way way, double t)
            => way == Street.Way.Ramp && lane != 1 && ElemStage(t) >= LiveKinds.From(LiveKinds.Bus) && LiveRng.Value() < 0.4f ? LiveKinds.Bus : null;

        void LiveAdded(PlannedRow pr)
        {
            if (!LiveKinds.Is(pr.Move)) return;
            LiveRows.Add(pr);
            var k = LiveKinds.Base(pr.Move);
            LiveCount[k] = LiveCount.TryGetValue(k, out var c) ? c + 1 : 1;
        }
    }

    public sealed partial class EndlessDirector
    {
        /// Live things passed cleanly, knocks by them, soapy slips, the stall's table jumped onto, secret alleys taken.
        public int LiveCleared, LiveHits, SoapSlips, StallTops, SecretsTaken, SecretsMissed, UnderMissed;
        /// The secret alley: Mom has to go round, so the gap grows; it pays too.
        public const float SecretGap = 10f; public const int SecretScore = 150, SecretCoins = 12;
        /// Feet at least this high at the gap: he jumped through it.
        public const float SecretJump = 0.3f;
        /// After a soapy slip his lane changes take this much longer for HeavyTime seconds.
        public const float HeavyMul = 1.6f, HeavyTime = 1.0f;
        public float Heavy;
        float _heavyBase;
        int _secretCur, _districtShown = -1;
        readonly HashSet<int> _liveTold = new HashSet<int>();

        /// Per tick, after the street's horns: each live thing's own warning once (the creak, the horn, the blinker, the arrow),
        /// the district's banner, the secret alleys, and the soapy step's heavy legs wearing off.
        void LiveStreetTick(double now)
        {
            for (int i = 0; i < Hazards.Count; i++)
            {
                var h = Hazards[i];
                if (h.Resolved || h.Move.Length == 0 || !LiveKinds.Moving(h.Move)) continue;
                if (h.T - now <= LiveMotion.TellAt(h.Move) && _liveTold.Add(h.Id)) Fire("live_tell:" + LiveKinds.Base(h.Move) + ":" + h.Lane);
            }
            if (_liveTold.Count > 256) _liveTold.Clear();   // the ids only grow: anything this old has long been resolved
            if (Level == null)
            {
                int d = LiveDistricts.At(Distance);
                if (d != _districtShown) { bool first = _districtShown < 0; _districtShown = d; if (!first) Fire("district:" + d); }
            }
            var secrets = Plan.Secrets;
            while (_secretCur < secrets.Count && secrets[_secretCur].T <= now)
            {
                var s = secrets[_secretCur++];
                if (s.T < now - 0.5) continue;
                bool inLane = Math.Abs(Runner.X - RunRules.LaneX(s.Lane)) < 0.95f;
                if (inLane && Runner.FeetY >= SecretJump && !Runner.Hanging && !Runner.Floating && Ride == RideKind.None)
                {
                    SecretsTaken++; Score += (int)(SecretScore * Multiplier); GainCoins(SecretCoins);
                    Gap = Math.Min(RunRules.MaxGap, Gap + SecretGap);
                    Fire("secret_taken:" + s.Lane);
                }
                else if (inLane) { SecretsMissed++; Fire("secret_missed:" + s.Lane); }
            }
            if (Heavy > 0 && (Heavy -= Tick) <= 0)
            {
                Heavy = 0;
                if (Math.Abs(Runner.LaneTimeS - _heavyBase * HeavyMul) < 1e-4f) Runner.LaneTimeS = _heavyBase;   // unless a ride changed it meanwhile
                Fire("live_heavy_end");
            }
        }

        /// The secret alley coming up: the seconds before the next one reaches the kid, and its lane (for the HUD and the view).
        public PlannedSecret NextSecret => _secretCur < Plan.Secrets.Count ? Plan.Secrets[_secretCur] : null;

        /// The soapy step: handled here in full (true). A kid on the ground in its lane slips (in his lane), loses a little
        /// ground and his legs are heavy for a second; jumping it, being up high or the dry hero passes.
        bool LiveStreetResolve(Hazard h, bool inLane)
        {
            if (h.Type == HazType.Pickup && EndlessPlanner.IsUnder(h.Height) && inLane && Runner.HeadY > RunRules.RugClear
                && Power != PowerKind.Shawarma && Power != PowerKind.Carpet)
            { UnderMissed++; return true; }   // coins under a rug are for the kid who slides under it
            if (h.Type != HazType.Puddle || LiveKinds.Base(h.Move) != LiveKinds.Wash) return false;
            ResolvedHazards++;
            if (!inLane || Runner.FeetY > .05f || Runner.Hanging || Runner.Floating || Ride != RideKind.None || Grace > 0 || !PuddlesOn)
            {
                h.Cleared = true; if (inLane) LiveCleared++;
                return true;
            }
            if (Mods.PuddleImmune) { h.Cleared = true; DrySteps++; Fire("hero_dry"); return true; }
            BreakChain();
            Slips++; SoapSlips++; Hits++; LiveHits++; Combo = 0; ComboIdle = 0; _cleanBest = CleanMetres; _cleanFrom = Distance; LossCause = "Wash";
            Fire("slip"); Fire("live_slip");
            if (Heavy <= 0) { _heavyBase = Runner.LaneTimeS; Runner.LaneTimeS = _heavyBase * HeavyMul; }
            Heavy = HeavyTime;
            if (Invulnerable) return true;
            Gap -= SlipGapLoss; if (Gap <= 0) { Gap = 0; Caught = true; Fire("caught"); }
            return true;
        }

        /// At a hazard's arrival, after the usual check: the two-way stall also lets a kid through who jumped up onto its
        /// table. Counts the live things passed and the knocks they gave.
        bool LiveStreetClear(Hazard h, bool inLane, bool clear)
        {
            if (h.Move.Length == 0 || !LiveKinds.Moving(h.Move)) return clear;
            if (!clear && inLane && LiveKinds.Base(h.Move) == LiveKinds.TwoWay && Runner.FeetY >= TwoWayTop - RunRules.StepUp)
            {
                clear = true; StallTops++; Fire("live_stall_top");
            }
            if (inLane) { if (clear) LiveCleared++; else LiveHits++; }
            return clear;
        }
        /// The two-way stall's table top (its coins sit just above it).
        public const float TwoWayTop = 0.95f;
    }
}
