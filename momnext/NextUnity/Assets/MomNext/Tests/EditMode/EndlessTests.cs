using System;
using System.Collections.Generic;
using System.Linq;
using MomNext.Core;
using NUnit.Framework;

namespace MomNext.Tests
{
    public class EndlessPlanTests
    {
        internal const double TenMinutes = 600;
        const double EventMargin = 1.0;   // no mandatory row within a second of an event, either side

        internal static EndlessPlanner Planner(uint seed, bool afterStory) => afterStory
            ? new EndlessPlanner(seed, 70, (int)(seed % 3), false, true)    // the curve time the Hara finale reaches
            : new EndlessPlanner(seed, 0, 1);

        /// Replays the plan through FairGenerator.Survivors with the gaps the runner actually gets (arrivals land on 120 Hz ticks).
        internal static int FirstUnavoidable(EndlessPlanner p, int startLane, double until)
        {
            var reach = new bool[3]; reach[startLane] = true; double last = -100;
            for (int i = 0; i < p.Rows.Count && p.Rows[i].T <= until; i++)
            {
                var row = p.Rows[i];
                reach = FairGenerator.Survivors(reach, row.Row, (float)(row.T - last - EndlessPlanner.Tick));
                if (!reach.Any(x => x)) return i;
                last = row.T;
            }
            return -1;
        }

        [TestCase(false)] [TestCase(true)]
        public void Thousand_Seeds_Ten_Minutes_No_Unavoidable_Row_No_Event_Over_A_Mandatory_Move(bool afterStory)
        {
            long rows = 0, mandatory = 0, dropped = 0, fallbacks = 0; int worstDrop = -1; uint worstSeed = 0;
            var kinds = new Dictionary<EventKind, int>(); var sections = new Dictionary<SectionKind, int>();
            for (uint seed = 1; seed <= 1000; seed++)
            {
                var p = Planner(seed, afterStory);
                p.PlanUntil(TenMinutes);
                int start = afterStory ? (int)(seed % 3) : 1;
                int bad = FirstUnavoidable(p, start, TenMinutes);
                Assert.AreEqual(-1, bad, bad < 0 ? "" : $"seed {seed} row {bad} at {p.Rows[bad].T:0.00}s {p.Rows[bad].Row} is unavoidable");
                var mand = p.Rows.Where(r => r.T <= TenMinutes && r.Mandatory).Select(r => r.T).ToArray();
                foreach (var e in p.Events)
                {
                    if (e.T0 > TenMinutes) break;
                    foreach (var t in mand)
                        if (t >= e.T0 - EventMargin && t <= e.T1 + EventMargin) Assert.Fail($"seed {seed}: {e.Id} {e.T0:0.00}-{e.T1:0.00}s over a mandatory row at {t:0.00}s");
                    kinds[e.Kind] = kinds.TryGetValue(e.Kind, out var k) ? k + 1 : 1;
                }
                foreach (var s in p.Sections) if (s.T0 < TenMinutes) sections[s.Kind] = sections.TryGetValue(s.Kind, out var k) ? k + 1 : 1;
                rows += p.Rows.Count(r => r.T <= TenMinutes); mandatory += mand.Length; dropped += p.DroppedRows; fallbacks += p.Gen.Fallbacks;
                if (p.DroppedRows > worstDrop) { worstDrop = p.DroppedRows; worstSeed = seed; }
            }
            foreach (EventKind e in Enum.GetValues(typeof(EventKind))) if (e != EventKind.None) Assert.Greater(kinds.TryGetValue(e, out var n) ? n : 0, 0, "event never ran: " + e);
            foreach (SectionKind s in Enum.GetValues(typeof(SectionKind))) Assert.Greater(sections.TryGetValue(s, out var n) ? n : 0, 0, "section never built: " + s);
            TestContext.WriteLine($"{(afterStory ? "after story" : "from menu")}: 1000 seeds x 600 s, rows {rows}, mandatory rows {mandatory}, fallback rows {fallbacks}, dropped authored/event rows {dropped} (worst seed {worstSeed}: {worstDrop})");
            TestContext.WriteLine("events " + string.Join(", ", kinds.OrderBy(k => k.Key).Select(k => k.Key + " " + k.Value)));
            TestContext.WriteLine("sections " + string.Join(", ", sections.OrderBy(k => k.Key).Select(k => k.Key + " " + k.Value)));
        }

