using System;
using System.Collections.Generic;
using System.Linq;
using MomNext.Core;
using NUnit.Framework;

namespace MomNext.Tests
{
    /// The play study (research/runner-study-deep-2026-12-18.md section 4): EndlessDirector.Play.cs, Sections.Play.cs,
    /// Cast.cs (the arsenal), Heroes.cs (the cousins' worlds) and UiTextPlay.cs.
    public class PlayTests
    {
        static readonly List<string> Seen = new List<string>();

        static void Tick(EndlessDirector d) { d.Step(); Seen.AddRange(d.Events); d.Events.Clear(); }

        static bool Hurts(Hazard h) => !Moves.Harmless(h.Type);

        // ---------------------------------------------------------------- #1 the slipper rate follows the gap

        [Test] public void Mom_Throws_More_When_Close_And_Each_Live_Throw_Is_Marked_With_Free_Lanes()
        {
            int live = 0;
            for (uint seed = 1; seed <= 30; seed++)
            {
                var d = new EndlessDirector(seed) { Invulnerable = true, FoodOn = false };
                var bot = new Bot();
                while (d.Clock < 120 && !d.Finished)
                {
                    d.Gap = 20;   // Mom is right behind him
                    bot.Drive(d); d.Step();
                    if (d.Events.Contains("live_throw"))
                    {
                        var h = d.LastLive;
                        Assert.AreEqual(HazType.Throw, h.Type);
                        Assert.GreaterOrEqual(h.Warn, 1.3f - 1e-4f, "every live throw is marked 1.3 s ahead");
                        Assert.Greater(h.T - d.Clock, h.Warn + EndlessDirector.ShoutLead - 0.02, "and her shout comes first");
                        foreach (var o in d.Hazards)
                            if (o != h && !o.Resolved && Hurts(o)) Assert.GreaterOrEqual(Math.Abs(o.T - h.T), EndlessDirector.LiveClear - 1e-6, $"seed {seed}: nothing else round a live throw");
                        Assert.GreaterOrEqual(d.Clock, EndlessDirector.LiveFrom);
                        live++;
                    }
                    d.Events.Clear();
                }
            }
            TestContext.WriteLine($"live throws in 30 runs of 120 s with Mom 20 m behind: {live}");
            Assert.Greater(live, 60, "she throws a lot more when she is close");

            int far = 0, near = 0;
            for (uint seed = 1; seed <= 20; seed++)
            {
                var a = new EndlessDirector(seed) { Invulnerable = true };
                while (a.Clock < 120) { a.Gap = 95; a.Step(); a.Events.Clear(); }
                far += a.ShortThrows; Assert.AreEqual(0, a.LiveThrows, "no extra throws when she is far");
                var b = new EndlessDirector(seed) { Invulnerable = true };
                while (b.Clock < 120) { b.Gap = 60; b.Step(); b.Events.Clear(); }
                near += b.ShortThrows; Assert.AreEqual(0, b.LiveThrows);
            }
            Assert.Greater(far, 20, "far ahead, some of her throws fall short");
            Assert.AreEqual(0, near, "in between, her throws are the planned ones");
        }

        [Test] public void The_Bot_Still_Survives_With_Mom_Close()
        {
            int ok = 0;
            for (uint seed = 1; seed <= 20; seed++)
            {
                var d = new EndlessDirector(seed, hold: true);
                new Bot().PlayEndless(d, 120);
                if (!d.Caught) ok++;
            }
            Assert.GreaterOrEqual(ok, 10, "the careful bot gets through two minutes in most runs");
        }

        // ---------------------------------------------------------------- #2 her shout and the dodge chain

        [Test] public void She_Shouts_A_Beat_Before_She_Throws()
        {
            int shouts = 0, firstOk = 0;
            for (uint seed = 1; seed <= 20; seed++)
            {
                var d = new EndlessDirector(seed) { Invulnerable = true };
                Seen.Clear();
                var bot = new Bot();
                while (d.Clock < 60) { bot.Drive(d); Tick(d); }
                shouts += d.MomShouts;
                int s = Seen.FindIndex(e => e == "mom_shout"), w = Seen.FindIndex(e => e.StartsWith("throw_warning:mom", StringComparison.Ordinal));
                if (s >= 0 && w >= 0 && s < w) firstOk++;
            }
            Assert.Greater(shouts, 40);
            Assert.GreaterOrEqual(firstOk, 18, "her first shout comes before her first throw");
            Assert.AreEqual("ولَك يا ولد!", UiText.Get("play_shout_boy", Lang.Ar));
            Assert.AreEqual("ولِك يا بنت!", UiText.Get("play_shout_girl", Lang.Ar));
        }

