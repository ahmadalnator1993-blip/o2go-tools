// Mom and the chase, round v4 (Ahmad, 19 Dec): the skateboard's lead (free the first time, then with a rewarded ad; the
// rule is SkateRule, the lead is here), Mom cutting through an alley and turning up AHEAD of the kid (#19), the close chase
// with the camera turning to show her (#20), the weekly boss Um Mohammad running with her (#21), Dad's pickup passing with
// an open bed to jump into (#22) and dozens of new lines from Mom, never the same one again soon (#43, UiTextChase.cs).
// Every decision reads only the run's own state and its own random numbers, so 30/60/120 Hz frames give the same run, and
// everything that comes at the kid is marked well ahead (never under Street.LeadFloor) with a free lane left.
using System;
using System.Collections.Generic;

namespace MomNext.Core
{
    /// The skateboard on the HUD button: the first ride ever is free, every one after it is earned with a rewarded ad.
    public static class SkateRule
    {
        /// PlayerPrefs key (int): how many free skateboard rides were taken (0 or 1).
        public const string FreeKey = "momnext_skate_free_used";
        public static bool IsSkate(RideKind k) => k == RideKind.Skate;
        /// True when this use of the button needs a rewarded ad first.
        public static bool NeedsAd(RideKind k, int freeUsed) => IsSkate(k) && freeUsed > 0;
    }

    /// The weekly boss (#21): Um Mohammad joins Mom in endless runs until the player has outlasted her once that week.
    public static class WeeklyBoss
    {
        /// PlayerPrefs key (int): the week in which she was last beaten.
        public const string BeatenKey = "momnext_boss_week";
        static readonly DateTime Epoch = new DateTime(2026, 1, 5);   // a Monday
        /// The week number of a date (weeks start on Monday).
        public static int Week(DateTime d)
        {
            int days = (int)Math.Floor((d.Date - Epoch).TotalDays);
            return days >= 0 ? days / 7 : -((-days + 6) / 7);
        }
        /// She comes this week unless she was already beaten this week.
        public static bool Due(int beatenWeek, int week) => beatenWeek != week;
        /// Days left until she comes back after being beaten (for the menu's line): 1..7.
        public static int DaysToNext(DateTime d) { int dow = ((int)d.DayOfWeek + 6) % 7; return 7 - dow; }
    }

    public sealed partial class EndlessDirector
    {
        // ---------- the skateboard's lead (Ahmad: «ميزته إنه ببعدك مسافة منيحة لفترة مؤقتة عن الأم») ----------
        /// The board puts metres between the kid and Mom at once and keeps adding while it lasts, on top of any ride's pull.
        public const float SkateBurst = 12f, SkateRate = 4.5f;
        public int SkateLeads; public float SkateGained;

        // ---------- #20: the close chase ----------
        /// Mom this close starts a close chase: five seconds with her on his heels (the camera turns to show her). Getting
        /// through it pays; it ends early once he is clear.
        public const float CloseGap = 16f, CloseOut = 26f, CloseTime = 5f, CloseCool = 12f;
        public const int CloseScore = 150, CloseCoins = 12;
        public float CloseLeft; public int CloseChases, CloseEscapes;
        float _closeCool;
        public bool CloseChase => CloseLeft > 0 && !Finished;

        // ---------- #19: Mom through the alley, then ahead ----------
        /// She ducks into a side alley (AlleyTell seconds, no throws from her meanwhile) and steps out ahead of him in the lane
        /// he is in, marked AheadWarn seconds before he reaches her, with nothing else within AheadClear seconds and a free
        /// lane beside her. Dodging her pays; running into her costs a knock.
        public const double AlleyFrom = 35, AlleyEvery = 42, AlleyJitter = 20, AheadClear = 1.0;
        public const float AlleyTell = 1.4f, AheadWarn = 2.2f, AheadLoss = 24f;
        public const int AheadScore = 120, AheadCoins = 8;
        public const string AheadTag = "mom_ahead";
        /// 0 none, 1 in the alley (she is gone from behind), 2 standing ahead.
        public int AlleyPhase; public float AlleyLeft;
        public int AlleyCuts, AheadDodges, AheadGrabs;
        public Hazard Ahead;
        double _alleyAt = AlleyFrom;
        readonly List<double> _cancelT = new List<double>();

