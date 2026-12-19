// Round v4 heroes (HeroKit.cs, EndlessDirector.Heroes.cs): the plain starter, three bars that really change the run, a button
// power once per run, levels 1 to 10 paid with cards, the ghost key with the level, the looks and the pet that warns.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using MomNext.Core;
using NUnit.Framework;

namespace MomNext.Tests
{
    public class HeroesV4Tests
    {
        [TearDown] public void Reset() => HeroCatalog.ResetToBuiltin();

        static EndlessDirector With(string hero, int level = 1, uint seed = 3)
        {
            var d = new EndlessDirector(seed);
            d.ApplyHero(HeroCatalog.Find(hero), level);
            return d;
        }

        // ---------- every hero is clearly different ----------
        [Test] public void Every_Hero_Has_A_Profile_A_Power_And_A_Line_And_No_Two_Are_Alike()
        {
            var seen = new HashSet<string>();
            foreach (var h in HeroCatalog.All)
            {
                var p = HeroKit.Profile(h.Id);
                Assert.AreEqual(h.Id, p.Id, h.Id + " has its own row");
                Assert.AreNotEqual(HeroPower.None, p.Power, h.Id);
                foreach (var b in new[] { p.Speed, p.Jump, p.Strength }) Assert.That(b, Is.InRange(1, HeroKit.MaxPips), h.Id);
                Assert.IsTrue(seen.Add($"{h.Girl}{p.Speed}{p.Jump}{p.Strength}{p.Power}{h.Stat}"), h.Id + " is not a copy of another hero");
                Assert.IsTrue(UiText.Has("hr_line_" + h.Id, Lang.Ar) && UiText.Has("hr_line_" + h.Id, Lang.Tr), h.Id + " personality line");
            }
            foreach (bool girl in new[] { false, true })
            {
                var powers = HeroCatalog.Of(girl).Select(h => HeroKit.Profile(h.Id).Power).ToList();
                Assert.AreEqual(powers.Count, powers.Distinct().Count(), (girl ? "girls" : "boys") + ": each has a different button power");
            }
        }

        [Test] public void The_Classic_Kids_Are_The_Plain_Starters()
        {
            foreach (var id in new[] { HeroCatalog.ClassicBoy, HeroCatalog.ClassicGirl })
            {
                var c = HeroKit.Profile(id);
                foreach (var h in HeroCatalog.All.Where(x => !x.Free)) Assert.Less(c.Total, HeroKit.Profile(h.Id).Total, h.Id + " is stronger than the starter");
                var m = HeroMods.For(HeroCatalog.Find(id), 1);
                Assert.Less(m.RegainMul, 1f, "the starter wins ground back a little slower than the old classic kid");
                Assert.Greater(m.KnockMul, 1f, "and a knock costs him a little more");
                Assert.AreEqual(1f, m.JumpHeightMul, 1e-5, "but he jumps the same: every bus and line stays in reach");
                var top = HeroMods.For(HeroCatalog.Find(id), 10);
                Assert.Greater(top.RegainMul, 1f, "at level 10 he beats the old classic kid");
                Assert.Less(top.KnockMul, 1f);
            }
            var n = HeroMods.Neutral;
            Assert.AreEqual(1f, n.RegainMul); Assert.AreEqual(1f, n.KnockMul); Assert.AreEqual(HeroPower.None, n.Button);
            var plain = new EndlessDirector(4); Assert.AreEqual(HeroPower.None, plain.HeroPowerKind, "equal-rules runs have no button power");
            Assert.AreEqual(1f, plain.HitLossMul);
        }

        [Test] public void Speed_Wins_Ground_Back_Faster()
        {
            float After(string id, int level)
            {
                var d = With(id, level, 11); d.Invulnerable = true; d.PowersOn = false; d.RidesOn = false; d.PuddlesOn = false; d.MischiefOn = false;
                d.Gap = 30;
                for (int i = 0; i < 120 * 4; i++) d.Step();
                return d.Gap;
            }
            float classic = After(HeroCatalog.ClassicBoy, 1), zaid = After("zaid", 1), classic10 = After(HeroCatalog.ClassicBoy, 10);
            TestContext.WriteLine($"gap after 4 s from 30: classic {classic:0.00}, Zack {zaid:0.00}, classic level 10 {classic10:0.00}");
            Assert.Greater(zaid, classic + .5f, "Zack (5 speed) pulls away clearly faster than the starter");
            Assert.Greater(classic10, classic + .3f, "levels make the starter faster too");
        }

