using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace MomNext.Core
{
    /// Which of the capture endings plays next (ported from the web game's pickEnd): the very first ending a player
    /// ever sees is always #0 (the classic slipper to the back of the head); after that the endings come from a shuffled
    /// bag, and the ending just shown never plays twice in a row, also across bags and across launches.
    /// Skipping the scene is allowed only once an ending has been seen to the end (Seen).
    public sealed class EndingBag
    {
        public const int Count = 10;
        public const int Version = 1;

        public bool Seen;
        public int Last = -1;
        public readonly List<int> Bag = new List<int>();

        /// The next ending. `rnd(n)` returns 0..n-1 (UnityEngine.Random or System.Random in tests).
        public int Next(Func<int, int> rnd)
        {
            if (!Seen) { Last = 0; return 0; }
            if (Bag.Count == 0) Refill(rnd);
            int i = Bag[0]; Bag.RemoveAt(0);
            Last = i;
            return i;
        }

        public int Next(Random r) => Next(n => r.Next(n));

        void Refill(Func<int, int> rnd)
        {
            for (int i = 0; i < Count; i++) Bag.Add(i);
            for (int i = Count - 1; i > 0; i--) { int j = Clamp(rnd(i + 1), 0, i); int t = Bag[i]; Bag[i] = Bag[j]; Bag[j] = t; }
            if (Bag[0] == Last) { Bag.Add(Bag[0]); Bag.RemoveAt(0); }   // never the same ending twice in a row
        }

        static int Clamp(int v, int lo, int hi) => v < lo ? lo : v > hi ? hi : v;

        /// The player watched an ending to the end: from now on endings are shuffled and a tap may skip them.
        public void MarkSeen() => Seen = true;

        public string Serialize()
        {
            var sb = new StringBuilder();
            sb.Append(string.Format(CultureInfo.InvariantCulture, "e{0};{1};{2};", Version, Seen ? 1 : 0, Last));
            for (int i = 0; i < Bag.Count; i++) { if (i > 0) sb.Append(','); sb.Append(Bag[i].ToString(CultureInfo.InvariantCulture)); }
            return sb.ToString();
        }

        /// Reads a saved bag. Anything unreadable gives a fresh bag; endings out of range or repeated are dropped.
        public static EndingBag Parse(string s)
        {
            var b = new EndingBag();
            if (string.IsNullOrEmpty(s)) return b;
            var p = s.Split(';');
            if (p.Length < 4 || p[0] != "e" + Version) return b;
            b.Seen = p[1] == "1";
            if (!int.TryParse(p[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out b.Last) || b.Last < -1 || b.Last >= Count) b.Last = -1;
            if (p[3].Length > 0)
                foreach (var e in p[3].Split(','))
                    if (int.TryParse(e, NumberStyles.Integer, CultureInfo.InvariantCulture, out int i) && i >= 0 && i < Count && !b.Bag.Contains(i)) b.Bag.Add(i);
            if (b.Bag.Count > 0 && b.Bag[0] == b.Last) { b.Bag.Add(b.Bag[0]); b.Bag.RemoveAt(0); }
            if (b.Bag.Count == 1 && b.Bag[0] == b.Last) b.Bag.Clear();   // a lone repeat: draw a new bag instead
            return b;
        }
    }

    /// The second chance when Mom catches the kid in endless (ported from offerRevive): a rewarded ad or coins,
    /// at most three a run; the coin price doubles with each one used (250, 500, 1000).
    public static class ReviveRules
    {
        public const int MaxPerRun = 3;
        public const int BaseCost = 250;
        public const float OfferSeconds = 3f;       // the countdown on the offer (deep study: back to running in seconds)
        public const float MinRunSeconds = 8f;      // no offer for a catch in the first seconds
        public const float Gap = 60f;               // Mom's distance after a revive (the web game's S.gap = 60)
        public const float Grace = 2f;              // seconds in which nothing can hit the kid
        public const double ClearAhead = 14;        // metres of obstacles cleared in front of the kid

        public static int Cost(int revivesUsed) => BaseCost << Math.Max(0, Math.Min(revivesUsed, 10));
    }
}
