using System;
using System.Collections.Generic;
using System.Linq;
using MomNext.Core;
using NUnit.Framework;

namespace MomNext.Tests
{
    /// Round v5 (rush2): «كعكة للماما», the golden ka'ek rings the kid tosses back to Mom (Core/EndlessDirector.Bribe.cs), its
    /// mission row and its words (Core/UiTextBribe.cs), and Mom's count to three at the start.
    public class BribeTests
    {
        /// A director a few seconds into a quiet run, with Mom at a set distance.
        static EndlessDirector Ready(uint seed = 7, float gap = 40)
        {
            var d = new EndlessDirector(seed) { Invulnerable = true };
            for (int i = 0; i < 120 * 3; i++) d.Step();
            d.Events.Clear();
            d.Gap = gap;
            return d;
        }

        static void Toss(EndlessDirector d) { d.Input(Act.Kaak); d.Step(); }

        // ---------------------------------------------------------------- the toss

        [Test] public void A_Toss_Uses_One_Ring_Stops_Mom_And_Opens_The_Gap_By_Eight_Metres()
        {
            var d = Ready(gap: 40);
            d.GiveKaakForTest(2);
            Assert.AreEqual(2, d.KaakHeld);
            Assert.IsTrue(d.CanBribe, "two rings and Mom chasing: the button is live");
            Toss(d);
            Assert.AreEqual(1, d.KaakHeld, "one ring gone");
            Assert.AreEqual(1, d.KaakBribes);
            Assert.AreEqual(48f, d.Gap, .25f, "+8 m at once (plus a tick of the stop's regain)");
            Assert.Greater(d.KaakLeft, EndlessDirector.KaakTime - .05f, "she munches for 1.2 s");
            Assert.GreaterOrEqual(d.MomStop, EndlessDirector.KaakTime - .05f, "she stops: the usual stop for her slippers and shouts");
            Assert.IsTrue(d.Events.Contains("bribe:1"), "the event says how many are left");
            Assert.IsFalse(d.CanBribe, "not again while she is eating");
            Assert.IsTrue(d.ThrowStopped(new Hazard { Type = HazType.Throw, Tag = "mom" }), "no slipper leaves her hand while she eats");
        }

        [Test] public void The_Munch_Lasts_Its_Time_Then_She_Runs_Again()
        {
            var d = Ready();
            d.GiveKaakForTest(1); Toss(d);
            bool ended = false; int ticks = 1;
            while (ticks < 120 * 3 && !ended) { d.Step(); ticks++; ended = d.Events.Contains("bribe_end"); }
            Assert.IsTrue(ended, "the munch ends");
            Assert.AreEqual(EndlessDirector.KaakTime * 120, ticks, 2, "after 1.2 s");
            Assert.AreEqual(0, d.KaakLeft);
            for (int i = 0; i < 5; i++) d.Step();
            Assert.AreEqual(0, d.MomStop, 1e-6, "and she is running again");
            Assert.IsTrue(d.MomChasing);
        }

        [Test] public void No_Ring_No_Toss()
        {
            var d = Ready(gap: 40);
            Assert.AreEqual(0, d.KaakHeld);
            Assert.IsFalse(d.CanBribe);
            float g = d.Gap; Toss(d);
            Assert.AreEqual(0, d.KaakBribes, "nothing to toss");
            Assert.AreEqual(g, d.Gap, .1f, "the gap only gets the usual regain");
            Assert.IsFalse(d.Events.Any(e => e.StartsWith("bribe", StringComparison.Ordinal)));
            Assert.AreEqual(0, d.KaakHeld, "never below zero");
        }

        [Test] public void The_Gap_Never_Goes_Past_The_Meter()
        {
            var d = Ready(gap: 97);
            d.GiveKaakForTest(1); Toss(d);
            Assert.AreEqual(1, d.KaakBribes, "the toss still happens");
            Assert.LessOrEqual(d.Gap, RunRules.MaxGap, "capped by the existing max gap");
            Assert.AreEqual(RunRules.MaxGap, d.Gap, .01f);
        }

