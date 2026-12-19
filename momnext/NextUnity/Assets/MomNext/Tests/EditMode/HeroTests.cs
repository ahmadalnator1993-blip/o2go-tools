// V3 heroes: catalog, unlock routes, save and migration, and each ability doing exactly what its card says.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MomNext.Core;
using NUnit.Framework;

namespace MomNext.Tests
{
    sealed class MemStore : IKeyStore
    {
        public readonly Dictionary<string, string> D = new Dictionary<string, string>();
        public string Get(string k) => D.TryGetValue(k, out var v) ? v : null;
        public void Set(string k, string v) => D[k] = v;
    }

    public class HeroTests
    {
        [TearDown] public void Reset() => HeroCatalog.ResetToBuiltin();

        static string HeroesJsonPath()
        {
            var dir = new DirectoryInfo(Environment.CurrentDirectory);
            for (int i = 0; i < 8 && dir != null; i++, dir = dir.Parent)
                foreach (var rel in new[] { "Assets/MomNext/Resources/", "momnext/NextUnity/Assets/MomNext/Resources/", "NextUnity/Assets/MomNext/Resources/" })
                {
                    var p = Path.Combine(dir.FullName, rel + "Heroes.json");
                    if (File.Exists(p)) return p;
                }
            throw new FileNotFoundException("Heroes.json not found from " + Environment.CurrentDirectory);
        }

        [Test] public void Catalog_Has_Nine_Boys_And_Eight_Girls_And_Matches_The_Json()
        {
            Assert.AreEqual(9, HeroCatalog.Of(false).Count); Assert.AreEqual(8, HeroCatalog.Of(true).Count);
            var before = HeroCatalog.All.Select(h => $"{h.Id}|{h.Girl}|{h.Stat}|{h.Value:0.###}|{h.LifetimeMetres}|{h.CoinCost}|{h.Rewarded}|{h.ProductId}").ToList();
            HeroCatalog.Load(File.ReadAllText(HeroesJsonPath()));
            var after = HeroCatalog.All.Select(h => $"{h.Id}|{h.Girl}|{h.Stat}|{h.Value:0.###}|{h.LifetimeMetres}|{h.CoinCost}|{h.Rewarded}|{h.ProductId}").ToList();
            CollectionAssert.AreEqual(before, after, "Resources/Heroes.json and the built-in table agree");
            foreach (var h in HeroCatalog.All)
            {
                if (h.Girl) Assert.IsFalse(h.HasPurchase, h.Id + ": the new girls have no real-money route");
                Assert.IsTrue(h.Free || h.HasMetres || h.HasGems, h.Id + ": every hero can be earned without money");
                Assert.IsFalse(string.IsNullOrEmpty(h.NameAr) || string.IsNullOrEmpty(h.DescEn), h.Id);
            }
            Assert.AreEqual("mom.hero.zaid", HeroCatalog.Find("zaid").ProductId);
        }

        [Test] public void Metres_Unlock_At_The_Exact_Threshold_And_Count_Each_Segment_Once()
        {
            var b = new HeroBook();
            Assert.IsEmpty(b.CreditRun("r1", 999, true));
            Assert.IsFalse(b.Owns("zaid"), "999 m is one short");
            Assert.IsEmpty(b.CreditRun("r1", 999, true), "the same result again adds nothing");
            Assert.AreEqual(999, b.LifetimeMetres);
            CollectionAssert.AreEqual(new[] { "zaid", "noor" }, b.CreditRun("r1", 1000, true), "after a revive only the new metre counts");
            Assert.AreEqual(1000, b.LifetimeMetres);
            Assert.IsEmpty(b.CreditRun("train", 5000, false), "training, previews and replays are not eligible");
            Assert.AreEqual(1000, b.LifetimeMetres);
            var next = b.NextByMetres(out var left);
            Assert.AreEqual(2500, next.LifetimeMetres); Assert.AreEqual(1500, left);
            StringAssert.Contains("1500", b.NextUnlockLine(Lang.Ar));
        }

