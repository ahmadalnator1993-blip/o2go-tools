using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using MomNext.Core;
using NUnit.Framework;

namespace MomNext.Tests
{
    /// The album worker's ideas: stickers (41), failure trophies (22), the word hunt (21), fixing the hara (16), the sibling
    /// race (43), a friend's ghost code (20), the backup code (35), audio themes (36) and the ladder's anti-cheat (40).
    public class AlbumTests
    {
        // ---------- stickers ----------
        [Test] public void Sticker_Book_Has_Four_Full_Pages_With_Text_In_Every_Language()
        {
            Assert.AreEqual(StickerBook.Pages * StickerBook.PerPage, StickerBook.All.Length);
            Assert.AreEqual(StickerBook.All.Length, StickerBook.All.Select(s => s.Id).Distinct().Count(), "unique ids");
            for (int p = 0; p < StickerBook.Pages; p++)
            {
                var page = StickerBook.OnPage(p).ToList();
                Assert.AreEqual(StickerBook.PerPage, page.Count, "page " + p);
                Assert.AreEqual(5, page.Count(s => s.Rarity == StickerRarity.Common), "page " + p);
                Assert.AreEqual(3, page.Count(s => s.Rarity == StickerRarity.Rare), "page " + p);
                Assert.AreEqual(1, page.Count(s => s.Rarity == StickerRarity.Epic), "page " + p);
                foreach (var l in UiText.AllLangs) Assert.IsTrue(UiText.Has(StickerBook.PageKeys[p], l), StickerBook.PageKeys[p]);
            }
            foreach (var s in StickerBook.All)
            {
                Assert.IsFalse(string.IsNullOrEmpty(s.Icon), s.Id);
                foreach (var l in UiText.AllLangs) Assert.IsTrue(UiText.Has(s.Key, l), s.Key + " " + l);
            }
        }

        [Test] public void Album_Pays_Duplicates_And_A_Full_Page_Once_And_Survives_A_Save()
        {
            var a = new StickerAlbum();
            var first = a.Add(StickerBook.Find("street_cat"));
            Assert.IsTrue(first.New); Assert.AreEqual(0, first.Coins);
            var dup = a.Add(StickerBook.Find("street_cat"));
            Assert.IsFalse(dup.New); Assert.AreEqual(StickerBook.DupCoins(StickerRarity.Common), dup.Coins);
            var epicDup = new StickerAlbum(); epicDup.Add(StickerBook.Find("mom_hug"));
            Assert.AreEqual(100, epicDup.Add(StickerBook.Find("mom_hug")).Coins);
            int bonus = 0;
            foreach (var s in StickerBook.OnPage(1)) bonus += a.Add(s).PageBonus;
            Assert.AreEqual(StickerBook.PageBonus, bonus, "the street page pays its bonus once");
            Assert.IsTrue(a.PageDone(1));
            Assert.AreEqual(0, a.Add(StickerBook.Find("pigeons")).PageBonus, "never twice");
            var back = StickerAlbum.Parse(a.Serialize());
            Assert.AreEqual(a.Count, back.Count);
            Assert.IsTrue(back.PageDone(1));
            Assert.AreEqual(a.Duplicates, back.Duplicates);
            Assert.AreEqual(0, back.Add(StickerBook.Find("bus_roof")).PageBonus, "the paid page stays paid after a save");
            Assert.AreEqual(0, StickerAlbum.Parse("junk").Count);
            Assert.AreEqual(1, StickerAlbum.Parse("s1;street_cat,nope;0;0").Count, "unknown ids are dropped");
        }

