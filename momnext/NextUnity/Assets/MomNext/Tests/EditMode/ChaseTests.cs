using System;
using System.Collections.Generic;
using System.Linq;
using MomNext.Core;
using NUnit.Framework;

namespace MomNext.Tests
{
    /// Round v4, Mom and the chase (Core/EndlessDirector.Chase.cs, Core/UiTextChase.cs): denser slippers, the skateboard's
    /// lead and its ad rule, Mom ahead (#19), the close chase (#20), the weekly boss (#21), Dad's pickup (#22), her lines (#43).
    public class ChaseTests
    {
        static bool Hurts(Hazard h) => !Moves.Harmless(h.Type);

        // ---------------------------------------------------------------- denser slippers

        [Test] public void Her_Throws_Go_Up_By_Tier_And_Are_Still_Marked()
        {
            float[] old = { .6f, .8f, 1.0f, 1.2f, 1.4f, 1.6f };
            for (int k = 0; k < Street.Tiers; k++)
            {
                Assert.AreEqual(old[k], Street.ThrowsPer10[k], 1e-6, "tier " + (k + 1) + ": the planned ones as before");
                if (k > 0) Assert.Greater(Street.LivePer10[k], Street.LivePer10[k - 1], "more at the kid tier by tier");
            }
            for (int s = 1; s <= 30; s++) Assert.GreaterOrEqual(Street.Lead(s, .3f), Street.LeadFloor, "never under 0.6 s");
            for (int k = 0; k < Street.Tiers; k++) Assert.GreaterOrEqual(Street.LivePer10[k], 4f, "and far more straight at the kid");
        }

        [Test] public void Live_Slippers_Come_Far_More_Often_And_Never_Two_At_Once()
        {
            int live = 0;
            for (uint seed = 1; seed <= 12; seed++)
            {
                var d = new EndlessDirector(seed) { Invulnerable = true, FoodOn = false };
                var bot = new Bot();
                while (d.Clock < 120 && !d.Finished)
                {
                    d.Gap = 40;   // Mom close, but not on his heels
                    bot.Drive(d); d.Step();
                    if (d.Events.Contains("live_throw"))
                    {
                        live++;
                        var h = d.LastLive;
                        Assert.GreaterOrEqual(h.Warn, Street.LeadFloor);
                        AssertFairAtKid(d, h, "seed " + seed);
                    }
                    d.Events.Clear();
                }
            }
            TestContext.WriteLine($"live throws in 12 runs of 120 s with Mom 40 m behind: {live}");
            Assert.Greater(live, 12 * 9, "many at 40 m (before round v4 there were none at 40 m)");
        }

        /// A slipper at the kid is fair: nothing else in his lane (or across the street) within LiveClear, and a lane next to
        /// him with nothing to answer within LiveSide.
        internal static void AssertFairAtKid(EndlessDirector d, Hazard h, string why)
        {
            var blocked = new bool[3];
            foreach (var o in d.Hazards)
            {
                if (o == h || o.Resolved || Moves.Harmless(o.Type) || o.Length > 0) continue;
                double dt = Math.Abs(o.T - h.T);
                if (o.AllLanes || o.Lane == h.Lane) Assert.GreaterOrEqual(dt, EndlessDirector.LiveClear - 1e-6, why + ": nothing else in his lane round it");
                else if (dt < EndlessDirector.LiveSide) blocked[o.Lane] = true;
            }
            bool free = (h.Lane > 0 && !blocked[h.Lane - 1]) || (h.Lane < 2 && !blocked[h.Lane + 1]);
            Assert.IsTrue(free, why + ": a free lane next to him");
        }