        [Test] public void Parking_Street_Leaves_A_Free_Lane_And_Takes_The_Kid_Up()
        {
            int parking = 0, roofSeeds = 0, balloons = 0, hangs = 0, bumps = 0, highCoins = 0;
            for (uint seed = 1; seed <= 20; seed++)
            {
                var p = Planner(seed, false); p.PlanUntil(200);
                foreach (var s in p.Sections)
                {
                    if (s.Kind != SectionKind.Parking) continue;
                    parking++;
                    // at every metre of the section, at least one lane has no car and no plank on it
                    for (double m = s.M0; m < s.M1; m += 0.5)
                    {
                        int busy = 0;
                        for (int l = 0; l < 3; l++)
                            foreach (var r in p.Rows)
                            {
                                if (r.Section != s.Index || !r.Row.Lanes[l].HasValue) continue;
                                var t = r.Row.Lanes[l].Value;
                                if ((t == HazType.Car || t == HazType.Ramp) && m >= r.M - (t == HazType.Ramp ? Upper.RampLen : 0) && m <= r.M + r.Length) { busy++; break; }
                            }
                        Assert.Less(busy, 3, $"seed {seed}: cars in all three lanes at {m:0} m");
                    }
                }
                foreach (var c in p.Pickups) if (c.Y > 0.5f) highCoins++;

                var d = new EndlessDirector(seed); var bot = new Bot(); bool roof = false;
                while (!d.Finished && d.Clock < 120)
                {
                    bot.Drive(d); d.Update(1f / 60f);
                    foreach (var e in d.Events) if (e == "car_bump") bumps++;
                    d.Events.Clear();
                    if (d.Runner.Floor >= Upper.CarTop - 0.01f && !d.Runner.Airborne) roof = true;
                }
                if (roof) roofSeeds++;
                balloons += d.Runner.Balloons; hangs += d.Runner.Hangs;
            }
            TestContext.WriteLine($"parking streets {parking}, seeds with a roof run {roofSeeds}/20, balloons {balloons}, hangs {hangs}, bumps {bumps}, high coins {highCoins}");
            Assert.Greater(parking, 10, "the parked-car street comes up in every run");
            Assert.GreaterOrEqual(roofSeeds, 12, "the bot ends up running on the car roofs in most runs");
            Assert.Greater(balloons, 0, "balloons carry the kid up");
            Assert.Greater(highCoins, 100, "coins up on the roofs, the lines and in the sky");
        }

        [Test] public void Intense_And_Breathing_Sections_Alternate()
        {
            double intenseCells = 0, intenseTime = 0, breathCells = 0, breathTime = 0;
            for (uint seed = 1; seed <= 300; seed++)
            {
                var p = Planner(seed, seed % 2 == 0);
                p.PlanUntil(TenMinutes);
                double ic = 0, it = 0, bc = 0, bt = 0;
                for (int i = 0; i < p.Sections.Count; i++)
                {
                    var s = p.Sections[i];
                    // runner study v3 a: the street goes straight on after the stairs and the souk (no rest in between), so an
                    // intense street may follow one of those two; otherwise the two kinds take turns
                    bool after = i > 0 && s.Intensity == Intensity.Intense && s.Kind == SectionKind.Straight && p.Sections[i - 1].Intensity == Intensity.Intense
                                 && (p.Sections[i - 1].Kind == SectionKind.Stairs || p.Sections[i - 1].Kind == SectionKind.Souk);
                    if (i == 0) Assert.AreEqual(Intensity.Breathing, s.Intensity, $"seed {seed} section {s}");
                    else if (!after) Assert.AreNotEqual(p.Sections[i - 1].Intensity, s.Intensity, $"seed {seed} section {s}");
                    if (i > 0) Assert.AreEqual(p.Sections[i - 1].T1, s.T0, 1e-9, "sections are contiguous");
                    var rows = p.Rows.Where(r => r.Section == i).ToList();
                    int cells = rows.Sum(r => r.Row.Lanes.Count(l => l.HasValue));
                    if (s.Intensity == Intensity.Breathing)
                    {
                        Assert.IsFalse(rows.Any(r => r.Mandatory), $"seed {seed}: mandatory row in breathing section {s}");
                        Assert.IsFalse(rows.Any(r => r.Row.Lanes.Count(l => l.HasValue) > 2), $"seed {seed}: a breathing row fills all lanes");
                        for (int k = 1; k < rows.Count; k++) Assert.GreaterOrEqual(rows[k].T - rows[k - 1].T, 1.0, $"seed {seed}: breathing rows too close in {s}");
                        Assert.GreaterOrEqual(s.T1 - s.T0, 3.0 - 1e-9, $"seed {seed}: breathing section too short {s}");
                        bc += cells; bt += s.T1 - s.T0;
                    }
                    else
                    {
                        Assert.AreEqual(EventKind.None, s.Event, "events never start in intense sections");
                        ic += cells; it += s.T1 - s.T0;
                    }
                }
                foreach (var e in p.Events)
                {
                    var s = p.Sections[e.Section];
                    Assert.AreEqual(Intensity.Breathing, s.Intensity);
                    Assert.GreaterOrEqual(e.T0, s.T0 + EndlessPlanner.EventLead - 1e-9);
                    Assert.LessOrEqual(e.T1, s.T1 - EndlessPlanner.EventTail + 1e-9);
                }
                Assert.Greater(ic / it, 1.5 * (bc / bt), $"seed {seed}: intense {ic / it:0.00} vs breathing {bc / bt:0.00} hazard cells per second");
                intenseCells += ic; intenseTime += it; breathCells += bc; breathTime += bt;
            }
            TestContext.WriteLine($"hazard cells per second: intense {intenseCells / intenseTime:0.00}, breathing {breathCells / breathTime:0.00}; time share intense {intenseTime / (intenseTime + breathTime):P0}");
        }

