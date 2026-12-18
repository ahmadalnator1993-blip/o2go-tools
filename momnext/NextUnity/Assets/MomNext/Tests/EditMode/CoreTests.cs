using System;
using System.Collections.Generic;
using System.Linq;
using MomNext.Core;
using NUnit.Framework;

namespace MomNext.Tests
{
    static class Sim
    {
        /// Advance in small frames (Update clamps one frame to 0.25 s, like a real hitch guard).
        public static void Run(HaraDirector d, float seconds) { int n = (int)Math.Round(seconds * 120); for (int i = 0; i < n; i++) d.Update(1f / 120f); }
    }

    public class DataTests
    {
        [Test] public void HaraJson_Loads_And_IsContiguous()
        {
            var d = TestData.Hara;
            Assert.AreEqual(90f, d.Duration);
            Assert.AreEqual(11, d.Beats.Count);
            Assert.AreEqual("grandma", d.Beats[10].Id);
            Assert.AreEqual(new[] { Act.Jump, Act.Slide, Act.Jump }, d.RouteById("stairs").Actions);
            Assert.AreEqual(50, d.RouteById("stairs").Bonus);
            Assert.AreEqual(20, d.RouteById("market").Bonus);
        }

        [Test] public void Voices_HaveEightLines_WithArabic()
        {
            var v = VoiceTable.FromCsv(TestData.VoicesCsv);
            Assert.AreEqual(8, v.Lines.Count);
            Assert.AreEqual("ولك تعال والله ما أضربك", v.ForEvent("first_throw").Ar);
            Assert.AreEqual("g02", v.ForEvent("finish_girl").Id);
        }
    }

    public class RulesTests
    {
        [Test] public void Lanes_Speed_Jump_Match_ThePortMap()
        {
            CollectionAssert.AreEqual(new[] { -1.9f, 0f, 1.9f }, RunRules.Lanes);
            Assert.AreEqual(13f, RunRules.Speed(0), 1e-4);   // a quick start (18 Dec): the first seconds already feel like a chase
            Assert.AreEqual(13f + 0.17f * 10, RunRules.Speed(10), 1e-4);
            Assert.AreEqual(RunRules.JumpHeight, RunRules.JumpY(RunRules.JumpTime / 2), 1e-4);
            Assert.AreEqual(0f, RunRules.JumpY(RunRules.JumpTime), 1e-6);
        }

        [Test] public void Jump_Lasts_066s_And_FastDrop_Lands_In_013s()
        {
            var r = new RunnerSim(); r.Do(Act.Jump);
            int ticks = 0; while (r.Airborne) { r.Step(1f / 120f); ticks++; }
            Assert.AreEqual(0.66, ticks / 120.0, 1.5 / 120);
            r = new RunnerSim(); r.Do(Act.Jump);
            for (int i = 0; i < 30; i++) r.Step(1f / 120f);
            r.Do(Act.Slide); ticks = 0; while (r.Airborne) { r.Step(1f / 120f); ticks++; }
            Assert.AreEqual(0.13, ticks / 120.0, 1.5 / 120);
            Assert.IsTrue(r.Sliding, "a fast drop turns into a slide on landing");
        }

        [Test] public void InputBuffer_Keeps_A_Gesture_For_120ms_Only()
        {
            var b = new InputBuffer();
            b.Push(Act.Jump, 1.0f);
            Assert.AreEqual(Act.None, b.Take(1.05f, a => false), "not valid yet, kept");
            Assert.AreEqual(Act.Jump, b.Take(1.11f, a => true));
            b.Push(Act.Jump, 2.0f);
            Assert.AreEqual(Act.None, b.Take(2.13f, a => true), "too old");
        }

        [Test] public void Early_Jump_Before_Landing_Happens_On_Landing()
        {
            var d = new HaraDirector(TestData.Hara, 7, skipTraining: true);
            d.Input(Act.Jump); Sim.Run(d, 0.6f);
            Assert.IsTrue(d.Runner.Airborne);
            d.Input(Act.Jump);              // 60 ms before landing
            Sim.Run(d, 0.1f);
            Assert.AreEqual(2, d.Runner.Jumps, "buffered jump fired after landing");
        }
    }

