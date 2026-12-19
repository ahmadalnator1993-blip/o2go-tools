using System;
using System.Collections.Generic;
using System.Linq;
using MomNext.Core;
using NUnit.Framework;

namespace MomNext.Tests
{
    /// The chase cast from the web game (EndlessDirector.Cast.cs, Sections.cs, Cast.cs, UiTextCast.cs).
    public class CastTests
    {
        static readonly List<string> Seen = new List<string>();

        /// Steps the director to clock t, keeping every fired event in Seen.
        static void RunTo(EndlessDirector d, double t)
        {
            while (d.Clock < t - 1e-9 && !d.Finished) { d.Step(); Seen.AddRange(d.Events); d.Events.Clear(); }
        }

        static void PutIn(EndlessDirector d, int lane) { d.Runner.Lane = lane; d.Runner.X = RunRules.LaneX(lane); }

        /// The first seed (from 1) whose run from the menu has the event, with that event.
        /// Street food is off (planned bribes and chips still come) and the kid cannot be caught until the test says so.
        static (EndlessDirector d, PlannedEvent e) WithEvent(EventKind k, Func<EndlessPlanner, PlannedEvent, bool> also = null)
        {
            for (uint seed = 1; seed < 400; seed++)
            {
                var d = new EndlessDirector(seed) { FoodOn = false, Invulnerable = true, PowersOn = false };
                d.Plan.PlanUntil(400);
                var e = d.Plan.Events.FirstOrDefault(x => x.Kind == k && (also == null || also(d.Plan, x)));
                if (e != null) { Seen.Clear(); return (d, e); }
            }
            Assert.Fail("no seed has " + k); return (null, null);
        }

        [Test] public void Aunt_Joins_From_26_Seconds_And_Uncle_From_42_Once_Each()
        {
            for (uint seed = 1; seed <= 300; seed++)
            {
                var p = new EndlessPlanner(seed, 0, 1);
                p.PlanUntil(600);
                var aunt = p.Events.Where(e => e.Kind == EventKind.Aunt).ToList();
                var uncle = p.Events.Where(e => e.Kind == EventKind.Uncle).ToList();
                Assert.AreEqual(1, aunt.Count, $"seed {seed}: the aunt joins once");
                Assert.AreEqual(1, uncle.Count, $"seed {seed}: the uncle joins once");
                Assert.GreaterOrEqual(aunt[0].T0, EndlessPlanner.FirstEventAt - 1e-9);
                Assert.GreaterOrEqual(uncle[0].T0, EndlessPlanner.UncleFrom - 1e-9);
                Assert.AreEqual(aunt[0], p.Events[0], $"seed {seed}: nothing happens before the aunt joins");
                Assert.AreEqual(aunt[0].T0, p.AuntAt, 1e-9);

                var s = new EndlessPlanner(seed, 70, (int)(seed % 3), false, true);
                s.PlanUntil(200);
                Assert.AreEqual(EventKind.Aunt, s.Events[0].Kind, "after the story the aunt joins at the first event");
                Assert.AreEqual(EventKind.Uncle, s.Events[1].Kind, "and the uncle at the second");
            }

            var d = new EndlessDirector(5) { Invulnerable = true };
            d.Plan.PlanUntil(200);
            double u = d.Plan.UncleAt;
            Seen.Clear(); RunTo(d, u + 0.5);
            Assert.IsTrue(d.AuntJoined && d.UncleJoined);
            Assert.AreEqual(1, Seen.Count(x => x == "aunt_join")); Assert.AreEqual(1, Seen.Count(x => x == "uncle_join"));
            Assert.AreEqual(3, d.ChasersUp);
            RunTo(d, u + 60);
            Assert.IsTrue(d.AuntJoined && d.UncleJoined, "they stay for the rest of the run");
        }

