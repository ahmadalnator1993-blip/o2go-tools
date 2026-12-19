// The chase cast from the web game, on the endless director's fixed tick: the aunt and the uncle who join Mom for good,
// the street cat that trips her, hiding spots, the tattletale sister, Abu Samir's noisy chips, the wedding dabke, the football
// kicked back at the chasers, Um Mohammad stopping Mom for a chat, Teta's sandal, Dad in a lane (sometimes he hands you
// over), food, pets and the shop upgrades.
//
// The world speed is closed-form (EndlessPlanner.Kinematics), so the web game's speed effects become pulls on the gap meter.
// Per-second rates are the web game's times WebRate (its base regain is 2.4/s against 0.6/s here); one-off jumps are kept.
using System;

namespace MomNext.Core
{
    public sealed partial class EndlessDirector
    {
        public const float WebRate = 0.25f;
        /// Teta's power (Powers.cs): while she follows she holds Mom back, so the gap grows (on top of blocking every knock).
        public const float GrandmaHold = 3f;
        public const float BaseRegain = 1.4f, ChaserSlow = 0.6f * WebRate;        // every extra chaser on her feet: 0.15/s less
        public const float MomDownTime = 1.6f, MomTripGap = 12f, MomDownRate = 9f * WebRate;
        public const float RelativeDownTime = 3f, RelativeBallGap = 20f, MomBallGap = 12f;
        public const float HideTime = 2.8f, HideGap = 35f;
        public const float DanceTime = 2.2f, DanceGap = 8f, DanceRate = 8f * WebRate;
        public const float KissTime = 1.6f, KissGap = 12f, KissRate = 9f * WebRate;
        public const float SisterTime = 13f, SisterRate = 7f * WebRate;   // still drains faster than the (now quicker) regain
        public const float NoisyTime = 6f, NoisyRate = 4f * WebRate;
        public const float NeighbourTime = 3.2f, NeighbourRate = 10f * WebRate;
        public const float DadTime = 6f, DadRate = 18f * WebRate, BetrayAfter = 3f, BetrayGap = 28f;
        public const float CatTripAt = 1.3f, NeighbourAt = 1.0f;                   // seconds into their event
        public const float FoodGap = 4f; public const int FoodOdds = 14;          // one coin in 14 brings a food along
        public const float PillowReturn = 40f;

        // ---------- state (read by the runtime and by the endings) ----------
        public bool AuntJoined, UncleJoined;
        public float AuntDown, UncleDown, MomDown, MomStop;
        public float HideLeft, DanceLeft, KissLeft, SisterLeft, NoisyLeft, DadLeft, BetrayLeft;
        public string HideSpot = "";             // "tank" / "box" while hiding
        public bool Hiding => HideLeft > 0;
        public bool DadHolding => DadLeft > 0;
        public bool InputLocked => HideLeft > 0 && !Finished;
        /// Chasers on their feet behind the kid: Mom plus the relatives who joined and are not knocked down.
        public int ChasersUp => 1 + (AuntJoined && AuntDown <= 0 ? 1 : 0) + (UncleJoined && UncleDown <= 0 ? 1 : 0);
        public bool FoodOn = true, QuipsOn = true;

        public PetKind Pet;
        /// The pet runs in the next lane (the middle one when the kid is on the right).
        public int PetLane => Runner.Lane < 2 ? Runner.Lane + 1 : 1;
        public Upgrades Upg;
        public int Pillows, PillowBlocks;
        public int Hides, Dances, Kisses, Bribes, BallHits, DadGrabs, Betrayals, MomTrips, DadKnocks, ThrowsCancelled, FoodEaten, PetGrabs, RideSaves;

        float _pillowBack, _quip = 4f, _evAge;
        bool _tripDone, _stopDone, _rang, _dabkeHit; double _dabkeT;
        int _rideHp;
        Rng _castRng, _foodRng;
        Rng CastRng => _castRng ??= new Rng(Plan.Seed ^ 0xCA57u);
        Rng FoodRng => _foodRng ??= new Rng(Plan.Seed ^ 0xF00Du);