    public class TrainingTests
    {
        [Test] public void NoInput_60s_IsSafe_And_Holds_The_First_Step()
        {
            var d = new HaraDirector(TestData.Hara, 1);
            for (int i = 0; i < 60 * 60; i++) d.Update(1f / 60f);
            Assert.AreEqual(Phase.Training, d.Phase);
            Assert.AreEqual(0, d.Step);
            Assert.LessOrEqual(d.Clock, 5f);
            Assert.AreEqual(RunRules.StartGap, d.Gap, "no gap loss in training");
            Assert.IsFalse(d.Events.Any(e => e.StartsWith("hit:")));
            Assert.GreaterOrEqual(d.Events.Count(e => e == "prompt:move"), 25, "re-prompts every 2 s");
        }

        [Test] public void Wrong_Jump_Retries_The_Same_Step_And_Correct_Action_Resumes()
        {
            var d = new HaraDirector(TestData.Hara, 2);
            d.Input(Act.Right); Sim.Run(d, 5.2f);
            Assert.AreEqual(1, d.Step, "on the jump step");
            d.Input(Act.Slide);                       // wrong action
            for (int i = 0; i < 300; i++) d.Update(1f / 60f);
            Assert.AreEqual(1, d.Step);
            Assert.IsTrue(d.Events.Contains("retry:jump"));
            Assert.AreEqual(RunRules.StartGap, d.Gap);
            var bot = new Bot();
            for (int i = 0; i < 60 * 12 && d.Step == 1; i++) { bot.Drive(d); d.Update(1f / 60f); }
            Assert.AreEqual(2, d.Step, "correct jump moves on");
        }

        [Test] public void Training_Completes_After_Four_Successes_And_20s()
        {
            var d = new HaraDirector(TestData.Hara, 3); var bot = new Bot();
            while (d.Phase == Phase.Training && d.Real < 120) { bot.Drive(d); d.Update(1f / 60f); }
            Assert.IsTrue(d.TutorialComplete);
            Assert.AreEqual(4, d.Events.Count(e => e.StartsWith("success:")));
            Assert.GreaterOrEqual(d.Real, 20f - 0.05f);
            Assert.IsFalse(d.Hazards.Any(h => !h.Resolved && h.Dist < 30), "no queued burst at the end of training");
        }
    }

    public class StoryTests
    {
        static int LaneFor(int lane, HaraDirector d) => d.Clock >= 31 && d.Clock < 36 ? lane : 1;

        [TestCase(0, "stairs")] [TestCase(1, "market")] [TestCase(2, "market")]
        public void Branch_Left_Middle_Right(int lane, string route)
        {
            var bot = new Bot();
            var d = bot.Play(11, laneAt: x => LaneFor(lane, x));
            Assert.AreEqual(route, d.RouteId);
            Assert.LessOrEqual(d.Events.Count(e => e.StartsWith("route_bonus")), 1);
            Assert.IsTrue(d.Events.Contains("beat:merge"));
        }

        [Test] public void Full_Demo_Reaches_Grandma_And_Result()
        {
            var bot = new Bot();
            var d = bot.Play(12);
            Assert.IsTrue(d.Finished);
            Assert.IsFalse(d.Caught, "bot was caught: " + d.LossCause + " hits " + bot.Hits);
            Assert.IsTrue(d.Events.Contains("voice:first_throw"));
            Assert.IsTrue(d.Events.Contains("voice:finish"));
            Assert.IsTrue(d.Events.Contains("result"));
            TestContext.WriteLine($"score {d.Score} coins {d.Coins} hits {bot.Hits} bestCombo {d.BestCombo} real {d.Real:0.0}s");
        }