        [Test] public void Every_Extra_Chaser_Slows_The_Regain()
        {
            float Regain(bool aunt, bool uncle)
            {
                var d = new EndlessDirector(9) { Invulnerable = true, QuipsOn = false, FoodOn = false };
                d.AuntJoined = aunt; d.UncleJoined = uncle; d.Gap = 50;
                for (int i = 0; i < 120; i++) d.Step();   // the first second of a run from the menu is empty street
                return d.Gap - 50;
            }
            Assert.AreEqual(EndlessDirector.BaseRegain, Regain(false, false), 0.02f);
            Assert.AreEqual(EndlessDirector.BaseRegain - EndlessDirector.ChaserSlow, Regain(true, false), 0.02f);
            Assert.AreEqual(EndlessDirector.BaseRegain - 2 * EndlessDirector.ChaserSlow, Regain(true, true), 0.02f);
        }

        [Test] public void The_Street_Cat_Trips_Mom_And_Never_Blocks_The_Kid()
        {
            for (uint seed = 1; seed <= 300; seed++)
            {
                var p = new EndlessPlanner(seed, 0, 1); p.PlanUntil(600);
                // the cast's cat event never puts a cat in a lane; the only cats there are the play study's strays (#28):
                // one cat in one lane, tagged, stepped round like any obstacle in a lane
                Assert.IsTrue(p.Rows.Where(r => r.Row.Lanes.Any(l => l == HazType.Cat)).All(r => r.Tag == "cat" && r.Row.Lanes.Count(l => l.HasValue) == 1), "no cat in the kid's lanes but a lone stray");
            }
            var (d, e) = WithEvent(EventKind.Cat);
            RunTo(d, e.T0 + 1.0);
            d.Gap = 40;
            RunTo(d, e.T0 + EndlessDirector.CatTripAt + 0.05);
            Assert.Contains("mom_trip:cat", Seen);
            Assert.Greater(d.MomDown, 0);
            Assert.GreaterOrEqual(d.Gap, 40 + EndlessDirector.MomTripGap - 0.1f);
            RunTo(d, e.T0 + EndlessDirector.CatTripAt + EndlessDirector.MomDownTime + 0.1);
            Assert.AreEqual(0, d.MomDown); Assert.Contains("mom_up", Seen);
        }

        [Test] public void Hiding_Keeps_The_Kid_Still_While_Mom_Walks_Past()
        {
            var (d, e) = WithEvent(EventKind.Hide);
            RunTo(d, e.T0 + 0.3);
            PutIn(d, e.Lane); d.Gap = 40;
            RunTo(d, e.T0 + 1.05);
            Assert.IsTrue(d.Hiding, "in the hiding spot's lane the kid hides");
            Assert.IsTrue(Seen.Any(x => x.StartsWith("hide:")));
            int lane = d.Runner.Lane;
            d.Input(lane == 0 ? Act.Right : Act.Left);
            RunTo(d, e.T0 + 1.6);
            Assert.AreEqual(lane, d.Runner.Lane, "no moves while hiding");
            RunTo(d, e.T0 + 1.0 + EndlessDirector.HideTime + 0.1);
            Assert.IsFalse(d.Hiding); Assert.Contains("hide_end", Seen);
            Assert.GreaterOrEqual(d.Gap, 40 + EndlessDirector.HideGap - 1f);

            var (m, f) = WithEvent(EventKind.Hide);
            RunTo(m, f.T0 + 0.3); PutIn(m, (f.Lane + 1) % 3);
            RunTo(m, f.T0 + 1.5);
            Assert.IsFalse(m.Hiding, "another lane runs straight past");
        }

