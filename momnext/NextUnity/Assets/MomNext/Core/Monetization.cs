using System;
using System.Collections.Generic;
using System.Text;

namespace MomNext.Core
{
    /// The Google Play products of "Run From Your Mom" (created in Play Console under the package com.techevo.runfromyourmom,
    /// the same ids the old web-wrapper app sells). no_ads stays owned; the coin packs and the season pass are used up when
    /// granted and can be bought again. Engine-free so the rules are tested in .NET.
    public static class StoreCatalog
    {
        public const string NoAds = "no_ads", Coins1000 = "coins_1000", Coins3000 = "coins_3000", Coins8000 = "coins_8000", SeasonPass = "season_pass";

        /// Every product the game sells, in shop order.
        public static readonly string[] Products = { NoAds, Coins1000, Coins3000, Coins8000, SeasonPass };

        /// Consumed after the grant (exactly like the old app's Billing.java: coins and the season pass).
        public static bool IsConsumable(string id) => id == Coins1000 || id == Coins3000 || id == Coins8000;   // season_pass is kept: it doubles season tokens for good

        /// Kept for good and restored on every start: no_ads, plus any hero product id the catalogue names.
        public static bool IsPermanent(string id) => id == NoAds || id == SeasonPass || (!string.IsNullOrEmpty(id) && id.StartsWith("mom.hero.", StringComparison.Ordinal));

        /// Coins a product adds to the wallet (0 when it isn't a coin pack).
        public static int CoinsFor(string id) => id switch { Coins1000 => 1000, Coins3000 => 3000, Coins8000 => 8000, _ => 0 };
    }

    /// The rewarded-ad placements the game uses. Only these are shown; an unknown placement is refused so a typo can't
    /// quietly hand out a reward from the wrong screen.
    public static class RewardPlacements
    {
        public const string HeroUnlock = "hero_unlock", Revive = "revive", DoubleCoins = "double_coins", DailyGift = "daily_gift", Wheel = "wheel", Chest = "chest",
            DailyDouble = "daily_x2", MissionSwap = "mission_swap",
            SuperRun = "super_run", HeroTrial = "hero_trial", PetTrial = "pet_trial", FreeGems = "free_gems", LadderDouble = "ladder_x2",
            FreeShield = "free_shield", FreeMagnet = "free_magnet", VehicleTrial = "vehicle_trial", DailyChest = "daily_chest", BonusMission = "bonus_mission",
            SkateRide = "skate_ride",   // round v4: the skateboard after its free first ride
            StreakRestore = "streak_restore", ShopFree = "shop_free";   // the meta screens (Runtime/MetaViews.cs): a missed day back, the daily shop's free offer
        public static readonly string[] All = { HeroUnlock, Revive, DoubleCoins, DailyGift, Wheel, Chest, DailyDouble, MissionSwap,
            SuperRun, HeroTrial, PetTrial, FreeGems, LadderDouble, FreeShield, FreeMagnet, VehicleTrial, DailyChest, BonusMission, SkateRide, StreakRestore, ShopFree };
        public static bool IsKnown(string p) => Array.IndexOf(All, p) >= 0;
    }

    /// One rewarded ad at a time. Begin() takes the slot, Finish() answers it exactly once (a late or repeated callback
    /// from the ad SDK is ignored, and an answer for another placement never pays this one).
    public sealed class RewardDesk
    {
        public string Busy { get; private set; }                       // placement waiting for its ad, or null
        public int Started { get; private set; }
        readonly Dictionary<string, int> _earned = new Dictionary<string, int>();

        public bool Begin(string placement, out string error)
        {
            if (!RewardPlacements.IsKnown(placement)) { error = "unknown_placement"; return false; }
            if (Busy != null) { error = "busy"; return false; }
            Busy = placement; Started++; error = null; return true;
        }

        /// True when this answer closes the open request (the caller then calls the game's done callback once).
        public bool Finish(string placement, bool earned)
        {
            if (Busy == null || placement != Busy) return false;
            Busy = null;
            if (earned) _earned[placement] = Earned(placement) + 1;
            return true;
        }

        /// Clears a stuck request (for example the app was paused mid-ad and the SDK never answered).
        public bool Cancel() { if (Busy == null) return false; Busy = null; return true; }

        public int Earned(string placement) => _earned.TryGetValue(placement ?? "", out var n) ? n : 0;
    }

    /// Text messages between the Java plugin and C# (UnityPlayer.UnitySendMessage carries one string).
    /// Fields are separated by '|'; product ids, placements and reasons never contain it. Prices use one "id=price" per line.
    public static class MonetizeWire
    {
        /// "placement|1|" or "placement|0|closed".
        public static bool TryParseReward(string s, out string placement, out bool earned, out string reason)
        {
            placement = null; earned = false; reason = "";
            if (string.IsNullOrEmpty(s)) return false;
            var p = s.Split('|');
            if (p.Length < 2 || p[0].Length == 0) return false;
            placement = p[0]; earned = p[1] == "1"; reason = p.Length > 2 ? p[2] : "";
            return true;
        }

        /// "sku|1|new|token", "sku|1|restored|token" or "sku|0|reason".
        public static bool TryParsePurchase(string s, out string sku, out bool ok, out string kind, out string token)
        {
            sku = null; ok = false; kind = ""; token = "";
            if (string.IsNullOrEmpty(s)) return false;
            var p = s.Split('|');
            if (p.Length < 2 || p[0].Length == 0) return false;
            sku = p[0]; ok = p[1] == "1"; kind = p.Length > 2 ? p[2] : ""; token = p.Length > 3 ? p[3] : "";
            return true;
        }

        /// "no_ads=US$1.99\ncoins_1000=JOD 0.70" (a price may contain spaces, commas or '=' after the first one).
        public static Dictionary<string, string> ParsePrices(string s)
        {
            var d = new Dictionary<string, string>();
            if (string.IsNullOrEmpty(s)) return d;
            foreach (var line in s.Split('\n'))
            {
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                var price = line.Substring(eq + 1).Trim();
                if (price.Length > 0) d[line.Substring(0, eq).Trim()] = price;
            }
            return d;
        }

        public static string Csv(IEnumerable<string> ids)
        {
            var sb = new StringBuilder();
            foreach (var id in ids) { if (string.IsNullOrEmpty(id)) continue; if (sb.Length > 0) sb.Append(','); sb.Append(id); }
            return sb.ToString();
        }
    }

    /// Grants that Play confirmed but the game hasn't credited yet (the shop's handler wasn't wired, or the app closed in
    /// between). Saved as "sku,sku,..." so a coin pack is never lost; each entry is delivered once.
    public sealed class GrantQueue
    {
        readonly List<string> _q = new List<string>();
        public int Count => _q.Count;
        public void Add(string sku) { if (!string.IsNullOrEmpty(sku) && sku.IndexOf(',') < 0) _q.Add(sku); }
        public string Serialize() => MonetizeWire.Csv(_q);

        public static GrantQueue Parse(string s)
        {
            var g = new GrantQueue();
            if (!string.IsNullOrEmpty(s)) foreach (var id in s.Split(',')) g.Add(id.Trim());
            return g;
        }

        /// Hands every entry to the handler, oldest first. An entry whose handler throws stays queued (with those after it).
        public int Drain(Action<string> handler)
        {
            if (handler == null) return 0;
            int n = 0;
            while (_q.Count > 0)
            {
                handler(_q[0]);
                _q.RemoveAt(0); n++;
            }
            return n;
        }
    }
}
