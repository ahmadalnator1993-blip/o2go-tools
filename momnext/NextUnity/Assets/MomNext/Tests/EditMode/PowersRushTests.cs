using System;
using System.Linq;
using System.Text.RegularExpressions;
using MomNext.Core;
using NUnit.Framework;

namespace MomNext.Tests
{
    /// Worker rush5: the spring sandals, the Eid balloons, the shop's upgrade times, the pass line of the weekly board, the
    /// festive street's season and the voice lines' keys.
    public class PowersRushTests
    {
        const float T = EndlessDirector.Tick;

        static EndlessDirector Run(uint seed, double seconds, Bot bot = null)
        {
            var d = new EndlessDirector(seed);
            bot ??= new Bot();
            while (!d.Finished && d.Clock < seconds) { bot.Drive(d); d.Update(1f / 60f); d.Events.Clear(); }
            return d;
        }

        // ---------------------------------------------------------------- the spring sandals

        [Test] public void Sandal_Jump_Is_Higher_At_Every_Moment_And_Over_Before_The_Planner_Acts_Again()
        {
            Assert.IsTrue(SandalRules.Dominates(), "at every moment of a plain jump the sandal jump is at least as high");
            Assert.GreaterOrEqual(SandalRules.Height, RunRules.OverAll, "over everything in a lane");
            Assert.Greater(SandalRules.Height, Upper.BusTop, "over a bus roof from the road");
            Assert.LessOrEqual(SandalRules.AirTime, SandalRules.ActAgain - .05f + 1e-5f, "back down within the planner's act-again window");
            Assert.Greater(SandalRules.AirTime, RunRules.JumpTime, "and a little longer than a plain jump");

            // the planner's own window: a row that gap after a jump row is one it counts on reaching with a jump
            var row = new Row(); row.Lanes[0] = HazType.Wall; row.Lanes[1] = HazType.Box; row.Lanes[2] = HazType.Wall;
            Assert.IsTrue(FairGenerator.Survivors(new[] { false, true, false }, row, SandalRules.ActAgain)[1]);
            Assert.IsFalse(FairGenerator.Survivors(new[] { false, true, false }, row, SandalRules.ActAgain - .02f)[1], "the window is the planner's own");

            // the real runner: a plain jump and the sandal jump taken at the same moment
            var plain = new RunnerSim(); plain.Do(Act.Jump);
            var sandal = new RunnerSim(); sandal.Do(Act.Jump); sandal.Launch(SandalRules.Height, SandalRules.AirTime);
            float peak = 0, landedAt = -1;
            for (int i = 1; i <= 160; i++)
            {
                plain.Step(T); sandal.Step(T);
                float t = i * T;
                if (t <= RunRules.JumpTime) Assert.GreaterOrEqual(sandal.FeetY + 1e-3f, plain.FeetY, $"t {t:0.000}");
                peak = Math.Max(peak, sandal.FeetY);
                if (landedAt < 0 && !sandal.Airborne) landedAt = t;
            }
            Assert.Greater(peak, RunRules.OverAll);
            Assert.That(landedAt, Is.InRange(SandalRules.AirTime - 2 * T, SandalRules.AirTime + 2 * T));
            Assert.AreEqual(1, sandal.Jumps, "a sandal jump is still one jump");
        }

        [Test] public void Sandals_Make_Every_Jump_A_Sandal_Jump_And_Keep_The_Double_Jump()
        {
            var d = new EndlessDirector(5) { Invulnerable = true };
            for (int i = 0; i < 240; i++) d.Step();
            d.GivePower(PowerKind.Spring);
            Assert.AreEqual(PowerKind.Spring, d.Power);
            Assert.AreEqual(SandalRules.Seconds(0), d.PowerLeft, 1e-4);
            Assert.AreEqual(Powers.Duration(PowerKind.Spring), SandalRules.Seconds(0), 1e-4, "no upgrade: the sandals last as the shoes did");
            d.Input(Act.Jump);
            float peak = 0; int airBefore = d.Runner.AirJumpsDone; bool tried = false;
            for (int i = 0; i < 140; i++)
            {
                d.Step();
                peak = Math.Max(peak, d.Runner.FeetY);
                if (!tried && d.Runner.Airborne && d.Runner.JumpT > .2f) { tried = true; d.Input(Act.Jump); }   // the double jump, in the sandals
            }
            Assert.AreEqual(1, d.SandalJumps);
            Assert.Greater(peak, RunRules.OverAll, "way up");
            if (d.Runner.AirJumps > 0) Assert.AreEqual(airBefore + 1, d.Runner.AirJumpsDone, "the double jump still works in the sandals");
            for (int i = 0; i < 240 && d.Runner.InAir; i++) d.Step();
            Assert.GreaterOrEqual(d.SandalLandings, 1, "the landing the picture squashes on");

            // a bot run with the sandals on: jumps go high, and it does no worse than the same run with plain jumps
            int sandalJumps = 0;
            for (uint seed = 1; seed <= 10; seed++)
            {
                var a = new EndlessDirector(seed) { HitLossMul = .5f }; var bot = new Bot();
                while (!a.Finished && a.Clock < 40) { if (a.Ticks == 600) a.GivePower(PowerKind.Spring); bot.Drive(a); a.Update(1f / 60f); a.Events.Clear(); }
                sandalJumps += a.SandalJumps;
            }
            TestContext.WriteLine($"sandal jumps by the bot in 10 runs: {sandalJumps}");
            Assert.Greater(sandalJumps, 5);
        }