        [Test] public void The_Dabke_Pulls_You_In_Unless_You_Take_The_Free_Lane()
        {
            Func<EndlessPlanner, PlannedEvent, bool> line = (p, x) => p.Rows.Any(r => r.Tag == "wedding" && r.Section == x.Section);
            var (d, e) = WithEvent(EventKind.Wedding, line);
            var row = d.Plan.Rows.First(r => r.Tag == "wedding" && r.Section == e.Section);
            Assert.IsFalse(row.Row.Lanes[e.Lane].HasValue, "the free lane is free");
            Assert.AreEqual(2, row.Row.Lanes.Count(l => l == HazType.Dabke));
            RunTo(d, row.T - 0.5);
            d.Invulnerable = false; PutIn(d, (e.Lane + 1) % 3); d.Gap = 60; int hits = d.Hits;
            RunTo(d, row.T + 0.05);
            Assert.Contains("dabke", Seen); Assert.IsFalse(Seen.Contains("stumble"));
            Assert.Greater(d.DanceLeft, 0); Assert.AreEqual(hits + 1, d.Hits);
            Assert.Less(d.Gap, 60 - EndlessDirector.DanceGap + 0.5f);

            var (g, w) = WithEvent(EventKind.Wedding, line);
            var row2 = g.Plan.Rows.First(r => r.Tag == "wedding" && r.Section == w.Section);
            RunTo(g, row2.T - 0.5); PutIn(g, w.Lane);
            RunTo(g, row2.T + 0.05);
            Assert.Contains("wedding_ok", Seen); Assert.IsFalse(Seen.Contains("dabke"));
        }

        [Test] public void Dad_Runs_With_You_And_Sometimes_Hands_You_Over()
        {
            var (d, e) = WithEvent(EventKind.Dad, (p, x) => x.DadHelps);
            RunTo(d, e.T0 + 1.5); PutIn(d, e.Lane); d.Gap = 40;
            RunTo(d, e.T0 + 2.05);
            Assert.IsTrue(d.DadHolding); Assert.Contains("dad_grab", Seen);
            float g0 = d.Gap;
            RunTo(d, e.T0 + 4.05);
            Assert.Greater(d.Gap, g0 + 2 * (EndlessDirector.DadRate + 0.2f) - 0.5f, "Dad pulls the kid away from Mom");
            RunTo(d, e.T0 + 2.0 + EndlessDirector.DadTime + 0.1);
            Assert.IsFalse(d.DadHolding); Assert.Contains("dad_leave", Seen);

            var (b, f) = WithEvent(EventKind.Dad, (p, x) => !x.DadHelps);
            RunTo(b, f.T0 + 1.5); b.Invulnerable = false; PutIn(b, f.Lane); b.Gap = 90;
            RunTo(b, f.T0 + 2.05);
            Assert.IsTrue(b.DadHolding);
            RunTo(b, f.T0 + 2.0 + EndlessDirector.BetrayAfter - 0.2);
            float before = b.Gap;
            RunTo(b, f.T0 + 2.0 + EndlessDirector.BetrayAfter + 0.1);
            Assert.Contains("dad_ring", Seen); Assert.Contains("dad_betrayal", Seen);
            Assert.IsFalse(b.DadHolding);
            Assert.Less(b.Gap, before - EndlessDirector.BetrayGap + 1f);

            int betray = 0, all = 0;
            for (uint seed = 1; seed <= 400; seed++)
            {
                var p = new EndlessPlanner(seed, 0, 1); p.PlanUntil(600);
                foreach (var x in p.Events.Where(x => x.Kind == EventKind.Dad)) { all++; if (!x.DadHelps) betray++; }
            }
            Assert.That(betray / (double)all, Is.InRange(0.28, 0.42), "about 35 % of dads hand you over");
        }

        [Test] public void The_Football_Knocks_Down_The_Nearest_Chaser()
        {
            var (d, e) = WithEvent(EventKind.Football);
            RunTo(d, e.T0 + 1.5); PutIn(d, e.Lane); d.Gap = 40;
            bool uncle = d.UncleJoined, aunt = d.AuntJoined;
            RunTo(d, e.T0 + 2.05);
            string want = uncle ? "ball_hit:uncle" : aunt ? "ball_hit:aunt" : "ball_hit:mom";
            Assert.Contains(want, Seen);
            if (uncle) Assert.Greater(d.UncleDown, 0); else if (aunt) Assert.Greater(d.AuntDown, 0); else Assert.Greater(d.MomDown, 0);
            Assert.GreaterOrEqual(d.Gap, 40 + (uncle || aunt ? EndlessDirector.RelativeBallGap : EndlessDirector.MomBallGap) - 0.1f);
        }

