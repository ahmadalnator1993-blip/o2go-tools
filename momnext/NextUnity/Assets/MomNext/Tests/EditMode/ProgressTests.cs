using System;
using System.Linq;
using MomNext.Core;
using NUnit.Framework;

namespace MomNext.Tests
{
    /// The deep study's progress loop: family goals in every run, sweets and the sorry revive, Mom's mood wheel, the daily
    /// restriction challenge, the new seasons, season outfits for coins, harder showdowns, visible upgrade levels, the ad
    /// rhythm and no energy system.
    public class ProgressTests
    {
        static EndlessDirector Watched(EndlessDirector d, RunWatch w, Bot bot, double seconds)
        {
            while (!d.Finished && d.Clock < seconds - 1e-9)
            {
                bot.Drive(d);
                d.Update(1f / 60f);
                w.Observe(d);
                d.Events.Clear();
            }
            return d;
        }

        static EndlessDirector Stage(int id) => new EndlessDirector(new StagePlan(CampaignBook.Get(id), false)) { PowersOn = false, RidesOn = false, MischiefOn = false };

        // ---------------------------------------------------------------- the run's watcher

        [Test] public void The_Watcher_Counts_Slipper_Hits_Roof_Dodges_And_Clean_Coins()
        {
            var w = new RunWatch();
            w.Event("hit", "Throw", false); w.Event("hit", "Box", false); w.Event("hit", "Throw", true);
            Assert.AreEqual(2, w.SlipperHits, "only slippers count as slipper hits");
            w.Event("perfect_dodge", "", true); w.Event("perfect_dodge", "", false);
            Assert.AreEqual(1, w.RoofDodges, "a dodge counts up on the cars only");
            for (uint seed = 1; seed <= 12; seed++)
            {
                var e = new EndlessDirector(seed); var rw = new RunWatch();
                Watched(e, rw, new Bot(), 90);
                Assert.LessOrEqual(rw.SlipperHits, e.Hits + 1, $"seed {seed}");
                Assert.LessOrEqual(rw.BestCleanCoins, e.Coins, $"seed {seed}");
                Assert.LessOrEqual(rw.RoofMetres, e.Distance + 1e-6, $"seed {seed}");
                Assert.LessOrEqual(rw.NoCoinMetres, e.Distance + 1e-6); Assert.LessOrEqual(rw.NoJumpMetres, e.Distance + 1e-6);
                Assert.LessOrEqual(rw.RoofDodges, e.SlipperDodges);
                if (e.Hits == 0) Assert.AreEqual(e.Coins, rw.BestCleanCoins, "no hit: every coin was clean");
                var r = RunStats.From(e, rw);
                Assert.AreEqual(rw.SlipperHits, r.SlipperHits); Assert.AreEqual(e.BusRuns, r.Buses); Assert.AreEqual(e.SpringJumps, r.Springs);
            }
        }

        [Test] public void A_Kid_Who_Never_Jumps_Runs_The_Whole_Way_Without_A_Jump()
        {
            var e = new EndlessDirector(5); var w = new RunWatch();
            Watched(e, w, new Bot { NeverJumpOrSlide = true }, 40);
            Assert.Greater(e.Distance, 50);
            Assert.AreEqual(0, e.Runner.Jumps);
            Assert.Greater(w.NoJumpMetres, e.Distance - 2, "no jump at all: the whole run is one stretch");
        }

        // ---------------------------------------------------------------- family goals in stages too

        [Test] public void Family_Goals_Count_In_Campaign_Stages()
        {
            var e = Stage(1); var w = new RunWatch();
            Watched(e, w, new Bot(), 400);
            Assert.IsTrue(e.Won, "the plain kid finishes stage 1");
            var book = new MissionBook(); var wallet = new EndlessProgress();
            var met = book.Apply(RunStats.From(e, w), wallet);
            Assert.IsTrue(met.Any(m => m.Giver == FamilyMember.Dad), "Dad's first goal (300 m) is met on a stage");
            Assert.Greater(wallet.BankedCoins, 0);
            var jar = new SweetJar(); jar.Add(MissionBook.SweetsOf(met));
            Assert.Greater(jar.Sweets, 0); Assert.AreEqual(Math.Min(MoodWheel.MaxSpins, jar.Sweets), jar.Spins, "each sweet earned is a spin of the wheel");
        }

