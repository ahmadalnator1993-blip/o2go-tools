using System;
using System.Collections.Generic;
using System.Linq;
using MomNext.Core;
using NUnit.Framework;

namespace MomNext.Tests
{
    /// The 30-stage campaign (Core/Campaign.cs): every stage, normal and hard, can be won by the plain kid with no powers,
    /// no rides and no hero; the coin star is within reach; stars, first-win coins, chests and prizes are paid once.
    public class CampaignTests
    {
        static EndlessDirector Stage(int id, bool hard)
        {
            var d = new EndlessDirector(new StagePlan(CampaignBook.Get(id), hard)) { PowersOn = false, RidesOn = false, MischiefOn = false };
            return d;
        }

        [Test]
        public void ThirtyStagesInFiveWorldsWithTheirNames()
        {
            Assert.AreEqual(30, CampaignBook.Stages.Length);
            for (int i = 0; i < 30; i++)
            {
                var s = CampaignBook.Stages[i];
                Assert.AreEqual(i + 1, s.Id); Assert.AreEqual(i / 6, s.World);
                foreach (Lang l in Enum.GetValues(typeof(Lang))) Assert.IsFalse(string.IsNullOrEmpty(s.Name(l)), "stage " + s.Id + " " + l);
                Assert.IsNotNull(s.Events); Assert.IsNotNull(s.Sets);
            }
            Assert.AreEqual("الباب الأزرق", CampaignBook.Get(1).Name(Lang.Ar));
            Assert.AreEqual("آخر هروب", CampaignBook.Get(30).Name(Lang.Ar));
            for (int w = 0; w < 5; w++) Assert.IsTrue(CampaignBook.Get(w * 6 + 6).Boss, "stage 6 of world " + (w + 1) + " is a showdown");
        }

        [Test]
        public void TheSameStageIsTheSameStreetEveryPlay()
        {
            for (int id = 1; id <= 30; id += 7)
            {
                var a = new EndlessPlanner(new StagePlan(CampaignBook.Get(id), false)); a.PlanUntil(60);
                var b = new EndlessPlanner(new StagePlan(CampaignBook.Get(id), false)); b.PlanUntil(60);
                Assert.AreEqual(a.Rows.Count, b.Rows.Count);
                for (int i = 0; i < a.Rows.Count; i++) { Assert.AreEqual(a.Rows[i].T, b.Rows[i].T, 1e-9); Assert.AreEqual(a.Rows[i].Row.ToString(), b.Rows[i].Row.ToString()); }
                var h = new EndlessPlanner(new StagePlan(CampaignBook.Get(id), true)); h.PlanUntil(60);
                Assert.AreNotEqual(a.Seed, h.Seed, "hard mode has its own streets");
                Assert.Greater(h.Kin.V0, a.Kin.V0, "hard mode starts faster");
            }
        }

        [Test]
        public void LaterStagesAreLongerFasterAndHarder()
        {
            for (int id = 2; id <= 30; id++)
            {
                var p = CampaignBook.Get(id - 1); var s = CampaignBook.Get(id);
                Assert.GreaterOrEqual(s.Metres(false) - (s.Boss ? GameConfig.BossExtraMetres : 0), p.Metres(false) - (p.Boss ? GameConfig.BossExtraMetres : 0));
                float bs = s.Boss ? StageDef.BossSpeedBonus : 0, bp = p.Boss ? StageDef.BossSpeedBonus : 0;
                float ds = s.Boss ? StageDef.BossDifficultyBonus : 0, dp = p.Boss ? StageDef.BossDifficultyBonus : 0;
                Assert.Greater(s.StartSpeed(false) - bs, p.StartSpeed(false) - bp, "without the showdown's own bump");
                Assert.Greater(s.D0(false) - ds + 1e-5f, p.D0(false) - dp);
                if (s.Boss) { Assert.Greater(s.StartSpeed(false), p.StartSpeed(false)); Assert.Greater(s.D0(false), p.D0(false)); }
            }
        }