        [Test] public void Same_Seed_Same_Plan_Different_Seed_Different_Plan()
        {
            string Plan(uint seed) { var p = Planner(seed, false); p.PlanUntil(120); return string.Join(";", p.Sections.Select(s => s.ToString())) + "|" + string.Join(";", p.Rows.Select(r => r.T.ToString("0.000") + r.Row)); }
            Assert.AreEqual(Plan(5), Plan(5));
            Assert.AreNotEqual(Plan(5), Plan(6));
        }

        [Test] public void Restaurant_Follows_A_Bend_And_Rooftops_Show_Their_Landing()
        {
            int restaurants = 0, roofs = 0;
            for (uint seed = 1; seed <= 200; seed++)
            {
                var p = Planner(seed, false); p.PlanUntil(TenMinutes);
                foreach (var s in p.Sections)
                {
                    if (s.Kind == SectionKind.Restaurant)
                    {
                        restaurants++;
                        Assert.AreEqual(SectionKind.Bend, p.Sections[s.Index - 1].Kind, "the shortcut is visible from the bend before it");
                        Assert.AreEqual(s.Side == 0 ? -1 : 1, p.Sections[s.Index - 1].Side, "the bend turns towards the shortcut side");
                        Assert.IsTrue(s.Side == 0 || s.Side == 2);
                    }
                    if (s.Kind == SectionKind.Rooftop)
                    {
                        roofs++;
                        var gaps = p.Rows.Where(r => r.Section == s.Index && r.Tag == "roof").ToList();
                        Assert.GreaterOrEqual(gaps.Count, 2, "a rooftop run has at least two gaps");
                        foreach (var g in gaps)
                        {
                            Assert.IsTrue(g.AllLanes && g.Mandatory);
                            Assert.AreEqual(Section.RoofHeight, s.VisualHeight(g.M), 1e-4, "gaps are on the roofs, not on the ramps");
                        }
                        Assert.AreEqual(0f, s.VisualHeight(s.M0 - 1)); Assert.AreEqual(0f, s.VisualHeight(s.M1 + 1));
                        Assert.Less(s.VisualHeight(s.M0 + 1), Section.RoofHeight);
                    }
                }
            }
            Assert.Greater(restaurants, 0); Assert.Greater(roofs, 0);
            TestContext.WriteLine($"200 seeds x 600 s: {restaurants} restaurant shortcuts, {roofs} rooftop runs");
        }