        // ---------------------------------------------------------------- sweets and the sorry revive

        [Test] public void The_Sorry_Revive_Never_Costs_More_Than_Two_Sweets()
        {
            for (int m = 0; m <= 100000; m += 250) { Assert.LessOrEqual(SorryRevive.Price(m), 2); Assert.GreaterOrEqual(SorryRevive.Price(m), 1); }
            var jar = new SweetJar();
            Assert.IsFalse(SorryRevive.CanPay(jar, 1)); Assert.IsFalse(SorryRevive.Pay(jar, 1), "an empty jar pays nothing");
            jar.Add(3, false);
            Assert.IsTrue(SorryRevive.Pay(jar, 9)); Assert.AreEqual(1, jar.Sweets, "a price over two is still two");
            jar.FreeRevives = 1;
            Assert.IsTrue(SorryRevive.Pay(jar, 2)); Assert.AreEqual(1, jar.Sweets, "the wheel's free kiss is used first"); Assert.AreEqual(0, jar.FreeRevives);
            var d = new EndlessDirector(3);
            Assert.AreEqual(1, d.MaxRevives, "one revive a run");
            Assert.LessOrEqual(d.ReviveCost, SorryRevive.MaxPrice);
            var back = SweetJar.Parse(jar.Serialize());
            Assert.AreEqual(jar.Sweets, back.Sweets); Assert.AreEqual(jar.Earned, back.Earned); Assert.AreEqual(jar.Spins, back.Spins);
            Assert.AreEqual(0, SweetJar.Parse("s9;1;2;3;4;5;6").Sweets, "another version starts empty");
            Assert.AreEqual(0, SweetJar.Parse("s1;-4;2;3;4;5;6").Sweets, "a broken save starts empty");
            Assert.AreEqual(1, GiftSweets.For(1)); Assert.AreEqual(3, GiftSweets.For(DailyGift.Days), "the seventh day's gift has three sweets");
        }

        // ---------------------------------------------------------------- Mom's mood wheel

        [Test] public void The_Mood_Wheel_Lands_On_Every_Prize_And_Pays_It()
        {
            var hit = new int[MoodWheel.Segments.Length];
            for (int i = 0; i < 1000; i++) hit[MoodWheel.Pick(i / 1000.0)]++;
            for (int s = 0; s < hit.Length; s++) { Assert.Greater(hit[s], 0, "segment " + s); Assert.AreEqual(MoodWheel.Chance(s), hit[s] / 1000.0, .01); }
            Assert.AreEqual(1.0, Enumerable.Range(0, hit.Length).Sum(MoodWheel.Chance), 1e-9);
            foreach (MoodPrize p in Enum.GetValues(typeof(MoodPrize)))
            {
                Assert.Contains(p, MoodWheel.Segments, p + " is on the wheel");
                foreach (var l in UiText.AllLangs) Assert.AreNotEqual(MoodWheel.Key(p), UiText.Get(MoodWheel.Key(p), l), p + " " + l);
            }
            var jar = new SweetJar(); var w = new EndlessProgress();
            Assert.AreEqual(-1, MoodWheel.Spin(jar, w, .5), "no sweet, no spin");
            jar.Add(5);
            Assert.AreEqual(MoodWheel.MaxSpins, jar.Spins, "at most three spins wait");
            MoodWheel.Grant(MoodPrize.Coins250, w, jar); Assert.AreEqual(250, w.BankedCoins);
            MoodWheel.Grant(MoodPrize.HeadStart, w, jar); MoodWheel.Grant(MoodPrize.FreeRevive, w, jar); MoodWheel.Grant(MoodPrize.Forgiven, w, jar);
            Assert.AreEqual(1, jar.HeadStarts); Assert.AreEqual(1, jar.FreeRevives); Assert.AreEqual(1, jar.Forgiven);
            int spins = jar.Spins; MoodWheel.Grant(MoodPrize.Sweet, w, jar);
            Assert.AreEqual(6, jar.Sweets); Assert.AreEqual(spins, jar.Spins, "the wheel's sweet gives no new spin");
            Assert.GreaterOrEqual(MoodWheel.Spin(jar, w, .99), 0); Assert.AreEqual(spins - 1, jar.Spins);
            var e = new EndlessDirector(2); float gap = e.Gap;
            MoodWheel.ApplyHeadStart(e);
            Assert.Greater(e.Gap, gap, "Mom starts further back"); Assert.AreEqual(PowerKind.Shawarma, e.Power, "with the pull from the first step");
        }

