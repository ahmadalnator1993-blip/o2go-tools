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

        public Hero HeroId => Runner.HeroId;
        public bool GuardUsed, ExcuseUsed;
        public int PickedCoins;
        public int Ride,NearMisses;
        public float RideLeft,MagnetLeft,Safety;
        public bool Revived;
        public bool CanRevive=>Caught&&!Revived;
        public bool Revive(){
            if(!CanRevive)return false;
            RageTicks=0;cooldown=600;Revived=true;Caught=false;Gap=RunRules.StartGap;Safety=3;Anger=0;LossCause="";_accum=0;return true;
        }
        public void Mount(int n){
            if(n<1||n>=Balance.Duration.Length)return;
            Ride=n;RideLeft=Balance.Duration[n];
        }
        public int ActiveRide=>RideLeft>0?Ride:0;
        bool rideGuard;
        public int Ticks;
        public double Clock => Ticks / 120.0;
        public float Real => (float)(Ticks / 120.0);
        public double Distance;                  // metres run in this endless segment
        public float Speed => (float)Plan.Kin.Speed(Clock);
        public float Difficulty => Plan.Difficulty(Clock);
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
        public PowerKind Power; public float PowerLeft; public bool PowersOn = true; public int PowersTaken, PowerSaves;
        float ActiveDuration(PowerKind power) => Powers.Duration(power) * (HeroId == Hero.Rami && power == PowerKind.Carpet ? 1.25f : 1f);
        public float PowerFraction => Power == PowerKind.None ? 0 : PowerLeft / ActiveDuration(Power);
        public Section Current;
        public PlannedEvent ActiveEvent;
        public bool Rain, Blackout;
        public bool Won => !Caught&&Plan.Stage!=null&&Distance>=Plan.Stage.Metres;
        public bool Finished => Caught||Won||Goal||Timeout;
        public static EndlessDirector ForStage(MapStage stage,Hero hero,bool hard=false){
            var plan=new EndlessPlanner(stage.Seed,(stage.Id-1)*1.7+(hard?12:0),1,false,false,Heroes.SpeedFactor(hero)){Stage=stage};
            stage.Layout(plan,hard);
            return new EndlessDirector(plan,false){Runner={HeroId=hero}};
        }
        public float Multiplier => 1f + Math.Min(4, Combo / 5);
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
        public EndlessDirector(uint seed, bool hold = false, Hero hero = Hero.Boy) : this(new EndlessPlanner(seed, 0, 1, hold, false, Heroes.SpeedFactor(hero)), false) { Runner.HeroId = hero; }

        EndlessDirector(EndlessPlanner plan, bool afterStory)
        {
            Plan = plan; AfterStory = afterStory; _dealer = new Powers.Dealer(plan.Seed);
            Log.Add("endless seed " + plan.Seed + " carry " + plan.Kin.V0.ToString("0.###", CultureInfo.InvariantCulture) + (plan.Hold ? " hold" : ""));
            Plan.PlanUntil(PlanAhead);
            Fire("endless_start:" + (afterStory ? "story" : "menu"));
        }

        /// Endless after the Hara finale: same street, speed curve, gap, anger, score and coins; a new clock and plan.
        public static EndlessDirector ContinueFrom(HaraDirector h, Hero hero = Hero.Boy)
        {
            uint seed = h.Gen.Seed * 747796405u + 2891336453u;
            var plan = new EndlessPlanner(seed, h.SpeedCurveTime, h.Runner.Lane, false, true, Heroes.SpeedFactor(hero));
            var e = new EndlessDirector(plan, true)
            {
                Gap = h.Gap, Anger = h.Anger, Score = h.Score, Coins = h.Coins, Girl = h.Girl,
                Combo = h.Combo, BestCombo = h.BestCombo, StartScore = h.Score, StartCoins = h.Coins,
            };
            e.Runner.HeroId = hero; e.Runner.Lane = h.Runner.Lane; e.Runner.X = RunRules.LaneX(h.Runner.Lane);
            e.Log.Add("from story seed " + h.Gen.Seed + " score " + h.Score + " gap " + h.Gap.ToString("0.0", CultureInfo.InvariantCulture));
            return e;
        }

        public void Input(Act a)
        {
            if (a == Act.None || Finished) return;
            Buffer.Push(a, Real);
            Recording?.Add(Ticks, a);
            Log.Add(string.Format(CultureInfo.InvariantCulture, "in {0:0.000} {1}", Real, a));
        }

        /// Advance by real frame time; runs as many fixed ticks as fit.
        public void Update(float dt)
        {
            _accum += Math.Min(dt, 0.25);
            while (_accum >= 1.0 / 120.0 - 1e-9 && !Finished) { _accum -= 1.0 / 120.0; Tick1(); }
        }

        /// One fixed tick, for ghost replays that must step in lockstep with the live run.
        public void Step() { if (!Finished) Tick1(); }

        /// Inputs with the tick they arrived on, so a good run can be kept as a ghost (Daily.cs).
        public GhostRecord Recording;

        void Tick1()
        {
            Ticks++;
            if(MagnetLeft>0)MagnetLeft-=Tick;
            if(Safety>0)Safety-=Tick;
            if(DadLeft>0)DadLeft-=Tick;
            if(AlibiLeft>0)AlibiLeft-=Tick;
            if(RideLeft>0)RideLeft-=Tick;
            double now = Clock;
            var a = Buffer.Take(Real, Runner.CanDo);
            if (a != Act.None){CaptureMove(a);RecordMove(a);Runner.Do(a);}
            Runner.Step(Tick);
            Distance = Plan.Kin.Dist(now);
            Plan.PlanUntil(now + PlanAhead);
            PrepareMarkets();
            SkyPath(now,a);DeckStep(a);TrickStep();

            while (_secCur < Plan.Sections.Count && Plan.Sections[_secCur].T0 <= now) EnterSection(Plan.Sections[_secCur++]);
            if (ActiveEvent != null && now >= ActiveEvent.T1) EndEvent(now);
            while (_evCur < Plan.Events.Count && Plan.Events[_evCur].T0 <= now) StartEvent(Plan.Events[_evCur++], now);

            while (_rowCur < Plan.Rows.Count && Plan.Rows[_rowCur].M - Distance <= ViewAhead) Spawn(Plan.Rows[_rowCur++]);
            if(!PlayingMom)GoldTrail();
            while (_pickCur < Plan.Pickups.Count && Plan.Pickups[_pickCur].M - Distance <= ViewAhead)
            {
                var p = Plan.Pickups[_pickCur++];
                Hazards.Add(new Hazard { Id = _nextId++, Type = HazType.Pickup, Tag=Plan.Stage!=null&&_pickCur==1+3*(Plan.Rows.Count/2)?"card":"", Lane = p.Lane, T = p.T, At = p.M, Dist = (float)(p.M - Distance), Lit = Blackout });
                var pw = _dealer.Next();   // dealt for every coin so the sequence never depends on PowersOn
                var mk = _dealer.Mischief();
                if (mk != null && MischiefOn && p.Lane != 1)
                    Hazards.Add(new Hazard { Id = _nextId++, Type = HazType.Bell, Lane = p.Lane == 0 ? 2 : 0, T = p.T, At = p.M, Dist = (float)(p.M - Distance), Lit = Blackout, Tag = mk });
                if (pw != PowerKind.None && PowersOn)
                    Hazards.Add(new Hazard { Id = _nextId++, Type = HazType.Power, Lane = p.Lane, T = p.T + .01, At = p.M + .25, Dist = (float)(p.M + .25 - Distance), Lit = Blackout, Tag = pw.ToString() });
            }
            if (Power != PowerKind.None)
            {
                PowerLeft -= Tick;
                if (Power == PowerKind.Phone) Gap = Math.Min(RunRules.MaxGap, Gap + 4f * Tick);
                if (PowerLeft <= 0) { Fire("power_end:" + Power); Power = PowerKind.None; PowerLeft = 0; }
            }

            for (int i = Hazards.Count - 1; i >= 0; i--)
            {
                var h = Hazards[i];
                h.Dist = (float)(h.At - Distance);
                if (h.Type == HazType.Throw && !h.Resolved && h.T - now <= h.Warn && _warned.Add(h.Id)) Fire("throw_warning:" + h.Tag);
                if (!h.Resolved && now >= h.T - 1e-9) Resolve(h);
                if (h.Dist < -12-h.Span) { Hazards.RemoveAt(i); _warned.Remove(h.Id); }
            }
            while (_mandatory.Count > 0 && _mandatory.Peek() <= now + 1e-9) { _mandatory.Dequeue(); MandatoryAt.Add(now); }

            ComboIdle += Tick;
            if (ComboIdle >= RunRules.ComboIdle && Combo > 0) { Combo = 0; Fire("combo_reset"); }
            bool relatives = ActiveEvent != null && (ActiveEvent.Kind == EventKind.Aunt || ActiveEvent.Kind == EventKind.Uncle);
            Gap = Math.Min(RunRules.MaxGap, Gap + (relatives ? 0.3f : 0.6f) * Tick);   // more chasers close the gap back slower
            int dp = (int)(Distance / 10);
            RageStep();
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
                case EventKind.Dad:
                    if (e.DadHelps) { Gap = Math.Min(RunRules.MaxGap, Gap + 12); Anger = Math.Max(0, Anger - 10); Fire("event:dad:helper"); }
                    else { Anger = Math.Min(100, Anger + 10); Fire("event:dad:betrayal"); }
                    return;
                case EventKind.Rain: Rain = true; break;
                case EventKind.Blackout: Blackout = true; foreach (var h in Hazards) h.Lit = true; break;
            }
            Fire("event:" + e.Id);
        }

        void EndEvent(double now)
        {
            var e = ActiveEvent; ActiveEvent = null;
            if (e.Kind == EventKind.Rain) Rain = false;
            if (e.Kind == EventKind.Blackout) { Blackout = false; foreach (var h in Hazards) h.Lit = false; }
            EventWindows.Add(new[] { _evStart, now });
            Fire("event_end:" + e.Id);
        }

        // ---------- hazards ----------
        Hazard Add(HazType t, int lane, PlannedRow r)
        {
            var h = new Hazard { Id = _nextId++, Type = t, Lane = lane, T = r.T, At = r.M, Dist = (float)(r.M - Distance), Warn = r.Warn, Lit = Blackout };
            if(!PlayingMom){
                int roll=(_rowCur+lane*2+(Plan.Stage?.Id??0))%5;
                if(t==HazType.Box&&roll!=0)h.Skin=roll<=2?1:2;
                if((t==HazType.Rug||t==HazType.Laundry)&&roll<3)h.Skin=3;
                if((t==HazType.Wall||t==HazType.Crowd)&&roll!=0)h.Skin=4;
                if(t==HazType.Melon&&roll!=0)h.Skin=5;
            }
            Hazards.Add(h); return h;
        }

        void Spawn(PlannedRow r)
        {
            if (r.AllLanes)
            {
                var h = Add(r.Row.Lanes[1].Value, 1, r); h.AllLanes = true; h.Tag = r.Tag;
                if(!PlayingMom&&Moves.Jump(h.Type)){
                    int path=goldLane;
                    if(Plan.Stage!=null&&3*(_rowCur-1)<Plan.Pickups.Count)path=Plan.Pickups[3*(_rowCur-1)].Lane;
                    Gold(r.T-.095,path,"rise");Gold(r.T+.065,path,"vault");Gold(r.T+.225,path,"fall");
                }
                if (h.Type == HazType.RoofGap) Fire("landing_preview:" + h.Id);
            }
            else
            {
                int toss=TossLane(r);
                for (int l = 0; l < 3; l++)
                {
                    if (!r.Row.Lanes[l].HasValue) continue;
                    var h = Add(toss==l?HazType.Throw:r.Row.Lanes[l].Value, l, r);
                    DressFork(h);
                    h.Tag = r.TagLane < 0 || r.TagLane == l ? r.Tag : "street";
                    if(h.Type==HazType.Throw){
                        h.Warn=Math.Max(1.6f,h.Warn)+(HeroId==Hero.Noor?.5f:0)+(Pet==4?.25f:0);
                        if(toss==l)h.Tag=r.Row.Lanes[l]==HazType.Box?"jump_throw":"mom";
                    }
                }
            }
            if (r.Mandatory) _mandatory.Enqueue(r.T);
        }

        bool InLane(Hazard h) => h.AllLanes || Math.Abs(Runner.X - RunRules.LaneX(h.Lane)) < 0.95f;

        void Resolve(Hazard h)
        {
            h.Resolved = true;
            bool inLane = InLane(h);
            if(h.Type==HazType.Pickup&&SkyPickup(h,inLane))return;
            if(Aloft&&Lift>.65f&&h.Tag!="card"&&MagnetLeft<=0&&Moves.Harmless(h.Type))return;
            if(h.Type==HazType.Pickup&&(h.Tag=="upper"||h.Tag=="launch"||h.Tag=="crest"||h.Tag=="land")){CollectRoof(h,inLane);return;}
            bool magnet = MagnetLeft>0||ActiveRide==3||ActiveRide==7||Power == PowerKind.Shawarma || Power == PowerKind.Carpet;
            if(h.Type==HazType.Pickup&&(h.Tag=="rise"||h.Tag=="vault"||h.Tag=="fall")){
                if(magnet||(inLane&&Runner.FeetY>.42f)){
                    PickedCoins++;Coins+=h.Tag=="vault"?3:1;Fire("coin");
                    if(h.Tag=="vault"){Score+=75;Fire("parkour");}
                }
                return;
            }
            if (h.Type == HazType.Pickup) { if (inLane || magnet || PetGrab(h) || (HeroId == Hero.Sami && Math.Abs(Runner.Lane-h.Lane)<=1)) { PickedCoins++;if(h.Tag=="card"){Postcards++;Fire("card");} Coins += Heroes.CoinYield(HeroId, PickedCoins)+(ActiveRide==6||Mode==Sprint.CoinRush?1:0); Fire("coin"); } return; }
            if (h.Type == HazType.Power)
            {
                if (inLane || magnet)
                {
                    if (Power != PowerKind.None) Fire("power_end:" + Power);
                    Power = (PowerKind)Enum.Parse(typeof(PowerKind), h.Tag); PowerLeft = ActiveDuration(Power); PowersTaken++;
                    Fire("power:" + Power);
                }
                return;
            }
            if (h.Type == HazType.Bell)
            {
                if (inLane && h.Tag.Length > 0)
                {
                    Mischief++; Score += MischiefScore*(Pet==5?2:1); Anger = Math.Min(100, Anger + MischiefAnger);
                    Fire("mischief:" + h.Tag);
                    if (Anger >= 100) Fire("boil_over");
                }
                return;
            }
            ResolvedHazards++;
            if(Counter(h,inLane))return;
            bool clear = Moves.Jump(h.Type) ? !inLane || Runner.FeetY >= RunRules.BoxClear
                       : Moves.Slide(h.Type) ? !inLane || Runner.HeadY <= RunRules.RugClear
                       : !inLane;
            if(h.Skin>=100&&h.Skin<220&&inLane){
                if(Moves.Jump(h.Type))clear=Runner.FeetY>=Hurdle(h.Skin);
                if(Moves.Slide(h.Type))clear=Runner.HeadY<=Clearance(h.Skin);
            }
            if(inLane&&Board(h)){h.Cleared=true;return;}
            if(Aloft||OnTram||DeckLift>.9f&&Clock-exitAt<.34)clear=true; // Descent stays protected through the landing tick.
            if(h.Tag=="jump_throw"&&Runner.FeetY>=RunRules.BoxClear)clear=true;
            if(clear&&!Aloft){
                SkillBonus(h,inLane);
                if(inLane&&((Moves.Jump(h.Type)&&Runner.Airborne)||(Moves.Slide(h.Type)&&Runner.Sliding)))Trick();
            }
            if(!clear&&(Safety>0||DadLeft>0)){h.Cleared=true;return;}
            if(!clear&&ParryReady){
                ParryReady=false;h.Cleared=true;Fire("power_block:Backpack");return;
            }
            if(!clear&&!rideGuard&&(ActiveRide==1||ActiveRide==7||(ActiveRide==2&&h.Type==HazType.Throw))){
                rideGuard=true;h.Cleared=true;Fire("power_block:Backpack");return;
            }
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
            if (!clear && !Invulnerable && Power != PowerKind.Grandma) {
                if (HeroId == Hero.Omar && !GuardUsed && h.Type != HazType.Throw) {
                    GuardUsed = true; Fire("power_block:Backpack"); h.Cleared = true; return;
                }
                if (HeroId == Hero.Dana && Rain) { h.Cleared = true; return; }
            }
            h.Cleared = clear;
            if (clear)
            {
                float edge=Math.Abs(Runner.X-RunRules.LaneX(h.Lane));
                if(!h.AllLanes&&!inLane&&edge<1.34f){
                    NearMisses++;Score+=ActiveRide==4||Pet==2?75:25;Fire("near_miss");
                }
                if((ActiveRide==5||Pet==3)&&(Runner.Airborne||Runner.Sliding))Score+=30;
                Combo++; BestCombo = Math.Max(BestCombo, Combo); ComboIdle = 0;
                Score += (int)((HeroId == Hero.Jana && h.Type == HazType.Throw && !inLane ? 20 : 10) * Multiplier * (Power == PowerKind.Shawarma ? 2 : 1));   // reward once per resolved hazard
                if (h.Type == HazType.Throw&&Evaded(h,inLane)) { Anger = Math.Max(0, Anger - 5); Fire("perfect_dodge");Trick(); }
                else if ((Moves.Jump(h.Type) || Moves.Slide(h.Type)) && inLane) { Anger = Math.Max(0, Anger - 5); Fire("skill"); }
                if (h.Tag == "shortcut" && inLane) _shortcutCleared++;
            }
            else
            {
                Combo = 0; ComboIdle = 0; StyleChain=0; Hits++; _cleanBest = CleanMetres; _cleanFrom = Distance;
                LossCause = h.Type.ToString(); Anger = Math.Min(100, Anger + 5);
                Fire("hit:" + h.Type);
                if (Invulnerable) return;
                if (Power == PowerKind.Grandma) { PowerSaves++; Fire("power_block:Grandma"); return; }
                if (HeroId == Hero.Mira && !ExcuseUsed && Gap <= RunRules.HitGapLoss) {
                    ExcuseUsed = true; Gap = 20; Fire("power_block:Grandma"); return;
                }
                Gap -= RunRules.HitGapLoss * (HeroId == Hero.Salma ? .7f : 1f);
                if (Gap <= 0) { Gap = 0; Caught = true; Fire("caught"); }
            }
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