        // ---------------------------------------------------------------- the Eid balloons

        [Test] public void Eid_Balloons_Fly_Over_Everything_And_Land_Him_Safely()
        {
            int flights = 0, skyCoins = 0, held = 0; float gained = 0;
            for (uint seed = 1; seed <= 24; seed++)
            {
                var d = new EndlessDirector(seed) { HitLossMul = .5f }; var bot = new Bot();
                int hitsAtStart = -1, hitsAtSafe = -1; double landAt = -1; float maxDrop = 0, prevY = 0; int coins0 = 0, flights0 = -1;
                float topY = 0; bool given = false;
                while (!d.Finished && d.Clock < 40)
                {
                    if (!given && d.Ticks >= 900 && d.SkyPhase == 0 && d.Ride == RideKind.None)
                    {   // the balloons given now (a box the street dealt earlier may already have flown him once)
                        given = true; flights0 = d.EidFlights; d.GivePower(PowerKind.EidBalloon); coins0 = d.Coins;
                    }
                    bot.Drive(d); d.Step();
                    foreach (var e in d.Events)
                    {
                        if (!given) continue;
                        if (e == "sky_start" && hitsAtStart < 0) hitsAtStart = d.Hits;
                        if (e == "sky_down_held") held++;
                        if (e == "sky_land" && landAt < 0) landAt = d.Clock;
                    }
                    d.Events.Clear();
                    if (!given) continue;
                    if (d.SkyPhase == 1) topY = Math.Max(topY, d.Runner.FeetY);
                    if (d.SkyPhase == 2 && !d.Runner.Airborne) maxDrop = Math.Max(maxDrop, prevY - d.Runner.FeetY);
                    prevY = d.Runner.FeetY;
                    if (landAt > 0 && hitsAtSafe < 0 && d.Clock >= landAt + SkyRules.LandSafe * .9) hitsAtSafe = d.Hits;
                    if (hitsAtSafe >= 0) break;
                }
                if (d.Finished || !given) continue;
                Assert.GreaterOrEqual(d.EidFlights, flights0 + 1, $"seed {seed}: the flight");
                bool again = d.EidFlights > flights0 + 1;   // a box on the street under him can send him up again
                Assert.GreaterOrEqual(hitsAtStart, 0, $"seed {seed}: the flight started");
                Assert.AreEqual(0, d.SkyHits, $"seed {seed}: nothing in the sky hits him");
                Assert.AreEqual(hitsAtStart, hitsAtSafe, $"seed {seed}: nothing hits him from take-off to a moment after he lands");
                Assert.GreaterOrEqual(topY, RunRules.BalloonY - .01f, $"seed {seed}: over the rooftops");
                Assert.LessOrEqual(maxDrop / T, SkyRules.MaxDown + .1f, $"seed {seed}: he comes down gently ({maxDrop / T:0.0} m/s at most)");
                if (!again) { Assert.AreNotEqual(PowerKind.EidBalloon, d.Power, $"seed {seed}: the power ends with the landing"); Assert.AreEqual(0, d.SkyPhase); }
                Assert.IsTrue(d.SkyGapGained > 5f * (flights0 + 1) || d.Gap >= RunRules.MaxGap - 1f, $"seed {seed}: Mom fell behind below ({d.SkyGapGained:0.0})");
                flights++; skyCoins += d.Coins - coins0;
                gained += d.SkyGapGained;
            }
            TestContext.WriteLine($"flights {flights}/24, coins picked up after take-off {skyCoins}, held for a clear stretch {held}, gap won {gained:0}");
            Assert.GreaterOrEqual(flights, 16);
            Assert.Greater(skyCoins, flights * 4, "the sky lane's coins");
        }