        [Test] public void Kinematics_Follow_The_Endless_Speed_Bands()
        {
            // runner study v3 (d): 13 -> 18 m/s at 0.25 (20 s), -> 24 at 0.12 (about 70 s), -> 30 at 0.05 (about 190 s), then held
            var k0 = new Kinematics(0, false);
            Assert.AreEqual(13, k0.Speed(0), 1e-6); Assert.AreEqual(18, k0.Speed(20), 1e-6);
            Assert.AreEqual(24, k0.Speed(70), 1e-6); Assert.AreEqual(30, k0.Speed(190), 1e-6); Assert.AreEqual(30, k0.Speed(500), 1e-6);
            foreach (double carry in new[] { 0.0, 30.0, 70.0 })
            {
                var k = new Kinematics(carry, false); double d = 0;
                Assert.AreEqual(Math.Max(13, RunRules.Speed((float)carry)), k.V0, 1e-4, "the endless run starts at the demo's speed");
                for (int i = 1; i <= 120 * 300; i++)
                {
                    double t = i / 120.0;
                    Assert.GreaterOrEqual(k.Speed(t) + 1e-9, k.Speed(t - 1 / 120.0), "it never slows down");
                    Assert.LessOrEqual(k.Speed(t), RunRules.MaxSpeed + 1e-9);
                    d += k.Speed(t - 1 / 240.0) / 120.0;   // midpoint rule
                }
                Assert.AreEqual(d, k.Dist(300), 0.05, "distance is the integral of the speed curve");
            }
            var held = new Kinematics(0, true);
            Assert.AreEqual(GameConfig.EndlessStartSpeed, held.Speed(500), 1e-6);
        }
    }

    public class EndlessRunTests
    {
        [TestCase(false)] [TestCase(true)]
        public void Director_Follows_The_Plan_Ten_Minutes_1000_Seeds(bool afterStory)
        {
            long spawned = 0, planned = 0; double worstEventToMandatory = 99;
            for (uint seed = 1; seed <= 1000; seed++)
            {
                EndlessDirector d;
                if (afterStory)
                {
                    var h = new HaraDirector(TestData.Hara, seed, skipTraining: true) { Clock = 90f };   // at the finale's curve time
                    h.Runner.Lane = (int)(seed % 3);
                    d = EndlessDirector.ContinueFrom(h);
                }
                else d = new EndlessDirector(seed);
                d.Invulnerable = true;
                for (int i = 0; i < 600 * 60; i++) { d.Update(1f / 60f); d.Events.Clear(); }
                int resolved = d.ResolvedHazards;
                Assert.AreEqual(72000, d.Ticks);
                int expect = d.Plan.Rows.Where(r => r.T <= d.Clock).Sum(r => r.AllLanes ? 1 : r.Row.Lanes.Count(l => l.HasValue));
                Assert.AreEqual(expect, resolved, $"seed {seed}: the director resolved a different street from the plan");
                foreach (var w in d.EventWindows)
                    foreach (var t in d.MandatoryAt)
                    {
                        double gap = t < w[0] ? w[0] - t : t > w[1] ? t - w[1] : 0;
                        worstEventToMandatory = Math.Min(worstEventToMandatory, gap);
                        if (gap <= 1.0) Assert.Fail($"seed {seed}: event {w[0]:0.00}-{w[1]:0.00}s ran over a mandatory move at {t:0.00}s");
                    }
                spawned += resolved; planned += expect;
            }
            TestContext.WriteLine($"{(afterStory ? "after story" : "from menu")}: 1000 seeds x 600 s in the director, {spawned} hazards resolved as planned; closest event to a mandatory move {worstEventToMandatory:0.00} s");
        }

        [Test] public void Same_Seed_Same_Run_At_30_60_120_Hz()
        {
            var digests = new List<string>();
            foreach (int hz in new[] { 30, 60, 120 })
            {
                var d = new EndlessDirector(77);
                var bot = new Bot();
                while (d.Ticks < 120 * 120 && !d.Finished)
                {
                    if (d.Ticks % 4 == 0) bot.Drive(d);   // decisions on 1/30 s ticks, reachable at every rate
                    d.Update(1f / hz);
                }
                digests.Add($"{d.Digest()} sections {d.SectionsEntered} events {d.EventWindows.Count}");
            }
            TestContext.WriteLine(digests[0]);
            Assert.AreEqual(1, digests.Distinct().Count(), string.Join("\n", digests));
        }

        [Test] public void Same_Seed_Same_Run_At_30_60_120_Hz_After_The_Story()
        {
            var story = new Bot().Play(12);
            Assert.IsFalse(story.Caught);
            var digests = new List<string>();
            foreach (int hz in new[] { 30, 60, 120 })
            {
                var d = EndlessDirector.ContinueFrom(story);
                var bot = new Bot();
                while (d.Ticks < 90 * 120 && !d.Finished)
                {
                    if (d.Ticks % 4 == 0) bot.Drive(d);
                    d.Update(1f / hz);
                }
                digests.Add(d.Digest());
            }
            TestContext.WriteLine(digests[0]);
            Assert.AreEqual(1, digests.Distinct().Count(), string.Join("\n", digests));
        }