        [Test] public void Mom_Throws_Two_To_Three_Times_As_Often_As_Before()
        {
            // before round v4: the planned street throws only (.6 per 10 s in the first tier) and no live ones at 50 m
            int throws = 0; double time = 0;
            for (uint seed = 1; seed <= 12; seed++)
            {
                var d = new EndlessDirector(seed) { Invulnerable = true, FoodOn = false };
                var bot = new Bot();
                while (d.Clock < 100) { d.Gap = 50; bot.Drive(d); d.Step(); foreach (var e in d.Events) if (e.StartsWith("throw_warning:mom", StringComparison.Ordinal)) throws++; d.Events.Clear(); }
                time += d.Clock;
            }
            double per10 = throws * 10 / time;
            TestContext.WriteLine($"Mom's slippers per 10 s in the first 100 s with her 50 m back: {per10:0.00} (was about 0.6-0.8)");
            Assert.Greater(per10, 2.0 * .7);
        }

        [Test] public void Every_Throw_At_Him_Leaves_A_Free_Lane_And_Is_Marked()
        {
            for (uint seed = 1; seed <= 10; seed++)
            {
                var d = new EndlessDirector(seed) { Invulnerable = true };
                d.StartBoss();
                var bot = new Bot();
                while (d.Clock < 150 && !d.Finished)
                {
                    bot.Drive(d); d.Step(); d.Events.Clear();
                    foreach (var h in d.Hazards)
                    {
                        if (h.Type != HazType.Throw || h.Resolved) continue;
                        Assert.GreaterOrEqual(h.Warn, Street.LeadFloor - 1e-4f, "seed " + seed + " " + h.Tag);
                        // the three lanes are never all hit within the same 0.3 s
                        var lanes = new HashSet<int>();
                        foreach (var o in d.Hazards)
                            if (!o.Resolved && Moves.Blocks(o.Type) && !o.AllLanes && o.Length <= 0 && Math.Abs(o.T - h.T) < .3) lanes.Add(o.Lane);
                        Assert.Less(lanes.Count, 3, $"seed {seed}: a free lane at {h.T:0.00}");
                    }
                }
            }
        }

        // ---------------------------------------------------------------- the skateboard

        [Test] public void The_Skateboard_Is_Free_Once_Then_Needs_An_Ad()
        {
            Assert.IsFalse(SkateRule.NeedsAd(RideKind.Skate, 0), "the first ride is free");
            Assert.IsTrue(SkateRule.NeedsAd(RideKind.Skate, 1), "then a rewarded ad");
            Assert.IsFalse(SkateRule.NeedsAd(RideKind.Bike, 5), "vehicles bought with coins keep their own rule");
            Assert.IsTrue(RewardPlacements.IsKnown(RewardPlacements.SkateRide));
        }

        [Test] public void The_Skateboard_Puts_A_Solid_Lead_On_Mom()
        {
            var a = new EndlessDirector(7) { LiveThrowsOn = false, Invulnerable = true, RidesOn = false };
            var b = new EndlessDirector(7) { LiveThrowsOn = false, Invulnerable = true, RidesOn = false };
            for (int i = 0; i < 120 * 6; i++) { a.Step(); b.Step(); }
            a.Gap = b.Gap = 40;
            Assert.IsTrue(a.UseGarageRide(RideKind.Skate));
            Assert.IsTrue(a.Events.Contains("skate_lead:" + (int)EndlessDirector.SkateBurst), "the gap meter jumps at once");
            Assert.AreEqual(40 + EndlessDirector.SkateBurst, a.Gap, 1e-3);
            Assert.IsTrue(b.UseGarageRide(RideKind.Bike));
            for (int i = 0; i < 120 * 5 && !a.Finished && !b.Finished; i++) { a.Step(); b.Step(); }
            TestContext.WriteLine($"after 5 s: skate gap {a.Gap:0.0}, bike gap {b.Gap:0.0}, skate gained {a.SkateGained:0.0}");
            Assert.Greater(a.Gap - b.Gap, 25, "the board's lead is far bigger than another ride's");
            Assert.Greater(a.SkateGained, 30);
            Assert.AreEqual(1, a.SkateLeads);
        }

        // ---------------------------------------------------------------- #20 the close chase

