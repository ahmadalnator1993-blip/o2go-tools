using System;
using System.Collections.Generic;
using System.Linq;
using MomNext.Core;
using NUnit.Framework;

namespace MomNext.Tests
{
    /// Round v4, the reasons to come back (Core/Meta.cs, MetaDaily.cs, MetaSeason.cs): the run's loot, the box and the big
    /// chest, run gems, stats and the record line, the daily shop, the big challenge, the streak and its restore, Mom's
    /// fridge, the story's steps, the Hara pass, the weekly event and its street hook, the league, friend codes and the
    /// friends board, and every word in five languages.
    public class MetaTests
    {
        static RunSummary Run(int metres, int coins = 0, int jumps = 0, int dodges = 0, bool stage = false, bool won = false)
            => new RunSummary { Metres = metres, Coins = coins, Jumps = jumps, Dodges = dodges, Stage = stage, Won = won, Score = metres * 3 };

        // ---------- loot, box, chest ----------

        [Test]
        public void Loot_Plan_Is_Seeded_With_Boxes_And_A_Key_In_About_A_Quarter_Of_Runs()
        {
            var a = RunLoot.Plan(1234, false); var b = RunLoot.Plan(1234, false);
            Assert.AreEqual(a.Items.Count, b.Items.Count);
            for (int i = 0; i < a.Items.Count; i++) { Assert.AreEqual(a.Items[i].Metre, b.Items[i].Metre); Assert.AreEqual(a.Items[i].Lane, b.Items[i].Lane); }
            Assert.AreEqual(RunLoot.MaxBoxes, a.Items.Count(i => i.Kind == LootKind.Box));
            int keys = 0;
            for (uint s = 1; s <= 400; s++)
            {
                var l = RunLoot.Plan(s * 2654435761u, false);
                foreach (var it in l.Items)
                {
                    Assert.That(it.Lane, Is.InRange(0, 2));
                    if (it.Kind == LootKind.Box) Assert.That(it.Metre, Is.GreaterThanOrEqualTo(RunLoot.BoxFirst));
                }
                Assert.That(l.Items.First(i => i.Kind == LootKind.Box).Metre, Is.LessThanOrEqualTo(RunLoot.BoxFirst + RunLoot.BoxSpan + 60));
                if (l.HasKey) keys++;
            }
            Assert.That(keys, Is.InRange(60, 150), "a key in about one run in four");
        }

        [Test]
        public void Loot_Is_Taken_In_Its_Lane_Or_With_The_Pull_And_Missed_Otherwise()
        {
            var l = RunLoot.Plan(99, true);
            Assert.AreEqual(RunLoot.Tokens, l.Items.Count(i => i.Kind == LootKind.Token));
            foreach (var t in l.Items.Where(i => i.Kind == LootKind.Token))
                foreach (var o in l.Items.Where(i => i.Kind != LootKind.Token)) Assert.That(Math.Abs(t.Metre - o.Metre), Is.GreaterThanOrEqualTo(4), "a token never sits on a box");
            var box = l.Items.First(i => i.Kind == LootKind.Box);
            int wrong = (box.Lane + 1) % 3;
            Assert.AreEqual(0, l.Step(box.Metre - 5, box.Lane, false).Count, "not reached yet");
            Assert.AreEqual(0, l.Step(box.Metre, wrong, false).Count(i => i == box), "another lane does not take it");
            Assert.IsTrue(l.Step(box.Metre + .2, box.Lane, false).Contains(box));
            Assert.AreEqual(1, l.BoxesTaken);
            Assert.AreEqual(0, l.Step(box.Metre + .3, box.Lane, false).Count(i => i == box), "taken once");
            var second = l.Items.Where(i => i.Kind == LootKind.Box).Skip(1).First();
            l.Step(second.Metre + 5, (second.Lane + 1) % 3, false);
            Assert.IsTrue(second.Missed);
            var third = l.Items.Where(i => i.Kind == LootKind.Box).Last();
            Assert.IsTrue(l.Step(third.Metre, (third.Lane + 2) % 3, true).Contains(third), "the shawarma pull takes it from any lane");
        }