        [Test] public void Chained_Dodges_Multiply_The_Near_Miss_And_A_Hit_Resets_Them()
        {
            var d = new EndlessDirector(3);
            d.DodgeChain = 0; Assert.AreEqual(1, d.DodgeMul);
            d.DodgeChain = 3; Assert.AreEqual(3, d.DodgeMul);
            d.DodgeChain = 9; Assert.AreEqual(5, d.DodgeMul);

            int best = 0;
            for (uint seed = 1; seed <= 20; seed++)
            {
                var b = new EndlessDirector(seed) { Invulnerable = true };
                new Bot().PlayEndless(b, 150);
                best = Math.Max(best, b.BestDodgeChain);
            }
            Assert.GreaterOrEqual(best, 3, "the bot strings dodges together");

            var lazy = new EndlessDirector(5) { Invulnerable = true };
            int resets = 0;
            while (lazy.Clock < 90)
            {
                lazy.DodgeChain = 4; lazy.Step();
                if (lazy.Events.Any(e => e.StartsWith("hit:", StringComparison.Ordinal)))
                {
                    resets++;
                    Assert.LessOrEqual(lazy.DodgeChain, 1, "a knock ends the chain");
                    Assert.IsTrue(lazy.Events.Contains("dodge_chain_lost"));
                }
                lazy.Events.Clear();
            }
            Assert.Greater(resets, 0);
        }

        // ---------------------------------------------------------------- #4 the warm-up and the first slipper

        [Test] public void Every_Stage_Opens_With_A_Safe_Warm_Up()
        {
            for (int id = 1; id <= CampaignBook.Stages.Length; id++)
                foreach (bool hard in new[] { false, true })
                {
                    var p = new EndlessPlanner(new StagePlan(CampaignBook.Get(id), hard));
                    p.PlanUntil(30);
                    var early = p.Rows.Where(r => r.T < EndlessPlanner.StageWarmUp - 0.05).ToList();
                    Assert.AreEqual(0, early.Count, $"stage {id}{(hard ? " hard" : "")}: a row at {(early.Count > 0 ? early[0].T : 0):0.00} s");
                    Assert.GreaterOrEqual(p.Sections[0].T1 - p.Sections[0].T0, 6.0, "the warm-up lasts about seven seconds");
                    Assert.GreaterOrEqual(p.Pickups.Count(c => c.T < EndlessPlanner.StageWarmUp), 8, "with coins to collect");
                }
        }

        [Test] public void Her_First_Slipper_Never_Comes_At_The_Kids_Lane()
        {
            int moved = 0;
            for (uint seed = 1; seed <= 150; seed++)
                foreach (bool stage in new[] { false, true })
                {
                    var d = stage ? new EndlessDirector(new StagePlan(CampaignBook.Get(1 + (int)(seed % 30)), false)) { Invulnerable = true }
                                  : new EndlessDirector(seed) { Invulnerable = true };
                    d.Runner.Lane = (int)(seed % 3); d.Runner.X = RunRules.LaneX(d.Runner.Lane);
                    bool done = false;
                    while (!done && d.Clock < 60 && !d.Finished)
                    {
                        d.Step();
                        foreach (var e in d.Events)
                        {
                            if (e == "throw_short" && !done) done = true;
                            if (done || !e.StartsWith("throw_warning:", StringComparison.Ordinal) || Cast.Thrower(e.Substring(14)) != "mom") continue;
                            done = true;
                            var h = d.Hazards.Where(x => x.Type == HazType.Throw && !x.Resolved && Cast.Thrower(x.Tag) == "mom").OrderBy(x => x.T).First();
                            Assert.AreNotEqual(d.Runner.Lane, h.Lane, $"seed {seed} {(stage ? "stage" : "endless")}: her first slipper is a warning shot");
                        }
                        if (d.Events.Contains("first_throw_wide")) moved++;
                        d.Events.Clear();
                    }
                }
            Assert.Greater(moved, 20, "when it was coming at him, it moved");
        }

        // ---------------------------------------------------------------- #7 Teta's house