        [Test] public void The_Sister_Tattles_Until_She_Gets_Food_Or_Tires()
        {
            var (d, e) = WithEvent(EventKind.Sister, (p, x) => p.Pickups.Any(q => q.Food != null && q.Section == x.Section));
            RunTo(d, e.T0 + 0.05);
            Assert.AreEqual(EndlessDirector.SisterTime, d.SisterLeft, 0.1f);
            var food = d.Plan.Pickups.FirstOrDefault(p => p.Food != null && p.Section == e.Section);
            Assert.IsNotNull(food, "her bribes are on the street");
            RunTo(d, food.T - 0.5); PutIn(d, food.Lane);
            RunTo(d, food.T + 0.05);
            Assert.IsTrue(Seen.Any(x => x.StartsWith("sister_bribe:")), "food keeps her quiet");
            Assert.AreEqual(0, d.SisterLeft);

            // left alone she drains the gap and goes home after 13 s
            var (n, f) = WithEvent(EventKind.Sister);
            Assert.Greater(EndlessDirector.SisterRate, EndlessDirector.BaseRegain, "she closes the gap faster than it comes back");
            RunTo(n, f.T0 + 0.05 + EndlessDirector.SisterTime + 0.1);
            Assert.IsTrue(Seen.Contains("sister_tired") || Seen.Any(x => x.StartsWith("sister_bribe:")));
            Assert.AreEqual(0, n.SisterLeft);
        }

        [Test] public void Abu_Samirs_Chips_Are_Noisy()
        {
            var (d, e) = WithEvent(EventKind.Chips, (p, x) => p.Pickups.Any(q => q.Food == "chips" && q.Section == x.Section));
            var chips = d.Plan.Pickups.First(p => p.Food == "chips" && p.Section == e.Section);
            RunTo(d, chips.T - 0.5); PutIn(d, chips.Lane);
            RunTo(d, chips.T + 0.05);
            Assert.Contains("food:chips", Seen); Assert.Contains("noisy", Seen);
            Assert.AreEqual(EndlessDirector.NoisyTime, d.NoisyLeft, 0.1f);
        }

        [Test] public void Um_Mohammad_Stops_Mom_And_Her_Slippers()
        {
            var (d, e) = WithEvent(EventKind.Neighbour);
            RunTo(d, e.T0 + EndlessDirector.NeighbourAt + 0.05);
            Assert.Contains("neighbour_stop", Seen);
            Assert.Greater(d.MomStop, 0);
            float g = d.Gap = 40;
            RunTo(d, e.T0 + EndlessDirector.NeighbourAt + 2.05);
            Assert.Greater(d.Gap, g + 2 * EndlessDirector.NeighbourRate - 0.3f);
        }

        [Test] public void Tetas_Sandal_Means_Kisses_Not_A_Stumble()
        {
            var (d, e) = WithEvent(EventKind.Teta, (p, x) => p.Rows.Any(r => r.Tag == "sandal" && r.Section == x.Section));
            var row = d.Plan.Rows.First(r => r.Tag == "sandal" && r.Section == e.Section);
            int lane = Array.FindIndex(row.Row.Lanes, l => l.HasValue);
            RunTo(d, row.T - 0.3); d.Invulnerable = false; PutIn(d, lane); d.Gap = 60;
            RunTo(d, row.T + 0.05);
            Assert.Contains("kiss", Seen); Assert.IsFalse(Seen.Contains("stumble"));
            Assert.Greater(d.KissLeft, 0);
            Assert.AreEqual(60 - EndlessDirector.KissGap, d.Gap, 1f);
        }

