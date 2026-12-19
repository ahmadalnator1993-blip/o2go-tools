// Classic endless play (Design/04-Roadmap.md step 1, Design/02-Play.md): continues after the 90-second Hara demo with its own clock
// and no permanent protection, or starts from the menu. One director owns every source of damage, timer and event, stepped at
// the same fixed 120 Hz tick as HaraDirector so 30/60/120 Hz frames give the same run.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace MomNext.Core
{
    public sealed partial class EndlessDirector
    {
        public const float Tick = 1f / 120f;
        public const double ViewAhead = 95;      // metres: the street is in view (and readable) this far ahead
        public const double PlanAhead = 20;      // seconds planned ahead of the clock
        public const int ShortcutBonus = 30;

        public readonly EndlessPlanner Plan;
        public readonly RunnerSim Runner = new RunnerSim();
        public readonly InputBuffer Buffer = new InputBuffer();
        public readonly List<Hazard> Hazards = new List<Hazard>();
        public readonly List<string> Events = new List<string>();      // drained by presentation (voice, UI, camera)
        public readonly List<string> Log = new List<string>();         // seed + inputs + results, for repro
        public readonly bool AfterStory;

        public int Ticks;
        /// The street's clock. It runs at StumblePace while the kid stumbles, so a knock really costs him ground: the world
        /// (and the plan laid on it) slows under him while Mom keeps running. Real time stays Ticks / 120.
        public double Clock => _plan;
        double _plan;
        public const double StumblePace = 0.35;
        public float Real => (float)(Ticks / 120.0);
        public double Distance;                  // metres run in this endless segment
        public float Speed => (float)Plan.Kin.Speed(Clock);
        public float Difficulty => Plan.Difficulty(Clock);
        /// How fast the street goes by right now (slower while stumbling): for the picture, the camera and the run cycle.
        public float GroundSpeed => Speed * (Stun > 0 ? (float)StumblePace : 1f);
        public float Gap = RunRules.StartGap, Anger;
        public int AngerBand => Math.Min(4, (int)(Anger / 20f));
        public int Score, Coins, Combo, BestCombo, Hits;
        public int StartScore, StartCoins;       // carried in from the story
        public float ComboIdle;
        public bool Caught, Girl;
        public bool Invulnerable;                // tests only: hits are counted but never close the gap
        public string LossCause = "";
        /// The power running now and its seconds left (Powers.cs). Off for the test bots' fairness measures unless asked for.
        /// Optional mischief on the outside lanes (a football, a water bucket, a doorbell): points, but Mom gets angrier.
        public bool MischiefOn = true; public int Mischief;
        public const int MischiefScore = 25; public const float MischiefAnger = 12;
        /// Share of a knock's gap loss (1 in play; tests that study long lazy runs soften it).
        public float HitLossMul = 1f;
        public PowerKind Power; public float PowerLeft; public bool PowersOn = true; public int PowersTaken, PowerSaves;
        /// How long a picked-up power lasts: the shop's magnet makes the shawarma pull last longer, as its card says.
        public static float PowerTime(PowerKind p, int magnet) => Powers.Duration(p) * (p == PowerKind.Shawarma ? 1f + .15f * Math.Max(0, magnet) : 1f);
        public float PowerFraction => Power == PowerKind.None ? 0 : Math.Min(1f, PowerLeft / Powers.Duration(Power));

        // ---------- V3: heroes, rides, puddles, excuses, near misses, stumbles ----------
        /// What the chosen hero changes (HeroMods.Neutral for the classic kid and for every equal-rules run).
        public HeroMods Mods = HeroMods.Neutral; public string HeroId = "";
        public RideKind Ride; public float RideLeft, RideTotal; public bool RidesOn = true; public int RidesTaken, RideCrashes;
        public float RideFraction => Ride == RideKind.None || RideTotal <= 0 ? 0 : RideLeft / RideTotal;
        public bool PuddlesOn = true; public int Slips, DrySteps;
        public const int BaseExcuses = 1; public const float ExcuseTime = 2.6f, ExcuseGap = 15, ExcuseAnger = 6;
        public int Excuses = BaseExcuses, ExcusesUsed; public float ExcuseLeft;
        public int Shields, ShieldBlocks;
        public const int NearMissBase = 25, NearMissCoins = 5; public const float NearMissWindow = .3f;
        public int NearMisses;
        /// Mom's flying-slipper storm (EventKind.Storm): coins and score for getting through it without a hit.
        public const int StormBonus = 200, StormCoins = 40; public int StormsSurvived; int _stormHits;
        /// Stages: every StageMetres the street becomes another quarter (Districts paints it); reaching one pays a little,
        /// more the deeper the run goes, and the banner names it.
        public const float StageMetres = (float)LiveDistricts.Metres; public int Stage;   // round v4: a named district every 500 m
        public static int StageCoins(int stage) => Math.Min(60, 10 * stage);
        public static int StageScore(int stage) => 250 * stage;
        /// After a hit the kid stumbles and Mom gains during it; the classic total stays RunRules.HitGapLoss.
        public const float StunBase = .5f, StunDrain = 10f, SlipGapLoss = 6f, RideCrashLoss = 6f;
        public float Stun;
        double _coinFrac; bool _excusePending; int _dj;
        readonly Rng _extras;
        public Section Current;
        public PlannedEvent ActiveEvent;
        public bool Rain, Blackout;
        public bool Finished => Caught || Won;
        /// Campaign stages (Campaign.cs): the run ends at the finish line. Null for endless play.
        public StagePlan Level => Plan.Level;
        public bool Won;
        public float FinishLeft => Level == null ? 0 : (float)Math.Max(0, Level.Metres - Distance);
        public float FinishFraction => Level == null ? 0 : (float)Math.Min(1, Distance / Math.Max(1, Level.Metres));
        public float Multiplier => 1f + Math.Min(4, Combo / 5);
        /// The mission level's lasting score bonus (MissionBook.Level, set by the game before the first tick). Score only:
        /// the street, the gap and every move stay the same, so ghosts and replays still verify.
        public float LevelBonus;
        /// Score added for this run's mission level when it ends (shown on the result screen).
        public int LevelScore => (int)Math.Round((Score - StartScore) * LevelBonus);
        bool _levelPaid;
        /// Adds the mission level's bonus to the score once, when the run is over; returns what it added.
        public int PayLevelBonus() { if (_levelPaid || LevelBonus <= 0) return 0; _levelPaid = true; int s = LevelScore; Score += s; return s; }

        // ---------- the coin meter (deep study: a meter filled by coins that buys a breather) ----------
        /// Every coin fills it; when full the kid can call out to Um Mohammad from the balcony, who stops Mom for a chat.
        public const int MeterFull = 40; public const float ChatTime = NeighbourTime + 2f;
        public int Meter, Chats;
        public bool CanChat => Meter >= MeterFull && MomStop <= 0 && !Finished;
        bool _chatPending;

        // ---------- the upper level and dodges, counted for the missions ----------
        public int RoofRuns, SlipperDodges, BusRuns, SpringJumps;
        /// Runner study v3: the oncoming minibuses honked for, and the roof things jumped.
        public int MinibusHorns, RoofThingsJumped;
        int _mbCur;

        /// Each oncoming minibus honks and flashes its lights Street.MinibusTell seconds before it drives into the 70 m view
        /// ("minibus_horn:<lane>"), from the plan, so the warning is the same at every frame rate.
        void StreetTick(double now)
        {
            var list = Plan.MinibusRows;
            while (_mbCur < list.Count && list[_mbCur].T - Street.MinibusHorn(Speed) <= now)
            {
                var r = list[_mbCur++];
                if (r.T < now - 0.5) continue;
                int lane = 0; for (int l = 0; l < 3; l++) if (r.Row.Lanes[l] == HazType.Minibus) lane = l;
                MinibusHorns++; Fire("minibus_horn:" + lane);
            }
        }

        /// Something to hit in this lane in the planned rows within `within` seconds after t (no bonus prop right before one).
        bool HurtAhead(int lane, double t, double within)
        {
            for (int i = Math.Max(0, _rowCur - 40); i < Plan.Rows.Count; i++)
            {
                var r = Plan.Rows[i];
                if (r.T > t + within) break;
                if (r.T < t) continue;
                var h = r.Row.Lanes[lane];
                if (r.AllLanes || (h.HasValue && !Moves.Harmless(h.Value))) return true;
            }
            return false;
        }

        // ---------- Mom's temper (deep study #1: anger must cost something) ----------
        /// Each band of anger slows the kid's regain a little; boiling over sends Mom on a short sprint.
        public const float AngerSlow = 0.4f * WebRate, RageTime = 3f, RageRate = 16f * WebRate;
        public float MomRage;
        public int DistanceMetres => (int)Math.Floor(Distance);
        /// Longest stretch of this run without a hit, in metres (the "clean run" mission).
        public int CleanMetres => Math.Max(_cleanBest, (int)Math.Floor(Distance - _cleanFrom));
        int _cleanBest; double _cleanFrom;

        // what actually happened, for tests and failure replays
        public readonly List<double> MandatoryAt = new List<double>();      // clock when a mandatory row reached the runner
        public readonly List<double[]> EventWindows = new List<double[]>(); // clock [start, end] of each event as it ran
        public int ShortcutBonuses, SectionsEntered, ResolvedHazards;

        double _accum, _evStart;
        int _rowCur, _pickCur, _evCur, _secCur, _nextId = 1, _distPoints, _shortcutCleared;
        Section _shortcutSection;
        readonly HashSet<int> _warned = new HashSet<int>();
        readonly Queue<double> _mandatory = new Queue<double>();
        Powers.Dealer _dealer;

        /// Endless from the menu. hold keeps the start speed and density (used to measure the start difficulty).
        public EndlessDirector(uint seed, bool hold = false) : this(new EndlessPlanner(seed, 0, 1, hold), false) { }

        /// One campaign stage from the map: a fixed street (same seed every play), the finish line at Level.Metres.
        public EndlessDirector(StagePlan level) : this(new EndlessPlanner(level), false) { Log.Add("stage " + level.Def.Id + (level.Hard ? " hard" : "")); }

        EndlessDirector(EndlessPlanner plan, bool afterStory)
        {
            Plan = plan; AfterStory = afterStory; _dealer = new Powers.Dealer(plan.Seed); _extras = new Rng(plan.Seed ^ 0xA11CEu);
            Log.Add("endless seed " + plan.Seed + " carry " + plan.Kin.V0.ToString("0.###", CultureInfo.InvariantCulture) + (plan.Hold ? " hold" : ""));
            Plan.PlanUntil(PlanAhead);
            Fire("endless_start:" + (afterStory ? "story" : "menu"));
        }

        /// Endless after the Hara finale: same street, speed curve, gap, anger, score and coins; a new clock and plan.
        public static EndlessDirector ContinueFrom(HaraDirector h)
        {
            uint seed = h.Gen.Seed * 747796405u + 2891336453u;
            var plan = new EndlessPlanner(seed, h.SpeedCurveTime, h.Runner.Lane, false, true);
            var e = new EndlessDirector(plan, true)
            {
                Gap = h.Gap, Anger = h.Anger, Score = h.Score, Coins = h.Coins, Girl = h.Girl,
                Combo = h.Combo, BestCombo = h.BestCombo, StartScore = h.Score, StartCoins = h.Coins,
            };
            e.Runner.Lane = h.Runner.Lane; e.Runner.X = RunRules.LaneX(h.Runner.Lane);
            e.Log.Add("from story seed " + h.Gen.Seed + " score " + h.Score + " gap " + h.Gap.ToString("0.0", CultureInfo.InvariantCulture));
            return e;
        }

        /// Uses the hero for this run (call before the first tick). Null or an equal-rules run keeps the classic kid.
        public void ApplyHero(HeroDef h) => ApplyHero(h, 1);   // level 1 with the v4 bars (EndlessDirector.Heroes.cs)

        public bool CanExcuse => Excuses > 0 && ExcuseLeft <= 0 && !Finished;

        public void Input(Act a)
        {
            if (a == Act.None || Finished || InputLocked) return;   // hiding: the kid keeps still until Mom has passed
            if (a == Act.Chat)
            {   // like the excuse: on the next tick, recorded so ghosts repeat it
                _chatPending = true; Recording?.Add(Ticks, a);
                Log.Add(string.Format(CultureInfo.InvariantCulture, "in {0:0.000} {1}", Real, a));
                return;
            }
            if (a == Act.Kaak) { BribeInput(); return; }   // round v5: a ka'ek tossed to Mom (EndlessDirector.Bribe.cs)
            if (a == Act.Hero)
            {   // the hero's button power (EndlessDirector.Heroes.cs): on the next tick, recorded so ghosts repeat it
                HeroInput(); Recording?.Add(Ticks, a);
                Log.Add(string.Format(CultureInfo.InvariantCulture, "in {0:0.000} {1}", Real, a));
                return;
            }
            if (a == Act.Excuse)
            {   // handled on the next tick, recorded like any input so replays and ghosts repeat it
                _excusePending = true; Recording?.Add(Ticks, a);
                Log.Add(string.Format(CultureInfo.InvariantCulture, "in {0:0.000} {1}", Real, a));
                return;
            }
            Buffer.Push(a, Real);
            Recording?.Add(Ticks, a);
            Log.Add(string.Format(CultureInfo.InvariantCulture, "in {0:0.000} {1}", Real, a));
        }

        /// Advance by real frame time; runs as many fixed ticks as fit.
        public void Update(float dt)
        {
            _accum += Math.Min(dt, 0.25) * Mods.SpeedAt(Clock);   // a faster hero lives the same street a little faster; Fahd starts faster
            while (_accum >= 1.0 / 120.0 - 1e-9 && !Finished) { _accum -= 1.0 / 120.0; Tick1(); }
        }

        /// One fixed tick, for ghost replays that must step in lockstep with the live run.
        public void Step() { if (!Finished) Tick1(); }

        /// Inputs with the tick they arrived on, so a good run can be kept as a ghost (Daily.cs).
        public GhostRecord Recording;

        void Tick1()
        {
            Ticks++;
            _plan += (Stun > 0 ? StumblePace : 1.0) / 120.0;
            double now = Clock;
            var a = InputLocked ? Act.None : Buffer.Take(Real, Runner.CanDo);
            if (a != Act.None) Runner.Do(a);
            Runner.Slip = FeelSlip();   // rain on the shoes (EndlessDirector.Feel.cs)
            Runner.Step(Tick);
            if (Runner.DoubleJumps != _dj) { _dj = Runner.DoubleJumps; Fire("double_jump"); }
            if (Grace > 0) Grace = Math.Max(0, Grace - Tick);   // after a revive (EndlessRevive.cs)
            if (_excusePending)
            {
                _excusePending = false;
                if (CanExcuse)
                {
                    Excuses--; ExcusesUsed++; ExcuseLeft = ExcuseTime; Stun = 0;
                    Gap = Math.Min(RunRules.MaxGap, Gap + ExcuseGap); Anger = Math.Max(0, Anger - ExcuseAnger);
                    Fire("excuse");
                }
            }
            if (ExcuseLeft > 0) { ExcuseLeft -= Tick; if (ExcuseLeft <= 0) { ExcuseLeft = 0; Fire("excuse_end"); } }
            if (_chatPending)
            {
                _chatPending = false;
                if (CanChat) { Meter = 0; Chats++; MomStop = Math.Max(MomStop, ChatTime); Fire("meter_chat"); }
            }
            if (MomRage > 0 && (MomRage -= Tick) <= 0) { MomRage = 0; Fire("rage_end"); }
            if (Stun > 0)
            {
                Stun -= Tick;
                if (ExcuseLeft <= 0) Gap -= StunDrain * Tick;
                if (Gap <= 0 && !Invulnerable) { Gap = 0; Caught = true; Fire("caught"); return; }
            }
            if (Ride != RideKind.None)
            {
                RideLeft -= Tick; Gap = Math.Min(RunRules.MaxGap, Gap + Rides.GapPerSecond * Upg.RideGapMul * Tick);
                if (RideLeft <= 0) EndRide(false);
            }
            Distance = Plan.Kin.Dist(now);
            Supports();
            MovesTick(now);   // the kid's new verbs and their props (EndlessDirector.Moves.cs)
            Plan.PlanUntil(now + PlanAhead);
            if (Level != null && Distance >= Level.Metres && !Caught) { Won = true; Fire("finish"); return; }
            int st = Level != null ? 0 : (int)Math.Floor(Distance / StageMetres);
            while (Stage < st) { Stage++; GainCoins(StageCoins(Stage)); Score += StageScore(Stage); Fire("stage:" + Stage); }

            while (_secCur < Plan.Sections.Count && Plan.Sections[_secCur].T0 <= now) EnterSection(Plan.Sections[_secCur++]);
            if (ActiveEvent != null && now >= ActiveEvent.T1) EndEvent(now);
            while (_evCur < Plan.Events.Count && Plan.Events[_evCur].T0 <= now) StartEvent(Plan.Events[_evCur++], now);
            CastTick(now);
            if (Finished) return;
            ChaseTick(now);   // round v4: the skateboard's lead, the close chase, Mom ahead, Dad's pickup, the weekly boss (EndlessDirector.Chase.cs)
            if (Finished) return;
            PlayTick(now);   // the play study: live throws, her shout, Teta's house, the aunties, the cat (EndlessDirector.Play.cs)
            if (Finished) return;
            StreetTick(now);   // runner study v3: the minibuses' horns
            LiveStreetTick(now);     // round v4: the live street's warnings, the districts, the secret alleys (EndlessDirector.Live.cs)
            HeroesTick(now);   // round v4: the hero's button power and the pet's warnings (EndlessDirector.Heroes.cs)

            while (_rowCur < Plan.Rows.Count && Plan.Rows[_rowCur].M - Distance <= ViewAhead) Spawn(Plan.Rows[_rowCur++]);
            while (_pickCur < Plan.Pickups.Count && Plan.Pickups[_pickCur].M - Distance <= ViewAhead)
            {
                var p = Plan.Pickups[_pickCur++];
                if (p.Special != null) { SpawnSpecial(p); continue; }   // the golden letter, a spotter auntie: nothing is dealt for them
                if (p.Food != null)
                {   // the sister's bribes and Abu Samir's chips: food, not coins, and nothing is dealt for them
                    Hazards.Add(new Hazard { Id = _nextId++, Type = HazType.Food, Lane = p.Lane, T = p.T, At = p.M, Dist = (float)(p.M - Distance), Lit = Blackout, Tag = p.Food });
                    continue;
                }
                Hazards.Add(new Hazard { Id = _nextId++, Type = HazType.Pickup, Lane = p.Lane, T = p.T, At = p.M, Dist = (float)(p.M - Distance), Lit = Blackout, Height = p.Y });
                ShardMaybe(Hazards[Hazards.Count - 1]);   // now and then a shard of Mom's basil pot instead (EndlessDirector.Shards.cs)
                StreetFood(p);
                var pw = _dealer.Next();   // dealt for every coin so the sequence never depends on PowersOn
                var mk = _dealer.Mischief();
                uint ex = _extras.Next();  // rides and puddles: dealt for every coin too
                var rk = Rides.Deal(ex);
                if (rk != RideKind.None && pw == PowerKind.None && RidesOn && PowersOn && !HurtAhead(p.Lane, p.T, Street.BonusClear))
                    Hazards.Add(new Hazard { Id = _nextId++, Type = HazType.Ride, Lane = p.Lane, T = p.T + .02, At = p.M + .5, Dist = (float)(p.M + .5 - Distance), Lit = Blackout, Tag = rk.ToString() });
                if (Rain && PuddlesOn && (ex >> 9) % 3 == 0)
                {
                    int pl = p.Lane == 1 ? (((ex >> 13) & 1) == 0 ? 0 : 2) : 1;
                    double pm = p.M + 6;
                    if (!RowNear(pm, 7))
                    {
                        double pt = p.T + 6 / Math.Max(1, Plan.Kin.Speed(p.T));
                        Hazards.Add(new Hazard { Id = _nextId++, Type = HazType.Puddle, Lane = pl, T = pt, At = pm, Dist = (float)(pm - Distance), Lit = Blackout, Tag = "puddle" });
                    }
                }
                if (mk != null && MischiefOn && p.Lane != 1)
                    Hazards.Add(new Hazard { Id = _nextId++, Type = HazType.Bell, Lane = p.Lane == 0 ? 2 : 0, T = p.T, At = p.M, Dist = (float)(p.M - Distance), Lit = Blackout, Tag = mk });
                if (pw != PowerKind.None && PowersOn)
                    Hazards.Add(new Hazard { Id = _nextId++, Type = HazType.Power, Lane = p.Lane, T = p.T + .01, At = p.M + .25, Dist = (float)(p.M + .25 - Distance), Lit = Blackout, Tag = pw.ToString() });
            }
            BribeTick(now);   // round v5: the ka'ek for Mom, and ka'ek in place of some new coins (EndlessDirector.Bribe.cs)
            Runner.JumpBoost = Power == PowerKind.Spring ? 1.75f : 1f;   // jumping shoes: way up, onto a bus roof
            if (Power != PowerKind.None)
            {
                PowerLeft -= Tick;
                if (Power == PowerKind.Phone) Gap = Math.Min(RunRules.MaxGap, Gap + 4f * Tick);
                if (PowerLeft <= 0) { Fire("power_end:" + Power); Power = PowerKind.None; PowerLeft = 0; }
            }
            PowersRushTick(now);   // rush5: the spring sandals' jump and the Eid balloons' flight (EndlessDirector.Powers2.cs)

            for (int i = Hazards.Count - 1; i >= 0; i--)
            {
                var h = Hazards[i];
                h.Dist = (float)(h.At - Distance);
                if (h.Type == HazType.Throw && !h.Resolved && h.T - now <= h.Warn + Mods.WarnLead && !_warned.Contains(h.Id))
                {   // her first slipper is a warning shot: if he has come into its lane since she aimed, it goes wide again
                    if (IsFirstShot(h) && h.Lane == Runner.Lane) FirstThrow(h);
                    if (!h.Resolved && _warned.Add(h.Id)) Fire("throw_warning:" + h.Tag);
                }
                if (h.Move.Length > 0 && !h.Resolved && h.T - now <= EndlessPlanner.MoveTell + .3 && _warned.Add(h.Id)) Fire("move_warning:" + h.Move);
                if (!h.Resolved && now >= h.T - 1e-9) Resolve(h);
                if (h.Dist + h.Length < -12) { Hazards.RemoveAt(i); _warned.Remove(h.Id); }
            }
            while (_mandatory.Count > 0 && _mandatory.Peek() <= now + 1e-9) { _mandatory.Dequeue(); MandatoryAt.Add(now); }

            ComboIdle += Tick;
            if (ComboIdle >= RunRules.ComboIdle && Combo > 0) { Combo = 0; Fire("combo_reset"); }
            CastGap();   // regain (slower with more chasers) and the cast's pulls on the gap
            if (Finished) return;
            int dp = (int)(Distance / 10);
            if (dp > _distPoints) { Score += dp - _distPoints; _distPoints = dp; }
        }

        // ---------- sections and events ----------
        void EnterSection(Section s)
        {
            PayShortcut();
            Current = s; SectionsEntered++;
            Fire("section:" + s.Kind.ToString().ToLowerInvariant() + ":" + (s.Intensity == Intensity.Intense ? "intense" : "breathing"));
            if (s.Kind == SectionKind.Restaurant) { _shortcutSection = s; _shortcutCleared = 0; }
        }

        void PayShortcut()
        {
            if (_shortcutSection == null) return;
            if (_shortcutSection.ShortcutRows > 0 && _shortcutCleared >= _shortcutSection.ShortcutRows)
            {
                Score += ShortcutBonus; ShortcutBonuses++; Fire("shortcut_bonus");
            }
            _shortcutSection = null;
        }

        void StartEvent(PlannedEvent e, double now)
        {
            ActiveEvent = e; _evStart = now;
            switch (e.Kind)
            {
                case EventKind.Rain: Rain = true; break;
                case EventKind.Blackout: Blackout = true; foreach (var h in Hazards) h.Lit = true; break;
            }
            if (e.Kind == EventKind.Storm) { _stormHits = Hits; Fire("storm_start"); }
            Fire("event:" + e.Id);
            CastStart(e);
        }

        void EndEvent(double now)
        {
            var e = ActiveEvent; ActiveEvent = null;
            if (e.Kind == EventKind.Rain) Rain = HeroWorld == "rain";   // the rain lover's street stays wet
            if (e.Kind == EventKind.Blackout) { Blackout = false; foreach (var h in Hazards) h.Lit = false; }
            EventWindows.Add(new[] { _evStart, now });
            if (e.Kind == EventKind.Storm && !Caught)
            {
                if (Hits == _stormHits) { StormsSurvived++; Score += StormBonus; GainCoins(StormCoins); Anger = Math.Max(0, Anger - 20); Fire("storm_survived"); }
                else Fire("storm_over");
            }
            Fire("event_end:" + e.Id);
        }

        // ---------- hazards ----------
        Hazard Add(HazType t, int lane, PlannedRow r)
        {
            var h = new Hazard { Id = _nextId++, Type = t, Lane = lane, T = r.T, At = r.M, Dist = (float)(r.M - Distance), Warn = r.Warn, Lit = Blackout };
            if (t == HazType.Minibus || t == HazType.RoofThing) h.Length = r.Length;   // their size, for the picture (never a support)
            if (r.Height > 0 && !Moves.Span(t)) h.Height = r.Height;   // a thing on a bus roof
            if (Moves.Span(t))
            {
                h.Bus = t != HazType.Line && (r.Tag == "bus" || r.Tag == "bus_stairs" || r.Tag == "truck");   // the gas lorry has the bus's height
                h.Length = r.Length;
                h.Height = t == HazType.Line ? Upper.LineHeight : h.Bus ? Upper.BusTop : Upper.CarTop;
                h.RampLen = t == HazType.Ramp ? (h.Bus ? Upper.BusRampLen : Upper.RampLen) : 0;
            }
            Hazards.Add(h); return h;
        }

        // ---------- the upper level: car roofs, planks, washing lines, balloons ----------
        /// Car roofs and planks under the feet in the kid's lane, and the washing line he holds: set every tick after the
        /// street moves. A roof only carries him once his feet are near its top (he jumped up, or walked up a plank);
        /// otherwise the car's front bumper is a knock (Resolve) and he is pushed out of its lane.
        void Supports()
        {
            var r = Runner; float floor = 0; Hazard line = null, inside = null;
            for (int i = 0; i < Hazards.Count; i++)
            {
                var h = Hazards[i];
                if (h.Length <= 0 || !Moves.Span(h.Type)) continue;   // the minibus and the roof things carry nobody
                double rel = Distance - h.At;
                if (rel < -h.RampLen || rel > h.Length) continue;
                if (Math.Abs(r.X - RunRules.LaneX(h.Lane)) >= 0.95f) continue;
                if (h.Type == HazType.Line) { if (rel >= 0 && rel <= h.Length - 0.5) line = h; continue; }
                float top = Upper.Top(h.Bus, rel, h.RampLen);
                if (r.Y >= top - RunRules.StepUp) floor = Math.Max(floor, top);
                else if (rel >= 0.3 && !r.Hanging && !r.Floating && !Finished) inside = h;   // came into the lane low, beside a car
            }
            r.Floor = floor;
            bool roof = floor > RunRules.StepUp && r.Y >= floor - 0.05f;
            if (roof && !_wasRoof) { RoofRuns++; Fire(floor > Upper.CarTop + .3f ? "bus_roof" : "roof"); if (floor > Upper.CarTop + .3f) BusRuns++; }
            _wasRoof = roof;
            if (inside != null && floor <= 0) Bump(inside);
            if (r.Hanging && line == null && OnWire == null) { r.Release(); Fire("hang_end"); }   // on a wire it is MovesTick's
            else if (!r.Hanging && line != null && r.Airborne && r.JumpT > 0.08f && r.Y + RunRules.LineReach >= line.Height - 0.12f)
            {
                r.Hang(line.Height - RunRules.LineReach); Fire("hang");
            }
            if (r.Floating && !_wasFloating) Fire("balloon");
            if (!r.Floating && _wasFloating) Fire("balloon_end");
            _wasFloating = r.Floating;
        }
        bool _wasFloating, _wasRoof;

        /// A knock on a parked car's bumper: the kid bounces into a lane next to it that has no car here (the plan always
        /// leaves one), so he never runs on inside the car.
        void Bump(Hazard car)
        {
            // the lane he is knocked into depends on the parked vehicles only, never on her slippers (powers change how close
            // she is and so which slippers come: they must never change his path); her warning shot is aimed wide again
            var r = Runner; int best = -1;
            foreach (int to in new[] { car.Lane - 1, car.Lane + 1, car.Lane - 2, car.Lane + 2 })
            {
                if (to < 0 || to > 2) continue;
                bool busy = false;
                foreach (var h in Hazards)
                    if ((h.Type == HazType.Car || h.Type == HazType.Ramp) && h.Lane == to && Distance - h.At > -h.RampLen - 3 && Distance - h.At < h.Length) { busy = true; break; }
                if (busy) continue;
                best = to; break;
            }
            if (best < 0) return;
            r.FromLane = r.Lane; r.SinceLane = 0; r.Lane = best;
            foreach (var h in Hazards) if (h.Type == HazType.Throw && !h.Resolved && h.Lane == best && IsFirstShot(h)) FirstThrow(h);   // it still goes wide
            Fire("car_bump");
        }

        void Spawn(PlannedRow r)
        {
            if (SkipThrow(r)) return;   // far ahead of her: some of her throws fall short
            if (r.AllLanes)
            {
                var h = Add(r.Row.Lanes[1].Value, 1, r); h.AllLanes = true; h.Tag = r.Tag;
                if (h.Type == HazType.RoofGap) Fire("landing_preview:" + h.Id);
            }
            else
            {
                for (int l = 0; l < 3; l++)
                {
                    if (!r.Row.Lanes[l].HasValue) continue;
                    var h = Add(r.Row.Lanes[l].Value, l, r);
                    h.Tag = r.TagLane < 0 || r.TagLane == l ? r.Tag : "street";
                    if (r.MoveLane == l) h.Move = r.Move;
                }
            }
            if (r.Mandatory) _mandatory.Enqueue(r.T);
        }

        bool InLane(Hazard h) => h.AllLanes || Math.Abs(Runner.X - RunRules.LaneX(h.Lane)) < 0.95f;

        void Resolve(Hazard h)
        {
            bool under = h.Type == HazType.Car && InLane(h) && Runner.FeetY < Upper.FrontClear(h.Bus) && !Runner.Hanging && !Runner.Floating;
            ResolveCore(h);
            if (under && !Finished) Bump(h);
        }

        void ResolveCore(Hazard h)
        {
            h.Resolved = true; Uncount(h);
            bool inLane = InLane(h);
            bool magnet = Power == PowerKind.Shawarma || Power == PowerKind.Carpet || (GarageRide && Garage.Magnetic(Ride));
            if (CastResolve(h, inLane, magnet)) return;
            if (BribeResolve(h, inLane, magnet)) return;   // round v5: a golden ka'ek ring (EndlessDirector.Bribe.cs)
            if (PlayResolve(h, inLane, magnet)) return;   // the golden letter, the aunties
            if (LiveStreetResolve(h, inLane)) return;           // the soapy doorstep (EndlessDirector.Live.cs)
            if (ChaseResolve(h, inLane)) return;   // Mom standing ahead, the pickup's bed (EndlessDirector.Chase.cs)
            if (ShardResolve(h, inLane, magnet)) return;   // a shard of the basil pot (EndlessDirector.Shards.cs)
            if (h.Type == HazType.Pickup)
            {
                bool reach = Mods.MagnetLanes > 0 && Math.Abs(Runner.X - RunRules.LaneX(h.Lane)) < 0.95f + 1.9f * Mods.MagnetLanes;
                // a coin up on a car roof, along a washing line or in the balloons' sky is only for the kid up there
                bool level = h.Height <= 0.2f ? Runner.FeetY < 2.2f : Math.Abs(Runner.FeetY - h.Height) < 1.0f;
                if (magnet || (level && (inLane || reach || Ride != RideKind.None && Math.Abs(Runner.X - RunRules.LaneX(h.Lane)) < 2.9f))) { GainCoins(1); Fire("coin"); if (ActiveSeason != Season.None && Seasons.IsToken(h.Id)) { SeasonTokens++; Fire("season_token"); } }
                else PetCoin(h);
                return;
            }
            if (h.Type == HazType.Ride)
            {
                if (inLane || magnet) StartRide((RideKind)Enum.Parse(typeof(RideKind), h.Tag));
                return;
            }
            if (h.Type == HazType.Puddle)
            {
                if (!inLane || Runner.FeetY > .05f || Ride != RideKind.None || Grace > 0) return;
                if (Mods.PuddleImmune) { DrySteps++; Fire("hero_dry"); return; }
                BreakChain();
                Slips++; Hits++; Combo = 0; ComboIdle = 0; _cleanBest = CleanMetres; _cleanFrom = Distance; LossCause = "Puddle";
                Runner.FromLane = Runner.Lane; Runner.SinceLane = 0;
                Runner.Lane = Runner.Lane == 1 ? (h.Id % 2 == 0 ? 0 : 2) : 1;
                Fire("slip");
                if (Invulnerable) return;
                Gap -= SlipGapLoss; if (Gap <= 0) { Gap = 0; Caught = true; Fire("caught"); }
                return;
            }
            if (h.Type == HazType.Power)
            {
                if (inLane || magnet)
                {
                    if (Power != PowerKind.None) Fire("power_end:" + Power);
                    Power = (PowerKind)Enum.Parse(typeof(PowerKind), h.Tag); PowerLeft = PowerTime(Power, Upg); PowersTaken++;   // the shop's magnet makes the shawarma pull last longer, as its card says
                    Fire("power:" + Power);
                }
                return;
            }
            if (h.Type == HazType.Bell)
            {
                if (inLane && h.Tag.Length > 0)
                {
                    Mischief++; Score += MischiefScore; Anger = Math.Min(100, Anger + MischiefAnger);
                    Fire("mischief:" + h.Tag);
                    if (Anger >= 100) { Fire("boil_over"); MomRage = RageTime; Anger = 70; }   // she sprints, then simmers
                }
                return;
            }
            if (h.Type == HazType.Ramp || h.Type == HazType.Line) { ResolvedHazards++; return; }   // the plank and the line only help
            if (h.Type == HazType.Spring)
            {   // the spring mattress: anyone running over it on the street goes flying up
                ResolvedHazards++;
                if (inLane && !Runner.Hanging && !Runner.Floating && Runner.FeetY < .5f)
                {
                    Runner.Launch(Upper.SpringHeight, Upper.SpringTime); SpringJumps++; Score += 15; Fire("spring");
                }
                return;
            }
            if (h.Type == HazType.Balloon)
            {
                ResolvedHazards++;
                if (inLane && !Runner.Hanging && Runner.FeetY < 2f) { Runner.Lift(RunRules.BalloonTime); Score += 20; }
                return;
            }
            ResolvedHazards++;
            bool high = Runner.Hanging || Runner.Floating || Runner.WallRunning || Runner.FeetY >= RunRules.OverAll;   // flung up by a spring: over it all; along a wall: over a cart
            bool clear = high && Runner.FeetY >= RunRules.OverAll ? true
                       : high && Moves.Blocks(h.Type) && h.Type != HazType.Throw && Runner.FeetY >= RunRules.OverBlock ? true
                       : h.Type == HazType.Car ? !inLane || Runner.FeetY >= Upper.FrontClear(h.Bus)
                       : Moves.Jump(h.Type) ? !inLane || Runner.FeetY >= RunRules.BoxClear
                       : Moves.Slide(h.Type) ? !inLane || Runner.HeadY <= RunRules.RugClear
                       : !inLane;
            if (h.Height > 0.5f && Moves.Jump(h.Type) && !Moves.Span(h.Type))
            {   // a thing on a bus roof (the dish, the tank, the sign): only the kid up there meets it, and he jumps it there
                bool up = Runner.FeetY > h.Height - 1.0f;
                clear = !inLane || !up || Runner.Hanging || Runner.Floating || Runner.FeetY >= h.Height + RunRules.BoxClear;
                if (clear && inLane && up) RoofThingsJumped++;
            }
            clear = LiveStreetClear(h, inLane, clear);   // the two-way stall's table (EndlessDirector.Live.cs)
            if (!clear && Grace > 0) { h.Cleared = true; Fire("grace_pass"); return; }   // just revived: nothing hits, nothing is earned
            if (!clear && Power != PowerKind.None)
            {   // powers that turn a hit into a pass; each says so, so the player sees why
                bool soapPass = Power == PowerKind.Soap && (Moves.Slide(h.Type) || h.Type == HazType.Box);
                bool catPass = Power == PowerKind.Cat && h.Type == HazType.Throw;
                if (Power == PowerKind.Carpet || soapPass || catPass)
                {
                    clear = true; PowerSaves++; Fire("power_pass:" + Power);
                    if (catPass) { Fire("power_end:Cat"); Power = PowerKind.None; PowerLeft = 0; }
                }
                else if (Power == PowerKind.Backpack)
                {
                    PowerSaves++; Fire("power_block:Backpack"); Fire("power_end:Backpack"); Power = PowerKind.None; PowerLeft = 0;
                    h.Cleared = false; Combo = 0; ComboIdle = 0; return;   // absorbed: no gap lost, but no reward either
                }
            }
            if (!clear && DadLeft > 0) { clear = true; DadKnocks++; Fire("dad_knock:" + h.Type); }   // Dad runs beside you and sweeps it aside
            if (h.Type == HazType.Dabke) DabkeResolved(h, clear);
            h.Cleared = clear;
            if (clear)
            {
                Combo++; BestCombo = Math.Max(BestCombo, Combo); ComboIdle = 0;
                if (h.Type == HazType.Throw) PlayDodge();   // the dodge chain (play study #2)
                if (h.Type == HazType.Cat) CatPassed();
                if (Moves.Blocks(h.Type) && !h.AllLanes && Runner.FromLane == h.Lane && Runner.SinceLane <= NearMissWindow)
                {   // stepped out of its way at the last moment; chained slipper dodges multiply it
                    NearMisses++; Score += (int)(NearMissBase * Mods.NearMissMul * Multiplier * DodgeMul); GainCoins(NearMissCoins * DodgeMul);
                    Fire("near_miss");
                }
                Score += (int)(10 * Multiplier * (Power == PowerKind.Shawarma ? 2 : 1));   // reward once per resolved hazard
                if (h.Type == HazType.Throw) { Anger = Math.Max(0, Anger - 5); SlipperDodges++; Fire("perfect_dodge"); }
                else if ((Moves.Jump(h.Type) || Moves.Slide(h.Type)) && inLane) { Anger = Math.Max(0, Anger - 5); Fire("skill"); }
                if (h.Tag == "shortcut" && inLane) _shortcutCleared++;
                RushClear(h, inLane);   // the slipper's bounce-back smash and the close call (EndlessDirector.Rush.cs)
            }
            else
            {
                Combo = 0; ComboIdle = 0; Hits++; _cleanBest = CleanMetres; _cleanFrom = Distance; BreakChain();
                LossCause = h.Type.ToString(); Anger = Math.Min(100, Anger + 5);
                Fire("hit:" + h.Type);
                if (Invulnerable) return;
                if (Power == PowerKind.Grandma) { PowerSaves++; Fire("power_block:Grandma"); return; }
                if (Ride != RideKind.None && RideHolds()) return;
                if (GarageRide && Garage.Shielded(Ride))
                {   // the bike, the e-scooter and the cart shrug knocks off while they last (the cart sends boxes flying)
                    Hits--; RideBlocks++; h.Cleared = true;
                    Fire(Garage.Smash(Ride) && (h.Type == HazType.Box || h.Type == HazType.Wall || h.Type == HazType.Melon) ? "ride_smash:" + h.Type : "ride_shield");
                    return;
                }
                if (Ride != RideKind.None)
                {   // the ride takes the knock: off the bike, a short stumble, a small loss
                    RideCrashes++; EndRide(true); Stun = .25f * Mods.StunMul;
                    Gap -= RideCrashLoss * HitLossMul; if (Gap <= 0) { Gap = 0; Caught = true; Fire("caught"); }   // scaled like any knock
                    return;
                }
                if (Shields > 0) { Shields--; ShieldBlocks++; Hits--; Fire("hero_shield"); return; }
                if (CastHit(h)) return;   // the pillow, Teta's kisses, the dabke
                if (PlayHit(h)) return;   // Mom's thrown pillow is soft
                Gap -= RunRules.HitGapLoss * HitLossMul - StunDrain * StunBase;   // the rest is lost during the stumble
                Stun = StunBase * Mods.StunMul;
                Fire("stumble");
                if (Gap <= 0) { Gap = 0; Caught = true; Fire("caught"); }
            }
        }

        /// The season on the street this run (set by the game from today's date) and its tokens picked up (Seasons.cs).
        public Season ActiveSeason; public int SeasonTokens;

        public void GainCoins(int n)
        {
            _coinFrac += n * Math.Round((double)Mods.CoinMul, 4);
            int whole = (int)Math.Floor(_coinFrac + 1e-6);
            Coins += whole; _coinFrac -= whole;
            if (whole > 0 && Meter < MeterFull) { Meter = Math.Min(MeterFull, Meter + whole); if (Meter >= MeterFull) Fire("meter_full"); }
        }

        public void StartRide(RideKind k)
        {
            if (Ride != RideKind.None) Fire("ride_end:" + Ride);
            Ride = k; RideTotal = RideLeft = Rides.Seconds(k) * Mods.RideMul + Upg.RideSeconds; RidesTaken++; _rideHp = Upg.RideHp;
            if (GarageRide) { GarageRide = false; Mods.ApplyTo(Runner); }
            Fire("ride:" + k);
        }

        /// The garage's vehicle (GameConfig.GarageRideSeconds), once per run from the HUD button. False when one is running.
        public bool UseGarageRide(RideKind k)
        {
            if (GarageRideUsed || Finished || Ride != RideKind.None || k == RideKind.None) return false;
            GarageRideUsed = true; StartRide(k); GarageRide = true; ApplyRideTraits(k);
            RideTotal = RideLeft = Math.Max(RideLeft, GameConfig.GarageRideSeconds * Mods.RideMul + Upg.RideSeconds);
            Fire("garage_ride:" + k);
            ChaseRideStart(k);   // the skateboard's lead over Mom (EndlessDirector.Chase.cs)
            return true;
        }
        public bool GarageRideUsed, GarageRide; public int RideBlocks;   // GarageRide: the running ride is the equipped vehicle (its traits apply)

        /// Boosts taken before the run (the stash, a rewarded ad): a shield takes one knock, a magnet starts the run with
        /// Shawarma's pull.
        public void StartWith(string item)
        {
            if (item == Stash.Shield) { Shields++; Fire("start_shield"); }
            else if (item == Stash.Magnet) { Power = PowerKind.Shawarma; PowerLeft = Powers.Duration(PowerKind.Shawarma) * 1.5f; Fire("power:Shawarma"); }
        }

        void ApplyRideTraits(RideKind k)
        {
            Mods.ApplyTo(Runner);
            if (Garage.HighJump(k)) Runner.JumpHeightM *= 1.3f;
            if (Garage.QuickLanes(k)) Runner.LaneTimeS *= .7f;
        }

        void EndRide(bool crashed)
        {
            var k = Ride; Ride = RideKind.None; RideLeft = 0; if (GarageRide) { GarageRide = false; Mods.ApplyTo(Runner); }
            Fire((crashed ? "ride_crash:" : "ride_end:") + k);
        }

        bool RowNear(double m, double r)
        {
            for (int i = Math.Max(0, _rowCur - 40); i < Plan.Rows.Count; i++)
            {
                double d = Plan.Rows[i].M - m;
                if (d > r) break;
                if (d > -r) return true;
            }
            return false;
        }

        void Fire(string e)
        {
            Events.Add(e);
            Log.Add(string.Format(CultureInfo.InvariantCulture, "ev {0:0.000} {1:0.0}m {2}", Real, Distance, e));
        }

        /// One line that captures the run, for frame-rate and replay comparisons.
        public string Digest()
        {
            int h = 17;
            foreach (var l in Log) if (l.StartsWith("ev ", StringComparison.Ordinal)) foreach (char c in l) h = unchecked(h * 31 + c);
            return string.Format(CultureInfo.InvariantCulture, "t{0} s{1} c{2} hits{3} gap{4:0.000} d{5:0.000} lane{6} log{7:x8}", Ticks, Score, Coins, Hits, Gap, Distance, Runner.Lane, h);
        }
    }

    /// Persistent endless progress (best distance, banked coins), versioned so a later save format can read it.
    /// The runtime stores the string in PlayerPrefs; nothing here touches the device.
    public sealed class EndlessProgress
    {
        public const int Version = 1;
        public int BestDistance, BankedCoins, Runs;

        /// Adds a finished run. Returns true when it is a new best distance.
        public bool Record(int distanceMetres, int coins)
        {
            Runs++;
            BankedCoins += Math.Max(0, coins);
            if (distanceMetres > BestDistance) { BestDistance = distanceMetres; return true; }
            return false;
        }

        public string Serialize() => string.Format(CultureInfo.InvariantCulture, "v{0};best={1};coins={2};runs={3}", Version, BestDistance, BankedCoins, Runs);

        public static EndlessProgress Parse(string s)
        {
            var p = new EndlessProgress();
            if (string.IsNullOrEmpty(s)) return p;
            foreach (var part in s.Split(';'))
            {
                int eq = part.IndexOf('=');
                if (eq <= 0) continue;
                if (!int.TryParse(part.Substring(eq + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out int v) || v < 0) continue;
                switch (part.Substring(0, eq))
                {
                    case "best": p.BestDistance = v; break;
                    case "coins": p.BankedCoins = v; break;
                    case "runs": p.Runs = v; break;
                }
            }
            return p;
        }
    }
}
