// Run rules for the Unity port, adapted from the measured web game (Reference/assets/index.html: LX 1815, JUMP 2183, reset 2213, update 3338).
// The brief's UnityStarter/RunRules.cs was not in the package, so this file is written from Design/01-Port.md. Pure C#, no engine types.
using System;

namespace MomNext.Core
{
    public enum Act { None, Left, Right, Jump, Slide }

    public static class RunRules
    {
        public static readonly float[] Lanes = { -1.9f, 0f, 1.9f };
        public const float StartSpeed = 11f;        // m/s, stage one
        public const float Accel = 0.22f;           // m/s per second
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
        public const float HitGapLoss = 18f;        // gap lost per collision outside training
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
        public Hero HeroId;
        public float Cooldown;
        float launchY;
        public int Lane = 1;
        public float X;                 // world x, eases towards the lane
        public float JumpT = -1;        // <0 grounded
        public float DropT = -1;        // fast drop in progress
        public float SlideT = -1;       // <0 not sliding
        public float Y;
        public bool Airborne => JumpT >= 0;
        public bool Sliding => SlideT >= 0;
        public int LaneChanges, Jumps, Slides;

        public RunnerSim() { X = RunRules.LaneX(Lane); }

        public bool CanDo(Act a)
        {
            switch (a)
            {
                case Act.Left: return Lane > 0;
                case Act.Right: return Lane < 2;
                case Act.Jump: return !Airborne || (HeroId == Hero.Tala && Cooldown <= 0 && DropT < 0);
                case Act.Slide: return !Sliding;
                default: return false;
            }
        }

        public void Do(Act a)
        {
            switch (a)
            {
                case Act.Left: Lane--; LaneChanges++; break;
                case Act.Right: Lane++; LaneChanges++; break;
                case Act.Jump:
                    if (!CanDo(a)) return;
                    launchY = Airborne ? Y : 0;
                    if (Airborne) Cooldown = 15;
                    JumpT = 0; SlideT = -1; Jumps++; break;
                case Act.Slide:
                    if (Airborne) { DropT = 0; }   // fast drop, then slide on landing
                    SlideT = 0; Slides++; break;
            }
        }

        public void Step(float dt)
        {
            Cooldown = Math.Max(0, Cooldown - dt);
            float target = RunRules.LaneX(Lane);
            float k = Math.Min(1f, dt / (RunRules.LaneChangeTime * (HeroId == Hero.Karam ? .8f : 1f) / 3f));
            X += (target - X) * k;
            if (Math.Abs(target - X) < 0.01f) X = target;
            if (Airborne)
            {
                if (DropT >= 0)
                {
                    float y0 = Height();
                    DropT += dt;
                    Y = Math.Max(0, y0 * (1 - DropT / RunRules.FastDropTime));
                    if (DropT >= RunRules.FastDropTime) { JumpT = -1; DropT = -1; Y = 0; }
                }
                else
                {
                    JumpT += dt; Y = Height();
                    if (JumpT >= RunRules.JumpTime * (HeroId == Hero.Lulu ? 1.2f : 1f)) { JumpT = -1; Y = 0; }
                }
            }
            if (Sliding && !Airborne)
            {
                SlideT += dt;
                if (SlideT >= RunRules.SlideTime * (HeroId == Hero.Lulu ? 1.2f : 1f)) SlideT = -1;
            }
        }

        float Height()
        {
            float t = JumpT / RunRules.JumpTime;
            float arc = RunRules.JumpY(JumpT) * (HeroId == Hero.Laith ? 1.18f : 1f);
            if (HeroId == Hero.Lulu) arc = RunRules.JumpY(JumpT / 1.2f);
            return Math.Min(1.6f * RunRules.JumpHeight, arc + launchY * Math.Max(0, 1-t));
        }
        public float HeadY => Sliding && !Airborne ? 0.7f : Y + 1.3f;
        public float FeetY => Y;
    }
}