        [Test] public void Sky_Rules_Hold_For_A_Clear_Stretch_And_Weave_The_Coins()
        {
            Assert.IsTrue(SkyRules.Commit(true, 0));
            Assert.IsFalse(SkyRules.Commit(false, 0), "a lane with something in it: the balloons wait");
            Assert.IsTrue(SkyRules.Commit(false, SkyRules.MaxHold), "but not for ever");
            foreach (int start in new[] { 0, 1, 2 })
            {
                var lanes = Enumerable.Range(0, 40).Select(k => SkyRules.CoinLane(start, k)).ToList();
                Assert.AreEqual(start, lanes[0]);
                Assert.IsTrue(lanes.All(l => l >= 0 && l <= 2));
                Assert.Greater(lanes.Distinct().Count(), 1, "the sky lane weaves");
            }
            Assert.AreEqual(3.4f, SkyRules.DownY(3.4f, 0, 0), 1e-4);
            Assert.AreEqual(0, SkyRules.DownY(3.4f, 0, 1), 1e-4);
            for (float k = .1f; k <= 1; k += .1f) Assert.Less(SkyRules.DownY(3.4f, 0, k), SkyRules.DownY(3.4f, 0, k - .1f) + 1e-5f);
            Assert.Greater(SkyRules.Seconds(5), SkyRules.Seconds(0));
            Assert.Greater(SkyRules.Seconds(0), SkyRules.Descent + .5f);
        }

        // ---------------------------------------------------------------- the shop's upgrade times

        [Test] public void Upgrade_Times_Rise_Each_Level_And_Are_The_Runs_Own_Numbers()
        {
            foreach (var id in UpgradeTimes.Timed)
            {
                Assert.Contains(id, Economy.Upgrades, id);
                for (int l = 0; l < Economy.UpgradeMax; l++) Assert.Greater(UpgradeTimes.Seconds(id, l + 1), UpgradeTimes.Seconds(id, l), id + " " + l);
                Assert.AreEqual("m_upt", UpgradeTimes.LineKey(id, 2, out var now, out var next));
                Assert.AreEqual(UpgradeTimes.Show(UpgradeTimes.Seconds(id, 2)), now); Assert.AreEqual(UpgradeTimes.Show(UpgradeTimes.Seconds(id, 3)), next);
                Assert.AreEqual("m_upt_max", UpgradeTimes.LineKey(id, Economy.UpgradeMax, out _, out var none)); Assert.IsNull(none);
            }
            Assert.IsNull(UpgradeTimes.LineKey("pillow", 1, out _, out _), "a count, not a time");
            Assert.AreEqual("6", UpgradeTimes.Show(6f)); Assert.AreEqual("6.9", UpgradeTimes.Show(6.9f));
            for (int l = 0; l <= Economy.UpgradeMax; l++)
            {
                Assert.AreEqual(EndlessDirector.PowerTime(PowerKind.Shawarma, l), UpgradeTimes.Seconds("magnet", l), 1e-4);
                Assert.AreEqual(EndlessDirector.PowerTime(PowerKind.Spring, new Upgrades { Spring = l }), UpgradeTimes.Seconds("spring", l), 1e-4);
                Assert.AreEqual(EndlessDirector.PowerTime(PowerKind.EidBalloon, new Upgrades { Balloon = l }), UpgradeTimes.Seconds("balloon", l), 1e-4);
                Assert.AreEqual(EndlessDirector.PowerTime(PowerKind.Phone, new Upgrades { Spring = l, Balloon = l }), Powers.Duration(PowerKind.Phone), 1e-4, "other powers keep their time");
                var d = new EndlessDirector(3); d.ApplyUpgrades(new Upgrades { Ride = l, Spring = l });
                d.StartRide(RideKind.Scooter);
                Assert.AreEqual(UpgradeTimes.Seconds("ride", l), d.RideTotal, 1e-4, "the scooter's ride");
                d.GivePower(PowerKind.Spring);
                Assert.AreEqual(UpgradeTimes.Seconds("spring", l), d.PowerLeft, 1e-4, "the sandals in a run");
                Assert.AreEqual(EndlessDirector.DadTime + new Upgrades { Dad = l }.DadSeconds, UpgradeTimes.Seconds("dad", l), 1e-4);
            }
            // the shop's two new rows: saved like the others, maxed by the super run, carried into the replay record
            var u = new Upgrades();
            for (int i = 0; i < Upgrades.Ids.Length; i++) u[i] = i % (Upgrades.Max + 1);
            for (int i = 0; i < Upgrades.Ids.Length; i++) Assert.AreEqual(i % (Upgrades.Max + 1), u[i], Upgrades.Ids[i]);
            CollectionAssert.AreEqual(Economy.Upgrades, Upgrades.Ids);
            u[6] = 9; Assert.AreEqual(Upgrades.Max, u.Spring, "levels are capped");
        }

