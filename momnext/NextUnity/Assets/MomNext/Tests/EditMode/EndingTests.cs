using System.Linq;
using MomNext.Core;
using NUnit.Framework;

namespace MomNext.Tests
{
    public class EndingTests
    {
        [Test] public void First_Ending_Ever_Is_The_Classic_Until_One_Is_Seen()
        {
            var b = new EndingBag(); var r = new System.Random(5);
            for (int i = 0; i < 4; i++) Assert.AreEqual(0, b.Next(r), "the classic slipper to the back of the head comes first");
            Assert.AreEqual(0, b.Bag.Count, "nothing is shuffled before the first ending was watched");
            b.MarkSeen();
            Assert.AreNotEqual(0, b.Next(r), "the first shuffled ending is never the one just shown");
        }

        [Test] public void Bag_Never_Repeats_The_Last_Ending_And_Deals_Every_Ending_Once_Per_Bag()
        {
            for (int seed = 1; seed <= 200; seed++)
            {
                var r = new System.Random(seed);
                var b = new EndingBag(); b.Next(r); b.MarkSeen();
                int last = b.Last;
                for (int round = 0; round < 6; round++)
                {
                    var dealt = new System.Collections.Generic.List<int>();
                    for (int i = 0; i < EndingBag.Count; i++)
                    {
                        // save and load between every draw, like the game does between runs
                        b = EndingBag.Parse(b.Serialize());
                        int e = b.Next(r);
                        Assert.AreNotEqual(last, e, $"seed {seed}: ending {e} twice in a row");
                        Assert.IsTrue(e >= 0 && e < EndingBag.Count);
                        dealt.Add(e); last = e;
                    }
                    CollectionAssert.AreEquivalent(Enumerable.Range(0, EndingBag.Count), dealt, $"seed {seed}: a bag deals each ending once");
                }
            }
        }

        [Test] public void Bag_Survives_A_Save_And_Shrugs_Off_A_Broken_One()
        {
            var b = new EndingBag(); var r = new System.Random(9);
            b.Next(r); b.MarkSeen(); b.Next(r); b.Next(r);
            var back = EndingBag.Parse(b.Serialize());
            Assert.IsTrue(back.Seen); Assert.AreEqual(b.Last, back.Last); CollectionAssert.AreEqual(b.Bag, back.Bag);
            var fresh = EndingBag.Parse("garbage");
            Assert.IsFalse(fresh.Seen); Assert.AreEqual(-1, fresh.Last); Assert.AreEqual(0, fresh.Bag.Count);
            var odd = EndingBag.Parse("e1;1;3;3,42,-1,5,5,x,7");
            CollectionAssert.AreEqual(new[] { 5, 7, 3 }, odd.Bag, "out-of-range and repeated endings are dropped; the last one moves to the back");
            Assert.AreNotEqual(3, odd.Next(r));
            Assert.AreEqual(0, EndingBag.Parse("e1;1;4;4").Bag.Count, "a bag holding only the last ending is drawn again");
        }

        [Test] public void The_Sorry_Revive_Costs_At_Most_Two_Sweets_Once_A_Run()
        {
            var d = new EndlessDirector(11);
            Assert.IsFalse(d.Revive(), "a run still going can't be revived");
            for (int n = 1; n <= SorryRevive.PerRun; n++)
            {
                RunUntilCaught(d);
                Assert.IsTrue(d.CanRevive);
                Assert.AreEqual(SorryRevive.Price(d.DistanceMetres), d.ReviveCost);
                Assert.LessOrEqual(d.ReviveCost, 2, "never more than two sweets"); Assert.GreaterOrEqual(d.ReviveCost, 1);
                Assert.IsTrue(d.Revive());
                Assert.IsFalse(d.Caught); Assert.AreEqual(n, d.Revives);
                Assert.AreEqual(ReviveRules.Gap, d.Gap, 1e-4, "Mom is pushed back");
                Assert.AreEqual(ReviveRules.Grace, d.Grace, 1e-4);
                Assert.IsFalse(d.Hazards.Any(h => !h.Resolved && h.At - d.Distance <= ReviveRules.ClearAhead
                    && h.Type != HazType.Pickup && h.Type != HazType.Power && h.Type != HazType.Ride && h.Type != HazType.Bell && h.Type != HazType.RoofGap),
                    "the obstacles right in front are gone");
            }
            RunUntilCaught(d);
            Assert.IsFalse(d.CanRevive, "one revive a run");
            Assert.IsFalse(d.Revive());
            Assert.IsTrue(d.Caught);
        }