        // ---------------------------------------------------------------- the daily restriction challenge

        [Test] public void The_Daily_Challenge_Turns_Each_Day_And_Pays_Once()
        {
            Assert.AreNotEqual(DailyChallenge.KindFor(100), DailyChallenge.KindFor(101));
            Assert.AreEqual(DailyChallenge.KindFor(100), DailyChallenge.KindFor(103));
            Assert.AreEqual(500, DailyChallenge.Target(ChallengeKind.RoofMetres)); Assert.AreEqual(300, DailyChallenge.Target(ChallengeKind.NoCoinMetres)); Assert.AreEqual(150, DailyChallenge.Target(ChallengeKind.NoJumpMetres));
            int roofDay = Enumerable.Range(0, 3).First(d => DailyChallenge.KindFor(d) == ChallengeKind.RoofMetres);
            var c = new DailyChallenge(); var wallet = new EndlessProgress(); var jar = new SweetJar();
            Assert.IsFalse(c.Apply(roofDay, new RunWatch { RoofMetres = 300 }, wallet, jar));
            Assert.AreEqual(300, c.Progress);
            Assert.IsTrue(c.Apply(roofDay, new RunWatch { RoofMetres = 250 }, wallet, jar), "the roof metres add up over the day");
            Assert.AreEqual(DailyChallenge.Coins, wallet.BankedCoins); Assert.AreEqual(DailyChallenge.Sweets, jar.Sweets);
            Assert.IsFalse(c.Apply(roofDay, new RunWatch { RoofMetres = 900 }, wallet, jar), "paid once a day");
            Assert.AreEqual(DailyChallenge.Coins, wallet.BankedCoins);
            int coinDay = Enumerable.Range(roofDay + 1, 3).First(d => DailyChallenge.KindFor(d) == ChallengeKind.NoCoinMetres);
            Assert.IsFalse(c.Apply(coinDay, new RunWatch { NoCoinMetres = 200 }, wallet, jar));
            Assert.IsFalse(c.Apply(coinDay, new RunWatch { NoCoinMetres = 250 }, wallet, jar), "a stretch without coins must be one stretch");
            Assert.AreEqual(250, c.Progress);
            var back = DailyChallenge.Parse(c.Serialize());
            Assert.AreEqual(c.Day, back.Day); Assert.AreEqual(c.Progress, back.Progress); Assert.AreEqual(c.Paid, back.Paid);
            Assert.AreEqual(-1, DailyChallenge.Parse("c4;1;2;0").Day);
            foreach (ChallengeKind k in Enum.GetValues(typeof(ChallengeKind)))
                foreach (var l in UiText.AllLangs) StringAssert.Contains("{0}", UiText.Get(DailyChallenge.TextKey(k), l));
        }

        [Test] public void The_No_Jump_Challenge_Can_Be_Done_By_Playing()
        {
            int day = Enumerable.Range(0, 3).First(d => DailyChallenge.KindFor(d) == ChallengeKind.NoJumpMetres);
            int done = 0; var ran = new System.Collections.Generic.List<int>();
            for (uint seed = 1; seed <= 10; seed++)
            {   // a careful player who simply stops jumping: lane changes alone
                var e = new EndlessDirector(seed); var w = new RunWatch();
                Watched(e, w, new Bot { NeverJumpOrSlide = true }, 60);
                ran.Add(e.DistanceMetres);
                if (new DailyChallenge().Apply(day, w, new EndlessProgress(), new SweetJar())) done++;
            }
            Assert.Greater(done, 2, "150 m without a jump is within reach; ran " + string.Join(", ", ran));
        }

        // ---------------------------------------------------------------- seasons