        [Test]
        public void EveryStageCanBeWonByThePlainKid([Values(false, true)] bool hard)
        {
            var lost = new List<string>();
            for (int id = 1; id <= 30; id++)
            {
                var d = Stage(id, hard);
                new Bot().PlayEndless(d, 400);
                if (!d.Won) lost.Add(id + " (caught at " + d.DistanceMetres + " m of " + d.Level.Metres + ", " + d.Hits + " hits, the last by " + d.LossCause + ")");
                else
                {
                    Assert.GreaterOrEqual(d.Distance, d.Level.Metres - 1);
                    Assert.Contains("finish", d.Log.Where(l => l.StartsWith("ev ")).Select(l => l.Split(' ').Last()).ToList());
                }
            }
            Assert.IsEmpty(lost, (hard ? "hard " : "") + "stages the plain kid could not win: " + string.Join(", ", lost));
        }

        [Test]
        public void TheCoinStarIsWithinReach([Values(false, true)] bool hard)
        {
            for (int id = 1; id <= 30; id++)
            {
                var p = new EndlessPlanner(new StagePlan(CampaignBook.Get(id), hard));
                p.PlanUntil(400);
                int goal = CampaignBook.Get(id).CoinGoal;   // the busier street leaves a little less room for coins on hard
                Assert.GreaterOrEqual(p.CoinsBeforeFinish, hard ? 4 * goal / 3 : 3 * goal / 2, "stage " + id + " plants well over its coin goal");
            }
        }

        [Test]
        public void TheRunInToTheFinishLineIsClear()
        {
            for (int id = 1; id <= 30; id++)
            {
                var p = new EndlessPlanner(new StagePlan(CampaignBook.Get(id), false)); p.PlanUntil(400);
                Assert.IsFalse(p.Rows.Any(r => r.M >= p.QuietFrom), "stage " + id + ": no obstacle in the last " + StagePlan.RunIn + " m");
                Assert.IsFalse(p.Pickups.Any(c => c.M >= p.QuietFrom && c.Food == null), "stage " + id + ": no coin past the run-in");
            }
        }

        [Test]
        public void StageEventsAreTheStagesOwnInOrder()
        {
            foreach (int id in new[] { 6, 12, 18, 29, 30 })
            {
                var def = CampaignBook.Get(id);
                var p = new EndlessPlanner(new StagePlan(def, false)); p.PlanUntil(400);
                var got = p.Events.Select(e => e.Kind).ToList();
                Assert.IsNotEmpty(got, "stage " + id + " has events");
                for (int i = 0; i < got.Count; i++) Assert.AreEqual(def.Events[i], got[i], "stage " + id + " event " + i);
            }
        }

        [Test]
        public void OnlyStageOneIsOpenAtFirstAndWinsOpenTheNext()
        {
            var c = new CampaignSave();
            Assert.IsTrue(c.IsOpen(1, false)); Assert.IsFalse(c.IsOpen(2, false)); Assert.IsFalse(c.HardOpen);
            var lose = c.Record(1, false, false, 3, 2);
            Assert.IsFalse(lose.OpenedNext); Assert.AreEqual(0, lose.FirstWinCoins); Assert.IsFalse(c.IsOpen(2, false));
            var win = c.Record(1, false, true, 2, 1);
            Assert.IsTrue(win.OpenedNext); Assert.IsTrue(c.IsOpen(2, false)); Assert.AreEqual(1, c.StarCount(1, false));
            Assert.AreEqual(GameConfig.FirstWinBonus(1, false), win.FirstWinCoins);
            Assert.AreEqual(0, c.Record(1, false, true, 2, 1).FirstWinCoins, "the first-win bonus is paid once");
            Assert.AreEqual(0, c.Record(3, false, true, 99, 0).StarsNow, "a closed stage records nothing");
            Assert.AreEqual(2, c.Current(false), "the map's current stage is the first unwon one");
        }