        [Test] public void He_Holds_Three_At_Most_And_A_Fourth_Is_Eaten_For_Points()
        {
            var d = Ready();
            d.GiveKaakForTest(9);
            Assert.AreEqual(EndlessDirector.KaakMax, d.KaakHeld, "three slots");
            int s = d.Score;
            d.PickKaakForTest();
            Assert.AreEqual(3, d.KaakHeld, "still three");
            Assert.AreEqual(1, d.KaakEatenFull);
            Assert.AreEqual(s + EndlessDirector.KaakFullScore, d.Score);
            Assert.IsTrue(d.Events.Contains("kaak_full"));
            var e = Ready(); e.PickKaakForTest();
            Assert.AreEqual(1, e.KaakHeld); Assert.AreEqual(1, e.KaakTaken); Assert.IsTrue(e.Events.Contains("kaak:1"));
        }

        [Test] public void No_Toss_When_Mom_Is_Not_Chasing()
        {
            var cases = new List<(string why, Action<EndlessDirector> set)>
            {
                ("Um Mohammad's chat", d => d.MomStop = 2f),
                ("Mom on the ground", d => d.MomDown = 1.5f),
                ("Teta at her door", d => d.TetaStop = 2f),
                ("the excuse", d => d.ExcuseLeft = 2f),
                ("hiding", d => { d.HideLeft = 2f; d.HideSpot = "tank"; }),
                ("Mom in the alley", d => { d.AlleyPhase = 1; d.AlleyLeft = 1f; }),
                ("Mom standing ahead", d => { d.AlleyPhase = 2; d.Ahead = new Hazard { Type = HazType.Wall, Lane = 0, T = d.Clock + 5, At = d.Distance + 80, Tag = EndlessDirector.AheadTag }; }),
                ("in Dad's pickup", d => { d.PickupPhase = 3; d.PickupLane = d.Runner.Lane; d.PickupLeft = 3f; }),
                ("Dad running with him", d => d.DadLeft = 3f),
                ("on a ride", d => { d.Ride = RideKind.Bike; d.RideLeft = d.RideTotal = 5f; }),
                ("still munching", d => d.KaakLeft = 1f),
            };
            foreach (var (why, set) in cases)
            {
                var d = Ready(gap: 40);
                d.GiveKaakForTest(2);
                set(d);
                Assert.IsFalse(d.CanBribe, why + ": the button is off");
                Toss(d);
                Assert.AreEqual(0, d.KaakBribes, why + ": no toss");
                Assert.AreEqual(2, d.KaakHeld, why + ": the rings are kept");
            }
            var mom = new MomChase(5);
            mom.Run.GiveKaakForTest(2);
            Assert.IsFalse(mom.Run.CanBribe, "Play as Mom has no ka'ek");
        }

        [Test] public void The_Button_Pulses_Only_With_Mom_Close()
        {
            var d = Ready(gap: 60); d.GiveKaakForTest(1);
            Assert.IsFalse(d.KaakDanger);
            d.Gap = EndlessDirector.KaakDangerGap - 1;
            Assert.IsTrue(d.KaakDanger);
            Assert.Less(EndlessDirector.KaakDangerGap, RunRules.StartGap, "a run does not start in danger");
        }

        // ---------------------------------------------------------------- the rings on the street

        /// Runs a bot that heads for the next ring; returns every ring laid, as (id, lane, T, at) when first seen.
        static List<Hazard> RunAndWatch(EndlessDirector d, double seconds, bool chase, Func<EndlessDirector, bool> toss = null)
        {
            var bot = new Bot(); var seen = new Dictionary<int, Hazard>();
            while (d.Clock < seconds && !d.Finished)
            {
                Hazard next = null;
                foreach (var h in d.Hazards)
                {
                    if (h.Type != HazType.Pickup || h.Tag != EndlessDirector.KaakTag) continue;
                    if (!seen.ContainsKey(h.Id)) seen[h.Id] = new Hazard { Id = h.Id, Lane = h.Lane, T = h.T, At = h.At, Height = h.Height };
                    if (!h.Resolved && h.Dist > 0 && (next == null || h.Dist < next.Dist)) next = h;
                }
                bot.WantLane = chase && next != null ? next.Lane : 1;
                bot.Drive(d);
                if (toss != null && d.CanBribe && toss(d)) d.Input(Act.Kaak);
                d.Step(); d.Events.Clear();
            }
            return seen.Values.OrderBy(h => h.T).ToList();
        }