        [Test] public void Better_Runs_Drop_More_Stickers_And_The_Last_Ones_Come_In_Reasonable_Time()
        {
            Assert.AreEqual(.30, StickerDrop.Chance(100, false), 1e-9);
            Assert.AreEqual(.50, StickerDrop.Chance(600, false), 1e-9);
            Assert.AreEqual(.70, StickerDrop.Chance(1200, false), 1e-9);
            Assert.AreEqual(.55, StickerDrop.Chance(100, true), 1e-9);
            var rng = new Random(7);
            int shortRuns = 0, longRuns = 0;
            for (int i = 0; i < 2000; i++) { shortRuns += StickerDrop.Count(rng, 150, false, false); longRuns += StickerDrop.Count(rng, 1600, false, false); }
            Assert.Greater(longRuns, shortRuns * 3, "a 1600 m run gives far more stickers than a 150 m one");
            Assert.That(shortRuns / 2000.0, Is.InRange(.25, .35));
            // filling the whole album: picks lean to missing stickers, so 36 stickers never need thousands of runs
            for (int seed = 1; seed <= 20; seed++)
            {
                var a = new StickerAlbum(); var r = new Random(seed); int picks = 0;
                while (a.Count < StickerBook.All.Length && picks < 2000) { a.Add(StickerDrop.Pick(r, a)); picks++; }
                Assert.AreEqual(StickerBook.All.Length, a.Count, "seed " + seed);
                Assert.Less(picks, 600, "seed " + seed + ": the album fills in a sensible number of stickers");
            }
            // the same seed gives the same stickers (a test can rely on it)
            var x = StickerDrop.ForRun(new Random(3), new StickerAlbum(), 1700, true, false).Select(g => g.Def.Id).ToList();
            var y = StickerDrop.ForRun(new Random(3), new StickerAlbum(), 1700, true, false).Select(g => g.Def.Id).ToList();
            CollectionAssert.AreEqual(x, y);
            Assert.GreaterOrEqual(x.Count, 2, "a long new best gives two stickers or more");
        }

        // ---------- run facts and failure trophies ----------
        static List<string> Log(params string[] events)
        {
            var l = new List<string> { "endless seed 1 carry 9" };
            foreach (var e in events) l.Add(e);
            return l;
        }

        [Test] public void Run_Facts_Read_Hits_Bus_Falls_Falafel_And_The_First_Catch_From_The_Log()
        {
            var f = new RunFacts();
            f.ReadLog(Log("ev 1.000 10.0m hit:Throw", "in 1.200 Jump", "ev 3.000 40.0m bus_roof", "ev 4.000 55.0m hit:Box", "ev 6.000 80.0m slip",
                          "ev 9.000 120.0m bus_roof", "ev 15.000 200.0m hit:Throw", "ev 20.000 260.0m food:falafel", "ev 22.000 290.0m caught",
                          "ev 22.000 290.0m near_miss", "ev 40.000 500.0m caught"));
            Assert.AreEqual(2, f.HitsOf("Throw")); Assert.AreEqual(1, f.HitsOf("Box")); Assert.AreEqual(1, f.HitsOf("Puddle"), "a slip counts as a puddle hit");
            Assert.AreEqual(1, f.BusFalls, "a hit 1 s after climbing a bus is a fall; a hit 6 s after is not");
            Assert.AreEqual(22f, f.FirstCaughtAt, 1e-4);
            Assert.IsTrue(f.CaughtAtFalafel, "caught 2 s after grabbing a falafel");
            Assert.AreEqual(1, f.NearMisses);

            // and from a real run: the plain kid who never moves is caught, early, by what stood in his lane
            var d = new EndlessDirector(11);
            for (int i = 0; i < 120 * 120 && !d.Finished; i++) d.Step();
            Assert.IsTrue(d.Caught);
            var real = RunFacts.From(d, 0, false, false);
            Assert.IsTrue(real.Caught);
            Assert.AreEqual(d.LossCause, real.LossCause);
            Assert.Greater(real.FirstCaughtAt, 0);
            Assert.LessOrEqual(real.FirstCaughtAt, d.Real + 1e-3);
            Assert.AreEqual(d.Hits, real.Hits);
            Assert.Greater(d.Hits, 0);
            Assert.GreaterOrEqual(real.HitsBy.Values.Sum(), d.Hits, "every hit of the run is in the log with its type");
        }

