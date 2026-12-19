// The sibling race (idea 43, pass-and-play) and the friend's ghost code (idea 20), both offline. Siblings run the same
// seeded street one after the other on one phone; the result names the winner. A ghost code is a run of a seeded street
// (daily route or challenge code) packed into one short text a friend can paste to race it; nothing goes over a network.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace MomNext.Core
{
    public sealed class SiblingRace
    {
        public const int Players = 2;
        public uint Seed; public int Turn;                 // 0 = not started, 1..Players = whose run is next, Players + 1 = done
        public readonly int[] Metres = new int[Players], Coins = new int[Players], Score = new int[Players];

        public bool Active => Turn >= 1 && Turn <= Players;
        public bool Done => Turn > Players;

        public static SiblingRace Begin(uint seed) => new SiblingRace { Seed = seed == 0 ? 1u : seed, Turn = 1 };

        /// The run of the player whose turn it is; returns that player's index (0-based), or -1 when no race runs.
        public int Record(int metres, int coins, int score)
        {
            if (!Active) return -1;
            int i = Turn - 1;
            Metres[i] = Math.Max(0, metres); Coins[i] = Math.Max(0, coins); Score[i] = Math.Max(0, score);
            Turn++;
            return i;
        }

        /// The winner's index once both have run: the longer run, then the higher score, then more coins; -1 for a draw.
        public int Winner
        {
            get
            {
                if (!Done) return -1;
                int a = Compare(0, 1);
                return a > 0 ? 0 : a < 0 ? 1 : -1;
            }
        }

        int Compare(int a, int b)
        {
            if (Metres[a] != Metres[b]) return Metres[a].CompareTo(Metres[b]);
            if (Score[a] != Score[b]) return Score[a].CompareTo(Score[b]);
            return Coins[a].CompareTo(Coins[b]);
        }

        public string Serialize()
        {
            var s = string.Format(CultureInfo.InvariantCulture, "sr1;{0};{1}", Seed, Turn);
            for (int i = 0; i < Players; i++) s += string.Format(CultureInfo.InvariantCulture, ";{0},{1},{2}", Metres[i], Coins[i], Score[i]);
            return s;
        }

        public static SiblingRace Parse(string s)
        {
            var r = new SiblingRace();
            if (string.IsNullOrEmpty(s) || !s.StartsWith("sr1;", StringComparison.Ordinal)) return r;
            var p = s.Split(';');
            if (p.Length < 3 + Players) return r;
            if (!uint.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out r.Seed) ||
                !int.TryParse(p[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out r.Turn) || r.Turn < 0 || r.Turn > Players + 1) return new SiblingRace();
            for (int i = 0; i < Players; i++)
            {
                var q = p[3 + i].Split(',');
                if (q.Length < 3) return new SiblingRace();
                int.TryParse(q[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out r.Metres[i]);
                int.TryParse(q[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out r.Coins[i]);
                int.TryParse(q[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out r.Score[i]);
            }
            return r;
        }
    }

    /// A ghost as a short code: "GHOST-" then base64 of the packed record (version, seed, flags, distance, ticks, each input
    /// as a tick delta with its move in the low 3 bits, the hero, the revive ticks) and a check. Only a ghost that still
    /// replays to its own result (GhostRecord.Verify) should be raced; the code only proves it was not mangled.
    public static class GhostCode
    {
        public const string Prefix = "GHOST-";
        const byte Version = 1;

        public static string Encode(GhostRecord g)
        {
            if (g == null) return null;
            var o = new List<byte> { Version };
            Pack.Var(o, g.Seed);
            o.Add((byte)(g.Powers ? 1 : 0));
            Pack.Var(o, (ulong)Math.Max(0, g.Distance)); Pack.Var(o, (ulong)Math.Max(0, g.Ticks));
            Pack.Var(o, (ulong)g.At.Count);
            int last = 0;
            for (int i = 0; i < g.At.Count; i++)
            {
                int d = Math.Max(0, g.At[i] - last); last = g.At[i];
                Pack.Var(o, ((ulong)d << 3) | (ulong)((int)g.Acts[i] & 7));
            }
            Pack.Str(o, g.Hero ?? "");
            Pack.Var(o, (ulong)g.ReviveAt.Count);
            foreach (var t in g.ReviveAt) Pack.Var(o, (ulong)Math.Max(0, t));
            Pack.Check(o);
            return Prefix + Pack.B64(o.ToArray());
        }

        public static GhostRecord Decode(string code)
        {
            if (string.IsNullOrWhiteSpace(code)) return null;
            var c = code.Trim();
            if (!c.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase)) return null;
            var b = Pack.Unchecked(Pack.FromB64(c.Substring(Prefix.Length)));
            if (b == null || b.Length < 2 || b[0] != Version) return null;
            int i = 1;
            if (!Pack.ReadVar(b, ref i, out ulong seed) || seed == 0 || seed > uint.MaxValue || i >= b.Length) return null;
            var g = new GhostRecord { Seed = (uint)seed, Powers = b[i++] == 1 };
            if (!Pack.ReadVar(b, ref i, out ulong dist) || !Pack.ReadVar(b, ref i, out ulong ticks) || dist > int.MaxValue || ticks > int.MaxValue) return null;
            g.Distance = (int)dist; g.Ticks = (int)ticks;
            if (!Pack.ReadVar(b, ref i, out ulong n) || n > 100000) return null;
            long at = 0;
            for (ulong k = 0; k < n; k++)
            {
                if (!Pack.ReadVar(b, ref i, out ulong v)) return null;
                int act = (int)(v & 7);
                if (act == 0) act = (int)Act.Kaak;   // round v5: Act.Kaak (8) packs to 0 in the low 3 bits, a value no other input uses
                if (act < 1 || act > (int)Act.Kaak) return null;
                at += (long)(v >> 3);
                if (at > int.MaxValue) return null;
                g.Add((int)at, (Act)act);
            }
            if (!Pack.ReadStr(b, ref i, out var hero)) return null;
            if (hero.Length > 0) { if (HeroCatalog.Find(hero) == null) return null; g.Hero = hero; }
            if (!Pack.ReadVar(b, ref i, out ulong rn) || rn > 100) return null;
            for (ulong k = 0; k < rn; k++)
            {
                if (!Pack.ReadVar(b, ref i, out ulong t) || t > int.MaxValue) return null;
                g.AddRevive((int)t);
            }
            return i == b.Length ? g : null;
        }
    }
}