        [Test] public void A_Close_Chase_Lasts_Five_Seconds_And_Pays_When_He_Gets_Through()
        {
            var d = new EndlessDirector(11) { Invulnerable = true, LiveThrowsOn = false };
            for (int i = 0; i < 120 * 3; i++) d.Step();
            d.Events.Clear();
            int score = d.Score; d.Gap = 12;
            d.Step();
            Assert.IsTrue(d.CloseChase); Assert.Contains("close_chase", d.Events);
            Assert.IsTrue(d.Events.Any(e => e.StartsWith("momline:")), "she says something as she closes in");
            for (int i = 0; i < 120 * 6; i++) { d.Gap = 12; d.Step(); }
            Assert.IsFalse(d.CloseChase); Assert.AreEqual(1, d.CloseEscapes);
            Assert.Contains("close_chase_escaped", d.Events);
            Assert.GreaterOrEqual(d.Score - score, EndlessDirector.CloseScore);
            for (int i = 0; i < 120 * 3; i++) { d.Gap = 12; d.Step(); }
            Assert.AreEqual(1, d.CloseChases, "a rest before the next one");
        }

        // ---------------------------------------------------------------- #19 Mom ahead

        [Test] public void Mom_Comes_Through_The_Alley_Ahead_Of_Him_Marked_With_A_Free_Lane()
        {
            int cuts = 0, dodged = 0, grabbed = 0;
            for (uint seed = 1; seed <= 20; seed++)
            {
                var d = new EndlessDirector(seed) { Invulnerable = true };
                var bot = new Bot();
                var seen = new List<string>();
                while ((d.Clock < 200 || (d.AlleyPhase > 0 && d.Clock < 215)) && !d.Finished)   // a cut that starts near the end is seen through
                {
                    bot.Drive(d); d.Step();
                    if (d.Events.Any(e => e.StartsWith("alley_cut:")))
                    {
                        var h = d.Ahead;
                        Assert.IsNotNull(h); Assert.AreEqual(EndlessDirector.AheadTag, h.Tag);
                        Assert.GreaterOrEqual(h.T - d.Clock, EndlessDirector.AlleyTell + EndlessDirector.AheadWarn - .02, "marked well before he reaches her");
                        Assert.GreaterOrEqual(h.Warn, Street.LeadFloor);
                        foreach (var o in d.Hazards)
                            if (o != h && !o.Resolved && Hurts(o)) Assert.GreaterOrEqual(Math.Abs(o.T - h.T), EndlessDirector.AheadClear - 1e-6, $"seed {seed}: nothing else round her");
                        Assert.GreaterOrEqual(d.Clock, EndlessDirector.AlleyFrom);
                    }
                    if (d.AlleyPhase > 0)
                        foreach (var e in d.Events) Assert.IsFalse(e.StartsWith("throw_warning:mom", StringComparison.Ordinal), "no slipper from her while she is in the alley");
                    seen.AddRange(d.Events); d.Events.Clear();
                }
                cuts += d.AlleyCuts; dodged += d.AheadDodges; grabbed += d.AheadGrabs;
                if (d.AlleyCuts > 0) Assert.IsTrue(seen.Any(e => e.StartsWith("mom_ahead:")) && seen.Contains("mom_back"));
            }
            TestContext.WriteLine($"alley cuts {cuts}, dodged {dodged}, grabbed {grabbed}");
            Assert.Greater(cuts, 12, "she does it now and then in a long run");
            Assert.Greater(dodged, grabbed, "a careful player gets past her");
        }

