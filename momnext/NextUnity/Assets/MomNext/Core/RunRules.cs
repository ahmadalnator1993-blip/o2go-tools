// Run rules for the Unity port, adapted from the measured web game (Reference/assets/index.html: LX 1815, JUMP 2183, reset 2213, update 3338).
// The brief's UnityStarter/RunRules.cs was not in the package, so this file is written from Design/01-Port.md. Pure C#, no engine types.
using System;

namespace MomNext.Core
{
    public enum Act { None, Left, Right, Jump, Slide, Excuse }

    public static class RunRules
    {
        public static readonly float[] Lanes = { -1.9f, 0f, 1.9f };
        public const float StartSpeed = 13f;        // m/s, stage one (runners open fast: the first seconds must already feel quick)
        public const float Accel = 0.17f;           // m/s per second (top speed after ~76 s)
        public const float MaxSpeed = 26f;
        public const float StartGap = 70f;          // Mom distance meter, out of MaxGap
        public const float MaxGap = 100f;
        public const float JumpTime = 0.66f;        // s in the air
        public const float JumpHeight = 1.35f;      // m apex
        public const float SlideTime = 0.75f;
        public const float FastDropTime = 0.13f;    // swipe down in the air lands within this
        public const float LaneChangeTime = 0.16f;  // time to reach the adjacent lane centre
        public const float InputBuffer = 0.12f;     // 120 ms
        public const float BoxClear = 0.55f;        // feet must be above this to clear an amber box
        public const float RugClear = 0.9f;         // head must be below this to pass under a plum rug
        public const float HitGapLoss = 30f;        // gap lost per collision outside training: two quick knocks and Mom has him
        public const float ComboIdle = 3f;

        public static float LaneX(int lane) => Lanes[Math.Max(0, Math.Min(2, lane))];
        public static float Speed(float runSeconds) => Math.Min(MaxSpeed, StartSpeed + Accel * Math.Max(0, runSeconds));

        /// Height of the feet at time t into a jump (parabola, apex at the middle).
        public static float JumpY(float t)
        {
            if (t <= 0 || t >= JumpTime) return 0;
            float u = t / JumpTime;
            return 4f * JumpHeight * u * (1 - u);
        }
    }

    /// Deterministic runner state, stepped at a fixed tick so 30/60/90/120 Hz input gives the same result.
    public sealed class RunnerSim
    {
        public int Lane = 1;
        public float X;                 // world x, eases towards the lane
        public float JumpT = -1;        // <0 grounded
        public float DropT = -1;        // fast drop in progress
        public float SlideT = -1;       // <0 not sliding
        public float Y;
        public bool Airborne => JumpT >= 0;
        public bool Sliding => SlideT >= 0;
        public int LaneChanges, Jumps, Slides, DoubleJumps;

        // the runner's own numbers: the classic kid uses RunRules; a hero changes them through HeroMods.ApplyTo
        public float JumpHeightM = RunRules.JumpHeight, JumpTimeS = RunRules.JumpTime, SlideTimeS = RunRules.SlideTime, LaneTimeS = RunRules.LaneChangeTime;
        /// Tala: a second jump while airborne, at most this often (seconds of play); 0 = none.
        public float DoubleJumpCooldown;
        public const float DoubleJumpPeakCap = 1.6f;    // a double jump never goes above 1.6x the normal peak
        float _djSince = 1e6f; bool _djLanded = true;
        float _y0;                                       // height the current jump started from (a double jump starts in the air)
        public bool DoubleJumpReady => DoubleJumpCooldown > 0 && _djLanded && _djSince >= DoubleJumpCooldown;
        public float DoubleJumpFraction => DoubleJumpCooldown <= 0 ? 0 : DoubleJumpReady ? 1 : _djLanded ? Math.Min(1, _djSince / DoubleJumpCooldown) : Math.Min(.99f, _djSince / DoubleJumpCooldown);
        /// The lane the runner last left and the seconds since (near misses).
        public int FromLane = -1; public float SinceLane = 1e6f;

        public RunnerSim() { X = RunRules.LaneX(Lane); }

        public bool CanDo(Act a)
        {
            switch (a)
            {
                case Act.Left: return Lane > 0;
                case Act.Right: return Lane < 2;
                case Act.Jump: return !Airborne || (DoubleJumpReady && DropT < 0);
                case Act.Slide: return !Sliding;
                default: return false;
            }
        }

        public void Do(Act a)
        {
            switch (a)
            {
                case Act.Left: FromLane = Lane; SinceLane = 0; Lane--; LaneChanges++; break;
                case Act.Right: FromLane = Lane; SinceLane = 0; Lane++; LaneChanges++; break;
                case Act.Jump:
                    if (Airborne) { _y0 = Y; JumpT = 0; DoubleJumps++; _djLanded = false; _djSince = 0; }
                    else { _y0 = 0; JumpT = 0; Jumps++; }
                    SlideT = -1; break;
                case Act.Slide:
                    if (Airborne) { DropT = 0; }   // fast drop, then slide on landing
                    SlideT = 0; Slides++; break;
            }
        }

        /// Feet height t seconds into the current jump: a parabola from the take-off height down to the ground.
        public float JumpYAt(float t)
        {
            if (t <= 0) return _y0;
            if (t >= JumpTimeS) return 0;
            float u = t / JumpTimeS;
            float h = JumpHeightM;
            if (_y0 > 0)
            {   // double jump: keep the peak under the cap
                float cap = DoubleJumpPeakCap * JumpHeightM;
                for (int i = 0; i < 40 && Peak(_y0, h) > cap; i++) h *= .95f;
            }
            return _y0 * (1 - u) + 4f * h * u * (1 - u);
        }

        public static float Peak(float y0, float h)
        {
            float u = Math.Max(0, Math.Min(1, (1 - y0 / (4 * h)) / 2));
            return y0 * (1 - u) + 4 * h * u * (1 - u);
        }

        public void Step(float dt)
        {
            float target = RunRules.LaneX(Lane);
            float k = Math.Min(1f, dt / (LaneTimeS / 3f));
            X += (target - X) * k;
            if (Math.Abs(target - X) < 0.01f) X = target;
            SinceLane += dt; _djSince += dt;
            if (Airborne)
            {
                if (DropT >= 0)
                {
                    float y0 = JumpYAt(JumpT);
                    DropT += dt;
                    Y = Math.Max(0, y0 * (1 - DropT / RunRules.FastDropTime));
                    if (DropT >= RunRules.FastDropTime) { JumpT = -1; DropT = -1; Y = 0; _djLanded = true; }
                }
                else
                {
                    JumpT += dt; Y = JumpYAt(JumpT);
                    if (JumpT >= JumpTimeS) { JumpT = -1; Y = 0; _djLanded = true; }
                }
            }
            if (Sliding && !Airborne)
            {
                SlideT += dt;
                if (SlideT >= SlideTimeS) SlideT = -1;
            }
        }

        public float HeadY => Sliding && !Airborne ? 0.7f : Y + 1.3f;
        public float FeetY => Y;
    }
}