        // ---------- #22: Dad's pickup ----------
        /// Dad honks and drives up beside the kid in another lane (PickupTell), then holds alongside for PickupWindow
        /// seconds: a jump in that lane lands in the open bed. For PickupTime seconds the street is swept from under him,
        /// her throws can't reach him and Mom drops far behind; a swipe out of the lane hops off early.
        public const double PickupFrom = 50, PickupEvery = 80, PickupJitter = 30;
        public const float PickupTell = 1.6f, PickupWindow = 2.6f, PickupTime = 6f, PickupRate = 7f, BedHeight = 1.05f;
        public const int PickupScore = 300, PickupCoins = 20;
        /// 0 none, 1 coming, 2 alongside (jump in!), 3 riding, 4 driving off.
        public int PickupPhase; public int PickupLane = -1; public float PickupLeft;
        public int PickupRides, PickupMisses, PickupSweeps;
        double _pickupAt = PickupFrom;
        public bool InPickup => PickupPhase == 3 && !Finished;

        // ---------- #21: the weekly boss ----------
        public const double BossFrom = 28;
        public const float BossTime = 40f, BossPush = .35f, BossWarn = 1.3f, BossEvery = 2.4f, BossLineEvery = 8f;
        public const int BossScore = 1000, BossCoins = 120;
        public bool BossOn, BossJoined, BossBeaten; public float BossLeft; public int BossThrows;
        public const string BossTag = "umm:spoon";
        double _bossThrowAt; float _bossLine;
        public bool BossUp => BossJoined && BossLeft > 0 && !Finished;

        // ---------- #43: the lines ----------
        public int MomLines;
        int _hitsSeen, _chainSaid;
        readonly Dictionary<string, ChaseLines.Bag> _bags = new Dictionary<string, ChaseLines.Bag>();
        Rng _chRng;
        Rng ChRng => _chRng ??= new Rng(Plan.Seed ^ 0xC4A5Eu);

        /// The weekly boss runs in this run (call before the first tick; endless runs only).
        public void StartBoss()
        {
            if (BossOn || Level != null) return;
            BossOn = true; Log.Add("boss umm");
            if (Recording != null) Recording.Boss = true;
        }

        /// Off for Play as Mom (MomChase): her run keeps the street of before round v4, with none of this file's moments.
        public bool ChaseOn = true;

        /// Busy with a set piece of this file: no live throws from her (EndlessDirector.Play.cs).
        bool ChaseBusy => AlleyPhase > 0 || PickupPhase == 3;

        // ---------- per tick (after the cast) ----------
        void ChaseTick(double now)
        {
            for (int i = _cancelT.Count - 1; i >= 0; i--) if (now >= _cancelT[i] - 1e-9) { ResolvedHazards++; _cancelT.RemoveAt(i); }
            if (!ChaseOn) return;
            if (GarageRide && Ride == RideKind.Skate)
            {   // the board: she can't keep up with it
                float g = Math.Max(0, Math.Min(RunRules.MaxGap - Gap, SkateRate * Tick));
                Gap += g; SkateGained += g;
            }
            CloseTick();
            AlleyTick(now);
            if (Finished) return;
            PickupTick(now);
            if (Finished) return;
            BossTick(now);
            if (Finished) return;
            if (Hits > _hitsSeen)
            {   // a knock: now and then she rubs it in
                _hitsSeen = Hits;
                if (ChRng.Value() < .55f) Say("hit");
            }
            if (DodgeChain >= 4 && DodgeChain >= _chainSaid + 4) { _chainSaid = DodgeChain; Say("dodge"); }
            if (DodgeChain < _chainSaid) _chainSaid = 0;
        }