        [Test]
        public void StarsAreKeptIndependentlyAndNeverLost()
        {
            var c = new CampaignSave();
            int goal = CampaignBook.Get(1).CoinGoal;
            c.Record(1, false, true, goal, 3);            // finish + coins
            Assert.AreEqual(3, c.StarsOf(1, false));
            var o = c.Record(1, false, true, 0, 0);       // finish + no hit
            Assert.AreEqual(7, c.StarsOf(1, false)); Assert.AreEqual(4, o.NewStars);
            c.Record(1, false, false, 0, 9);
            Assert.AreEqual(3, c.StarCount(1, false), "a later loss takes nothing away");
        }

        [Test]
        public void WorldEndChestAndPrizeArePaidOnce()
        {
            var c = new CampaignSave();
            for (int id = 1; id <= 6; id++)
            {
                var o = c.Record(id, false, true, 999, 0);
                if (id == 6) Assert.AreEqual(GameConfig.FirstWinBonus(6, false) * StageDef.BossRewardMul + GameConfig.WorldEndCoins, o.FirstWinCoins, "the showdown pays double and the world's end adds 100");
                if (id == 4) Assert.AreEqual(0, o.ChestReady, "12 stars: the chest of world 1 is ready");
                if (id == 6) Assert.AreEqual(0, o.PrizeReady, "18 stars: the prize of world 1 is ready");
            }
            Assert.AreEqual(18, c.WorldStars(0, false));
            Assert.AreEqual(GameConfig.ChestCoins, c.ClaimChest(0, false));
            Assert.AreEqual(0, c.ClaimChest(0, false));
            Assert.AreEqual(CampaignBook.WorldPrize[0], c.ClaimPrize(0));
            Assert.IsNull(c.ClaimPrize(0));
            Assert.IsTrue(c.IsOpen(7, false), "the next world never needs the prize");
        }

        [Test]
        public void HardModeOpensAfterStageThirtyAndKeepsItsOwnStars()
        {
            var c = new CampaignSave();
            for (int id = 1; id <= 29; id++) c.Record(id, false, true, 0, 1);
            Assert.IsFalse(c.HardOpen);
            var o = c.Record(30, false, true, 0, 1);
            Assert.IsTrue(o.HardOpened); Assert.IsTrue(c.IsOpen(1, true)); Assert.IsFalse(c.IsOpen(2, true));
            var h = c.Record(1, true, true, 0, 0);
            Assert.AreEqual(GameConfig.FirstWinBonus(1, true), h.FirstWinCoins);
            Assert.AreEqual(GameConfig.FirstWinBonus(1, false) * 2, GameConfig.FirstWinBonus(1, true), "hard pays double");
            Assert.AreEqual(5, c.StarsOf(1, true)); Assert.AreEqual(1, c.StarsOf(1, false));
        }

        [Test]
        public void SaveRoundTripsAndBrokenSavesAreFresh()
        {
            var c = new CampaignSave();
            for (int id = 1; id <= 8; id++) c.Record(id, false, true, id * 3, id % 2);
            c.ClaimChest(0, false);
            var back = CampaignSave.Parse(c.Serialize());
            Assert.AreEqual(c.Serialize(), back.Serialize());
            Assert.AreEqual(c.TotalStars(false), back.TotalStars(false));
            Assert.IsTrue(back.ChestClaimed(0, false));
            foreach (var bad in new[] { null, "", "garbage", "v1;s=a,b,c;n=-4", "v1;s=99,99" })
            {
                var f = CampaignSave.Parse(bad);
                Assert.IsTrue(f.IsOpen(1, false));
                Assert.LessOrEqual(f.StarsOf(1, false), 7);
            }
        }

        [Test]
        public void OneReviveWithThreeSecondsOfProtection()
        {
            var d = Stage(5, false);
            d.MaxRevives = 1; d.ReviveGrace = GameConfig.ReviveShieldSeconds;
            new Bot().PlayEndless(d, 6);
            d.Caught = true;                                   // as if Mom grabbed the kid
            Assert.IsTrue(d.CanRevive);
            Assert.IsTrue(d.Revive()); Assert.AreEqual(3f, d.Grace, 1e-4); Assert.IsFalse(d.Caught);
            new Bot().PlayEndless(d, 12);
            d.Caught = true;
            Assert.IsFalse(d.CanRevive, "one revive per stage"); Assert.IsFalse(d.Revive());
        }