        [Test] public void Coins_Need_Confirmation_Enough_Coins_And_Never_Charge_Twice()
        {
            var b = new HeroBook(); var w = new EndlessProgress { BankedCoins = 1000 };
            Assert.AreEqual(BuyResult.NotConfirmed, b.BuyWithCoins("zaid", w, false)); Assert.AreEqual(1000, w.BankedCoins);
            Assert.AreEqual(BuyResult.NotEnough, b.BuyWithCoins("laith", w, true)); Assert.AreEqual(1000, w.BankedCoins);
            Assert.AreEqual(BuyResult.Ok, b.BuyWithCoins("zaid", w, true)); Assert.AreEqual(200, w.BankedCoins);
            Assert.AreEqual(BuyResult.AlreadyOwned, b.BuyWithCoins("zaid", w, true)); Assert.AreEqual(200, w.BankedCoins);
            Assert.AreEqual(BuyResult.NotForSale, b.BuyWithCoins("sami", w, true), "Sami stays a gem unlock");
            b.Gems = 29; Assert.AreEqual(BuyResult.NotEnough, b.BuyWithGems("sami", true));
            b.Gems = 30; Assert.AreEqual(BuyResult.Ok, b.BuyWithGems("sami", true)); Assert.AreEqual(0, b.Gems);
        }

        [Test] public void Ads_Count_Only_Completed_Unique_Rewards()
        {
            var b = new HeroBook(); var got = new List<string>();
            Assert.AreEqual(BuyResult.NotVerified, b.CreditReward("zaid", "a", false));
            Assert.AreEqual(BuyResult.Ok, b.CreditReward("zaid", "a", true));
            Assert.AreEqual(BuyResult.Duplicate, b.CreditReward("zaid", "a", true));
            Assert.AreEqual(BuyResult.Ok, b.CreditReward("zaid", "b", true, got));
            Assert.AreEqual(2, b.Ads("zaid")); Assert.IsFalse(b.Owns("zaid"));
            Assert.AreEqual(BuyResult.Ok, b.CreditReward("zaid", "c", true, got));
            Assert.IsTrue(b.Owns("zaid")); CollectionAssert.AreEqual(new[] { "zaid" }, got);
            Assert.AreEqual(BuyResult.Ok, b.CreditReward("noor", "n1", true)); Assert.AreEqual(1, b.Ads("noor"), "girls have ads too");
        }

        [Test] public void Purchases_Must_Be_Verified_Unique_And_Only_For_The_New_Boys()
        {
            var b = new HeroBook();
            Assert.AreEqual(BuyResult.NotForSale, b.GrantPurchase("noor", "mom.hero.noor", "t0", true));
            Assert.AreEqual(BuyResult.NotForSale, b.GrantPurchase("zaid", "mom.hero.laith", "t0", true));
            Assert.AreEqual(BuyResult.NotVerified, b.GrantPurchase("zaid", "mom.hero.zaid", "t1", false));
            Assert.IsFalse(b.Owns("zaid"), "an unverified purchase never unlocks");
            Assert.AreEqual(BuyResult.Ok, b.GrantPurchase("zaid", "mom.hero.zaid", "t1", true));
            Assert.AreEqual(BuyResult.Duplicate, b.GrantPurchase("zaid", "mom.hero.zaid", "t1", true));
            CollectionAssert.AreEqual(new[] { "rami" }, b.Restore(new[] { "mom.hero.zaid", "mom.hero.rami", "mom.hero.noor" }));
        }

