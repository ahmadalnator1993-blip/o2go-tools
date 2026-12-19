using System.Linq;
using System.Text.RegularExpressions;
using MomNext.Core;
using NUnit.Framework;

namespace MomNext.Tests
{
    /// «شقف الحبقة» (Shards.cs, EndlessDirector.Shards.cs), «أرضيات الشارع» (StreetFloors.cs) and the text of «تيتا بتنقذك!».
    public class ShardsTests
    {
        // ---------- the spacing ----------
        [Test] public void Shard_Gaps_Follow_The_Seed_And_Stay_Between_350_And_500_Metres()
        {
            for (uint seed = 1; seed <= 200; seed++)
                for (int i = 0; i < 12; i++)
                {
                    double g = ShardRules.Gap(seed, i);
                    Assert.GreaterOrEqual(g, ShardRules.MinGap); Assert.LessOrEqual(g, ShardRules.MaxGap);
                    Assert.AreEqual(g, ShardRules.Gap(seed, i), "the same seed gives the same gap");
                }
            var firsts = Enumerable.Range(1, 50).Select(s => (int)ShardRules.Gap((uint)s, 0)).Distinct().Count();
            Assert.Greater(firsts, 20, "different seeds put the first shard in different places");
        }

        static EndlessDirector Long(uint seed, double metres, bool on = true, bool chase = false)
        {
            var d = new EndlessDirector(seed) { Invulnerable = true, ShardsOn = on };
            var bot = new Bot();
            while (d.Distance < metres && d.Clock < 600 && !d.Finished)
            {
                foreach (var h in d.Hazards)   // drift toward the next shard, the way a player would
                    if (!h.Resolved && h.Tag == EndlessDirector.ShardTag && h.Dist < 70) { bot.WantLane = h.Lane; break; }
                bot.Drive(d); d.Step(); d.Events.Clear();
            }
            return d;
        }

        [Test] public void A_Long_Run_Lays_A_Rare_Shard_Every_350_To_About_500_Metres_On_A_Planned_Street_Coin()
        {
            int laid = 0, taken = 0, gaps = 0; double sum = 0;
            foreach (uint seed in new uint[] { 3, 17, 2026 })
            {
                var d = Long(seed, 2600);
                Assert.GreaterOrEqual(d.Distance, 2000, "the run got far enough to judge");
                var m = d.ShardMetres;
                Assert.GreaterOrEqual(m.Count, 3, "seed " + seed + ": a shard every few hundred metres");
                for (int i = 0; i < m.Count; i++)
                {
                    // its place comes from the seed; the shard is the first fair coin the plan has from there on, so it only
                    // waits longer where the street has no coin for it (where the fairness rules keep pickups out)
                    double place = i == 0 ? ShardRules.Gap(seed, 0) : m[i - 1] + ShardRules.Gap(seed, i);
                    Assert.GreaterOrEqual(m[i], place - 1e-6, $"seed {seed}: shard {i} not before its place");
                    Assert.IsFalse(d.Plan.Pickups.Any(p => p.M >= place - 1e-9 && p.M < m[i] - 1e-9 && p.Special == null && p.Food == null && ShardRules.Spot(p.Y)),
                        $"seed {seed}: shard {i} took the first fair coin after its place");
                    if (i == 0) continue;
                    double gap = m[i] - m[i - 1];
                    Assert.GreaterOrEqual(gap, ShardRules.MinGap - 1e-6, $"seed {seed}: never two close together");
                    sum += gap; gaps++;
                }
                Assert.LessOrEqual(m.Count, (int)(d.Distance / ShardRules.MinGap) + 1, "rare: at most one per 350 m");
                // each one took the place of a coin the plan put on the street itself
                foreach (var at in m)
                    Assert.IsTrue(d.Plan.Pickups.Any(p => System.Math.Abs(p.M - at) < 1e-6 && p.Special == null && p.Food == null && ShardRules.Spot(p.Y)),
                        $"seed {seed}: shard at {at:0.0} m sits on a planned coin");
                Assert.AreEqual(d.ShardsLaid, m.Count);
                Assert.LessOrEqual(d.ShardsTaken + d.ShardsMissed, d.ShardsLaid);
                laid += d.ShardsLaid; taken += d.ShardsTaken;
            }
            TestContext.WriteLine($"shards laid {laid}, taken {taken}, mean gap {sum / System.Math.Max(1, gaps):0} m");
            Assert.Less(sum / System.Math.Max(1, gaps), ShardRules.MaxGap + 120, "about one every 350 to 500 m on average");
            Assert.Greater(taken, 0, "a player who goes for them picks some up");
        }

