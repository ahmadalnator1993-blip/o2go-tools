using System;
using System.Collections.Generic;
using MomNext.Core;
using NUnit.Framework;

namespace MomNext.Tests
{
    /// Round v4 feel (Core/Feel.cs): the slippery rain, the fair night view, the music that follows Mom, the vibration gate,
    /// weak phones, the ghost-hand lesson, the slow-motion replay of the last knock and today's free chance.
    public class FeelTests
    {
        // ---------------------------------------------------------------- 41: rain grip

        static float LaneRun(float slip, int from, int to, out float leaveAt, out float settleAt, out float maxPast, out float closestOther)
        {
            var r = new RunnerSim { Lane = from }; r.X = RunRules.LaneX(from); r.Slip = slip;
            r.Lane = to;
            float target = RunRules.LaneX(to), start = RunRules.LaneX(from), dir = Math.Sign(target - start);
            leaveAt = -1; settleAt = -1; maxPast = 0; closestOther = 99;
            int other = to + (to - from);   // the lane beyond the target (none past the edge)
            float t = 0;
            for (int i = 0; i < 240; i++)
            {
                r.Step(1f / 120f); t += 1f / 120f;
                if (leaveAt < 0 && Math.Abs(r.X - start) >= .95f) leaveAt = t;
                maxPast = Math.Max(maxPast, (r.X - target) * dir);
                if (other >= 0 && other <= 2) closestOther = Math.Min(closestOther, Math.Abs(r.X - RunRules.LaneX(other)));
                if (Math.Abs(r.X - target) > .02f) settleAt = -1; else if (settleAt < 0) settleAt = t;
            }
            return r.X;
        }

        [Test] public void Rain_Lane_Change_Slides_Past_The_Lane_A_Little_But_Stays_Fair()
        {
            foreach (var (from, to) in new[] { (1, 2), (1, 0), (0, 1), (2, 1) })
            {
                float endDry = LaneRun(0, from, to, out var leaveDry, out var settleDry, out var pastDry, out _);
                float endWet = LaneRun(RainGrip.Wet, from, to, out var leaveWet, out var settleWet, out var pastWet, out var closest);
                Assert.AreEqual(RunRules.LaneX(to), endDry, 1e-4, "dry ends on the lane");
                Assert.AreEqual(RunRules.LaneX(to), endWet, 1e-4, "wet ends on the lane too");
                Assert.LessOrEqual(pastDry, 1e-4f, "the dry ease never goes past the lane");
                Assert.Greater(pastWet, .1f, $"{from}->{to}: in the rain he slides past the lane a little");
                Assert.LessOrEqual(pastWet, RainGrip.MaxOvershoot, "but only a little");
                Assert.Greater(closest, .95f, "never into the next lane's hit zone");
                Assert.Greater(leaveDry, 0); Assert.Greater(leaveWet, 0);
                Assert.LessOrEqual(leaveWet, leaveDry * RainGrip.MaxLeaveLag + 1e-4f, $"{from}->{to}: he leaves the old lane almost as fast ({leaveWet} vs {leaveDry})");
                Assert.Greater(settleWet, 0); Assert.LessOrEqual(settleWet, RainGrip.SettleSeconds, "and settles quickly");
            }
        }

        [Test] public void Dry_Street_Keeps_The_Classic_Lane_Ease_Exactly()
        {
            var a = new RunnerSim(); var b = new RunnerSim();
            a.Lane = b.Lane = 2;
            float x = RunRules.LaneX(1);
            for (int i = 0; i < 60; i++)
            {
                a.Step(1f / 120f);
                float k = Math.Min(1f, (1f / 120f) / (RunRules.LaneChangeTime / 3f));
                x += (RunRules.LaneX(2) - x) * k; if (Math.Abs(RunRules.LaneX(2) - x) < .01f) x = RunRules.LaneX(2);
                Assert.AreEqual(x, a.X, 1e-6, "the dry ease is the old one");
            }
        }

        static EndlessDirector RainySeed(out uint seed, string hero = null)
        {
            for (seed = 1; seed < 80; seed++)
            {
                var d = new EndlessDirector(seed) { Invulnerable = true };
                if (hero != null) d.ApplyHero(HeroCatalog.Find(hero));
                var bot = new Bot();
                while (d.Clock < 240 && !d.Rain) { bot.Drive(d); d.Step(); d.Events.Clear(); }
                if (d.Rain) { d.Step(); return d; }
            }
            return null;
        }

