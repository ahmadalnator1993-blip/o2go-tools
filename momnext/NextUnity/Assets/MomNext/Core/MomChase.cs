// Play as Mom (Design/04-Roadmap.md step 3): the same seeded street, but the player runs as Mom and the kid is ahead.
// Mom closes in steadily, faster for every clean dodge and every clue (the coins the kid drops); a hit costs her ground.
// She wins by catching the kid before the school gate shuts at Limit seconds. Playful: no hitting, the catch is a hug-and-
// ear-pull cutscene. Deterministic like the rest of the core: the street plan and the speed curve are the endless ones.
using System;

namespace MomNext.Core
{
    /// What the aim reticle over the kid says right now: too far (grey), in range but he can still sidestep (amber),
    /// or lined up (green: a throw now is a sure, perfect hit).
    public enum SlipperAim { TooFar, Chance, Green }

    /// How a throw ended. Dodged is a visible sidestep, never a silent miss (runner study v3, section 5).
    public enum SlipperOutcome { NotThrown, Perfect, Hit, Dodged, TooFar }

    public sealed class MomChase
    {
        public const float StartGap = 30f, Limit = 75f, CloseRate = .12f, PassPull = .35f, CluePull = .2f, HitPush = 3f, MaxGap = 40f;   // 19 Dec: the busier street and the sure first throw had her catching him in 2 s

        /// Mom's slippers (runner study v3, 8f): MaxCharges in her hands, one more every Reload seconds. Any throw with a
        /// slipper in hand flies; past ThrowRange metres it lands short. Auto-aim sends it at the kid's lane: lined up
        /// (same lane, him running straight) it is a sure Perfect hit; otherwise he may sidestep it, the more lanes apart
        /// the likelier. A hit pulls Mom closer; a sidestep lets him gain DodgePush metres. Holding the button throws the
        /// double slipper across his lane and the next one (DoubleCost slippers): in range it cannot be sidestepped.
        public const int MaxCharges = 3, DoubleCost = 2;
        public const float Reload = 1.2f, ThrowRange = 12f;
        public const float SlipperPull = 2.2f, PerfectPull = 3.5f, DoublePull = 3f, DodgePush = 1f;
        /// Chance that he sidesteps a single non-green slipper: same lane but mid-jump or mid-step, one lane off, two lanes off.
        public const float DodgeUnsteady = .25f, DodgeOneLane = .5f, DodgeTwoLanes = .75f;

        public readonly EndlessDirector Run;   // the player's (Mom's) run on the endless street
        public float Gap = StartGap;            // metres to the kid
        public bool Won, Lost;
        public bool Finished => Won || Lost;
        public float Seconds => Run.Real;
        public float SecondsLeft => Math.Max(0, Limit - Run.Real);
        int _resolved, _hits, _coins;
        readonly Rng _rng;

        public int Charges = MaxCharges;        // slippers in her hands
        public float ReloadIn;                  // seconds until the next one is back (0 when her hands are full)
        public int Throws, SlipperHits, Perfects, Dodges, Shorts, Doubles;
        /// The very first throw of the player's first Mom run always lands, wherever the kid is (the forced tutorial).
        public bool FirstThrowSure;

        public bool InRange => Gap <= ThrowRange;
        public bool CanThrow => !Finished && Charges > 0;
        public bool CanDouble => !Finished && Charges >= DoubleCost;
        /// 0..1: how far the next slipper is on its way back (1 when her hands are full).
        public float ReloadFraction => Charges >= MaxCharges ? 1f : 1f - Math.Max(0f, Math.Min(1f, ReloadIn / Reload));

        public MomChase(uint seed)
        {
            Run = new EndlessDirector(seed) { Invulnerable = true, PowersOn = false, MischiefOn = false, ChaseOn = false };   // round v4's chase moments are for the kid's runs
            _rng = new Rng(seed * 2654435761u + 77u);
        }

        /// The reticle's state. kidSteady: he is running straight in his lane (not jumping, sliding or stepping across).
        public SlipperAim Aim(int momLane, int kidLane, bool kidSteady)
        {
            if (!InRange) return SlipperAim.TooFar;
            return momLane == kidLane && kidSteady ? SlipperAim.Green : SlipperAim.Chance;
        }