        [Test] public void Failure_Trophies_Pay_Once_Count_Across_Runs_And_Survive_A_Save()
        {
            var b = new TrophyBook();
            var early = new RunFacts { Caught = true, LossCause = "Box", FirstCaughtAt = 6, Metres = 70, Hits = 3 };
            early.HitsBy["Throw"] = 3;
            var won = b.Apply(early).Select(t => t.Id).ToList();
            CollectionAssert.Contains(won, "early10"); CollectionAssert.Contains(won, "short100"); CollectionAssert.Contains(won, "slipper3_run");
            CollectionAssert.DoesNotContain(won, "slipper9");
            Assert.AreEqual(0, b.Apply(early).Count(t => t.Id == "early10"), "a trophy pays once");
            b.Apply(early);   // 9 slipper hits now, the third box
            Assert.IsTrue(b.Won("slipper9")); Assert.IsTrue(b.Won("box3"));
            Assert.AreEqual(0, b.Progress(Trophies.Find("puddle5")).Now);
            Assert.AreEqual((1, 1), b.Progress(Trophies.Find("early10")));

            var near = new RunFacts { Caught = true, LossCause = "Wall", FirstCaughtAt = 60, Metres = 490, BestBefore = 500 };
            Assert.IsTrue(b.Apply(near).Any(t => t.Id == "near_best"), "caught 10 m short of a 500 m best");
            var notNear = new TrophyBook().Apply(new RunFacts { Caught = true, Metres = 400, BestBefore = 500, FirstCaughtAt = 50 });
            Assert.IsFalse(notNear.Any(t => t.Id == "near_best"));
            Assert.IsTrue(new TrophyBook().Apply(new RunFacts { Caught = true, CaughtAtFalafel = true, FirstCaughtAt = 40, Metres = 400 }).Any(t => t.Id == "falafel"));
            Assert.IsFalse(new TrophyBook().Apply(new RunFacts { Stage = true, Caught = true, Metres = 50, FirstCaughtAt = 20 }).Any(t => t.Id == "short100"), "a stage's metres are not the endless distance");

            var back = TrophyBook.Parse(b.Serialize());
            Assert.AreEqual(b.WonCount, back.WonCount);
            Assert.AreEqual(b.Counter("hit:Throw"), back.Counter("hit:Throw"));
            Assert.AreEqual(b.Counter("caught:Box"), back.Counter("caught:Box"));
            Assert.AreEqual(0, TrophyBook.Parse("x").WonCount);

            var big = new TrophyBook();
            for (int i = 0; i < 49; i++) big.Apply(new RunFacts { Caught = true, FirstCaughtAt = 30, Metres = 300 });
            Assert.IsFalse(big.Won("caught50"));
            Assert.IsTrue(big.Apply(new RunFacts { Caught = true, FirstCaughtAt = 30, Metres = 300 }).Any(t => t.Id == "caught50"));
            foreach (var t in Trophies.All)
            {
                Assert.Greater(t.Coins, 0, t.Id); Assert.IsFalse(string.IsNullOrEmpty(t.Icon), t.Id);
                foreach (var l in UiText.AllLangs) Assert.IsTrue(UiText.Has(t.Key, l), t.Key);
            }
            Assert.AreEqual(Trophies.All.Length, Trophies.All.Select(t => t.Id).Distinct().Count());
        }