        [Test]
        public void Box_Prizes_Cover_Coins_Gems_Items_And_A_Rare_Key()
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < 1000; i++)
            {
                var p = SurpriseBox.Open(i / 1000.0, 600);
                Assert.IsFalse(p.Empty);
                Assert.IsTrue(MetaItems.Valid(p.Item));
                seen.Add(p.HasItem ? p.Item : p.Gems > 0 ? "gems" : "coins");
            }
            CollectionAssert.IsSubsetOf(new[] { "coins", "gems", Stash.Magnet, Stash.Shield, Stash.RideTrial, MetaItems.Key }, seen.ToList());
            Assert.That(SurpriseBox.BaseCoins(3000), Is.LessThan(SurpriseBox.BaseCoins(100) * 7));
            Assert.That(SurpriseBox.BaseCoins(2000), Is.GreaterThan(SurpriseBox.BaseCoins(100)));
            Assert.That(SurpriseBox.BaseCoins(100000), Is.EqualTo(400));
        }

        [Test]
        public void Three_Keys_Open_The_Big_Chest_Once()
        {
            var b = new MetaBag();
            Assert.IsFalse(b.OpenChest(.5, out _));
            b.AddKeys(2); Assert.IsFalse(b.CanOpenChest);
            b.AddKeys(1); Assert.IsTrue(b.CanOpenChest);
            Assert.IsTrue(b.OpenChest(.9, out var p));
            Assert.That(p.Coins, Is.GreaterThanOrEqualTo(1000)); Assert.That(p.Gems, Is.GreaterThanOrEqualTo(10)); Assert.AreEqual(Stash.PremiumChest, p.Item);
            Assert.AreEqual(0, b.Keys); Assert.AreEqual(1, b.ChestsOpened); Assert.AreEqual(3, b.KeysFound);
            Assert.IsFalse(b.OpenChest(.9, out _));
            var back = MetaBag.Parse(b.Serialize());
            Assert.AreEqual(b.Serialize(), back.Serialize());
            Assert.AreEqual(0, MetaBag.Parse("junk").Keys);
            b.AddKeys(500); Assert.AreEqual(MetaBag.MaxKeys, b.Keys);
        }

        [Test]
        public void Prizes_Add_Up_And_Read_In_Every_Language()
        {
            var p = new Prize(300, 2).Plus(Prize.Of(Stash.Magnet, 2)).Plus(Prize.Of(Stash.Magnet));
            Assert.AreEqual(300, p.Coins); Assert.AreEqual(2, p.Gems); Assert.AreEqual(3, p.Count);
            foreach (var l in UiText.AllLangs)
            {
                var s = MetaText.Prize(p, l);
                StringAssert.Contains("300", s); StringAssert.Contains("3", s);
                Assert.IsFalse(s.Contains("me_") || s.Contains("item_"), s);
                Assert.IsFalse(MetaText.Prize(Prize.Of(MetaItems.Key), l).Contains("me_item_key"));
            }
            Assert.IsTrue(new Prize(0, 0).Empty); Assert.IsFalse(new Prize(0, 0, null).HasItem);
        }

        [Test]
        public void Runs_Earn_Gems_By_Distance_Up_To_Four()
        {
            Assert.AreEqual(0, RunGems.For(700)); Assert.AreEqual(1, RunGems.For(750)); Assert.AreEqual(2, RunGems.For(1600));
            Assert.AreEqual(RunGems.Max, RunGems.For(100000)); Assert.AreEqual(0, RunGems.For(-5));
        }

        // ---------- stats and the record line ----------

        [Test]
        public void Stats_Add_Runs_Keep_Bests_Count_Days_And_Round_Trip()
        {
            var s = new MetaStats();
            s.Add(new RunSummary { Metres = 500, Coins = 40, Jumps = 20, Dodges = 7, Hits = 2, Score = 1500, BestCombo = 9 }, 10);
            s.Add(new RunSummary { Metres = 300, Coins = 10, Jumps = 5, Dodges = 12, Hits = 3, Score = 800, Stage = true, Won = true }, 10);
            s.Add(Run(100), 12);
            Assert.AreEqual(3, s.Runs); Assert.AreEqual(900, s.Metres); Assert.AreEqual(500, s.BestMetres); Assert.AreEqual(12, s.BestDodges);
            Assert.AreEqual(19, s.Dodges); Assert.AreEqual(1, s.StagesWon); Assert.AreEqual(2, s.Days); Assert.AreEqual(1500, s.BestScore);
            var back = MetaStats.Parse(s.Serialize());
            Assert.AreEqual(s.Serialize(), back.Serialize());
            Assert.AreEqual(0, MetaStats.Parse("st1;1;2").Runs);
            var rows = s.Rows(4);
            Assert.That(rows.Count, Is.GreaterThanOrEqualTo(15));
            foreach (var r in rows) foreach (var l in UiText.AllLangs) Assert.AreNotEqual(r.Key, UiText.Get(r.Key, l), r.Key);
        }

        [Test]
        public void The_Record_Line_Says_How_Far_The_Record_Is()
        {
            Assert.AreEqual(80, RecordGap.Left(920, 1000));
            Assert.AreEqual(0, RecordGap.Left(1000, 1000)); Assert.AreEqual(0, RecordGap.Left(1200, 1000)); Assert.AreEqual(0, RecordGap.Left(50, 0));
            Assert.AreEqual("me_rec_close", RecordGap.KeyFor(920, 1000));
            Assert.AreEqual("me_rec_left", RecordGap.KeyFor(200, 1000));
            Assert.IsNull(RecordGap.KeyFor(1000, 1000));
            foreach (var l in UiText.AllLangs) StringAssert.Contains("80", UiText.Format(RecordGap.KeyFor(920, 1000), l, 80));
        }

        [Test]
        public void Beat_Me_Text_Carries_The_Distance_And_Both_Codes()
        {
            string fc = FriendCode.Encode(4242, 870);
            foreach (var l in UiText.AllLangs)
            {
                var t = BeatMe.Text(l, 870, 777u, fc);
                StringAssert.Contains("870", t); StringAssert.Contains(ChallengeCode.Encode(777u), t); StringAssert.Contains(fc, t);
                StringAssert.Contains(fc, BeatMe.Text(l, 870, 0, fc));
            }
        }

        // ---------- the daily shop ----------

        [Test]
        public void Daily_Shop_Rotates_Every_Day_With_A_Free_Slot_And_A_Gem_Offer()
        {
            var days = new HashSet<string>();
            for (int d = 2000; d < 2030; d++)
            {
                var o = DailyShop.For(d, 0);
                Assert.AreEqual(DailyShop.Slots, o.Length);
                Assert.IsTrue(o[0].Ad); Assert.IsFalse(o[1].Ad || o[2].Ad || o[3].Ad);
                Assert.IsFalse(o[1].Gems || o[2].Gems); Assert.IsTrue(o[3].Gems);
                Assert.AreNotSame(o[1], o[2]); Assert.IsFalse(o[1].Item == o[2].Item && o[1].Count == o[2].Count, "two different coin offers");
                foreach (var x in o) { Assert.IsTrue(x.Item == "coins" || x.Item == "gems" || MetaItems.Valid(x.Item), x.Item); if (!x.Ad) Assert.That(x.Price, Is.LessThan(x.WasPrice)); }
                days.Add(string.Join(",", o.Select(x => x.Item + x.Count)));
                Assert.AreEqual(string.Join(",", o.Select(x => x.Item + x.Count)), string.Join(",", DailyShop.For(d, 0).Select(x => x.Item + x.Count)), "the same all day");
            }
            Assert.That(days.Count, Is.GreaterThan(10), "the offers rotate");
        }

        [Test]
        public void Daily_Shop_Sells_Each_Slot_Once_And_Rerolls_For_Gems()
        {
            var s = new DailyShop(); int coins = 100000, gems = 30, today = 3000;
            var offers = s.Today(today);
            Assert.IsTrue(s.Buy(today, 1, ref coins, ref gems, out var o)); Assert.AreEqual(offers[1].Item, o.Item);
            Assert.AreEqual(100000 - offers[1].Price, coins);
            Assert.IsFalse(s.Buy(today, 1, ref coins, ref gems, out _), "once a day");
            Assert.IsTrue(s.Buy(today, 3, ref coins, ref gems, out _)); Assert.AreEqual(30 - offers[3].Price, gems);
            int poor = 0, g0 = 0;
            Assert.IsFalse(s.Buy(today, 2, ref poor, ref g0, out _)); Assert.AreEqual(0, poor);
            Assert.IsTrue(s.Buy(today, 0, ref poor, ref g0, out var free)); Assert.IsTrue(free.Ad);
            int gemsBefore = gems;
            Assert.IsTrue(s.Reroll(today, ref gems)); Assert.AreEqual(gemsBefore - DailyShop.RerollGems, gems);
            Assert.IsTrue(s.IsBought(0)); Assert.IsFalse(s.IsBought(1), "a new set is fresh");
            gems = 100; Assert.IsTrue(s.Reroll(today, ref gems)); Assert.IsFalse(s.Reroll(today, ref gems), "two new sets a day");
            var back = DailyShop.Parse(s.Serialize()); Assert.AreEqual(s.Serialize(), back.Serialize());
            Assert.IsFalse(s.Buy(today - 1, 2, ref coins, ref gems, out _), "a clock turned back buys nothing");
            Assert.IsTrue(s.Buy(today + 1, 1, ref coins, ref gems, out _), "a new day, a new shop");
            Assert.AreEqual(0, s.Rerolls);
        }

        // ---------- the big daily challenge ----------

        [Test]
        public void Big_Challenge_Adds_Up_Runs_And_Pays_Once_With_The_Small_One()
        {
            int day = 0; while (BigDaily.KindFor(day) != BigKind.Metres) day++;
            var b = new BigDaily();
            b.Add(day, Run(1500)); Assert.AreEqual(1500, b.Value); Assert.IsFalse(b.Full);
            b.Add(day, Run(1500)); Assert.AreEqual(BigDaily.Target(BigKind.Metres), b.Value); Assert.IsTrue(b.Full);
            Assert.IsFalse(b.Pay(day, false), "waits for the small challenge");
            Assert.IsTrue(b.Pay(day, true)); Assert.IsFalse(b.Pay(day, true), "once");
            b.Add(day + 1, Run(10)); Assert.IsFalse(b.Paid); Assert.That(b.Value, Is.LessThanOrEqualTo(10));
            var back = BigDaily.Parse(b.Serialize()); Assert.AreEqual(b.Serialize(), back.Serialize());
            var kinds = new HashSet<BigKind>(); for (int d = 0; d < 10; d++) kinds.Add(BigDaily.KindFor(d));
            Assert.AreEqual(5, kinds.Count);
            foreach (var k in kinds) foreach (var l in UiText.AllLangs) Assert.AreNotEqual(BigDaily.TextKey(k), UiText.Get(BigDaily.TextKey(k), l));
            Assert.AreEqual(1, BigDaily.ValueOf(BigKind.Runs, Run(0)));
            Assert.That(BigDaily.Reward.Coins, Is.GreaterThan(DailyChallenge.Coins), "the big prize is bigger");
        }

        // ---------- the play streak ----------

        [Test]
        public void Streak_Counts_Days_In_A_Row_And_A_Break_Starts_Over()
        {
            var k = new PlayStreak();
            Assert.IsTrue(k.Play(10)); Assert.IsFalse(k.Play(10), "once a day");
            k.Play(11); k.Play(12); Assert.AreEqual(3, k.Count); Assert.AreEqual(3, k.Current(13)); Assert.AreEqual(0, k.Current(14));
            k.Play(20); Assert.AreEqual(1, k.Count); Assert.AreEqual(3, k.Best); Assert.IsFalse(k.CanRestore(20), "a long break can't be put right");
            Assert.IsFalse(k.Play(15), "a clock turned back counts nothing");
            var back = PlayStreak.Parse(k.Serialize()); Assert.AreEqual(k.Serialize(), back.Serialize());
        }

        [Test]
        public void One_Missed_Day_Can_Be_Restored_Before_Or_After_Playing()
        {
            var a = new PlayStreak(); for (int d = 1; d <= 5; d++) a.Play(d);
            Assert.IsTrue(a.CanRestore(7), "missed day 6, back on day 7, not played yet");
            Assert.AreEqual(6, a.RestoreTo(7));
            Assert.IsTrue(a.Restore(7)); Assert.AreEqual(6, a.Count);
            a.Play(7); Assert.AreEqual(7, a.Count); Assert.IsFalse(a.CanRestore(7));

            var b = new PlayStreak(); for (int d = 1; d <= 5; d++) b.Play(d);
            b.Play(7); Assert.AreEqual(1, b.Count, "played first: the streak looks broken");
            Assert.IsTrue(b.CanRestore(7)); Assert.AreEqual(7, b.RestoreTo(7));
            Assert.IsTrue(b.Restore(7)); Assert.AreEqual(7, b.Count); Assert.IsFalse(b.Restore(7), "once");
            Assert.IsFalse(b.CanRestore(8));
            b.Play(8); Assert.AreEqual(8, b.Count); Assert.AreEqual(8, b.Best);

            var c = new PlayStreak(); c.Play(1); c.Play(3); Assert.IsTrue(c.CanRestore(3)); Assert.IsFalse(c.CanRestore(4), "only on the day he came back");
        }

        [Test]
        public void Streak_Prizes_Grow_And_Milestones_Pay_More()
        {
            Assert.That(PlayStreak.ForDay(5).Coins, Is.GreaterThan(PlayStreak.ForDay(1).Coins));
            Assert.AreEqual(2, PlayStreak.ForDay(3).Gems);
            Assert.AreEqual(MetaItems.Key, PlayStreak.ForDay(7).Item);
            Assert.AreEqual(10, PlayStreak.ForDay(14).Gems);
            Assert.That(PlayStreak.ForDay(30).Gems, Is.GreaterThanOrEqualTo(25));
            Assert.IsTrue(PlayStreak.ForDay(0).Empty);
            Assert.AreEqual(3, PlayStreak.NextMilestone(1)); Assert.AreEqual(7, PlayStreak.NextMilestone(3)); Assert.AreEqual(60, PlayStreak.NextMilestone(30));
        }

        // ---------- Mom's fridge ----------

        [Test]
        public void Fridge_Opens_Once_A_Day_With_A_Small_A_Good_And_A_Big_Dish()
        {
            for (int d = 100; d < 160; d++)
            {
                var p = Fridge.PrizesFor(d);
                Assert.AreEqual(3, p.Length);
                foreach (var x in p) { Assert.IsFalse(x.Empty); Assert.IsTrue(MetaItems.Valid(x.Item)); }
                var looks = Fridge.LooksFor(d);
                Assert.AreEqual(3, looks.Distinct().Count()); foreach (var lk in looks) Assert.That(lk, Is.InRange(0, Fridge.Looks - 1));
            }
            var f = new Fridge();
            Assert.IsTrue(f.Ready(200));
            Assert.IsTrue(f.Open(200, 2, out var got)); Assert.AreEqual(Fridge.PrizesFor(200)[2].Coins, got.Coins);
            Assert.IsFalse(f.Open(200, 1, out _)); Assert.IsFalse(f.Ready(200)); Assert.IsFalse(f.Ready(199));
            Assert.IsTrue(f.Ready(201));
            var back = Fridge.Parse(f.Serialize()); Assert.AreEqual(2, back.Pick); Assert.AreEqual(200, back.Day);
            Assert.IsFalse(new Fridge().Open(5, 3, out _));
            for (int i = 0; i < Fridge.Looks; i++) foreach (var l in UiText.AllLangs) Assert.AreNotEqual("me_dish_" + i, UiText.Get("me_dish_" + i, l));
        }

        // ---------- the story's steps ----------

        [Test]
        public void Every_Round_Moves_The_Current_Chapter_A_Step_And_Three_Bring_A_Head_Start()
        {
            var s = new StorySteps();
            Assert.IsTrue(s.Add(4)); Assert.IsTrue(s.Add(4)); Assert.IsFalse(s.Helped(4, 4));
            Assert.IsTrue(s.Add(4)); Assert.IsTrue(s.Helped(4, 4)); Assert.IsFalse(s.Add(4), "three at most");
            Assert.IsFalse(s.Helped(5, 4), "only the current chapter"); Assert.IsFalse(s.Helped(4, 5));
            Assert.IsTrue(s.Add(5)); Assert.AreEqual(1, s.For(5)); Assert.AreEqual(0, s.For(4), "a won chapter starts the next one's steps");
            Assert.IsFalse(s.Add(0));
            var back = StorySteps.Parse(s.Serialize()); Assert.AreEqual(5, back.Chapter); Assert.AreEqual(1, back.Steps);
        }

        // ---------- the Hara pass ----------

        [Test]
        public void Pass_Fills_Tiers_From_Runs_And_The_Paid_Track_Needs_The_Pass()
        {
            var p = new HaraPass(); p.Roll(7);
            Assert.AreEqual(0, p.Tier);
            Assert.That(HaraPass.RunXp(Run(600, 50)), Is.InRange(100, 200));
            Assert.That(HaraPass.RunXp(Run(100000, 100000, stage: true, won: true)), Is.LessThanOrEqualTo(15 + 200 + 40 + 40));
            Assert.AreEqual(2, p.Add(HaraPass.XpPerTier * 2 + 10));
            Assert.IsTrue(p.CanClaim(1, false, false)); Assert.IsFalse(p.CanClaim(1, true, false), "the gold track needs the pass");
            Assert.IsTrue(p.CanClaim(1, true, true)); Assert.IsFalse(p.CanClaim(3, false, true), "not reached");
            Assert.AreEqual(2, p.Ready(false)); Assert.AreEqual(4, p.Ready(true));
            Assert.IsTrue(p.Claim(1, false, false, out var r)); Assert.IsFalse(r.Empty); Assert.IsFalse(p.Claim(1, false, false, out _), "once");
            Assert.IsTrue(p.Claim(2, true, true, out _));
            var back = HaraPass.Parse(p.Serialize()); Assert.AreEqual(p.Serialize(), back.Serialize());
            p.Add(1000000); Assert.AreEqual(HaraPass.Tiers, p.Tier);
            p.Roll(8); Assert.AreEqual(0, p.Xp); Assert.AreEqual(0, p.FreeMask);
            for (int t = 1; t <= HaraPass.Tiers; t++)
            {
                var f = HaraPass.FreeAt(t); var g = HaraPass.PaidAt(t);
                Assert.IsFalse(f.Empty, "free " + t); Assert.IsFalse(g.Empty, "paid " + t);
                Assert.IsTrue(MetaItems.Valid(f.Item) && MetaItems.Valid(g.Item));
            }
            int free = 0, paid = 0; for (int t = 1; t <= HaraPass.Tiers; t++) { free += HaraPass.FreeAt(t).Coins; paid += HaraPass.PaidAt(t).Coins; }
            Assert.That(paid, Is.GreaterThan(free));
            Assert.AreEqual(HaraPass.IdOf(0), HaraPass.IdOf(3)); Assert.AreNotEqual(HaraPass.IdOf(3), HaraPass.IdOf(4)); Assert.AreEqual(-1, HaraPass.IdOf(-1));
            var mon = new DateTime(2026, 12, 14, 12, 0, 0, DateTimeKind.Utc);
            Assert.That(HaraPass.DaysLeft(mon), Is.InRange(1, 28));
        }

        // ---------- the weekly event ----------

        [Test]
        public void Each_Week_Has_A_Theme_The_Street_Can_Read_And_Tokens_Raise_The_Multiplier()
        {
            try
            {
                var flags = new HashSet<string>();
                for (int w = 0; w < WeeklyEvent.Themes.Length; w++)
                {
                    WeeklyEvent.WeekOverride = w;
                    var t = WeeklyEvent.Current;
                    flags.Add(t.Flag);
                    Assert.IsTrue(WeeklyEvent.Has(t.Flag)); Assert.IsFalse(WeeklyEvent.Has("no_such_flag")); Assert.IsFalse(WeeklyEvent.Has(null));
                    Assert.AreEqual(t.MaxMul, WeeklyEvent.MaxScoreMultiplier);
                    foreach (var l in UiText.AllLangs)
                        foreach (var k in new[] { t.Key, t.SubKey, t.TokenKey }) Assert.AreNotEqual(k, UiText.Get(k, l), k + " " + l);
                }
                Assert.AreEqual(WeeklyEvent.Themes.Length, flags.Count, "every week adds something different");
                CollectionAssert.Contains(flags, "cats");
                WeeklyEvent.WeekOverride = -1; Assert.IsNotNull(WeeklyEvent.Current);
            }
            finally { WeeklyEvent.WeekOverride = null; }
            var cat = WeeklyEvent.Themes[0];
            Assert.AreEqual(1f, WeeklyEvent.Multiplier(0, cat)); Assert.AreEqual(1.2f, WeeklyEvent.Multiplier(2, cat), 1e-5);
            Assert.AreEqual(cat.MaxMul, WeeklyEvent.Multiplier(50, cat)); Assert.AreEqual(1f, WeeklyEvent.Multiplier(3, null));
            Assert.AreEqual((int)Math.Round((80 + 50) * 1.2), WeeklyEvent.RunPoints(Run(800), 2, 1.2f));
            Assert.AreEqual(7, WeeklyEvent.DaysLeft(new DateTime(2026, 12, 14, 0, 0, 0, DateTimeKind.Utc)), "a Monday");
            Assert.AreEqual(1, WeeklyEvent.DaysLeft(new DateTime(2026, 12, 20, 12, 0, 0, DateTimeKind.Utc)), "a Sunday");
            Assert.AreEqual(2, WeeklyEvent.DaysLeft(new DateTime(2026, 12, 19, 12, 0, 0, DateTimeKind.Utc)), "a Saturday");
        }

        [Test]
        public void Event_Points_Pay_Each_Goal_Once_A_Week()
        {
            var e = new EventProgress();
            Assert.AreEqual(0, e.Add(5, 100).Count);
            var got = e.Add(5, 900); CollectionAssert.AreEqual(new[] { 0, 1 }, got);
            Assert.AreEqual(0, e.Add(5, 10).Count);
            CollectionAssert.AreEqual(new[] { 2 }, e.Add(5, 5000));
            Assert.AreEqual(0, e.Add(5, 5000).Count);
            var back = EventProgress.Parse(e.Serialize()); Assert.AreEqual(e.Serialize(), back.Serialize());
            Assert.AreEqual(1, e.Add(6, 300).Count, "a new week starts over");
            Assert.AreEqual(WeeklyEvent.Goals.Length, WeeklyEvent.Prizes.Length);
        }

        // ---------- the league ----------

        [Test]
        public void League_Settles_Each_Week_Moving_Up_Staying_Or_Dropping()
        {
            var g = new League();
            Assert.IsFalse(g.Observe(10, 3, out _, out _));
            Assert.IsFalse(g.Observe(10, 6, out _, out _)); Assert.AreEqual(6, g.Beaten);
            Assert.IsTrue(g.Observe(11, 0, out var prize, out var move));
            Assert.AreEqual(1, move); Assert.AreEqual(LeagueTier.Silver, g.Tier); Assert.That(prize.Coins, Is.GreaterThan(0));
            Assert.AreEqual(0, g.Beaten); Assert.AreEqual(10, g.LastWeek); Assert.AreEqual(6, g.LastBeaten);
            g.Observe(11, 4, out _, out _);
            Assert.IsTrue(g.Observe(12, 0, out _, out move)); Assert.AreEqual(0, move); Assert.AreEqual(LeagueTier.Silver, g.Tier);
            g.Observe(12, 1, out _, out _);
            Assert.IsTrue(g.Observe(15, 0, out _, out move)); Assert.AreEqual(-1, move); Assert.AreEqual(LeagueTier.Bronze, g.Tier);
            g.Observe(15, 0, out _, out _);
            Assert.IsTrue(g.Observe(16, 0, out var none, out move)); Assert.AreEqual(0, move, "bronze never drops"); Assert.IsTrue(none.Empty);
            var back = League.Parse(g.Serialize()); Assert.AreEqual(g.Serialize(), back.Serialize());
            Assert.That(League.WeekPrize(LeagueTier.Gold, 5).Coins, Is.GreaterThan(League.WeekPrize(LeagueTier.Bronze, 5).Coins));
            Assert.AreEqual(MetaItems.Key, League.WeekPrize(LeagueTier.Gold, WeeklyLadder.Count).Item);
            Assert.AreEqual(1, League.MoveFor(LeagueTier.Bronze, League.UpAt(LeagueTier.Bronze)));
            Assert.AreEqual(0, League.MoveFor(LeagueTier.Gold, 8));
            Assert.AreEqual(-1, League.MoveFor(LeagueTier.Gold, League.KeepAt(LeagueTier.Gold) - 1));
            foreach (LeagueTier t in Enum.GetValues(typeof(LeagueTier))) foreach (var l in UiText.AllLangs) Assert.AreNotEqual(League.TierKey(t), UiText.Get(League.TierKey(t), l));
        }

        // ---------- friends ----------

        [Test]
        public void Friend_Codes_Round_Trip_And_Reject_Typos()
        {
            foreach (var (id, m) in new[] { (1, 0), (4242, 870), (FriendCode.MaxId, FriendCode.MaxMetres), (77777, 123456) })
            {
                var c = FriendCode.Encode(id, m);
                StringAssert.StartsWith("FR-", c); Assert.AreEqual(12, c.Length);
                Assert.IsTrue(FriendCode.TryDecode(c, out var i2, out var m2)); Assert.AreEqual(id, i2); Assert.AreEqual(m, m2);
                Assert.IsTrue(FriendCode.TryDecode(" " + c.ToLowerInvariant().Replace("-", " ") + " ", out _, out _), "lower case and spaces are fine");
                int tried = 0, passed = 0;
                const string A = "23456789ABCDEFGHJKLMNPQRSTUVWXYZ";
                for (int pos = 3; pos < c.Length; pos++)
                    foreach (var ch in A)
                    {
                        if (ch == c[pos]) continue;
                        tried++; if (FriendCode.TryDecode(c.Substring(0, pos) + ch + c.Substring(pos + 1), out _, out _)) passed++;
                    }
                Assert.That(passed, Is.LessThan(tried / 10), "most one-letter typos are caught by the check letter");
                Assert.IsFalse(FriendCode.TryDecode(c.Substring(0, 6), out _, out _));
            }
            Assert.IsFalse(FriendCode.TryDecode("", out _, out _)); Assert.IsFalse(FriendCode.TryDecode("MOM-ABCDEFGH", out _, out _));
            Assert.IsFalse(FriendCode.TryDecode(null, out _, out _));
        }

        [Test]
        public void Friends_Board_Adds_Updates_And_Ranks_With_The_Player()
        {
            var b = new FriendBoard { MyId = FriendBoard.NewId(12345) };
            Assert.That(b.MyId, Is.InRange(1, FriendCode.MaxId));
            Assert.AreEqual(FriendAdd.Self, b.Add(FriendCode.Encode(b.MyId, 50), "me", 1));
            Assert.AreEqual(FriendAdd.Bad, b.Add("FR-XXXX", "x", 1));
            Assert.AreEqual(FriendAdd.Added, b.Add(FriendCode.Encode(11, 900), "Sami;|:", 1));
            Assert.AreEqual("Sami", b.Friends[0].Name, "separators are taken out of names");
            Assert.AreEqual(FriendAdd.Added, b.Add(FriendCode.Encode(12, 300), "  ", 1));
            Assert.AreEqual(FriendAdd.Same, b.Add(FriendCode.Encode(11, 900), "", 2));
            Assert.AreEqual(FriendAdd.Lower, b.Add(FriendCode.Encode(11, 800), "", 2)); Assert.AreEqual(900, b.Friends[0].Metres);
            Assert.AreEqual(FriendAdd.Updated, b.Add(FriendCode.Encode(11, 1200), "سامي", 3)); Assert.AreEqual(1200, b.Friends[0].Metres); Assert.AreEqual("سامي", b.Friends[0].Name);
            var r = b.Ranked(500);
            Assert.AreEqual(3, r.Count); Assert.AreEqual(11, r[0].Id); Assert.IsNull(r[1].Name); Assert.AreEqual(2, b.Place(500)); Assert.AreEqual(1, b.Place(5000));
            var back = FriendBoard.Parse(b.Serialize());
            Assert.AreEqual(b.Serialize(), back.Serialize()); Assert.AreEqual("سامي", back.Friends[0].Name);
            Assert.IsTrue(b.Remove(12)); Assert.AreEqual(1, b.Friends.Count);
            for (int i = 0; i < FriendBoard.Max + 3; i++) b.Add(FriendCode.Encode(100 + i, i), "f" + i, 4);
            Assert.AreEqual(FriendBoard.Max, b.Friends.Count);
            Assert.AreEqual(FriendAdd.Full, b.Add(FriendCode.Encode(9999, 5), "late", 4));
            Assert.AreEqual(FriendBoard.NameMax, FriendBoard.CleanName(new string('a', 40)).Length);
            Assert.AreEqual(0, FriendBoard.Parse("nonsense").Friends.Count);
        }

        // ---------- words and saves ----------

        [Test]
        public void Every_Meta_Word_Is_In_Five_Languages()
        {
            foreach (var kv in UiText.MetaRows)
            {
                Assert.AreEqual(5, kv.Value.Length, kv.Key);
                foreach (var s in kv.Value) Assert.IsFalse(string.IsNullOrWhiteSpace(s), kv.Key);
                Assert.IsFalse(kv.Value.Any(s => s.Contains("\"")), kv.Key + " has no straight double quote");
                foreach (var l in UiText.AllLangs) Assert.IsTrue(UiText.Has(kv.Key, l), kv.Key + " " + l);
                int holes = kv.Value[1].Split('{').Length;
                foreach (var s in kv.Value) Assert.AreEqual(holes, s.Split('{').Length, kv.Key + " has the same {n} in every language");
            }
            foreach (var item in new[] { Stash.Magnet, Stash.Shield, Stash.RideTrial, Stash.PremiumChest, MetaItems.Key })
                foreach (var l in UiText.AllLangs) Assert.AreNotEqual(MetaText.ItemKey(item), UiText.Get(MetaText.ItemKey(item), l));
        }

        [Test]
        public void Meta_Saves_Are_In_The_Backup_Code()
        {
            var all = SaveKeys.All(new DateTime(2026, 12, 19));
            foreach (var k in new[] { MetaBag.Key, MetaStats.Key, DailyShop.Key, BigDaily.Key, PlayStreak.Key, Fridge.Key, StorySteps.Key, HaraPass.Key, EventProgress.Key, League.Key, FriendBoard.Key, "momnext.unlock.MetaHub" })
                Assert.IsTrue(all.Any(e => e.Key == k), k);
        }
    }
}
