// The menus' economy (shop, daily gift, lucky wheel, free-coin chest): prices and the once-a-day rules, engine-free so they
// are tested in .NET. The screens (Runtime/ShopView.cs, DailyGiftView.cs, WheelView.cs) only show these and save them.
// Days are counted on the phone's local calendar (Economy.DayIndex); a clock moved backwards never opens a second claim.
using System;
using System.Globalization;

namespace MomNext.Core
{
    public struct Reward
    {
        public int Coins, Gems;
        public string Item;   // a Stash item (magnet, shield, ride_trial, chest_premium) or null
        public Reward(int coins, int gems) { Coins = coins; Gems = gems; Item = null; }
        public Reward(int coins, int gems, string item) { Coins = coins; Gems = gems; Item = item; }
        public Reward Times(int k) => new Reward(Coins * k, Gems * k, Item);
    }

    public static class Economy
    {
        public const int GemsPerExchange = 5, CoinsPerExchange = 600;
        public const int ChestCoins = 250, ChestCap = 5;
        public const int MissionSwapCoins = 100;
        public const int WheelAdSpins = 2;
        public const int UpgradeMax = 5;

        /// Upgrade ids; PlayerPrefs "momnext_up_" + id holds the level 0..5 (the gameplay applies the effect).
        public static readonly string[] Upgrades = { "magnet", "pillow", "ride", "excuse", "food", "dad", "spring", "balloon" };   // the last two: rush5's powers
        static readonly int[] UpgradePrices = { 500, 1200, 2500, 4500, 8000 };

        /// Coins to go from this level to the next; 0 at the top level.
        public static int UpgradePrice(int level) => level < 0 ? UpgradePrices[0] : level >= UpgradeMax ? 0 : UpgradePrices[level];

        public static readonly string[] Pets = { "cat", "dog" };
        public static int PetPrice(string pet) => pet == "cat" ? 1800 : pet == "dog" ? 2200 : 0;

        /// Store products the shop lists, in order.
        public static readonly string[] CoinPacks = { "coins_1000", "coins_3000", "coins_8000" };
        public const string NoAds = "no_ads", SeasonPass = "season_pass";
        public static int PackCoins(string productId) => productId == "coins_1000" ? 1000 : productId == "coins_3000" ? 3000 : productId == "coins_8000" ? 8000 : 0;

        public static int DayIndex(DateTime local) => (int)Math.Floor((local.Date - new DateTime(2020, 1, 1)).TotalDays);

        /// 5 gems for 600 coins; false (and nothing changes) when there are not enough gems.
        public static bool ExchangeGems(ref int gems, ref int coins)
        {
            if (gems < GemsPerExchange) return false;
            gems -= GemsPerExchange; coins += CoinsPerExchange; return true;
        }

        /// Buys the next level; false (nothing changes) at the top level or when the coins are short.
        public static bool BuyUpgrade(ref int level, ref int coins)
        {
            if (level >= UpgradeMax) return false;
            int p = UpgradePrice(level);
            if (coins < p) return false;
            coins -= p; level++; return true;
        }
    }

    /// Seven-day login calendar: one claim a day; consecutive days walk the calendar, a missed day starts it again, and day 7
    /// is followed by day 1.
    public sealed class DailyGift
    {
        public const int Days = 7, Version = 1;
        public static readonly Reward[] Rewards =
        {
            // Ahmad's spec: 50 coins, a magnet, 100 coins, a shield, 150 coins, a vehicle trial, a premium chest
            new Reward(50, 0), new Reward(0, 0, Stash.Magnet), new Reward(100, 0), new Reward(0, 0, Stash.Shield),
            new Reward(150, 0), new Reward(0, 0, Stash.RideTrial), new Reward(0, 0, Stash.PremiumChest),
        };
        public int LastDay = -1, Streak;   // Streak: the calendar day (1..7) claimed on LastDay

        public bool Ready(int today) => today > LastDay;

        /// The calendar day (1..7) that a claim today gives; after a claim today, the day that was claimed.
        public int DayFor(int today)
        {
            if (today == LastDay) return Math.Max(1, Streak);
            return LastDay == today - 1 && Streak < Days ? Streak + 1 : 1;
        }

        public bool Claim(int today, bool doubled, out Reward got)
        {
            got = default;
            if (!Ready(today)) return false;
            int d = DayFor(today);
            Streak = d; LastDay = today;
            got = Rewards[d - 1].Times(doubled ? 2 : 1);
            return true;
        }

        public string Serialize() => string.Format(CultureInfo.InvariantCulture, "d{0};{1};{2}", Version, LastDay, Streak);

        public static DailyGift Parse(string s)
        {
            var g = new DailyGift();
            var p = (s ?? "").Split(';');
            if (p.Length != 3 || p[0] != "d" + Version) return g;
            if (!int.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var day) || !int.TryParse(p[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var st)) return g;
            g.LastDay = day; g.Streak = Math.Max(0, Math.Min(Days, st));
            return g;
        }
    }

