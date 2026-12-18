using System;
using MomNext.Core;
using NUnit.Framework;

namespace MomNext.Tests
{
    public class SeasonTests
    {
        static DateTime D(int y, int m, int d) => new DateTime(y, m, d);

        [Test] public void The_Calendar_Picks_The_Right_Season()
        {
            Assert.AreEqual(Season.Christmas, Seasons.Current(D(2026, 12, 18)));
            Assert.AreEqual(Season.NewYear, Seasons.Current(D(2026, 12, 31)));
            Assert.AreEqual(Season.NewYear, Seasons.Current(D(2027, 1, 2)));
            Assert.AreEqual(Season.Football, Seasons.Current(D(2027, 1, 20)), "the Asian Cup comes before winter");
            Assert.AreEqual(Season.Ramadan, Seasons.Current(D(2027, 2, 20)));
            Assert.AreEqual(Season.Eid, Seasons.Current(D(2027, 3, 11)));
            Assert.AreEqual(Season.Eid, Seasons.Current(D(2027, 5, 17)));
            Assert.AreEqual(Season.Summer, Seasons.Current(D(2027, 6, 20)));
            Assert.AreEqual(Season.Wedding, Seasons.Current(D(2027, 8, 10)));
            Assert.AreEqual(Season.Winter, Seasons.Current(D(2027, 12, 5)));
            Assert.AreEqual(Season.None, Seasons.Current(D(2027, 10, 10)));
            Assert.AreEqual(Season.Football, Seasons.Current(D(2028, 6, 20)), "the euro comes before summer");
        }

        [Test] public void Every_Season_Has_Its_Words_Goals_And_A_Real_End()
        {
            foreach (Season s in Enum.GetValues(typeof(Season)))
            {
                if (s == Season.None) continue;
                var d = Seasons.Def(s); Assert.NotNull(d, s.ToString());
                foreach (var l in UiText.AllLangs)
                {
                    Assert.AreNotEqual(d.Key, UiText.Get(d.Key, l), s + " name in " + l);
                    Assert.AreNotEqual("token_" + d.Token, UiText.Get("token_" + d.Token, l), s + " token in " + l);
                }
                Assert.Greater(d.TokenGoalTotal, d.TokenGoalRun); Assert.Greater(d.RewardCoins, 0); Assert.Greater(d.RewardGems, 0);
            }
            Assert.AreEqual(D(2026, 12, 26), Seasons.Ends(D(2026, 12, 18)));
            Assert.AreEqual(D(2027, 1, 2), Seasons.Ends(D(2026, 12, 28)));
            Assert.AreEqual(Seasons.SaveKey(Season.NewYear, D(2026, 12, 30)), Seasons.SaveKey(Season.NewYear, D(2027, 1, 1)), "one New Year is one season");
            Assert.AreNotEqual(Seasons.SaveKey(Season.Ramadan, D(2027, 2, 20)), Seasons.SaveKey(Season.Ramadan, D(2028, 2, 1)), "next year starts fresh");
        }

        [Test] public void Progress_Counts_Goals_Pays_Once_And_Persists()
        {
            var d = Seasons.Def(Season.Christmas); var p = new SeasonProgress();
            Assert.AreEqual(1, p.AddRun(d, d.TokenGoalRun, 100), "a full run meets the one-run goal");
            Assert.IsFalse(p.CanClaim(d));
            while (!p.TotalGoal(d)) p.AddRun(d, 5, 40);
            p.AddRun(d, 0, d.MetresGoal);
            Assert.AreEqual(3, p.GoalsMet(d)); Assert.IsTrue(p.CanClaim(d));
            p.Claimed = true; Assert.IsFalse(p.CanClaim(d), "the reward pays once");
            var back = SeasonProgress.Parse(p.Serialize());
            Assert.AreEqual(p.Tokens, back.Tokens); Assert.AreEqual(p.BestRun, back.BestRun); Assert.AreEqual(p.Metres, back.Metres); Assert.IsTrue(back.Claimed);
            Assert.AreEqual(0, SeasonProgress.Parse("garbage").Tokens);
        }

        [Test] public void Tokens_Turn_Up_On_A_Real_Run()
        {
            int total = 0;
            for (uint seed = 1; seed <= 10; seed++)
            {
                var e = new EndlessDirector(seed) { ActiveSeason = Season.Christmas };
                new Bot().PlayEndless(e, 90);
                Assert.LessOrEqual(e.SeasonTokens, e.Coins, "a token is one of the coins");
                total += e.SeasonTokens;
            }
            Assert.Greater(total, 10 * 3, "a 90 second run finds a few tokens");
            foreach (var d in Seasons.Defs) Assert.LessOrEqual(d.TokenGoalRun, total / 10 + 2, "the one-run goal is reachable on a real run");
            var off = new EndlessDirector(1); new Bot().PlayEndless(off, 90);
            Assert.AreEqual(0, off.SeasonTokens, "no season, no tokens");
        }
    
        [Test] public void Combo_Tiers_Climb_In_Order_And_Have_Words()
        {
            Assert.AreEqual(-1, ComboTiers.Tier(4)); Assert.AreEqual(0, ComboTiers.Tier(5)); Assert.AreEqual(5, ComboTiers.Tier(99));
            int last = -1, news = 0;
            for (int c = 0; c <= 60; c++) { int t = ComboTiers.Tier(c); Assert.GreaterOrEqual(t, last); last = t; if (ComboTiers.NewTier(c)) news++; }
            Assert.AreEqual(6, news, "six tiers: good to legendary");
            foreach (var k in ComboTiers.Keys) foreach (Lang l in UiText.AllLangs) Assert.IsFalse(string.IsNullOrEmpty(UiText.Get(k, l)), k + " " + l);
        }
}
}