        [Test] public void Strength_Makes_A_Knock_Cost_Less()
        {
            float Loss(string hero)
            {
                for (uint seed = 1; seed < 60; seed++)
                {
                    var d = With(hero, 1, seed); d.RidesOn = false; d.PuddlesOn = false; d.PowersOn = false;
                    if (hero == "omar") d.Shields = 0;   // look at the knock itself, not his first-hit block
                    float before = d.Gap;
                    while (d.Hits == 0 && d.Clock < 120) { before = d.Gap; d.Step(); }
                    if (d.Hits == 1 && !d.Caught) return before - d.Gap;
                }
                Assert.Fail("no seed with a hit"); return 0;
            }
            float classic = Loss(HeroCatalog.ClassicBoy), omar = Loss("omar");
            TestContext.WriteLine($"gap lost at the knock: starter {classic:0.0}, Oliver {omar:0.0}");
            Assert.Greater(classic, omar + 5f, "Oliver (5 strength) loses clearly less at a knock than the starter");
        }

        [Test] public void Jump_Bar_Goes_Higher_And_Never_Below_The_Old_Jump()
        {
            float Peak(string id, int level)
            {
                var r = new RunnerSim(); HeroMods.For(HeroCatalog.Find(id), level).ApplyTo(r);
                r.Do(Act.Jump); float peak = 0; for (int i = 0; i < 160; i++) { r.Step(1 / 120f); peak = Math.Max(peak, r.Y); }
                return peak;
            }
            Assert.AreEqual(RunRules.JumpHeight, Peak(HeroCatalog.ClassicBoy, 1), .01f);
            Assert.Greater(Peak("lulu", 1), RunRules.JumpHeight + .05f);
            Assert.Greater(Peak("laith", 1), Peak("lulu", 1), "Leo (18% + 5 jump) goes highest");
            Assert.Greater(Peak(HeroCatalog.ClassicBoy, 10), Peak(HeroCatalog.ClassicBoy, 1));
            foreach (var h in HeroCatalog.All) Assert.LessOrEqual(HeroMods.For(h, 10).JumpHeightMul, 1.4f + 1e-5, h.Id);
        }

        [Test] public void Levels_Lift_Every_Bar_And_Every_Power()
        {
            foreach (var h in HeroCatalog.All)
            {
                var a = HeroMods.Bars(h, 1); var b = HeroMods.Bars(h, 10);
                for (int i = 0; i < 3; i++) { Assert.Greater(b[i], a[i], h.Id); Assert.That(b[i], Is.InRange(0f, 1f)); }
                var p = HeroKit.Profile(h.Id).Power;
                if (HeroKit.PowerSeconds(p, 1) > 0 && p != HeroPower.Backpack && p != HeroPower.Cat) Assert.Greater(HeroKit.PowerSeconds(p, 10), HeroKit.PowerSeconds(p, 1), h.Id);
            }
            Assert.Greater(HeroKit.DashMetres(10), HeroKit.DashMetres(1));
            for (int l = 1; l < HeroKit.MaxLevel; l++) { Assert.Greater(HeroKit.CardsToNext(l), 0); Assert.Greater(HeroKit.CoinsToNext(l), 0); }
            Assert.AreEqual(0, HeroKit.CardsToNext(HeroKit.MaxLevel));
        }

        [Test] public void The_Starter_Still_Wins_The_First_Stages()
        {
            var lost = new List<string>();
            foreach (bool girl in new[] { false, true })
                for (int id = 1; id <= 3; id++)
                {
                    var d = new EndlessDirector(new StagePlan(CampaignBook.Get(id), false)) { PowersOn = false, RidesOn = false, MischiefOn = false };
                    d.ApplyHero(HeroCatalog.Find(girl ? HeroCatalog.ClassicGirl : HeroCatalog.ClassicBoy), 1);
                    new Bot().PlayEndless(d, 400);
                    TestContext.WriteLine($"stage {id} {(girl ? "girl" : "boy")}: won {d.Won}, hits {d.Hits}, gap at the end {d.Gap:0}");
                    if (!d.Won) lost.Add(id + (girl ? "g" : "b") + " at " + d.DistanceMetres + " m");
                }
            Assert.IsEmpty(lost, "the plain starter at level 1 still wins the first stages: " + string.Join(", ", lost));
        }