        [Test] public void Mom_Throws_Early_And_Often()
        {
            double firstSum = 0; int seeds = 200, in90 = 0, late = 0;
            for (uint seed = 1; seed <= seeds; seed++)
            {
                var p = new EndlessPlanner(seed, 0, 1); p.PlanUntil(120);
                var mine = p.Rows.Where(r => r.Row.Lanes.Any(l => l == HazType.Throw) && Cast.Thrower(r.Tag) == "mom").Select(r => r.T).OrderBy(t => t).ToList();
                double first = mine.Count > 0 ? mine[0] : 120; firstSum += first; if (first > 30) late++;
                in90 += mine.Count(t => t <= 90);
            }
            TestContext.WriteLine($"Mom's first throw at {firstSum / seeds:0.0} s on average, {in90 / (double)seeds:0.0} of hers in 90 s, {late} of {seeds} runs wait past 30 s");
            Assert.Less(firstSum / seeds, 24, "the first slipper comes early");
            Assert.GreaterOrEqual(in90 / (double)seeds, 3, "she keeps throwing");
            Assert.Less(late, seeds / 10);
        }

        [Test] public void Mom_Throws_In_Busy_Streets_And_Brings_Out_The_Kitchen_After_25_Seconds()
        {
            int weapons = 0, relatives = 0, mom = 0;
            for (uint seed = 1; seed <= 300; seed++)
            {
                var p = new EndlessPlanner(seed, 0, 1); p.PlanUntil(600);
                foreach (var r in p.Rows.Where(r => r.Row.Lanes.Any(l => l == HazType.Throw)))
                {
                    Assert.GreaterOrEqual(r.Warn, Street.LeadFloor - 1e-4f, "every throw is marked (runner study v3: 1.4 s in the first tier down to 0.7 s, never under 0.6 s)");
                    string who = Cast.Thrower(r.Tag), w = Cast.Weapon(r.Tag);
                    if (w != "slipper" && w != "sandal") { weapons++; Assert.GreaterOrEqual(r.T, EndlessPlanner.WeaponsFrom, "no kitchen before 25 s"); Assert.AreEqual("mom", who); }
                    if (who == "aunt") { relatives++; Assert.GreaterOrEqual(r.T, p.AuntAt - 1e-9); }
                    if (who == "uncle") { relatives++; Assert.GreaterOrEqual(r.T, p.UncleAt - 1e-9); }
                    if (who == "mom") mom++;
                }
            }
            TestContext.WriteLine($"300 seeds x 600 s: Mom throws {mom} (kitchen {weapons}), relatives {relatives}");
            Assert.Greater(mom, 0); Assert.Greater(weapons, 0); Assert.Greater(relatives, 0);
            Assert.That(weapons / (double)mom, Is.InRange(0.12, 0.42));   // the arsenal (play study #25) brings each new weapon out once on its own
            Assert.AreEqual("pot", Cast.Weapon("mom:pot")); Assert.AreEqual("mom", Cast.Thrower("mom:pot"));
            Assert.AreEqual("slipper", Cast.Weapon("aunt")); Assert.AreEqual("sandal", Cast.Thrower("sandal"));
        }

        [Test] public void A_Pet_Brings_Extra_Coins_From_The_Next_Lane_And_Never_Changes_The_Run()
        {
            long with = 0, without = 0; int grabs = 0;
            for (uint seed = 1; seed <= 20; seed++)
            {
                var a = new EndlessDirector(seed); a.SetPet(PetKind.Cat);
                var b = new EndlessDirector(seed);
                new Bot().PlayEndless(a, 90); new Bot().PlayEndless(b, 90);
                if (!a.Caught && !b.Caught) Assert.AreEqual(b.Runner.Lane, a.Runner.Lane, "the pet never moves the kid");
                Assert.GreaterOrEqual(a.Coins, b.Coins);
                with += a.Coins; without += b.Coins; grabs += a.PetGrabs;
                Assert.AreEqual(a.Runner.Lane < 2 ? a.Runner.Lane + 1 : 1, a.PetLane);
            }
            TestContext.WriteLine($"coins in 20 x 90 s: {without} alone, {with} with the cat ({grabs} grabs)");
            Assert.Greater(grabs, 0); Assert.Greater(with, without);
            Assert.AreEqual(PetKind.Dog, Cast.ParsePet("dog")); Assert.AreEqual("cat", Cast.PetId(PetKind.Cat));
            Assert.AreEqual(1800, Cast.CatPrice); Assert.AreEqual(2200, Cast.DogPrice);
        }