        [Test] public void Rain_Makes_The_Runner_Slip_And_Rain_Boots_Do_Not()
        {
            var d = RainySeed(out _);
            Assert.IsNotNull(d, "some street gets rain");
            Assert.AreEqual(RainGrip.Wet, d.Runner.Slip, "rain: slippery");
            var dana = RainySeed(out _, "dana");
            Assert.IsNotNull(dana);
            Assert.AreEqual(0f, dana.Runner.Slip, "Dana's rain boots don't slip");
            var dry = new EndlessDirector(3) { Invulnerable = true };
            dry.Step();
            if (!dry.Rain) Assert.AreEqual(0f, dry.Runner.Slip);
        }

        [Test] public void The_Slippery_Street_Costs_A_Careful_Runner_Almost_Nothing()
        {
            int wet = 0, dryHits = 0, runs = 0;
            for (uint seed = 1; seed <= 200 && runs < 8; seed++)
            {
                var probe = new EndlessDirector(seed) { Invulnerable = true };
                var pb = new Bot();
                while (probe.Clock < 170 && !probe.Rain) { pb.Drive(probe); probe.Step(); probe.Events.Clear(); }
                if (!probe.Rain) continue;
                runs++;
                for (int pass = 0; pass < 2; pass++)
                {
                    var d = new EndlessDirector(seed) { Invulnerable = true, RainSlipOn = pass == 0 };
                    var bot = new Bot();
                    while (d.Clock < 180) { bot.Drive(d); d.Step(); d.Events.Clear(); }
                    if (pass == 0) wet += d.Hits; else dryHits += d.Hits;
                }
            }
            Assert.Greater(runs, 2, "enough rainy streets");
            Assert.LessOrEqual(wet, dryHits + 2 + dryHits / 4, $"rain costs the bot at most a little more ({wet} vs {dryHits})");
        }

        // ---------------------------------------------------------------- 41: night view

        [Test] public void Night_Shortens_The_View_But_Never_Below_The_Fair_Radius()
        {
            for (float v = 10; v <= 32; v += 1)
            {
                NightView.Fog(0, false, v, NightView.DayStart, NightView.DayEnd, out var ds, out var de);
                NightView.Fog(1, false, v, NightView.DayStart, NightView.DayEnd, out var ns, out var ne);
                NightView.Fog(0, true, v, NightView.DayStart, NightView.DayEnd, out var bs, out var be);
                float fair = v * NightView.FairSeconds + NightView.CameraBack;
                Assert.GreaterOrEqual(ds, fair - 1e-3f); Assert.GreaterOrEqual(ns, fair - 1e-3f, $"night at {v} m/s"); Assert.GreaterOrEqual(bs, fair - 1e-3f);
                Assert.Less(ne, de, "night ends the view sooner");
                Assert.GreaterOrEqual(ne, ns + NightView.MinFade - 1e-3f);
                Assert.AreEqual(ns, bs, 1e-3, "a blackout counts as night"); Assert.AreEqual(ne, be, 1e-3);
                if (fair < NightView.DayStart) Assert.AreEqual(NightView.DayStart, ds, 1e-3, "daylight keeps the scene's fog");
            }
        }

        // ---------------------------------------------------------------- 42: music

        [Test] public void Music_Gets_More_Intense_As_Mom_Closes_In()
        {
            float prev = -1;
            for (float gap = 100; gap >= 0; gap -= 5)
            {
                float k = MusicIntensity.Target(gap, 0, false);
                Assert.GreaterOrEqual(k, prev); prev = k;
            }
            Assert.AreEqual(0f, MusicIntensity.Target(70, 0, false));
            Assert.AreEqual(1f, MusicIntensity.Target(10, 0, false));
            Assert.Greater(MusicIntensity.Target(40, 3, true), MusicIntensity.Target(40, 0, false), "her mood and rage push it");
            Assert.AreEqual(0f, MusicIntensity.Layer(0)); Assert.Greater(MusicIntensity.Layer(1), .4f);
            Assert.AreEqual(0f, MusicIntensity.BeatRate(.2f)); Assert.Greater(MusicIntensity.BeatRate(1), MusicIntensity.BeatRate(.6f));
            Assert.Greater(MusicIntensity.Cutoff(1), MusicIntensity.Cutoff(0)); Assert.Greater(MusicIntensity.Pitch(1), 1f);
            float up = MusicIntensity.Approach(0, 1, .25f), down = 1 - MusicIntensity.Approach(1, 0, .25f);
            Assert.Greater(up, down, "it rises quickly and falls back slowly");
        }

