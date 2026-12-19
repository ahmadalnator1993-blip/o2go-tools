// Round v4 heroes (Ahmad, 19 Dec): every kid is clearly different. Each hero has three honest bars (speed, jump, strength,
// 1 to 5) that really change the run, a personality line, the permanent ability of V3 (Heroes.cs) and a button power he can
// use once per run. Heroes grow from level 1 to 10 with cards earned by running; every level lifts the three bars a little
// and makes the button power last longer. The two classic kids are the plain starters: their bars are the lowest, so the
// first runs are a little harder and an upgrade is felt. Equal-rules runs (daily, challenge codes, others' ghosts) never
// apply a hero, so they stay exactly neutral.
// Also here: the hero key that a ghost records ("tala@3" = Tala at level 3), and the looks that never change play (Mom's
// slipper skins and the trail behind the kid).
using System;
using System.Collections.Generic;
using System.Globalization;

namespace MomNext.Core
{
    /// The once-per-run button power. Most reuse a street power (Powers.cs) for a few seconds; Dash and Chatter are their own.
    public enum HeroPower { None, Dash, Chatter, Grandma, Phone, Shawarma, Carpet, Backpack, Soap, Cat, Spring }

    public sealed class HeroProfile
    {
        public string Id; public int Speed, Jump, Strength; public HeroPower Power;
        public int Total => Speed + Jump + Strength;
    }

    public static class HeroKit
    {
        public const int MaxLevel = 10, MaxPips = 5;
        /// Every level above 1 adds this much to each of the three bars (level 10: +2.25 pips).
        public const float PipPerLevel = .25f;
        /// One hero card for every this many metres run with that hero.
        public const int CardStep = 200;
        public const float DashGap = 10f, ChatterTime = 2.5f;

        static HeroProfile P(string id, int s, int j, int st, HeroPower p) => new HeroProfile { Id = id, Speed = s, Jump = j, Strength = st, Power = p };

        /// Speed, jump, strength (1..5) and the button power of every hero. The classic kids are the plain 2/2/2 starters.
        static readonly HeroProfile[] Table =
        {
            P(HeroCatalog.ClassicBoy, 2, 2, 2, HeroPower.Dash),
            P("sami", 3, 2, 3, HeroPower.Shawarma),
            P("zaid", 5, 2, 2, HeroPower.Phone),
            P("laith", 2, 5, 3, HeroPower.Spring),
            P("karam", 4, 3, 2, HeroPower.Soap),
            P("fahd", 4, 3, 3, HeroPower.Carpet),
            P("omar", 2, 3, 5, HeroPower.Backpack),
            P("rami", 3, 3, 4, HeroPower.Grandma),
            P("yazan", 4, 4, 3, HeroPower.Chatter),
            P(HeroCatalog.ClassicGirl, 2, 2, 2, HeroPower.Dash),
            P("lulu", 2, 4, 2, HeroPower.Spring),
            P("noor", 3, 3, 3, HeroPower.Cat),
            P("salma", 3, 2, 4, HeroPower.Backpack),
            P("dana", 3, 3, 4, HeroPower.Soap),
            P("mira", 4, 2, 4, HeroPower.Chatter),
            P("jana", 5, 3, 2, HeroPower.Shawarma),
            P("tala", 3, 5, 3, HeroPower.Carpet),
        };

        static readonly HeroProfile Average = P("", 3, 3, 3, HeroPower.None);

        public static IReadOnlyList<HeroProfile> Profiles => Table;

        /// The hero's profile; a hero the table does not know (a data-only hero) is plainly average with no button power.
        public static HeroProfile Profile(string id)
        {
            if (!string.IsNullOrEmpty(id)) foreach (var p in Table) if (p.Id == id) return p;
            return Average;
        }

        public static int ClampLevel(int level) => Math.Max(1, Math.Min(MaxLevel, level));

        /// A bar's value at a level (1..5 at level 1, up to 7.25 at level 10).
        public static float Pips(int basePips, int level) => basePips + PipPerLevel * (ClampLevel(level) - 1);

        /// Speed: how fast he wins ground back from Mom (the gap's regain). 3 pips = the old classic pace.
        public static float RegainMul(float pips) => 1f + .06f * (pips - 3f);
        /// Jump: how high he jumps. Never below the old classic jump (so every bus, car and line stays in reach).
        public static float JumpMul(float pips) => 1f + .035f * Math.Max(0f, pips - 2f);
        /// Strength: how much of the gap a knock costs. 3 pips = the old classic knock.
        public static float KnockMul(float pips) => Math.Max(.65f, 1f - .07f * (pips - 3f));