        [Test]
        public void TheGarageRideRunsOncePerRunWithItsTraits()
        {
            var d = Stage(3, false);
            Assert.IsTrue(d.UseGarageRide(RideKind.EScooter));
            Assert.IsTrue(d.GarageRide); Assert.GreaterOrEqual(d.RideLeft, GameConfig.GarageRideSeconds - 1e-3);
            Assert.IsFalse(d.UseGarageRide(RideKind.Bike), "one at a time and once per run");
            new Bot { Lazy = true }.PlayEndless(d, 6);
            Assert.AreEqual(0, d.Hits, "the e-scooter shrugs knocks off: " + d.RideBlocks);
            var k = Stage(3, false); float jump = k.Runner.JumpHeightM;
            k.UseGarageRide(RideKind.Skate);
            Assert.Greater(k.Runner.JumpHeightM, jump, "the skateboard jumps higher");
        }

        [Test]
        public void StartBoosts()
        {
            var d = Stage(2, false);
            d.StartWith(Stash.Shield); d.StartWith(Stash.Magnet);
            Assert.AreEqual(1, d.Shields); Assert.AreEqual(PowerKind.Shawarma, d.Power);
        }
    }

    public class GoalsTests
    {
        [Test]
        public void LoginWeekFollowsTheSpec()
        {
            var r = DailyGift.Rewards;
            Assert.AreEqual(7, r.Length);
            Assert.AreEqual(50, r[0].Coins); Assert.AreEqual(Stash.Magnet, r[1].Item); Assert.AreEqual(100, r[2].Coins);
            Assert.AreEqual(Stash.Shield, r[3].Item); Assert.AreEqual(150, r[4].Coins); Assert.AreEqual(Stash.RideTrial, r[5].Item);
            Assert.AreEqual(Stash.PremiumChest, r[6].Item);
        }

        [Test]
        public void ThreeDailyTasksAndThreeWeeklyChallengesAreTheSameAllDay()
        {
            Assert.AreEqual(3, GoalBook.DailyFor(500).Length); Assert.AreEqual(3, GoalBook.WeeklyFor(70).Length);
            for (int i = 0; i < 3; i++) Assert.AreEqual(GoalBook.DailyFor(500)[i].Id, GoalBook.DailyFor(500)[i].Id);
            Assert.AreEqual(GoalBook.WeekOf(500), GoalBook.WeekOf(500 + (6 - (500 + 3) % 7)), "same week until the next Saturday");
        }

        [Test]
        public void TasksArePaidOnceAndRollOver()
        {
            var g = new GoalBook(); int day = 400;
            var big = new RunTally { Metres = 99999, Coins = 9999, StagesWon = 50, Stars = 99, Jumps = 999, Slides = 999, NearMiss = 999, CleanMetres = 9999, Rides = 99, BestCombo = 999, Storms = 99, ThreeStars = 99, HardWon = 99 };
            g.Count(day, big);
            for (int i = 0; i < 3; i++) { Assert.IsTrue(g.ClaimDaily(day, i, out var r)); Assert.Greater(r.Coins + r.Gems, 0); Assert.IsFalse(g.ClaimDaily(day, i, out _)); }
            Assert.IsTrue(g.ClaimAllDaily(day, out _)); Assert.IsFalse(g.ClaimAllDaily(day, out _));
            g.Roll(day + 1);
            Assert.IsFalse(g.DailyDone(0), "a new day starts from zero");
            var back = GoalBook.Parse(g.Serialize());
            Assert.AreEqual(g.Serialize(), back.Serialize());
        }

        [Test]
        public void TheBonusTaskOpensOnceADay()
        {
            var g = new GoalBook();
            Assert.IsTrue(g.OpenBonus(300)); Assert.IsFalse(g.OpenBonus(300));
            Assert.IsTrue(g.OpenBonus(301));
        }