        [Test] public void The_Same_Seed_Lays_The_Shards_In_The_Same_Places()
        {
            var a = Long(41, 1400); var b = Long(41, 1400);
            CollectionAssert.AreEqual(a.ShardMetres, b.ShardMetres);
            Assert.AreEqual(a.ShardsTaken, b.ShardsTaken);
        }

        [Test] public void Shards_Stay_Off_Unless_Turned_On_So_Other_Runs_Are_Unchanged()
        {
            var off = Long(9, 1300, false);
            Assert.AreEqual(0, off.ShardsLaid);
            Assert.IsFalse(off.Hazards.Any(h => h.Tag == EndlessDirector.ShardTag));
            var on = Long(9, 1300, true);
            Assert.Greater(on.ShardsLaid, 0);
            Assert.IsTrue(on.Hazards.All(h => h.Tag != EndlessDirector.ShardTag || h.Type == HazType.Pickup), "only coins become shards");
        }

        [Test] public void A_Shard_In_The_Kids_Lane_Is_Taken_And_Still_Counts_As_A_Coin()
        {
            var d = new EndlessDirector(77) { Invulnerable = true, PowersOn = false, ShardsOn = true };
            for (int i = 0; i < 240; i++) d.Step();
            int coins = d.Coins;
            var h = d.LayShardNow(1.0);
            bool fired = false;
            for (int i = 0; i < 400 && !h.Resolved; i++) { d.Step(); if (d.Events.Contains("shard")) fired = true; d.Events.Clear(); }
            Assert.IsTrue(h.Resolved);
            Assert.AreEqual(1, d.ShardsTaken, "running straight through it picks it up");
            Assert.IsTrue(fired, "the runtime hears it");
            Assert.GreaterOrEqual(d.Coins, coins + 1);
        }

        [Test] public void Stages_Never_Lay_Shards()
        {
            var level = CampaignBook.Get(1);
            Assert.IsNotNull(level);
            var d = new EndlessDirector(new StagePlan(level, false)) { Invulnerable = true, ShardsOn = true };
            var bot = new Bot();
            while (!d.Finished && d.Clock < 200) { bot.Drive(d); d.Step(); d.Events.Clear(); }
            Assert.AreEqual(0, d.ShardsLaid);
        }

        [Test] public void Shown_Count_Runs_One_To_Ten()
        {
            Assert.AreEqual(0, ShardRules.Shown(0));
            Assert.AreEqual(3, ShardRules.Shown(3));
            Assert.AreEqual(10, ShardRules.Shown(10), "right as the pot is full it shows 10/10");
            Assert.AreEqual(1, ShardRules.Shown(11));
            Assert.AreEqual(10, ShardRules.Shown(20));
            Assert.IsTrue(ShardRules.Spot(0)); Assert.IsTrue(ShardRules.Spot(Upper.CarTop), "up on a car roof too, where the coins are"); Assert.IsFalse(ShardRules.Spot(RunRules.BalloonY), "never in the balloons' sky");
            Assert.IsFalse(ShardRules.Spot(EndlessPlanner.UnderY), "not in the coins under a rug");
        }