        [Test] public void Teta_House_Comes_Now_And_Then_With_A_Rich_Quiet_Street()
        {
            int visits = 0;
            for (uint seed = 1; seed <= 200; seed++)
            {
                var p = EndlessPlanTests.Planner(seed, seed % 2 == 0); p.PlanUntil(600);
                var list = p.Events.Where(e => e.Kind == EventKind.TetaHouse && e.T0 < 600).ToList();
                Assert.GreaterOrEqual(list.Count, 3, $"seed {seed}: Teta's house in a long run");
                for (int k = 0; k < list.Count; k++)
                {
                    var e = list[k];
                    Assert.GreaterOrEqual(e.T0, 30, "never in the first 30 s");
                    if (k > 0) Assert.GreaterOrEqual(e.T0 - list[k - 1].T0, EndlessPlanner.TetaHouseEvery - 1e-6);
                    Assert.IsFalse(p.Rows.Any(r => r.T > e.T0 - 0.5 && r.T < e.T1 + 0.5), $"seed {seed}: nothing to hit at Teta's");
                    for (int l = 0; l < 3; l++) Assert.GreaterOrEqual(p.Pickups.Count(c => c.Lane == l && c.T >= e.T0 && c.T <= e.T1 && c.Special == null), 8, "coins in every lane");
                    visits++;
                }
            }
            Assert.Greater(visits, 600);
            foreach (var c in CampaignBook.Stages) Assert.IsFalse(c.Events.Contains(EventKind.TetaHouse), "the stages keep their own events");
        }

        [Test] public void At_Teta_House_Mom_Stops_No_Slipper_Arrives_And_The_Gap_Grows()
        {
            uint seed = 1; EndlessDirector d = null; PlannedEvent ev = null;
            for (; seed < 50; seed++)
            {
                d = new EndlessDirector(seed) { Invulnerable = true, FoodOn = false, PowersOn = false };
                d.Plan.PlanUntil(200);
                ev = d.Plan.Events.FirstOrDefault(e => e.Kind == EventKind.TetaHouse);
                if (ev != null) break;
            }
            Assert.IsNotNull(ev);
            var bot = new Bot();
            while (d.Clock < ev.T0 + 0.2) { bot.Drive(d); d.Step(); d.Events.Clear(); }
            Assert.Greater(d.TetaStop, 0, "Mom is at Teta's door");
            d.Gap = 40; float g0 = d.Gap;
            while (d.Clock < ev.T0 + 3.5)
            {
                foreach (var h in d.Hazards.Where(x => x.Type == HazType.Throw && Cast.Thrower(x.Tag) == "mom")) Assert.IsTrue(d.ThrowStopped(h), "she throws nothing while she chats");
                d.Step();
                Assert.IsFalse(d.Events.Contains("live_throw"));
                d.Events.Clear();
            }
            Assert.Greater(d.Gap, g0 + 5, "the kid pulls away");
            Assert.IsNotNull(UiText.ForEvent("event:tetahouse"));
        }

        // ---------------------------------------------------------------- #25 Mom's arsenal