        [Test] public void Album_After_A_Run_Pays_Its_Duplicates_Pages_And_Trophies()
        {
            var album = new StickerAlbum(); var book = new TrophyBook();
            var f = new RunFacts { Caught = true, FirstCaughtAt = 5, Metres = 60, LossCause = "Box" };
            var o = AlbumAfter.Run(f, album, book, new Random(1));
            Assert.AreEqual(o.Trophies.Sum(t => t.Coins) + o.Stickers.Sum(s => s.Coins + s.PageBonus), o.Coins);
            Assert.IsTrue(o.Trophies.Any(t => t.Id == "early10"));
            int stickers = 0;
            for (int i = 0; i < 300; i++) stickers += AlbumAfter.Run(new RunFacts { Metres = 2000, NewBest = false }, album, book, new Random(i)).Stickers.Count;
            Assert.GreaterOrEqual(stickers, 300, "every 2000 m run gives at least one sticker");
        }

        // ---------- word hunt ----------
        [Test] public void Word_Hunt_Words_Are_Plain_Arabic_And_Change_Every_Day()
        {
            foreach (var w in WordHunt.Words)
            {
                Assert.That(w.Length, Is.InRange(3, 6), w);
                foreach (char c in w) Assert.IsTrue(c >= '\u0621' && c <= '\u064A', w + " has a mark or a non-letter");
            }
            Assert.AreEqual(WordHunt.Words.Length, WordHunt.Words.Distinct().Count());
            int a = WordHunt.Stride, b = WordHunt.Words.Length; while (b != 0) { int t = a % b; a = b; b = t; }
            Assert.AreEqual(1, a, "the stride shares no factor with the word count (add or remove a word with care)");
            var seen = new HashSet<string>();
            for (int day = 2000; day < 3000; day++)
            {
                Assert.AreNotEqual(WordHunt.WordFor(day - 1), WordHunt.WordFor(day), "day " + day);
                Assert.AreEqual(WordHunt.WordFor(day), WordHunt.WordFor(day), "the same word all day");
                seen.Add(WordHunt.WordFor(day));
            }
            Assert.AreEqual(WordHunt.Words.Length, seen.Count, "every word comes up");
        }

        [Test] public void Word_Hunt_Fills_Letters_Pays_Once_A_Day_And_The_Streak_Grows_Then_Resets()
        {
            var w = new WordHuntState(); int day = 2500;
            int prize = 0; bool sticker = false; bool done = false;
            w.Roll(day);
            int len = w.Length;
            for (int i = 0; i < len; i++)
            {
                Assert.AreEqual(w.Word[i], w.Next);
                done = w.AddLetter(day, out prize, out sticker);
                Assert.AreEqual(i == len - 1, done);
            }
            Assert.AreEqual(WordHunt.BasePrize, prize); Assert.IsFalse(sticker);
            Assert.AreEqual('\0', w.Next);
            Assert.IsFalse(w.AddLetter(day, out prize, out _), "a finished word takes no more letters today");
            Assert.AreEqual(0, prize);
            // the next days in a row: the prize grows, the third day brings a sticker
            var prizes = new List<int>();
            for (int d = day + 1; d <= day + 8; d++)
            {
                w.Roll(d); int n = w.Length; bool st = false;
                for (int i = 0; i < n; i++) w.AddLetter(d, out prize, out st);
                prizes.Add(prize);
                Assert.AreEqual(WordHunt.StickerDay(w.Streak), st);
            }
            CollectionAssert.AreEqual(new[] { 150, 200, 250, 300, 350, 400, 400, 400 }, prizes, "grows to day 7, then stays");
            Assert.AreEqual(9, w.Streak);
            Assert.AreEqual(9, w.StreakOn(day + 9), "still on the day after");
            Assert.AreEqual(0, w.StreakOn(day + 10), "a whole missed day loses it");
            w.Roll(day + 11); int m = w.Length; for (int i = 0; i < m; i++) w.AddLetter(day + 11, out prize, out _);
            Assert.AreEqual(1, w.Streak); Assert.AreEqual(WordHunt.BasePrize, prize);
            var back = WordHuntState.Parse(w.Serialize());
            Assert.AreEqual(w.Day, back.Day); Assert.AreEqual(w.Got, back.Got); Assert.AreEqual(w.Streak, back.Streak); Assert.AreEqual(w.LastDone, back.LastDone);
            var half = new WordHuntState(); half.AddLetter(3000, out _, out _);
            Assert.AreEqual(1, WordHuntState.Parse(half.Serialize()).Got);
            half.Roll(3001); Assert.AreEqual(0, half.Got, "a new day, a new word");
        }