        void CloseTick()
        {
            if (_closeCool > 0) _closeCool -= Tick;
            if (CloseLeft > 0)
            {
                CloseLeft -= Tick;
                if (CloseLeft <= 0 || Gap > CloseOut)
                {
                    CloseLeft = 0; _closeCool = CloseCool;
                    if (!Caught) { CloseEscapes++; Score += CloseScore; GainCoins(CloseCoins); Fire("close_chase_escaped"); }
                }
                return;
            }
            if (_closeCool <= 0 && Gap < CloseGap && Gap > 0 && !Finished && AlleyPhase == 0 && !InPickup)
            {
                CloseLeft = CloseTime; CloseChases++;
                Fire("close_chase");
                Say("near");
            }
        }

        // ---------- #19 ----------
        void AlleyTick(double now)
        {
            if (AlleyPhase == 1)
            {
                CancelHerThrows(now);
                if ((AlleyLeft -= Tick) <= 0) { AlleyPhase = 2; Fire("mom_ahead:" + (Ahead != null ? Ahead.Lane : 1)); Say("ahead"); }
                return;
            }
            if (AlleyPhase == 2)
            {
                CancelHerThrows(now);
                if (Ahead == null || (Ahead.Resolved && now > Ahead.T + .4))
                {   // back behind him, where she was
                    AlleyPhase = 0; Ahead = null; Fire("mom_back");
                    _alleyAt = now + AlleyEvery + AlleyJitter * ChRng.Value();
                }
                return;
            }
            if (Level != null || now < _alleyAt || !_firstThrow || Finished) return;
            if (!ChaseQuiet() || CloseLeft > 0) { _alleyAt = now + .5; return; }
            double t = now + AlleyTell + AheadWarn + Mods.WarnLead, m = Plan.Kin.Dist(t);
            int lane = Runner.Lane;
            if (!AheadClearAt(t, m, lane, true)) { _alleyAt = now + .4; return; }
            Ahead = new Hazard { Id = _nextId++, Type = HazType.Wall, Lane = lane, T = t, At = m, Dist = (float)(m - Distance), Warn = AheadWarn, Lit = Blackout, Tag = AheadTag };
            Hazards.Add(Ahead); _extra.Add(Ahead.Id);
            AlleyPhase = 1; AlleyLeft = AlleyTell; AlleyCuts++;
            Fire("alley_cut:" + lane);
        }

        /// While she is in the alley or standing ahead, nothing leaves her hand: her own slippers about to be marked are dropped.
        void CancelHerThrows(double now)
        {
            foreach (var h in Hazards)
            {
                if (h.Type != HazType.Throw || h.Resolved || Cast.Thrower(h.Tag) != "mom") continue;
                if (h.T - now > h.Warn + Mods.WarnLead + 2 * Tick) continue;
                if (_warned.Contains(h.Id)) continue;   // already in the air: it lands as marked
                h.Resolved = true; h.Cleared = true; ThrowsCancelled++;
                if (!_extra.Remove(h.Id)) _cancelT.Add(h.T);   // a planned one counts as done with when it would have landed
                Fire("throw_cancel:" + h.Tag);
            }
        }

        /// A plain stretch with no event, set piece or helper running: room for one of this file's moments.
        bool ChaseQuiet()
        {
            if (ActiveEvent != null || MomDown > 0 || MomStop > 0 || TetaStop > 0 || ExcuseLeft > 0 || Hiding || DadLeft > 0 || Stun > 0) return false;
            if (Ride != RideKind.None || PickupPhase != 0 || AlleyPhase != 0 || Grace > 0) return false;
            if (Current == null) return false;
            var k = Current.Kind;
            return k == SectionKind.Straight || k == SectionKind.Bend || k == SectionKind.Courtyard || k == SectionKind.Parking;
        }

