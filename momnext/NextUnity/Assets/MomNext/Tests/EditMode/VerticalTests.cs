using System;
using System.Linq;
using MomNext.Core;
using NUnit.Framework;

namespace MomNext.Tests
{
    /// The vertical game (Ahmad 18 Dec: «وين النط العمودي، وين الباصات، وين السيارات اللي بيطلع فوقها... اللعبة كتير سهلة»):
    /// buses to run on, spring mattresses, jumping shoes, authored patterns, a steeper curve, and parking streets in stages.
    public class VerticalTests
    {
        static float MaxFeet(RunnerSim r, float seconds)
        {
            float best = 0;
            for (float t = 0; t < seconds; t += 1f / 120f) { r.Step(1f / 120f); best = Math.Max(best, r.FeetY); }
            return best;
        }

        [Test] public void Bus_Is_Taller_Than_A_Street_Jump_But_Not_A_Roof_Jump()
        {
            Assert.AreEqual(Upper.BusTop, Upper.BusProfile(0, 0), 1e-4);
            Assert.AreEqual(Upper.BusTop, Upper.BusProfile(Upper.BusLength - .1, 0), 1e-4);
            Assert.AreEqual(0, Upper.BusProfile(Upper.BusLength + .5, 0), 1e-4, "a gap between two buses");
            Assert.AreEqual(Upper.BusTop / 2, Upper.BusProfile(-Upper.BusRampLen / 2, Upper.BusRampLen), 1e-3, "half way up the ramp");
            Assert.Greater(Upper.FrontClear(true), RunRules.JumpHeight, "a plain jump from the street cannot get on a bus");
            Assert.Greater(Upper.FrontClear(true), Upper.FrontClear(false));
            // from a car roof a jump does reach the bus front
            float best = 0;
            for (float t = 0; t < RunRules.JumpTime; t += .01f) { float u = t / RunRules.JumpTime; best = Math.Max(best, Upper.CarTop * (1 - u) + 4 * RunRules.JumpHeight * u * (1 - u)); }
            Assert.Greater(best, Upper.FrontClear(true));
            Assert.AreEqual(3, Upper.Buses(Upper.BusRun(3)));
        }

        [Test] public void Spring_Throws_The_Kid_High_And_Shoes_Raise_Every_Jump()
        {
            var r = new RunnerSim(); r.Launch(Upper.SpringHeight, Upper.SpringTime);
            Assert.Greater(MaxFeet(r, 1.2f), Upper.SpringHeight * .95f);
            Assert.AreEqual(0, r.FeetY, 1e-3, "and he comes back down");
            var plain = new RunnerSim(); plain.Do(Act.Jump); float hp = MaxFeet(plain, 1.2f);
            var shoes = new RunnerSim { JumpBoost = 1.75f }; shoes.Do(Act.Jump); float hs = MaxFeet(shoes, 1.6f);
            Assert.Greater(hs, hp * 1.6f, "jumping shoes");
            Assert.Greater(hs, Upper.FrontClear(true), "with the shoes a street jump reaches a bus");
            Assert.Contains(PowerKind.Spring, Powers.All);
        }

        [Test] public void Buses_And_Springs_Come_Up_And_The_Bot_Rides_Them()
        {
            int busSeeds = 0, springSeeds = 0, busRows = 0, springRows = 0, chunks = 0;
            for (uint seed = 1; seed <= 20; seed++)
            {
                var p = EndlessPlanTests.Planner(seed, false); p.PlanUntil(200);
                busRows += p.Rows.Count(r => r.Tag == "bus"); springRows += p.Rows.Count(r => r.Tag == "spring");
                chunks += p.Rows.Count(r => r.Tag == "beat" || r.Tag == "zigzag" || r.Tag == "gate" || r.Tag == "funnel" || r.Tag == "cross" || r.Tag == "bait");   // runner study v3: the street's rhythm and its named patterns
                var d = new EndlessDirector(seed); var bot = new Bot();
                while (!d.Finished && d.Clock < 150) { bot.Drive(d); d.Update(1f / 60f); d.Events.Clear(); }
                if (d.BusRuns > 0) busSeeds++;
                if (d.SpringJumps > 0) springSeeds++;
            }
            TestContext.WriteLine($"bus rows {busRows}, spring rows {springRows}, chunk rows {chunks}, seeds on a bus {busSeeds}/20, seeds with a spring jump {springSeeds}/20");
            Assert.Greater(busRows, 20, "buses in the parking streets");
            Assert.Greater(springRows, 20, "spring mattresses in the plain streets");
            Assert.Greater(chunks, 60, "authored patterns");
            Assert.GreaterOrEqual(busSeeds, 6, "the bot (who keeps to its lane) ends up on a bus in a good share of runs");
            Assert.GreaterOrEqual(springSeeds, 7, "and flying off a spring");
        }

        [Test] public void Spring_Coins_Follow_The_Flight()
        {
            var p = EndlessPlanTests.Planner(4, false); p.PlanUntil(300);
            int high = p.Pickups.Count(c => c.Y > 2.5f);
            Assert.Greater(high, 20, "coins up along the spring arcs");
        }

        [Test] public void The_First_Street_Is_Not_Empty_And_The_Curve_Climbs()
        {
            var p = EndlessPlanTests.Planner(1, false);
            Assert.GreaterOrEqual(p.Difficulty(0), (float)EndlessPlanner.EndlessFloor - 1e-4f);
            Assert.Greater(p.Difficulty(120), .5f, "two minutes in it is properly hard");
        }

        [Test] public void Every_Stage_Has_A_Parking_Street()
        {
            var missing = new System.Collections.Generic.List<int>();
            for (int id = 1; id <= CampaignBook.Stages.Length; id++)
            {
                var d = new EndlessDirector(new StagePlan(CampaignBook.Get(id), false));
                d.Plan.PlanUntil(400);
                if (!d.Plan.Sections.Any(s => s.Kind == SectionKind.Parking)) missing.Add(id);
            }
            Assert.IsEmpty(missing, "stages with no parked cars or buses: " + string.Join(", ", missing));
        }
    }
}
