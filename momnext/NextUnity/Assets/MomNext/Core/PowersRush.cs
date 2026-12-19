// Worker rush5 (Ahmad 19 Dec, picked from the rival-game comparison): two run powers of our own and the numbers the shop shows.
//  - «صندل نوابض» the spring sandals (PowerKind.Spring, the old jumping shoes made into sandals): every jump from the street is
//    a sandal jump, much higher (over a bus roof, over everything in a lane) and a little longer.
//  - «بالون العيد» the Eid balloons (PowerKind.EidBalloon): a bunch of balloons lifts the kid over the rooftops along a sky lane
//    of coins, then lets him down gently on a clear stretch, with a short moment in which nothing can hit him.
//  - the upgrade times: every timed shop upgrade's seconds at each level, so the shop can say "8 s now, 10 s next".
// Pure rules, no engine types; the director uses them in EndlessDirector.Powers2.cs, the pictures are Runtime/HaraGame.Powers2.cs.
using System;
using System.Globalization;

namespace MomNext.Core
{
    /// The spring sandals' jump. Fairness (Fairness.cs): the planner counts a row as reachable after a jump when the gap to it
    /// is at least FairGenerator's act-again window, max(JumpTime, SlideTime) + 0.05 s. The sandal jump is over by then, so
    /// every row the planner counts on is still in reach; and at every moment of a plain jump the sandals' feet are at least
    /// as high, so everything a plain jump clears a sandal jump clears too. Nothing in the street needs a low jump (a rug or a
    /// line is answered by a slide or a grab, never by staying low in the air), so the higher jump never makes a row unfair.
    public static class SandalRules
    {
        /// Apex of a sandal jump from the street: over a bus roof (Upper.BusTop) and over everything in a lane (RunRules.OverAll).
        public const float Height = 2.8f;
        /// Seconds in the air: the planner's own act-again window (a slide's length), never longer.
        public static float AirTime => Math.Max(RunRules.JumpTime, RunRules.SlideTime);
        /// The planner's act-again window (FairGenerator.Survivors: rowGap >= max(JumpTime, SlideTime) + 0.05).
        public static float ActAgain => Math.Max(RunRules.JumpTime, RunRules.SlideTime) + 0.05f;
        /// Seconds the sandals last at a shop level (0..5): one more second a level.
        public static float Seconds(int level) => Powers.Duration(PowerKind.Spring) + 1f * Clamp(level);
        /// The landing's springy squash (0 = none, 1 = deepest) at this many seconds after touching down.
        public const float SquashTime = .22f;
        public static float Squash(float sinceLanding) => sinceLanding < 0 || sinceLanding >= SquashTime ? 0 : (float)Math.Sin(Math.PI * sinceLanding / SquashTime) * (1f - sinceLanding / SquashTime * .5f);

        /// Feet height t seconds into a sandal jump from the street.
        public static float Y(float t)
        {
            if (t <= 0 || t >= AirTime) return 0;
            float u = t / AirTime;
            return 4f * Height * u * (1 - u);
        }

        /// True when at every moment of a plain jump the sandal jump's feet are at least as high.
        public static bool Dominates(float step = 1f / 240f)
        {
            for (float t = 0; t <= RunRules.JumpTime; t += step) if (Y(t) + 1e-4f < RunRules.JumpY(t)) return false;
            return true;
        }

        internal static int Clamp(int level) => Math.Max(0, Math.Min(Economy.UpgradeMax, level));
    }

    /// The Eid balloons' flight: up (a short moment in which nothing can hit him while the balloons lift him clear), along
    /// the sky with coins and Mom falling behind below, then down. The landing is looked at before he comes down: if his lane
    /// has anything to hurt him within the descent and LandSafe after it, the balloons hold him up a little longer (up to
    /// MaxHold seconds) until it is clear; and he cannot be hit while coming down and for LandSafe seconds after.
    public static class SkyRules
    {
        public const float RiseGrace = .45f;      // nothing hits him while the balloons pull him up past the street's things
        public const float Descent = .9f;          // seconds to come down from the sky, eased
        public const float MaxDown = 7.5f;        // metres a second at most on the way down (a roof ending under him included)
        public const float LandSafe = 1.0f;       // nothing hits him for this long after he touches down
        public const float MaxHold = 2.5f;        // the balloons wait at most this long for a clear stretch
        public const float GapPerSecond = 3f;     // Mom keeps running below but loses ground
        public const float CoinGap = 3.5f, CoinLead = 6f;   // the sky lane's coins: one every CoinGap metres from CoinLead ahead
        public const int CoinsPerLane = 6;        // the sky lane weaves to the next lane every six coins
        public const int FlightScore = 100;