        /// Nothing that hurts within AheadClear seconds of t in any lane, no parked run or minibus near m in any lane (so the
        /// lanes beside her are open to step into), the same street all the way, no event round it.
        bool AheadClearAt(double t, double m, int lane, bool anyLaneRuns)
        {
            if (Plan.SectionAtTime(t) != Current) return false;
            foreach (var o in Hazards)
            {
                if (o.Resolved) continue;
                if (o.Length > 0 && (anyLaneRuns || o.Lane == lane || o.AllLanes) && m > o.At - o.RampLen - 10 && m < o.At + o.Length + 8) return false;
                if (!Moves.Harmless(o.Type) && Math.Abs(o.T - t) < AheadClear) return false;
                if (LaunchesHim(o.Type) && (o.Lane == lane || o.AllLanes) && Math.Abs(o.T - t) < 2.0) return false;   // no mattress or balloons in front of her
            }
            for (int i = _rowCur; i < Plan.Rows.Count && Plan.Rows[i].T < t + AheadClear + 1; i++)
            {
                var r = Plan.Rows[i];
                if (Math.Abs(r.T - t) < AheadClear) return false;
                if (r.Length > 0 && Math.Abs(r.M - m) < r.Length + 12) return false;
                if (Math.Abs(r.T - t) < 2.0 && (r.AllLanes || (r.Row.Lanes[lane].HasValue && LaunchesHim(r.Row.Lanes[lane].Value)))) return false;
            }
            foreach (var e in Plan.Events) if (t > e.T0 - 1.5 && t < e.T1 + 1.5) return false;
            return true;
        }

        static bool LaunchesHim(HazType t) => t == HazType.Spring || t == HazType.Balloon || t == HazType.Ramp;

        // ---------- #22 ----------
        void PickupTick(double now)
        {
            switch (PickupPhase)
            {
                case 0:
                    if (Level != null || now < _pickupAt || Finished) return;
                    if (!ChaseQuiet() || CloseLeft > 0 || BossUp) { _pickupAt = now + .5; return; }
                    {
                        int lane = Runner.Lane == 1 ? (ChRng.Value() < .5f ? 0 : 2) : 1;
                        double end = Plan.Kin.Dist(now + PickupTell + PickupWindow + PickupTime + 1) + 6;
                        if (!LaneFreeOfRuns(lane, Distance - 6, end)) { _pickupAt = now + .6; return; }
                        PickupLane = lane; PickupPhase = 1; PickupLeft = PickupTell;
                        Fire("pickup_coming:" + lane);
                    }
                    return;
                case 1:
                    if ((PickupLeft -= Tick) <= 0) { PickupPhase = 2; PickupLeft = PickupWindow; Fire("pickup_window:" + PickupLane); }
                    return;
                case 2:
                    if (Runner.Lane == PickupLane && Runner.Airborne && !Runner.Hanging && !Runner.Floating && Ride == RideKind.None && Stun <= 0 && !Hiding)
                    {   // into the bed
                        PickupPhase = 3; PickupLeft = PickupTime; PickupRides++; Stun = 0;
                        Fire("pickup_board"); Say("pickup");
                        return;
                    }
                    if ((PickupLeft -= Tick) <= 0) { PickupPhase = 4; PickupLeft = 1.5f; PickupMisses++; Fire("pickup_missed"); }
                    return;
                case 3:
                    if (Runner.Lane != PickupLane || Hiding)
                    {   // hopped out over the side
                        EndPickup(now, true);
                        return;
                    }
                    if (Math.Abs(Runner.X - RunRules.LaneX(PickupLane)) < .5f) Runner.Floor = Math.Max(Runner.Floor, BedHeight);
                    Gap = Math.Min(RunRules.MaxGap, Gap + PickupRate * Tick);
                    if ((PickupLeft -= Tick) <= 0) EndPickup(now, false);
                    return;
                case 4:
                    if ((PickupLeft -= Tick) <= 0) { PickupPhase = 0; PickupLane = -1; _pickupAt = now + PickupEvery + PickupJitter * ChRng.Value(); }
                    return;
            }
        }

