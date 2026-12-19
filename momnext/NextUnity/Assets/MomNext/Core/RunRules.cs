// Run rules for the Unity port, adapted from the measured web game (Reference/assets/index.html: LX 1815, JUMP 2183, reset 2213, update 3338).
// The brief's UnityStarter/RunRules.cs was not in the package, so this file is written from Design/01-Port.md. Pure C#, no engine types.
using System;

namespace MomNext.Core
{
    public enum Act { None, Left, Right, Jump, Slide, Excuse, Chat, Hero, Kaak }   // Hero: the hero's once-per-run button power (round v4); Kaak: a ka'ek tossed to Mom (round v5)

    public static class RunRules
    {
        public static readonly float[] Lanes = { -1.9f, 0f, 1.9f };
        public const float StartSpeed = 13f;        // m/s, stage one (runners open fast: the first seconds must already feel quick)
        public const float Accel = 0.17f;           // m/s per second (top speed after ~76 s)
        public const float DemoMaxSpeed = 26f;      // the Hara demo's own curve tops out here
        /// The street never goes faster than this anywhere (runner study v3 d: the stage ceiling); WeeklyLadder checks it.
        public const float MaxSpeed = 31f;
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
        public const float HitGapLoss = 36f;        // gap lost per collision outside training: two quick knocks and Mom has him
        public const float ComboIdle = 3f;
        // ---- the upper level (Ahmad 18 Dec): parked cars, plank ramps, washing lines to hang from, balloons ----
        public const float Gravity = 24.8f;         // m/s/s, the jump's own (8 h / T^2): stepping off a car roof falls like a jump's end
        public const float StepUp = 0.35f;          // the feet can be this far under a car's top and still step onto it
        public const float CarFrontClear = 0.45f;   // feet above this at a parked car's front bumper: up onto the bonnet, else a knock
        public const float LineReach = 1.55f;       // hands above the feet: the kid grabs a washing line his hands reach
        public const float BalloonY = 3.4f;         // feet height while the balloons hold him up
        public const float BalloonTime = 3.2f;      // seconds up there
        public const float OverAll = 2.4f;          // feet above this clear anything on the street
        public const float OverBlock = 1.15f;       // feet above this, hanging or floating, pass over carts and stalls
        // ---- the kid's new verbs (Ahmad 19 Dec: «دبل جمب»; runner study v4 items 12-18, Core/EndlessDirector.Moves.cs) ----
        /// A second jump in the air, once per landing: from the street it gets the feet up to about this height, enough to
        /// step onto a bus roof (Upper.BusTop) and still under OverAll, so a double jump never clears a cart or a slipper.
        public const float AirJumpPeak = 2.3f;
        /// No air move in the last moments of a jump: a swipe that early is kept by the buffer and jumps again on landing.
        public const float AirLate = 0.15f;
        /// A flip in the air (a swipe up once the air jump is spent) takes this long; landing in its last FlipGrace still counts.
        public const float FlipTime = 0.42f, FlipGrace = 0.1f;
        /// Feet height while running along a house wall, and the longest a wall run lasts.
        public const float WallY = 1.6f, WallMax = 1.4f;

        public static float LaneX(int lane) => Lanes[Math.Max(0, Math.Min(2, lane))];
        /// The Hara demo's speed curve (the endless and stage curves are Kinematics, Sections.cs).
        public static float Speed(float runSeconds) => Math.Min(DemoMaxSpeed, StartSpeed + Accel * Math.Max(0, runSeconds));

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
        /// The top of whatever is under the feet (a car's roof, a plank), set by the director each tick; 0 is the street.
        public float Floor;
        /// Hanging from a washing line (feet at HangY) or held up by balloons (FloatLeft seconds left).
        public bool Hanging; public float HangY, FloatLeft;
        public bool Floating => FloatLeft > 0;
        float _vy;
        /// Off the ground in any way: jumping, hanging, floating, or dropping from a roof.
        public bool InAir => Airborne || Hanging || Floating || Y > Floor + 0.05f;
        public int Hangs, Balloons;
        public void Hang(float feet) { Hanging = true; HangY = feet; JumpT = -1; DropT = -1; SlideT = -1; _vy = 0; Hangs++; _airUsed = 0; FlipT = -1; WallLeft = 0; }
        public void Release() { if (!Hanging) return; Hanging = false; _vy = 0; }
        public void Lift(float seconds) { Hanging = false; FloatLeft = seconds; JumpT = -1; DropT = -1; SlideT = -1; _vy = 0; Balloons++; _airUsed = 0; FlipT = -1; WallLeft = 0; }
        public bool Sliding => SlideT >= 0;
        public int LaneChanges, Jumps, Slides, DoubleJumps;