        [Test] public void Rings_Come_Now_And_Then_In_Trails_Of_Three_On_Fair_Coin_Spots()
        {
            int trails = 0, rings = 0, threes = 0;
            for (uint seed = 1; seed <= 10; seed++)
            {
                var d = new EndlessDirector(seed) { Invulnerable = true };
                var list = RunAndWatch(d, 150, false);
                trails += d.KaakTrails; rings += list.Count;
                Assert.LessOrEqual(d.KaakTrails, (int)(150 / EndlessDirector.KaakEvery) + 1, "rare: one trail every half a minute or so");
                if (list.Count > 0) Assert.GreaterOrEqual(list[0].T, EndlessDirector.KaakFrom, "not in the first seconds");
                // split into trails: same lane, close together
                var groups = new List<List<Hazard>>();
                foreach (var h in list)
                {
                    var g = groups.LastOrDefault();
                    if (g != null && g.Last().Lane == h.Lane && h.T - g.Last().T <= EndlessDirector.KaakLink + 1e-9 && g.Count < EndlessDirector.KaakTrail) g.Add(h);
                    else groups.Add(new List<Hazard> { h });
                }
                Assert.AreEqual(d.KaakTrails, groups.Count, "seed " + seed + ": every ring belongs to a trail");
                foreach (var g in groups) { Assert.LessOrEqual(g.Count, EndlessDirector.KaakTrail); if (g.Count == EndlessDirector.KaakTrail) threes++; }
                foreach (var h in list)
                {
                    Assert.LessOrEqual(h.Height, .2f, "on the street, never up on a roof");
                    // a ring is a coin the planner laid: it sits on a planned coin spot
                    Assert.IsTrue(d.Plan.Pickups.Any(p => p.Food == null && p.Special == null && p.Lane == h.Lane && Math.Abs(p.T - h.T) < 1e-9), "seed " + seed + ": on a coin spot");
                    // and nothing that hurts right after it in its lane (the bonus props' rule)
                    foreach (var r in d.Plan.Rows)
                    {
                        if (r.T < h.T || r.T > h.T + Street.BonusClear) continue;
                        var t = r.Row.Lanes[h.Lane];
                        Assert.IsFalse(r.AllLanes || (t.HasValue && !Moves.Harmless(t.Value)), "seed " + seed + ": nothing to hit right after a ring");
                    }
                }
            }
            TestContext.WriteLine($"10 runs of 150 s: {trails} trails, {rings} rings, {threes} full trails of three");
            Assert.GreaterOrEqual(trails, 10, "about one or more per run");
            Assert.Greater(threes, trails / 2, "most trails are three rings");
        }

        [Test] public void A_Kid_Who_Runs_For_The_Rings_Picks_Them_Up_And_Tosses_Them()
        {
            int taken = 0, tossed = 0;
            for (uint seed = 1; seed <= 8; seed++)
            {
                var d = new EndlessDirector(seed) { Invulnerable = true };
                RunAndWatch(d, 150, true, e => e.Gap < 50 || e.KaakHeld == EndlessDirector.KaakMax);
                taken += d.KaakTaken; tossed += d.KaakBribes;
                Assert.LessOrEqual(d.KaakHeld, EndlessDirector.KaakMax);
                Assert.AreEqual(d.KaakTaken - d.KaakBribes, d.KaakHeld, "every ring taken is held or tossed");
            }
            TestContext.WriteLine($"8 runs: {taken} rings taken, {tossed} tossed");
            Assert.Greater(taken, 8, "the rings can be reached");
            Assert.Greater(tossed, 4);
        }