        // ---------------------------------------------------------------- the pass line

        [Test] public void Pass_Line_Names_The_Next_One_Still_Ahead()
        {
            var rs = WeeklyLadder.For(50);
            Assert.AreEqual(0, PassLine.Next(rs, 0, 0));
            Assert.AreEqual(rs[0].Metres, PassLine.Left(rs, 0, 0));
            Assert.AreEqual(1, PassLine.Left(rs, 0, rs[0].Metres - 1));
            Assert.AreEqual(1, PassLine.Next(rs, 0, rs[0].Metres), "passed at his distance: the next one");
            Assert.AreEqual(3, PassLine.Next(rs, 3, 0), "already beaten this week: from the next one on");
            Assert.AreEqual(-1, PassLine.Next(rs, 0, rs[WeeklyLadder.Count - 1].Metres), "everyone passed");
            Assert.AreEqual(-1, PassLine.Next(rs, WeeklyLadder.Count, 0));
            Assert.AreEqual("باقيلك 120 م لتسبق تيتا", UiText.Format("pass_left", Lang.Ar, 120, UiText.Get("ladder_r1", Lang.Ar)));
            Assert.AreEqual("You passed Grandma!", UiText.Format("pass_done", Lang.En, UiText.Get("ladder_r1", Lang.En)));
        }

        // ---------------------------------------------------------------- the festive street

        [Test] public void Festive_Street_Comes_With_Ramadan_And_The_Eids()
        {
            Assert.IsTrue(Seasons.FestiveOn(new DateTime(2027, 2, 20)), "Ramadan");
            Assert.IsTrue(Seasons.FestiveOn(new DateTime(2027, 3, 11)), "the small Eid");
            Assert.IsTrue(Seasons.FestiveOn(new DateTime(2027, 5, 17)), "the big Eid");
            Assert.IsTrue(Seasons.FestiveOn(new DateTime(2028, 2, 1)));
            Assert.IsFalse(Seasons.FestiveOn(new DateTime(2026, 12, 19)), "Christmas is its own season");
            Assert.IsFalse(Seasons.FestiveOn(new DateTime(2027, 7, 1)));
            Assert.IsFalse(Seasons.FestiveOn(new DateTime(2027, 3, 14)), "the day after the Eid");
            Assert.IsTrue(Seasons.Festive(Season.Ramadan) && Seasons.Festive(Season.Eid));
            Assert.IsFalse(Seasons.Festive(Season.None) || Seasons.Festive(Season.Wedding));
        }

        // ---------------------------------------------------------------- strings and missions