    /// A free gift every six hours (deep study: short timed gifts bring players back through the day). Time is in whole
    /// minutes since 1970 (UTC); a clock turned back never opens it early, and it never stacks more than one gift.
    public sealed class TimedGift
    {
        public const int Version = 1, Minutes = 6 * 60;
        public static readonly int[] Coins = { 30, 40, 60, 40, 80, 50 };
        public long Last = long.MinValue; public int Claimed;

        public bool Ready(long now) => Last == long.MinValue || now - Last >= Minutes;
        /// Minutes until the next gift (0 when it is ready).
        public long Wait(long now) => Ready(now) ? 0 : Math.Max(1, Minutes - Math.Max(0, now - Last));
        public int Next => Coins[Claimed % Coins.Length];

        public bool Claim(long now, out int coins)
        {
            coins = 0;
            if (!Ready(now)) return false;
            coins = Next; Claimed++; Last = now;
            return true;
        }

        public string Serialize() => string.Format(CultureInfo.InvariantCulture, "t{0};{1};{2}", Version, Last == long.MinValue ? "x" : Last.ToString(CultureInfo.InvariantCulture), Claimed);

        public static TimedGift Parse(string s)
        {
            var g = new TimedGift();
            var p = (s ?? "").Split(';');
            if (p.Length != 3 || p[0] != "t" + Version) return g;
            if (p[1] != "x" && long.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var last)) g.Last = last;
            if (int.TryParse(p[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var c)) g.Claimed = Math.Max(0, c);
            return g;
        }
    }

    /// When each menu door opens (deep study #30: a few features at a time keeps the first days clear and gives news later).
    public static class Unlocks
    {
        public const int Missions = 1, Shop = 2, Heroes = 3, Garage = 3, Ladder = 5, Seasons = 5;
        public static bool Open(int runs, int need) => runs >= need;
    }

    public struct WheelPrize
    {
        public int Coins, Gems, Weight;
        public WheelPrize(int coins, int gems, int weight) { Coins = coins; Gems = gems; Weight = weight; }
    }

    /// The lucky wheel: one free spin a day and two more for rewarded ads; eight prizes, all worth having.
    public sealed class LuckyWheel
    {
        public const int Version = 1;
        public static readonly WheelPrize[] Prizes =
        {
            new WheelPrize(100, 0, 24), new WheelPrize(0, 1, 12), new WheelPrize(250, 0, 18), new WheelPrize(500, 0, 10),
            new WheelPrize(0, 3, 5), new WheelPrize(150, 0, 20), new WheelPrize(1000, 0, 3), new WheelPrize(0, 2, 8),
        };
        public int Day = -1, AdsUsed; public bool FreeUsed;

        void Roll(int today) { if (today > Day) { Day = today; FreeUsed = false; AdsUsed = 0; } }

        public bool FreeReady(int today) { Roll(today); return !FreeUsed; }
        public int AdsLeft(int today) { Roll(today); return Math.Max(0, Economy.WheelAdSpins - AdsUsed); }

        /// Spends a spin (free or ad); false when none is left today.
        public bool Use(int today, bool ad)
        {
            Roll(today);
            if (!ad) { if (FreeUsed) return false; FreeUsed = true; return true; }
            if (AdsUsed >= Economy.WheelAdSpins) return false;
            AdsUsed++; return true;
        }

        /// The prize for a uniform number u in [0, 1), by weight.
        public static int Pick(double u)
        {
            int total = 0; foreach (var p in Prizes) total += p.Weight;
            double x = Math.Max(0, Math.Min(0.999999, u)) * total;
            for (int i = 0; i < Prizes.Length; i++) { x -= Prizes[i].Weight; if (x < 0) return i; }
            return Prizes.Length - 1;
        }

        public string Serialize() => string.Format(CultureInfo.InvariantCulture, "w{0};{1};{2};{3}", Version, Day, FreeUsed ? 1 : 0, AdsUsed);

        public static LuckyWheel Parse(string s)
        {
            var w = new LuckyWheel();
            var p = (s ?? "").Split(';');
            if (p.Length != 4 || p[0] != "w" + Version) return w;
            if (!int.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var day) || !int.TryParse(p[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out var ads)) return w;
            w.Day = day; w.FreeUsed = p[2] == "1"; w.AdsUsed = Math.Max(0, ads);
            return w;
        }
    }

    /// A count that resets each day (the free-coin chest: five rewarded ads a day).
    public sealed class DailyCap
    {
        public int Day = -1, Used;

        public int Left(int today, int cap) => today > Day ? cap : Math.Max(0, cap - Used);

        public bool Use(int today, int cap)
        {
            if (today > Day) { Day = today; Used = 0; }
            if (Used >= cap) return false;
            Used++; return true;
        }

        public string Serialize() => string.Format(CultureInfo.InvariantCulture, "c1;{0};{1}", Day, Used);

        public static DailyCap Parse(string s)
        {
            var c = new DailyCap();
            var p = (s ?? "").Split(';');
            if (p.Length != 3 || p[0] != "c1") return c;
            if (int.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var d) && int.TryParse(p[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var u)) { c.Day = d; c.Used = Math.Max(0, u); }
            return c;
        }
    }
}