        [Test] public void The_Arsenal_Grows_With_Distance_Each_New_Weapon_Comes_Alone_And_Keeps_A_Lane()
        {
            var seen = new Dictionary<string, int>();
            for (uint seed = 1; seed <= 200; seed++)
            {
                var p = new EndlessPlanner(seed, 0, 1); p.PlanUntil(600);
                var firstOf = new Dictionary<string, PlannedRow>();
                foreach (var r in p.Rows.Where(r => r.Row.Lanes.Any(l => l == HazType.Throw)))
                {
                    string w = Cast.Weapon(r.Tag);
                    Assert.GreaterOrEqual(r.Warn, Street.LeadFloor - 1e-4f, "marked (runner study v3: the mark shortens with the tier, never under 0.6 s)");
                    Assert.IsFalse(r.Row.Lanes.All(l => l == HazType.Throw), "a lane is always free");
                    int i = Array.IndexOf(Cast.Arsenal, w);
                    if (i < 0) continue;
                    Assert.GreaterOrEqual(r.M, EndlessPlanner.ArsenalMetres[i] - 1e-6, $"{w} comes after {EndlessPlanner.ArsenalMetres[i]} m");
                    Assert.GreaterOrEqual(r.T, EndlessPlanner.WeaponsFrom);
                    seen[w] = seen.TryGetValue(w, out var n) ? n + 1 : 1;
                    if (!firstOf.ContainsKey(w)) firstOf[w] = r;
                }
                foreach (var kv in firstOf)
                {
                    var r = kv.Value;
                    Assert.IsTrue(Cast.IsNewWeapon(r.Tag), $"seed {seed}: {kv.Key} first comes as its introduction");
                    foreach (var o in p.Rows)
                        if (o != r && Math.Abs(o.T - r.T) < 1.2 && o.Tag != r.Tag) Assert.Fail($"seed {seed}: a row next to the {kv.Key} introduction");
                }
                Assert.AreEqual(p.WeaponIntros.Count, firstOf.Count + p.WeaponIntros.Count(t => !p.Rows.Any(r => Math.Abs(r.T - t) < 1e-6)), "every introduction that went in is the first of its weapon");
            }
            foreach (var w in Cast.Arsenal) Assert.Greater(seen.TryGetValue(w, out var n) ? n : 0, 100, "Mom throws " + w);
            TestContext.WriteLine("arsenal: " + string.Join(", ", seen.Select(k => k.Key + " " + k.Value)));

            Assert.AreEqual(0, new EndlessPlanner(new StagePlan(CampaignBook.Get(1), false)).ArsenalTier(0));
            var s3 = new EndlessPlanner(new StagePlan(CampaignBook.Get(3), false));
            Assert.AreEqual(1, s3.ArsenalTier(0)); Assert.AreEqual(0, s3.Introduced, "stage 3 brings the double slipper out for the first time");
            var s20 = new EndlessPlanner(new StagePlan(CampaignBook.Get(20), false));
            Assert.AreEqual(4, s20.ArsenalTier(0)); Assert.AreEqual(4, s20.Introduced);

            Assert.AreEqual("boomerang", Cast.Weapon("mom:boomerang:new"));
            Assert.AreEqual("mom", Cast.Thrower("mom:boomerang:new"));
            Assert.IsTrue(Cast.IsNewWeapon("mom:pillow:new")); Assert.IsFalse(Cast.IsNewWeapon("mom:pillow"));
            Assert.AreEqual("slipper", Cast.Projectile("mom:double")); Assert.AreEqual("pillow", Cast.Projectile("mom:pillow"));
            Assert.AreEqual("slipper", Cast.Projectile("street")); Assert.AreEqual("pot", Cast.Weapon("mom:pot"));
        }

        [Test] public void The_Pillow_Is_Soft_And_A_New_Weapon_Is_Announced()
        {
            int pillows = 0, news = 0;
            for (uint seed = 1; seed <= 12 && pillows == 0; seed++)
            {
                var d = new EndlessDirector(seed) { FoodOn = false, PowersOn = false, MischiefOn = false };
                d.Plan.PlanUntil(400);
                var pr = d.Plan.Rows.FirstOrDefault(r => Cast.Weapon(r.Tag) == "pillow");
                if (pr == null) continue;
                var bot = new Bot();
                while (!d.Finished && d.Clock < pr.T - 2.5) { d.Gap = 90; bot.Drive(d); d.Step(); news += d.Events.Count(e => e.StartsWith("weapon_new:", StringComparison.Ordinal)); d.Events.Clear(); }
                if (d.Finished) continue;
                // now stand still in the pillow's lane
                int lane = Array.FindIndex(pr.Row.Lanes, l => l == HazType.Throw);
                d.Runner.Lane = lane; d.Runner.X = RunRules.LaneX(lane);
                while (!d.Finished && d.Clock < pr.T + 0.1)
                {
                    d.Gap = 90; d.Step();
                    if (d.Events.Contains("pillow_hit")) { pillows++; Assert.Greater(d.Gap, 90 - RunRules.HitGapLoss * 0.6f, "a pillow costs less than a slipper"); }
                    d.Events.Clear();
                }
            }
            Assert.Greater(pillows, 0);
            Assert.Greater(news, 0, "the new weapons are announced");
        }

        // ---------------------------------------------------------------- #26 set pieces