        [Test] public void Snow_Days_And_Back_To_School_Are_Seasons_Of_Their_Own()
        {
            Assert.AreEqual(Season.BackToSchool, Seasons.Current(new DateTime(2027, 9, 5)));
            Assert.AreEqual(Season.None, Seasons.Current(new DateTime(2027, 9, 20)));
            int winter = 0, snow = 0;
            for (var d = new DateTime(2026, 12, 1); d < new DateTime(2029, 3, 1); d = d.AddDays(1))
            {
                var s = Seasons.Current(d);
                if (s == Season.SnowDay)
                {
                    snow++;
                    Assert.IsTrue(d.Month == 12 || d.Month <= 2, "snow only in winter: " + d.ToShortDateString());
                    Assert.LessOrEqual((Seasons.Ends(d) - d).TotalDays, 3, "a snow day is short");
                }
                if (s == Season.Winter || s == Season.SnowDay) winter++;
            }
            Assert.Greater(snow, 3, "snow days come every winter");
            Assert.Less(snow, winter / 5, "and they are rare");
            foreach (var s in new[] { Season.SnowDay, Season.BackToSchool })
            {
                var def = Seasons.Def(s); Assert.NotNull(def);
                Assert.NotNull(Wardrobe.EventFor(s), s + " has its own outfit");
            }
            var e = new EndlessDirector(new StagePlan(CampaignBook.Get(3), false)) { ActiveSeason = Season.SnowDay };
            Watched(e, new RunWatch(), new Bot(), 120);
            Assert.Greater(e.SeasonTokens, 0, "a stage street carries the season's tokens too");
        }

        [Test] public void Season_Outfits_Are_Free_In_Season_And_For_Coins_After()
        {
            foreach (var ev in Wardrobe.Events)
            {
                Assert.Greater(ev.Look.Price, 0, ev.Look.Id + " has a coin price");
                Assert.IsTrue(Wardrobe.IsEvent(ev.Look.Id)); Assert.AreSame(ev.Look, Wardrobe.Find(ev.Look.Id));
                Assert.IsFalse(Economy.CoinPacks.Contains(ev.Look.Id), "never a store product");
                Assert.NotNull(Seasons.Def(ev.Season), ev.Look.Id + " belongs to a real season");
                foreach (var l in UiText.AllLangs) Assert.AreNotEqual(ev.Key, UiText.Get(ev.Key, l), ev.Key + " " + l);
            }
            var w = new Wardrobe(); var wallet = new EndlessProgress { BankedCoins = 1000 };
            var snow = Wardrobe.EventFor(Season.SnowDay).Look;
            Assert.IsTrue(w.Grant(snow.Id), "the season's reward"); Assert.AreEqual(1000, wallet.BankedCoins, "free");
            Assert.IsFalse(w.Grant(snow.Id)); Assert.IsFalse(w.Grant("golden"), "only season outfits are given");
            var school = Wardrobe.EventFor(Season.BackToSchool).Look;
            Assert.IsTrue(w.Buy(school.Id, wallet)); Assert.AreEqual(1000 - school.Price, wallet.BankedCoins, "bought with coins after its season");
            Assert.IsTrue(w.Wear(school.Id));
            var back = Wardrobe.Parse(w.Serialize());
            Assert.AreEqual(school.Id, back.Worn); Assert.IsTrue(back.Owned.Contains(snow.Id));
        }

        // ---------------------------------------------------------------- showdowns

        [Test] public void Showdown_Stages_Are_Harder_And_Pay_More()
        {
            for (int id = 6; id <= 30; id += 6)
            {
                var boss = CampaignBook.Get(id); var before = CampaignBook.Get(id - 1);
                Assert.IsTrue(boss.Boss);
                Assert.Greater(boss.StartSpeed(false) - before.StartSpeed(false), GameConfig.StageSpeedStep + .1f, "stage " + id + " jumps in speed");
                Assert.Greater(boss.D0(false) - before.D0(false), GameConfig.StageDifficultyStep + .01f, "stage " + id + ": a busier street, more slippers");
                Assert.Greater(boss.CoinGoal, before.CoinGoal + 1);
                Assert.AreEqual(GameConfig.FirstWinBonus(id, false) * StageDef.BossRewardMul, boss.FirstWinBonus(false));
                Assert.AreEqual(1, boss.CleanHits); Assert.AreEqual(0, before.CleanHits);
            }
            var c = new CampaignSave();
            for (int id = 1; id <= 5; id++) c.Record(id, false, true, 0, 0);
            var o = c.Record(6, false, true, CampaignSave.StageGoal(6), 1);
            Assert.AreEqual(7, o.StarsNow, "a showdown won with one knock still has its three stars");
            var five = new CampaignSave(); for (int id = 1; id <= 4; id++) five.Record(id, false, true, 0, 0);
            Assert.AreEqual(3, five.Record(5, false, true, CampaignSave.StageGoal(5), 1).StarsNow, "an ordinary stage wants no knock at all");
            foreach (var l in UiText.AllLangs) { Assert.IsTrue(UiText.Has("c_goal_clean_boss", l)); Assert.IsTrue(UiText.Has("boss_card", l)); }
        }

