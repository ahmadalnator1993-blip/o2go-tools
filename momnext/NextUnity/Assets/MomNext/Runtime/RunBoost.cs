using MomNext.Core;

namespace MomNext
{
    /// One-run rewards bought with a rewarded ad (RewardPlacements): a super run with every shop upgrade at the top level,
    /// a locked hero or a pet to try for one run. Each is used by the next normal endless run (daily routes and challenge
    /// codes stay equal rules) and then gone. They go into the run's recording like the real upgrades, hero and pet, so the
    /// replay matches. Static, so they survive the scene reload that starts a run from the heroes screen.
    public static class RunBoost
    {
        public static bool SuperRun;
        public static string TrialHero, TrialPet;

        public static HeroDef TakeTrialHero()
        {
            var h = HeroCatalog.Find(TrialHero); TrialHero = null; return h;
        }

        public static PetKind TakeTrialPet()
        {
            var p = Cast.ParsePet(TrialPet ?? ""); TrialPet = null; return p;
        }

        public static bool TakeSuperRun() { bool b = SuperRun; SuperRun = false; return b; }

        /// Every shop upgrade at its top level, for the super run.
        public static Upgrades Max()
        {
            var u = new Upgrades();
            for (int i = 0; i < Upgrades.Ids.Length; i++) u[i] = Upgrades.Max;
            return u;
        }
    }
}