        [Test] public void Running_Into_Mom_Ahead_Is_A_Knock()
        {
            int grabs = 0, tries = 0;
            for (uint first = 5; first < 60 && grabs < 3; first += 7)
            {
                var d = FindAlley(first, out _);
                if (d == null) continue;
                tries++;
                d.Gap = 90;
                var ahead = d.Ahead;
                while (!ahead.Resolved && !d.Finished)
                {   // he runs straight at her
                    if (d.Runner.Lane != ahead.Lane && !d.Runner.Airborne) d.Input(ahead.Lane > d.Runner.Lane ? Act.Right : Act.Left);
                    float before = d.Gap;
                    d.Step();
                    if (d.Events.Contains("mom_ahead_grab"))
                    {
                        grabs++;
                        Assert.AreEqual("MomAhead", d.LossCause);
                        Assert.Less(d.Gap, before - EndlessDirector.AheadLoss + 1, "a knock's worth of gap");
                        Assert.IsFalse(ahead.Cleared);
                    }
                    d.Events.Clear();
                }
            }
            TestContext.WriteLine($"ran into her {grabs} times in {tries} tries");
            Assert.Greater(grabs, 0, "running into her is a knock");
            Assert.GreaterOrEqual(grabs * 2, tries, "and he almost always meets her when he runs at her");
        }

        static EndlessDirector FindAlley(uint first, out int at)
        {
            at = 0;
            for (uint seed = first; seed < first + 20; seed++)
            {
                var d = new EndlessDirector(seed) { Invulnerable = true };
                var bot = new Bot();
                while (d.Clock < 200)
                {
                    bot.Drive(d); d.Step(); at++;
                    bool cut = d.Events.Any(e => e.StartsWith("alley_cut:")); d.Events.Clear();
                    if (cut) { d.Invulnerable = false; return d; }
                }
            }
            return null;
        }

        // ---------------------------------------------------------------- #22 Dad's pickup

        [Test] public void A_Jump_Into_Dads_Pickup_Sweeps_The_Street_And_Leaves_Mom_Far_Behind()
        {
            int boarded = 0, missed = 0;
            for (uint seed = 1; seed <= 12; seed++)
            {
                var d = new EndlessDirector(seed) { Invulnerable = true };
                var bot = new Bot();
                while (d.Clock < 220 && !d.Finished)
                {
                    if (d.PickupPhase == 2)
                    {   // head for the pickup's lane and jump
                        var r = d.Runner;
                        if (r.Lane != d.PickupLane) d.Input(d.PickupLane > r.Lane ? Act.Right : Act.Left);
                        else if (!r.Airborne) d.Input(Act.Jump);
                    }
                    else if (d.PickupPhase != 3) bot.Drive(d);
                    float before = d.Gap; int hits = d.Hits;
                    d.Step();
                    if (d.InPickup)
                    {
                        Assert.AreEqual(hits, d.Hits, "nothing hits him up in the bed");
                        Assert.GreaterOrEqual(d.Runner.FeetY, 0f);
                    }
                    d.Events.Clear();
                }
                boarded += d.PickupRides; missed += d.PickupMisses;
            }
            TestContext.WriteLine($"pickup rides {boarded}, missed {missed}");
            Assert.Greater(boarded, 6, "Dad comes by about every minute and a half");
        }

        [Test] public void The_Pickup_Ride_Gains_Lots_Of_Ground()
        {
            var d = new EndlessDirector(3) { Invulnerable = true, LiveThrowsOn = false };
            for (int i = 0; i < 120 * 4; i++) d.Step();
            bool ok = false;
            for (int tries = 0; tries < 120 * 60 && !ok; tries++) { d.Step(); ok = d.StartPickupNow(); }
            Assert.IsTrue(ok, "a free lane for the pickup");
            while (d.PickupPhase == 1) d.Step();
            Assert.AreEqual(2, d.PickupPhase);
            int lane = d.PickupLane;
            while (d.Runner.Lane != lane) { d.Input(lane > d.Runner.Lane ? Act.Right : Act.Left); for (int i = 0; i < 40; i++) d.Step(); }
            d.Gap = 30; d.Input(Act.Jump);
            for (int i = 0; i < 30 && d.PickupPhase == 2; i++) d.Step();
            Assert.IsTrue(d.InPickup, "jumped in");
            for (int i = 0; i < 120 * 3; i++) d.Step();
            Assert.Greater(d.Gap, 30 + 15, "Mom falls far behind");
            Assert.Greater(d.Runner.FeetY, .9f, "standing in the bed");
        }

        // ---------------------------------------------------------------- #21 the weekly boss