        // ---------------------------------------------------------------- 44: vibration

        [Test] public void Vibration_Gate_Keeps_Strong_Buzzes_And_Spaces_Light_Ones()
        {
            var g = new HapticGate();
            Assert.IsTrue(g.Allow(BuzzKind.Jump, 0));
            Assert.IsFalse(g.Allow(BuzzKind.Jump, .05f), "two jump buzzes too close");
            Assert.IsTrue(g.Allow(BuzzKind.Hit, .06f), "a knock always comes through");
            Assert.IsFalse(g.Allow(BuzzKind.Tap, .08f), "a light buzz waits for the knock's to end");
            Assert.IsFalse(g.Allow(BuzzKind.Jump, .15f), "still ringing");
            Assert.IsTrue(g.Allow(BuzzKind.Caught, .1f), "the catch comes through");
            Assert.IsTrue(g.Allow(BuzzKind.Jump, 1f));
            Assert.Less(HapticRules.Millis(BuzzKind.Jump), HapticRules.Millis(BuzzKind.Hit), "jumps are light, knocks are firm");
            Assert.Less(HapticRules.Amplitude(BuzzKind.Jump), HapticRules.Amplitude(BuzzKind.Hit));
            Assert.AreEqual(BuzzKind.Caught, HapticRules.ForMillis(80)); Assert.AreEqual(BuzzKind.Win, HapticRules.ForMillis(60));
        }

        // ---------------------------------------------------------------- 45: weak phones

        [Test] public void Weak_Phones_Start_In_Performance_Mode_And_A_Slow_Run_Drops_A_Tier()
        {
            Assert.AreEqual(2, PerfRules.Detect(2000, 4, 500, true, 0), "a desktop is high");
            Assert.AreEqual(0, PerfRules.Detect(2048, 8, 1024, false, 33), "2 GB phone");
            Assert.AreEqual(0, PerfRules.Detect(4096, 4, 2048, false, 33), "four cores");
            Assert.AreEqual(0, PerfRules.Detect(8192, 8, 4096, false, 26), "Android 8.0");
            Assert.AreEqual(1, PerfRules.Detect(4096, 8, 2048, false, 33));
            Assert.AreEqual(2, PerfRules.Detect(8192, 8, 4096, false, 34));
            Assert.IsTrue(PerfRules.ModeOn(-1, 0)); Assert.IsFalse(PerfRules.ModeOn(-1, 2)); Assert.IsFalse(PerfRules.ModeOn(0, 0)); Assert.IsTrue(PerfRules.ModeOn(1, 2));
            Assert.Less(PerfRules.Extras(true, 2), PerfRules.Extras(false, 0));

            var fast = new FrameWatch();
            for (int i = 0; i < 60 * 20; i++) Assert.IsFalse(fast.Feed(1f / 60f));
            var slow = new FrameWatch(); int fired = 0; float t = 0;
            for (int i = 0; i < 30 * 20; i++) { if (slow.Feed(1f / 30f)) { fired++; Assert.GreaterOrEqual(t, PerfRules.WatchSeconds - .5f); } t += 1f / 30f; }
            Assert.AreEqual(1, fired, "drops once");
            var hitch = new FrameWatch();
            for (int i = 0; i < 200; i++) Assert.IsFalse(hitch.Feed(i % 20 == 0 ? .9f : 1f / 60f), "pauses and hitches are not a slow phone");
        }

        // ---------------------------------------------------------------- 46: the ghost-hand lesson