        // ---------- the hara ----------
        [Test] public void Hara_Fixes_Cost_Coins_Open_The_Next_Street_And_Pay_Each_Street_Once()
        {
            Assert.AreEqual(HaraPlan.Streets, HaraPlan.All.Select(p => p.Street).Distinct().Count());
            foreach (var p in HaraPlan.All)
            {
                Assert.AreEqual(HaraPlan.Levels, p.Cost.Length);
                for (int i = 1; i < p.Cost.Length; i++) Assert.Greater(p.Cost[i], p.Cost[i - 1], p.Id);
                foreach (var l in UiText.AllLangs) Assert.IsTrue(UiText.Has(p.Key, l), p.Key);
            }
            foreach (var k in HaraPlan.StreetKeys) foreach (var l in UiText.AllLangs) Assert.IsTrue(UiText.Has(k, l), k);
            Assert.Greater(HaraPlan.Find("park").Cost[0], HaraPlan.Find("shop").Cost[0], "later streets cost more");

            var h = new HaraState(); int coins = 100;
            Assert.AreEqual(FixResult.NoCoins, h.Fix("shop", ref coins)); Assert.AreEqual(100, coins, "nothing spent");
            Assert.AreEqual(FixResult.Locked, h.Fix("bakery", ref coins), "the market street waits for our street");
            coins = 1_000_000;
            Assert.AreEqual(FixResult.Unknown, h.Fix("nope", ref coins));
            int before = coins;
            Assert.AreEqual(FixResult.Fixed, h.Fix("shop", ref coins));
            Assert.AreEqual(before - HaraPlan.Find("shop").Cost[0], coins);
            Assert.AreEqual(1, h.Level("shop"));
            var results = new List<FixResult>();
            foreach (var p in HaraPlan.OnStreet(0).ToList()) while (h.Level(p.Id) < HaraPlan.Levels) results.Add(h.Fix(p.Id, ref coins));
            Assert.AreEqual(1, results.Count(r => r == FixResult.StreetDone), "the street prize once, on the last level");
            Assert.AreEqual(FixResult.StreetDone, results.Last());
            Assert.AreEqual(FixResult.Maxed, h.Fix("shop", ref coins));
            Assert.IsTrue(h.Open(1)); Assert.IsFalse(h.Open(2));
            Assert.AreEqual(HaraPlan.StreetSize(0) * HaraPlan.Levels, h.Stars(0));
            var back = HaraState.Parse(h.Serialize());
            Assert.AreEqual(h.TotalLevels, back.TotalLevels); Assert.AreEqual(1, back.StreetsPaid); Assert.IsTrue(back.Open(1));
            Assert.AreEqual(FixResult.Fixed, back.Fix("bakery", ref coins));
            Assert.AreEqual(0, HaraState.Parse("h1;shop=99;7").Level("nope"));
            Assert.AreEqual(HaraPlan.Levels, HaraState.Parse("h1;shop=99;7").Level("shop"), "levels are clamped");
        }