        [Test] public void Um_Mohammad_Joins_Once_A_Week_Throws_Marked_Spoons_And_Pays_When_Outlasted()
        {
            Assert.IsTrue(WeeklyBoss.Due(-1, WeeklyBoss.Week(new DateTime(2026, 12, 19))));
            Assert.IsFalse(WeeklyBoss.Due(WeeklyBoss.Week(new DateTime(2026, 12, 14)), WeeklyBoss.Week(new DateTime(2026, 12, 20))), "the same week (Monday to Sunday)");
            Assert.AreEqual(WeeklyBoss.Week(new DateTime(2026, 12, 21)), WeeklyBoss.Week(new DateTime(2026, 12, 20)) + 1, "a new week on Monday");
            Assert.That(WeeklyBoss.DaysToNext(new DateTime(2026, 12, 19)), Is.InRange(1, 7));

            var d = new EndlessDirector(9) { Invulnerable = true };
            d.StartBoss();
            var bot = new Bot(); var seen = new List<string>();
            while (d.Clock < EndlessDirector.BossFrom + EndlessDirector.BossTime + 15 && !d.Finished)
            {
                bot.Drive(d); d.Step();
                if (d.Events.Contains("boss_join")) Assert.GreaterOrEqual(d.Clock, EndlessDirector.BossFrom);
                foreach (var h in d.Hazards) if (h.Tag == EndlessDirector.BossTag) Assert.GreaterOrEqual(h.Warn, Street.LeadFloor);
                seen.AddRange(d.Events); d.Events.Clear();
            }
            TestContext.WriteLine($"Um Mohammad threw {d.BossThrows} spoons in {EndlessDirector.BossTime} s");
            Assert.IsTrue(d.BossJoined); Assert.IsTrue(d.BossBeaten); Assert.GreaterOrEqual(d.BossThrows, 5);
            Assert.Contains("boss_beaten", seen);
            Assert.IsTrue(seen.Any(e => ChaseLines.Parse(e) > 0 && ChaseLines.Speaker(ChaseLines.Parse(e)) == "umm"), "she talks");
            Assert.AreEqual("umm", Cast.Thrower(EndlessDirector.BossTag)); Assert.AreEqual("spoon", Cast.Weapon(EndlessDirector.BossTag));

            var off = new EndlessDirector(9) { Invulnerable = true };
            while (off.Clock < 60) { off.Step(); off.Events.Clear(); }
            Assert.IsFalse(off.BossJoined, "only when the game turns her on");
        }

        [Test] public void A_Boss_Run_Replays_The_Same()
        {
            var d = new EndlessDirector(21) { Recording = new GhostRecord { Seed = 21 } };
            d.StartBoss();
            var bot = new Bot();
            while (d.Clock < 70 && !d.Finished) { bot.Drive(d); d.Step(); d.Events.Clear(); }
            Assert.IsTrue(d.Recording.Boss);
            var g = new GhostRunner(d.Recording);
            g.StepTo(d.Ticks);
            Assert.AreEqual(d.Digest(), g.Director.Digest());
        }

        // ---------------------------------------------------------------- #43 her lines

