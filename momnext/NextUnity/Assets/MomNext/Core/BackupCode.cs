// Save safety without a live service (idea 35): cloud save would contact a server, which is not allowed, so the player
// copies one checksummed code that holds every progress key the game keeps in PlayerPrefs, and pastes it back on a new
// phone (or after clearing the app). Purchases are NOT in the code: "restore purchases" brings those back from the store.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace MomNext.Core
{
    /// Small byte packing shared by the backup code and the ghost code: unsigned varints, a 32-bit FNV-1a check and a
    /// URL-safe base64 with no padding (survives chat apps, which break '+', '/' and '=').
    public static class Pack
    {
        public static void Var(List<byte> o, ulong v)
        {
            while (v >= 0x80) { o.Add((byte)(v | 0x80)); v >>= 7; }
            o.Add((byte)v);
        }

        public static bool ReadVar(byte[] b, ref int i, out ulong v)
        {
            v = 0; int shift = 0;
            while (i < b.Length && shift < 64)
            {
                byte x = b[i++];
                v |= (ulong)(x & 0x7F) << shift;
                if ((x & 0x80) == 0) return true;
                shift += 7;
            }
            return false;
        }

        public static uint Fnv(byte[] b, int count)
        {
            uint h = 2166136261u;
            for (int i = 0; i < count; i++) { h ^= b[i]; h *= 16777619u; }
            return h;
        }

        public static void Check(List<byte> o)
        {
            uint h = Fnv(o.ToArray(), o.Count);
            for (int k = 0; k < 4; k++) o.Add((byte)(h >> (8 * k)));
        }

        /// The payload without its 4 check bytes, or null when the check fails.
        public static byte[] Unchecked(byte[] b)
        {
            if (b == null || b.Length < 5) return null;
            int n = b.Length - 4;
            uint h = Fnv(b, n), got = 0;
            for (int k = 0; k < 4; k++) got |= (uint)b[n + k] << (8 * k);
            if (h != got) return null;
            var p = new byte[n]; Array.Copy(b, p, n); return p;
        }

        public static string B64(byte[] b) => Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        public static byte[] FromB64(string s)
        {
            if (string.IsNullOrEmpty(s)) return null;
            var sb = new StringBuilder(s.Length + 3);
            foreach (char c in s)
            {
                if (c == '-') sb.Append('+'); else if (c == '_') sb.Append('/');
                else if ((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '+' || c == '/') sb.Append(c);
                else if (char.IsWhiteSpace(c)) continue;   // a code pasted with line breaks still reads
                else return null;
            }
            while (sb.Length % 4 != 0) sb.Append('=');
            try { return Convert.FromBase64String(sb.ToString()); } catch (FormatException) { return null; }
        }

        public static void Str(List<byte> o, string s)
        {
            var b = Encoding.UTF8.GetBytes(s ?? "");
            Var(o, (ulong)b.Length); o.AddRange(b);
        }

        public static bool ReadStr(byte[] b, ref int i, out string s)
        {
            s = null;
            if (!ReadVar(b, ref i, out ulong n) || n > (ulong)(b.Length - i)) return false;
            s = Encoding.UTF8.GetString(b, i, (int)n); i += (int)n; return true;
        }
    }

    public enum SaveKind { Int, Float, Text }

    public struct SaveEntry
    {
        public string Key; public SaveKind Kind; public string Value;   // Value: invariant-culture text of the int/float
        public SaveEntry(string key, SaveKind kind, string value) { Key = key; Kind = kind; Value = value; }
    }

    /// Every progress key the game keeps, with its PlayerPrefs type (PlayerPrefs cannot list its keys). Keys a new feature
    /// adds go here too, or they are left out of the backup. Purchases, ad pacing and test switches are left out on purpose.
    public static class SaveKeys
    {
        public static readonly (string Key, SaveKind Kind)[] Fixed =
        {
            ("momnext_endless_v1", SaveKind.Text), ("momnext_best", SaveKind.Int), ("momnext_chase_best", SaveKind.Float),
            ("momnext_tutorial", SaveKind.Int), ("momnext_lang", SaveKind.Int), ("momnext_lang_chosen", SaveKind.Int),
            ("momnext_music", SaveKind.Int), ("momnext_sfx", SaveKind.Int), ("momnext_vibe", SaveKind.Int), ("momnext_quality", SaveKind.Int),
            ("momnext_heroes", SaveKind.Text), ("momnext_play_girl", SaveKind.Int),
            ("momnext_campaign_v1", SaveKind.Text), ("momnext_goals_v1", SaveKind.Text), ("momnext_stash_v1", SaveKind.Text), ("momnext_garage_v1", SaveKind.Text),
            ("momnext_missions_v1", SaveKind.Text), ("momnext_room_v1", SaveKind.Text), ("momnext_wardrobe_v1", SaveKind.Text),
            ("momnext_daily_gift", SaveKind.Text), ("momnext_daily_extra_day", SaveKind.Int), ("momnext_wheel", SaveKind.Text),
            ("momnext_chest", SaveKind.Text), ("momnext_gems_ad", SaveKind.Text), ("momnext_endbag", SaveKind.Text),
            ("momnext.ladder", SaveKind.Text), ("momnext.timedgift", SaveKind.Text),
            ("momnext_map_seen", SaveKind.Int), ("momnext_map_seen_hard", SaveKind.Int), ("momnext_pet", SaveKind.Text),
            // the album's own (Stickers.cs, Trophies.cs, WordHunt.cs, Hara.cs, settings)
            (AlbumKeys.Stickers, SaveKind.Text), (AlbumKeys.Trophies, SaveKind.Text), (AlbumKeys.Word, SaveKind.Text), (AlbumKeys.Hara, SaveKind.Text),
            ("momnext_sweets_v1", SaveKind.Text), ("momnext_challenge_v1", SaveKind.Text), ("momnext_play_stage_boost", SaveKind.Int),
            (AlbumKeys.Ghost, SaveKind.Text), (AlbumKeys.MusicVolume, SaveKind.Float), (AlbumKeys.SfxVolume, SaveKind.Float), (AlbumKeys.Theme, SaveKind.Int),
            // the meta features (Meta.cs, MetaDaily.cs, MetaSeason.cs)
            (MetaBag.Key, SaveKind.Text), (MetaStats.Key, SaveKind.Text), (DailyShop.Key, SaveKind.Text), (BigDaily.Key, SaveKind.Text), (PlayStreak.Key, SaveKind.Text),
            (Fridge.Key, SaveKind.Text), (StorySteps.Key, SaveKind.Text), (HaraPass.Key, SaveKind.Text), (EventProgress.Key, SaveKind.Text), (League.Key, SaveKind.Text),
            (FriendBoard.Key, SaveKind.Text),
        };

        /// Keys that are never in a code (nor taken from one), even if a code names them: what the store and the ad pacing own.
        public static readonly string[] Never = { "momnext_no_ads", "momnext_season_pass", "momnext_store_grants", "momnext.adpacer", "momnext_test_services", "momnext_heroes_bak", "momnext_heroes_tmp" };

        static readonly string[] UnlockDoors = { "Goals", "Super", "Wheel", "Garage", "Legends", "Album", "Hara", "MetaHub" };

        /// The fixed keys plus the families with known suffixes (upgrades, pets, seasons of this year and last, the menu's doors).
        public static List<(string Key, SaveKind Kind)> All(DateTime now)
        {
            var l = new List<(string, SaveKind)>(Fixed);
            foreach (var u in Upgrades.Ids) l.Add((Upgrades.KeyPrefix + u, SaveKind.Int));
            foreach (var p in new[] { "cat", "dog" }) l.Add((Cast.PetOwnedKeyPrefix + p, SaveKind.Int));
            foreach (Season s in Enum.GetValues(typeof(Season)))
            {
                if (s == Season.None) continue;
                for (int y = now.Year - 1; y <= now.Year; y++)
                    l.Add(("momnext_season_" + s.ToString().ToLowerInvariant() + "_" + y.ToString(CultureInfo.InvariantCulture), SaveKind.Text));
            }
            foreach (var d in UnlockDoors) l.Add(("momnext.unlock." + d, SaveKind.Int));
            return l;
        }

        /// A key a code may write: one of All, or a season key of any year, never one of Never.
        public static bool Allowed(string key, SaveKind kind, DateTime now)
        {
            if (string.IsNullOrEmpty(key) || Array.IndexOf(Never, key) >= 0) return false;
            foreach (var k in All(now)) if (k.Key == key) return k.Kind == kind;
            return kind == SaveKind.Text && key.StartsWith("momnext_season_", StringComparison.Ordinal) && key.Length < 48;
        }
    }

    /// The backup code: "MOMSAVE1-" then base64 of (version, entry count, entries, check). Reading it checks the check,
    /// the version, every key against SaveKeys.Allowed and every number, so a broken or edited code changes nothing.
    public static class BackupCode
    {
        public const string Prefix = "MOMSAVE1-";
        const byte Version = 1;

        public static string Export(IEnumerable<SaveEntry> entries)
        {
            var o = new List<byte> { Version };
            var list = new List<SaveEntry>(entries);
            Pack.Var(o, (ulong)list.Count);
            foreach (var e in list)
            {
                Pack.Str(o, e.Key);
                o.Add((byte)e.Kind);
                Pack.Str(o, e.Value);
            }
            Pack.Check(o);
            return Prefix + Pack.B64(o.ToArray());
        }

        public static bool TryImport(string code, DateTime now, out List<SaveEntry> entries)
        {
            entries = null;
            if (string.IsNullOrWhiteSpace(code)) return false;
            var c = code.Trim();
            if (!c.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase)) return false;
            var b = Pack.Unchecked(Pack.FromB64(c.Substring(Prefix.Length)));
            if (b == null || b.Length < 2 || b[0] != Version) return false;
            int i = 1;
            if (!Pack.ReadVar(b, ref i, out ulong n) || n > 2000) return false;
            var got = new List<SaveEntry>();
            for (ulong k = 0; k < n; k++)
            {
                if (!Pack.ReadStr(b, ref i, out var key) || i >= b.Length) return false;
                var kind = (SaveKind)b[i++];
                if (kind != SaveKind.Int && kind != SaveKind.Float && kind != SaveKind.Text) return false;
                if (!Pack.ReadStr(b, ref i, out var val)) return false;
                if (!SaveKeys.Allowed(key, kind, now)) return false;
                if (kind == SaveKind.Int && !int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out _)) return false;
                if (kind == SaveKind.Float && !float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out _)) return false;
                got.Add(new SaveEntry(key, kind, val));
            }
            if (i != b.Length) return false;
            entries = got; return true;
        }
    }
}
