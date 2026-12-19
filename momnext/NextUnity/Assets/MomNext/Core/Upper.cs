// The street's upper level (Ahmad, 18 Dec: "we can't just keep running on the ground... balloons that fly, the washing
// line to hang from, up onto things, jump, come down"): parked cars to run across, plank ramps, washing lines, balloons.
// Pure C#, no engine types: the shapes here are the rules, and the picture (ParkedCars.cs) is built to the same numbers.
using System;

namespace MomNext.Core
{
    public static class Upper
    {
        /// One parked car is CarLength metres long with CarGap between bumpers. The top along a car, from its front bumper:
        /// bonnet, windscreen up to the roof, roof, rear window down to the boot.
        public const float CarLength = 4.4f, CarGap = 0.5f, CarPeriod = CarLength + CarGap;
        public const float Bonnet = 0.82f, CarTop = 1.22f, Boot = 0.92f;
        public const float RampLen = 6f;          // the plank leaning on the first car's bonnet
        public const float LineHeight = 2.75f;    // the washing line, hands height when hanging
        public const float HangFeet = LineHeight - RunRules.LineReach;

        /// Height of the car tops at rel metres past the front bumper of a run of cars (rel < 0: on the plank, if any).
        public static float CarProfile(double rel, float rampLen)
        {
            if (rel < 0) return rampLen > 0 && rel >= -rampLen ? (float)(Bonnet * (rel + rampLen) / rampLen) : 0f;
            double u = rel % CarPeriod;
            if (u >= CarLength) return Bonnet;                              // over the gap between two cars: stride across
            if (u < 1.05) return Bonnet;
            if (u < 1.55) return Lerp(Bonnet, CarTop, (u - 1.05) / 0.5);    // up the windscreen
            if (u < 3.25) return CarTop;                                    // the roof
            if (u < 3.6) return Lerp(CarTop, Boot, (u - 3.25) / 0.35);      // down the rear window
            return Boot;
        }

        static float Lerp(float a, float b, double t) => (float)(a + (b - a) * Math.Max(0, Math.Min(1, t)));

        // ---- buses (Ahmad 18 Dec: «وين الباصات»): a parked city bus is too tall to jump onto from the street. The way up is
        // a car roof next to it, its own long ladder-ramp, a spring pad or the jumping shoes; up top it is a long flat run.
        public const float BusLength = 11f, BusGap = 1.2f, BusPeriod = BusLength + BusGap;
        public const float BusTop = 2.15f, BusRampLen = 10f;
        /// Feet must be this high at a bus's front to step onto its roof; lower is a knock, like a car's bumper.
        public const float BusFrontClear = BusTop - RunRules.StepUp - 0.08f;

        /// Height of a run of buses rel metres past the first bus's front (rel < 0: on its ramp, if any). Between two buses
        /// the gap is open down to the street: jump it.
        public static float BusProfile(double rel, float rampLen)
        {
            if (rel < 0) return rampLen > 0 && rel >= -rampLen ? (float)(BusTop * (rel + rampLen) / rampLen) : 0f;
            double u = rel % BusPeriod;
            return u < BusLength ? BusTop : 0f;
        }

        public static float Top(bool bus, double rel, float rampLen) => bus ? BusProfile(rel, rampLen) : CarProfile(rel, rampLen);
        public static float FrontClear(bool bus) => bus ? BusFrontClear : RunRules.CarFrontClear;
        public static int Buses(float length) => Math.Max(1, (int)Math.Round((length + BusGap) / BusPeriod));
        public static float BusRun(int buses) => buses * BusPeriod - BusGap;

        // ---- spring pads: an old mattress on springs; running over it throws the kid up high
        public const float SpringHeight = 3.1f, SpringTime = 1.05f;

        /// How many cars cover a run of this many metres (at least one).
        public static int Cars(float length) => Math.Max(1, (int)Math.Round((length + CarGap) / CarPeriod));
        /// The exact length of n cars bumper to bumper.
        public static float Length(int cars) => cars * CarPeriod - CarGap;
    }