        [Test] public void Every_Starter_Endless_Run_Stays_Fair_For_The_Bot()
        {
            int classic = 0, neutral = 0;
            for (uint seed = 1; seed <= 12; seed++)
            {
                var c = With(HeroCatalog.ClassicBoy, 1, seed); new Bot().PlayEndless(c, 120); if (c.Caught) classic++;
                var n = new EndlessDirector(seed); new Bot().PlayEndless(n, 120); if (n.Caught) neutral++;
            }
            TestContext.WriteLine($"caught in 120 s, 12 seeds: starter {classic}, old classic {neutral}");
            Assert.LessOrEqual(classic, neutral + 4, "a little harder, never unfair");
        }

        // ---------- the button power ----------
        [Test] public void The_Button_Power_Works_Once_Per_Run_And_Does_What_It_Says()
        {
            var d = With(HeroCatalog.ClassicBoy, 3); d.Invulnerable = true;
            for (int i = 0; i < 240; i++) d.Step();
            Assert.AreEqual(HeroPower.Dash, d.HeroPowerKind); Assert.IsTrue(d.CanHeroPower);
            d.Gap = 40; d.Input(Act.Hero); d.Step();
            Assert.Greater(d.Gap, 40 + HeroKit.DashMetres(3) - .2f, "the dash wins its metres at once");
            Assert.IsTrue(d.HeroPowerUsed); Assert.IsFalse(d.CanHeroPower);
            float g = d.Gap; d.Input(Act.Hero); d.Step(); Assert.Less(d.Gap, g + 1f, "only once per run");
            Assert.AreEqual(1, d.HeroPowersUsed);

            var y = With("yazan", 1); for (int i = 0; i < 240; i++) y.Step();
            y.Input(Act.Hero); y.Step();
            Assert.Greater(y.MomStop, HeroKit.ChatterTime - .05f, "Jason's chatter stops Mom");
            Assert.Contains("hero_power:Chatter", y.Events);

            var l = With("laith", 5); for (int i = 0; i < 240; i++) l.Step();
            l.Input(Act.Hero); l.Step();
            Assert.AreEqual(PowerKind.Spring, l.Power);
            Assert.AreEqual(HeroKit.PowerSeconds(HeroPower.Spring, 5), l.PowerLeft + EndlessDirector.Tick, .02f, "the level's longer spring");
            Assert.Greater(l.HeroPowerFraction, .9f);

            var plain = new EndlessDirector(3); for (int i = 0; i < 240; i++) plain.Step();
            plain.Input(Act.Hero); plain.Step(); Assert.AreEqual(0, plain.HeroPowersUsed, "no hero, no button");
        }

        [Test] public void A_Leveled_Hero_Run_With_Its_Power_Replays_From_Its_Ghost()
        {
            var d = With("tala", 4, 9); d.Recording = new GhostRecord { Seed = 9, Hero = HeroKit.Key("tala", 4) };
            int pressed = 0;
            while (!d.Finished && d.Clock < 70)
            {
                if (pressed == 0 && d.Ticks >= 120 * 20) { d.Input(Act.Hero); pressed++; }
                new Bot().PlayEndless(d, d.Clock + .25);
            }
            Assert.AreEqual(1, pressed); Assert.AreEqual(1, d.HeroPowersUsed);
            d.Recording.Distance = d.DistanceMetres; d.Recording.Ticks = d.Ticks;
            var s = d.Recording.Serialize();
            StringAssert.Contains("tala@4", s);
            var g = GhostRecord.Parse(s);
            Assert.AreEqual("tala@4", g.Hero);
            Assert.IsTrue(g.Verify(), "the ghost replays with the same hero, level and button press");
            var r = new GhostRunner(g); r.StepTo(d.Ticks);
            Assert.AreEqual(4, r.Director.HeroLevel); Assert.AreEqual(1, r.Director.HeroPowersUsed);
            Assert.AreEqual("tala", HeroKit.IdOf("tala@4")); Assert.AreEqual(4, HeroKit.LevelOf("tala@4")); Assert.AreEqual(1, HeroKit.LevelOf("tala"));
            Assert.AreEqual("tala", HeroKit.Key("tala", 1)); Assert.AreEqual("", HeroKit.Key("", 5));
            Assert.AreSame(HeroCatalog.Find("tala"), HeroCatalog.Find("tala@4"));
        }

