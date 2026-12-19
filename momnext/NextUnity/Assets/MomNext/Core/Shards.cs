// «شقف الحبقة» (the basil-pot shards): the story starts with the kid's football smashing Mom's basil pot (Story.cs). In a
// normal endless run a rare shard of it lies on the street, about one every 350 to 500 m; the places follow the run's seed.
// The shards are kept between runs, and every ten of them Teta glues the pot back together: a reward on the result screen
// and a new street floor (StreetFloors.cs). Nothing here touches the device; the runtime keeps the string in PlayerPrefs.
using System;
using System.Globalization;

namespace MomNext.Core
{
    /// The spacing and the reward of the shards.
    public static class ShardRules
    {
        /// Shards for one glued pot.
        public const int PerPot = 10;
        /// Metres from one shard to the next (and from the start to the first): between these, from the seed.
        public const double MinGap = 350, MaxGap = 500;
        /// A glued pot when every street floor is owned already pays these coins instead.
        public const int PotCoins = 300;
        /// A shard takes the place of any planned coin (on the street, up on the parked cars, along a washing line) up to
        /// this height, never in the balloons' sky, and never in the row of coins under a rug that only a slide picks up.
        public const float MaxHeight = RunRules.BalloonY - 0.3f;

        /// The gap before shard number index (0: from the start of the run to the first one), the same for a seed on
        /// every device.
        public static double Gap(uint seed, int index)
        {
            uint s = unchecked((seed ^ 0xBA51C0DEu) * 2654435761u + (uint)index * 40503u + 0x9E3779B9u);
            var rng = new Rng(s); rng.Next(); rng.Next();
            return MinGap + (MaxGap - MinGap) * rng.Value();
        }

        /// A coin at this height may become a shard.
        public static bool Spot(float height) => height <= MaxHeight && !EndlessPlanner.IsUnder(height);

        /// The count to show for a total: 1..10 of the pot being glued (10, not 0, right as a pot is done), 0 for none.
        public static int Shown(int total) => total <= 0 ? 0 : total % PerPot == 0 ? PerPot : total % PerPot;
    }

    /// The shards kept between runs and the pots Teta has glued from them. Pending pots are glued (and paid) by the caller
    /// with ClaimPot, so a pot is never lost or paid twice even if the game closes between the two saves.
    public sealed class ShardJar
    {
        public const string Key = "momnext_basil_shards";
        public const int Version = 1;
        /// Every shard ever picked up, and the pots already glued (each one paid its reward).
        public int Total, Pots;

        /// Shards toward the pot being glued now (0..9).
        public int Pieces => Total % ShardRules.PerPot;
        /// Full pots waiting for Teta's glue.
        public int Pending => Math.Max(0, Total / ShardRules.PerPot - Pots);

        /// Adds the shards of one run. Returns how many pots are now waiting to be glued.
        public int Add(int n)
        {
            if (n > 0) Total = (int)Math.Min(int.MaxValue / 2, (long)Total + n);
            return Pending;
        }

        /// Glues one waiting pot. False when none is waiting.
        public bool ClaimPot()
        {
            if (Pending <= 0) return false;
            Pots++;
            return true;
        }

        public string Serialize() => string.Format(CultureInfo.InvariantCulture, "v{0};n={1};pots={2}", Version, Total, Pots);

        /// Reads a saved jar. A bad save never invents shards, and never claims more pots than its shards make.
        public static ShardJar Parse(string s)
        {
            var j = new ShardJar();
            if (string.IsNullOrEmpty(s)) return j;
            foreach (var part in s.Split(';'))
            {
                int eq = part.IndexOf('=');
                if (eq <= 0) continue;
                if (!int.TryParse(part.Substring(eq + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out int v) || v < 0) continue;
                switch (part.Substring(0, eq))
                {
                    case "n": j.Total = v; break;
                    case "pots": j.Pots = v; break;
                }
            }
            j.Pots = Math.Min(j.Pots, j.Total / ShardRules.PerPot);
            return j;
        }
    }
}