    /// The street's numbers from runner study v3 section 8 (research/runner-study-v3-2026-12-19.md, parts a-d), as tables by
    /// stage tier: tier 0 is stages 1-5, tier 5 is stages 26-30. Endless walks the same rows with distance: one stage per 80 m,
    /// so one tier per 400 m and the 26-30 row from about 2.4 km (Ahmad 19 Dec: «ما في باصات، الدراج والسلالم قلال، الحواجز
    /// غبية، واللعبة سهلة كتير»). Pure numbers; EndlessPlanner (Sections.cs, Sections.Play.cs) builds the street to them.
    public static class Street
    {
        public const int Tiers = 6;
        public static int Tier(double stage) => Math.Max(0, Math.Min(Tiers - 1, (int)Math.Floor((stage - 1) / 5)));
        /// The stage an endless run plays like at m metres: 1 at the start, one more every 80 m, capped at 30.
        public const double EndlessStageMetres = 80;
        public static double EndlessStage(double m) => Math.Max(1, Math.Min(30, 1 + Math.Max(0, m) / EndlessStageMetres));
        /// The tier an endless run is in at m metres (one every 400 m, the last from 2 km).
        public static int EndlessTier(double m) => Tier(EndlessStage(m));
        static float At(float[] row, double stage) => row[Tier(stage)];

        // ---------------------------------------------------------------- (a) the upper layer: buses and parked cars

        /// Share of the street's metres where at least one lane holds a climbable parked car or bus.
        public static readonly float[] Coverage = { .35f, .42f, .48f, .52f, .56f, .60f };
        /// Bus runs (2-4 buses nose to tail) per 100 m: 0.35 at stage 1, +0.03 a stage, never above 1.2.
        public const double BusBase = .35, BusStep = .03, BusCap = 1.2;
        public static double BusRunsPer100(double stage) => Math.Min(BusCap, BusBase + BusStep * (stage - 1));
        /// Stage 1 shows the buses off: at least this many bus runs before its finish.
        public const int StageOneBusRuns = 3;
        /// The longest stretch, in seconds, with no climbable vehicle in any lane.
        public static readonly float[] MaxNoVehicle = { 14, 12, 11, 10, 9, 8 };
        public static float MaxGap(double stage) => At(MaxNoVehicle, stage);
        /// Share of vehicle runs with a second run of parked cars side by side in another lane.
        public static readonly float[] TwoLanes = { .10f, .20f, .25f, .30f, .35f, .40f };
        /// Oncoming minibuses per 100 m (from stage 7): they drive at the kid in their lane and are never climbable.
        public static readonly float[] MinibusPer100 = { 0, .10f, .15f, .20f, .25f, .30f };
        public const int MinibusFrom = 7;
        public const float MinibusSpeed = 6f;        // m/s toward the kid, on top of the street's speed
        public const float MinibusTell = 1.5f;       // headlights and horn this long before it drives into view
        public const float ViewMetres = 70f;         // the readable street ahead
        /// Seconds before its arrival that a minibus honks: the time it takes to close the 70 m view at the closing speed,
        /// plus the tell.
        public static double MinibusHorn(double speed) => ViewMetres / Math.Max(1, speed + MinibusSpeed) + MinibusTell;
        /// A satellite dish, a water tank or a roof sign on about one bus run in four, from stage 16.
        public const int RoofHazardFrom = 16; public const float RoofHazardShare = .25f;
        /// Coins per metre up on the bus roofs, against the street's own coin trails.
        public const float RoofCoinMul = 2f;
        /// The first plank ramp straight after the warm-up and the first bus run by about 15 s (about 90 m / 200 m at stage 1).
        public const double FirstRampBy = 7.6, FirstBusBy = 15;
        /// Gaps between bus runs scale with the speed (Canabalt): seconds of flight over the gap. The study proposes 0.35 s;
        /// our jump from a roof stays within the step-up height of the next roof for 0.46 s, so 0.35 s would leave a 0.11 s
        /// window to jump in. 0.22 s keeps a window of about a quarter of a second at every speed.
        public const float RoofGapSeconds = .22f;
        public static float RoofGap(double speed) => (float)(RoofGapSeconds * speed);
        /// The time a jump from a bus roof stays high enough to land on the next one (feet within RunRules.StepUp of the top).
        public static double RoofHopReach
        {
            get
            {
                float top = Upper.BusTop, need = top - RunRules.StepUp;
                for (int i = 1; i <= 2000; i++)
                {
                    double t = i * RunRules.JumpTime / 2000.0, u = t / RunRules.JumpTime;
                    double y = top * (1 - u) + 4 * RunRules.JumpHeight * u * (1 - u);
                    if (u > .5 && y < need) return t;
                }
                return RunRules.JumpTime;
            }
        }