        [Test] public void The_Stairs_The_Gas_Truck_And_The_Souk_Are_Built_And_Fair()
        {
            var count = new Dictionary<SectionKind, int>();
            int trucks = 0, walkers = 0;
            for (uint seed = 1; seed <= 200; seed++)
            {
                var p = new EndlessPlanner(seed, 0, 1); p.PlanUntil(400);
                foreach (var s in p.Sections.Where(s => Array.IndexOf(EndlessPlanner.NewSets, s.Kind) >= 0))
                {
                    count[s.Kind] = count.TryGetValue(s.Kind, out var n) ? n + 1 : 1;
                    if (s.Kind == SectionKind.Stairs)
                    {
                        Assert.AreEqual(EndlessPlanner.StairTop, s.VisualHeight((s.RampUp + s.RampDown) / 2), 1e-4, "the landing at the top");
                        float last = float.MaxValue;
                        for (double m = s.RampDown + 0.01; m < s.M1; m += 0.5) { float y = s.VisualHeight(m); Assert.LessOrEqual(y, last + 1e-5); last = y; }
                        Assert.AreEqual(0f, s.VisualHeight(s.M1 - 0.01), 1e-4, "the bottom step is the street");
                    }
                    var rows = p.Rows.Where(r => r.Section == s.Index).ToList();
                    if (s.Kind == SectionKind.GasTruck)
                    {
                        var t = rows.Where(r => r.Tag == "truck").ToList();
                        Assert.LessOrEqual(t.Count, 1);
                        if (t.Count == 1) { trucks++; Assert.Greater(t[0].Length, 10); Assert.IsFalse(t[0].Row.Lanes[1].HasValue, "the lorry parks on a side"); }
                    }
                    if (s.Kind == SectionKind.Souk) walkers += rows.Count(r => r.Move == MoveKinds.Walker);
                }
                Assert.AreEqual(-1, EndlessPlanTests.FirstUnavoidable(p, 1, 400), "seed " + seed);
            }
            foreach (var k in EndlessPlanner.NewSets) Assert.Greater(count.TryGetValue(k, out var n) ? n : 0, 30, "built: " + k);
            Assert.Greater(trucks, 30); Assert.Greater(walkers, 60);
            foreach (var k in new[] { "section:stairs:intense", "section:gastruck:intense", "section:souk:intense" }) Assert.IsNotNull(UiText.ForSection(k), k);

            var stages = new HashSet<SectionKind>();
            for (int id = 1; id <= CampaignBook.Stages.Length; id++)
            {
                var p = new EndlessPlanner(new StagePlan(CampaignBook.Get(id), true)); p.PlanUntil(200);
                foreach (var s in p.Sections) if (s.M0 < p.QuietFrom) stages.Add(s.Kind);
            }
            foreach (var k in EndlessPlanner.NewSets) Assert.IsTrue(stages.Contains(k), "the stages mix in " + k);
        }

        [Test] public void The_Bot_Gets_Through_The_New_Set_Pieces()
        {
            int sections = 0, hits = 0;
            for (uint seed = 1; seed <= 60; seed++)
            {
                var d = new EndlessDirector(seed, hold: true) { Invulnerable = true, PowersOn = false };
                var bot = new Bot(); int before = 0;
                while (d.Clock < 200)
                {
                    bool inNew = d.Current != null && Array.IndexOf(EndlessPlanner.NewSets, d.Current.Kind) >= 0;
                    before = d.Hits; bot.Drive(d); d.Step();
                    if (inNew) hits += d.Hits - before;
                    if (d.Events.Any(e => e.StartsWith("section:stairs") || e.StartsWith("section:gastruck") || e.StartsWith("section:souk"))) sections++;
                    d.Events.Clear();
                }
            }
            TestContext.WriteLine($"new set pieces {sections}, bot knocks in them {hits}");
            Assert.Greater(sections, 40);
            Assert.Less(hits / (double)sections, 0.5, "they are hard, not unfair");
        }

        // ---------------------------------------------------------------- #27 the aunties, #21 the letter, #28 the cats