        [Test] public void Coach_Shows_The_Right_Swipe_Before_Things_And_Stops_Once_Learned()
        {
            int hints = 0, jumpHints = 0, slowAfterFirst = 0;
            for (uint seed = 1; seed <= 12; seed++)
            {
                var d = new EndlessDirector(seed) { Invulnerable = true };
                var c = new Coach(); var seen = new HashSet<CoachMove>(); int mine = 0;
                while (!c.Over && d.Clock < 60)
                {
                    var m = c.Update(d);
                    if (m != CoachMove.None && c.HazardId >= 0)
                    {
                        var h = d.Hazards.Find(x => x.Id == c.HazardId);
                        Assert.IsNotNull(h);
                        Assert.IsFalse(Moves.Harmless(h.Type), "never a hint for a coin");
                        Assert.IsTrue(h.AllLanes || h.Lane == d.Runner.Lane, "only for what is in his lane");
                        float t = (float)(h.At - d.Distance) / Math.Max(1f, d.Speed);
                        if (c.Hints > mine) Assert.That(t, Is.InRange(Coach.ShowUntil - .02f, Coach.ShowFrom + .02f), "at the right moment");
                        if (m == CoachMove.Jump) Assert.IsTrue(Moves.Jump(h.Type) || h.AllLanes);
                        if (m == CoachMove.Slide) Assert.IsTrue(Moves.Slide(h.Type));
                        if (c.Hints > mine)
                        {
                            mine = c.Hints; hints++;
                            var kind = m == CoachMove.Right ? CoachMove.Left : m;
                            if (seen.Contains(kind) && c.Slow) slowAfterFirst++;
                            if (!seen.Contains(kind)) Assert.IsTrue(c.Slow, "the first hint of a kind slows the street");
                            seen.Add(kind);
                            if (m == CoachMove.Jump) jumpHints++;
                            Act a = m == CoachMove.Left ? Act.Left : m == CoachMove.Right ? Act.Right : m == CoachMove.Jump ? Act.Jump : Act.Slide;
                            d.Input(a); c.Swiped(a);   // the player follows the hand
                            Assert.AreEqual(CoachMove.None, c.Current, "the hand goes once he swipes");
                        }
                    }
                    d.Step(); d.Events.Clear();
                }
                Assert.IsTrue(c.Over, "the lesson ends");
                Assert.LessOrEqual(d.Real, Coach.Seconds + .1f, "within the first 30 seconds");
            }
            Assert.Greater(hints, 6, "the hand shows up");
            Assert.Greater(jumpHints, 0);
            Assert.AreEqual(0, slowAfterFirst, "only the first of each kind slows");

            var learned = new Coach();
            for (int i = 0; i < Coach.Learn; i++) learned.Swiped(Act.Jump);
            Assert.IsTrue(learned.Learned(CoachMove.Jump)); Assert.IsFalse(learned.Learned(CoachMove.Slide));
            learned.Swiped(Act.Left); learned.Swiped(Act.Right); learned.Swiped(Act.Slide); learned.Swiped(Act.Slide);
            Assert.IsTrue(learned.AllLearned);
            var d2 = new EndlessDirector(5) { Invulnerable = true };
            Assert.AreEqual(CoachMove.None, learned.Update(d2)); Assert.IsTrue(learned.Over, "nothing left to teach");
        }

        // ---------------------------------------------------------------- 47: the slow-motion replay

        [Test] public void Hit_Replay_Window_Covers_The_Last_Knock()
        {
            Assert.IsTrue(HitReplay.Window(1000, 1100, out var f, out var t));
            Assert.AreEqual(1000 - HitReplay.Before, f); Assert.AreEqual(1100, t);
            Assert.IsTrue(HitReplay.Window(100, 2000 - 1400, out f, out t)); Assert.AreEqual(0, f); Assert.AreEqual(100 + HitReplay.After, t);
            Assert.IsFalse(HitReplay.Window(0, 500, out _, out _), "no knock");
            Assert.IsFalse(HitReplay.Window(100, 100 + HitReplay.MaxSinceHit + 1, out _, out _), "an old knock is not why");
            Assert.IsTrue(HitReplay.Matches(2, 2, 1, 1, 30, 30.4f)); Assert.IsFalse(HitReplay.Matches(2, 3, 1, 1, 30, 30)); Assert.IsFalse(HitReplay.Matches(2, 2, 1, 0, 30, 30));
        }