        // ---- the new verbs (all off on a plain RunnerSim: the endless director turns them on) ----
        /// Air jumps allowed per landing (the endless director gives every runner one); AirJumpsDone counts them.
        public int AirJumps, AirJumpsDone; int _airUsed; bool _air;
        public bool AirJumpReady => AirJumps > _airUsed;
        /// The jump in the air right now is the double jump (for the picture's spin).
        public bool AirJumping => _air && Airborne;
        /// Flips in the air: FlipT is the running flip's clock (-1 none); Flips finished, FlipsMissed landed on mid-flip.
        public bool FlipsOn; public float FlipT = -1; public int Flips, FlipsMissed;
        public bool Flipping => FlipT >= 0;
        /// A house wall beside the outer lane: -1 on the left of lane 0, +1 on the right of lane 2, 0 none, with the seconds
        /// of wall left (set by the director every tick). A swipe toward it runs along it at WallY.
        public int WallSide; public float WallTime;
        public float WallLeft; public int WallRuns, WallJumps; int _wallSide;
        public bool WallRunning => WallLeft > 0;
        /// Which side the running wall is on (-1 left, +1 right), for the picture.
        public int WallRunSide => WallRunning ? _wallSide : 0;
        bool AirMove => Airborne && !Floating && DropT < 0 && AirLeft > RunRules.AirLate;
        bool WallOk(int side) => WallSide == side && WallTime > 0.2f && !WallRunning && !Hanging && !Floating && Lane == (side < 0 ? 0 : 2);
        void StartWall(int side)
        {
            _wallSide = side; WallLeft = Math.Min(RunRules.WallMax, WallTime); WallRuns++;
            JumpT = -1; DropT = -1; SlideT = -1; FlipT = -1; _vy = 0; _airUsed = 0;
        }
        void Landed()
        {
            _djLanded = true; _airUsed = 0;
            if (FlipT >= 0) { if (FlipT >= RunRules.FlipTime - RunRules.FlipGrace) Flips++; else FlipsMissed++; FlipT = -1; }
        }

        // the runner's own numbers: the classic kid uses RunRules; a hero changes them through HeroMods.ApplyTo
        public float JumpHeightM = RunRules.JumpHeight, JumpTimeS = RunRules.JumpTime, SlideTimeS = RunRules.SlideTime, LaneTimeS = RunRules.LaneChangeTime;
        /// Tala: a second jump while airborne, at most this often (seconds of play); 0 = none.
        public float DoubleJumpCooldown;
        public const float DoubleJumpPeakCap = 1.6f;    // a double jump never goes above 1.6x the normal peak
        float _djSince = 1e6f; bool _djLanded = true;
        float _y0;                                       // height the current jump started from (a double jump starts in the air)
        /// The current jump's own height and air time, fixed at take-off: a spring pad or the jumping shoes make one jump
        /// higher without changing the runner's numbers (Ahmad 18 Dec: «وين النط العمودي»).
        float _jh, _jt; bool _dbl;
        /// Jumping shoes (PowerKind.Spring): every jump taken while this is above 1 goes this much higher and a bit longer.
        public float JumpBoost = 1f;
        public int Launches;
        float JH => _jt > 0 ? _jh : JumpHeightM;
        float JT => _jt > 0 ? _jt : JumpTimeS;
        void TakeOff() { _jh = JumpHeightM * JumpBoost; _jt = JumpTimeS * (JumpBoost > 1f ? 1f + .45f * (JumpBoost - 1f) : 1f); }
        /// A spring pad (the old mattress on the pavement): a jump of h metres that takes t seconds, from where he stands.
        public void Launch(float h, float t)
        {
            Hanging = false; FloatLeft = 0; _y0 = Y; JumpT = 0; DropT = -1; SlideT = -1; _vy = 0; _jh = h; _jt = t; _dbl = false; Launches++;
            _air = false; _airUsed = 0; WallLeft = 0;
        }
        /// Seconds left before this jump comes down to the street (for the bot and the picture).
        public float AirLeft => Airborne ? Math.Max(0, JT - JumpT) : 0;
        public bool DoubleJumpReady => DoubleJumpCooldown > 0 && _djLanded && _djSince >= DoubleJumpCooldown;
        public float DoubleJumpFraction => DoubleJumpCooldown <= 0 ? 0 : DoubleJumpReady ? 1 : _djLanded ? Math.Min(1, _djSince / DoubleJumpCooldown) : Math.Min(.99f, _djSince / DoubleJumpCooldown);
        /// The lane the runner last left and the seconds since (near misses).
        public int FromLane = -1; public float SinceLane = 1e6f;

