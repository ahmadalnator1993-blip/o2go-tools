using MomNext.Core;
using NUnit.Framework;

namespace MomNext.Tests
{
    public class MissionTests
    {
        [Test] public void Missions_Pay_Once_Rotate_And_Persist()
        {
            var b = new MissionBook(); var w = new EndlessProgress();
            Assert.AreEqual(MissionKind.Metres, b.Slot(0).Kind); Assert.AreEqual(MissionKind.Roofs, b.Slot(1).Kind); Assert.AreEqual(MissionKind.Metres, b.Slot(2).Kind);
            Assert.AreEqual(FamilyMember.Dad, b.Slot(0).Giver); Assert.AreEqual(FamilyMember.Sister, b.Slot(1).Giver); Assert.AreEqual(FamilyMember.Teta, b.Slot(2).Giver);
            Assert.Less(b.Slot(0).Target, b.Slot(2).Target, "Dad's goal is short, Teta's is long");
            var met = b.Apply(new RunStats { Metres = 320, Coins = 3 }, w);
            Assert.AreEqual(1, met.Count); Assert.AreEqual(40, w.BankedCoins); Assert.AreEqual(1, MissionBook.SweetsOf(met));
            Assert.AreEqual(MissionBook.At(FamilyMember.Dad, 3).Kind, b.Slot(0).Kind, "Dad's next goal takes his slot"); Assert.AreNotEqual(MissionKind.Metres, b.Slot(0).Kind);
            Assert.AreEqual(FamilyMember.Dad, b.Slot(0).Giver);
            Assert.AreEqual(0, b.Apply(new RunStats { Metres = 320, Coins = 3 }, w).Count, "a met goal never pays twice");
            var back = MissionBook.Parse(b.Serialize());
            CollectionAssert.AreEqual(b.Active, back.Active); Assert.AreEqual(b.Next, back.Next); Assert.AreEqual(1, back.Done);
            Assert.AreEqual(0, MissionBook.Parse("m7;1,2,3;9;4").Done, "another version starts fresh");
            Assert.AreEqual(4, MissionBook.Parse("m2;5,6,7;9;4").Done, "a version 2 save keeps its count");
            foreach (var f in Family.All)
            {
                int pool = MissionBook.PoolSize(f), again = (MissionBook.Round + pool - 1) / pool * pool;   // the same kind, one round on
                Assert.AreEqual(MissionBook.At(f, 0).Kind, MissionBook.At(f, again).Kind);
                Assert.Greater(MissionBook.At(f, again).Target, MissionBook.At(f, 0).Target, f + ": the next round asks more");
                Assert.Greater(MissionBook.At(f, again).Reward, MissionBook.At(f, 0).Reward);
                foreach (var l in UiText.AllLangs) Assert.AreNotEqual(Family.Key(f), UiText.Get(Family.Key(f), l), f + " has a name in " + l);
            }
            Assert.Greater(MissionBook.At(FamilyMember.Teta, 0).Reward, MissionBook.At(FamilyMember.Dad, 0).Reward, "the long goal pays more");
            foreach (MissionKind k in System.Enum.GetValues(typeof(MissionKind)))
                foreach (var l in UiText.AllLangs)
                {
                    var t = UiText.Get("mission_" + k, l);
                    Assert.AreNotEqual("mission_" + k, t, "every goal has its words: " + k + " " + l);
                    StringAssert.Contains("{0}", t, k + " " + l);
                }
        }

        [Test] public void The_Turned_Around_Goals_Want_Exactly_What_They_Say()
        {
            // the sister's second goal: exactly three slipper hits, not two and not four
            var b = new MissionBook();
            b.Active[1] = 1 + 1;   // slot 1 started at 1: its own count 1 is ExactHits
            var m = b.Slot(1);
            Assert.AreEqual(MissionKind.ExactHits, m.Kind); Assert.AreEqual(3, m.Target); Assert.IsTrue(m.Exact);
            Assert.IsFalse(MissionBook.Met(m, new RunStats { SlipperHits = 2 }));
            Assert.IsFalse(MissionBook.Met(m, new RunStats { SlipperHits = 4 }), "four is not exactly three");
            Assert.IsTrue(MissionBook.Met(m, new RunStats { SlipperHits = 3 }));
            Assert.IsTrue(MissionBook.Met(new Mission { Kind = MissionKind.Buses, Target = 3 }, new RunStats { Buses = 3 }));
            Assert.IsTrue(MissionBook.Met(new Mission { Kind = MissionKind.Springs, Target = 5 }, new RunStats { Springs = 6 }));
            Assert.IsTrue(MissionBook.Met(new Mission { Kind = MissionKind.RoofDodges, Target = 5 }, new RunStats { RoofDodges = 5 }));
            Assert.IsTrue(MissionBook.Met(new Mission { Kind = MissionKind.CleanCoins, Target = 200 }, new RunStats { CleanCoins = 200 }));
            // every kind is in some family member's turn
            var seen = new System.Collections.Generic.HashSet<MissionKind>();
            foreach (var f in Family.All) for (int i = 0; i < MissionBook.PoolSize(f); i++) seen.Add(MissionBook.At(f, i).Kind);
            foreach (var k in new[] { MissionKind.ExactHits, MissionKind.Buses, MissionKind.Springs, MissionKind.RoofDodges, MissionKind.CleanCoins }) Assert.IsTrue(seen.Contains(k), k.ToString());
        }

        [Test] public void A_Real_Run_Can_Meet_The_First_Goals()
        {
            // the bot from the fairness tests: proof that the first three goals are reachable by playing, not by luck
            var w = new EndlessProgress(); var b = new MissionBook(); int met = 0;
            for (uint seed = 1; seed <= 20; seed++)
            {
                var e = new Bot().PlayEndless(new EndlessDirector(seed), 120);
                Assert.LessOrEqual(e.CleanMetres, e.DistanceMetres);
                met += b.Apply(RunStats.From(e), w).Count;   // the plain numbers, as a stage or an endless run without its watcher
            }
            Assert.Greater(met, 2, "goals get met in ordinary runs");
        }

        [Test] public void Outfits_Cost_Coins_Once_And_Only_Owned_Ones_Are_Worn()
        {
            var w = new EndlessProgress { BankedCoins = 300 }; var d = new Wardrobe();
            Assert.AreEqual("classic", d.Worn);
            Assert.IsFalse(d.Wear("football"), "not owned yet");
            Assert.IsTrue(d.Buy("football", w)); Assert.AreEqual(50, w.BankedCoins);
            Assert.IsFalse(d.Buy("football", w)); Assert.IsFalse(d.Buy("golden", w), "too dear");
            Assert.IsTrue(d.Wear("football"));
            var back = Wardrobe.Parse(d.Serialize());
            Assert.AreEqual("football", back.Worn); Assert.IsTrue(back.Owned.Contains("classic"));
            Assert.AreEqual("classic", Wardrobe.Parse("w1;golden;classic").Worn, "a worn outfit must be owned");
            foreach (var o in Wardrobe.All) Assert.AreNotEqual("outfit_" + o.Id, UiText.Get("outfit_" + o.Id, Lang.Ar));
        }
    }
}