        [Test] public void A_Caught_Run_Replays_Exactly_Revives_And_Daily_Chance_Included()
        {
            int checkedRuns = 0;
            for (uint seed = 1; seed <= 25 && checkedRuns < 4; seed++)
            {
                var d = new EndlessDirector(seed) { Recording = new GhostRecord { Seed = seed } };
                var bot = new Bot { NeverJumpOrSlide = true };
                var hitTicks = new List<int>(); var hitsAt = new Dictionary<int, int>(); var gapAt = new Dictionary<int, float>();
                int catches = 0;
                while (d.Clock < 300)
                {
                    if (d.Finished)
                    {
                        if (!d.Caught) break;
                        catches++;
                        if (catches == 1) { Assert.IsTrue(d.ReviveDaily()); Assert.IsTrue(d.CanRevive || !d.Caught); continue; }
                        if (catches == 2) { Assert.IsTrue(d.Revive(), "the run's own revive is still there after today's chance"); continue; }
                        break;
                    }
                    int before = d.Hits;
                    bot.Drive(d); d.Step(); d.Events.Clear();
                    if (d.Hits > before) hitTicks.Add(d.Ticks);
                    hitsAt[d.Ticks] = d.Hits; gapAt[d.Ticks] = d.Gap;
                }
                if (catches < 2 || hitTicks.Count == 0) continue;
                checkedRuns++;
                Assert.AreEqual(1, d.DailyChances);
                var rep = HitReplay.Stepper(new EndlessDirector(seed), d.Recording);
                int last = hitTicks[hitTicks.Count - 1];
                if (HitReplay.Window(last, d.Ticks, out var from, out _))
                {
                    rep.StepTo(from);
                    if (from > 0) Assert.IsTrue(HitReplay.Matches(hitsAt[from], rep.Director.Hits, 0, 0, gapAt[from], rep.Director.Gap), $"seed {seed}: the replay is the run he played");
                }
                rep.StepTo(d.Ticks);
                Assert.AreEqual(d.Ticks, rep.Director.Ticks, $"seed {seed}: replayed to the catch, revives included");
                Assert.AreEqual(d.Hits, rep.Director.Hits);
                Assert.AreEqual(d.DistanceMetres, rep.Director.DistanceMetres);
            }
            Assert.Greater(checkedRuns, 0, "some careless runs get caught twice");
        }

        // ---------------------------------------------------------------- 48: today's free chance

        [Test] public void Daily_Chance_Is_Once_A_Day_And_On_Top_Of_The_Runs_Own_Revive()
        {
            var now = new DateTime(2026, 12, 19, 21, 0, 0);
            Assert.IsTrue(DailyChance.Available("", now));
            Assert.IsFalse(DailyChance.Available(DailyChance.Day(now), now.AddHours(2)), "used today");
            Assert.IsTrue(DailyChance.Available(DailyChance.Day(now), now.AddHours(4)), "a new one after midnight");

            var d = new EndlessDirector(7);
            Assert.IsFalse(d.ReviveDaily(), "not caught: nothing to undo");
            d.Caught = true;
            Assert.IsTrue(d.ReviveDaily());
            Assert.IsFalse(d.Caught); Assert.AreEqual(1, d.DailyChances); Assert.AreEqual(1, d.Revives);
            d.Caught = true;
            Assert.IsTrue(d.CanRevive, "the run's own revive is still to be had");
            Assert.IsTrue(d.Revive());
            d.Caught = true;
            Assert.IsFalse(d.CanRevive);
        }

        [Test] public void Feel_Texts_Are_In_All_Five_Languages()
        {
            var keys = new[] { "feel_rain_slip", "feel_night", "feel_coach_left", "feel_coach_right", "feel_coach_jump", "feel_coach_slide", "feel_coach_done",
                "feel_coach_again", "feel_coach_row", "feel_replay", "feel_replay_what", "feel_replay_by", "feel_replay_skip", "feel_daily_free", "feel_daily_used",
                "feel_perf", "feel_perf_sub", "feel_perf_auto" };
            foreach (var k in keys)
                foreach (var l in UiText.AllLangs)
                {
                    Assert.IsTrue(UiText.Has(k, l), $"{k} {l}");
                    Assert.IsFalse(string.IsNullOrWhiteSpace(UiText.Get(k, l)), $"{k} {l}");
                }
            Assert.AreEqual("وقّعك: x", UiText.Format("feel_replay_by", Lang.Ar, "x"));
        }
    }
}