        [Test] public void Upgrades_Change_The_Run_As_In_The_Web_Game()
        {
            var d = new EndlessDirector(3);
            d.ApplyHero(null);
            d.ApplyUpgrades(new Upgrades { Excuse = 2, Pillow = 2, Ride = 3, Magnet = 2, Food = 5, Dad = 4 });
            Assert.AreEqual(EndlessDirector.BaseExcuses + 2, d.Excuses);
            Assert.AreEqual(2, d.Pillows);
            d.StartRide(RideKind.Bike); Assert.AreEqual(Rides.Seconds(RideKind.Bike) + 3, d.RideLeft, 1e-3);
            Assert.AreEqual(2f, d.Upg.FoodMul, 1e-4);
            Assert.Greater(d.Upg.FoodReach, 1.9f, "level 2 reaches the next lane");
            Assert.Less(new Upgrades { Magnet = 1 }.FoodReach, 1.9f);
            Assert.AreEqual(0, new Upgrades().Pillows); Assert.AreEqual(1, new Upgrades { Pillow = 1 }.Pillows);
            Assert.IsTrue(new Upgrades { Pillow = 3 }.PillowReturns);
            var u = new Upgrades(); u[5] = 9; Assert.AreEqual(Upgrades.Max, u.Dad, "levels are capped");

            // a pillow blocks a slipper hit; without the upgrade the same run stumbles
            for (uint seed = 1; seed < 80; seed++)
            {
                var p = new EndlessDirector(seed) { PowersOn = false, RidesOn = false, PuddlesOn = false };
                p.ApplyUpgrades(new Upgrades { Pillow = 1 });
                Seen.Clear(); bool hitByThrow = false;
                while (!p.Finished && p.Clock < 200 && !hitByThrow)
                {
                    p.Gap = RunRules.MaxGap;   // a runner who never moves, kept in the run until a slipper lands
                    p.Step();
                    foreach (var x in p.Events) if (x == "hit:Throw") hitByThrow = true;
                    Seen.AddRange(p.Events); p.Events.Clear();
                }
                if (!hitByThrow) continue;
                int i = Seen.IndexOf("hit:Throw");
                if (i + 1 < Seen.Count && Seen[i + 1] == "kiss") continue;   // Teta's sandal: kisses, not the pillow
                Assert.AreEqual("pillow_block", Seen[i + 1], $"seed {seed}");
                Assert.AreEqual(0, p.Pillows); Assert.AreEqual(1, p.PillowBlocks);
                return;
            }
            Assert.Fail("no seed with a slipper hit");
        }

        [Test] public void Food_Feeds_The_Score_The_Coins_And_The_Gap()
        {
            int eaten = 0;
            for (uint seed = 1; seed <= 20; seed++)
            {
                var d = new Bot().PlayEndless(new EndlessDirector(seed), 120);
                eaten += d.FoodEaten;
            }
            Assert.Greater(eaten, 0, "food turns up on the street");
            Assert.AreEqual(8, Cast.Foods.Length);
            foreach (var f in Cast.Foods) { Assert.Greater(Cast.FoodPoints(f), 0); Assert.AreNotEqual("food_" + f, UiText.Get("food_" + f, Lang.Ar)); }
            Assert.IsFalse(Cast.Bribes.Contains("chips"));
        }