        [Test] public void Save_Round_Trips_Rejects_Tampering_And_Falls_Back_To_The_Backup()
        {
            var b = new HeroBook(); b.CreditRun("x", 2600, true); b.Equip("laith"); b.Equip("noor"); b.Gems = 7;
            b.CreditReward("karam", "k1", true); b.GrantPurchase("omar", "mom.hero.omar", "tx9", true);
            var s = b.Serialize();
            var c = HeroBook.Parse(s);
            Assert.IsNotNull(c);
            Assert.AreEqual(s, c.Serialize());
            Assert.AreEqual("laith", c.EquippedBoy); Assert.AreEqual("noor", c.EquippedGirl);
            Assert.AreEqual(2600, c.LifetimeMetres); Assert.AreEqual(2600, c.RunCredited("x"));
            Assert.IsNull(HeroBook.Parse(s.Replace("\"m\":2600", "\"m\":99999")), "an edited save fails its checksum");
            Assert.IsNull(HeroBook.Parse(s.Substring(0, s.Length / 2)), "a half-written save is rejected");

            var kv = new MemStore();
            Assert.IsTrue(HeroSave.Save(kv, b));
            b.Gems = 8; Assert.IsTrue(HeroSave.Save(kv, b));
            Assert.AreEqual(7, HeroBook.Parse(kv.Get(HeroSave.Backup)).Gems, "the previous good save is kept");
            kv.Set(HeroSave.Main, "{\"v\":1,broken");
            var loaded = HeroSave.Load(kv, out var src);
            Assert.AreEqual("backup", src); Assert.AreEqual(7, loaded.Gems);
            var fresh = HeroSave.Load(new MemStore(), out var src2);
            Assert.AreEqual("new", src2); Assert.IsTrue(fresh.Owns(HeroCatalog.ClassicBoy) && fresh.Owns(HeroCatalog.ClassicGirl));
        }

        [Test] public void Legacy_Save_Migrates_Once_Even_When_Run_Twice()
        {
            var kv = new MemStore();
            kv.Set(HeroSave.Legacy, "{\"b\":\"sami\",\"g\":\"\",\"own\":[\"sami\"]}");
            var a = HeroSave.Load(kv, out var s1);
            Assert.AreEqual("new+legacy", s1);
            Assert.IsTrue(a.Owns("sami")); Assert.AreEqual("sami", a.EquippedBoy); Assert.AreEqual(HeroCatalog.ClassicGirl, a.EquippedGirl);
            a.CreditRun("r", 300, true); HeroSave.Save(kv, a);
            var b = HeroSave.Load(kv, out var s2);
            Assert.AreEqual("main", s2, "the second load does not migrate again");
            Assert.AreEqual(300, b.LifetimeMetres);
            Assert.IsFalse(b.MigrateLegacy(kv.Get(HeroSave.Legacy)));
            var bad = new HeroBook(); Assert.IsFalse(bad.MigrateLegacy("{not json"));
        }

        // ---------- abilities ----------
        static EndlessDirector With(string hero, uint seed = 3)
        {
            var d = new EndlessDirector(seed);
            d.ApplyHero(HeroCatalog.Find(hero));
            return d;
        }

        [Test] public void Yazan_Earns_115_Coins_For_100_With_The_Fraction_Carried()
        {
            var d = With("yazan");
            for (int i = 0; i < 100; i++) d.GainCoins(1);
            Assert.AreEqual(115, d.Coins);
            var c = With(HeroCatalog.ClassicBoy);
            for (int i = 0; i < 100; i++) c.GainCoins(1);
            Assert.AreEqual(100, c.Coins);
        }

        [Test] public void Rami_Rides_A_Bike_For_Ten_Seconds_Instead_Of_Eight()
        {
            var c = With(HeroCatalog.ClassicBoy); c.StartRide(RideKind.Bike); Assert.AreEqual(8f, c.RideLeft, 1e-4);
            var r = With("rami"); r.Invulnerable = true; r.StartRide(RideKind.Bike); Assert.AreEqual(10f, r.RideLeft, 1e-4);
            while (r.Ride != RideKind.None && r.Clock < 20) r.Step();
            Assert.AreEqual(10.0, r.Clock, 0.02, "the ride ends on time");
        }

