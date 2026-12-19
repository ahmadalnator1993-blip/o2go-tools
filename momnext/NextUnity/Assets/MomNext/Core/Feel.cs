// Round v4 "feel" rules (Ahmad 19 Dec, fifty-list 41 42 44 45 46 47 48): the testable half of the weather that changes play,
// the music that follows Mom, the vibration, the weak-phone mode, the in-play lesson of the first run, the slow-motion replay
// of the knock that lost the run, and the free second chance once a day. The pictures, sounds and buttons are in
// Runtime/HaraGame.Feel2.cs, Weather.cs, RunAudio.cs and QualityTiers.cs; every rule they follow is here.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace MomNext.Core
{
    // ------------------------------------------------------------------ 41: rain makes the street slippery

    /// In the rain the kid's shoes slip: a lane change no longer snaps into the new lane, it slides a little past the lane's
    /// centre and comes back (a damped spring instead of the dry ease). Fair by construction: he still leaves his old lane
    /// almost as fast as on a dry street (MaxLeaveLag), the slide past the centre is short (MaxOvershoot, far from the next
    /// lane's hit zone) and it settles in well under half a second. Dana's rain boots (HeroMods.PuddleImmune) never slip.
    public static class RainGrip
    {
        /// RunnerSim.Slip while it rains (0 is a dry street and the classic ease, unchanged).
        public const float Wet = 1f;
        /// The spring at full slip: damping ratio and angular frequency (per second).
        public const float WetZeta = .5f, WetOmega = 26f;
        public const float DryZeta = 1f, DryOmega = 30f;
        /// Metres past the new lane's centre a wet lane change may slide (the hit zone of a lane is 0.95 m from its centre,
        /// and the next lane's is 1.9 - 0.95 = 0.95 m away, so 0.35 never touches it).
        public const float MaxOvershoot = .35f;
        /// A wet lane change leaves the old lane's hit zone at most this many times later than a dry one.
        public const float MaxLeaveLag = 1.5f;
        /// Seconds within which a wet lane change has settled on its lane (within 2 cm).
        public const float SettleSeconds = .45f;

        public static float SlipFor(bool rain, bool rainBoots) => rain && !rainBoots ? Wet : 0f;

        /// One step of the wet lane ease: x and its speed vx move towards target. slip 0..1.
        public static void Step(ref float x, ref float vx, float target, float dt, float slip)
        {
            float s = Math.Max(0f, Math.Min(1f, slip));
            float zeta = DryZeta + (WetZeta - DryZeta) * s, omega = DryOmega + (WetOmega - DryOmega) * s;
            float a = omega * omega * (target - x) - 2f * zeta * omega * vx;
            vx += a * dt; x += vx * dt;   // semi-implicit Euler, stable at 120 Hz (omega * dt = 0.22)
            if (Math.Abs(target - x) < .01f && Math.Abs(vx) < .08f) { x = target; vx = 0; }
        }
    }

    // ------------------------------------------------------------------ 41: night shortens the view, never below a fair distance

    /// At night (and in a blackout) the fog closes in, so the street ahead is darker and shorter, but every obstacle is in
    /// clear view at least FairSeconds before the kid reaches it at the speed he runs now, plus the camera's distance behind
    /// him. Obstacles keep their glow strip on at night, so inside that radius nothing is hard to read.
    public static class NightView
    {
        public const float FairSeconds = 1.6f;
        public const float CameraBack = 8f;
        /// The scene's daylight fog (HaraSceneBuilder): clear to 55 m, gone at 170 m.
        public const float DayStart = 55f, DayEnd = 170f;
        /// How much of the daylight view is left at full night, and the shortest fade from clear to fog.
        public const float NightShare = .42f, MinFade = 18f;

        /// Clear view in metres from the camera at this speed (m/s).
        public static float FairMetres(float speed) => Math.Max(0f, speed) * FairSeconds + CameraBack;

        /// The fog's start (clear up to here) and end for this much night (0 day .. 1 night; a blackout counts as night).
        public static void Fog(float night, bool blackout, float speed, float dayStart, float dayEnd, out float start, out float end)
        {
            float g = Math.Max(Math.Max(0f, Math.Min(1f, night)), blackout ? 1f : 0f);
            float fair = FairMetres(speed);
            start = dayStart + (fair - dayStart) * g;
            if (start < fair) start = fair;
            end = dayEnd + (dayEnd * NightShare - dayEnd) * g;
            if (end < start + MinFade) end = start + MinFade;
        }
    }

    // ------------------------------------------------------------------ 42: the music follows Mom

    /// How hard the music pushes (0 calm .. 1 she is on him): from Mom's distance, her mood and her rage. It rises quickly
    /// and falls back slowly, so one close call doesn't make the music flicker. RunAudio turns it into the filter on the
    /// track, a bright second copy of the track layered on top, a heartbeat, a little more tempo and volume.
    public static class MusicIntensity
    {
        public const float CalmGap = 60f, CloseGap = 15f;
        public const float RiseRate = 1.6f, FallRate = .35f;

        public static float Target(float gap, int angerBand, bool rage)
        {
            float k = (CalmGap - gap) / (CalmGap - CloseGap);
            k = Math.Max(0f, Math.Min(1f, k));
            k += .06f * Math.Max(0, Math.Min(4, angerBand));
            if (rage) k += .25f;
            return Math.Max(0f, Math.Min(1f, k));
        }

        public static float Approach(float current, float target, float dt)
        {
            float rate = target > current ? RiseRate : FallRate;
            float step = rate * Math.Max(0f, dt);
            return target > current ? Math.Min(target, current + step) : Math.Max(target, current - step);
        }

        /// Low-pass cutoff of the main track: a little muffled when calm, fully open when she is close.
        public static float Cutoff(float k) => 5200f + (22000f - 5200f) * (float)Math.Pow(Clamp(k), .6);
        /// The bright layer's share of the music volume.
        public static float Layer(float k) { float u = Clamp((Clamp(k) - .25f) / .65f); return u * u * (3 - 2 * u) * .55f; }
        public static float Pitch(float k) => 1f + .035f * Clamp(k);
        public static float Volume(float k) => 1f + .15f * Clamp(k);
        /// Heartbeats per second, 0 when she is far.
        public static float BeatRate(float k) => k < .45f ? 0f : 1.6f + 1.4f * Clamp((k - .45f) / .55f);
        static float Clamp(float v) => Math.Max(0f, Math.Min(1f, v));
    }

    // ------------------------------------------------------------------ 44: the vibration

    public enum BuzzKind { Tap, Jump, Land, Hit, Caught, Win }

    /// Every buzz in the game in one place: how long, how strong (1..255 where the phone can do it) and how often. A strong
    /// buzz (a knock, the catch) is never swallowed by a light one; light ones stay quiet while a strong one rings.
    public static class HapticRules
    {
        public static int Millis(BuzzKind k) => k switch { BuzzKind.Jump => 12, BuzzKind.Land => 9, BuzzKind.Hit => 45, BuzzKind.Caught => 90, BuzzKind.Win => 60, _ => 22 };
        public static int Amplitude(BuzzKind k) => k switch { BuzzKind.Jump => 48, BuzzKind.Land => 36, BuzzKind.Hit => 200, BuzzKind.Caught => 255, BuzzKind.Win => 150, _ => 90 };
        public static bool Strong(BuzzKind k) => k == BuzzKind.Hit || k == BuzzKind.Caught || k == BuzzKind.Win;
        /// Shortest gap between two buzzes of the same kind, seconds.
        public static float MinGap(BuzzKind k) => k switch { BuzzKind.Jump => .12f, BuzzKind.Land => .2f, BuzzKind.Tap => .25f, BuzzKind.Hit => .2f, _ => 0f };
        /// The kind a plain duration stands for (the old Buzz(ms) calls of the endings).
        public static BuzzKind ForMillis(int ms) => ms >= 80 ? BuzzKind.Caught : ms >= 40 ? BuzzKind.Win : BuzzKind.Tap;
    }

    /// Decides whether a buzz goes out now. now is real seconds.
    public sealed class HapticGate
    {
        readonly Dictionary<BuzzKind, float> _last = new Dictionary<BuzzKind, float>();
        float _strongUntil = -1;
        public int Sent;

        public bool Allow(BuzzKind k, float now)
        {
            if (!HapticRules.Strong(k) && now < _strongUntil) return false;
            if (_last.TryGetValue(k, out var t) && now - t < HapticRules.MinGap(k)) return false;
            _last[k] = now;
            if (HapticRules.Strong(k)) _strongUntil = now + HapticRules.Millis(k) / 1000f + .06f;
            Sent++;
            return true;
        }
    }

    // ------------------------------------------------------------------ 45: weak phones

    /// The graphics tier a phone starts on (0 low, 1 mid, 2 high) and the weak-phone mode. A phone below these marks starts
    /// in performance mode; the mode can always be switched in the settings, and the run watches the frame rate: a phone
    /// that stays under DropFps for WatchSeconds of running drops one tier (once a session, never past what the player chose).
    public static class PerfRules
    {
        public const string ModeKey = "momnext_perf_mode";   // -1 never chosen, 0 off, 1 on
        public const float DropFps = 42f, WatchSeconds = 6f;

        public static int Detect(int ramMb, int cores, int vramMb, bool desktop, int androidSdk)
        {
            if (desktop) return 2;
            if (ramMb > 0 && ramMb < 3000 || cores > 0 && cores < 6 || androidSdk > 0 && androidSdk < 28) return 0;
            if (ramMb < 6000 || vramMb > 0 && vramMb < 1500) return 1;
            return 2;
        }

        /// Performance mode when the player never chose: on for a phone detected as weak.
        public static bool ModeOn(int saved, int detectedTier) => saved < 0 ? detectedTier == 0 : saved == 1;

        /// What the low tier changes beyond the picture's tier: share of rain drops and street extras kept.
        public static float Extras(bool perfMode, int tier) => perfMode ? .35f : tier == 0 ? .5f : tier == 1 ? .8f : 1f;
    }

    /// Feeds real frame times; Drop() is true once when the run has stayed slow too long.
    public sealed class FrameWatch
    {
        float _slow, _avg = 1f / 60f; bool _fired;
        public float Fps => _avg > 0 ? 1f / _avg : 0;
        public bool Fired => _fired;

        /// dt in real seconds of one frame while running. Returns true on the frame the watch decides to drop a tier.
        public bool Feed(float dt)
        {
            if (_fired || dt <= 0 || dt > .5f) return false;   // a hitch or a pause is not a slow phone
            _avg += (dt - _avg) * .05f;
            if (Fps < PerfRules.DropFps) _slow += dt; else _slow = Math.Max(0, _slow - dt * 2);
            if (_slow < PerfRules.WatchSeconds) return false;
            _fired = true; return true;
        }
    }

    // ------------------------------------------------------------------ 46: the lesson inside the first run

    public enum CoachMove { None, Left, Right, Jump, Slide }

    /// The first run teaches itself, with no explanation screens: in its first Seconds, when something is coming at the kid
    /// that needs a move he hasn't shown yet, a ghost hand draws that swipe on the screen at the right moment (ShowFrom..
    /// ShowUntil seconds before it arrives). The first time each move is shown the street slows (SlowScale) until he swipes.
    /// A move counts as learned after Learn real swipes; when all three are learned, or the time is up, the lesson is over.
    public sealed class Coach
    {
        public const string Key = "momnext_feel_coach";   // 1 once the lesson is over
        public const float Seconds = 30f, ShowFrom = 1.45f, ShowUntil = .3f, SlowScale = .55f;
        public const int Learn = 2;

        readonly int[] _done = new int[5], _shown = new int[5];
        readonly HashSet<int> _told = new HashSet<int>();
        public CoachMove Current { get; private set; }
        public int HazardId { get; private set; } = -1;
        /// True while the current hint is the first of its kind (the presentation slows the street).
        public bool Slow { get; private set; }
        public bool Over { get; private set; }
        public int Hints;

        int Did(CoachMove m) => m == CoachMove.Left || m == CoachMove.Right ? _done[1] + _done[2] : _done[(int)m];
        public bool Learned(CoachMove m) => Did(m) >= Learn;
        public bool AllLearned => Learned(CoachMove.Left) && Learned(CoachMove.Jump) && Learned(CoachMove.Slide);

        /// A real swipe of the player's.
        public void Swiped(Act a)
        {
            var m = a == Act.Left ? CoachMove.Left : a == Act.Right ? CoachMove.Right : a == Act.Jump ? CoachMove.Jump : a == Act.Slide ? CoachMove.Slide : CoachMove.None;
            if (m == CoachMove.None) return;
            _done[(int)m]++;
            if (m == Current) Clear();
        }

        void Clear() { Current = CoachMove.None; HazardId = -1; Slow = false; }

        /// Once a frame: the hint to show now (None for none).
        public CoachMove Update(EndlessDirector d)
        {
            if (Over || d == null) return CoachMove.None;
            if (d.Real >= Seconds || AllLearned || d.Finished) { Over = true; Clear(); return CoachMove.None; }
            float v = Math.Max(1f, d.Speed);
            if (Current != CoachMove.None)
            {   // the hint stays up until he swipes, or the thing has gone past
                var cur = d.Hazards.Find(h => h.Id == HazardId);
                if (cur == null || cur.Resolved || (cur.At - d.Distance) / v < ShowUntil * .5f) Clear();
                else return Current;
            }
            if (d.Runner.InAir || d.Ride != RideKind.None) return CoachMove.None;
            Hazard next = null; float best = 99;
            foreach (var h in d.Hazards)
            {
                if (h.Resolved || Moves.Harmless(h.Type) || _told.Contains(h.Id)) continue;
                if (!h.AllLanes && h.Lane != d.Runner.Lane) continue;
                float t = (float)(h.At - d.Distance) / v;
                if (t < ShowUntil || t > ShowFrom) continue;
                if (t < best) { best = t; next = h; }
            }
            if (next == null) return CoachMove.None;
            var m = MoveFor(next, d);
            if (m == CoachMove.None || Learned(m)) return CoachMove.None;
            _told.Add(next.Id);
            Current = m; HazardId = next.Id; Hints++;
            int k = m == CoachMove.Right ? 1 : (int)m;
            Slow = _shown[k]++ == 0;
            return m;
        }

        /// The swipe that answers this hazard: jump, slide, or the lane change to a free side.
        public static CoachMove MoveFor(Hazard h, EndlessDirector d)
        {
            if (Moves.Jump(h.Type)) return CoachMove.Jump;
            if (Moves.Slide(h.Type)) return CoachMove.Slide;
            if (h.AllLanes) return CoachMove.Jump;
            int lane = d.Runner.Lane;
            bool left = lane > 0 && Free(d, lane - 1, h), right = lane < 2 && Free(d, lane + 1, h);
            if (left && right) return lane == 1 ? (h.Id % 2 == 0 ? CoachMove.Left : CoachMove.Right) : lane == 2 ? CoachMove.Left : CoachMove.Right;
            return left ? CoachMove.Left : right ? CoachMove.Right : CoachMove.None;
        }

        static bool Free(EndlessDirector d, int lane, Hazard near)
        {
            foreach (var o in d.Hazards)
            {
                if (o == near || o.Resolved || Moves.Harmless(o.Type)) continue;
                if (!o.AllLanes && o.Lane != lane) continue;
                if (Math.Abs(o.At - near.At) < 14) return false;
            }
            return true;
        }
    }

    // ------------------------------------------------------------------ 47: the slow-motion replay of the last knock

    /// When Mom catches him, the knock that lost the run comes back in slow motion first, so he sees what hit him. The window
    /// starts Before ticks ahead of the last knock and ends at the catch (at most After ticks past the knock); a catch more
    /// than MaxSinceHit ticks after the last knock, or with no knock at all, has nothing to show.
    public static class HitReplay
    {
        public const int Before = 228, After = 150, MaxSinceHit = 720;
        /// Playback speed (share of real time).
        public const float Pace = .3f;

        public static bool Window(int lastHitTick, int caughtTick, out int from, out int to)
        {
            from = to = 0;
            if (lastHitTick <= 0 || caughtTick < lastHitTick || caughtTick - lastHitTick > MaxSinceHit) return false;
            from = Math.Max(0, lastHitTick - Before);
            to = Math.Min(caughtTick, lastHitTick + After);
            return to > from;
        }

        /// The replayed run must be the run he played: same knocks so far, same lane, about the same gap.
        public static bool Matches(int hitsLive, int hitsReplay, int laneLive, int laneReplay, float gapLive, float gapReplay)
            => hitsLive == hitsReplay && laneLive == laneReplay && Math.Abs(gapLive - gapReplay) < 1f;

        /// The recorded inputs replayed on a director built like the live one (endless or a stage), revives included.
        public static ReplayStepper Stepper(EndlessDirector fresh, GhostRecord rec) => new ReplayStepper(fresh, rec);
    }

    /// Like GhostRunner, but on a director the caller built (a stage, a season, a boost), so any run can be replayed.
    public sealed class ReplayStepper
    {
        public readonly EndlessDirector Director; readonly GhostRecord _g; int _next, _rev;

        public ReplayStepper(EndlessDirector fresh, GhostRecord rec)
        {
            Director = fresh; _g = rec;
            Director.MaxRevives = Math.Max(Director.MaxRevives, rec.ReviveAt.Count);
        }

        public void StepTo(int tick)
        {
            while (Director.Ticks < tick)
            {
                if (Director.Finished)
                {
                    if (_rev < _g.ReviveAt.Count && _g.ReviveAt[_rev] == Director.Ticks && Director.Revive()) _rev++;
                    else break;
                }
                while (_next < _g.At.Count && _g.At[_next] <= Director.Ticks) Director.Input(_g.Acts[_next++]);
                Director.Step();
                Director.Events.Clear();
            }
        }
    }

    // ------------------------------------------------------------------ 48: a free second chance once a day

    /// Once a calendar day the catch can be undone for free («فرصة اليوم ببلاش»), on top of the run's own revive
    /// (sweets or one ad): taking it doesn't use up that revive. Not on daily routes or challenge codes (equal rules there).
    public static class DailyChance
    {
        public const string Key = "momnext_feel_daily_chance";   // the day it was last used, yyyyMMdd
        public static string Day(DateTime now) => now.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
        public static bool Available(string lastUsed, DateTime now) => lastUsed != Day(now);
    }
}
