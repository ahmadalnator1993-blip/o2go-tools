// Failure trophies (idea 22): funny trophies for the ways a run ends, so losing is a goal too. Each pays coins once and
// shows in the album. The facts of a run are read from the director's own log ("ev <time> <metres>m <event>" lines), so
// nothing in the run has to count them for the album.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace MomNext.Core
{
    /// What the album needs to know about one finished run.
    public sealed class RunFacts
    {
        public bool Stage, StageWon, Caught, NewBest;
        public bool CaughtAtFalafel;          // caught by a falafel stall, or within FalafelWindow seconds of grabbing a falafel
        public string LossCause = "";
        public float FirstCaughtAt = -1;      // seconds into the run of the first catch (a revive can follow), -1 = never caught
        public int Metres, Coins, Hits, BestBefore, BusFalls, NearMisses, Dodges;
        public readonly Dictionary<string, int> HitsBy = new Dictionary<string, int>();

        public int HitsOf(string type) => HitsBy.TryGetValue(type, out int n) ? n : 0;

        /// A fall off a bus: a hit or a stumble within this many seconds of climbing onto a bus roof.
        public const float BusFallWindow = 2.5f, FalafelWindow = 4f;

        /// Reads the event lines of a director's log.
        public void ReadLog(IList<string> log)
        {
            float busAt = -99, falafelAt = -99;
            if (log == null) return;
            foreach (var line in log)
            {
                if (line == null || !line.StartsWith("ev ", StringComparison.Ordinal)) continue;
                var p = line.Split(new[] { ' ' }, 4);
                if (p.Length < 4) continue;
                float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float t);
                var e = p[3];
                if (e == "bus_roof") busAt = t;
                else if (e.StartsWith("hit:", StringComparison.Ordinal))
                {
                    var k = e.Substring(4);
                    HitsBy[k] = HitsOf(k) + 1;
                    if (t - busAt <= BusFallWindow) { BusFalls++; busAt = -99; }
                }
                else if (e == "slip") { HitsBy["Puddle"] = HitsOf("Puddle") + 1; if (t - busAt <= BusFallWindow) { BusFalls++; busAt = -99; } }
                else if (e == "stumble" && t - busAt <= BusFallWindow) { BusFalls++; busAt = -99; }
                else if (e == "food:falafel") falafelAt = t;
                else if (e == "caught") { if (FirstCaughtAt < 0) FirstCaughtAt = t; if (t - falafelAt <= FalafelWindow) CaughtAtFalafel = true; }
                else if (e == "near_miss") NearMisses++;
                else if (e == "perfect_dodge") Dodges++;
            }
        }

        public static RunFacts From(EndlessDirector e, int bestBefore, bool stage, bool won)
        {
            var f = new RunFacts
            {
                Stage = stage, StageWon = won, Caught = e.Caught, LossCause = e.LossCause ?? "", Metres = e.DistanceMetres, Coins = e.Coins,
                Hits = e.Hits, BestBefore = bestBefore, NewBest = !stage && e.DistanceMetres > bestBefore,
            };
            f.ReadLog(e.Log);
            if (f.Caught && f.LossCause == "Stall") f.CaughtAtFalafel = true;
            if (f.Caught && f.FirstCaughtAt < 0) f.FirstCaughtAt = e.Real;
            return f;
        }
    }

    public enum TrophyKind
    {
        HitsLifetime,    // hit by Arg this many times in all runs
        HitsInRun,       // hit by Arg this many times in one run
        CaughtBy,        // caught by Arg (the loss cause) this many times in all runs
        CaughtEarly,     // caught in the first Target seconds
        CaughtShort,     // caught before Target metres
        CaughtTotal,     // caught this many times in all runs
        BusFalls,        // fell off a bus this many times in all runs
        CaughtNearBest,  // caught less than Target metres short of the best (a best of at least 300 m)
        HitsTotal,       // hits of any kind in all runs
        CaughtAtFalafel, // caught at a falafel stall, or right after grabbing a falafel
    }

    public sealed class TrophyDef
    {
        public string Id; public TrophyKind Kind; public string Arg; public int Target, Coins;
        public string Key => "tr_" + Id;          // the trophy's name
        public string Icon;
    }

    public static class Trophies
    {
        static TrophyDef T(string id, TrophyKind k, string arg, int target, int coins, string icon)
            => new TrophyDef { Id = id, Kind = k, Arg = arg, Target = target, Coins = coins, Icon = icon };

        public static readonly TrophyDef[] All =
        {
            T("slipper9", TrophyKind.HitsLifetime, "Throw", 9, 60, "shoe"),
            T("slipper3_run", TrophyKind.HitsInRun, "Throw", 3, 50, "shoe"),
            T("early10", TrophyKind.CaughtEarly, null, 10, 30, "hand"),
            T("falafel", TrophyKind.CaughtAtFalafel, null, 1, 50, "food"),
            T("bus_fall5", TrophyKind.BusFalls, null, 5, 60, "arrow_up"),
            T("puddle5", TrophyKind.HitsLifetime, "Puddle", 5, 40, "sparkle"),
            T("box3", TrophyKind.CaughtBy, "Box", 3, 40, "cart"),
            T("wall3", TrophyKind.CaughtBy, "Wall", 3, 40, "home"),
            T("cat1", TrophyKind.HitsLifetime, "Cat", 1, 30, "cat"),
            T("laundry1", TrophyKind.HitsLifetime, "Laundry", 1, 30, "shirt"),
            T("short100", TrophyKind.CaughtShort, null, 100, 30, "home"),
            T("near_best", TrophyKind.CaughtNearBest, null, 25, 50, "trophy"),
            T("caught50", TrophyKind.CaughtTotal, null, 50, 120, "crown"),
            T("hits100", TrophyKind.HitsTotal, null, 100, 100, "flame"),
        };

        public static TrophyDef Find(string id) { foreach (var t in All) if (t.Id == id) return t; return null; }
    }

    /// Lifetime counters and the trophies won; Apply adds a run and returns the trophies it won (each paid once).
    public sealed class TrophyBook
    {
        public readonly Dictionary<string, int> Counters = new Dictionary<string, int>();
        readonly HashSet<string> _won = new HashSet<string>();

        public bool Won(string id) => _won.Contains(id);
        public int WonCount => _won.Count;
        public int Counter(string k) => Counters.TryGetValue(k, out int n) ? n : 0;
        void Bump(string k, int n) { if (n > 0) Counters[k] = Counter(k) + n; }

        /// How far a counted trophy is (for the album's "3/9"): current and target; a one-run trophy shows 0 or 1 of 1.
        public (int Now, int Of) Progress(TrophyDef t)
        {
            bool once = t.Kind == TrophyKind.CaughtAtFalafel || t.Kind == TrophyKind.HitsInRun || t.Kind == TrophyKind.CaughtEarly || t.Kind == TrophyKind.CaughtShort || t.Kind == TrophyKind.CaughtNearBest;
            if (Won(t.Id)) return once ? (1, 1) : (t.Target, t.Target);
            if (once) return (0, 1);
            switch (t.Kind)
            {
                case TrophyKind.HitsLifetime: return (Math.Min(t.Target, Counter("hit:" + t.Arg)), t.Target);
                case TrophyKind.CaughtBy: return (Math.Min(t.Target, Counter("caught:" + t.Arg)), t.Target);
                case TrophyKind.CaughtTotal: return (Math.Min(t.Target, Counter("caught")), t.Target);
                case TrophyKind.BusFalls: return (Math.Min(t.Target, Counter("busfall")), t.Target);
                case TrophyKind.HitsTotal: return (Math.Min(t.Target, Counter("hits")), t.Target);
                default: return (0, 1);
            }
        }

        public List<TrophyDef> Apply(RunFacts f)
        {
            foreach (var kv in f.HitsBy) Bump("hit:" + kv.Key, kv.Value);
            Bump("hits", f.Hits);
            Bump("busfall", f.BusFalls);
            if (f.Caught) { Bump("caught", 1); if (f.LossCause.Length > 0) Bump("caught:" + f.LossCause, 1); }
            var got = new List<TrophyDef>();
            foreach (var t in Trophies.All)
                if (!_won.Contains(t.Id) && Meets(t, f)) { _won.Add(t.Id); got.Add(t); }
            return got;
        }

        bool Meets(TrophyDef t, RunFacts f)
        {
            switch (t.Kind)
            {
                case TrophyKind.HitsLifetime: return Counter("hit:" + t.Arg) >= t.Target;
                case TrophyKind.HitsInRun: return f.HitsOf(t.Arg) >= t.Target;
                case TrophyKind.CaughtBy: return Counter("caught:" + t.Arg) >= t.Target;
                case TrophyKind.CaughtEarly: return f.Caught && f.FirstCaughtAt >= 0 && f.FirstCaughtAt < t.Target;
                case TrophyKind.CaughtShort: return f.Caught && !f.Stage && f.Metres < t.Target;
                case TrophyKind.CaughtTotal: return Counter("caught") >= t.Target;
                case TrophyKind.BusFalls: return Counter("busfall") >= t.Target;
                case TrophyKind.CaughtNearBest: return f.Caught && !f.Stage && f.BestBefore >= 300 && f.Metres < f.BestBefore && f.BestBefore - f.Metres < t.Target;
                case TrophyKind.HitsTotal: return Counter("hits") >= t.Target;
                case TrophyKind.CaughtAtFalafel: return f.Caught && f.CaughtAtFalafel;
            }
            return false;
        }

        public string Serialize()
        {
            var sb = new StringBuilder("t1;");
            bool first = true;
            var keys = new List<string>(Counters.Keys); keys.Sort(StringComparer.Ordinal);
            foreach (var k in keys)
            {
                if (k.IndexOf(';') >= 0 || k.IndexOf(',') >= 0 || k.IndexOf('=') >= 0) continue;
                if (!first) sb.Append(','); first = false;
                sb.Append(k).Append('=').Append(Counters[k].ToString(CultureInfo.InvariantCulture));
            }
            sb.Append(';');
            first = true;
            foreach (var t in Trophies.All) if (_won.Contains(t.Id)) { if (!first) sb.Append(','); sb.Append(t.Id); first = false; }
            return sb.ToString();
        }

        public static TrophyBook Parse(string s)
        {
            var b = new TrophyBook();
            if (string.IsNullOrEmpty(s) || !s.StartsWith("t1;", StringComparison.Ordinal)) return b;
            var p = s.Split(';');
            if (p.Length > 1 && p[1].Length > 0)
                foreach (var kv in p[1].Split(','))
                {
                    int eq = kv.IndexOf('=');
                    if (eq > 0 && int.TryParse(kv.Substring(eq + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) && n > 0) b.Counters[kv.Substring(0, eq)] = n;
                }
            if (p.Length > 2 && p[2].Length > 0) foreach (var id in p[2].Split(',')) if (Trophies.Find(id) != null) b._won.Add(id);
            return b;
        }
    }
}

namespace MomNext.Core
{
    /// The album's turn after a run, in one place so the rules are tested: the run's stickers and its failure trophies.
    public sealed class AlbumOutcome
    {
        public readonly List<StickerGain> Stickers = new List<StickerGain>();
        public readonly List<TrophyDef> Trophies = new List<TrophyDef>();
        /// Coins the album pays for this run: duplicates, finished pages and trophies.
        public int Coins
        {
            get
            {
                int c = 0;
                foreach (var s in Stickers) c += s.Coins + s.PageBonus;
                foreach (var t in Trophies) c += t.Coins;
                return c;
            }
        }
    }

    public static class AlbumAfter
    {
        public static AlbumOutcome Run(RunFacts f, StickerAlbum album, TrophyBook trophies, Random rng)
        {
            var o = new AlbumOutcome();
            o.Stickers.AddRange(StickerDrop.ForRun(rng, album, f.Metres, f.NewBest, f.Stage && f.StageWon));
            o.Trophies.AddRange(trophies.Apply(f));
            return o;
        }
    }
}