        /// The shop's upgrades for this run (call before the first tick, after ApplyHero). Daily and ghost runs leave them off.
        public void ApplyUpgrades(Upgrades u)
        {
            Upg = u;
            Excuses += u.ExtraExcuses;
            Pillows = u.Pillows;
            Log.Add("upgrades " + u);
        }

        public void SetPet(PetKind p) { Pet = p; if (p != PetKind.None) Log.Add("pet " + Cast.PetId(p)); }

        // ---------- per tick ----------
        void CastTick(double now)
        {
            if (_dabkeT > 0 && now > _dabkeT + 1e-6) { if (!_dabkeHit) Fire("wedding_ok"); _dabkeT = 0; }

            if (ActiveEvent != null)
            {
                _evAge = (float)(now - _evStart);
                if (ActiveEvent.Kind == EventKind.Cat && !_tripDone && _evAge >= CatTripAt)
                {   // the street cat darts between the kid and Mom: she trips
                    _tripDone = true; MomTrips++;
                    MomDown = Math.Max(MomDown, MomDownTime); AddGap(MomTripGap);
                    Fire("mom_trip:cat");
                }
                if (ActiveEvent.Kind == EventKind.Neighbour && !_stopDone && _evAge >= NeighbourAt)
                {
                    _stopDone = true; MomStop = Math.Max(MomStop, NeighbourTime);
                    Fire("neighbour_stop");
                }
            }

            if (MomDown > 0 && (MomDown -= Tick) <= 0) { MomDown = 0; Fire("mom_up"); }
            if (MomStop > 0 && (MomStop -= Tick) <= 0) { MomStop = 0; Fire("neighbour_end"); }
            if (AuntDown > 0 && (AuntDown -= Tick) <= 0) { AuntDown = 0; Fire("aunt_up"); }
            if (UncleDown > 0 && (UncleDown -= Tick) <= 0) { UncleDown = 0; Fire("uncle_up"); }
            if (DanceLeft > 0 && (DanceLeft -= Tick) <= 0) { DanceLeft = 0; Fire("dance_end"); }
            if (KissLeft > 0 && (KissLeft -= Tick) <= 0) { KissLeft = 0; Fire("kiss_end"); }
            if (NoisyLeft > 0 && (NoisyLeft -= Tick) <= 0) { NoisyLeft = 0; Fire("noisy_end"); }
            if (SisterLeft > 0 && (SisterLeft -= Tick) <= 0) { SisterLeft = 0; Fire("sister_tired"); }
            if (HideLeft > 0 && (HideLeft -= Tick) <= 0)
            {   // Mom walked past sniffing and never looked behind the tank
                HideLeft = 0; HideSpot = ""; AddGap(HideGap);
                Fire("hide_end");
            }
            if (DadLeft > 0)
            {
                if (BetrayLeft > 0)
                {
                    BetrayLeft -= Tick;
                    if (!_rang && BetrayLeft < 0.9f) { _rang = true; Fire("dad_ring"); }
                    if (BetrayLeft <= 0)
                    {   // "Sorry buddy, your mom called!"
                        BetrayLeft = 0; DadLeft = 0; Betrayals++;
                        Anger = Math.Min(100, Anger + 10);
                        Fire("dad_betrayal"); Fire("line:15");
                        if (Lose(BetrayGap, "Betrayal")) return;
                    }
                }
                if (DadLeft > 0 && (DadLeft -= Tick) <= 0) { DadLeft = 0; Fire("dad_leave"); }
            }
            if (_pillowBack > 0 && (_pillowBack -= Tick) <= 0) { _pillowBack = 0; Pillows = Math.Max(Pillows, 1); Fire("pillow_back"); }

            if (QuipsOn && !Hiding && (_quip -= Tick) <= 0)
            {
                _quip = 2.6f + CastRng.Value() * 2.2f;
                Quip();
            }
        }