        [Test] public void Rush5_Strings_Exist_In_All_Five_Languages()
        {
            var ph = new Regex(@"\{\d+\}");
            var rows = UiText.PowerRows.ToList();
            Assert.Greater(rows.Count, 15);
            foreach (var kv in rows)
            {
                Assert.AreEqual(5, kv.Value.Length, kv.Key);
                Assert.IsTrue(kv.Value[0].Any(ArabicText.IsRtl), "Arabic missing for " + kv.Key);
                var en = ph.Matches(kv.Value[1]).Cast<Match>().Select(m => m.Value).ToList();
                for (int l = 1; l < 5; l++)
                {
                    Assert.IsFalse(string.IsNullOrWhiteSpace(kv.Value[l]), kv.Key + " " + l);
                    Assert.IsFalse(kv.Value[l].Any(ArabicText.IsRtl), $"{kv.Key} {l}: Arabic letters");
                    CollectionAssert.AreEquivalent(en, ph.Matches(kv.Value[l]).Cast<Match>().Select(m => m.Value), $"{kv.Key} {l}: placeholders");
                    Assert.IsTrue(UiText.Has(kv.Key, (Lang)l), kv.Key);
                }
                Assert.AreEqual(kv.Value[0], UiText.Get(kv.Key, Lang.Ar));
            }
            foreach (var p in new[] { PowerKind.Spring, PowerKind.EidBalloon })
                foreach (var l in UiText.AllLangs) Assert.AreNotEqual("power_" + p, UiText.Get("power_" + p, l), p + " " + l);
            foreach (var id in new[] { "spring", "balloon" })
                foreach (var k in new[] { "m_up_" + id, "m_upd_" + id })
                    foreach (var l in UiText.AllLangs) Assert.AreNotEqual(k, UiText.Get(k, l), k + " " + l);
            StringAssert.Contains("صندل", UiText.Get("power_Spring", Lang.Ar));
            StringAssert.Contains("8", ArabicText.Display(UiText.Format("m_upt", Lang.Ar, "8", "10")));
        }

        [Test] public void Sandal_And_Balloon_Missions_Count_From_The_Run()
        {
            var d = new EndlessDirector(9) { Invulnerable = true };
            for (int i = 0; i < 240; i++) d.Step();
            d.GivePower(PowerKind.Spring); d.Input(Act.Jump);
            for (int i = 0; i < 200; i++) d.Step();
            d.GivePower(PowerKind.EidBalloon);
            for (int i = 0; i < 1200 && d.SkyLandings == 0; i++) d.Step();
            var r = RunStats.From(d);
            Assert.AreEqual(1, r.SandalJumps); Assert.AreEqual(1, r.EidFlights);
            Assert.AreEqual(1, MissionBook.Value(MissionKind.SandalJumps, r)); Assert.AreEqual(1, MissionBook.Value(MissionKind.EidFlights, r));
            foreach (var k in new[] { MissionKind.SandalJumps, MissionKind.EidFlights })
                foreach (var l in UiText.AllLangs) Assert.AreNotEqual("mission_" + k, UiText.Get("mission_" + k, l));
            bool dad = false, sister = false;
            for (int n = 0; n < 40; n++) { dad |= MissionBook.At(FamilyMember.Dad, n).Kind == MissionKind.SandalJumps; sister |= MissionBook.At(FamilyMember.Sister, n).Kind == MissionKind.EidFlights; }
            Assert.IsTrue(dad && sister, "Dad asks for sandal jumps, the sister for a balloon flight");
        }

        // ---------------------------------------------------------------- voice lines

        [Test] public void Voice_Lines_Have_A_Key_Each_And_Are_Found_From_Their_Words()
        {
            var all = VoiceCatalog.All;
            Assert.Greater(all.Count, 60);
            Assert.AreEqual(all.Count, all.Select(l => l.Key).Distinct().Count(), "one key per line");
            foreach (var line in all)
            {
                Assert.IsTrue(Regex.IsMatch(line.Key, "^[a-z0-9_]+$"), line.Key + ": a file name");
                Assert.IsTrue(line.Ar.Any(ArabicText.IsRtl), line.Key);
                Assert.IsFalse(string.IsNullOrEmpty(line.Speaker), line.Key);
                foreach (var l in UiText.AllLangs)
                {
                    var t = VoiceCatalog.Text(line, l);
                    var k = VoiceCatalog.KeyFor(t, l);
                    Assert.IsNotNull(k, line.Key + " " + l);
                    Assert.AreEqual(t, VoiceCatalog.Text(all.First(x => x.Key == k), l), "the key found reads the same");
                }
            }
            Assert.AreEqual("countdown", VoiceCatalog.KeyFor(UiText.Get("countdown", Lang.Ar), Lang.Ar));
            Assert.AreEqual("v_sorry", VoiceCatalog.KeyFor(EndingText.Get("v_sorry", Lang.Ar), Lang.Ar));
            Assert.IsNotNull(VoiceCatalog.KeyFor(EndingText.Get("v_gotcha", Lang.En), Lang.En), "two lines with the same words: the first one's key");
            Assert.IsNull(VoiceCatalog.KeyFor("not a line", Lang.Ar));
            // the list for momnext/VOICE-LINES.md
            foreach (var line in all) TestContext.WriteLine($"VOICE|{line.Key}|{line.Speaker}|{line.Ar}");
        }
    }
}