        public RunnerSim() { X = RunRules.LaneX(Lane); }

        public bool CanDo(Act a)
        {
            switch (a)
            {
                case Act.Left: return Lane > 0 || WallOk(-1);
                case Act.Right: return Lane < 2 || WallOk(1);
                case Act.Jump: return Hanging || WallRunning || (!Floating && (!Airborne || (DoubleJumpReady && DropT < 0) || (AirMove && (AirJumpReady || (FlipsOn && FlipT < 0)))));
                case Act.Slide: return Hanging || Floating || WallRunning || !Sliding;
                default: return false;
            }
        }

        public void Do(Act a)
        {
            switch (a)
            {
                case Act.Left:
                    if (Lane == 0) { if (WallOk(-1)) StartWall(-1); break; }   // into the wall: run along it
                    if (WallRunning) { WallLeft = 0; _vy = 1f; }                  // off the wall, sideways
                    FromLane = Lane; SinceLane = 0; Lane--; LaneChanges++; break;
                case Act.Right:
                    if (Lane == 2) { if (WallOk(1)) StartWall(1); break; }
                    if (WallRunning) { WallLeft = 0; _vy = 1f; }
                    FromLane = Lane; SinceLane = 0; Lane++; LaneChanges++; break;
                case Act.Jump:
                {
                    bool air = Airborne && AirMove && AirJumpReady, tala = Airborne && DoubleJumpReady && DropT < 0;   // read before the take-off changes the jump
                    if (Airborne && !air && !tala)
                    {   // the air jump is spent: a flip, the jump itself goes on as it was
                        if (FlipsOn && FlipT < 0) FlipT = 0;
                        break;
                    }
                    TakeOff(); _dbl = false; _air = false;
                    if (WallRunning) { WallLeft = 0; _y0 = Y; JumpT = 0; Jumps++; WallJumps++; }   // kick off the wall
                    else if (Hanging) { Hanging = false; _y0 = Y; JumpT = 0; Jumps++; }   // let go of the line with a hop
                    else if (air)
                    {   // everyone's double jump: up to about AirJumpPeak from the street, a little hop above a roof jump
                        _y0 = Y; JumpT = 0; _air = true; _airUsed++; AirJumpsDone++; FlipT = -1;
                        float cap = Math.Max(RunRules.AirJumpPeak, _y0 + 0.3f), h = _jh * 1.6f;
                        for (int i = 0; i < 80 && Peak(_y0, h) > cap; i++) h *= .95f;
                        _jh = h;
                    }
                    else if (tala) { _y0 = Y; JumpT = 0; _dbl = true; DoubleJumps++; _djLanded = false; _djSince = 0; }
                    else { _y0 = Y; JumpT = 0; Jumps++; }   // from the street (0) or from a car roof
                    _vy = 0; SlideT = -1; break;
                }
                case Act.Slide:
                    if (WallRunning) { WallLeft = 0; _vy = 0; break; }   // drop off the wall
                    if (Hanging) { Hanging = false; _vy = 0; break; }   // drop off the line
                    if (Floating) { FloatLeft = 0; _vy = 0; break; }    // let the balloons go
                    if (Airborne) { DropT = 0; }   // fast drop, then slide on landing
                    SlideT = 0; Slides++; break;
            }
        }

