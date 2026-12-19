// «شقف الحبقة» on the endless street (Shards.cs): now and then one of the plan's coins on the street itself becomes a shard
// of Mom's basil pot, about one every 350 to 500 m from the run's seed. A shard only ever takes a planned coin's place, so it
// is never anywhere a fairness rule keeps pickups out; never in the balloons' sky, under a rug or on a season token. The kid
// takes it the way he takes a coin (it still counts as that coin); the runtime keeps the shards between runs.
// Off unless the runtime turns it on (normal endless runs only), so tests, stages, daily routes and ghosts are unchanged.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace MomNext.Core
{
    public sealed partial class EndlessDirector
    {
        public const string ShardTag = "shard";
        /// Lay shards on this run's street (set before the run reaches its first shard; the runtime sets it at the start).
        public bool ShardsOn;
        public int ShardsLaid, ShardsTaken, ShardsMissed;
        /// Where each shard was laid (metres), in order.
        public readonly List<double> ShardMetres = new List<double>();
        double _shardAt = -1; int _shardIdx;

        /// The metre from which the next coin on the street becomes a shard.
        public double NextShardAt { get { if (_shardAt < 0) _shardAt = ShardRules.Gap(Plan.Seed, 0); return _shardAt; } }

        /// A coin was just put on the street: it becomes the next shard when its place has come and it is a fair one.
        void ShardMaybe(Hazard h)
        {
            if (!ShardsOn || Level != null || h == null || h.Type != HazType.Pickup || !string.IsNullOrEmpty(h.Tag)) return;
            if (h.At < NextShardAt || !ShardRules.Spot(h.Height)) return;
            if (ActiveSeason != Season.None && Seasons.IsToken(h.Id)) return;   // the season's token keeps its own look
            h.Tag = ShardTag; ShardsLaid++; ShardMetres.Add(h.At);
            _shardAt = h.At + ShardRules.Gap(Plan.Seed, ++_shardIdx);
            Log.Add(string.Format(CultureInfo.InvariantCulture, "shard {0} at {1:0.0}m lane {2}", ShardsLaid, h.At, h.Lane));
        }

        /// A shard on the street in the kid's lane, seconds ahead of him (the capture's still, and tests). Not part of the plan.
        public Hazard LayShardNow(double seconds = 1.6)
        {
            double t = Math.Max(0, Clock) + Math.Max(0.5, seconds), m = Plan.Kin.Dist(t);
            var h = new Hazard { Id = _nextId++, Type = HazType.Pickup, Lane = Runner.Lane, T = t, At = m, Dist = (float)(m - Distance), Lit = Blackout, Tag = ShardTag };
            Hazards.Add(h); ShardsLaid++; ShardMetres.Add(m);
            return h;
        }

        /// A shard reaches the kid: taken like a coin on the street (in his lane, with the magnet, the hero's reach or a
        /// ride), else it is left behind. True when it was a shard.
        bool ShardResolve(Hazard h, bool inLane, bool magnet)
        {
            if (h.Type != HazType.Pickup || h.Tag != ShardTag) return false;
            bool reach = Mods.MagnetLanes > 0 && Math.Abs(Runner.X - RunRules.LaneX(h.Lane)) < 0.95f + 1.9f * Mods.MagnetLanes;
            bool ride = Ride != RideKind.None && Math.Abs(Runner.X - RunRules.LaneX(h.Lane)) < 2.9f;
            // like a coin: one on the street is for the kid on the street, one up on the cars for the kid up there
            bool level = h.Height <= 0.2f ? Runner.FeetY < 2.2f : Math.Abs(Runner.FeetY - h.Height) < 1.0f;
            if (magnet || (level && (inLane || reach || ride)))
            {
                h.Cleared = true; ShardsTaken++;
                GainCoins(1);   // it still counts as the coin it took the place of
                Fire("shard");
            }
            else ShardsMissed++;
            return true;
        }
    }
}