        [Test] public void Nothing_Hits_During_The_Grace_After_A_Revive()
        {
            for (uint seed = 1; seed <= 30; seed++)
            {
                var d = new EndlessDirector(seed);
                RunUntilCaught(d);
                d.Revive();
                int hits = d.Hits; float gap = d.Gap; int flights = d.EidFlights;
                for (int i = 0; i < (int)(ReviveRules.Grace * 120) - 1; i++) { d.Step(); d.Events.Clear(); }
                Assert.AreEqual(hits, d.Hits, $"seed {seed}: hit while invulnerable");
                Assert.IsFalse(d.Caught);
                Assert.GreaterOrEqual(d.Gap, gap, $"seed {seed}: gap only grows during the grace");
                for (int i = 0; i < 240; i++) { d.Step(); d.Events.Clear(); }
                if (d.EidFlights == flights && d.SkyPhase == 0) Assert.AreEqual(0, d.Grace, "the grace runs out");   // rush5: an Eid balloon flight has its own short grace (PowersRushTests)
            }
        }

        [Test] public void A_Revived_Run_Replays_Exactly_As_A_Ghost()
        {
            for (uint seed = 1; seed <= 8; seed++)
            {
                var d = new EndlessDirector(seed) { Recording = new GhostRecord { Seed = seed } };
                var rnd = new System.Random((int)seed);
                while (true)
                {
                    while (!d.Finished && d.Clock < 400)
                    {   // a clumsy player: a random swipe now and then
                        if (rnd.Next(90) == 0) d.Input((Act)(1 + rnd.Next(4)));
                        d.Update(1f / 60f); d.Events.Clear();
                    }
                    if (!d.Revive()) break;
                }
                Assert.AreEqual(SorryRevive.PerRun, d.Revives, $"seed {seed}");
                var g = d.Recording; g.Distance = d.DistanceMetres; g.Ticks = d.Ticks;
                Assert.AreEqual(SorryRevive.PerRun, g.ReviveAt.Count);
                var back = GhostRecord.Parse(g.Serialize());
                Assert.IsNotNull(back); CollectionAssert.AreEqual(g.ReviveAt, back.ReviveAt);
                Assert.IsTrue(back.Verify(), $"seed {seed}: the revived run replays to {g.Distance} m in {g.Ticks} ticks");
                var r = new GhostRunner(back); r.StepTo(d.Ticks);
                Assert.AreEqual(d.Score, r.Director.Score); Assert.AreEqual(d.Revives, r.Director.Revives); Assert.IsTrue(r.Director.Caught);
                var plain = new GhostRecord { Seed = seed };
                Assert.IsFalse(plain.Serialize().Contains(";r"), "records without revives keep the old format");
            }
        }

        [Test] public void Ending_Intro_And_Revive_Text_Exists_In_All_Five_Languages()
        {
            var ph = new System.Text.RegularExpressions.Regex(@"\{\d+\}");
            foreach (var k in EndingText.Keys)
                foreach (var l in UiText.AllLangs)
                {
                    var t = EndingText.Get(k, l);
                    Assert.IsFalse(string.IsNullOrWhiteSpace(t), $"{l} empty {k}");
                    Assert.AreNotEqual(k, t, $"{l} missing {k}");
                    if (l == Lang.Ar) Assert.IsTrue(t.Any(ArabicText.IsRtl), $"Arabic text of {k} is not Arabic");
                    else Assert.IsFalse(t.Any(ArabicText.IsRtl), $"{l} has Arabic letters in {k}");
                    CollectionAssert.AreEquivalent(ph.Matches(EndingText.Get(k, Lang.En)).Cast<System.Text.RegularExpressions.Match>().Select(m => m.Value),
                        ph.Matches(t).Cast<System.Text.RegularExpressions.Match>().Select(m => m.Value), $"{l} placeholders differ in {k}");
                }
            for (int i = 0; i < EndingBag.Count; i++) { Assert.IsTrue(EndingText.Has("end_i_" + i)); Assert.IsTrue(EndingText.Has("end_m_" + i)); }
            for (int i = 0; i < 6; i++) { Assert.IsTrue(EndingText.Has("reason_" + i)); Assert.IsTrue(EndingText.Has("reason_" + i + "_g")); }
            foreach (var k in EndingText.Keys.Where(k => k.EndsWith("_g"))) Assert.IsTrue(EndingText.Has(k.Substring(0, k.Length - 2)), $"{k} has no boy version");
            Assert.AreEqual("كسرتي المزهرية", EndingText.Get("reason_0", Lang.Ar, girl: true));
            Assert.AreEqual("You broke the vase", EndingText.Get("reason_0", Lang.En, girl: true), "girl wording falls back to the shared line");
            Assert.AreEqual("Keep going for 500 coins", EndingText.Format("rev_coins", Lang.En, false, 500));
        }

        static void RunUntilCaught(EndlessDirector d)
        {
            while (!d.Finished && d.Clock < 600) { d.Update(1f / 60f); d.Events.Clear(); }
            Assert.IsTrue(d.Caught, "a runner who never moves is caught");
        }
    }
}