        [Test] public void Bot_Survives_Three_Minutes_At_The_Start_Difficulty_On_Most_Seeds()
        {
            int survived = 0, n = 200; var lost = new List<string>(); long hits = 0;
            for (uint seed = 1; seed <= n; seed++)
            {
                var bot = new Bot();
                var d = bot.PlayEndless(new EndlessDirector(seed, hold: true), 180);
                hits += d.Hits;
                if (!d.Caught) survived++; else if (lost.Count < 8) lost.Add($"seed {seed} at {d.Clock:0.0}s by {d.LossCause}");
            }
            double rate = survived / (double)n;
            TestContext.WriteLine($"start difficulty held (11 m/s, density 0): {survived}/{n} seeds survive 180 s ({rate:P0}), mean hits {hits / (double)n:0.00}; lost: {string.Join("; ", lost)}");

            // the same bot with the normal ramp (speed curve and distance), reported, not asserted
            int rampSurvived = 0; double rampTime = 0;
            for (uint seed = 1; seed <= n; seed++)
            {
                var d = new Bot().PlayEndless(new EndlessDirector(seed), 180);
                if (!d.Caught) rampSurvived++;
                rampTime += d.Clock;
            }
            TestContext.WriteLine($"normal ramp from the menu: {rampSurvived}/{n} seeds survive 180 s, mean time {rampTime / n:0.0} s");
            Assert.Greater(rate, 0.5, "the bot should survive three minutes at the start difficulty on most seeds");
        }

        [Test] public void Doing_Nothing_Gets_Caught_And_Hits_Are_Real()
        {
            double total = 0; int n = 100;
            for (uint seed = 1; seed <= n; seed++)
            {
                var d = new EndlessDirector(seed);
                while (!d.Finished && d.Clock < 300) { d.Update(1f / 60f); d.Events.Clear(); }
                Assert.IsTrue(d.Caught, $"seed {seed}: a runner who never moves must be caught");
                Assert.GreaterOrEqual(d.Hits, 2, "start gap 70, 36 per hit: two quick knocks and Mom has him");
                total += d.Clock;
            }
            TestContext.WriteLine($"no input: caught after {total / n:0.0} s on average");
            int caughtWithoutJumps = 0;
            for (uint seed = 1; seed <= 20; seed++)
            {
                // the same bot, but it never jumps or slides: boxes, rugs, roof gaps and washing lines must catch it
                var d = new Bot { NeverJumpOrSlide = true }.PlayEndless(new EndlessDirector(seed), 300);
                Assert.AreEqual(0, d.Runner.Jumps + d.Runner.Slides);
                if (d.Caught) caughtWithoutJumps++;
            }
            Assert.AreEqual(20, caughtWithoutJumps, "boxes, rugs, roof gaps and washing lines really need the move");
        }

