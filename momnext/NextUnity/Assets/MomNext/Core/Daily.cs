// Daily seeded routes, challenge codes and ghost replays (Design/04-Roadmap.md step 3), all local: nothing is sent anywhere,
// and the game labels these results as local. A ghost is the seed plus the inputs with their tick numbers (format version 1),
// so replaying it through a fresh EndlessDirector reproduces the run exactly; Verify() checks that before a ghost is trusted.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace MomNext.Core
{
    public static class DailyRoute
    {
        /// The same street for everyone on the same calendar day (UTC), different every day.
        public static uint SeedFor(int year, int month, int day)
        {
            uint h = 2166136261u;
            foreach (int v in new[] { year, month, day, 0x4D4F4D }) { h ^= (uint)v; h *= 16777619u; h ^= h >> 15; }
            return h == 0 ? 1u : h;
        }
        public static uint Today() { var d = DateTime.UtcNow; return SeedFor(d.Year, d.Month, d.Day); }
    }

    /// A seed as a short code friends can type: "MOM-" and 7 letters/digits (no 0/O/1/I), with a check letter.
    public static class ChallengeCode
    {
        const string A = "23456789ABCDEFGHJKLMNPQRSTUVWXYZ";   // 32 symbols

        public static string Encode(uint seed)
        {
            var sb = new StringBuilder("MOM-");
            uint s = seed;
            for (int i = 0; i < 7; i++) { sb.Append(A[(int)(s & 31)]); s >>= 5; }   // 35 bits hold all 32
            sb.Append(A[(int)(Check(seed) & 31)]);
            return sb.ToString();
        }

        public static bool TryDecode(string code, out uint seed)
        {
            seed = 0;
            if (string.IsNullOrWhiteSpace(code)) return false;
            var c = code.Trim().ToUpperInvariant().Replace(" ", "").Replace("-", "");
            if (c.StartsWith("MOM", StringComparison.Ordinal)) c = c.Substring(3);
            c = c.Replace('O', '0').Replace('I', '1');
            if (c.Length != 8) return false;
            ulong s = 0;
            for (int i = 6; i >= 0; i--) { int k = A.IndexOf(c[i]); if (k < 0) return false; s = (s << 5) | (uint)k; }
            if (s > uint.MaxValue || s == 0) return false;
            int chk = A.IndexOf(c[7]);
            if (chk < 0 || chk != (int)(Check((uint)s) & 31)) return false;
            seed = (uint)s; return true;
        }

        static uint Check(uint s) { s ^= s >> 16; s *= 0x7FEB352Du; s ^= s >> 15; return s; }
    }

    public sealed class GhostRecord
    {
        public const int Version = 2;
        public uint Seed; public bool Powers = true;
        public string Hero = "";      // the hero the run used ("" = classic / equal rules)
        /// The shop upgrades and the pet of a normal run, kept in memory for its replay only (never saved: daily routes and
        /// challenge codes, whose ghosts are saved, run without them).
        public Upgrades Upg; public PetKind Pet;
        /// The weekly boss ran in this run (EndlessDirector.Chase.cs), for its replay only (never saved).
        public bool Boss;
        public int Distance, Ticks;   // what the run reached, as recorded
        public readonly List<int> At = new List<int>();
        public readonly List<Act> Acts = new List<Act>();

        public readonly List<int> ReviveAt = new List<int>();   // ticks on which a caught run was revived (EndlessRevive.cs)

        public void Add(int tick, Act a) { At.Add(tick); Acts.Add(a); }
        public void AddRevive(int tick) { ReviveAt.Add(tick); }

        public string Serialize()
        {
            var sb = new StringBuilder();
            sb.Append(string.Format(CultureInfo.InvariantCulture, "g{0};{1};{2};{3};{4};", Version, Seed, Powers ? 1 : 0, Distance, Ticks));
            for (int i = 0; i < At.Count; i++) { if (i > 0) sb.Append(','); sb.Append(At[i].ToString(CultureInfo.InvariantCulture)).Append((char)('a' + (int)Acts[i])); }
            sb.Append(';').Append(Hero ?? "");
            if (ReviveAt.Count > 0)
            {   // an extra field, written only when used, so records without revives read as before
                sb.Append(";r");
                for (int i = 0; i < ReviveAt.Count; i++) { if (i > 0) sb.Append(','); sb.Append(ReviveAt[i].ToString(CultureInfo.InvariantCulture)); }
            }
            return sb.ToString();
        }

        public static GhostRecord Parse(string s)
        {
            if (string.IsNullOrEmpty(s) || !(s.StartsWith("g1;", StringComparison.Ordinal) || s.StartsWith("g2;", StringComparison.Ordinal))) return null;
            var p = s.Split(';');
            if (p.Length < 6) return null;
            var g = new GhostRecord();
            if (!uint.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out g.Seed)) return null;
            g.Powers = p[2] == "1";
            int.TryParse(p[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out g.Distance);
            int.TryParse(p[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out g.Ticks);
            if (p[5].Length > 0)
                foreach (var e in p[5].Split(','))
                {
                    if (e.Length < 2) return null;
                    int a = e[e.Length - 1] - 'a';
                    if (a < 1 || a > (int)Act.Kaak || !int.TryParse(e.Substring(0, e.Length - 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out int t)) return null;
                    g.Add(t, (Act)a);
                }
            if (p.Length > 6 && HeroCatalog.Find(p[6]) != null) g.Hero = p[6];
            if (p.Length > 7 && p[7].Length > 1 && p[7][0] == 'r')
                foreach (var e in p[7].Substring(1).Split(','))
                {
                    if (!int.TryParse(e, NumberStyles.Integer, CultureInfo.InvariantCulture, out int t) || t < 0) return null;
                    g.ReviveAt.Add(t);
                }
            return g;
        }

        /// Replays the inputs and checks the run reaches the recorded distance: a ghost that doesn't is discarded.
        public bool Verify(int maxTicks = 120 * 60 * 30)
        {
            var r = new GhostRunner(this);
            int lim = Math.Min(Ticks, maxTicks);
            while (r.Director.Ticks < lim)
            {   // StepTo revives a recorded catch itself; a catch with no revive stops the run
                int before = r.Director.Ticks; r.StepTo(before + 1);
                if (r.Director.Ticks == before) break;
            }
            return r.Director.Ticks == Ticks && r.Director.DistanceMetres == Distance;
        }
    }

    /// Drives a second EndlessDirector from a ghost record, tick by tick in step with the live run.
    public sealed class GhostRunner
    {
        public readonly EndlessDirector Director; readonly GhostRecord _g; int _next, _rev;
        public GhostRunner(GhostRecord g)
        {
            _g = g; Director = new EndlessDirector(g.Seed) { PowersOn = g.Powers };
            if (g.Hero.Length > 0) Director.ApplyHeroKey(g.Hero);   // "tala@3": the hero and the level the run used
            if (!g.Upg.Equals(default(Upgrades))) Director.ApplyUpgrades(g.Upg);
            if (g.Pet != PetKind.None) Director.SetPet(g.Pet);
            Director.MaxRevives = Math.Max(Director.MaxRevives, g.ReviveAt.Count);   // today's free chance is a revive on top (Feel.cs)
            if (g.Boss) Director.StartBoss();
        }

        public void StepTo(int tick)
        {
            while (Director.Ticks < tick)
            {
                if (Director.Finished)
                {   // the recorded run was revived here
                    if (_rev < _g.ReviveAt.Count && _g.ReviveAt[_rev] == Director.Ticks && Director.Revive()) _rev++;
                    else break;
                }
                while (_next < _g.At.Count && _g.At[_next] <= Director.Ticks) Director.Input(_g.Acts[_next++]);
                Director.Step();
                Director.Events.Clear();
            }
        }
    }
}