        /// Shouts from behind: Mom (angrier lines as she boils), and the relatives once they have joined.
        void Quip()
        {
            float r = CastRng.Value(); int pick = CastRng.Range(0, 1000);
            if (MomDown > 0 || MomStop > 0 || TetaStop > 0) return;
            if (AuntJoined && AuntDown <= 0 && r < 0.18f) { Fire("line:10"); return; }
            if (UncleJoined && UncleDown <= 0 && r >= 0.18f && r < 0.32f) { Fire("line:11"); return; }
            var rage = CastLines.RageLines(AngerBand);
            if (rage.Length > 0 && r > 0.55f) { Fire("line:" + rage[pick % rage.Length]); return; }
            int[] calm = { 1, 2, 3, 4, 5, 9 };
            if (!ChaseCalmLine()) Fire("line:" + calm[pick % calm.Length]);   // round v4: dozens of new lines (EndlessDirector.Chase.cs)
        }

        /// The gap's regain and every running pull on it, once per tick (replaces the flat 0.6/s regain).
        void CastGap()
        {
            float up = BaseRegain * Mods.RegainMul - ChaserSlow * (ChasersUp - 1);   // round v4: the hero's speed bar
            if (MomDown > 0) up += MomDownRate;
            if (MomStop > 0 || TetaStop > 0) up += NeighbourRate;   // Um Mohammad's chat, or Teta at her door
            else up -= AngerSlow * AngerBand + Pressure;   // the angrier she is (and the longer the chase), the harder she pushes
            if (DadLeft > 0 && BetrayLeft <= 0) up += DadRate;
            if (Power == PowerKind.Grandma) up += GrandmaHold;   // Teta stands in Mom's way and talks to her: the kid pulls away
            float down = 0;
            if (ExcuseLeft <= 0 && !Hiding)
            {
                if (DanceLeft > 0) down += DanceRate;
                if (KissLeft > 0) down += KissRate;
                if (SisterLeft > 0) down += SisterRate;
                if (NoisyLeft > 0) down += NoisyRate;
                if (MomRage > 0 && MomStop <= 0 && MomDown <= 0) down += RageRate;
                if (SpotterLeft > 0 && TetaStop <= 0 && MomDown <= 0) down += SpotterRate;   // an auntie told her where he is
            }
            if (Invulnerable) down = 0;
            Gap = Math.Min(RunRules.MaxGap, Gap + (up - down) * Tick);
            if (Gap <= 0 && !Invulnerable)
            {
                Gap = 0; Caught = true;
                LossCause = DanceLeft > 0 ? "Dabke" : KissLeft > 0 ? "Kiss" : SisterLeft > 0 ? "Sister" : NoisyLeft > 0 ? "Noisy" : LossCause;
                Fire("caught");
            }
        }

        void AddGap(float g) => Gap = Math.Min(RunRules.MaxGap, Gap + g);

        /// A one-off loss from the cast. True when it ends the run.
        bool Lose(float g, string cause)
        {
            if (Invulnerable) return false;
            Gap -= g;
            if (Gap > 0) return false;
            Gap = 0; Caught = true; LossCause = cause; Fire("caught");
            return true;
        }

        // ---------- events ----------
        void CastStart(PlannedEvent e)
        {
            _tripDone = _stopDone = false; _evAge = 0;
            switch (e.Kind)
            {
                case EventKind.Aunt:
                    if (!AuntJoined) { AuntJoined = true; Fire("aunt_join"); Fire("line:10"); }
                    break;
                case EventKind.Uncle:
                    if (!UncleJoined) { UncleJoined = true; Fire("uncle_join"); Fire("line:11"); }
                    break;
                case EventKind.Sister:
                    SisterLeft = SisterTime; Fire("line:13");
                    break;
                case EventKind.Chips:
                    Fire("line:16");
                    break;
                case EventKind.Teta:
                    Fire("line:12");
                    break;
                case EventKind.TetaHouse:
                    TetaHouseStart();   // Mom stops at Teta's door (EndlessDirector.Play.cs)
                    break;
                case EventKind.Dad:
                    Fire("dad_wait:" + e.Lane);
                    break;
                case EventKind.Hide:
                    Fire("hide_spot:" + (e.HideKind == 0 ? "tank" : "box") + ":" + e.Lane);
                    break;
                case EventKind.Football:
                    Fire("ball_coming:" + e.Lane);
                    break;
                case EventKind.Wedding:
                    Fire("wedding_free:" + e.Lane); Fire("line:17");
                    break;
            }
        }

