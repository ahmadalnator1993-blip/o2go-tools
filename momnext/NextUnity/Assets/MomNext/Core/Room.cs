// The kid's bedroom (Design/04-Roadmap.md step 4): three affordable upgrades bought with coins earned in runs, trophies for
// distance, and a cat that moves in after ten runs. Saved as a versioned string; nothing here touches the device.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace MomNext.Core
{
    public sealed class RoomItem { public string Id; public int Price; public RoomItem(string id, int price) { Id = id; Price = price; } }

    public sealed class Room
    {
        public const int Version = 1;
        public static readonly RoomItem[] Shop = { new RoomItem("blanket", 120), new RoomItem("poster", 250), new RoomItem("starlamp", 400) };
        public static readonly int[] TrophyMetres = { 500, 1500, 3000 };
        public const int CatAfterRuns = 10;

        public readonly HashSet<string> Owned = new HashSet<string>();

        public static RoomItem Find(string id) => Array.Find(Shop, i => i.Id == id);

        /// Buys an upgrade with banked coins. False (and nothing spent) when it is unknown, already owned or too dear.
        public bool Buy(string id, EndlessProgress wallet)
        {
            var it = Find(id);
            if (it == null || Owned.Contains(id) || wallet.BankedCoins < it.Price) return false;
            wallet.BankedCoins -= it.Price; Owned.Add(id); return true;
        }

        public static int Trophies(EndlessProgress p) { int n = 0; foreach (var m in TrophyMetres) if (p.BestDistance >= m) n++; return n; }
        public static bool HasCat(EndlessProgress p) => p.Runs >= CatAfterRuns;

        public string Serialize()
        {
            var ids = new List<string>(Owned); ids.Sort(StringComparer.Ordinal);
            return string.Format(CultureInfo.InvariantCulture, "r{0};{1}", Version, string.Join(",", ids));
        }

        public static Room Parse(string s)
        {
            var r = new Room();
            if (string.IsNullOrEmpty(s) || !s.StartsWith("r", StringComparison.Ordinal)) return r;
            int semi = s.IndexOf(';'); if (semi < 0) return r;
            foreach (var id in s.Substring(semi + 1).Split(',')) if (Find(id) != null) r.Owned.Add(id);   // unknown ids from a newer save are ignored
            return r;
        }
    }
}