        // ---------- levels and cards ----------
        [Test] public void Cards_And_Coins_Level_A_Hero_Up_Confirmed_And_All_Or_Nothing()
        {
            var b = new HeroBook(); var w = new EndlessProgress { BankedCoins = 5000 };
            string c = HeroCatalog.ClassicBoy;
            Assert.AreEqual(1, b.Level(c)); Assert.AreEqual(0, b.Cards(c));
            Assert.AreEqual(BuyResult.NotEnough, b.LevelUp(c, w, true), "no cards yet");
            Assert.AreEqual(5000, w.BankedCoins);
            Assert.IsTrue(b.AddCards(c, HeroKit.CardsToNext(1)));
            Assert.IsFalse(b.AddCards("nobody", 3)); Assert.IsFalse(b.AddCards(c, 0));
            Assert.AreEqual(BuyResult.NotConfirmed, b.LevelUp(c, w, false));
            Assert.IsTrue(b.CanLevelUp(c, w));
            Assert.AreEqual(BuyResult.Ok, b.LevelUp(c, w, true));
            Assert.AreEqual(2, b.Level(c)); Assert.AreEqual(0, b.Cards(c)); Assert.AreEqual(5000 - HeroKit.CoinsToNext(1), w.BankedCoins);
            Assert.AreEqual(BuyResult.NotForSale, b.LevelUp("zaid", w, true), "only heroes he owns");
            b.AddCards("zaid", 50); Assert.AreEqual(50, b.Cards("zaid"), "cards for a locked hero wait for him");
            var poor = new EndlessProgress { BankedCoins = 10 }; b.AddCards(c, 100);
            Assert.AreEqual(BuyResult.NotEnough, b.LevelUp(c, poor, true)); Assert.AreEqual(100, b.Cards(c), "nothing is taken when the coins are short");
            var rich = new EndlessProgress { BankedCoins = 1000000 }; b.AddCards(c, 1000);
            while (b.LevelUp(c, rich, true) == BuyResult.Ok) { }
            Assert.AreEqual(HeroKit.MaxLevel, b.Level(c)); Assert.AreEqual(BuyResult.AlreadyOwned, b.LevelUp(c, rich, true));
            Assert.AreEqual("classic_b@10", b.KeyOf(c));
            Assert.AreEqual(3, HeroKit.CardsBetween(100, 790)); Assert.AreEqual(0, HeroKit.CardsBetween(450, 420));

            var s = b.Serialize(); var back = HeroBook.Parse(s);
            Assert.IsNotNull(back); Assert.AreEqual(s, back.Serialize());
            Assert.AreEqual(10, back.Level(c)); Assert.AreEqual(50, back.Cards("zaid"));
            Assert.IsNull(HeroBook.Parse(s.Replace("\"zaid\":50", "\"zaid\":99")), "edited cards fail the checksum");
        }

        [Test] public void An_Older_Save_Without_Levels_Still_Reads()
        {
            var b = new HeroBook(); b.CreditRun("r", 1200, true);
            var s = b.Serialize();
            int at = s.IndexOf(",\"lv\":", StringComparison.Ordinal), end = s.IndexOf(",\"runs\":", StringComparison.Ordinal);
            string body = s.Substring(0, at) + s.Substring(end, s.LastIndexOf(",\"sum\":", StringComparison.Ordinal) - end);
            uint h = 2166136261u; foreach (char ch in body) { h ^= ch; h *= 16777619u; }
            var old = HeroBook.Parse(body + ",\"sum\":" + h + "}");
            Assert.IsNotNull(old, "a v1 save from before levels");
            Assert.AreEqual(1200, old.LifetimeMetres); Assert.AreEqual(1, old.Level("zaid")); Assert.IsTrue(old.Owns("zaid"));
        }

