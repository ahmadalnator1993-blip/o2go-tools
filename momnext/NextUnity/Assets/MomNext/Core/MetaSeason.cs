// The longer loops (round v4, META): the four-week Hara pass with a free and a paid track (#31; the paid track is the
// existing season_pass product, bought only through the game's store path), the weekly themed event with its tokens, a
// score multiplier and a hook the street can read (#32), the bronze / silver / gold league over the weekly street legends
// (#36), and the offline friends board: friends are added by code and their scores come from their codes (#35).
// Weeks are WeeklyLadder.WeekOf numbers (UTC Mondays). Everything is local: nothing is sent anywhere.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace MomNext.Core
{
    /// «باس الحارة»: 25 tiers over four weeks. XP comes from every finished run; each tier has a free prize and a paid one.
    public sealed class HaraPass
    {
        public const string Key = "momnext_meta_pass_v1";
        public const int Tiers = 25, XpPerTier = 120, Weeks = 4;
        public int Id = int.MinValue, Xp, FreeMask, PaidMask;

        public static int IdOf(int week) => MetaRng.FloorDiv(week, Weeks);
        public static int IdOf(DateTime utc) => IdOf(WeeklyLadder.WeekOf(utc));
        /// Whole days left in the pass (1 on its last day).
        public static int DaysLeft(DateTime utc)
        {
            int id = IdOf(utc);
            var end = new DateTime(2026, 1, 5, 0, 0, 0, DateTimeKind.Utc).AddDays(7.0 * Weeks * (id + 1));
            return Math.Max(1, (int)Math.Ceiling((end - utc).TotalDays));
        }

        public void Roll(int id) { if (id != Id) { Id = id; Xp = 0; FreeMask = PaidMask = 0; } }
        public int Tier => Math.Min(Tiers, Xp / XpPerTier);
        public float TierFraction => Tier >= Tiers ? 1f : (Xp % XpPerTier) / (float)XpPerTier;

        /// XP of one finished run: 15 for playing, a metre in six (200 at most), a coin in five (40 at most), 40 for a won stage.
        public static int RunXp(RunSummary r) => 15 + Math.Min(200, Math.Max(0, r.Metres) / 6) + Math.Min(40, Math.Max(0, r.Coins) / 5) + (r.Stage && r.Won ? 40 : 0);

        /// Adds XP; returns how many tiers it crossed.
        public int Add(int xp)
        {
            if (xp <= 0) return 0;
            int before = Tier; Xp = Math.Min(Tiers * XpPerTier, Xp + xp);
            return Tier - before;
        }

        /// The free track's prize at a tier (1..25).
        public static Prize FreeAt(int tier)
        {
            if (tier == Tiers) return new Prize(1000, 10, MetaItems.Key, 1);
            if (tier % 10 == 0) return Prize.Of(MetaItems.Key);
            if (tier % 5 == 0) return new Prize(0, 5);
            if (tier % 3 == 0) return Prize.Of(tier % 2 == 0 ? Stash.Shield : Stash.Magnet);
            return new Prize(60 + 20 * tier, 0);
        }

        /// The paid track's prize at a tier: about twice as rich, with keys and premium chests.
        public static Prize PaidAt(int tier)
        {
            if (tier == Tiers) return new Prize(3000, 40, MetaItems.Key, 3);
            if (tier % 5 == 0) return new Prize(0, 10, MetaItems.Key, 1);
            if (tier % 4 == 0) return Prize.Of(Stash.PremiumChest);
            if (tier % 3 == 0) return new Prize(0, 4);
            return new Prize(150 + 40 * tier, 0, tier % 2 == 0 ? Stash.RideTrial : null);
        }

        public bool Claimed(int tier, bool paid) => tier >= 1 && tier <= Tiers && ((paid ? PaidMask : FreeMask) & (1 << (tier - 1))) != 0;
        public bool CanClaim(int tier, bool paid, bool owned) => tier >= 1 && tier <= Tier && (!paid || owned) && !Claimed(tier, paid);

        public bool Claim(int tier, bool paid, bool owned, out Prize p)
        {
            p = default;
            if (!CanClaim(tier, paid, owned)) return false;
            if (paid) PaidMask |= 1 << (tier - 1); else FreeMask |= 1 << (tier - 1);
            p = paid ? PaidAt(tier) : FreeAt(tier);
            return true;
        }

        /// Prizes waiting to be claimed.
        public int Ready(bool owned) { int n = 0; for (int t = 1; t <= Tier; t++) { if (!Claimed(t, false)) n++; if (owned && !Claimed(t, true)) n++; } return n; }

        public string Serialize() => string.Format(CultureInfo.InvariantCulture, "a1;{0};{1};{2};{3}", Id, Xp, FreeMask, PaidMask);
        public static HaraPass Parse(string s)
        {
            var a = new HaraPass(); var p = (s ?? "").Split(';');
            if (p.Length != 5 || p[0] != "a1" || !MetaParse.Int(p[1], out var id)) return a;
            var v = MetaParse.Ints(p, 2, 3); if (v == null) return a;
            a.Id = id; a.Xp = Math.Min(Tiers * XpPerTier, v[0]); a.FreeMask = v[1]; a.PaidMask = v[2];
            return a;
        }
    }

    /// One week's theme: what the street adds (Flag), what token the run hides, how high the token multiplier goes and the
    /// three goals of its points with their prizes.
    public sealed class EventTheme
    {
        public string Id, Flag, Token; public float MaxMul;
        public string Key => "me_ev_" + Id;
        public string TokenKey => "me_tok_" + Token;
        public string SubKey => "me_ev_" + Id + "_sub";
    }

    /// The weekly themed event (#32): a new theme every Monday, the same on every phone. The street reads Has(flag) to add
    /// the week's special obstacles (the section generator owns that); the run hides the theme's tokens (RunLoot), each one
    /// raising the run's score multiplier by 0.1 up to the theme's top.
    public static class WeeklyEvent
    {
        public static readonly EventTheme[] Themes =
        {
            new EventTheme { Id = "cats", Flag = "cats", Token = "fish", MaxMul = 1.5f },
            new EventTheme { Id = "football", Flag = "balls", Token = "ball", MaxMul = 1.5f },
            new EventTheme { Id = "wedding", Flag = "wedding", Token = "rose", MaxMul = 1.6f },
            new EventTheme { Id = "rain", Flag = "rain", Token = "umbrella", MaxMul = 1.5f },
            new EventTheme { Id = "market", Flag = "carts", Token = "tomato", MaxMul = 1.5f },
            new EventTheme { Id = "kites", Flag = "kites", Token = "kite", MaxMul = 1.6f },
        };
        public static readonly int[] Goals = { 300, 900, 2000 };
        public static readonly Prize[] Prizes = { new Prize(300, 0), new Prize(0, 5, Stash.Magnet, 2), new Prize(800, 0, MetaItems.Key, 1) };

        /// Tests and captures fix the week here; null = this week.
        public static int? WeekOverride;
        public static int Week => WeekOverride ?? WeeklyLadder.ThisWeek();

        public static EventTheme For(int week) => Themes[((week % Themes.Length) + Themes.Length) % Themes.Length];
        public static EventTheme Current => For(Week);

        /// The street's hook: true while this week's theme adds that kind of thing ("cats", "balls", "wedding", "rain",
        /// "carts", "kites"). A street part can raise its own odds while it is true.
        public static bool Has(string flag) => !string.IsNullOrEmpty(flag) && Current.Flag == flag;
        /// Whole days left in the week's event (1 on Sunday), counted in UTC like WeeklyLadder.
        public static int DaysLeft(DateTime utc)
        {
            double d = (utc - new DateTime(2026, 1, 5, 0, 0, 0, DateTimeKind.Utc)).TotalDays;
            double into = d - Math.Floor(d / 7.0) * 7.0;
            return Math.Max(1, Math.Min(7, (int)Math.Ceiling(7.0 - into)));
        }
        /// The highest score multiplier this week's tokens can give.
        public static float MaxScoreMultiplier => Current.MaxMul;
        /// The run's score multiplier after `tokens` of the week's tokens.
        public static float Multiplier(int tokens, EventTheme t) => t == null ? 1f : Math.Min(t.MaxMul, 1f + .1f * Math.Max(0, tokens));
        /// Event points of a run: a point for every 10 m and 25 for each token, times the run's multiplier.
        public static int RunPoints(RunSummary r, int tokens, float mul) => (int)Math.Round((Math.Max(0, r.Metres) / 10 + 25 * Math.Max(0, tokens)) * Math.Max(1f, mul));
    }

    /// The event's points this week and which of its three prizes were paid.
    public sealed class EventProgress
    {
        public const string Key = "momnext_meta_event_v1";
        public int Week = int.MinValue, Points, Paid;

        public void Roll(int week) { if (week != Week) { Week = week; Points = 0; Paid = 0; } }

        /// Adds a run's points; returns the goals reached for the first time (their prizes are paid by the caller).
        public List<int> Add(int week, int points)
        {
            Roll(week);
            var got = new List<int>();
            Points += Math.Max(0, points);
            for (int i = 0; i < WeeklyEvent.Goals.Length; i++)
                if (Points >= WeeklyEvent.Goals[i] && (Paid & (1 << i)) == 0) { Paid |= 1 << i; got.Add(i); }
            return got;
        }

        public string Serialize() => string.Format(CultureInfo.InvariantCulture, "e1;{0};{1};{2}", Week, Points, Paid);
        public static EventProgress Parse(string s)
        {
            var e = new EventProgress(); var p = (s ?? "").Split(';');
            if (p.Length != 4 || p[0] != "e1" || !MetaParse.Int(p[1], out var w)) return e;
            var v = MetaParse.Ints(p, 2, 2); if (v == null) return e;
            e.Week = w; e.Points = v[0]; e.Paid = v[1] & 7;
            return e;
        }
    }

    public enum LeagueTier { Bronze, Silver, Gold }

    /// The league (#36) over the weekly street legends: at the end of each week played, the legends passed that week move
    /// him up a tier (bronze, silver, gold), keep him, or drop him one; and each tier pays its weekly prize. Higher tiers
    /// ask more: going up from bronze takes 5 of the 8, from silver 7; staying in silver takes 3, in gold 5.
    public sealed class League
    {
        public const string Key = "momnext_meta_league_v1";
        public LeagueTier Tier; public int Week = int.MinValue, Beaten, LastMove, LastWeek = int.MinValue, LastBeaten;

        public static int UpAt(LeagueTier t) => t == LeagueTier.Bronze ? 5 : t == LeagueTier.Silver ? 7 : int.MaxValue;
        public static int KeepAt(LeagueTier t) => t == LeagueTier.Bronze ? 0 : t == LeagueTier.Silver ? 3 : 5;
        public static string TierKey(LeagueTier t) => "me_lg_" + t.ToString().ToLowerInvariant();

        /// The prize a finished week pays: coins for each legend passed, more in higher tiers, and gems in silver and gold.
        public static Prize WeekPrize(LeagueTier t, int beaten)
        {
            if (beaten <= 0) return default;
            int k = 1 + (int)t;
            return new Prize((40 + 20 * beaten) * k, t == LeagueTier.Gold ? 6 : t == LeagueTier.Silver ? 2 : 0, beaten >= WeeklyLadder.Count && t == LeagueTier.Gold ? MetaItems.Key : null);
        }

        public static int MoveFor(LeagueTier t, int beaten) => beaten >= UpAt(t) ? 1 : beaten < KeepAt(t) ? -1 : 0;

        /// The ladder's count this week (after a run, or when the screen opens). When the week moved on, the week before is
        /// settled first: true then, with its prize and the move (+1 up, -1 down, 0 stay).
        public bool Observe(int week, int beatenThisWeek, out Prize prize, out int move)
        {
            prize = default; move = 0; bool settled = false;
            if (Week != int.MinValue && week > Week)
            {
                move = MoveFor(Tier, Beaten);
                prize = WeekPrize(Tier, Beaten);
                LastWeek = Week; LastBeaten = Beaten; LastMove = move;
                Tier = (LeagueTier)Math.Max(0, Math.Min(2, (int)Tier + move));
                Beaten = 0; settled = true;
            }
            if (Week == int.MinValue || week >= Week) { Week = week; Beaten = Math.Max(Beaten, Math.Max(0, Math.Min(WeeklyLadder.Count, beatenThisWeek))); }
            return settled;
        }

        public string Serialize() => string.Format(CultureInfo.InvariantCulture, "q1;{0};{1};{2};{3};{4};{5}", (int)Tier, Week, Beaten, LastMove, LastWeek, LastBeaten);
        public static League Parse(string s)
        {
            var l = new League(); var p = (s ?? "").Split(';');
            if (p.Length != 7 || p[0] != "q1") return l;
            if (!MetaParse.Int(p[1], out var t) || !MetaParse.Int(p[2], out var w) || !MetaParse.Int(p[3], out var b) || !MetaParse.Int(p[4], out var m)
                || !MetaParse.Int(p[5], out var lw) || !MetaParse.Int(p[6], out var lb)) return l;
            l.Tier = (LeagueTier)Math.Max(0, Math.Min(2, t)); l.Week = w; l.Beaten = Math.Max(0, Math.Min(WeeklyLadder.Count, b));
            l.LastMove = Math.Max(-1, Math.Min(1, m)); l.LastWeek = lw; l.LastBeaten = Math.Max(0, lb);
            return l;
        }
    }

    /// A friend code: "FR-" and 9 letters/digits (the challenge code's alphabet) holding a player number and a best distance,
    /// with a check letter. A friend reads his code to you, you type it in, and his score shows on your board.
    public static class FriendCode
    {
        const string A = "23456789ABCDEFGHJKLMNPQRSTUVWXYZ";
        public const int MaxId = (1 << 20) - 1, MaxMetres = (1 << 20) - 1;

        public static string Encode(int id, int metres)
        {
            id = Math.Max(1, Math.Min(MaxId, id)); metres = Math.Max(0, Math.Min(MaxMetres, metres));
            ulong v = ((ulong)(uint)id << 20) | (uint)metres;
            var sb = new StringBuilder("FR-");
            for (int i = 0; i < 8; i++) { sb.Append(A[(int)(v & 31)]); v >>= 5; }
            sb.Append(A[(int)(Check(id, metres) & 31)]);
            return sb.ToString();
        }

        public static bool TryDecode(string code, out int id, out int metres)
        {
            id = 0; metres = 0;
            if (string.IsNullOrWhiteSpace(code)) return false;
            var c = code.Trim().ToUpperInvariant().Replace(" ", "").Replace("-", "");
            if (c.StartsWith("FR", StringComparison.Ordinal)) c = c.Substring(2);
            if (c.Length != 9) return false;
            ulong v = 0;
            for (int i = 7; i >= 0; i--) { int k = A.IndexOf(c[i]); if (k < 0) return false; v = (v << 5) | (uint)k; }
            int ck = A.IndexOf(c[8]);
            int i0 = (int)(v >> 20), m0 = (int)(v & MaxMetres);
            if (ck < 0 || i0 <= 0 || i0 > MaxId || ck != (int)(Check(i0, m0) & 31)) return false;
            id = i0; metres = m0; return true;
        }

        static uint Check(int id, int metres) => MetaRng.Hash(id, metres, 0x4652);
    }

    public sealed class Friend { public int Id, Metres, Day; public string Name; }

    public enum FriendAdd { Added, Updated, Same, Bad, Self, Full, Lower }

    /// The friends board (#35, offline): up to 20 friends, each with the name typed when he was added and the distance his
    /// latest code carried. Ranked with the player's own best.
    public sealed class FriendBoard
    {
        public const string Key = "momnext_meta_friends_v1";
        public const int Max = 20, NameMax = 16;
        public int MyId;
        public readonly List<Friend> Friends = new List<Friend>();

        /// A player number for a new phone, from any seed (the time it was first asked for).
        public static int NewId(uint seed) { uint s = seed == 0 ? 1u : seed; MetaRng.Next(ref s); return 1 + (int)(MetaRng.Next(ref s) % (uint)(FriendCode.MaxId - 1)); }

        public static string CleanName(string n)
        {
            var sb = new StringBuilder();
            foreach (var ch in (n ?? "").Trim()) if (ch != ';' && ch != '|' && ch != ':' && ch != '\n' && ch != '\r' && ch != ',') sb.Append(ch);
            var s = sb.ToString().Trim();
            return s.Length > NameMax ? s.Substring(0, NameMax) : s;
        }

        public FriendAdd Add(string code, string name, int today)
        {
            if (!FriendCode.TryDecode(code, out int id, out int metres)) return FriendAdd.Bad;
            if (id == MyId) return FriendAdd.Self;
            foreach (var f in Friends)
                if (f.Id == id)
                {
                    var nm = CleanName(name); if (nm.Length > 0) f.Name = nm;
                    if (metres == f.Metres) return FriendAdd.Same;
                    if (metres < f.Metres) return FriendAdd.Lower;   // an older code never lowers his score
                    f.Metres = metres; f.Day = today; return FriendAdd.Updated;
                }
            if (Friends.Count >= Max) return FriendAdd.Full;
            var n = CleanName(name);
            Friends.Add(new Friend { Id = id, Metres = metres, Day = today, Name = n.Length > 0 ? n : "#" + (Friends.Count + 1) });
            return FriendAdd.Added;
        }

        public bool Remove(int id) => Friends.RemoveAll(f => f.Id == id) > 0;

        /// Everyone on the board, best first; the player's own row has Id == MyId and Name == null.
        public List<Friend> Ranked(int myBest)
        {
            var l = new List<Friend>(Friends) { new Friend { Id = MyId, Metres = Math.Max(0, myBest), Name = null } };
            l.Sort((a, b) => b.Metres != a.Metres ? b.Metres.CompareTo(a.Metres) : (a.Name == null ? -1 : b.Name == null ? 1 : string.CompareOrdinal(a.Name, b.Name)));
            return l;
        }

        /// The player's place on the board, 1 = top.
        public int Place(int myBest) { var r = Ranked(myBest); for (int i = 0; i < r.Count; i++) if (r[i].Name == null) return i + 1; return r.Count; }

        public string Serialize()
        {
            var sb = new StringBuilder("f1;").Append(MyId.ToString(CultureInfo.InvariantCulture)).Append(';');
            for (int i = 0; i < Friends.Count; i++)
            {
                var f = Friends[i]; if (i > 0) sb.Append('|');
                sb.Append(f.Id.ToString(CultureInfo.InvariantCulture)).Append(':').Append(f.Metres.ToString(CultureInfo.InvariantCulture))
                  .Append(':').Append(f.Day.ToString(CultureInfo.InvariantCulture)).Append(':').Append(CleanName(f.Name));
            }
            return sb.ToString();
        }

        public static FriendBoard Parse(string s)
        {
            var b = new FriendBoard();
            if (string.IsNullOrEmpty(s) || !s.StartsWith("f1;", StringComparison.Ordinal)) return b;
            var p = s.Split(new[] { ';' }, 3);
            if (p.Length < 3 || !MetaParse.Int(p[1], out var me) || me < 0 || me > FriendCode.MaxId) return b;
            b.MyId = me;
            if (p[2].Length == 0) return b;
            foreach (var e in p[2].Split('|'))
            {
                var f = e.Split(new[] { ':' }, 4);
                if (f.Length < 4 || !MetaParse.Int(f[0], out var id) || !MetaParse.Int(f[1], out var m) || !MetaParse.Int(f[2], out var d)) continue;
                if (id <= 0 || id == me || m < 0 || b.Friends.Count >= Max || b.Friends.Exists(x => x.Id == id)) continue;
                b.Friends.Add(new Friend { Id = id, Metres = m, Day = d, Name = CleanName(f[3]) });
            }
            return b;
        }
    }
}
