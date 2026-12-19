// The second chance in endless (ported from the web game's offerRevive / doRevive). The director only knows the rule:
// a caught run may be revived once (SorryRevive.PerRun, «بوس إيد أمك»); how it is paid for (sweets, a free revive from
// Mom's mood wheel or one rewarded ad) is the presentation's business. A revive is recorded with its tick so ghosts and replays repeat it exactly.
using System;
using System.Globalization;

namespace MomNext.Core
{
    public sealed partial class EndlessDirector
    {
        /// Revives used this run, and the seconds left in which nothing can hit the kid.
        public int Revives;
        public float Grace;

        /// Campaign stages allow one revive with three seconds of protection (GameConfig.ReviveShieldSeconds).
        public int MaxRevives = SorryRevive.PerRun; public float ReviveGrace = ReviveRules.Grace;
        public bool CanRevive => Caught && Revives < MaxRevives;

        /// Sweets the revive costs: one, two after a long run, never more (SorryRevive.Price).
        public int ReviveCost => SorryRevive.Price(DistanceMetres);

        /// Brings a caught run back: Mom pushed back to ReviveRules.Gap, the stumble forgiven, the obstacles in the next
        /// ReviveRules.ClearAhead metres taken away, and ReviveRules.Grace seconds in which nothing can hit.
        /// Coins, powers and rides ahead stay. Returns false (and changes nothing) when the run can't be revived.
        public bool Revive()
        {
            if (!CanRevive) return false;
            Caught = false; Revives++;
            Gap = Math.Max(Gap, ReviveRules.Gap); Stun = 0; Grace = ReviveGrace;
            Combo = 0; ComboIdle = 0;
            _accum = 0;   // the time spent on the offer is not run time
            int cleared = 0;
            for (int i = Hazards.Count - 1; i >= 0; i--)
            {
                var h = Hazards[i];
                if (h.Resolved || !Blocking(h.Type) || h.At - Distance > ReviveRules.ClearAhead) continue;
                Hazards.RemoveAt(i); _warned.Remove(h.Id); cleared++;
            }
            Recording?.AddRevive(Ticks);
            Log.Add(string.Format(CultureInfo.InvariantCulture, "revive {0} at {1:0.000} cleared {2}", Revives, Real, cleared));
            Fire("revive:" + Revives);
            return true;
        }

        /// Free second chances taken this run (Feel.cs DailyChance, once a calendar day; the presentation keeps the day).
        public int DailyChances;

        /// «فرصة اليوم ببلاش»: undoes the catch like Revive, on top of the run's own revive, which stays to be had later.
        /// Recorded like any revive, so the replays and ghosts repeat it. False (and nothing changed) when not caught.
        public bool ReviveDaily()
        {
            if (!Caught) return false;
            MaxRevives++;
            if (!Revive()) { MaxRevives--; return false; }
            DailyChances++;
            Fire("revive_daily");
            return true;
        }

        /// Everything that can cost the kid gap; coins, powers, rides and doorbells are kept. A roof gap is part of the
        /// street itself (the grace carries the kid over it), so it stays too.
        static bool Blocking(HazType t) => t != HazType.Pickup && t != HazType.Power && t != HazType.Ride && t != HazType.Bell && t != HazType.RoofGap;
    }
}
