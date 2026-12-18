// The kid's outfits (Design/04-Roadmap.md step 1, "purchases, outfits"): colour sets bought with run coins and worn in both
// modes. Looks only: an outfit never changes speed, lanes, hit boxes or powers.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace MomNext.Core
{
    public sealed class Outfit
    {
        public string Id; public int Price; public uint Top, Bottom, Shoe;   // 0xRRGGBB
        public Outfit(string id, int price, uint top, uint bottom, uint shoe) { Id = id; Price = price; Top = top; Bottom = bottom; Shoe = shoe; }
    }

    public sealed class EventOutfit
    {
        public Season Season; public Outfit Look;
        public EventOutfit(Season s, Outfit look) { Season = s; Look = look; }
        public string Key => "outfit_" + Look.Id;
    }

    public sealed class Wardrobe
    {
        public const int Version = 1;
        public static readonly Outfit[] All =
        {
            new Outfit("classic", 0, 0, 0, 0),                        // 0 = the model's own colours
            new Outfit("school", 150, 0x8FB8DE, 0x5A5F66, 0x2B2B2B),
            new Outfit("football", 250, 0x2E9E4F, 0xF4F4F4, 0x1B1B1B),
            new Outfit("night", 400, 0x1F2A44, 0x13B5B1, 0xF5C542),
            new Outfit("golden", 800, 0xE8B930, 0x1C1C1C, 0xE8B930),
        };

        public readonly HashSet<string> Owned = new HashSet<string> { "classic" };
        public string Worn = "classic";

        /// The season outfits (deep study #19): each is its season's reward, and any time after (or during) it can be bought
        /// with run coins in the shop's events tab. Never for real money.
        public static readonly EventOutfit[] Events =
        {
            new EventOutfit(Season.Ramadan, new Outfit("ev_lantern", 600, 0x6A2C91, 0xF2C14E, 0x3B1F4F)),
            new EventOutfit(Season.Eid, new Outfit("ev_eid", 500, 0xFFFFFF, 0x2F6E4A, 0xC9A227)),
            new EventOutfit(Season.Winter, new Outfit("ev_scarf", 450, 0xB3262E, 0x2D3A5A, 0x5B3A29)),
            new EventOutfit(Season.SnowDay, new Outfit("ev_snow", 450, 0xEAF4FF, 0x6FA8DC, 0x2B4F7A)),
            new EventOutfit(Season.BackToSchool, new Outfit("ev_school", 400, 0x3C78D8, 0x444444, 0xD93D3D)),
            new EventOutfit(Season.Wedding, new Outfit("ev_wedding", 600, 0x1E1E1E, 0x1E1E1E, 0xC0C0C0)),
            new EventOutfit(Season.Summer, new Outfit("ev_beach", 450, 0xFF8C42, 0x3BB3C3, 0xF6D365)),
        };

        public static Outfit Find(string id) => Array.Find(All, o => o.Id == id) ?? Array.Find(Events, e => e.Look.Id == id)?.Look;
        public static EventOutfit EventFor(Season s) => Array.Find(Events, e => e.Season == s);
        public static bool IsEvent(string id) => Array.Exists(Events, e => e.Look.Id == id);

        /// A season's reward: the outfit given free (no coins). False when already owned or not a season outfit.
        public bool Grant(string id) { if (!IsEvent(id) || Owned.Contains(id)) return false; Owned.Add(id); return true; }
        public Outfit Current => Find(Worn) ?? All[0];

        public bool Buy(string id, EndlessProgress wallet)
        {
            var o = Find(id);
            if (o == null || Owned.Contains(id) || wallet.BankedCoins < o.Price) return false;
            wallet.BankedCoins -= o.Price; Owned.Add(id); return true;
        }

        public bool Wear(string id) { if (!Owned.Contains(id)) return false; Worn = id; return true; }

        public string Serialize()
        {
            var ids = new List<string>(Owned); ids.Sort(StringComparer.Ordinal);
            return string.Format(CultureInfo.InvariantCulture, "w{0};{1};{2}", Version, Worn, string.Join(",", ids));
        }

        public static Wardrobe Parse(string s)
        {
            var w = new Wardrobe();
            if (string.IsNullOrEmpty(s)) return w;
            var p = s.Split(';');
            if (p.Length != 3 || p[0] != "w" + Version) return w;
            foreach (var id in p[2].Split(',')) if (Find(id) != null) w.Owned.Add(id);
            if (w.Owned.Contains(p[1])) w.Worn = p[1];
            return w;
        }
    }
}
