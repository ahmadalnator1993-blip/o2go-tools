// Fix up the hara (idea 16): coins repair and decorate the neighbourhood, place by place, three levels each. Finishing
// every place of a street pays a prize (gems and a sticker) and opens the next street. Original places of an ordinary
// Arab neighbourhood, no real place names.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace MomNext.Core
{
    public sealed class HaraPlace
    {
        public string Id; public int Street; public string Icon;
        public float R, G, B;          // the building's paint
        public int[] Cost;             // coins for level 1, 2, 3
        public string Key => "hp_" + Id;
    }

    public static class HaraPlan
    {
        public const int Levels = 3, Streets = 3;
        public static readonly string[] StreetKeys = { "hs_0", "hs_1", "hs_2" };
        static readonly int[] Base = { 250, 600, 1200 };
        static readonly float[] StreetMul = { 1f, 1.6f, 2.4f };

        static HaraPlace P(string id, int street, string icon, float r, float g, float b)
        {
            var c = new int[Levels];
            for (int i = 0; i < Levels; i++) c[i] = (int)Math.Round(Base[i] * StreetMul[street] / 50.0) * 50;
            return new HaraPlace { Id = id, Street = street, Icon = icon, R = r, G = g, B = b, Cost = c };
        }

        public static readonly HaraPlace[] All =
        {
            // our street
            P("shop", 0, "cart", .35f, .7f, .95f), P("falafel", 0, "food", .95f, .65f, .3f), P("garden", 0, "heart", .4f, .8f, .45f),
            P("pitch", 0, "flag", .45f, .78f, .4f), P("teta_door", 0, "home", .7f, .55f, 1f), P("lamps", 0, "sparkle", 1f, .85f, .4f),
            // the market street
            P("bakery", 1, "food", .95f, .72f, .45f), P("juice", 1, "coin", 1f, .55f, .25f), P("barber", 1, "shirt", .95f, .5f, .55f),
            P("bus_stop", 1, "scooter", .5f, .7f, .9f), P("kaak_corner", 1, "star", .9f, .75f, .4f),
            // the hill
            P("stairs", 2, "arrow_up", .75f, .62f, .5f), P("roofs", 2, "home", .85f, .55f, .4f), P("water_tanks", 2, "globe", .4f, .72f, .95f),
            P("school", 2, "book", 1f, .8f, .35f), P("park", 2, "heart", .45f, .85f, .55f),
        };

        public static HaraPlace Find(string id) { foreach (var p in All) if (p.Id == id) return p; return null; }
        public static IEnumerable<HaraPlace> OnStreet(int s) { foreach (var p in All) if (p.Street == s) yield return p; }
        public static int StreetGems(int street) => 10 * (street + 1);
        public static int StreetSize(int street) { int n = 0; foreach (var p in All) if (p.Street == street) n++; return n; }
    }

    public enum FixResult { Fixed, StreetDone, Maxed, Locked, NoCoins, Unknown }

    public sealed class HaraState
    {
        readonly Dictionary<string, int> _lv = new Dictionary<string, int>();
        public int StreetsPaid;   // how many street prizes were paid (streets done in order)

        public int Level(string id) => _lv.TryGetValue(id, out int v) ? v : 0;
        public bool StreetDone(int s) { foreach (var p in HaraPlan.OnStreet(s)) if (Level(p.Id) < HaraPlan.Levels) return false; return true; }
        public bool Open(int s) => s == 0 || (s > 0 && s < HaraPlan.Streets && StreetDone(s - 1));
        public int Stars(int s) { int n = 0; foreach (var p in HaraPlan.OnStreet(s)) n += Level(p.Id); return n; }
        public int TotalLevels { get { int n = 0; foreach (var v in _lv.Values) n += v; return n; } }

        /// The coins the next level of a place costs, or -1 when it is at the top (or unknown).
        public int NextCost(string id)
        {
            var p = HaraPlan.Find(id); if (p == null) return -1;
            int l = Level(id);
            return l >= HaraPlan.Levels ? -1 : p.Cost[l];
        }

        /// Spends the coins and raises the place one level. StreetDone when this level finished its street (the caller pays
        /// HaraPlan.StreetGems and a sticker); coins are left untouched unless the result is Fixed or StreetDone.
        public FixResult Fix(string id, ref int coins)
        {
            var p = HaraPlan.Find(id);
            if (p == null) return FixResult.Unknown;
            if (!Open(p.Street)) return FixResult.Locked;
            int cost = NextCost(id);
            if (cost < 0) return FixResult.Maxed;
            if (coins < cost) return FixResult.NoCoins;
            coins -= cost; _lv[id] = Level(id) + 1;
            if (StreetDone(p.Street) && StreetsPaid == p.Street) { StreetsPaid++; return FixResult.StreetDone; }
            return FixResult.Fixed;
        }

        public string Serialize()
        {
            var sb = new StringBuilder("h1;");
            bool first = true;
            foreach (var p in HaraPlan.All)
            {
                int l = Level(p.Id); if (l <= 0) continue;
                if (!first) sb.Append(','); first = false;
                sb.Append(p.Id).Append('=').Append(l.ToString(CultureInfo.InvariantCulture));
            }
            sb.Append(';').Append(StreetsPaid.ToString(CultureInfo.InvariantCulture));
            return sb.ToString();
        }

        public static HaraState Parse(string s)
        {
            var h = new HaraState();
            if (string.IsNullOrEmpty(s) || !s.StartsWith("h1;", StringComparison.Ordinal)) return h;
            var p = s.Split(';');
            if (p.Length > 1 && p[1].Length > 0)
                foreach (var kv in p[1].Split(','))
                {
                    int eq = kv.IndexOf('=');
                    if (eq <= 0) continue;
                    var id = kv.Substring(0, eq);
                    if (HaraPlan.Find(id) != null && int.TryParse(kv.Substring(eq + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out int l))
                        h._lv[id] = Math.Max(0, Math.Min(HaraPlan.Levels, l));
                }
            if (p.Length > 2 && int.TryParse(p[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int sp)) h.StreetsPaid = Math.Max(0, Math.Min(HaraPlan.Streets, sp));
            return h;
        }
    }
}