        /// How long the button power lasts (seconds) at a level; 0 for the instant ones (Dash, and Backpack waits for a hit).
        public static float PowerSeconds(HeroPower p, int level)
        {
            float k = 1f + .07f * (ClampLevel(level) - 1);
            switch (p)
            {
                case HeroPower.Chatter: return ChatterTime * k;
                case HeroPower.Grandma: return 4f * k;
                case HeroPower.Phone: return 3f * k;
                case HeroPower.Shawarma: return 6f * k;
                case HeroPower.Carpet: return 3f * k;
                case HeroPower.Backpack: return Powers.Duration(PowerKind.Backpack);
                case HeroPower.Soap: return 5f * k;
                case HeroPower.Cat: return Powers.Duration(PowerKind.Cat);
                case HeroPower.Spring: return 6f * k;
            }
            return 0;
        }

        /// Metres of gap the Dash wins at once.
        public static float DashMetres(int level) => DashGap + (ClampLevel(level) - 1);

        /// The street power a button power runs as (None for Dash and Chatter).
        public static PowerKind AsStreetPower(HeroPower p)
        {
            switch (p)
            {
                case HeroPower.Grandma: return PowerKind.Grandma;
                case HeroPower.Phone: return PowerKind.Phone;
                case HeroPower.Shawarma: return PowerKind.Shawarma;
                case HeroPower.Carpet: return PowerKind.Carpet;
                case HeroPower.Backpack: return PowerKind.Backpack;
                case HeroPower.Soap: return PowerKind.Soap;
                case HeroPower.Cat: return PowerKind.Cat;
                case HeroPower.Spring: return PowerKind.Spring;
            }
            return PowerKind.None;
        }

        /// The icon each button power wears (Resources/UI/icon_*.png).
        public static string PowerIcon(HeroPower p)
        {
            switch (p)
            {
                case HeroPower.Dash: return "flame";
                case HeroPower.Chatter: return "chat";
                case HeroPower.Grandma: return "heart";
                case HeroPower.Phone: return "dad";
                case HeroPower.Shawarma: return "magnet";
                case HeroPower.Carpet: return "sparkle";
                case HeroPower.Backpack: return "shield";
                case HeroPower.Soap: return "hand";
                case HeroPower.Cat: return "cat";
                case HeroPower.Spring: return "arrow_up";
            }
            return "star";
        }

        // ---------- levels and cards ----------
        static readonly int[] Cards = { 0, 4, 8, 14, 22, 32, 45, 60, 80, 100 };
        static readonly int[] Coins = { 0, 100, 200, 350, 550, 800, 1100, 1500, 2000, 2600 };

        /// Cards needed to go from `level` to the next one (0 at the top).
        public static int CardsToNext(int level) => level >= MaxLevel || level < 1 ? 0 : Cards[level];
        /// Coins the level-up costs on top of the cards.
        public static int CoinsToNext(int level) => level >= MaxLevel || level < 1 ? 0 : Coins[level];

        /// Cards a run earns between two of its credited distances (one per CardStep metres).
        public static int CardsBetween(int metresBefore, int metresAfter)
            => Math.Max(0, Math.Max(0, metresAfter) / CardStep - Math.Max(0, metresBefore) / CardStep);

        // ---------- the hero key a ghost records ----------
        /// "tala" at level 1, "tala@3" above it, "" for none.
        public static string Key(string id, int level) => string.IsNullOrEmpty(id) ? "" : ClampLevel(level) <= 1 ? id : id + "@" + ClampLevel(level).ToString(CultureInfo.InvariantCulture);
        public static string IdOf(string key)
        {
            if (string.IsNullOrEmpty(key)) return key ?? "";
            int at = key.IndexOf('@');
            return at < 0 ? key : key.Substring(0, at);
        }
        public static int LevelOf(string key)
        {
            if (string.IsNullOrEmpty(key)) return 1;
            int at = key.IndexOf('@');
            return at < 0 || !int.TryParse(key.Substring(at + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out int l) ? 1 : ClampLevel(l);
        }
    }