        // ---------- the sibling race ----------
        [Test] public void Sibling_Race_Takes_Two_Turns_And_Names_The_Winner()
        {
            var r = SiblingRace.Begin(1234);
            Assert.IsTrue(r.Active); Assert.AreEqual(1, r.Turn); Assert.AreEqual(-1, r.Winner);
            Assert.AreEqual(0, r.Record(800, 40, 3000));
            Assert.AreEqual(2, r.Turn);
            var mid = SiblingRace.Parse(r.Serialize());
            Assert.AreEqual(1234u, mid.Seed); Assert.AreEqual(2, mid.Turn); Assert.AreEqual(800, mid.Metres[0]);
            Assert.AreEqual(1, mid.Record(950, 10, 2000));
            Assert.IsTrue(mid.Done); Assert.AreEqual(1, mid.Winner, "the further run wins");
            Assert.AreEqual(-1, mid.Record(5, 5, 5), "no third run");
            var tie = SiblingRace.Begin(9); tie.Record(500, 10, 900); tie.Record(500, 30, 1200);
            Assert.AreEqual(1, tie.Winner, "same metres: the higher score");
            var draw = SiblingRace.Begin(9); draw.Record(500, 10, 900); draw.Record(500, 10, 900);
            Assert.AreEqual(-1, draw.Winner);
            Assert.IsFalse(SiblingRace.Parse("bad").Active);
            Assert.IsFalse(SiblingRace.Parse("sr1;5;9;1,1,1;1,1,1").Active, "a broken turn is not read");
            Assert.AreNotEqual(0u, SiblingRace.Begin(0).Seed);
        }

        // ---------- a friend's ghost code ----------
        [Test] public void Ghost_Code_Packs_A_Run_That_Still_Replays_And_Refuses_A_Broken_Code()
        {
            for (uint seed = 21; seed <= 24; seed++)
            {
                var d = new EndlessDirector(seed) { Recording = new GhostRecord { Seed = seed } };
                d = new Bot().PlayEndless(d, 90);
                var g = d.Recording; g.Distance = d.DistanceMetres; g.Ticks = d.Ticks;
                var code = GhostCode.Encode(g);
                StringAssert.StartsWith(GhostCode.Prefix, code);
                Assert.IsTrue(code.All(c => c < 128 && !char.IsWhiteSpace(c) && c != '+' && c != '/' && c != '='), "chat-safe letters only");
                Assert.Less(code.Length, g.Serialize().Length, "shorter than the plain record");
                var back = GhostCode.Decode(code);
                Assert.IsNotNull(back, "seed " + seed);
                Assert.AreEqual(g.Serialize(), back.Serialize(), "the very same record");
                Assert.IsTrue(back.Verify(), "and it replays to its own result");
                Assert.IsNotNull(GhostCode.Decode("  " + code.Insert(20, "\n") + " "), "a pasted code with spaces and a line break still reads");
                var broken = code.Substring(0, code.Length - 3) + (code[code.Length - 3] == 'A' ? "B" : "A") + code.Substring(code.Length - 2);
                Assert.IsNull(GhostCode.Decode(broken), "one changed letter is caught by the check");
            }
            Assert.IsNull(GhostCode.Decode("")); Assert.IsNull(GhostCode.Decode("GHOST-")); Assert.IsNull(GhostCode.Decode("MOM-ABCDEFGH"));
            var withRevive = new GhostRecord { Seed = 5, Distance = 10, Ticks = 100 }; withRevive.Add(3, Act.Left); withRevive.AddRevive(50);
            Assert.AreEqual(withRevive.Serialize(), GhostCode.Decode(GhostCode.Encode(withRevive)).Serialize());
        }

