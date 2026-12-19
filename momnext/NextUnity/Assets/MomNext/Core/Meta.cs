// The reasons to come back (round v4, the META worker): what a run finds (a surprise box opened on the result screen, a rare
// key, this week's event tokens), what the keys open (the big chest), gems that a run can earn, the lifetime stats and the
// "X m left to your record" line, and the "beat my score" share text. Engine-free and deterministic; the menus are in
// Runtime/MetaViews.cs and the run's side in Runtime/HaraGame.Meta.cs. Nothing here costs money or talks to a server.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace MomNext.Core
{
    /// Small seeded numbers for the meta features (the same on every phone for the same inputs).
    public static class MetaRng
    {
        public static uint Hash(int a, int b = 0, int c = 0)
        {
            uint h = 2166136261u;
            foreach (int v in new[] { a, b, c, 0x4D4554 })
            {
                h ^= (uint)v; h *= 16777619u; h ^= h >> 13; h *= 0x5BD1E995u; h ^= h >> 15;
            }
            return h == 0 ? 1u : h;
        }
        public static uint Next(ref uint s) { if (s == 0) s = 1; s ^= s << 13; s ^= s >> 17; s ^= s << 5; if (s == 0) s = 1; return s; }
        /// A uniform number in [0, 1).
        public static double U(uint h) => (h & 0xFFFFFF) / 16777216.0;
        public static int FloorDiv(int a, int b) => (int)Math.Floor(a / (double)b);
    }

    /// The item ids a meta prize can hold: the Stash kinds, plus the key (MetaBag) and plain coins/gems.
    public static class MetaItems
    {
        public const string Key = "key";
        public static bool IsStash(string item) => Array.IndexOf(Stash.Kinds, item) >= 0;
        public static bool Valid(string item) => string.IsNullOrEmpty(item) || item == Key || IsStash(item);
    }

    /// A prize: coins, gems and up to one kind of item, Count of it.
    public struct Prize
    {
        public int Coins, Gems, Count; public string Item;
        public Prize(int coins, int gems, string item = null, int count = 1) { Coins = coins; Gems = gems; Item = item; Count = string.IsNullOrEmpty(item) ? 0 : Math.Max(1, count); }
        public static Prize Of(string item, int count = 1) => new Prize(0, 0, item, count);
        public bool Empty => Coins <= 0 && Gems <= 0 && (string.IsNullOrEmpty(Item) || Count <= 0);
        public bool HasItem => !string.IsNullOrEmpty(Item) && Count > 0;
        public Prize Plus(Prize o)
        {
            var p = new Prize(Coins + o.Coins, Gems + o.Gems, Item, Count);
            if (!p.HasItem && o.HasItem) { p.Item = o.Item; p.Count = o.Count; }
            else if (p.HasItem && o.HasItem && o.Item == p.Item) p.Count += o.Count;
            return p;
        }
    }

    /// The keys found in runs and what they opened.
    public sealed class MetaBag
    {
        public const string Key = "momnext_meta_bag_v1";
        public const int MaxKeys = 99, KeysPerChest = 3;
        public int Keys, KeysFound, BoxesOpened, ChestsOpened;

        public void AddKeys(int n) { if (n <= 0) return; Keys = Math.Min(MaxKeys, Keys + n); KeysFound += n; }
        public bool CanOpenChest => Keys >= KeysPerChest;

        /// Takes three keys and opens the big chest; false (nothing taken) without them.
        public bool OpenChest(double u, out Prize p)
        {
            p = default;
            if (!CanOpenChest) return false;
            Keys -= KeysPerChest; ChestsOpened++;
            p = BigChest.Open(u);
            return true;
        }

        public string Serialize() => string.Format(CultureInfo.InvariantCulture, "b1;{0};{1};{2};{3}", Keys, KeysFound, BoxesOpened, ChestsOpened);
        public static MetaBag Parse(string s)
        {
            var b = new MetaBag(); var p = (s ?? "").Split(';');
            if (p.Length != 5 || p[0] != "b1") return b;
            var v = MetaParse.Ints(p, 1, 4); if (v == null) return b;
            b.Keys = Math.Min(MaxKeys, v[0]); b.KeysFound = v[1]; b.BoxesOpened = v[2]; b.ChestsOpened = v[3];
            return b;
        }
    }

    static class MetaParse
    {
        /// n non-negative ints from p[from..]; null when any is missing or bad.
        public static int[] Ints(string[] p, int from, int n)
        {
            if (p.Length < from + n) return null;
            var v = new int[n];
            for (int i = 0; i < n; i++)
                if (!int.TryParse(p[from + i], NumberStyles.Integer, CultureInfo.InvariantCulture, out v[i]) || v[i] < 0) return null;
            return v;
        }
        public static bool Int(string s, out int v) => int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v);
        public static string I(int v) => v.ToString(CultureInfo.InvariantCulture);
    }

    /// «صندوق المفاجأة»: picked up in the run, opened on the result screen. Mostly coins (more for a longer run), sometimes
    /// gems or a power item, very rarely a key.
    public static class SurpriseBox
    {
        public static int BaseCoins(int metres) => (int)Math.Min(400, Math.Round((60 + Math.Max(0, metres) / 8.0) / 10.0) * 10);

        public static Prize Open(double u, int metres)
        {
            u = Math.Max(0, Math.Min(.999999, u));
            int c = BaseCoins(metres);
            if (u < .45) return new Prize(c, 0);
            if (u < .65) return new Prize(c * 2, 0);
            if (u < .82) return new Prize(0, metres >= 800 ? 4 : 2);
            if (u < .97) return Prize.Of(u < .87 ? Stash.Magnet : u < .92 ? Stash.Shield : Stash.RideTrial);
            return Prize.Of(MetaItems.Key);
        }
    }

    /// «صندوق ستّي الكبير»: three keys open it; coins, gems and a premium chest.
    public static class BigChest
    {
        public static Prize Open(double u)
        {
            u = Math.Max(0, Math.Min(.999999, u));
            int coins = u < .5 ? 1000 : u < .85 ? 1500 : 2500, gems = u < .5 ? 10 : u < .85 ? 15 : 25;
            return new Prize(coins, gems, Stash.PremiumChest, 1);
        }
    }

    public enum LootKind { Box, Key, Token }

    public sealed class LootItem
    {
        public LootKind Kind; public double Metre; public int Lane; public bool Taken, Missed;
    }

    /// What one run hides along the street: a surprise box early and one every 700 m after it (three at most), a key in
    /// about one run in four, and in an event week six of the week's tokens. Each sits in one lane at one metre; running
    /// through it (or the shawarma pull) takes it.
    public sealed class RunLoot
    {
        public const double Reach = .9, Behind = 1.6;
        public const int MaxBoxes = 3, KeyOneIn = 4, Tokens = 6;
        public const double BoxFirst = 160, BoxSpan = 300, BoxEvery = 700, KeyFirst = 420, KeySpan = 600, TokenFirst = 90, TokenEvery = 140;

        public readonly List<LootItem> Items = new List<LootItem>();
        public readonly List<LootItem> Got = new List<LootItem>();   // what the last Step took
        public int BoxesTaken, KeysTaken, TokensTaken;
        public bool HasKey { get { foreach (var i in Items) if (i.Kind == LootKind.Key) return true; return false; } }

        public static RunLoot Plan(uint seed, bool tokens)
        {
            var l = new RunLoot(); uint s = seed == 0 ? 1u : seed;
            for (int k = 0; k < 3; k++) MetaRng.Next(ref s);
            double first = BoxFirst + Math.Round(BoxSpan * MetaRng.U(MetaRng.Next(ref s)));
            for (int i = 0; i < MaxBoxes; i++)
                l.Items.Add(new LootItem { Kind = LootKind.Box, Metre = first + i * BoxEvery + Math.Round(60 * MetaRng.U(MetaRng.Next(ref s))), Lane = (int)(MetaRng.Next(ref s) % 3) });
            if (MetaRng.Next(ref s) % KeyOneIn == 0)
                l.Items.Add(new LootItem { Kind = LootKind.Key, Metre = KeyFirst + Math.Round(KeySpan * MetaRng.U(MetaRng.Next(ref s))), Lane = (int)(MetaRng.Next(ref s) % 3) });
            if (tokens)
                for (int i = 0; i < Tokens; i++)
                {
                    double m = TokenFirst + i * TokenEvery + Math.Round(30 * MetaRng.U(MetaRng.Next(ref s)));
                    foreach (var o in l.Items) if (o.Kind != LootKind.Token && Math.Abs(o.Metre - m) < 10) m = o.Metre + 14;   // never on top of a box or the key
                    l.Items.Add(new LootItem { Kind = LootKind.Token, Metre = m, Lane = (int)(MetaRng.Next(ref s) % 3) });
                }
            l.Items.Sort((a, b) => a.Metre.CompareTo(b.Metre));
            return l;
        }

        /// One frame: takes what the runner reached in its lane (any lane with the pull); what is passed is missed.
        public List<LootItem> Step(double distance, int lane, bool pull)
        {
            Got.Clear();
            foreach (var it in Items)
            {
                if (it.Taken || it.Missed || distance < it.Metre - Reach) continue;
                if (distance > it.Metre + Behind) { it.Missed = true; continue; }
                if (it.Lane != lane && !pull) continue;
                it.Taken = true; Got.Add(it);
                if (it.Kind == LootKind.Box) BoxesTaken++; else if (it.Kind == LootKind.Key) KeysTaken++; else TokensTaken++;
            }
            return Got;
        }
    }

    /// Gems a run earns by itself (besides boxes and chests): one for every 750 m, four at most.
    public static class RunGems
    {
        public const int Every = 750, Max = 4;
        public static int For(int metres) => Math.Max(0, Math.Min(Max, metres / Every));
    }

    /// What the meta features read from one finished run.
    public struct RunSummary
    {
        public int Metres, Coins, Score, Jumps, Dodges, Hits, NearMisses, BestCombo, Ticks;
        public bool Stage, Won;
        public static RunSummary From(EndlessDirector e, bool stage, bool won)
        {
            var r = new RunSummary { Stage = stage, Won = won };
            if (e == null) return r;
            r.Metres = e.DistanceMetres; r.Coins = e.Coins; r.Score = e.Score; r.Jumps = e.Runner.Jumps + e.Runner.DoubleJumps;
            r.Dodges = e.SlipperDodges; r.Hits = e.Hits; r.NearMisses = e.NearMisses; r.BestCombo = e.BestCombo; r.Ticks = e.Ticks;
            return r;
        }
    }

    /// The stats screen (#38): totals and bests over every run on this phone.
    public sealed class MetaStats
    {
        public const string Key = "momnext_meta_stats_v1";
        public long Metres, Coins, Jumps, Dodges, Hits, NearMisses;
        public int Runs, BestMetres, BestScore, BestDodges, BestCombo, StagesWon, Days, LastDay = -1, Boxes, Keys, Chests, Fridges;

        public void Add(RunSummary r, int today)
        {
            Runs++; Metres += Math.Max(0, r.Metres); Coins += Math.Max(0, r.Coins); Jumps += Math.Max(0, r.Jumps);
            Dodges += Math.Max(0, r.Dodges); Hits += Math.Max(0, r.Hits); NearMisses += Math.Max(0, r.NearMisses);
            BestMetres = Math.Max(BestMetres, r.Metres); BestScore = Math.Max(BestScore, r.Score);
            BestDodges = Math.Max(BestDodges, r.Dodges); BestCombo = Math.Max(BestCombo, r.BestCombo);
            if (r.Stage && r.Won) StagesWon++;
            if (today > LastDay) { Days++; LastDay = today; }
        }

        /// The rows of the stats screen: (text key, value), in order.
        public List<KeyValuePair<string, long>> Rows(int bestStreak)
        {
            return new List<KeyValuePair<string, long>>
            {
                new KeyValuePair<string, long>("me_st_runs", Runs), new KeyValuePair<string, long>("me_st_best", BestMetres),
                new KeyValuePair<string, long>("me_st_metres", Metres), new KeyValuePair<string, long>("me_st_score", BestScore),
                new KeyValuePair<string, long>("me_st_dodges", Dodges), new KeyValuePair<string, long>("me_st_bestdodges", BestDodges),
                new KeyValuePair<string, long>("me_st_coins", Coins), new KeyValuePair<string, long>("me_st_jumps", Jumps),
                new KeyValuePair<string, long>("me_st_near", NearMisses), new KeyValuePair<string, long>("me_st_hits", Hits),
                new KeyValuePair<string, long>("me_st_combo", BestCombo), new KeyValuePair<string, long>("me_st_stages", StagesWon),
                new KeyValuePair<string, long>("me_st_days", Days), new KeyValuePair<string, long>("me_st_streak", bestStreak),
                new KeyValuePair<string, long>("me_st_boxes", Boxes), new KeyValuePair<string, long>("me_st_keys", Keys),
                new KeyValuePair<string, long>("me_st_chests", Chests), new KeyValuePair<string, long>("me_st_fridge", Fridges),
            };
        }

        public string Serialize()
        {
            var sb = new StringBuilder("st1");
            void L(long v) => sb.Append(';').Append(v.ToString(CultureInfo.InvariantCulture));
            L(Metres); L(Coins); L(Jumps); L(Dodges); L(Hits); L(NearMisses);
            L(Runs); L(BestMetres); L(BestScore); L(BestDodges); L(BestCombo); L(StagesWon); L(Days); L(LastDay); L(Boxes); L(Keys); L(Chests); L(Fridges);
            return sb.ToString();
        }

        public static MetaStats Parse(string s)
        {
            var st = new MetaStats(); var p = (s ?? "").Split(';');
            if (p.Length != 19 || p[0] != "st1") return st;
            var v = new long[18];
            for (int i = 0; i < 18; i++)
                if (!long.TryParse(p[i + 1], NumberStyles.Integer, CultureInfo.InvariantCulture, out v[i]) || (v[i] < 0 && i != 13)) return new MetaStats();
            int I(long x) => (int)Math.Min(int.MaxValue, x);
            st.Metres = v[0]; st.Coins = v[1]; st.Jumps = v[2]; st.Dodges = v[3]; st.Hits = v[4]; st.NearMisses = v[5];
            st.Runs = I(v[6]); st.BestMetres = I(v[7]); st.BestScore = I(v[8]); st.BestDodges = I(v[9]); st.BestCombo = I(v[10]); st.StagesWon = I(v[11]);
            st.Days = I(v[12]); st.LastDay = (int)Math.Max(-1, Math.Min(int.MaxValue, v[13])); st.Boxes = I(v[14]); st.Keys = I(v[15]); st.Chests = I(v[16]); st.Fridges = I(v[17]);
            return st;
        }
    }

    /// The end screen's pull (#37): how far the record still is.
    public static class RecordGap
    {
        /// Metres left to the best distance; 0 when there is no record yet or this run reached it.
        public static int Left(int metres, int best) => best > 0 && metres < best ? best - metres : 0;
        /// Close enough for the "so close!" line: within a quarter of the record, or 60 m.
        public static bool Close(int metres, int best) { int l = Left(metres, best); return l > 0 && l <= Math.Max(60, best / 4); }
        /// The text key of the line, or null when there is nothing to say.
        public static string KeyFor(int metres, int best) => Left(metres, best) <= 0 ? null : Close(metres, best) ? "me_rec_close" : "me_rec_left";
    }

    /// «تحدّاني» (#49): the share text with the distance, the street's challenge code and the friend code.
    public static class BeatMe
    {
        public static string Text(Lang l, int metres, uint seed, string friendCode)
        {
            string street = seed != 0 ? ChallengeCode.Encode(seed) : "";
            return street.Length > 0
                ? UiText.Format("me_beat_text", l, metres, street, friendCode ?? "")
                : UiText.Format("me_beat_text_nocode", l, metres, friendCode ?? "");
        }
    }
}

namespace MomNext.Core
{
    /// Words for prizes and items, shared by the meta screens and the result lines.
    public static class MetaText
    {
        public static string ItemKey(string item) => item == MetaItems.Key ? "me_item_key" : "item_" + item;

        /// "300 coins + 2 gems + Magnet ×2", in the language.
        public static string Prize(Prize p, Lang l)
        {
            var parts = new List<string>();
            if (p.Coins > 0) parts.Add(UiText.Format("me_prize_coins", l, p.Coins.ToString("#,0", CultureInfo.InvariantCulture)));
            if (p.Gems > 0) parts.Add(UiText.Format("me_prize_gems", l, p.Gems));
            if (p.HasItem) { var n = UiText.Get(ItemKey(p.Item), l); parts.Add(p.Count > 1 ? UiText.Format("me_prize_items", l, n, p.Count) : n); }
            return string.Join(" + ", parts);
        }
    }
}
