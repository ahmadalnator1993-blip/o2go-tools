// «أرضيات الشارع» (street floors): six looks for the endless road, cosmetic only (they never change the street plan). The old
// stone is free and owned from the start; the others are bought with run coins, or one comes free each time Teta glues the
// basil pot back together (Shards.cs). The runtime paints the road and the kerb at the start of a run (HaraGame.Shards.cs).
using System;
using System.Collections.Generic;
using System.Globalization;

namespace MomNext.Core
{
    /// What is drawn on top of the tinted road.
    public enum FloorPattern { Stone, Tiles, Brick, Lanes, Carpet, Lights }

    public sealed class FloorDef
    {
        public string Id, NameKey, DescKey;
        /// Run coins to buy it (0: free).
        public int Price;
        /// 0xRRGGBB: the road's tint (white keeps the stone texture as it is), the kerb, and the pattern's marks.
        public uint Road, Kerb, Mark;
        public FloorPattern Pattern;
        /// The marks glow (the festival lights at night).
        public bool Glow;
    }

    public static class StreetFloors
    {
        public const string Free = "stone";

        public static readonly FloorDef[] All =
        {
            new FloorDef { Id = "stone", NameKey = "fl_stone", DescKey = "fl_stone_d", Price = 0, Road = 0xFFFFFF, Kerb = 0xC9B593, Mark = 0xFFFFFF, Pattern = FloorPattern.Stone },
            new FloorDef { Id = "tiles", NameKey = "fl_tiles", DescKey = "fl_tiles_d", Price = 900, Road = 0xA9C8EE, Kerb = 0xF2F2EC, Mark = 0x2F63B8, Pattern = FloorPattern.Tiles },
            new FloorDef { Id = "brick", NameKey = "fl_brick", DescKey = "fl_brick_d", Price = 1200, Road = 0xE09A7E, Kerb = 0x8E4A33, Mark = 0x7A2E1E, Pattern = FloorPattern.Brick },
            new FloorDef { Id = "lanes", NameKey = "fl_lanes", DescKey = "fl_lanes_d", Price = 1500, Road = 0x8E8A86, Kerb = 0xF4D23C, Mark = 0xFFFFFF, Pattern = FloorPattern.Lanes },
            new FloorDef { Id = "carpet", NameKey = "fl_carpet", DescKey = "fl_carpet_d", Price = 2400, Road = 0xF0D9B0, Kerb = 0xD9A93A, Mark = 0xB3202A, Pattern = FloorPattern.Carpet },
            new FloorDef { Id = "lights", NameKey = "fl_lights", DescKey = "fl_lights_d", Price = 3000, Road = 0x6E6A8C, Kerb = 0x3B3550, Mark = 0xFFC94A, Pattern = FloorPattern.Lights, Glow = true },
        };

        public static FloorDef Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var f in All) if (f.Id == id) return f;
            return null;
        }

        public static FloorDef Default => All[0];
    }

    /// The floors a player owns and the one laid on the street. A new or broken save owns the stone and has it on.
    public sealed class FloorCloset
    {
        public const string Key = "momnext_floors";
        public const int Version = 1;
        public readonly HashSet<string> Owned = new HashSet<string> { StreetFloors.Free };
        public string On = StreetFloors.Free;

        public FloorDef Equipped => StreetFloors.Find(On) ?? StreetFloors.Default;
        public bool Owns(string id) => id != null && Owned.Contains(id);

        /// The coins it costs, or -1 when it can't be bought (unknown, or owned already).
        public int PriceOf(string id)
        {
            var f = StreetFloors.Find(id);
            return f == null || Owns(id) ? -1 : f.Price;
        }

        public bool CanBuy(string id, int coins) { int p = PriceOf(id); return p >= 0 && coins >= p; }

        /// Buys it out of the coins (ref) when they are enough; nothing changes otherwise. The bought floor is laid at once.
        public bool Buy(string id, ref int coins)
        {
            if (!CanBuy(id, coins)) return false;
            coins -= PriceOf(id);
            Owned.Add(id); On = id;
            return true;
        }

        /// Gives a floor for nothing (a glued pot). False when unknown or owned already.
        public bool Grant(string id)
        {
            if (StreetFloors.Find(id) == null || Owns(id)) return false;
            Owned.Add(id);
            return true;
        }

        /// Lays an owned floor on the street.
        public bool Equip(string id)
        {
            if (!Owns(id) || StreetFloors.Find(id) == null) return false;
            On = id;
            return true;
        }

        /// The next floor a glued pot gives: the first one in the list not owned yet, or null when all are owned.
        public string NextLocked()
        {
            foreach (var f in StreetFloors.All) if (!Owns(f.Id)) return f.Id;
            return null;
        }

        /// A glued pot: the next locked floor is given and laid on the street. Null when all are owned (the caller pays
        /// ShardRules.PotCoins then).
        public string UnlockNext()
        {
            var id = NextLocked();
            if (id == null) return null;
            Grant(id); On = id;
            return id;
        }

        public string Serialize()
        {
            var ids = new List<string>();
            foreach (var f in StreetFloors.All) if (Owns(f.Id)) ids.Add(f.Id);   // the list's order, so the string is stable
            return string.Format(CultureInfo.InvariantCulture, "v{0};own={1};on={2}", Version, string.Join(",", ids), On);
        }

        public static FloorCloset Parse(string s)
        {
            var c = new FloorCloset();
            if (string.IsNullOrEmpty(s)) return c;
            string on = null;
            foreach (var part in s.Split(';'))
            {
                int eq = part.IndexOf('=');
                if (eq <= 0) continue;
                string k = part.Substring(0, eq), v = part.Substring(eq + 1);
                if (k == "own") foreach (var id in v.Split(',')) { if (StreetFloors.Find(id) != null) c.Owned.Add(id); }
                else if (k == "on") on = v;
            }
            if (on != null && c.Owns(on)) c.On = on;
            return c;
        }
    }
}