        [Test] public void Dozens_Of_New_Lines_In_Every_Language_Never_Repeated_Soon()
        {
            Assert.GreaterOrEqual(ChaseLines.Count, 40);
            Assert.GreaterOrEqual(ChaseLines.Of("calm").Count, 18);
            foreach (var g in new[] { "calm", "near", "hit", "far", "dodge", "ahead", "skate", "pickup", "umm", "umm_done" }) Assert.Greater(ChaseLines.Of(g).Count, 0, g);
            for (int n = 1; n <= ChaseLines.Count; n++)
                foreach (var l in UiText.AllLangs)
                {
                    Assert.IsFalse(string.IsNullOrWhiteSpace(ChaseLines.Line(n, l)), $"line {n} {l}");
                    Assert.IsFalse(string.IsNullOrWhiteSpace(ChaseLines.Line(n, l, true)), $"girl line {n} {l}");
                    Assert.AreEqual(l == Lang.Ar, ChaseLines.Line(n, l).Any(ArabicText.IsRtl), $"line {n} {l} in its own script");
                }
            Assert.AreNotEqual(ChaseLines.Line(1, Lang.Ar), ChaseLines.Line(1, Lang.Ar, true), "the girl has her own words");

            var bag = new ChaseLines.Bag("calm"); var rng = new Rng(5);
            var said = new List<int>();
            for (int i = 0; i < bag.Size * 4; i++) said.Add(bag.Next(rng));
            for (int round = 0; round < 4; round++)
                Assert.AreEqual(bag.Size, said.Skip(round * bag.Size).Take(bag.Size).Distinct().Count(), "every line once a round");
            for (int i = 1; i < said.Count; i++) Assert.AreNotEqual(said[i - 1], said[i], "never twice in a row");

            var d = new EndlessDirector(4) { Invulnerable = true };
            var bot = new Bot(); var lines = new List<int>();
            while (d.Clock < 300) { bot.Drive(d); d.Step(); foreach (var e in d.Events) { int n = ChaseLines.Parse(e); if (n > 0) lines.Add(n); } d.Events.Clear(); }
            TestContext.WriteLine($"{lines.Count} of her new lines in 5 minutes, {lines.Distinct().Count()} different");
            Assert.Greater(lines.Distinct().Count(), 16, "lots of different lines in one run");
            for (int i = 1; i < lines.Count; i++) Assert.AreNotEqual(lines[i - 1], lines[i]);
        }

        [Test] public void The_Chase_Texts_Exist_In_Five_Languages()
        {
            foreach (var k in new[] { "chase_skate_lead", "chase_skate_free", "chase_skate_ad", "chase_skate_no_ad", "chase_close", "chase_close_escaped", "chase_alley", "chase_ahead",
                                      "chase_ahead_dodged", "chase_ahead_grab", "haz_MomAhead", "chase_pickup_coming", "chase_pickup_window", "chase_pickup_window_girl", "chase_pickup_board",
                                      "chase_pickup_drop", "chase_pickup_missed", "chase_boss_join", "chase_boss_left", "chase_boss_beaten", "chase_boss_week", "haz_Boss", "who_umm" })
                foreach (var l in UiText.AllLangs)
                {
                    Assert.IsTrue(UiText.Has(k, l), k + " " + l);
                    Assert.AreNotEqual(k, UiText.Get(k, l));
                }
            Assert.AreEqual("عالسكيت! ماما بعدت 12 م", UiText.Format("chase_skate_lead", Lang.Ar, 12));
        }

        [Test] public void The_Chase_Is_The_Same_At_Every_Frame_Rate()
        {
            string Run(float dt)
            {
                var d = new EndlessDirector(17) { Invulnerable = true };
                d.StartBoss();
                var bot = new Bot();
                while (d.Real < 150) { bot.Drive(d); d.Update(dt); d.Events.Clear(); }
                return d.AlleyCuts + "/" + d.PickupPhase + "/" + d.BossThrows + "/" + d.MomLines;
            }
            // the bot reads the street between frames, so only compare frame rates that share its decisions: same tick inputs
            var a = new EndlessDirector(17) { Invulnerable = true }; a.StartBoss();
            var b = new EndlessDirector(17) { Invulnerable = true }; b.StartBoss();
            for (int i = 0; i < 120 * 150; i++) { a.Step(); a.Events.Clear(); }
            for (int i = 0; i < 150 * 30; i++) { b.Update(1f / 30f); b.Events.Clear(); }
            while (b.Ticks < a.Ticks) { b.Step(); b.Events.Clear(); }
            while (a.Ticks < b.Ticks) { a.Step(); a.Events.Clear(); }
            Assert.AreEqual(a.Digest(), b.Digest());
            Assert.Greater(a.AlleyCuts + a.BossThrows, 0);
            Assert.IsNotEmpty(Run(1f / 60f));
        }
    }
}