        // ---------- the jar ----------
        [Test] public void The_Jar_Saves_And_Reads_Back_And_Never_Invents_Shards()
        {
            var j = new ShardJar();
            Assert.AreEqual(0, j.Add(4));
            Assert.AreEqual(4, j.Pieces);
            var k = ShardJar.Parse(j.Serialize());
            Assert.AreEqual(4, k.Total); Assert.AreEqual(0, k.Pots);
            Assert.AreEqual("v1;n=4;pots=0", j.Serialize());
            Assert.AreEqual(0, ShardJar.Parse(null).Total);
            Assert.AreEqual(0, ShardJar.Parse("garbage;n=-3;pots=x").Total, "a bad save never invents shards");
            Assert.AreEqual(0, ShardJar.Parse("v1;n=7;pots=5").Pots, "never more glued pots than its shards make");
            Assert.AreEqual(12, ShardJar.Parse("v2;n=12;future=9").Total, "a newer save keeps what it shares");
            j.Add(-5); Assert.AreEqual(4, j.Total, "nothing is ever taken away");
        }

        [Test] public void Every_Ten_Shards_Teta_Glues_One_Pot_Once()
        {
            var j = new ShardJar();
            Assert.AreEqual(0, j.Add(9)); Assert.IsFalse(j.ClaimPot());
            Assert.AreEqual(1, j.Add(1), "the tenth shard makes a pot");
            Assert.AreEqual(0, j.Pieces);
            Assert.IsTrue(j.ClaimPot()); Assert.IsFalse(j.ClaimPot(), "paid once");
            Assert.AreEqual(1, j.Pots);
            Assert.AreEqual(1, j.Add(17), "27 shards make two pots, one glued already");
            Assert.AreEqual(7, j.Pieces);
            Assert.AreEqual(3, j.Add(13), "40 shards: four pots, one glued, three waiting");
            var saved = ShardJar.Parse(j.Serialize());
            Assert.AreEqual(3, saved.Pending, "pots not glued yet are still waiting after a restart");
            Assert.IsTrue(saved.ClaimPot()); Assert.IsTrue(saved.ClaimPot()); Assert.IsTrue(saved.ClaimPot()); Assert.IsFalse(saved.ClaimPot());
            Assert.AreEqual(4, saved.Pots);
            Assert.AreEqual(0, saved.Pieces);
        }

        // ---------- the floors ----------
        [Test] public void Six_Floors_The_Old_Stone_Free_And_Owned()
        {
            Assert.AreEqual(6, StreetFloors.All.Length);
            Assert.AreEqual(StreetFloors.All.Length, StreetFloors.All.Select(f => f.Id).Distinct().Count());
            Assert.AreEqual(0, StreetFloors.Find(StreetFloors.Free).Price);
            foreach (var f in StreetFloors.All.Skip(1)) Assert.Greater(f.Price, 0, f.Id);
            var c = new FloorCloset();
            Assert.IsTrue(c.Owns("stone")); Assert.AreEqual("stone", c.Equipped.Id);
            Assert.IsNull(StreetFloors.Find("nope")); Assert.IsNull(StreetFloors.Find(null));
            Assert.AreEqual(0xFFFFFFu, StreetFloors.Default.Road, "the free stone keeps the street's own look");
            Assert.AreEqual(1, StreetFloors.All.Count(f => f.Price == 0), "only one is free");
        }

        [Test] public void Floors_Are_Bought_With_Coins_And_Only_Owned_Ones_Are_Laid()
        {
            var c = new FloorCloset();
            int coins = 800;
            Assert.IsFalse(c.Equip("tiles"), "not owned");
            Assert.IsFalse(c.CanBuy("tiles", coins)); Assert.IsFalse(c.Buy("tiles", ref coins)); Assert.AreEqual(800, coins, "nothing is taken when short");
            coins = 1000;
            Assert.IsTrue(c.Buy("tiles", ref coins)); Assert.AreEqual(100, coins);
            Assert.AreEqual("tiles", c.On, "a bought floor is laid at once");
            Assert.IsFalse(c.Buy("tiles", ref coins), "never bought twice"); Assert.AreEqual(-1, c.PriceOf("tiles"));
            Assert.IsTrue(c.Equip("stone")); Assert.AreEqual("stone", c.Equipped.Id);
            Assert.IsFalse(c.Buy("ghost", ref coins)); Assert.AreEqual(-1, c.PriceOf("ghost"));
        }