        [Test] public void Cast_Text_Covers_Every_Language()
        {
            for (int n = 1; n <= CastLines.Count; n++)
                foreach (var l in UiText.AllLangs)
                {
                    Assert.IsFalse(string.IsNullOrWhiteSpace(CastLines.Line(n, l)), $"line {n} {l}");
                    Assert.IsFalse(string.IsNullOrWhiteSpace(CastLines.Line(n, l, true)), $"girl line {n} {l}");
                    bool rtl = CastLines.Line(n, l).Any(ArabicText.IsRtl);
                    Assert.AreEqual(l == Lang.Ar, rtl, $"line {n} {l} script");
                }
            Assert.AreNotEqual(CastLines.Line(1, Lang.Ar), CastLines.Line(1, Lang.Ar, true), "the girl has her own words");
            Assert.AreEqual(CastLines.Line(2, Lang.En), CastLines.Line(2, Lang.En, true));
            Assert.AreEqual("aunt", CastLines.Speaker(10)); Assert.AreEqual("uncle", CastLines.Speaker(11));
            Assert.AreEqual(7, CastLines.Parse("line:7")); Assert.AreEqual(-1, CastLines.Parse("line:99")); Assert.AreEqual(-1, CastLines.Parse("coin"));
            Assert.AreEqual("وخالك كمان!", UiText.Get("event_uncle", Lang.Ar), "the uncle is Mom's brother");
            Assert.AreEqual("Dayın da!", UiText.Get("event_uncle", Lang.Tr));
            foreach (var ev in new[] { "mom_trip:cat", "hide:tank", "hide:box", "hide_end", "dabke", "wedding_ok", "kiss", "sister_bribe:kaak", "sister_tired",
                                       "noisy", "ball_hit:uncle", "ball_hit:aunt", "ball_hit:mom", "dad_grab", "dad_leave", "dad_betrayal", "dad_knock:Box",
                                       "pillow_block", "pillow_back", "neighbour_stop", "ride_hp" })
            {
                var k = UiText.ForCast(ev);
                Assert.IsNotNull(k, ev);
                foreach (var l in UiText.AllLangs) Assert.AreNotEqual(k, UiText.Get(k, l), $"{ev} {l}");
            }
            Assert.IsNull(UiText.ForCast("coin"));
            Assert.AreEqual("event_dad", UiText.ForEvent("event:dad"));
        }

        [Test] public void Cast_Effects_Are_The_Same_At_30_60_120_Hz()
        {
            var digests = new List<string>();
            foreach (int hz in new[] { 30, 60, 120 })
            {
                var d = new EndlessDirector(11); d.SetPet(PetKind.Dog); d.ApplyUpgrades(new Upgrades { Magnet = 3, Pillow = 3, Ride = 3, Excuse = 1, Food = 2, Dad = 2 });
                var bot = new Bot();
                while (d.Ticks < 150 * 120 && !d.Finished)
                {
                    if (d.Ticks % 4 == 0) bot.Drive(d);
                    d.Update(1f / hz);
                }
                digests.Add($"{d.Digest()} hides {d.Hides} grabs {d.DadGrabs} food {d.FoodEaten} pet {d.PetGrabs}");
            }
            TestContext.WriteLine(digests[0]);
            Assert.AreEqual(1, digests.Distinct().Count(), string.Join("\n", digests));
        }

        [Test] public void The_Replay_Of_A_Run_With_Upgrades_And_A_Pet_Is_The_Same_Run()
        {
            for (uint seed = 1; seed <= 6; seed++)
            {
                var up = new Upgrades { Magnet = 2, Pillow = 3, Ride = 1, Excuse = 1, Food = 4, Dad = 2 };
                var d = new EndlessDirector(seed) { Recording = new GhostRecord { Seed = seed, Upg = up, Pet = PetKind.Cat } };
                d.ApplyUpgrades(up); d.SetPet(PetKind.Cat);
                d = new Bot().PlayEndless(d, 120);
                var r = new GhostRunner(d.Recording); r.StepTo(d.Ticks);
                Assert.AreEqual(d.Score, r.Director.Score, $"seed {seed}: same score");
                Assert.AreEqual(d.Coins, r.Director.Coins, $"seed {seed}: same coins");
                Assert.AreEqual(d.PetGrabs, r.Director.PetGrabs, $"seed {seed}: the pet grabs the same");
            }
        }
    }
}