        // ---------------------------------------------------------------- (b) ways up

        public enum Way { Ramp, CarStep, Spring, Stairs }
        /// The way up onto a bus run by tier: plank ramp, a step up from a parked car's roof, a spring mattress, a stairs street.
        static readonly float[][] AccessMix =
        {
            new[] { .80f, .20f, 0f, 0f }, new[] { .60f, .25f, .15f, 0f }, new[] { .50f, .25f, .15f, .10f },
            new[] { .45f, .30f, .15f, .10f }, new[] { .40f, .30f, .20f, .10f }, new[] { .40f, .30f, .20f, .10f },
        };
        public static float[] Access(double stage) => AccessMix[Tier(stage)];
        public static Way PickWay(double stage, float roll)
        {
            var a = Access(stage); float c = 0;
            for (int i = 0; i < 4; i++) { c += a[i]; if (roll < c) return (Way)i; }
            return Way.Ramp;
        }
        public static readonly float[] RampsPer100 = { .40f, .40f, .42f, .44f, .46f, .50f };
        /// Spring mattresses per 100 m (from stage 4), free-standing coin arcs included.
        public static readonly float[] SpringsPer100 = { .10f, .18f, .22f, .26f, .30f, .35f };
        public const int SpringFrom = 4, StairsFrom = 3, LinesFrom = 4, BalloonsFrom = 8;
        public static double Springs100(double stage) => stage < SpringFrom ? 0 : At(SpringsPer100, stage);
        /// Stairs streets in one stage: one from stage 3, two from stage 11, two or three from 21, three from 26.
        public static int StairsStreets(int stage) => stage < StairsFrom ? 0 : stage <= 10 ? 1 : stage <= 20 ? 2 : stage <= 25 ? 2 + stage % 2 : 3;
        /// Washing lines to hang from in one stage: one from stage 4, two from 6, three from 16.
        public static int Lines(int stage) => stage < LinesFrom ? 0 : stage <= 5 ? 1 : stage <= 15 ? 2 : 3;
        /// Balloon lifts in one stage: one from stage 8, one or two from 21, two from 26.
        public static int Balloons(int stage) => stage < BalloonsFrom ? 0 : stage <= 20 ? 1 : stage <= 25 ? 1 + stage % 2 : 2;
        /// Endless: a stairs street about every 500 m, a balloon about every 700 m.
        public const double EndlessStairsEvery = 500, EndlessBalloonEvery = 700;
        /// The way up is in view at least this long before the kid gets to it; no bonus prop (balloon, spring, ride) sits
        /// within BonusClear seconds in front of a hazard in its lane.
        public const double WayUpInView = 2.0, BonusClear = 1.0;

        // ---------------------------------------------------------------- (c) obstacles