        [Test] public void Powers_Are_Dealt_In_Rotation_And_Only_Help()
        {
            var dealer = new Powers.Dealer(7); var seen = new HashSet<PowerKind>(); var last = PowerKind.None; int dealt = 0;
            for (int i = 0; i < 2000; i++)
            {
                var p = dealer.Next(); if (p == PowerKind.None) continue;
                Assert.AreNotEqual(last, p, "the same power never twice running"); last = p; seen.Add(p); dealt++;
            }
            Assert.AreEqual(Powers.All.Length, seen.Count, "every power comes up");
            Assert.That(dealt, Is.InRange(2000 / 36, 2000 / 24 + 1), "one power every 24 to 36 coins");
            foreach (var p in Powers.All) Assert.AreNotEqual("power_" + p, UiText.Get("power_" + p, Lang.En), "banner for " + p);

            int taken = 0, saves = 0, caughtOn = 0, caughtOff = 0;
            for (uint seed = 1; seed <= 40; seed++)
                foreach (bool lazy in new[] { true, false })
                {
                    // the same runner with and without powers: powers never move the street, so the moves are identical,
                    // and the run with powers is never caught sooner
                    EndlessDirector Run(bool on)
                    {
                        // her live throws come when she is close, and powers keep her further back: they are off here so that
                        // both runs see the same street (with the busier street of runner study v3 she is close often)
                        var d = new EndlessDirector(seed) { PowersOn = on, HitLossMul = .5f, LiveThrowsOn = false, SkyFlightsOn = false };   // long enough lazy runs to meet the powers; the Eid balloons' flight (over the bumpers and puddles the walking kid meets) has its own test, PowersRushTests
                        if (lazy) { while (!d.Finished && d.Clock < 240) { d.Update(1f / 60f); d.Events.Clear(); } return d; }
                        return new Bot { NeverJumpOrSlide = true }.PlayEndless(d, 240);
                    }
                    var with = Run(true); var without = Run(false);
                    Assert.AreEqual(0, without.PowersTaken);
                    // a power that saves a knock moves when the next one lands on the busy street (runner study v3), so the two
                    // catches can fall a few ticks apart either way: "sooner" means by more than a quarter of a second
                    if (with.Caught) Assert.IsTrue(without.Caught && with.Clock >= without.Clock - 0.25, $"seed {seed}: caught sooner with powers"
                        + $" (lazy {lazy}; with: caught at {with.Clock:0.0} s, hits {with.Hits}, {with.LossCause}, powers {with.PowersTaken}, ride knocks {with.RideCrashes}, lane {with.Runner.Lane};"
                        + $" without: {(without.Caught ? "caught at " + without.Clock.ToString("0.0") : "not caught")}, hits {without.Hits}, lane {without.Runner.Lane})");
                    if (!with.Caught && !without.Caught)
                    {
                        Assert.AreEqual(without.Runner.Lane, with.Runner.Lane, $"seed {seed}: powers changed the runner's path");
                        Assert.GreaterOrEqual(with.Gap + 1e-3, without.Gap, $"seed {seed}: less gap with powers");
                    }
                    taken += with.PowersTaken; saves += with.PowerSaves;
                    if (with.Caught) caughtOn++; if (without.Caught) caughtOff++;
                }
            TestContext.WriteLine($"powers: {taken} taken, {saves} hits turned away; caught {caughtOn} with powers vs {caughtOff} without (80 runs)");
            Assert.Greater(taken, 0); Assert.Greater(saves, 0);
            Assert.LessOrEqual(caughtOn, caughtOff);
        }

        [Test] public void Endless_Continues_After_The_Story_With_Its_Own_Clock()
        {
            var story = new Bot().Play(12);
            Assert.IsTrue(story.Finished); Assert.IsFalse(story.Caught);
            var d = EndlessDirector.ContinueFrom(story);
            Assert.AreEqual(0, d.Ticks, "own clock");
            Assert.AreEqual(story.Score, d.Score); Assert.AreEqual(story.Coins, d.Coins); Assert.AreEqual(story.Gap, d.Gap);
            Assert.AreEqual(story.Runner.Lane, d.Runner.Lane);
            Assert.AreEqual(story.Speed, d.Speed, 1e-3, "no jump in speed at the hand-over");
            Assert.AreEqual(SectionKind.Courtyard, d.Plan.Sections[0].Kind);
            Assert.AreEqual(Intensity.Breathing, d.Plan.Sections[0].Intensity);
            Assert.AreEqual(EventKind.None, d.Plan.Sections[0].Event);
            Assert.IsTrue(d.Events.Contains("endless_start:story"));
            var bot = new Bot(); bot.PlayEndless(d, 30);
            Assert.Greater(d.Distance, 30 * RunRules.StartSpeed);
            TestContext.WriteLine($"after story: speed {d.Speed:0.0} m/s, 30 s -> {d.DistanceMetres} m, score {d.Score}, hits {d.Hits}, caught {d.Caught}");
        }

        [Test] public void Events_Fire_In_Rotation_And_Effects_Are_Fair()
        {
            var d = new EndlessDirector(3) { Invulnerable = true };
            var fired = new List<string>(); float gapBefore = 0;
            for (int i = 0; i < 600 * 60; i++)
            {
                if (d.ActiveEvent == null) gapBefore = d.Gap;
                d.Update(1f / 60f);
                foreach (var e in d.Events)
                {
                    if (e.StartsWith("event:")) fired.Add(e);
                    if (e == "event:dad:helper") Assert.Greater(d.Gap, gapBefore - 0.01f, "dad's help never closes the gap");
                    if (e == "event:blackout") Assert.IsTrue(d.Hazards.All(h => h.Lit), "every obstacle stays lit in a blackout");
                }
                d.Events.Clear();
                if (d.Blackout) Assert.IsTrue(d.Hazards.All(h => h.Lit));
            }
            var firstNine = fired.Select(e => e.Split(':')[1]).Where(k => k != "storm" && k != "tetahouse").Take(9).ToList();   // the slipper storm is a boss and Teta's house a calm stop: both come back by design
            Assert.AreEqual(9, firstNine.Distinct().Count(), "the first nine events are nine different ones: " + string.Join(",", firstNine));
            for (int i = 1; i < fired.Count; i++) Assert.AreNotEqual(fired[i - 1].Split(':')[1], fired[i].Split(':')[1], "no event twice in a row");
            TestContext.WriteLine("events in 600 s (seed 3): " + string.Join(", ", fired));
        }