        /// Feet height t seconds into the current jump: a parabola from the take-off height down to the ground.
        public float JumpYAt(float t)
        {
            if (t <= 0) return _y0;
            if (t >= JT) return 0;
            float u = t / JT;
            float h = JH;
            if (_y0 > 0 && _dbl)
            {   // double jump: keep the peak under the cap (a jump from a roof or a bus is a normal jump)
                float cap = DoubleJumpPeakCap * JH;
                for (int i = 0; i < 40 && Peak(_y0, h) > cap; i++) h *= .95f;
            }
            return _y0 * (1 - u) + 4f * h * u * (1 - u);
        }

        public static float Peak(float y0, float h)
        {
            float u = Math.Max(0, Math.Min(1, (1 - y0 / (4 * h)) / 2));
            return y0 * (1 - u) + 4 * h * u * (1 - u);
        }

        /// Rain on the shoes (Feel.cs RainGrip): 0 is the dry ease below, unchanged; above 0 a lane change slides a little.
        public float Slip; float _vx;

        public void Step(float dt)
        {
            float target = RunRules.LaneX(Lane);
            if (Slip > 0) RainGrip.Step(ref X, ref _vx, target, dt, Slip);
            else
            {
            _vx = 0;
            float k = Math.Min(1f, dt / (LaneTimeS / 3f));
            X += (target - X) * k;
            if (Math.Abs(target - X) < 0.01f) X = target;
            }
            SinceLane += dt; _djSince += dt;
            if (FlipT >= 0) { FlipT += dt; if (FlipT >= RunRules.FlipTime) { FlipT = -1; Flips++; } }
            if (WallLeft > 0)
            {   // along the wall at WallY; when it runs out he drops off with a little push up
                WallLeft = Math.Max(0, WallLeft - dt);
                Y += (RunRules.WallY - Y) * Math.Min(1f, dt * 16f);
                if (WallLeft <= 0) _vy = 2.5f;
            }
            else if (Hanging) { Y = HangY; }
            else if (FloatLeft > 0)
            {   // the balloons carry him up, hold him, and let him down gently when they go
                FloatLeft = Math.Max(0, FloatLeft - dt);
                Y = Y < RunRules.BalloonY ? Math.Min(RunRules.BalloonY, Y + 7f * dt) : RunRules.BalloonY;
                if (FloatLeft <= 0) _vy = 2f;
            }
            else if (Airborne)
            {
                if (DropT >= 0)
                {
                    float y0 = JumpYAt(JumpT);
                    DropT += dt;
                    Y = Math.Max(Floor, y0 * (1 - DropT / RunRules.FastDropTime));
                    if (DropT >= RunRules.FastDropTime || (Floor > 0 && Y <= Floor)) { JumpT = -1; DropT = -1; Y = Floor; Landed(); }
                }
                else
                {
                    JumpT += dt; Y = JumpYAt(JumpT);
                    if (Floor > 0 && JumpT > JT * 0.5f && Y <= Floor) { JumpT = -1; Y = Floor; Landed(); }   // lands on a roof
                    else if (JumpT >= JT) { JumpT = -1; Y = Math.Max(0, Floor); Landed(); }
                }
            }
            else if (Y > Floor + 1e-4f)
            {   // stepped off a roof or a line: falls like the end of a jump
                _vy -= RunRules.Gravity * dt; Y += _vy * dt;
                if (Y <= Floor) { Y = Floor; _vy = 0; Landed(); }
            }
            else { Y = Floor; _vy = 0; _airUsed = 0; }   // on the street, or walking up a plank or a windscreen
            if (Sliding && !Airborne)
            {
                SlideT += dt;
                if (SlideT >= SlideTimeS) SlideT = -1;
            }
        }

        public float HeadY => Sliding && !Airborne ? Y + 0.7f : Y + 1.3f;
        public float FeetY => Y;
    }
}