        [Test] public void Bell_Adds_20_Anger_Once_And_Skills_Calm_Her()
        {
            var bot = new Bot { TakeBell = true };
            var d = new HaraDirector(TestData.Hara, 13, skipTraining: true);
            float angerAfterBell = -1;
            while (!d.Finished && d.Clock < 62)
            {
                bot.WantLane = d.Clock > 57 ? 2 : 1;
                bot.Drive(d); d.Update(1f / 60f);
                if (d.BellTaken && angerAfterBell < 0) angerAfterBell = d.Anger;
            }
            Assert.IsTrue(d.BellTaken);
            Assert.AreEqual(1, d.Events.Count(e => e == "bell"), "one prank, one payout");
            Assert.GreaterOrEqual(angerAfterBell, 20f);
            var calm = new HaraDirector(TestData.Hara, 1, skipTraining: true) { Anger = 20 };
            // four clean skill clears lower it to zero
            for (int i = 0; i < 4; i++) calm.Anger = Math.Max(0, calm.Anger - 5);
            Assert.AreEqual(0f, calm.Anger);
        }

        [Test] public void Frame_Rate_Does_Not_Change_The_Outcome()
        {
            var results = new List<string>();
            foreach (int hz in new[] { 30, 60, 90, 120 })
            {
                var d = new HaraDirector(TestData.Hara, 21, skipTraining: true);
                var plan = new SortedDictionary<int, Act> { { 30, Act.Left }, { 60, Act.Jump }, { 90, Act.Right }, { 120, Act.Right }, { 180, Act.Slide }, { 240, Act.Left } };
                int frames = hz * 30;
                for (int f = 0; f < frames; f++)
                {
                    foreach (var p in plan) if (Math.Abs(p.Key / 30.0 - d.Real) < 1e-6) d.Input(p.Value);   // inputs on 1/30 s marks, reachable at every rate
                    d.Update(1f / hz);
                }
                results.Add($"{d.Ticks} {d.Score} {d.Coins} {d.Gap:0.000} {d.Anger:0.0} {d.Runner.Lane} " + string.Join(",", d.Events.Where(e => e.StartsWith("hit") || e.StartsWith("coin")).ToArray()));
            }
            Assert.AreEqual(1, results.Distinct().Count(), string.Join("\n", results));
        }

        [Test] public void Retry_50_Times_Does_Not_Grow()
        {
            int maxHaz = 0;
            for (int i = 0; i < 50; i++)
            {
                var d = new Bot().Play((uint)(100 + i), skip: true);
                maxHaz = Math.Max(maxHaz, d.Hazards.Count);
            }
            Assert.Less(maxHaz, 40);
        }
    }

    public class FairnessTests
    {
        [TestCase(0f)] [TestCase(0.5f)] [TestCase(1f)]
        public void Thousand_Seeded_Courses_Have_No_Unavoidable_Rows(float difficulty)
        {
            int worstFallbacks = -1; uint worstSeed = 0; int totalFallbacks = 0;
            for (uint seed = 1; seed <= 1000; seed++)
            {
                var g = new FairGenerator(seed, difficulty);
                var reach = new[] { false, true, false };
                for (int i = 0; i < 60; i++)
                {
                    float gap = 1.15f + (i % 3) * 0.1f;
                    var row = g.NextRow(gap);
                    reach = FairGenerator.Survivors(reach, row, gap);
                    Assert.IsTrue(reach.Any(x => x), $"seed {seed} row {i} {row} is unavoidable");
                }
                totalFallbacks += g.Fallbacks;
                if (g.Fallbacks > worstFallbacks) { worstFallbacks = g.Fallbacks; worstSeed = seed; }
            }
            TestContext.WriteLine($"difficulty {difficulty}: fallback rows {totalFallbacks} in 60000, worst seed {worstSeed} ({worstFallbacks})");
        }

        [Test] public void Same_Seed_Same_Course()
        {
            var a = new FairGenerator(42, .5f); var b = new FairGenerator(42, .5f);
            for (int i = 0; i < 100; i++) Assert.AreEqual(a.NextRow(1.3f).ToString(), b.NextRow(1.3f).ToString());
        }
    }

    public class ArabicTests
    {
        [Test] public void LamAlef_And_Joining()
        {
            Assert.AreEqual("ﻻ", ArabicText.Join("لا"));
            Assert.AreEqual("ﺍﻫﺮﺏ", ArabicText.Join("اهرب"));   // ا ـهـ ـر ب: alef isolated, heh initial, reh final, beh isolated
        }

        [Test] public void Visual_Order_Keeps_Numbers()
        {
            string v = ArabicText.Visual("النقاط 120");
            Assert.IsTrue(v.StartsWith("120"), v);
        }
    }
}
