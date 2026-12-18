using System.Linq;
using MomNext.Core;
using NUnit.Framework;

namespace MomNext.Tests
{
    /// The ideas taken from the deep study of the strongest runners (research/runner-study-deep-2026-12-18.md).
    public class StudyTests
    {
        [Test] public void Safe_Warm_Up_Nothing_To_Hit_For_Three_Seconds_And_A_Coin_Trail()
        {
            for (uint seed = 1; seed <= 300; seed++)
            {
                var p = new EndlessPlanner(seed, 0, (int)(seed % 3));
                p.PlanUntil(12);
                var early = p.Rows.Where(r => r.T < 3.0).ToList();
                Assert.AreEqual(0, early.Count, "seed " + seed + ": a row at " + (early.Count > 0 ? early[0].T.ToString("0.00") : ""));
                Assert.GreaterOrEqual(p.Pickups.Count(c => c.T < 3.0), 5, "seed " + seed + ": the opening coin trail");
            }
        }

        [Test] public void The_Story_Run_In_And_Stages_Keep_Their_Own_Start()
        {
            var p = new EndlessPlanner(7, 70, 1, false, true);
            p.PlanUntil(80);
            Assert.Less(p.Sections[0].T1 - p.Sections[0].T0, 7.5, "after the story the first section is not the long warm-up");
        }

        [Test] public void Coin_Meter_Fills_Then_Um_Mohammad_Stops_Mom()
        {
            var e = new EndlessDirector(11) { Invulnerable = true };
            e.Update(0.5f);
            Assert.IsFalse(e.CanChat);
            e.Input(Act.Chat); e.Update(0.1f);
            Assert.AreEqual(0, e.Chats, "an empty meter does nothing");
            e.GainCoins(EndlessDirector.MeterFull);
            Assert.IsTrue(e.Events.Any(x => x == "meter_full"));
            Assert.IsTrue(e.CanChat);
            e.Input(Act.Chat); e.Update(0.1f);
            Assert.AreEqual(1, e.Chats);
            Assert.AreEqual(0, e.Meter);
            Assert.Greater(e.MomStop, 0f, "Mom stops to talk");
            Assert.IsTrue(e.Events.Any(x => x == "meter_chat"));
        }

        [Test] public void The_Chat_Is_Recorded_So_A_Ghost_Replays_It()
        {
            var e = new EndlessDirector(5) { Invulnerable = true, Recording = new GhostRecord { Seed = 5 } };
            e.Update(0.5f); e.GainCoins(EndlessDirector.MeterFull); e.Input(Act.Chat); e.Update(0.2f);
            Assert.IsTrue(e.Recording.At.Count > 0);
            var back = GhostRecord.Parse(e.Recording.Serialize());
            Assert.IsNotNull(back, "a ghost with a chat still parses");
        }

        [Test] public void Mom_In_A_Rage_Closes_In_Faster_Then_Cools_Off()
        {
            var calm = new EndlessDirector(3);   // not Invulnerable: that switches every pull on the gap off
            var mad = new EndlessDirector(3);
            calm.Update(0.1f); mad.Update(0.1f);
            mad.MomRage = EndlessDirector.RageTime;
            for (int i = 0; i < 120 * 1.5; i++) { calm.Update(1f / 120); mad.Update(1f / 120); }
            Assert.Less(mad.Gap, calm.Gap - 3f, "a boiling Mom gains on him");
            for (int i = 0; i < 120 * 2; i++) mad.Update(1f / 120);
            Assert.AreEqual(0f, mad.MomRage, "it wears off after three seconds");
        }