        // ---------- the backup code ----------
        [Test] public void Backup_Code_Brings_The_Progress_Back_And_Refuses_Edits_And_Purchases()
        {
            var now = new DateTime(2026, 12, 18);
            var all = SaveKeys.All(now);
            Assert.AreEqual(all.Count, all.Select(k => k.Key).Distinct().Count(), "every key once");
            foreach (var n in SaveKeys.Never) Assert.IsFalse(all.Any(k => k.Key == n), n + " is never in a backup");
            Assert.IsTrue(all.Any(k => k.Key == "momnext_up_magnet")); Assert.IsTrue(all.Any(k => k.Key == "momnext_season_ramadan_2026"));
            Assert.IsTrue(all.Any(k => k.Key == AlbumKeys.Stickers));

            var e = new List<SaveEntry>
            {
                new SaveEntry("momnext_endless_v1", SaveKind.Text, new EndlessProgress { BestDistance = 1234, BankedCoins = 5678, Runs = 40 }.Serialize()),
                new SaveEntry("momnext_best", SaveKind.Int, "98765"),
                new SaveEntry("momnext_chase_best", SaveKind.Float, "41.25"),
                new SaveEntry(AlbumKeys.Stickers, SaveKind.Text, "s1;street_cat,mom_hug;0;3"),
                new SaveEntry("momnext_season_eid_2025", SaveKind.Text, "anything; with ; separators = and عربي"),
            };
            var code = BackupCode.Export(e);
            StringAssert.StartsWith(BackupCode.Prefix, code);
            Assert.IsTrue(BackupCode.TryImport(code, now, out var back));
            Assert.AreEqual(e.Count, back.Count);
            for (int i = 0; i < e.Count; i++) { Assert.AreEqual(e[i].Key, back[i].Key); Assert.AreEqual(e[i].Kind, back[i].Kind); Assert.AreEqual(e[i].Value, back[i].Value); }
            Assert.AreEqual(5678, EndlessProgress.Parse(back[0].Value).BankedCoins);

            var broken = code.Substring(0, code.Length - 5) + (code[code.Length - 5] == 'x' ? "y" : "x") + code.Substring(code.Length - 4);
            Assert.IsFalse(BackupCode.TryImport(broken, now, out _), "a changed letter is refused");
            Assert.IsFalse(BackupCode.TryImport(BackupCode.Export(new[] { new SaveEntry("momnext_no_ads", SaveKind.Int, "1") }), now, out _), "a code cannot grant a purchase");
            Assert.IsFalse(BackupCode.TryImport(BackupCode.Export(new[] { new SaveEntry("some_other_app", SaveKind.Text, "x") }), now, out _), "only the game's own keys");
            Assert.IsFalse(BackupCode.TryImport(BackupCode.Export(new[] { new SaveEntry("momnext_best", SaveKind.Text, "x") }), now, out _), "a key keeps its type");
            Assert.IsFalse(BackupCode.TryImport(BackupCode.Export(new[] { new SaveEntry("momnext_best", SaveKind.Int, "lots") }), now, out _), "numbers must be numbers");
            Assert.IsFalse(BackupCode.TryImport("GHOST-abc", now, out _)); Assert.IsFalse(BackupCode.TryImport("", now, out _));
            Assert.IsTrue(BackupCode.TryImport(code.ToLowerInvariant().Substring(0, BackupCode.Prefix.Length) + code.Substring(BackupCode.Prefix.Length), now, out _), "the prefix in any case");
            Assert.IsTrue(BackupCode.TryImport(BackupCode.Export(new SaveEntry[0]), now, out var none)); Assert.AreEqual(0, none.Count);
        }

        // ---------- audio themes ----------
        [Test] public void Music_Themes_Pick_A_Track_Steadily_And_Keep_Volumes_In_Range()
        {
            var clips = new[] { MusicTheme.MenuClip, MusicTheme.RunClip, "stage-souk" };
            for (int t = -1; t <= MusicTheme.Count; t++)
                foreach (var c in clips)
                {
                    var once = MusicTheme.Clip(t, c);
                    Assert.AreEqual(once, MusicTheme.Clip(t, once), "applying a theme twice changes nothing (no flip-flop every frame)");
                }
            Assert.AreEqual(MusicTheme.RunClip, MusicTheme.Clip(MusicTheme.Original, MusicTheme.RunClip));
            Assert.AreEqual(MusicTheme.MenuClip, MusicTheme.Clip(MusicTheme.Calm, MusicTheme.RunClip));
            Assert.AreEqual(MusicTheme.RunClip, MusicTheme.Clip(MusicTheme.Fast, MusicTheme.MenuClip));
            Assert.Less(MusicTheme.Pitch(MusicTheme.Calm), 1f); Assert.Greater(MusicTheme.Pitch(MusicTheme.Fast), 1f); Assert.AreEqual(1f, MusicTheme.Pitch(7));
            Assert.AreEqual(0f, MusicTheme.Volume01(-2)); Assert.AreEqual(1f, MusicTheme.Volume01(3)); Assert.AreEqual(1f, MusicTheme.Volume01(float.NaN));
            for (int t = 0; t < MusicTheme.Count; t++) foreach (var l in UiText.AllLangs) Assert.IsTrue(UiText.Has(MusicTheme.NameKey(t), l));
        }