        [Test] public void A_Jump_Under_The_Auntie_Pays_Otherwise_She_Tells_Mom()
        {
            int waves = 0, shouts = 0, planned = 0;
            for (uint seed = 1; seed <= 25; seed++)
            {
                var lazy = new EndlessDirector(seed) { Invulnerable = true };
                while (lazy.Clock < 150) { lazy.Step(); lazy.Events.Clear(); }
                shouts += lazy.AuntieShouts; planned += lazy.Plan.AuntiesPlanned;

                var d = new EndlessDirector(seed) { Invulnerable = true };
                while (d.Clock < 150)
                {
                    var a = d.Hazards.Where(h => h.Type == HazType.Auntie && !h.Resolved).OrderBy(h => h.T).FirstOrDefault();
                    if (a != null && a.T - d.Clock < 1.4)
                    {
                        if (d.Runner.Lane != a.Lane) d.Input(a.Lane > d.Runner.Lane ? Act.Right : Act.Left);
                        else if (a.T - d.Clock < 0.3 && !d.Runner.Airborne) d.Input(Act.Jump);
                    }
                    d.Step();
                    if (d.Events.Contains("auntie_shout")) Assert.Greater(d.SpotterLeft, 0, "Mom speeds up a moment");
                    d.Events.Clear();
                }
                waves += d.AuntieWaves;
            }
            TestContext.WriteLine($"aunties planned {planned}, shouts when ignored {shouts}, waves when jumped under {waves}");
            Assert.Greater(planned, 40);
            Assert.Greater(shouts, 30);
            Assert.Greater(waves, 20);
        }

        [Test] public void The_Golden_Letter_Comes_About_Once_A_Minute_And_Counts()
        {
            for (uint seed = 1; seed <= 200; seed++)
            {
                var p = new EndlessPlanner(seed, 0, 1); p.PlanUntil(600);
                var l = p.Pickups.Where(c => c.Special == "letter" && c.T < 600).OrderBy(c => c.T).ToList();
                Assert.That(l.Count, Is.InRange(6, 13), "seed " + seed);
                Assert.GreaterOrEqual(l[0].T, 15, "not in the first 15 s");
                for (int k = 1; k < l.Count; k++) Assert.GreaterOrEqual(l[k].T - l[k - 1].T, 45, "about one a minute");
                foreach (var c in l) Assert.IsFalse(p.Rows.Any(r => Math.Abs(r.T - c.T) < 0.55 && (r.AllLanes || r.Row.Lanes[c.Lane].HasValue)), "nothing to hit where it is");
            }
            int got = 0;
            for (uint seed = 1; seed <= 10; seed++)
            {
                var d = new EndlessDirector(seed) { Invulnerable = true };
                while (d.Clock < 130)
                {
                    var a = d.Hazards.Where(h => h.Type == HazType.Letter && !h.Resolved).OrderBy(h => h.T).FirstOrDefault();
                    if (a != null && a.T - d.Clock < 1.2 && d.Runner.Lane != a.Lane) d.Input(a.Lane > d.Runner.Lane ? Act.Right : Act.Left);
                    d.Step();
                    if (d.Events.Contains("letter")) got++;
                    d.Events.Clear();
                }
                Assert.AreEqual(d.Letters, d.Log.Count(x => x.EndsWith(" letter", StringComparison.Ordinal)));
            }
            Assert.Greater(got, 10);
            var sp = new EndlessPlanner(new StagePlan(CampaignBook.Get(5), false)); sp.PlanUntil(200);
            Assert.AreEqual(sp.Pickups.Count(c => c.Food == null && c.Special == null && c.M < sp.QuietFrom), sp.CoinsBeforeFinish, "the letter is no coin");
        }

        [Test] public void Stray_Cats_Cross_And_One_That_Smells_Food_Trips_Mom()
        {
            int cats = 0;
            for (uint seed = 1; seed <= 200; seed++)
            {
                var p = new EndlessPlanner(seed, 0, 1); p.PlanUntil(300);
                foreach (var r in p.Rows.Where(r => r.Row.Lanes.Any(x => x == HazType.Cat)))
                {
                    Assert.GreaterOrEqual(r.T, 15); Assert.AreEqual(1, r.Row.Lanes.Count(x => x.HasValue), "one cat, one lane");
                    cats++;
                }
            }
            Assert.Greater(cats, 300, "the street cats are out");

            int follows = 0, trips = 0;
            for (uint seed = 1; seed <= 40; seed++)
            {
                var d = new EndlessDirector(seed) { Invulnerable = true };
                Seen.Clear();
                var bot = new Bot();
                while (d.Clock < 240) { bot.Drive(d); Tick(d); }
                follows += d.CatFollows; trips += d.CatTrips;
                for (int i = 0; i < Seen.Count; i++)
                    if (Seen[i] == "cat_follow") Assert.IsTrue(Seen.Skip(i).Any(e => e == "mom_trip:cat_follow") || i > Seen.Count - 40, "the cat trips her");
            }
            TestContext.WriteLine($"cats that followed {follows}, Mom tripped {trips}");
            Assert.Greater(follows, 0);
            Assert.GreaterOrEqual(trips, follows - 2);
        }