        [Test] public void Omar_Blocks_Only_The_First_Hit()
        {
            var d = With("omar"); d.RidesOn = false; d.PuddlesOn = false; d.PowersOn = false;
            int hitsSeen = 0, blocks = 0, stumbles = 0;
            while (!d.Finished && d.Clock < 300 && hitsSeen < 2)
            {
                d.Step();
                foreach (var e in d.Events)
                {
                    if (e.StartsWith("hit:", StringComparison.Ordinal)) hitsSeen++;
                    if (e == "hero_shield") blocks++;
                    if (e == "stumble") stumbles++;
                }
                d.Events.Clear();
            }
            Assert.AreEqual(2, hitsSeen);
            Assert.AreEqual(1, blocks, "the first hit is blocked");
            Assert.AreEqual(1, stumbles, "the second hit lands");
            Assert.AreEqual(1, d.Hits); Assert.AreEqual(0, d.Shields);
        }

        [Test] public void Laith_Jumps_Higher_And_Karam_Switches_Faster()
        {
            var l = new RunnerSim(); HeroMods.For(HeroCatalog.Find("laith")).ApplyTo(l);
            l.Do(Act.Jump); float peak = 0; for (int i = 0; i < 120; i++) { l.Step(1 / 120f); peak = Math.Max(peak, l.Y); }
            Assert.AreEqual(RunRules.JumpHeight * 1.18f, peak, .01f);
            var k = new RunnerSim(); var c = new RunnerSim(); HeroMods.For(HeroCatalog.Find("karam")).ApplyTo(k);
            k.Do(Act.Right); c.Do(Act.Right);
            int tk = 0, tc = 0;
            while (k.X != RunRules.LaneX(2) && tk < 600) { k.Step(1 / 120f); tk++; }
            while (c.X != RunRules.LaneX(2) && tc < 600) { c.Step(1 / 120f); tc++; }
            Assert.Less(tk, tc); Assert.AreEqual(0.8, tk / (double)tc, 0.06);
        }

        [Test] public void Lulu_Stays_In_The_Air_Longer()
        {
            var r = new RunnerSim(); HeroMods.For(HeroCatalog.Find("lulu")).ApplyTo(r);
            r.Do(Act.Jump); int t = 0; while (r.Airborne && t < 1000) { r.Step(1 / 120f); t++; }
            Assert.AreEqual(RunRules.JumpTime * 1.2, t / 120.0, 0.02);
        }

        [Test] public void Tala_Double_Jumps_Once_Then_Needs_A_Landing_And_Fifteen_Seconds()
        {
            var r = new RunnerSim(); HeroMods.For(HeroCatalog.Find("tala")).ApplyTo(r);
            Assert.IsTrue(r.DoubleJumpReady, "starts ready");
            r.Do(Act.Jump);
            for (int i = 0; i < 30; i++) r.Step(1 / 120f);
            Assert.IsTrue(r.CanDo(Act.Jump), "a fresh up-swipe in the air");
            r.Do(Act.Jump); Assert.AreEqual(1, r.DoubleJumps);
            float peak = 0; while (r.Airborne) { r.Step(1 / 120f); peak = Math.Max(peak, r.Y); }
            Assert.LessOrEqual(peak, RunRules.JumpHeight * RunnerSim.DoubleJumpPeakCap + 1e-3);
            Assert.Greater(peak, RunRules.JumpHeight, "higher than one jump");
            float since = 0; const float dt = 1 / 120f;
            void Tick(float s) { r.Step(s); since += s; }
            // the peak loop above already ran the double jump's flight; count it from here on, conservatively
            Tick(.1f); r.Do(Act.Jump); Tick(.05f);
            Assert.IsFalse(r.CanDo(Act.Jump), "cooling down");
            while (r.Airborne) Tick(dt);
            while (since < 13.5f) Tick(dt);
            r.Do(Act.Jump); Tick(.05f); Assert.IsFalse(r.CanDo(Act.Jump), "still under fifteen seconds");
            while (r.Airborne) Tick(dt);
            while (since < 15.1f) Tick(dt);
            r.Do(Act.Jump); Tick(.05f); Assert.IsTrue(r.CanDo(Act.Jump), "ready again after landing and fifteen seconds");
            var plain = new RunnerSim(); plain.Do(Act.Jump); plain.Step(.1f); Assert.IsFalse(plain.CanDo(Act.Jump), "others never double jump");
        }