        // ---------------------------------------------------------------- upgrades you can see

        [Test] public void Upgrade_Levels_Show_As_Pips_And_A_Name_That_Grows()
        {
            Assert.AreEqual(0, UpgradeLook.Tier(0)); Assert.AreEqual(1, UpgradeLook.Tier(1)); Assert.AreEqual(1, UpgradeLook.Tier(2));
            Assert.AreEqual(2, UpgradeLook.Tier(3)); Assert.AreEqual(2, UpgradeLook.Tier(4)); Assert.AreEqual(3, UpgradeLook.Tier(Economy.UpgradeMax));
            Assert.AreEqual(Economy.UpgradeMax, UpgradeLook.Pips(0).Length);
            Assert.AreEqual(3, UpgradeLook.Pips(3).Count(p => p));
            foreach (var id in Economy.Upgrades)
            {
                var seen = new System.Collections.Generic.HashSet<string>();
                for (int lv = 0; lv <= Economy.UpgradeMax; lv++)
                {
                    var k = UpgradeLook.NameKey(id, lv); seen.Add(k);
                    foreach (var l in UiText.AllLangs) Assert.AreNotEqual(k, UiText.Get(k, l), k + " " + l);
                }
                Assert.AreEqual(4, seen.Count, id + ": the name changes at levels 1, 3 and 5");
            }
            Assert.AreEqual(4, UpgradeLook.TierColours.Distinct().Count());
        }

        // ---------------------------------------------------------------- ads and no energy

        [Test] public void The_Forced_Ad_Comes_Every_Third_Run_And_Never_On_The_First_Day()
        {
            var p = new AdPacer(); int forced = 0;
            for (int i = 0; i < 9; i++) if (p.RunEnded(10, false, false)) forced++;
            Assert.AreEqual(0, forced, "the first day has none");
            for (int i = 0; i < 9; i++) if (p.RunEnded(11, false, false)) forced++;
            Assert.AreEqual(3, forced, "one in three runs after that");
            Assert.IsFalse(p.RunEnded(11, true, false) || p.RunEnded(11, true, false) || p.RunEnded(11, true, false), "no ads bought: none");
        }

        [Test] public void Runs_Never_Cost_Anything_There_Is_No_Energy()
        {
            foreach (var t in typeof(EndlessDirector).Assembly.GetTypes().Where(x => x.Namespace == typeof(EndlessDirector).Namespace))   // the game's own types, not these tests
            {
                var names = new[] { t.Name }.Concat(t.GetMembers().Select(m => m.Name));
                foreach (var n in names)
                    foreach (var bad in new[] { "Energy", "Stamina", "Lives", "Heart" })
                        Assert.IsFalse(n.Contains(bad), t.Name + "." + n + " looks like an energy system");
            }
            var wallet = new EndlessProgress { BankedCoins = 0 };
            var camp = new CampaignSave();
            for (int i = 0; i < 60; i++)
            {   // sixty lost tries in a row: the stage stays open and nothing is taken
                Assert.IsTrue(camp.IsOpen(1, false));
                camp.Record(1, false, false, 0, 5);
                wallet.Record(10, 0);
            }
            Assert.AreEqual(0, wallet.BankedCoins); Assert.IsTrue(camp.IsOpen(1, false));
            Assert.AreEqual(60, wallet.Runs);
        }
    }
}
