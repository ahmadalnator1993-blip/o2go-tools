using System.Linq;
using System.Text.RegularExpressions;
using MomNext.Core;
using NUnit.Framework;

namespace MomNext.Tests
{
    /// The menus' rules: daily gift streak, lucky wheel spins, the daily ad cap, upgrades, gems into coins, and the menu
    /// strings in all five languages.
    public class ShopTests
    {
        [Test] public void Daily_Gift_Walks_Seven_Days_And_Starts_Again_After_A_Missed_Day()
        {
            var g = new DailyGift();
            Assert.IsTrue(g.Ready(100));
            Assert.AreEqual(1, g.DayFor(100));
            Assert.IsTrue(g.Claim(100, false, out var r1)); Assert.AreEqual(50, r1.Coins, "day 1 is 50 coins");
            Assert.IsFalse(g.Ready(100)); Assert.IsFalse(g.Claim(100, false, out _), "one claim a day");
            Assert.AreEqual(1, g.DayFor(100), "after the claim, the day that was claimed");
            for (int d = 101; d <= 106; d++) Assert.IsTrue(g.Claim(d, false, out _));
            Assert.AreEqual(7, g.Streak);
            Assert.IsTrue(g.Claim(107, false, out var r8)); Assert.AreEqual(1, g.Streak, "day 7 is followed by day 1"); Assert.AreEqual(50, r8.Coins);
            Assert.IsTrue(g.Claim(109, false, out _)); Assert.AreEqual(1, g.Streak, "a missed day starts again");
            Assert.IsTrue(g.Claim(110, true, out var x2)); Assert.AreEqual(Stash.Magnet, x2.Item, "day 2 is a magnet");
            var back = DailyGift.Parse(g.Serialize());
            Assert.AreEqual(g.LastDay, back.LastDay); Assert.AreEqual(g.Streak, back.Streak);
            Assert.AreEqual(-1, DailyGift.Parse("junk").LastDay);
            Assert.AreEqual(Stash.PremiumChest, DailyGift.Rewards[6].Item, "day 7 is the premium chest"); Assert.AreEqual(150, DailyGift.Rewards[4].Coins);
        }

        [Test] public void Wheel_Gives_One_Free_And_Two_Ad_Spins_A_Day()
        {
            var w = new LuckyWheel();
            Assert.IsTrue(w.FreeReady(5)); Assert.AreEqual(2, w.AdsLeft(5));
            Assert.IsTrue(w.Use(5, false)); Assert.IsFalse(w.Use(5, false));
            Assert.IsTrue(w.Use(5, true)); Assert.IsTrue(w.Use(5, true)); Assert.IsFalse(w.Use(5, true));
            Assert.AreEqual(0, w.AdsLeft(5));
            var back = LuckyWheel.Parse(w.Serialize());
            Assert.IsFalse(back.FreeReady(5)); Assert.AreEqual(0, back.AdsLeft(5));
            Assert.IsTrue(back.FreeReady(6), "a new day refills"); Assert.AreEqual(2, back.AdsLeft(6));
        }

        [Test] public void Wheel_Picks_By_Weight_And_Every_Prize_Pays()
        {
            Assert.AreEqual(0, LuckyWheel.Pick(0));
            Assert.AreEqual(LuckyWheel.Prizes.Length - 1, LuckyWheel.Pick(1));
            var hits = new int[LuckyWheel.Prizes.Length];
            const int N = 100000;
            for (int i = 0; i < N; i++) hits[LuckyWheel.Pick((i + .5) / N)]++;
            int total = LuckyWheel.Prizes.Sum(p => p.Weight);
            for (int i = 0; i < hits.Length; i++)
            {
                Assert.AreEqual(LuckyWheel.Prizes[i].Weight / (double)total, hits[i] / (double)N, .002, "prize " + i);
                Assert.IsTrue(LuckyWheel.Prizes[i].Coins > 0 || LuckyWheel.Prizes[i].Gems > 0);
            }
        }

        [Test] public void Daily_Cap_Counts_Per_Day()
        {
            var c = new DailyCap();
            Assert.AreEqual(Economy.ChestCap, c.Left(10, Economy.ChestCap));
            for (int i = 0; i < Economy.ChestCap; i++) Assert.IsTrue(c.Use(10, Economy.ChestCap));
            Assert.IsFalse(c.Use(10, Economy.ChestCap)); Assert.AreEqual(0, c.Left(10, Economy.ChestCap));
            var back = DailyCap.Parse(c.Serialize());
            Assert.AreEqual(0, back.Left(10, Economy.ChestCap));
            Assert.AreEqual(Economy.ChestCap, back.Left(11, Economy.ChestCap));
            Assert.IsTrue(back.Use(11, Economy.ChestCap)); Assert.AreEqual(Economy.ChestCap - 1, back.Left(11, Economy.ChestCap));
        }

