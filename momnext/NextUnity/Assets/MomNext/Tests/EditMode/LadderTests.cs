using System;
using MomNext.Core;
using NUnit.Framework;

namespace MomNext.Tests
{
    public class LadderTests
    {
        [Test]
        public void Every_Week_Has_Eight_Rising_Targets_Within_Reach()
        {
            for (int w = -5; w < 300; w++)
            {
                var r = WeeklyLadder.For(w);
                Assert.AreEqual(WeeklyLadder.Count, r.Length);
                for (int i = 0; i < r.Length; i++)
                {
                    Assert.Greater(r[i].Metres, i == 0 ? 0 : r[i - 1].Metres, "week " + w);
                    Assert.AreEqual(0, r[i].Metres % 10);
                    Assert.IsNotNull(UiText.Get(r[i].NameKey, Lang.Ar));
                    Assert.AreNotEqual(r[i].NameKey, UiText.Get(r[i].NameKey, Lang.En));
                }
                Assert.Less(r[r.Length - 1].Metres, 4500);
            }
            Assert.AreEqual(WeeklyLadder.For(12)[3].Metres, WeeklyLadder.For(12)[3].Metres);   // the same for everyone
        }

        [Test]
        public void Each_Neighbour_Pays_Once_A_Week_And_A_New_Week_Starts_Over()
        {
            var l = new WeeklyLadder();
            var rs = WeeklyLadder.For(40);
            var won = l.Apply(rs[2].Metres, 40);
            Assert.AreEqual(3, won.Count);
            Assert.AreEqual(0, l.Apply(rs[2].Metres + 1, 40).Count);       // nobody new passed, nothing paid again
            Assert.AreEqual(0, l.Apply(10, 40).Count);                     // a shorter run keeps the week's best
            Assert.AreEqual(rs[2].Metres + 1, l.Best);
            Assert.AreEqual(WeeklyLadder.Count + 1 - 3, l.Rank);
            var back = WeeklyLadder.Parse(l.Serialize());
            Assert.AreEqual(l.Best, back.Best); Assert.AreEqual(3, back.Beaten); Assert.AreEqual(40, back.Week);
            Assert.AreEqual(WeeklyLadder.Count - 3, back.Apply(99999, 40).Count);
            Assert.AreEqual(1, back.Rank);
            var next = back.Apply(WeeklyLadder.For(41)[0].Metres - 10, 41);
            Assert.AreEqual(0, next.Count); Assert.AreEqual(0, back.Beaten);
            Assert.AreEqual(41, back.Week);
            Assert.AreEqual(0, WeeklyLadder.Parse("junk").Best);
        }

        [Test]
        public void The_Weeks_Prizes_Double_Once_And_Every_Ad_Placement_Is_Known()
        {
            var l = new WeeklyLadder();
            Assert.IsFalse(l.CanDouble);
            var rs = WeeklyLadder.For(7);
            l.Apply(rs[1].Metres, 7);
            Assert.IsTrue(l.CanDouble);
            Assert.AreEqual(rs[0].Coins + rs[1].Coins, l.EarnedCoins);
            l.Doubled = true;
            var back = WeeklyLadder.Parse(l.Serialize());
            Assert.IsTrue(back.Doubled); Assert.IsFalse(back.CanDouble);
            back.Roll(8); Assert.IsFalse(back.Doubled);
            Assert.IsFalse(WeeklyLadder.Parse("l1;3;500;1").Doubled);   // a board saved before doubling existed
            foreach (var p in new[] { "super_run", "hero_trial", "pet_trial", "free_gems", "ladder_x2", "revive", "double_coins", "chest" })
                Assert.IsTrue(RewardPlacements.IsKnown(p), p);
        }

        [Test]
        public void Weeks_Start_On_Monday()
        {
            Assert.AreEqual(0, WeeklyLadder.WeekOf(new DateTime(2026, 1, 5, 0, 0, 1, DateTimeKind.Utc)));
            Assert.AreEqual(0, WeeklyLadder.WeekOf(new DateTime(2026, 1, 11, 23, 0, 0, DateTimeKind.Utc)));
            Assert.AreEqual(1, WeeklyLadder.WeekOf(new DateTime(2026, 1, 12, 0, 0, 1, DateTimeKind.Utc)));
            Assert.AreEqual(-1, WeeklyLadder.WeekOf(new DateTime(2026, 1, 4, 12, 0, 0, DateTimeKind.Utc)));
        }
    }
}
