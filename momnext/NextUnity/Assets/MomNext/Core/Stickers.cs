// The sticker album (idea 41): 36 original stickers of the neighbourhood, four pages of nine (the family, the street,
// moments of the run, the hara). A run may drop a sticker (more often for a good run), the word hunt and the hara give
// them as gifts, a duplicate turns straight into coins, and a full page pays a bonus once. Picks lean towards stickers
// the player does not have yet, so the last few never take forever (the pain of duplicates the study warns about).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace MomNext.Core
{
    /// The PlayerPrefs keys of the album's features (all strings but the three settings).
    public static class AlbumKeys
    {
        public const string Stickers = "momnext_album_stickers", Trophies = "momnext_album_trophies", Word = "momnext_album_word",
            Hara = "momnext_album_hara", Ghost = "momnext_album_ghost", Sibling = "momnext_album_sibling",
            MusicVolume = "momnext_music_vol", SfxVolume = "momnext_sfx_vol", Theme = "momnext_music_theme";
    }

    public enum StickerRarity { Common, Rare, Epic }

    public sealed class StickerDef
    {
        public string Id; public int Page; public StickerRarity Rarity; public string Icon;
        public float R, G, B;   // the card's colour
        public string Key => "st_" + Id;
    }

    public static class StickerBook
    {
        public const int Pages = 4, PerPage = 9, PageBonus = 250;
        public static readonly string[] PageKeys = { "stp_family", "stp_street", "stp_moments", "stp_hara" };

        static StickerDef D(string id, int page, StickerRarity r, string icon, float cr, float cg, float cb)
            => new StickerDef { Id = id, Page = page, Rarity = r, Icon = icon, R = cr, G = cg, B = cb };
        const StickerRarity C = StickerRarity.Common, R = StickerRarity.Rare, E = StickerRarity.Epic;

        public static readonly StickerDef[] All =
        {
            // the family
            D("mom_slipper", 0, C, "shoe", 1f, .55f, .6f), D("mom_phone", 0, C, "chat", 1f, .7f, .4f), D("mom_kitchen", 0, C, "food", 1f, .8f, .35f),
            D("teta_door", 0, C, "home", .7f, .55f, 1f), D("dad_paper", 0, C, "dad", .45f, .7f, 1f), D("teta_coffee", 0, R, "heart", .85f, .5f, .35f),
            D("sister_tattle", 0, R, "chat", 1f, .45f, .75f), D("uncle_horn", 0, R, "scooter", .4f, .8f, .55f), D("mom_wins", 0, E, "crown", 1f, .8f, .2f),
            // the street
            D("falafel_man", 1, C, "food", .95f, .65f, .3f), D("kaak_cart", 1, C, "food", .9f, .75f, .45f), D("street_cat", 1, C, "cat", .7f, .7f, .75f),
            D("corner_shop", 1, C, "cart", .4f, .75f, .95f), D("pigeons", 1, C, "sparkle", .6f, .65f, .8f), D("bus_roof", 1, R, "arrow_up", 1f, .6f, .25f),
            D("balloon_man", 1, R, "gift", 1f, .4f, .5f), D("juice_stall", 1, R, "coin", 1f, .55f, .2f), D("football_kids", 1, E, "star", .4f, .85f, .4f),
            // moments of the run
            D("slipper_dodge", 2, C, "shoe", .55f, .8f, 1f), D("laundry_line", 2, C, "shirt", .5f, .85f, .85f), D("puddle_slip", 2, C, "sparkle", .45f, .65f, 1f),
            D("rain_run", 2, C, "globe", .5f, .6f, .85f), D("roof_jump", 2, C, "arrow_up", .95f, .6f, .45f), D("near_miss", 2, R, "flame", 1f, .45f, .3f),
            D("wedding_zaffeh", 2, R, "music", .9f, .5f, 1f), D("caught", 2, R, "hand", 1f, .4f, .4f), D("new_best", 2, E, "trophy", 1f, .78f, .25f),
            // the hara
            D("lamp", 3, C, "sparkle", 1f, .9f, .5f), D("garden", 3, C, "heart", .45f, .85f, .45f), D("pitch", 3, C, "flag", .4f, .8f, .5f),
            D("bakery", 3, C, "food", .95f, .7f, .45f), D("stairs", 3, C, "arrow_up", .75f, .65f, .55f), D("water_tank", 3, R, "globe", .45f, .75f, .95f),
            D("dish_row", 3, R, "tv", .7f, .7f, .8f), D("barber", 3, R, "shirt", .95f, .55f, .55f), D("mom_hug", 3, E, "heart", 1f, .5f, .65f),
        };

        public static StickerDef Find(string id) { foreach (var s in All) if (s.Id == id) return s; return null; }

        public static IEnumerable<StickerDef> OnPage(int page) { foreach (var s in All) if (s.Page == page) yield return s; }

        /// Coins for a sticker the player already has.
        public static int DupCoins(StickerRarity r) => r == StickerRarity.Epic ? 100 : r == StickerRarity.Rare ? 40 : 15;
    }

    /// What one sticker did: new or a duplicate (paid in coins), and whether it finished its page (bonus paid once).
    public struct StickerGain
    {
        public StickerDef Def; public bool New; public int Coins; public int PageBonus;
    }

    public sealed class StickerAlbum
    {
        readonly HashSet<string> _have = new HashSet<string>();
        int _pagesPaid;   // bit per page whose bonus was paid
        public int Duplicates;   // lifetime, for the album's header

        public bool Has(string id) => _have.Contains(id);
        public int Count => _have.Count;
        public int OnPage(int page) { int n = 0; foreach (var s in StickerBook.OnPage(page)) if (_have.Contains(s.Id)) n++; return n; }
        public bool PageDone(int page) => OnPage(page) == StickerBook.PerPage;

        public StickerGain Add(StickerDef d)
        {
            var g = new StickerGain { Def = d };
            if (d == null) return g;
            if (!_have.Add(d.Id)) { Duplicates++; g.Coins = StickerBook.DupCoins(d.Rarity); return g; }
            g.New = true;
            int bit = 1 << d.Page;
            if (PageDone(d.Page) && (_pagesPaid & bit) == 0) { _pagesPaid |= bit; g.PageBonus = StickerBook.PageBonus; }
            return g;
        }

        public string Serialize()
        {
            var sb = new StringBuilder("s1;");
            bool first = true;
            foreach (var s in StickerBook.All) if (_have.Contains(s.Id)) { if (!first) sb.Append(','); sb.Append(s.Id); first = false; }
            sb.Append(';').Append(_pagesPaid.ToString(CultureInfo.InvariantCulture)).Append(';').Append(Duplicates.ToString(CultureInfo.InvariantCulture));
            return sb.ToString();
        }

        public static StickerAlbum Parse(string s)
        {
            var a = new StickerAlbum();
            if (string.IsNullOrEmpty(s) || !s.StartsWith("s1;", StringComparison.Ordinal)) return a;
            var p = s.Split(';');
            if (p.Length > 1 && p[1].Length > 0) foreach (var id in p[1].Split(',')) if (StickerBook.Find(id) != null) a._have.Add(id);
            if (p.Length > 2 && int.TryParse(p[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int pp)) a._pagesPaid = pp & 0xF;
            if (p.Length > 3 && int.TryParse(p[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out int d) && d >= 0) a.Duplicates = d;
            return a;
        }
    }

    /// The drop rules. Rolls take a System.Random so a test can fix the seed.
    public static class StickerDrop
    {
        /// Chance that a run drops a sticker: 30%, +20% from 500 m, +20% more from 1000 m, +25% for a stage won.
        public static double Chance(int metres, bool stageWon)
            => Math.Min(1.0, .30 + (metres >= 500 ? .20 : 0) + (metres >= 1000 ? .20 : 0) + (stageWon ? .25 : 0));

        /// How many stickers a run gives: 0 or 1 by Chance, and one more for a new best of at least 300 m or a 1500 m run.
        public static int Count(Random rng, int metres, bool newBest, bool stageWon)
        {
            int n = rng.NextDouble() < Chance(metres, stageWon) ? 1 : 0;
            if ((newBest && metres >= 300) || metres >= 1500) n++;
            return n;
        }

        /// Rarity 70 / 25 / 5, then a sticker of that rarity: one the player lacks two times in three, when there is one.
        public static StickerDef Pick(Random rng, StickerAlbum album)
        {
            double r = rng.NextDouble();
            var rar = r < .05 ? StickerRarity.Epic : r < .30 ? StickerRarity.Rare : StickerRarity.Common;
            var pool = new List<StickerDef>(); var missing = new List<StickerDef>();
            foreach (var s in StickerBook.All) if (s.Rarity == rar) { pool.Add(s); if (album == null || !album.Has(s.Id)) missing.Add(s); }
            bool preferNew = missing.Count > 0 && rng.NextDouble() < 2.0 / 3.0;
            var from = preferNew ? missing : pool;
            return from[rng.Next(from.Count)];
        }

        /// The run's stickers, added to the album.
        public static List<StickerGain> ForRun(Random rng, StickerAlbum album, int metres, bool newBest, bool stageWon)
        {
            var got = new List<StickerGain>();
            int n = Count(rng, metres, newBest, stageWon);
            for (int i = 0; i < n; i++) got.Add(album.Add(Pick(rng, album)));
            return got;
        }
    }
}
