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

        public readonly EndlessDirector Run;   // the player's (Mom's) run on the endless street
        public float Gap = StartGap;            // metres to the kid
        public bool Won, Lost;
        public bool Finished => Won || Lost;
        public float Seconds => Run.Real;
        public float SecondsLeft => Math.Max(0, Limit - Run.Real);
        int _resolved, _hits, _coins;

        public MomChase(uint seed)
        {
            Run = new EndlessDirector(seed) { PlayingMom = true, Invulnerable = true, PowersOn = false, MischiefOn = false };
        }

        public void Input(Act a) { if (!Finished) Run.Input(a); }

        public void Update(float dt)
        {
            if (Finished) return;
            int t0 = Run.Ticks;
            Run.Update(dt);
            float played = (Run.Ticks - t0) / 120f;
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