        [Test] public void Restaurant_Shortcut_Pays_Once_When_Taken_Clean()
        {
            int bonuses = 0, restaurants = 0;
            for (uint seed = 1; seed <= 30; seed++)
            {
                var d = new EndlessDirector(seed) { Invulnerable = true };
                var bot = new Bot();
                while (d.Clock < 300)
                {
                    var ahead = d.Plan.SectionAtTime(d.Clock + 2.5);
                    var now = d.Plan.SectionAtTime(d.Clock);
                    bot.WantLane = ahead != null && ahead.Kind == SectionKind.Restaurant ? ahead.Side : now != null && now.Kind == SectionKind.Restaurant ? now.Side : 1;
                    bot.Drive(d); d.Update(1f / 60f); d.Events.Clear();
                }
                restaurants += d.Plan.Sections.Count(s => s.Kind == SectionKind.Restaurant && s.T1 < d.Clock);
                bonuses += d.ShortcutBonuses;
                Assert.LessOrEqual(d.ShortcutBonuses, d.Plan.Sections.Count(s => s.Kind == SectionKind.Restaurant && s.T1 <= d.Clock + 1), "one bonus per shortcut at most");
            }
            TestContext.WriteLine($"shortcut bonuses {bonuses} of {restaurants} restaurant sections");
            Assert.Greater(bonuses, 0);
        }
    }

    public class EndlessSaveAndTextTests
    {
        [Test] public void Best_Distance_And_Coins_Persist()
        {
            var p = new EndlessProgress();
            Assert.IsTrue(p.Record(820, 14));
            Assert.IsFalse(p.Record(400, 6));
            var q = EndlessProgress.Parse(p.Serialize());
            Assert.AreEqual(820, q.BestDistance); Assert.AreEqual(20, q.BankedCoins); Assert.AreEqual(2, q.Runs);
            Assert.AreEqual(0, EndlessProgress.Parse(null).BestDistance);
            Assert.AreEqual(0, EndlessProgress.Parse("garbage;best=-5;coins=x").BestDistance, "bad saves never invent progress");
            Assert.AreEqual(7, EndlessProgress.Parse("v2;best=7;future=1").BestDistance, "a newer save keeps the fields it shares");
        }

        [Test] public void Spanish_French_And_Turkish_Cover_Every_String_With_The_Same_Placeholders()
        {
            var ph = new System.Text.RegularExpressions.Regex(@"\{\d+\}");
            foreach (var l in new[] { Lang.Es, Lang.Fr, Lang.Tr })
            {
                foreach (var k in UiText.Keys)
                {
                    Assert.IsTrue(UiText.Has(k, l), $"{l} missing {k}");
                    string en = UiText.Get(k, Lang.En), t = UiText.Get(k, l);
                    Assert.IsFalse(string.IsNullOrWhiteSpace(t), $"{l} empty {k}");
                    Assert.IsFalse(t.Any(ArabicText.IsRtl), $"{l} has Arabic letters in {k}");
                    Assert.AreEqual(t, ArabicText.Display(t), $"{l} line reordered: {k}");
                    CollectionAssert.AreEquivalent(ph.Matches(en).Cast<System.Text.RegularExpressions.Match>().Select(m => m.Value),
                        ph.Matches(t).Cast<System.Text.RegularExpressions.Match>().Select(m => m.Value), $"{l} placeholders differ in {k}");
                }
                Assert.DoesNotThrow(() => UiText.Format("distance", l, 120));
            }
            Assert.AreEqual("Türkçe", UiText.NativeName(Lang.Tr));
            Assert.AreEqual(5, UiText.AllLangs.Length);
        }

        [Test] public void Arabic_Keeps_Arab_Hero_Names_And_Every_Other_Language_Uses_The_English_Ones()
        {
            var zaid = HeroCatalog.Find("zaid");
            Assert.AreEqual("زيد", zaid.Name(Lang.Ar));
            foreach (var l in new[] { Lang.En, Lang.Es, Lang.Fr, Lang.Tr }) Assert.AreEqual("Zack", zaid.Name(l), l.ToString());
            Assert.AreEqual("Tina", HeroCatalog.Find("tala").Name(Lang.Fr));
            Assert.AreNotEqual(zaid.Desc(Lang.En), zaid.Desc(Lang.Es), "Spanish description is translated");
        }