        void EndPickup(double now, bool early)
        {
            float done = early ? 1 - PickupLeft / PickupTime : 1;
            Score += (int)(PickupScore * done); GainCoins((int)(PickupCoins * done));
            PickupPhase = 4; PickupLeft = 1.5f;
            Fire(early ? "pickup_off" : "pickup_drop");
        }

        bool LaneFreeOfRuns(int lane, double from, double to)
        {
            foreach (var o in Hazards)
                if (!o.Resolved && o.Length > 0 && (o.Lane == lane || o.AllLanes) && o.At - o.RampLen < to && o.At + o.Length > from) return false;
            for (int i = _rowCur; i < Plan.Rows.Count && Plan.Rows[i].M < to + 20; i++)
            {
                var r = Plan.Rows[i];
                if (r.Length <= 0) continue;
                if (r.AllLanes || r.Row.Lanes[lane].HasValue) { if (r.M - 12 < to && r.M + r.Length > from) return false; }
            }
            return true;
        }

        // ---------- #21 ----------
        void BossTick(double now)
        {
            if (!BossOn || BossBeaten) return;
            if (!BossJoined)
            {
                if (now < BossFrom || ActiveEvent != null || Finished) return;
                BossJoined = true; BossLeft = BossTime; _bossThrowAt = now + 2.5; _bossLine = BossLineEvery;
                Fire("boss_join"); Say("umm");
                return;
            }
            if (BossLeft <= 0) return;
            BossLeft -= Tick;
            if (!Invulnerable && MomDown <= 0 && MomStop <= 0 && TetaStop <= 0 && !Hiding && ExcuseLeft <= 0) Gap -= BossPush * Tick;   // she eggs Mom on
            if (Gap <= 0 && !Invulnerable) { Gap = 0; Caught = true; LossCause = "Boss"; Fire("caught"); return; }
            if ((_bossLine -= Tick) <= 0) { _bossLine = BossLineEvery + 3 * ChRng.Value(); Say("umm"); }
            if (now >= _bossThrowAt && DadLeft <= 0 && !Hiding && !InPickup)
            {
                double t = now + BossWarn + Mods.WarnLead + .05, m = Plan.Kin.Dist(t);
                if (BossClearAt(t, m))
                {
                    var h = new Hazard { Id = _nextId++, Type = HazType.Throw, Lane = Runner.Lane, T = t, At = m, Dist = (float)(m - Distance), Warn = BossWarn, Lit = Blackout, Tag = BossTag };
                    Hazards.Add(h); _extra.Add(h.Id); BossThrows++;
                    _bossThrowAt = now + BossEvery * (.85 + .3 * ChRng.Value());
                }
                else _bossThrowAt = now + .3;
            }
            if (BossLeft <= 0 && !Caught)
            {   // she gives up and goes home to make coffee
                BossLeft = 0; BossBeaten = true; Score += BossScore; GainCoins(BossCoins);
                Fire("boss_beaten"); Say("umm_done");
            }
        }

        bool BossClearAt(double t, double m) => FairAtKid(t, m, Runner.Lane);

        /// The rule before round v4 (Play as Mom keeps it): nothing that hurts within LiveClear in any lane.
        bool FairAllLanes(double t, double m)
        {
            if (Plan.SectionAtTime(t) != Current) return false;
            foreach (var o in Hazards)
            {
                if (o.Resolved) continue;
                if (o.Length > 0 && (o.Lane == Runner.Lane || o.AllLanes || o.Type == HazType.Minibus) && m > o.At - o.RampLen - 8 && m < o.At + o.Length + 6) return false;
                if (!Moves.Harmless(o.Type) && Math.Abs(o.T - t) < LiveClear) return false;
            }
            for (int i = _rowCur; i < Plan.Rows.Count && Plan.Rows[i].T < t + LiveClear; i++)
                if (Math.Abs(Plan.Rows[i].T - t) < LiveClear) return false;
            foreach (var e in Plan.Events) if (t > e.T0 - 1.5 && t < e.T1 + 1.5) return false;
            return true;
        }