        // ---------- hazards ----------
        static bool IsRowCell(HazType t)
            => t != HazType.Pickup && t != HazType.Ride && t != HazType.Puddle && t != HazType.Power && t != HazType.Bell && t != HazType.Food;

        /// The cast's part of Resolve. True when the hazard is fully handled here.
        bool CastResolve(Hazard h, bool inLane, bool magnet)
        {
            if (Hiding)
            {   // nothing reaches the kid behind the tank, and nothing is picked up either
                if (IsRowCell(h.Type))
                {
                    ResolvedHazards++; h.Cleared = true;
                    if (h.Type == HazType.Throw) { ThrowsCancelled++; Fire("throw_cancel:" + h.Tag); }
                }
                return true;
            }
            switch (h.Type)
            {
                case HazType.Food:
                    {
                        bool reach = Upg.FoodReach > 0 && Math.Abs(Runner.X - RunRules.LaneX(h.Lane)) < Upg.FoodReach;
                        bool ride = Ride != RideKind.None && Math.Abs(Runner.X - RunRules.LaneX(h.Lane)) < 2.9f;
                        // the noisy chips only when the kid runs into the bag (never pulled in by a power or a ride)
                        if (inLane || (h.Tag != "chips" && (magnet || reach || ride))) Eat(h.Tag, false);
                        else if (Pet != PetKind.None && h.Lane == PetLane) Eat(h.Tag, true);
                        return true;
                    }
                case HazType.Hide:
                    ResolvedHazards++; h.Cleared = true;
                    if (inLane)
                    {
                        if (Ride != RideKind.None) EndRide(false);
                        HideLeft = HideTime; HideSpot = h.Tag; Stun = 0; Hides++;
                        Buffer.Clear();   // a buffered move is dropped, not done on the way out
                        Fire("hide:" + h.Tag);
                    }
                    return true;
                case HazType.Dad:
                    ResolvedHazards++; h.Cleared = true;
                    if (inLane)
                    {   // "Come on, run with me!"
                        DadLeft = DadTime + Upg.DadSeconds; DadGrabs++; Stun = 0; _rang = false;
                        BetrayLeft = ActiveEvent != null && ActiveEvent.Kind == EventKind.Dad && !ActiveEvent.DadHelps ? BetrayAfter : 0;
                        if (Ride != RideKind.None) EndRide(false);
                        Fire("dad_grab"); Fire("line:14");
                    }
                    else Fire("dad_missed");
                    return true;
                case HazType.Ball:
                    ResolvedHazards++; h.Cleared = true;
                    if (inLane) KickBall(); else Fire("ball_missed");
                    return true;
                case HazType.Throw:
                    if (ThrowStopped(h))
                    {
                        ResolvedHazards++; h.Cleared = true; ThrowsCancelled++;
                        Fire("throw_cancel:" + h.Tag);
                        return true;
                    }
                    return false;
            }
            return false;
        }

        /// A throw never arrives when its thrower is on the ground or busy, or while Dad runs with the kid.
        public bool ThrowStopped(Hazard h)
        {
            string who = Cast.Thrower(h.Tag);
            if (who == "sandal") return false;
            if (DadLeft > 0) return true;
            if (who == "aunt") return AuntDown > 0;
            if (who == "uncle") return UncleDown > 0;
            if (who == "mom" || who == "storm") return MomDown > 0 || MomStop > 0 || TetaStop > 0 || ExcuseLeft > 0;
            return false;
        }