    // ---------- looks that never change play: Mom's slipper and the kid's trail ----------
    public sealed class LookItem
    {
        public string Id; public int Price; public uint A, B;   // 0xRRGGBB; for a trail, start and end colours
        public LookItem(string id, int price, uint a, uint b) { Id = id; Price = price; A = a; B = b; }
    }

    public enum LookKind { Slipper, Trail }

    /// What Mom's slipper looks like and the trail behind the kid. Bought with run coins (confirmed first), never for money.
    public sealed class HeroLooks
    {
        public const int Version = 1;
        public static readonly LookItem[] Slippers =
        {
            new LookItem("classic", 0, 0x2EC4B6, 0xFFD23F),   // the turquoise slipper with the yellow strap
            new LookItem("rose", 250, 0xF472B6, 0xFFFFFF),
            new LookItem("leopard", 400, 0xD9A441, 0x3B2A1A),
            new LookItem("army", 450, 0x5B6B3A, 0x2E3520),
            new LookItem("gold", 900, 0xE8B930, 0x8A6A12),
            new LookItem("galaxy", 1200, 0x3B2A7A, 0x66E0FF),
        };
        public static readonly LookItem[] Trails =
        {
            new LookItem("none", 0, 0, 0),
            new LookItem("dust", 150, 0xE6D3B3, 0xB89B72),
            new LookItem("bubbles", 300, 0x9BE7FF, 0xFFFFFF),
            new LookItem("rainbow", 600, 0xFF4D6D, 0x4DD2FF),
            new LookItem("fire", 750, 0xFFB703, 0xFB5607),
            new LookItem("stars", 1000, 0xFFF3B0, 0xC77DFF),
        };

        public readonly HashSet<string> Owned = new HashSet<string> { "s:classic", "t:none" };
        public string Slipper = "classic", Trail = "none";

        public static LookItem[] Of(LookKind k) => k == LookKind.Slipper ? Slippers : Trails;
        public static LookItem Find(LookKind k, string id) => Array.Find(Of(k), x => x.Id == id);
        static string Tag(LookKind k, string id) => (k == LookKind.Slipper ? "s:" : "t:") + id;

        public bool Owns(LookKind k, string id) => Owned.Contains(Tag(k, id));
        public string Worn(LookKind k) => k == LookKind.Slipper ? Slipper : Trail;
        public LookItem Current(LookKind k) => Find(k, Worn(k)) ?? Of(k)[0];

        /// Coins only after the player confirmed, all or nothing.
        public BuyResult Buy(LookKind k, string id, EndlessProgress wallet, bool confirmed)
        {
            var it = Find(k, id);
            if (it == null) return BuyResult.Unknown;
            if (Owns(k, id)) return BuyResult.AlreadyOwned;
            if (!confirmed) return BuyResult.NotConfirmed;
            if (wallet == null || wallet.BankedCoins < it.Price) return BuyResult.NotEnough;
            wallet.BankedCoins -= it.Price; Owned.Add(Tag(k, id));
            return BuyResult.Ok;
        }

        public bool Wear(LookKind k, string id)
        {
            if (Find(k, id) == null || !Owns(k, id)) return false;
            if (k == LookKind.Slipper) Slipper = id; else Trail = id;
            return true;
        }

        public string Serialize()
        {
            var ids = new List<string>(Owned); ids.Sort(StringComparer.Ordinal);
            return string.Format(CultureInfo.InvariantCulture, "l{0};{1};{2};{3}", Version, Slipper, Trail, string.Join(",", ids));
        }

        /// Never throws: anything unreadable gives the starting looks.
        public static HeroLooks Parse(string s)
        {
            var l = new HeroLooks();
            if (string.IsNullOrEmpty(s)) return l;
            var p = s.Split(';');
            if (p.Length != 4 || p[0] != "l" + Version) return l;
            foreach (var tag in p[3].Split(','))
            {
                if (tag.Length < 3 || tag[1] != ':') continue;
                var k = tag[0] == 's' ? LookKind.Slipper : tag[0] == 't' ? LookKind.Trail : (LookKind)(-1);
                if ((int)k < 0 || Find(k, tag.Substring(2)) == null) continue;
                l.Owned.Add(tag);
            }
            l.Wear(LookKind.Slipper, p[1]); l.Wear(LookKind.Trail, p[2]);
            return l;
        }
    }
}