        // ---------- the slippers at the kid (live throws, EndlessDirector.Play.cs, and the boss's spoons) ----------
        /// Seconds round a slipper at the kid in which the lane he steps into must be clear.
        public const double LiveSide = 0.6;

        /// Seconds to her next live slipper: Street.LivePer10 of the tier with her on his heels, down to LiveFloor of it when
        /// she is far back (LiveFar).
        double LiveInterval(double now)
        {
            int tier = Street.Tier(Plan.StageAt(now));
            float close = Math.Max(0f, Math.Min(1f, (LiveFar - Gap) / LiveFar));
            double per10 = Street.LivePer10[tier] * (Street.LiveFloor + (1 - Street.LiveFloor) * close);
            return 10.0 / Math.Max(.5, per10);
        }

        /// Fair to throw at the kid's lane landing at t (m metres along): the same plain street all the way, no event round
        /// it, nothing else in his lane (or across the street) within LiveClear, no parked run in his lane and no minibus,
        /// and a lane next to him with nothing to answer within LiveSide and no parked run, to step into.
        bool FairAtKid(double t, double m, int lane)
        {
            if (Plan.SectionAtTime(t) != Current) return false;
            var blocked = new bool[3];
            foreach (var o in Hazards)
            {
                if (o.Resolved) continue;
                if (o.Length > 0 && m > o.At - o.RampLen - 8 && m < o.At + o.Length + 6)
                {
                    if (o.AllLanes || o.Type == HazType.Minibus || o.Lane == lane) return false;
                    blocked[o.Lane] = true; continue;
                }
                if (Moves.Harmless(o.Type)) continue;
                double dt = Math.Abs(o.T - t);
                if (dt < LiveClear && (o.AllLanes || o.Lane == lane)) return false;
                if (dt < LiveSide && !o.AllLanes) blocked[o.Lane] = true;
            }
            for (int i = _rowCur; i < Plan.Rows.Count && Plan.Rows[i].T < t + LiveClear; i++)
            {
                var r = Plan.Rows[i];
                double dt = Math.Abs(r.T - t);
                if (r.Length > 0 && m > r.M - 18 && m < r.M + r.Length + 6)
                {
                    if (r.AllLanes) return false;
                    for (int l = 0; l < 3; l++) if (r.Row.Lanes[l].HasValue) { if (l == lane || r.Row.Lanes[l] == HazType.Minibus) return false; blocked[l] = true; }
                    continue;
                }
                if (dt >= LiveClear) continue;
                if (r.AllLanes) return false;
                for (int l = 0; l < 3; l++)
                {
                    var c = r.Row.Lanes[l];
                    if (!c.HasValue || Moves.Harmless(c.Value)) continue;
                    if (l == lane) return false;
                    if (dt < LiveSide) blocked[l] = true;
                }
            }
            foreach (var e in Plan.Events) if (t > e.T0 - 1.5 && t < e.T1 + 1.5) return false;
            return (lane > 0 && !blocked[lane - 1]) || (lane < 2 && !blocked[lane + 1]);
        }

