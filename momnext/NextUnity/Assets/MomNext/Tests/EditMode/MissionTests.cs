using MomNext.Core;
using NUnit.Framework;

namespace MomNext.Tests
{
    public class MissionTests
    {
        [Test] public void Missions_Pay_Once_Rotate_And_Persist()
        {
            var b = new MissionBook(); var w = new EndlessProgress();
            Assert.AreEqual(MissionKind.Metres, b.Slot(0).Kind); Assert.AreEqual(MissionKind.Coins, b.Slot(1).Kind); Assert.AreEqual(MissionKind.Combo, b.Slot(2).Kind);
            var met = b.Apply(new RunStats { Metres = 320, Coins = 3 }, w);
            Assert.AreEqual(1, met.Count); Assert.AreEqual(40, w.BankedCoins); Assert.AreEqual(MissionKind.Powers, b.Slot(0).Kind, "the next goal takes the slot");
            Assert.AreEqual(0, b.Apply(new RunStats { Metres = 320, Coins = 3 }, w).Count, "a met goal never pays twice");
            var back = MissionBook.Parse(b.Serialize());
            CollectionAssert.AreEqual(b.Active, back.Active); Assert.AreEqual(b.Next, back.Next); Assert.AreEqual(1, back.Done);
            Assert.AreEqual(0, MissionBook.Parse("m7;1,2,3;9;4").Done, "another version starts fresh");
            Assert.Greater(MissionBook.At(MissionBook.Kinds).Target, MissionBook.At(0).Target, "the second round asks more");
            Assert.Greater(MissionBook.At(MissionBook.Kinds).Reward, MissionBook.At(0).Reward);
            foreach (MissionKind k in System.Enum.GetValues(typeof(MissionKind)))
                Assert.AreNotEqual("mission_" + k, UiText.Get("mission_" + k, Lang.Ar), "every goal has its words");
        }

        [Test] public void A_Real_Run_Can_Meet_The_First_Goals()
        {
            // the bot from the fairness tests: proof that the first three goals are reachable by playing, not by luck
            var w = new EndlessProgress(); var b = new MissionBook(); int met = 0;
            for (uint seed = 1; seed <= 20; seed++)
            {
                var e = new Bot().PlayEndless(new EndlessDirector(seed), 120);
                Assert.LessOrEqual(e.CleanMetres, e.DistanceMetres);
                met += b.Apply(RunStats.From(e), w).Count;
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