        [Test]
        public void AchievementsArePaidOnce()
        {
            var g = new GoalBook();
            g.SetLifetime(GoalKind.Stages, 6);
            var a = GoalBook.Achievements.First(x => x.Kind == GoalKind.Stages);
            Assert.IsTrue(g.ClaimAchievement(a.Id, out var r)); Assert.AreEqual(a.Coins, r.Coins);
            Assert.IsFalse(g.ClaimAchievement(a.Id, out _));
        }

        [Test]
        public void StashKeepsItemsAndNeverGoesNegative()
        {
            var s = new Stash();
            s.Add(Stash.Magnet, 2); s.Add("bogus", 5);
            Assert.IsTrue(s.Use(Stash.Magnet)); Assert.IsTrue(s.Use(Stash.Magnet)); Assert.IsFalse(s.Use(Stash.Magnet));
            Assert.AreEqual(0, s.Of("bogus"));
            s.Add(Stash.Shield, 3);
            Assert.AreEqual(3, Stash.Parse(s.Serialize()).Of(Stash.Shield));
            var r = Stash.OpenPremium(.1, out var item);
            Assert.AreEqual(Stash.Magnet, item); Assert.Greater(r.Coins, 0);
        }

        [Test]
        public void GarageSellsEachVehicleOnce()
        {
            var g = new Garage(); int coins = 2000;
            Assert.IsTrue(g.Owns(RideKind.Skate), "the skateboard is free");
            Assert.IsTrue(g.Buy(RideKind.Bike, ref coins)); Assert.AreEqual(2000 - Garage.Price(RideKind.Bike), coins);
            Assert.IsFalse(g.Buy(RideKind.Bike, ref coins), "owned already");
            Assert.IsFalse(g.Buy(RideKind.EScooter, ref coins), "not enough coins");
            Assert.IsTrue(g.Equip(RideKind.Bike)); Assert.AreEqual(RideKind.Bike, g.EquippedKind);
            Assert.IsFalse(g.Equip(RideKind.Cart));
            var back = Garage.Parse(g.Serialize());
            Assert.IsTrue(back.Owns(RideKind.Bike)); Assert.AreEqual(RideKind.Bike, back.EquippedKind);
        }

        [Test]
        public void ConfigOverridesFromJson()
        {
            int keep = GameConfig.StageBaseMetres, bike = GameConfig.VehiclePrice["Bike"];
            try
            {
                Assert.AreEqual(2, GameConfig.Load("{\"StageBaseMetres\": 400, \"VehiclePrice\": {\"Bike\": 1200}, \"Nope\": 3}"));
                Assert.AreEqual(400, GameConfig.StageMetres(1, false));
                Assert.AreEqual(1200, Garage.Price(RideKind.Bike));
                Assert.AreEqual(0, GameConfig.Load("not json"));
            }
            finally { GameConfig.StageBaseMetres = keep; GameConfig.VehiclePrice["Bike"] = bike; }
        }
    }
}

namespace MomNext.Tests
{
    using NUnit.Framework;
    using MomNext.Core;

    public class CampaignTextTests
    {
        [Test]
        public void EveryCampaignRowHasFiveLanguages()
        {
            foreach (var kv in UiText.CampaignRows)
            {
                Assert.AreEqual(5, kv.Value.Length, kv.Key);
                foreach (var s in kv.Value) Assert.IsFalse(string.IsNullOrWhiteSpace(s), kv.Key);
            }
            foreach (GoalKind k in System.Enum.GetValues(typeof(GoalKind)))
                foreach (var l in UiText.AllLangs) Assert.IsTrue(UiText.Has("goal_" + k, l), "goal_" + k);
            foreach (var it in Stash.Kinds) Assert.IsTrue(UiText.Has("item_" + it, Lang.Tr), it);
            foreach (var p in CampaignBook.WorldPrize) Assert.IsTrue(UiText.Has("prize_" + p, Lang.Fr), p);
            foreach (var p in new[] { "free_shield", "free_magnet", "vehicle_trial", "daily_chest", "bonus_mission" }) Assert.IsTrue(RewardPlacements.IsKnown(p), p);
        }
    }
}