        [Test] public void Excuses_Buy_Time_And_Mira_Has_One_More()
        {
            var d = With(HeroCatalog.ClassicBoy); var m = With("mira");
            Assert.AreEqual(1, d.Excuses); Assert.AreEqual(2, m.Excuses);
            for (int i = 0; i < 240; i++) m.Step();
            m.Gap = 40; m.Input(Act.Excuse); m.Step();
            Assert.AreEqual(1, m.Excuses); Assert.Greater(m.Gap, 54.9f);
            m.Input(Act.Excuse); m.Step(); Assert.AreEqual(1, m.Excuses, "not while one is running");
            for (int i = 0; i < 400; i++) m.Step();
            m.Input(Act.Excuse); m.Step(); Assert.AreEqual(0, m.Excuses);
            m.Input(Act.Excuse); m.Step(); Assert.AreEqual(2, m.ExcusesUsed);
        }

        [Test] public void Classic_Hit_Still_Costs_The_Full_Gap_And_Salma_Less()
        {
            // gap lost from the tick before the first hit to the end of the stumble (half a second, plus the normal regain)
            float Loss(string hero)
            {
                for (uint seed = 1; seed < 60; seed++)
                {
                    var d = With(hero, seed); d.RidesOn = false; d.PuddlesOn = false; d.PowersOn = false;
                    float before = d.Gap;
                    while (d.Hits == 0 && d.Clock < 120) { before = d.Gap; d.Step(); }
                    for (int i = 0; i < 60; i++) d.Step();
                    if (d.Hits == 1 && !d.Caught) return before - d.Gap;
                }
                Assert.Fail("no seed with a lone hit"); return 0;
            }
            float classic = Loss(HeroCatalog.ClassicBoy), salma = Loss("salma");
            // round v4: the strength bar scales the knock and the speed bar the regain (the starter's knock costs a little more)
            var cm = With(HeroCatalog.ClassicBoy).Mods; var sm = With("salma").Mods;
            Assert.Greater(cm.KnockMul, 1f);
            Assert.AreEqual(RunRules.HitGapLoss * cm.KnockMul - EndlessDirector.BaseRegain * cm.RegainMul * 0.5f, classic, 0.15f, "most at once and 5 while stumbling");
            Assert.AreEqual(RunRules.HitGapLoss * sm.KnockMul - EndlessDirector.StunDrain * EndlessDirector.StunBase * 0.3f - EndlessDirector.BaseRegain * sm.RegainMul * 0.5f, salma, 0.15f);
        }

        [Test] public void Rain_Brings_Puddles_That_Dana_Never_Slips_On()
        {
            int puddles = 0, slips = 0, dry = 0;
            for (uint seed = 1; seed <= 40; seed++)
                foreach (var hero in new[] { HeroCatalog.ClassicGirl, "dana" })
                {
                    var d = With(hero, seed);
                    d.Invulnerable = true;   // an idle runner is caught before the first rain now that the relatives join first
                    while (!d.Finished && d.Clock < 240)
                    {
                        d.Step();
                        foreach (var h in d.Hazards) if (h.Type == HazType.Puddle && h.Dist > 94 && hero == "dana") puddles++;
                        d.Events.Clear();
                    }
                    if (hero == "dana") { Assert.AreEqual(0, d.Slips, "Dana never slips"); dry += d.DrySteps; } else slips += d.Slips;
                }
            TestContext.WriteLine($"puddles seen {puddles}, classic slips {slips}, Dana dry steps {dry}");
            Assert.Greater(puddles, 0, "rain puts puddles on the street");
        }

