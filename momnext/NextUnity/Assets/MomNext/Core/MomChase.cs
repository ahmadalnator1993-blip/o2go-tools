// Play as Mom (Design/04-Roadmap.md step 3): the same seeded street, but the player runs as Mom and the kid is ahead.
// Mom closes in steadily, faster for every clean dodge and every clue (the coins the kid drops); a hit costs her ground.
// She wins by catching the kid before the school gate shuts at Limit seconds. Playful: no hitting, the catch is a hug-and-
// ear-pull cutscene. Deterministic like the rest of the core: the street plan and the speed curve are the endless ones.
using System;

namespace MomNext.Core
{
    public sealed class MomChase
    {
        public const float StartGap = 22f, Limit = 75f, CloseRate = .12f, PassPull = .5f, CluePull = .4f, HitPush = 3f, MaxGap = 32f;
        /// Mom's slipper: thrown from within ThrowRange metres. In the kid's lane it hits, he stumbles and Mom gains
        /// SlipperPull metres; anywhere else it misses. Either way a fresh slipper takes ThrowCooldown seconds.
        public const float ThrowRange = 10f, SlipperPull = 6f, ThrowCooldown = 2.5f;

        public readonly EndlessDirector Run;   // the player's (Mom's) run on the endless street
        public float Gap = StartGap;            // metres to the kid
        public bool Won, Lost;
        public bool Finished => Won || Lost;
        public float Seconds => Run.Real;
        public float SecondsLeft => Math.Max(0, Limit - Run.Real);
        int _resolved, _hits, _coins;
        public float ThrowReadyIn;              // seconds until the next slipper is in her hand
        public int Throws, SlipperHits;
        public bool CanThrow => !Finished && ThrowReadyIn <= 0 && Gap <= ThrowRange;

        /// Throws the slipper; true when it hits (the kid was in Mom's lane). False and nothing changes when she can't throw.
        public bool Throw(bool sameLane)
        {
            if (!CanThrow) return false;
            ThrowReadyIn = ThrowCooldown; Throws++;
            if (!sameLane) { Run.Events.Add("chase_slipper_miss"); return false; }
            SlipperHits++; Gap -= SlipperPull; Run.Events.Add("chase_slipper_hit");
            if (Gap <= 0) { Gap = 0; Won = true; Run.Events.Add("chase_won"); }
            return true;
        }

        public MomChase(uint seed)
        {
            Run = new EndlessDirector(seed) { Invulnerable = true, PowersOn = false, MischiefOn = false };
        }

        public void Input(Act a) { if (!Finished) Run.Input(a); }

        public void Update(float dt)
        {
            if (Finished) return;
            int t0 = Run.Ticks;
            Run.Update(dt);
            float played = (Run.Ticks - t0) / 120f;
            ThrowReadyIn = Math.Max(0, ThrowReadyIn - played);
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