        [Test] public void Upgrades_Cost_More_Each_Level_And_Stop_At_The_Top()
        {
            for (int l = 1; l < Economy.UpgradeMax; l++) Assert.Greater(Economy.UpgradePrice(l), Economy.UpgradePrice(l - 1));
            Assert.AreEqual(0, Economy.UpgradePrice(Economy.UpgradeMax));
            int lv = 0, coins = 499;
            Assert.IsFalse(Economy.BuyUpgrade(ref lv, ref coins)); Assert.AreEqual(0, lv); Assert.AreEqual(499, coins);
            coins = 100000;
            while (Economy.BuyUpgrade(ref lv, ref coins)) { }
            Assert.AreEqual(Economy.UpgradeMax, lv);
            Assert.AreEqual(100000 - (500 + 1200 + 2500 + 4500 + 8000), coins);
            Assert.AreEqual(8, Economy.Upgrades.Length);   // rush5: the spring sandals and the Eid balloons
        }

        [Test] public void Gems_Turn_Into_Coins_Five_For_Six_Hundred()
        {
            int gems = 4, coins = 0;
            Assert.IsFalse(Economy.ExchangeGems(ref gems, ref coins)); Assert.AreEqual(4, gems);
            gems = 12;
            Assert.IsTrue(Economy.ExchangeGems(ref gems, ref coins)); Assert.AreEqual(7, gems); Assert.AreEqual(600, coins);
            Assert.AreEqual(1000, Economy.PackCoins("coins_1000")); Assert.AreEqual(8000, Economy.PackCoins("coins_8000"));
            Assert.AreEqual(0, Economy.PackCoins(Economy.NoAds)); Assert.AreEqual(0, Economy.PackCoins(Economy.SeasonPass));
            Assert.AreEqual(1800, Economy.PetPrice("cat")); Assert.AreEqual(2200, Economy.PetPrice("dog")); Assert.AreEqual(0, Economy.PetPrice("none"));
            Assert.AreEqual(0, Economy.DayIndex(new System.DateTime(2020, 1, 1, 23, 0, 0)));
            Assert.AreEqual(1, Economy.DayIndex(new System.DateTime(2020, 1, 2, 0, 1, 0)));
        }

        [Test] public void Menu_Strings_Exist_In_All_Five_Languages()
        {
            var ph = new Regex(@"\{\d+\}");
            var keys = UiText.MenuKeys.ToList();
            Assert.Greater(keys.Count, 80);
            foreach (var k in keys)
            {
                string en = UiText.Get(k, Lang.En), ar = UiText.Get(k, Lang.Ar);
                Assert.IsTrue(ar.Any(ArabicText.IsRtl), "Arabic missing for " + k);
                var enPh = ph.Matches(en).Cast<Match>().Select(m => m.Value).ToList();
                foreach (var l in UiText.AllLangs)
                {
                    var t = UiText.Get(k, l);
                    Assert.IsTrue(UiText.Has(k, l), $"{l} {k}");
                    Assert.IsFalse(string.IsNullOrWhiteSpace(t), $"{l} empty {k}");
                    CollectionAssert.AreEquivalent(enPh, ph.Matches(t).Cast<Match>().Select(m => m.Value), $"{l} placeholders differ in {k}");
                    if (l == Lang.Ar) continue;
                    Assert.IsFalse(t.Any(ArabicText.IsRtl), $"{l} has Arabic letters in {k}");
                    Assert.AreEqual(t, ArabicText.Display(t), $"{l} line reordered: {k}");
                }
            }
            foreach (var up in Economy.Upgrades) { Assert.IsTrue(keys.Contains("m_up_" + up), up); Assert.IsTrue(keys.Contains("m_upd_" + up), up); }
            foreach (var p in new[] { "none", "cat", "dog" }) Assert.IsTrue(keys.Contains("m_pet_" + p), p);
            Assert.AreEqual("Lucky wheel", UiText.Get("m_wheel", Lang.En));
            Assert.AreEqual("+250 coins", UiText.Format("m_got_coins", Lang.En, 250));
            Assert.IsTrue(ArabicText.Display(UiText.Format("m_level", Lang.Ar, 2, 5)).Contains("2"));
        }
    }
}