        [Test] public void Rings_Are_Off_In_Play_As_Mom_And_When_Switched_Off()
        {
            var mom = new MomChase(3);
            for (int i = 0; i < 120 * 120 && !mom.Finished; i++) mom.Update(1f / 120f);
            Assert.AreEqual(0, mom.Run.KaakTrails, "Play as Mom keeps her street");
            var d = new EndlessDirector(3) { Invulnerable = true, KaakOn = false };
            RunAndWatch(d, 120, false);
            Assert.AreEqual(0, d.KaakTrails);
        }

        [Test] public void The_Same_Seed_And_Taps_Give_The_Same_Run_And_Ghosts_Repeat_The_Toss()
        {
            EndlessDirector Play()
            {
                var d = new EndlessDirector(11) { Invulnerable = false, Recording = new GhostRecord { Seed = 11 } };
                RunAndWatch(d, 120, true, e => e.Gap < 45);
                d.Recording.Distance = d.DistanceMetres; d.Recording.Ticks = d.Ticks;
                return d;
            }
            var a = Play(); var b = Play();
            Assert.AreEqual(a.Ticks, b.Ticks); Assert.AreEqual(a.Score, b.Score); Assert.AreEqual(a.KaakBribes, b.KaakBribes);
            Assert.AreEqual(a.Gap, b.Gap, 1e-5);
            if (a.KaakBribes > 0) Assert.IsTrue(a.Recording.Acts.Contains(Act.Kaak), "the toss is in the record");
            Assert.IsTrue(a.Recording.Verify(), "the ghost replays to the same result");
            var back = GhostRecord.Parse(a.Recording.Serialize());
            Assert.IsNotNull(back, "the saved ghost reads back");
            Assert.AreEqual(a.Recording.Acts.Count(x => x == Act.Kaak), back.Acts.Count(x => x == Act.Kaak));
            var code = GhostCode.Decode(GhostCode.Encode(a.Recording));
            Assert.IsNotNull(code, "the ghost code reads back");
            CollectionAssert.AreEqual(a.Recording.Acts, code.Acts, "the toss survives the 3-bit packing");
        }

        // ---------------------------------------------------------------- the mission, the words

        [Test] public void Tossing_Ka_Ek_Is_A_Goal_Of_The_Sister()
        {
            bool found = false;
            for (int i = 0; i < MissionBook.PoolSize(FamilyMember.Sister); i++) found |= MissionBook.At(FamilyMember.Sister, i).Kind == MissionKind.Kaak;
            Assert.IsTrue(found);
            var d = Ready(); d.GiveKaakForTest(2); Toss(d);
            Assert.AreEqual(1, RunStats.From(d).Kaak);
            Assert.IsTrue(MissionBook.Met(new Mission { Kind = MissionKind.Kaak, Target = 2 }, new RunStats { Kaak = 2 }));
            Assert.IsFalse(MissionBook.Met(new Mission { Kind = MissionKind.Kaak, Target = 2 }, new RunStats { Kaak = 1 }));
        }

        [Test] public void Every_Line_Has_All_Five_Languages()
        {
            foreach (var k in UiText.BribeKeys)
                foreach (var l in UiText.AllLangs)
                {
                    Assert.IsTrue(UiText.Has(k, l), k + " " + l);
                    var s = UiText.Get(k, l);
                    Assert.IsFalse(string.IsNullOrWhiteSpace(s), k + " " + l);
                    Assert.AreNotEqual(k, s, k + " " + l);
                }
            foreach (var k in new[] { "kaak_take", "kaak_full", "mission_Kaak" })
                foreach (var l in UiText.AllLangs) Assert.IsTrue(UiText.Get(k, l).Contains("{0}"), k + " " + l + " shows the number");
            foreach (var k in new[] { "mom_count_1", "mom_count_2", "mom_count_3", "mom_count_go", "kaak_btn", "kaak_quiet" })
                Assert.IsTrue(UiText.BribeKeys.Contains(k), k);
        }
    }
}