        // ---------- the ladder's anti-cheat ----------
        [Test] public void Ladder_Takes_Real_Runs_And_Refuses_Impossible_Distances()
        {
            for (uint seed = 1; seed <= 6; seed++)
            {
                var d = new EndlessDirector(seed);
                d = new Bot().PlayEndless(d, 150);
                Assert.IsTrue(WeeklyLadder.Plausible(d.DistanceMetres, d.Ticks, d.Speed), $"seed {seed}: {d.DistanceMetres} m in {d.Ticks} ticks");
            }
            var story = new Bot().Play(12);
            var after = EndlessDirector.ContinueFrom(story);
            for (int i = 0; i < 120 * 30 && !after.Finished; i++) after.Step();
            Assert.IsTrue(WeeklyLadder.Plausible(after.DistanceMetres, after.Ticks, after.Speed), "an endless run after the story too");
            Assert.IsFalse(WeeklyLadder.Plausible(5000, 120 * 60, 20), "5 km in a minute");
            Assert.IsFalse(WeeklyLadder.Plausible(100, 120 * 60, RunRules.MaxSpeed + 5), "faster than the street ever goes");
            Assert.IsFalse(WeeklyLadder.Plausible(10, -1, 10)); Assert.IsTrue(WeeklyLadder.Plausible(0, 0, 0));
            var lad = new WeeklyLadder();
            Assert.AreEqual(0, lad.ApplyChecked(99999, 1200, 20, 50).Count, "an impossible run wins nothing");
            Assert.AreEqual(0, lad.Best);
            int ticks = (int)Math.Ceiling(99999 / RunRules.MaxSpeed * 120);
            Assert.AreEqual(WeeklyLadder.Count, lad.ApplyChecked(99999, ticks, RunRules.MaxSpeed, 50).Count, "a long enough run is taken");
        }

        // ---------- the album's text ----------
        [Test] public void Album_Strings_Exist_In_All_Five_Languages_With_The_Same_Placeholders()
        {
            var ph = new Regex(@"\{\d+\}");
            var keys = UiText.AlbumTextKeys.ToList();
            Assert.Greater(keys.Count, 100);
            foreach (var k in keys)
            {
                var en = UiText.Get(k, Lang.En);
                var enPh = ph.Matches(en).Cast<Match>().Select(m => m.Value).OrderBy(x => x).ToList();
                var ar = UiText.Get(k, Lang.Ar);
                if (k != "al_progress") Assert.IsTrue(ar.Any(ArabicText.IsRtl), "Arabic missing for " + k);
                foreach (var l in UiText.AllLangs)
                {
                    var t = UiText.Get(k, l);
                    Assert.IsTrue(UiText.Has(k, l), $"{l} {k}");
                    Assert.IsFalse(string.IsNullOrWhiteSpace(t), $"{l} empty {k}");
                    CollectionAssert.AreEqual(enPh, ph.Matches(t).Cast<Match>().Select(m => m.Value).OrderBy(x => x).ToList(), $"{l} placeholders differ in {k}");
                    if (l == Lang.Ar) continue;
                    Assert.IsFalse(t.Any(ArabicText.IsRtl), $"{l} has Arabic letters in {k}");
                }
            }
        }
    }
}