        /// Seconds aloft at a shop level (0..5), the descent included.
        public static float Seconds(int level) => Powers.Duration(PowerKind.EidBalloon) + .8f * SandalRules.Clamp(level);

        /// Coming down starts now when the landing lane is clear, or when the balloons have waited as long as they may.
        public static bool Commit(bool laneClear, float held) => laneClear || held >= MaxHold - 1e-4f;

        /// The lane of the sky lane's k-th coin for a flight that started in lane `start`: it stays, swings to the next lane
        /// (towards the middle first, or to the right from the middle), comes back, swings the other way.
        public static int CoinLane(int start, int k)
        {
            int dir = start == 2 ? -1 : 1;
            int[] path = { 0, dir, 0, -dir };
            int lane = start + path[(Math.Max(0, k) / CoinsPerLane) % path.Length];
            return Math.Max(0, Math.Min(2, lane));
        }

        /// Feet height k (0..1) of the way down from `from` to `floor`: eased, so he settles instead of dropping.
        public static float DownY(float from, float floor, float k)
        {
            k = Math.Max(0, Math.Min(1, k));
            float e = 1f - (1f - k) * (1f - k);   // fast at first, gentle at the end
            return from + (floor - from) * e;
        }
    }

    /// The seconds behind every timed shop upgrade, per level 0..5: the shop shows the level's time and the next one's, and
    /// the run uses the very same numbers (EndlessDirector.PowerTime, StartRide, Dad's help).
    public static class UpgradeTimes
    {
        public static readonly string[] Timed = { "magnet", "ride", "dad", "spring", "balloon" };
        public static bool IsTimed(string id) => Array.IndexOf(Timed, id) >= 0;

        public static float Seconds(string id, int level)
        {
            int l = SandalRules.Clamp(level);
            switch (id)
            {
                case "magnet": return EndlessDirector.PowerTime(PowerKind.Shawarma, l);                        // the shawarma pull
                case "ride": return Rides.Seconds(RideKind.Scooter) + new Upgrades { Ride = l }.RideSeconds;   // the scooter's ride
                case "dad": return EndlessDirector.DadTime + new Upgrades { Dad = l }.DadSeconds;               // Dad running beside him
                case "spring": return SandalRules.Seconds(l);
                case "balloon": return SkyRules.Seconds(l);
            }
            return 0;
        }

        /// The time as the shop writes it: "6", "6.9".
        public static string Show(float seconds) => (Math.Round(seconds * 10) / 10).ToString("0.#", CultureInfo.InvariantCulture);

        /// The shop's line for an upgrade at a level: "m_upt" (now and next) or "m_upt_max" at the top, with its numbers;
        /// null for an upgrade that is not timed.
        public static string LineKey(string id, int level, out string now, out string next)
        {
            now = next = null;
            if (!IsTimed(id)) return null;
            now = Show(Seconds(id, level));
            if (level >= Economy.UpgradeMax) return "m_upt_max";
            next = Show(Seconds(id, level + 1));
            return "m_upt";
        }
    }

    /// «باقيلك X م لتسبق فلان» (rush5): during an endless run, the next one on the weekly board still ahead of this run.
    public static class PassLine
    {
        /// The index of the first rival from `beaten` on whose distance is more than `metres`, or -1 when none is left.
        public static int Next(Rival[] rivals, int beaten, int metres)
        {
            if (rivals == null) return -1;
            for (int i = Math.Max(0, beaten); i < rivals.Length; i++) if (rivals[i].Metres > metres) return i;
            return -1;
        }

        /// Metres still to run to pass rival i (at least 1 while he is ahead).
        public static int Left(Rival[] rivals, int i, int metres) => rivals == null || i < 0 || i >= rivals.Length ? 0 : Math.Max(1, rivals[i].Metres - metres);
    }
}