        void KickBall()
        {   // the ball flies back over the kid's head at the nearest chaser: the uncle, then the aunt, then Mom
            BallHits++;
            if (UncleJoined && UncleDown <= 0) { UncleDown = RelativeDownTime; AddGap(RelativeBallGap); Fire("ball_hit:uncle"); }
            else if (AuntJoined && AuntDown <= 0) { AuntDown = RelativeDownTime; AddGap(RelativeBallGap); Fire("ball_hit:aunt"); }
            else { MomDown = Math.Max(MomDown, MomDownTime); AddGap(MomBallGap); Fire("ball_hit:mom"); }
        }

        void Eat(string food, bool byPet)
        {
            int pts = (int)Math.Round(Cast.FoodPoints(food) * Upg.FoodMul);
            if (byPet) { Score += pts; PetGrabs++; Fire("pet_grab:" + food); }
            else { Score += (int)(pts * Multiplier); AddGap(FoodGap); Fire("food:" + food); }
            GainCoins(Math.Max(1, pts / Cast.FoodCoinDiv));
            FoodEaten++; if (!byPet) _lastFoodAt = Clock;   // a cat may follow the smell (EndlessDirector.Play.cs)
            if (SisterLeft > 0) { SisterLeft = 0; Bribes++; Fire("sister_bribe:" + food); }
            if (food == "chips" && !byPet) { NoisyLeft = NoisyTime; Fire("noisy"); }
        }

        /// A coin the kid did not reach: the pet takes it when it runs in that lane.
        void PetCoin(Hazard h)
        {
            if (Pet == PetKind.None || h.Lane != PetLane) return;
            GainCoins(1); PetGrabs++; Fire("pet_grab:coin");
        }

        /// One coin in FoodOdds brings a food a metre further on (its own random numbers, so the coins never change).
        void StreetFood(PlannedPickup p)
        {
            uint r = FoodRng.Next();
            if (!FoodOn || r % FoodOdds != 0) return;
            double m = p.M + 1.2;
            if (RowNear(m, 1.5)) return;
            string food = Cast.Foods[(int)((r >> 8) % (uint)Cast.Foods.Length)];
            if (food == "chips") food = "kaak";   // chips only come from Abu Samir
            double t = p.T + 1.2 / Math.Max(1, Plan.Kin.Speed(p.T));
            Hazards.Add(new Hazard { Id = _nextId++, Type = HazType.Food, Lane = p.Lane, T = t, At = m, Dist = (float)(m - Distance), Lit = Blackout, Tag = food });
        }

        void DabkeResolved(Hazard h, bool clear)
        {
            if (Math.Abs(h.T - _dabkeT) > 1e-9) { _dabkeT = h.T; _dabkeHit = false; }
            if (!clear) _dabkeHit = true;
        }

        /// The cast's own answer to a hit (after shields): true when it replaces the stumble.
        bool CastHit(Hazard h)
        {
            if (h.Type == HazType.Throw && h.Tag == "sandal")
            {   // Teta catches you: kisses instead of a stumble
                KissLeft = KissTime; Kisses++; Fire("kiss"); Fire("line:12");
                Lose(KissGap, "Kiss");
                return true;
            }
            if (h.Type == HazType.Throw && Pillows > 0)
            {
                Pillows--; PillowBlocks++; Hits--; Fire("pillow_block");
                if (Upg.PillowReturns && _pillowBack <= 0) _pillowBack = PillowReturn;
                return true;
            }
            if (h.Type == HazType.Dabke)
            {   // pulled into the line: a couple of seconds of dancing while Mom closes in
                DanceLeft = DanceTime; Dances++; Fire("dabke");
                Lose(DanceGap, "Dabke");
                return true;
            }
            return false;
        }

        /// Ride upgrade level 3+: the ride takes one knock and carries on.
        bool RideHolds()
        {
            if (_rideHp <= 0) return false;
            _rideHp--; RideSaves++; Hits--; Fire("ride_hp");
            return true;
        }
    }
}