        /// His chance of sidestepping a single slipper thrown now (0 on green and out of range, where nothing is rolled).
        public float DodgeChance(int momLane, int kidLane, bool kidSteady)
        {
            if (Aim(momLane, kidLane, kidSteady) != SlipperAim.Chance) return 0f;
            int apart = Math.Abs(momLane - kidLane);
            return apart == 0 ? DodgeUnsteady : apart == 1 ? DodgeOneLane : DodgeTwoLanes;
        }

        /// Throws one slipper, or with twin the double slipper (DoubleCost slippers). NotThrown, and nothing changes,
        /// when her hands don't hold enough slippers.
        public SlipperOutcome Throw(int momLane, int kidLane, bool kidSteady, bool twin = false)
        {
            if (twin ? !CanDouble : !CanThrow) return SlipperOutcome.NotThrown;
            bool first = Throws == 0 && FirstThrowSure;
            var aim = Aim(momLane, kidLane, kidSteady);
            float dodge = DodgeChance(momLane, kidLane, kidSteady);
            Spend(twin ? DoubleCost : 1);
            Throws++; if (twin) Doubles++;
            SlipperOutcome o;
            if (first || aim == SlipperAim.Green) o = SlipperOutcome.Perfect;
            else if (aim == SlipperAim.TooFar) o = SlipperOutcome.TooFar;
            else if (twin) o = SlipperOutcome.Hit;          // two lanes covered: nowhere left to sidestep to
            else o = _rng.Value() < dodge ? SlipperOutcome.Dodged : SlipperOutcome.Hit;

            switch (o)
            {
                case SlipperOutcome.Perfect: SlipperHits++; Perfects++; Pull(PerfectPull, "chase_slipper_perfect"); break;
                case SlipperOutcome.Hit: SlipperHits++; Pull(twin ? DoublePull : SlipperPull, "chase_slipper_hit"); break;
                case SlipperOutcome.Dodged: Dodges++; Gap = Math.Min(MaxGap, Gap + DodgePush); Run.Events.Add("chase_slipper_dodge"); break;
                case SlipperOutcome.TooFar: Shorts++; Run.Events.Add("chase_slipper_short"); break;
            }
            return o;
        }

        void Spend(int n)
        {
            bool reloading = Charges < MaxCharges && ReloadIn > 0;
            Charges = Math.Max(0, Charges - n);
            if (!reloading) ReloadIn = Reload;   // the clock starts with the first slipper gone; a running clock keeps going
        }

        void Pull(float metres, string ev)
        {
            Gap -= metres; Run.Events.Add(ev);
            if (Gap <= 0) { Gap = 0; Won = true; Run.Events.Add("chase_won"); }
        }

        /// Seconds of slipper reload without moving the street (Update calls it with the seconds played).
        public void Rearm(float seconds)
        {
            while (seconds > 0 && Charges < MaxCharges)
            {
                if (ReloadIn > seconds) { ReloadIn -= seconds; return; }
                seconds -= ReloadIn; Charges++;
                ReloadIn = Charges < MaxCharges ? Reload : 0f;
            }
            if (Charges >= MaxCharges) ReloadIn = 0f;
        }

        public void Input(Act a) { if (!Finished) Run.Input(a); }

        public void Update(float dt)
        {
            if (Finished) return;
            int t0 = Run.Ticks;
            Run.Update(dt);
            float played = (Run.Ticks - t0) / 120f;
            Rearm(played);
            int hits = Run.Hits - _hits, passes = Run.ResolvedHazards - _resolved - hits, clues = Run.Coins - _coins;
            _hits = Run.Hits; _resolved = Run.ResolvedHazards; _coins = Run.Coins;
            Gap -= CloseRate * played + PassPull * Math.Max(0, passes) + CluePull * Math.Max(0, clues);
            Gap += HitPush * hits;
            Gap = Math.Min(MaxGap, Gap);
            if (Gap <= 0) { Gap = 0; Won = true; Run.Events.Add("chase_won"); }
            else if (Run.Real >= Limit) { Lost = true; Run.Events.Add("chase_lost"); }
        }
    }
}