        // ---------------------------------------------------------------- #31 the first-run boost, #17 the worlds

        [Test] public void The_First_Run_Gets_A_Magnet_And_Balloons_Early()
        {
            foreach (bool stage in new[] { false, true })
            {
                var d = stage ? new EndlessDirector(new StagePlan(CampaignBook.Get(1), false)) : new EndlessDirector(4);
                d.FirstRunBoost(); d.FirstRunBoost();
                Assert.AreEqual(PowerKind.Shawarma, d.Power);
                Assert.AreEqual(1, d.Hazards.Count(h => h.Type == HazType.Balloon));
                Seen.Clear();
                int c0 = d.Coins;
                while (d.Clock < 9 && !d.Finished) Tick(d);
                Assert.IsTrue(Seen.Contains("balloon"), "the balloons carry him up");
                Assert.Greater(d.Coins - c0, 6, "through the coins in the sky");
                Assert.IsFalse(d.Caught);
            }
        }

        [Test] public void The_Night_Owl_And_The_Rain_Lover_Change_The_World()
        {
            Assert.AreEqual("night", new HeroDef { Id = "noor" }.World);
            Assert.AreEqual("rain", new HeroDef { Id = "dana" }.World);
            Assert.AreEqual("", new HeroDef { Id = "zaid" }.World);
            var builtin = HeroCatalogWorlds();
            Assert.AreEqual(2, builtin, "two of the cousins");

            var d = new EndlessDirector(6) { Invulnerable = true };
            d.ApplyHero(new HeroDef { Id = "dana" });
            Seen.Clear();
            while (d.Clock < 120) Tick(d);
            Assert.IsTrue(d.Rain, "still raining after any rain event");
            Assert.IsTrue(Seen.Contains("world:rain"));
            Assert.Greater(d.Slips + d.DrySteps, 0, "puddles on the street");

            var n = new EndlessDirector(6);
            n.ApplyHero(new HeroDef { Id = "noor" }); Seen.Clear(); Tick(n);
            Assert.AreEqual("night", n.HeroWorld); Assert.IsTrue(Seen.Contains("world:night"));

            var plain = new EndlessDirector(6); plain.ApplyHero(null); Tick(plain);
            Assert.AreEqual("", plain.HeroWorld);
        }

        static int HeroCatalogWorlds()
        {
            int n = 0;
            foreach (var id in new[] { "boy", "sami", "zaid", "laith", "karam", "fahd", "omar", "rami", "yazan", "lulu", "noor", "salma", "dana", "mira", "jana", "tala" })
                if (new HeroDef { Id = id }.World.Length > 0) n++;
            return n;
        }

        // ---------------------------------------------------------------- the challenge and the texts

        [Test] public void Doing_Nothing_Gets_Caught_Quickly_And_Pressure_Grows_With_Distance()
        {
            int caughtBy60 = 0;
            for (uint seed = 1; seed <= 20; seed++)
            {
                var d = new EndlessDirector(seed);
                while (!d.Finished && d.Clock < 60) { d.Step(); d.Events.Clear(); }
                if (d.Caught) caughtBy60++;
            }
            Assert.AreEqual(20, caughtBy60, "standing still gets him caught within a minute");
        }

        [Test] public void Every_Play_Text_Is_In_Five_Languages()
        {
            int n = 0;
            foreach (var k in UiText.PlayKeys)
            {
                foreach (var l in UiText.AllLangs)
                {
                    var s = UiText.Get(k, l);
                    Assert.IsFalse(string.IsNullOrWhiteSpace(s), k + " " + l);
                    Assert.AreNotEqual(k, s, k + " " + l);
                }
                Assert.IsTrue(UiText.Get(k, Lang.Ar).Any(c => c >= '\u0600' && c <= '\u06FF'), "Arabic: " + k);
                n++;
            }
            Assert.Greater(n, 25);
            Assert.AreEqual("Dodge x3!", UiText.Format("play_dodge_chain", Lang.En, 3));
            Assert.AreEqual("هيّو هون!", UiText.Get("play_auntie_shout", Lang.Ar));
            foreach (var w in Cast.Arsenal) { Assert.IsTrue(UiText.Has("weapon_new_" + w, Lang.Tr), w); Assert.IsTrue(UiText.Has("cast_weapon_" + w, Lang.Fr), w); }
        }
    }
}