        /// Rows that need an answer (no more than one free lane on the street), per 10 s: from the tier's first stage to its last.
        public static readonly float[] InputsLo = { 5f, 6.5f, 8f, 9f, 10.5f, 12f }, InputsHi = { 6f, 7.5f, 9f, 10f, 11.5f, 13f };
        public static double Inputs(double stage)
        {
            int k = Tier(stage); double u = Math.Max(0, Math.Min(1, (stage - 1 - 5 * k) / 4.0));
            return InputsLo[k] + (InputsHi[k] - InputsLo[k]) * u;
        }
        /// The least time between two rows that need an answer.
        public static readonly float[] MinInputGap = { 1.20f, 1.00f, .85f, .75f, .70f, .68f };
        /// Shares of the obstacle rows: low (jump), high (slide), full block (change lane); vehicles come from the upper layer.
        public static readonly float[] Low = { .30f, .25f, .22f, .20f, .18f, .16f }, High = { .25f, .20f, .18f, .17f, .16f, .15f }, Block = { .15f, .12f, .10f, .08f, .08f, .07f };
        public static readonly float[] Combo = { .05f, .15f, .25f, .32f, .38f, .45f };
        public static readonly float[] Moving = { 0f, .10f, .15f, .18f, .20f, .22f };
        /// Mom's throws per 10 s and how long each is marked before it lands; never under LeadFloor at any speed.
        public static readonly float[] ThrowsPer10 = { .6f, .8f, 1.0f, 1.2f, 1.4f, 1.6f };   // planned; round v4 adds LivePer10 at the kid (more planned ones crowd out the street's cats and minibuses)
        /// Round v4 (Ahmad: «خلي رمي الحفايات كثيف اكثر بكثير على الولد»): her live slippers straight at the kid's lane per 10 s
        /// with Mom on his heels, by tier; LiveFloor of it when she is far back (EndlessDirector.Chase.cs LiveInterval).
        public static readonly float[] LivePer10 = { 4.0f, 4.6f, 5.2f, 5.8f, 6.4f, 7.0f };
        public const float LiveFloor = .45f;
        public static readonly float[] ThrowLead = { 1.4f, 1.2f, 1.0f, .9f, .8f, .7f };
        public const float LeadFloor = .6f;
        public static float Lead(double stage, float less = 0) => Math.Max(LeadFloor, At(ThrowLead, stage) - less);
        /// Challenge chunks between two rest blocks: two up to tier 1, three from tier 2; rests get shorter, never under 3.5 s.
        public static int ChunksPerRest(double stage) => Tier(stage) < 2 ? 2 : 3;
        public static readonly float[] RestSeconds = { 5f, 4.7f, 4.4f, 4.1f, 3.8f, 3.5f };

        /// One new thing per stage, first shown alone, mixed into combinations two stages later (the Mario rule).
        public enum Element
        {
            Basics = 1, BusFromCars, StairsStreet, SpringAndLine, CrossingCat, Showdown1, Minibus, BalloonAndRoofHop, RollingCylinder,
            TaxiDoor, Funnel, Showdown2, RoofHazards, WindGust, Puddles, Boomerang, SlowCart, Showdown3,
        }
        /// The stage that brings it in (the element's number is its stage).
        public static int Intro(Element e) => (int)e;
        /// From this stage it is part of the mix with other things.
        public static int Mixed(Element e) => (int)e + 2;
        public static bool Has(double stage, Element e) => stage >= Intro(e);
        public static bool Combines(double stage, Element e) => stage >= Mixed(e);
        /// The element a stage introduces (stages 1-18), or 0.
        public static Element NewAt(int stage) => stage >= 1 && stage <= 18 ? (Element)stage : 0;

        /// The named chunk patterns (5-15 s each), each passed row by row through the fairness check.
        public enum Pattern { Zigzag, Gate, Funnel, RoofHop, CrossTraffic, Bait, Squeeze, StairRhythm }
        public static bool PatternOpen(Pattern p, double stage)
        {
            switch (p)
            {
                case Pattern.Funnel: return Has(stage, Element.Funnel) || stage >= 11;
                case Pattern.RoofHop: return Has(stage, Element.BalloonAndRoofHop);
                case Pattern.CrossTraffic: return Has(stage, Element.CrossingCat) && stage >= 7;
                case Pattern.Squeeze: return Tier(stage) >= 2;
                case Pattern.StairRhythm: return Has(stage, Element.StairsStreet) && stage >= 5;
                case Pattern.Gate: return stage >= 3;
                default: return true;
            }
        }
    }
}