        // ---------- looks ----------
        [Test] public void Slipper_Skins_And_Trails_Are_Bought_Confirmed_And_Saved()
        {
            var l = new HeroLooks(); var w = new EndlessProgress { BankedCoins = 500 };
            Assert.AreEqual("classic", l.Current(LookKind.Slipper).Id); Assert.AreEqual("none", l.Current(LookKind.Trail).Id);
            Assert.AreEqual(BuyResult.NotConfirmed, l.Buy(LookKind.Slipper, "rose", w, false)); Assert.AreEqual(500, w.BankedCoins);
            Assert.AreEqual(BuyResult.NotEnough, l.Buy(LookKind.Slipper, "gold", w, true)); Assert.AreEqual(500, w.BankedCoins);
            Assert.AreEqual(BuyResult.Ok, l.Buy(LookKind.Slipper, "rose", w, true)); Assert.AreEqual(250, w.BankedCoins);
            Assert.AreEqual(BuyResult.AlreadyOwned, l.Buy(LookKind.Slipper, "rose", w, true));
            Assert.AreEqual(BuyResult.Unknown, l.Buy(LookKind.Trail, "lava", w, true));
            Assert.IsFalse(l.Wear(LookKind.Trail, "fire"), "not owned");
            Assert.AreEqual(BuyResult.Ok, l.Buy(LookKind.Trail, "dust", w, true));
            Assert.IsTrue(l.Wear(LookKind.Slipper, "rose")); Assert.IsTrue(l.Wear(LookKind.Trail, "dust"));
            var back = HeroLooks.Parse(l.Serialize());
            Assert.AreEqual("rose", back.Slipper); Assert.AreEqual("dust", back.Trail); Assert.IsTrue(back.Owns(LookKind.Slipper, "rose"));
            Assert.AreEqual("classic", HeroLooks.Parse("garbage;;").Slipper);
            Assert.AreEqual("classic", HeroLooks.Parse("l1;gold;none;s:classic,t:none").Slipper, "worn only if owned");
            foreach (LookKind k in Enum.GetValues(typeof(LookKind)))
                foreach (var it in HeroLooks.Of(k)) Assert.IsTrue(UiText.Has((k == LookKind.Slipper ? "hr_slipper_" : "hr_trail_") + it.Id, Lang.Fr), it.Id);
        }

        // ---------- the pet warns ----------
        [Test] public void The_Cat_Warns_Of_Slippers_And_The_Dog_Of_Things_Ahead()
        {
            int Warns(PetKind p, string what)
            {
                int n = 0;
                for (uint seed = 1; seed <= 4; seed++)
                {
                    var d = new EndlessDirector(seed); d.SetPet(p); d.Invulnerable = true;
                    while (!d.Finished && d.Clock < 90)
                    {
                        new Bot().PlayEndless(d, d.Clock + .5);
                        n += d.Log.Count(x => x.Contains("pet_warn:" + what));
                        d.Log.Clear();
                    }
                }
                return n;
            }
            int cat = Warns(PetKind.Cat, "cat:Throw"), dog = Warns(PetKind.Dog, "dog:");
            TestContext.WriteLine($"warnings in 4 x 90 s: cat {cat}, dog {dog}");
            Assert.Greater(cat, 0, "the cat miaows before a slipper"); Assert.Greater(dog, 0, "the dog barks before an obstacle");
            var none = new EndlessDirector(1); new Bot().PlayEndless(none, 60); Assert.AreEqual(0, none.PetWarnings, "no pet, no warning");
        }

        // ---------- text ----------
        [Test] public void Every_Hero_Text_Has_Five_Languages_And_The_Same_Placeholders()
        {
            var ph = new Regex(@"\{\d\}");
            foreach (var k in UiText.HeroKeys)
            {
                string ar = UiText.Get(k, Lang.Ar);
                Assert.IsTrue(ar.Any(ArabicText.IsRtl), "Arabic for " + k);
                var want = ph.Matches(UiText.Get(k, Lang.En)).Cast<Match>().Select(m => m.Value).OrderBy(x => x).ToList();
                foreach (var l in UiText.AllLangs)
                {
                    var t = UiText.Get(k, l);
                    Assert.IsFalse(string.IsNullOrWhiteSpace(t), k + " " + l);
                    CollectionAssert.AreEqual(want, ph.Matches(t).Cast<Match>().Select(m => m.Value).OrderBy(x => x).ToList(), k + " " + l);
                }
            }
            foreach (HeroPower p in Enum.GetValues(typeof(HeroPower)))
            {
                if (p == HeroPower.None) continue;
                Assert.IsTrue(UiText.Has("hr_power_" + p, Lang.Es) && UiText.Has("hr_power_desc_" + p, Lang.Es), p.ToString());
            }
        }
    }
}