        [Test] public void Every_String_Has_Arabic_And_English()
        {
            foreach (var k in UiText.Keys)
            {
                string ar = UiText.Get(k, Lang.Ar), en = UiText.Get(k, Lang.En);
                Assert.IsFalse(string.IsNullOrWhiteSpace(ar) || string.IsNullOrWhiteSpace(en), k);
                if (k == "lang_toggle") continue;   // shows the other language's name
                Assert.IsTrue(ar.Any(ArabicText.IsRtl), "Arabic missing for " + k);
                Assert.IsFalse(en.Any(ArabicText.IsRtl), "English has Arabic letters for " + k);
                Assert.AreEqual(en, ArabicText.Display(en), "English lines are not reordered");
            }
            Assert.AreEqual("Distance 120 m", ArabicText.Display(UiText.Format("distance", Lang.En, 120)));
            Assert.IsTrue(ArabicText.Display(UiText.Format("distance", Lang.Ar, 120)).Contains("120"));
            var two = ArabicText.Display("مسكتك!\nالنقاط 5");
            Assert.AreEqual(ArabicText.Visual("مسكتك!"), two.Split('\n')[0], "first line stays on top");
            Assert.AreEqual("Gotcha!\nScore 5", ArabicText.Display("Gotcha!\nScore 5"));
            Assert.AreEqual("event_dad_helper", UiText.ForEvent("event:dad:helper"));
            Assert.AreEqual("event_wedding", UiText.ForEvent("event:wedding"));
            Assert.AreEqual("section_rooftop", UiText.ForSection("section:rooftop:intense"));
            Assert.IsNull(UiText.ForSection("section:straight:breathing"));
            foreach (EventKind e in Enum.GetValues(typeof(EventKind)))
                if (e != EventKind.None && e != EventKind.Dad) Assert.IsNotNull(UiText.ForEvent("event:" + e.ToString().ToLowerInvariant()), e.ToString());
            foreach (HazType h in Enum.GetValues(typeof(HazType)))
                if (!Moves.Harmless(h)) Assert.AreNotEqual("haz_" + h, UiText.Get("haz_" + h, Lang.En), "no name for " + h);
        }
    
        [Test] public void Slipper_Storm_Comes_Back_And_Always_Leaves_A_Lane()
        {
            int storms = 0;
            for (uint seed = 1; seed <= 200; seed++)
            {
                var p = EndlessPlanTests.Planner(seed, seed % 2 == 0); p.PlanUntil(EndlessPlanTests.TenMinutes);
                var list = p.Events.Where(e => e.Kind == EventKind.Storm && e.T0 < EndlessPlanTests.TenMinutes).ToList();
                Assert.GreaterOrEqual(list.Count, 3, $"seed {seed}: the storm should come back during a long run");
                for (int k = 1; k < list.Count; k++) Assert.GreaterOrEqual(list[k].T0 - list[k - 1].T0, EndlessPlanner.StormEvery - 1e-6);
                foreach (var e in list)
                {
                    storms++;
                    var rows = p.Rows.Where(r => r.Tag == "storm" && r.T >= e.T0 && r.T <= e.T1).ToList();
                    Assert.GreaterOrEqual(rows.Count, 4, $"seed {seed}: storm at {e.T0:0.0}s lost its slippers");
                    foreach (var r in rows) { Assert.IsFalse(r.Mandatory); Assert.Greater(r.Warn, 1.2f); }
                }
            }
            TestContext.WriteLine($"200 seeds x 600 s: {storms} slipper storms");
        }

        [Test] public void The_Storm_Starts_And_Ends_With_A_Verdict()
        {
            var d = new EndlessDirector(7) { Invulnerable = true };
            bool start = false, end = false;
            while (d.Clock < 240 && !end)
            {
                d.Step();
                foreach (var e in d.Events) { if (e == "storm_start") start = true; if (start && (e == "storm_survived" || e == "storm_over")) end = true; }
                d.Events.Clear();
            }
            Assert.IsTrue(start && end, "the storm starts and ends with its verdict");
            Assert.AreEqual(d.StormsSurvived * EndlessDirector.StormBonus > 0, d.StormsSurvived > 0);
            TestContext.WriteLine($"storms planned {d.Plan.Storms}, survived {d.StormsSurvived}, hits {d.Hits}");
        }
    }
}