        [Test] public void Mischief_Level_Rises_Every_Three_Missions_And_Pays_Once()
        {
            Assert.AreEqual(0f, MissionBook.BonusFor(0));
            Assert.AreEqual(.1f, MissionBook.BonusFor(1), 1e-5);
            Assert.AreEqual(1f, MissionBook.BonusFor(40), 1e-5, "capped at double score");
            var b = new MissionBook { Done = 7 };
            Assert.AreEqual(2, b.Level); Assert.AreEqual(2, b.ToNextLevel);
            var e = new EndlessDirector(9) { Invulnerable = true, LevelBonus = .2f };
            for (int i = 0; i < 120 * 5; i++) e.Update(1f / 120);
            int before = e.Score; Assert.Greater(before, 0);
            int paid = e.PayLevelBonus();
            Assert.AreEqual((int)System.Math.Round(before * .2), paid);
            Assert.AreEqual(before + paid, e.Score);
            Assert.AreEqual(0, e.PayLevelBonus(), "once a run");
        }

        [Test] public void New_Mission_Kinds_Count_Roofs_Lines_Balloons_Dodges()
        {
            foreach (MissionKind k in System.Enum.GetValues(typeof(MissionKind)))
                Assert.IsFalse(string.IsNullOrEmpty(UiText.Get("mission_" + k, Lang.Ar)), k.ToString());
            var b = MissionBook.Parse(new MissionBook().Serialize());
            Assert.AreEqual(MissionKind.Metres, b.Slot(0).Kind);
        }

        [Test] public void Timed_Gift_Every_Six_Hours()
        {
            var g = new TimedGift();
            Assert.IsTrue(g.Ready(1000));
            Assert.IsTrue(g.Claim(1000, out int c)); Assert.AreEqual(TimedGift.Coins[0], c);
            Assert.IsFalse(g.Ready(1000 + 359)); Assert.AreEqual(1, g.Wait(1000 + 359));
            Assert.IsFalse(g.Claim(1100, out _));
            Assert.IsTrue(g.Ready(1000 + 360));
            var back = TimedGift.Parse(g.Serialize());
            Assert.AreEqual(1000, back.Last); Assert.AreEqual(1, back.Claimed);
            Assert.IsTrue(TimedGift.Parse("").Ready(0), "a new player's first gift is ready");
            Assert.IsTrue(TimedGift.Parse("junk").Ready(0));
        }

        [Test] public void Menu_Doors_Open_With_Play()
        {
            Assert.IsFalse(Unlocks.Open(0, Unlocks.Missions));
            Assert.IsTrue(Unlocks.Open(1, Unlocks.Missions));
            Assert.IsFalse(Unlocks.Open(4, Unlocks.Ladder));
            Assert.IsTrue(Unlocks.Open(5, Unlocks.Ladder));
            Assert.LessOrEqual(Unlocks.Missions, Unlocks.Shop); Assert.LessOrEqual(Unlocks.Shop, Unlocks.Garage);
        }

        [Test] public void Shop_Magnet_Makes_The_Shawarma_Pull_Last_Longer()
        {
            float Left(int magnet)
            {
                var e = new EndlessDirector(21) { Invulnerable = true };
                e.ApplyUpgrades(new Upgrades { Magnet = magnet });
                e.Update(0.1f);
                for (int i = 0; i < 120 * 90 && e.Power != PowerKind.Shawarma; i++) e.Update(1f / 120);
                return e.Power == PowerKind.Shawarma ? e.PowerLeft : -1;
            }
            float a = Left(0), b = Left(3);
            if (a < 0) Assert.Ignore("no shawarma on this street in 90 s");
            Assert.Greater(b, a * 1.3f);
        }

        [Test] public void Every_New_Study_Text_Has_Five_Languages()
        {
            foreach (var k in new[] { "meter_chat", "meter_full", "meter_chat_cue", "meter_chat_mom", "rage_cue", "best_ahead", "best_passed", "rival_ahead", "rival_passed",
                "gift_timed_ready", "gift_timed_wait", "unlock_new", "first_run_boost", "mission_level", "mission_level_next", "mission_level_up", "level_bonus" })
                foreach (Lang l in System.Enum.GetValues(typeof(Lang)))
                    Assert.IsTrue(UiText.Has(k, l), k + " " + l);
        }
    }
}