        // ---------- hazards (EndlessDirector.ResolveCore) ----------
        /// This file's answers at a hazard's arrival: Mom standing ahead, and the street swept from under the pickup's bed.
        bool ChaseResolve(Hazard h, bool inLane)
        {
            if (h.Tag == AheadTag && h == Ahead)
            {
                ResolvedHazards++;
                bool clear = !inLane || Runner.FeetY >= RunRules.OverAll || Grace > 0;
                h.Cleared = clear;
                if (clear)
                {
                    AheadDodges++; Combo++; BestCombo = Math.Max(BestCombo, Combo); ComboIdle = 0;
                    Score += (int)(AheadScore * Multiplier); GainCoins(AheadCoins);
                    Fire("mom_ahead_dodged");
                    return true;
                }
                AheadGrabs++; Hits++; Combo = 0; ComboIdle = 0; BreakChain(); _cleanBest = CleanMetres; _cleanFrom = Distance;
                LossCause = "MomAhead"; Anger = Math.Min(100, Anger + 5);
                Fire("mom_ahead_grab");
                if (Invulnerable) return true;
                if (Shields > 0) { Shields--; ShieldBlocks++; Hits--; Fire("hero_shield"); return true; }
                Gap -= AheadLoss * HitLossMul; Stun = StunBase * Mods.StunMul;
                if (Gap <= 0) { Gap = 0; Caught = true; Fire("caught"); }
                return true;
            }
            if (InPickup && inLane && IsRowCell(h.Type) && !Moves.Span(h.Type) && h.Type != HazType.Spring && h.Type != HazType.Balloon && h.Type != HazType.Ramp && h.Type != HazType.Line)
            {   // up in the bed: Dad's pickup sweeps it aside, and her slippers can't reach a moving truck
                ResolvedHazards++; h.Cleared = true;
                if (h.Type == HazType.Throw) { ThrowsCancelled++; Fire("throw_cancel:" + h.Tag); }
                else { PickupSweeps++; Fire("pickup_sweep:" + h.Type); }
                return true;
            }
            return false;
        }

        // ---------- the skateboard (UseGarageRide) ----------
        void ChaseRideStart(RideKind k)
        {
            if (!SkateRule.IsSkate(k)) return;
            float before = Gap; AddGap(SkateBurst); SkateGained += Gap - before; SkateLeads++;
            Fire("skate_lead:" + (int)Math.Round(Gap - before));
            Say("skate");
        }

        // ---------- #43 ----------
        /// One of Mom's lines from a group (ChaseLines), never one heard again until the rest of the group has been said.
        void Say(string group)
        {
            if (!QuipsOn || Hiding) return;
            if (!_bags.TryGetValue(group, out var bag)) { bag = new ChaseLines.Bag(group); _bags[group] = bag; }
            int n = bag.Next(ChRng);
            if (n < 0) return;
            MomLines++; Fire("momline:" + n);
        }

        /// The calm quip (EndlessDirector.Cast.cs Quip): her new lines by the moment: on his heels, far behind, or any day.
        bool ChaseCalmLine()
        {
            if (!QuipsOn || !ChaseOn) return false;
            float r = ChRng.Value();   // her moment's lines now and then, the everyday ones the rest of the time
            Say(CloseLeft > 0 && r < .6f ? "near" : Gap > 80 && r < .35f ? "far" : "calm");
            return true;
        }

        /// For a capture or a test: Mom cuts through the alley now (false when the street has no room for it here).
        public bool StartAlleyCutNow()
        {
            if (AlleyPhase != 0 || Finished) return false;
            _alleyAt = 0; bool ft = _firstThrow; _firstThrow = true;
            AlleyTick(Clock); _firstThrow = ft || AlleyPhase != 0;
            return AlleyPhase != 0;
        }

        /// For a capture or a test: Dad's pickup comes now (false when there is no free lane for it here).
        public bool StartPickupNow()
        {
            if (PickupPhase != 0 || Finished) return false;
            _pickupAt = 0; PickupTick(Clock);
            return PickupPhase != 0;
        }

        /// For a capture or a test: Um Mohammad joins now.
        public void JoinBossNow()
        {
            StartBoss();
            if (!BossOn || BossJoined) return;
            BossJoined = true; BossLeft = BossTime; _bossThrowAt = Clock + 2.5; _bossLine = BossLineEvery;
            Fire("boss_join"); Say("umm");
        }
    }
}