        [Test] public void A_Glued_Pot_Unlocks_The_Next_Floor_In_Order_Then_Pays_Coins()
        {
            var c = new FloorCloset(); int coins = 5000;
            c.Buy("brick", ref coins);
            Assert.AreEqual("tiles", c.UnlockNext(), "the first one not owned");
            Assert.AreEqual("tiles", c.On, "and laid on the street");
            Assert.AreEqual("lanes", c.UnlockNext(), "brick is owned already, so the next is the painted lanes");
            Assert.AreEqual("carpet", c.UnlockNext());
            Assert.AreEqual("lights", c.UnlockNext());
            Assert.IsNull(c.UnlockNext(), "all owned: the pot pays ShardRules.PotCoins instead");
            Assert.IsNull(c.NextLocked());
            Assert.Greater(ShardRules.PotCoins, 0);
        }

        [Test] public void The_Floors_Save_And_Read_Back_And_A_Bad_Save_Keeps_The_Stone()
        {
            var c = new FloorCloset(); int coins = 9999;
            c.Buy("carpet", ref coins); c.Grant("tiles");
            var s = c.Serialize();
            Assert.AreEqual("v1;own=stone,tiles,carpet;on=carpet", s);
            var r = FloorCloset.Parse(s);
            Assert.IsTrue(r.Owns("carpet") && r.Owns("tiles") && r.Owns("stone")); Assert.AreEqual("carpet", r.On);
            var bad = FloorCloset.Parse("v1;own=ghost,lights;on=brick");
            Assert.IsTrue(bad.Owns("lights")); Assert.IsFalse(bad.Owns("ghost"));
            Assert.AreEqual("stone", bad.On, "a floor not owned is never laid");
            Assert.AreEqual("stone", FloorCloset.Parse(null).On);
            Assert.AreEqual("stone", FloorCloset.Parse("junk").Equipped.Id);
        }

        // ---------- the text ----------
        [Test] public void Teta_Shard_And_Floor_Text_Exists_In_All_Five_Languages_With_The_Same_Placeholders()
        {
            var ph = new Regex(@"\{\d+\}");
            var keys = UiText.TetaTextKeys.ToList();
            Assert.Greater(keys.Count, 30);
            foreach (var f in StreetFloors.All) { Assert.Contains(f.NameKey, keys); Assert.Contains(f.DescKey, keys); }
            foreach (var k in keys)
            {
                var en = UiText.Get(k, Lang.En);
                var enPh = ph.Matches(en).Cast<Match>().Select(m => m.Value).OrderBy(x => x).ToList();
                Assert.IsTrue(UiText.Get(k, Lang.Ar).Any(ArabicText.IsRtl), "Arabic missing for " + k);
                foreach (var l in UiText.AllLangs)
                {
                    var t = UiText.Get(k, l);
                    Assert.IsTrue(UiText.Has(k, l), $"{l} {k}");
                    Assert.IsFalse(string.IsNullOrWhiteSpace(t), $"{l} empty {k}");
                    CollectionAssert.AreEqual(enPh, ph.Matches(t).Cast<Match>().Select(m => m.Value).OrderBy(x => x).ToList(), $"{l} placeholders differ in {k}");
                    if (l != Lang.Ar) Assert.IsFalse(t.Any(ArabicText.IsRtl), $"{l} has Arabic letters in {k}");
                }
            }
            Assert.AreEqual("تيتا بتنقذك!", UiText.Get("teta_title", Lang.Ar));
            Assert.AreEqual("شقفة 3/10", UiText.Format("sh_pick", Lang.Ar, 3, ShardRules.PerPot));
        }
    }
}