        [Test] public void Near_Miss_Pays_And_Jana_Pays_Double()
        {
            int Near(string hero)
            {
                int total = 0;
                for (uint seed = 1; seed <= 6; seed++) { var d = With(hero, seed); new Bot { DodgeAt = 0.22f }.PlayEndless(d, 120); total += d.NearMisses; }
                return total;
            }
            int n = Near(HeroCatalog.ClassicGirl), j = Near("jana");
            TestContext.WriteLine($"near misses: classic {n}, Jana {j}");
            Assert.Greater(n, 0, "late dodges count as near misses");
            Assert.AreEqual(25 * 1f, EndlessDirector.NearMissBase * With(HeroCatalog.ClassicGirl).Mods.NearMissMul, 1e-4);
            Assert.AreEqual(50 * 1f, EndlessDirector.NearMissBase * With("jana").Mods.NearMissMul, 1e-4, "Jana's near miss pays 50");
        }

        [Test] public void Fahd_Starts_15_Percent_Faster_For_Eight_Seconds_Only()
        {
            var m = HeroMods.For(HeroCatalog.Find("fahd"));
            Assert.AreEqual(1.15f, m.SpeedAt(0), 1e-4);
            Assert.AreEqual(1.15f, m.SpeedAt(7.99), 1e-4);
            Assert.AreEqual(1f, m.SpeedAt(8), 1e-4, "the launch ends after 8 seconds");
            Assert.AreEqual(1f, HeroMods.Neutral.SpeedAt(0), 1e-4, "the classic kid starts at the normal pace");
            Assert.AreEqual("Felix", HeroCatalog.Find("fahd").Name(Lang.Es));
            Assert.AreEqual("فهد", HeroCatalog.Find("fahd").Name(Lang.Ar));
            var f = With("fahd", 3); var c = With(HeroCatalog.ClassicBoy, 3);
            for (int i = 0; i < 2 * 60; i++) { f.Update(1 / 60f); c.Update(1 / 60f); }
            Assert.Greater(f.Ticks, c.Ticks, "after 2 real seconds Fahd has lived more of the street");
        }

        [Test] public void Every_Hero_Keeps_The_Street_Fair()
        {
            // the same bot with every hero, same seeds: no hero makes the bot fail far more often than the classic kid
            var caught = new Dictionary<string, int>();
            foreach (var h in HeroCatalog.All)
            {
                int c = 0;
                for (uint seed = 1; seed <= 12; seed++)
                {
                    var d = With(h.Id, seed);
                    new Bot().PlayEndless(d, 120);
                    if (d.Caught) c++;
                }
                caught[h.Id] = c;
            }
            TestContext.WriteLine(string.Join(", ", caught.Select(kv => kv.Key + " " + kv.Value)));
            foreach (var kv in caught) Assert.LessOrEqual(kv.Value, caught[HeroCatalog.ClassicBoy] + 3, kv.Key);
        }

        [Test] public void A_Hero_Run_Replays_Exactly_From_Its_Ghost()
        {
            var d = With("tala", 9); d.Recording = new GhostRecord { Seed = 9, Hero = "tala" };
            new Bot().PlayEndless(d, 60);
            d.Recording.Distance = d.DistanceMetres; d.Recording.Ticks = d.Ticks;
            var g = GhostRecord.Parse(d.Recording.Serialize());
            Assert.AreEqual("tala", g.Hero);
            Assert.IsTrue(g.Verify(), "the ghost replays with the same hero and reaches the same metre");
            var old = GhostRecord.Parse("g1;9;1;0;0;");
            Assert.IsNotNull(old); Assert.AreEqual("", old.Hero, "old ghosts still read, as the classic kid");
        }

        [Test] public void Equal_Rules_Are_Neutral_And_Stats_Are_Honest()
        {
            var n = HeroMods.Neutral.Stats();
            CollectionAssert.AreEqual(new[] { 1f, 1f, 1f, 1f }, n);
            Assert.AreEqual(1.07f, HeroMods.For(HeroCatalog.Find("zaid")).Stats()[0], 1e-5);
            Assert.AreEqual(1.18f, HeroMods.For(HeroCatalog.Find("laith")).Stats()[1], 1e-5);
            Assert.AreEqual(1.25f, HeroMods.For(HeroCatalog.Find("karam")).Stats()[2], 1e-5);
            Assert.Greater(HeroMods.For(HeroCatalog.Find("omar")).Stats()[3], 1f);
        }
    }
}
