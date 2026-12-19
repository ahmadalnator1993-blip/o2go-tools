// The day's reasons to come back (round v4, META): the daily shop with rotating offers (#30), the big daily challenge on
// top of the restriction challenge (#33), the play streak with a missed day restorable by a rewarded ad (#34), Mom's
// fridge, one pick of three a day (#50), and the story's steps, so every round moves the chapter on (#24). Days are
// Economy.DayIndex numbers (the phone's local calendar); a clock turned back never opens anything twice.
using System;
using System.Globalization;

namespace MomNext.Core
{
    /// One offer of the daily shop: Count of Item for Price coins (or gems), WasPrice shown struck out.
    public sealed class ShopOffer
    {
        public string Item; public int Count, Price, WasPrice; public bool Gems, Ad;
        public ShopOffer(string item, int count, int price, int was, bool gems) { Item = item; Count = count; Price = price; WasPrice = was; Gems = gems; }
        /// What buying it gives ("coins" is plain coins: Count of them).
        public Prize Prize => Item == "coins" ? new Prize(Count, 0) : Item == "gems" ? new Prize(0, Count) : Prize.Of(Item, Count);
        public int OffPercent => WasPrice > Price && WasPrice > 0 ? (int)Math.Round(100.0 * (WasPrice - Price) / WasPrice) : 0;
    }

    /// «دكانة أبو العبد»: four offers a day, the same on every phone that day. The first is free for one rewarded ad; the
    /// other three are cheaper than usual and each can be bought once. Two new sets a day for five gems each.
    public sealed class DailyShop
    {
        public const string Key = "momnext_meta_shop_v1";
        public const int Slots = 4, RerollGems = 5, MaxRerolls = 2;
        public int Day = -1, Bought, Rerolls;

        static ShopOffer[] Pool => new[]
        {
            new ShopOffer(Stash.Magnet, 2, 220, 320, false), new ShopOffer(Stash.Shield, 2, 260, 380, false),
            new ShopOffer(Stash.RideTrial, 1, 350, 500, false), new ShopOffer(Stash.PremiumChest, 1, 800, 1200, false),
            new ShopOffer(Stash.Magnet, 5, 600, 900, false), new ShopOffer(Stash.Shield, 4, 650, 950, false),
            new ShopOffer(MetaItems.Key, 1, 12, 18, true), new ShopOffer(Stash.PremiumChest, 1, 9, 14, true),
            new ShopOffer("coins", 1200, 8, 12, true), new ShopOffer(Stash.RideTrial, 3, 10, 15, true),
        };
        static ShopOffer[] FreePool => new[]
        {
            new ShopOffer(Stash.Magnet, 1, 0, 0, false) { Ad = true }, new ShopOffer(Stash.Shield, 1, 0, 0, false) { Ad = true },
            new ShopOffer("coins", 150, 0, 0, false) { Ad = true }, new ShopOffer("gems", 2, 0, 0, false) { Ad = true },
        };

        /// The day's offers for a number of new sets taken: [0] free for an ad, then two coin offers and one gem offer.
        public static ShopOffer[] For(int day, int rerolls)
        {
            uint s = MetaRng.Hash(day, rerolls, 0x5348);
            var pool = Pool; var free = FreePool;
            var o = new ShopOffer[Slots];
            o[0] = free[MetaRng.Next(ref s) % (uint)free.Length];
            int coinA = (int)(MetaRng.Next(ref s) % 6), coinB = (int)(MetaRng.Next(ref s) % 5); if (coinB >= coinA) coinB++;
            o[1] = pool[coinA]; o[2] = pool[coinB];
            o[3] = pool[6 + (int)(MetaRng.Next(ref s) % 4)];
            return o;
        }

        public void Roll(int today) { if (today > Day) { Day = today; Bought = 0; Rerolls = 0; } }
        public ShopOffer[] Today(int today) { Roll(today); return For(Day, Rerolls); }
        public bool IsBought(int slot) => (Bought & (1 << slot)) != 0;

        /// Buys a slot (the ad slot only after the caller saw the ad finish). False, with nothing spent, when it was bought
        /// already, the slot is wrong or the coins / gems are short.
        public bool Buy(int today, int slot, ref int coins, ref int gems, out ShopOffer offer)
        {
            offer = null;
            if (today < Day || slot < 0 || slot >= Slots) return false;
            var o = Today(today)[slot];
            if (IsBought(slot)) return false;
            if (!o.Ad)
            {
                if (o.Gems) { if (gems < o.Price) return false; gems -= o.Price; }
                else { if (coins < o.Price) return false; coins -= o.Price; }
            }
            Bought |= 1 << slot; offer = o;
            return true;
        }

        public bool CanReroll(int today, int gems) { Roll(today); return Rerolls < MaxRerolls && gems >= RerollGems; }
        /// Five gems for a new set of offers (twice a day); what was bought stays bought, the new set is all fresh.
        public bool Reroll(int today, ref int gems)
        {
            if (!CanReroll(today, gems)) return false;
            gems -= RerollGems; Rerolls++; Bought &= 1;   // the free slot stays as it was
            return true;
        }

        public string Serialize() => string.Format(CultureInfo.InvariantCulture, "h1;{0};{1};{2}", Day, Bought, Rerolls);
        public static DailyShop Parse(string s)
        {
            var d = new DailyShop(); var p = (s ?? "").Split(';');
            if (p.Length != 4 || p[0] != "h1" || !MetaParse.Int(p[1], out var day)) return d;
            var v = MetaParse.Ints(p, 2, 2); if (v == null) return d;
            d.Day = day; d.Bought = v[0] & ((1 << Slots) - 1); d.Rerolls = Math.Min(MaxRerolls, v[1]);
            return d;
        }
    }

    public enum BigKind { Metres, Coins, Dodges, Jumps, Runs }

    /// «التحدي الكبير» (#33): one big goal a day, counted over all the day's runs. Its big prize waits until today's small
    /// restriction challenge (DailyChallenge) is done too, so the two make one bigger day.
    public sealed class BigDaily
    {
        public const string Key = "momnext_meta_big_v1";
        public static readonly Prize Reward = new Prize(700, 10, MetaItems.Key, 1);
        public int Day = -1, Value; public bool Paid;

        public static BigKind KindFor(int day) => (BigKind)(((day * 2 + 1) % 5 + 5) % 5);
        public static int Target(BigKind k) => k switch { BigKind.Metres => 2500, BigKind.Coins => 300, BigKind.Dodges => 30, BigKind.Jumps => 100, _ => 5 };
        public static string TextKey(BigKind k) => "me_big_" + k.ToString().ToLowerInvariant();
        public BigKind Kind => KindFor(Day);

        public static int ValueOf(BigKind k, RunSummary r) => k switch
        {
            BigKind.Metres => Math.Max(0, r.Metres), BigKind.Coins => Math.Max(0, r.Coins), BigKind.Dodges => Math.Max(0, r.Dodges),
            BigKind.Jumps => Math.Max(0, r.Jumps), _ => 1,
        };

        public void Roll(int today) { if (today > Day) { Day = today; Value = 0; Paid = false; } }
        public bool Full => Value >= Target(Kind);

        /// Adds a finished run (capped at the target).
        public void Add(int today, RunSummary r) { Roll(today); if (today != Day) return; Value = Math.Min(Target(Kind), Value + ValueOf(Kind, r)); }

        public bool Ready(int today, bool smallDone) { Roll(today); return today == Day && !Paid && Full && smallDone; }
        /// Pays once: true when the prize is to be granted now.
        public bool Pay(int today, bool smallDone) { if (!Ready(today, smallDone)) return false; Paid = true; return true; }

        public string Serialize() => string.Format(CultureInfo.InvariantCulture, "g1;{0};{1};{2}", Day, Value, Paid ? 1 : 0);
        public static BigDaily Parse(string s)
        {
            var b = new BigDaily(); var p = (s ?? "").Split(';');
            if (p.Length != 4 || p[0] != "g1" || !MetaParse.Int(p[1], out var day) || !MetaParse.Int(p[2], out var v) || v < 0) return b;
            b.Day = day; b.Value = v; b.Paid = p[3] == "1";
            return b;
        }
    }

    /// «أيام ورا بعض» (#34): days in a row with at least one finished run. Missing exactly one day can be put right on the
    /// day he comes back, with one rewarded ad (or ten gems); a longer break starts over.
    public sealed class PlayStreak
    {
        public const string Key = "momnext_meta_streak_v1";
        public const int RestoreGems = 10;
        public int LastDay = -1000, Count, Best, Saved, SavedDay = -1000, Restores;

        /// The streak as it stands today (0 when it is already broken and not restorable).
        public int Current(int today) => today <= LastDay + 1 ? Count : 0;

        /// A finished run today: true the first time today (the day counts).
        public bool Play(int today)
        {
            if (today <= LastDay) return false;
            if (today == LastDay + 1) Count++;
            else
            {
                if (today == LastDay + 2 && Count > 0) { Saved = Count; SavedDay = today; } else { Saved = 0; SavedDay = -1000; }
                Count = 1;
            }
            LastDay = today; Best = Math.Max(Best, Count);
            return true;
        }

        /// True on the day he came back after missing exactly one day (played today already or not yet).
        public bool CanRestore(int today) => (Saved > 0 && SavedDay == today && LastDay == today) || (Count > 0 && today == LastDay + 2);
        /// The streak he would have back.
        public int RestoreTo(int today) => Saved > 0 && SavedDay == today && LastDay == today ? Saved + 1 + Count : Count + 1;

        /// Puts the missed day right (after the ad or the gems). False when nothing can be restored today.
        public bool Restore(int today)
        {
            if (!CanRestore(today)) return false;
            if (Saved > 0 && SavedDay == today && LastDay == today) { Count = Saved + 1 + Count; Saved = 0; SavedDay = -1000; }   // the missed day counts too
            else { Count++; LastDay = today - 1; }   // not played yet today: yesterday counts, today's run carries on
            Best = Math.Max(Best, Count); Restores++;
            return true;
        }

        /// The day's prize for reaching `count` days: coins every day, more on 3, 7, 14 and 30 days.
        public static Prize ForDay(int count)
        {
            if (count <= 0) return default;
            var p = new Prize(20 + 10 * Math.Min(count - 1, 8), 0);
            if (count == 3) p = p.Plus(new Prize(0, 2));
            else if (count == 7) p = p.Plus(Prize.Of(MetaItems.Key));
            else if (count == 14) p = p.Plus(new Prize(0, 10));
            else if (count == 30 || (count > 30 && count % 30 == 0)) p = p.Plus(new Prize(500, 25, MetaItems.Key, 1));
            return p;
        }
        /// The next milestone after `count` days (3, 7, 14, then every 30).
        public static int NextMilestone(int count) => count < 3 ? 3 : count < 7 ? 7 : count < 14 ? 14 : (count / 30 + 1) * 30;

        public string Serialize() => string.Format(CultureInfo.InvariantCulture, "k1;{0};{1};{2};{3};{4};{5}", LastDay, Count, Best, Saved, SavedDay, Restores);
        public static PlayStreak Parse(string s)
        {
            var k = new PlayStreak(); var p = (s ?? "").Split(';');
            if (p.Length != 7 || p[0] != "k1") return k;
            if (!MetaParse.Int(p[1], out var last) || !MetaParse.Int(p[5], out var sd)) return k;
            var v = MetaParse.Ints(new[] { p[2], p[3], p[4], p[6] }, 0, 4); if (v == null) return k;
            k.LastDay = last; k.Count = v[0]; k.Best = Math.Max(v[0], v[1]); k.Saved = v[2]; k.SavedDay = sd; k.Restores = v[3];
            return k;
        }
    }

    /// «تلاجة الماما» (#50): three covered dishes a day; one pick, then all three are shown. One dish is a small prize,
    /// one a good one and one a big one (sometimes a key); which is which is shuffled by the day.
    public sealed class Fridge
    {
        public const string Key = "momnext_meta_fridge_v1";
        public const int Dishes = 3, Looks = 6;
        public int Day = -1, Pick = -1;

        static readonly Prize[] Small = { new Prize(60, 0), new Prize(80, 0), Prize.Of(Stash.Magnet) };
        static readonly Prize[] Good = { new Prize(200, 0), new Prize(0, 2), Prize.Of(Stash.Shield) };
        static readonly Prize[] Big = { new Prize(500, 0), new Prize(0, 5), Prize.Of(Stash.PremiumChest), Prize.Of(MetaItems.Key) };

        public static Prize[] PrizesFor(int day)
        {
            uint s = MetaRng.Hash(day, 0x46524447);
            var p = new[] { Small[MetaRng.Next(ref s) % (uint)Small.Length], Good[MetaRng.Next(ref s) % (uint)Good.Length], Big[MetaRng.Next(ref s) % (uint)Big.Length] };
            for (int i = Dishes - 1; i > 0; i--) { int j = (int)(MetaRng.Next(ref s) % (uint)(i + 1)); var t = p[i]; p[i] = p[j]; p[j] = t; }
            return p;
        }

        /// Which of the six dish pictures each of the three is (all different).
        public static int[] LooksFor(int day)
        {
            uint s = MetaRng.Hash(day, 0x444953);
            int a = (int)(MetaRng.Next(ref s) % Looks), b = (a + 1 + (int)(MetaRng.Next(ref s) % (Looks - 1))) % Looks;
            var left = new System.Collections.Generic.List<int>();
            for (int i = 0; i < Looks; i++) if (i != a && i != b) left.Add(i);
            return new[] { a, b, left[(int)(MetaRng.Next(ref s) % (uint)left.Count)] };
        }

        public bool Ready(int today) => today > Day;
        public bool Open(int today, int slot, out Prize p)
        {
            p = default;
            if (!Ready(today) || slot < 0 || slot >= Dishes) return false;
            Day = today; Pick = slot; p = PrizesFor(today)[slot];
            return true;
        }

        public string Serialize() => string.Format(CultureInfo.InvariantCulture, "r1;{0};{1}", Day, Pick);
        public static Fridge Parse(string s)
        {
            var f = new Fridge(); var p = (s ?? "").Split(';');
            if (p.Length != 3 || p[0] != "r1" || !MetaParse.Int(p[1], out var d) || !MetaParse.Int(p[2], out var k)) return f;
            f.Day = d; f.Pick = Math.Max(-1, Math.Min(Dishes - 1, k));
            return f;
        }
    }

    /// The story's steps (#24): every finished round that does not win the current chapter moves the kid one step along
    /// the map's road to it (three steps). With all three, Mom is out of breath in that chapter: its runs start with a
    /// head start until it is won. Winning moves the story on by itself (the next chapter opens).
    public sealed class StorySteps
    {
        public const string Key = "momnext_meta_steps_v1";
        public const int Max = 3; public const float HeadStartGap = 15f;
        public int Chapter, Steps;

        public int For(int chapter) => chapter == Chapter ? Steps : 0;
        public bool Helped(int stage, int current) => stage > 0 && stage == current && For(current) >= Max;

        /// A finished round: one step on the current chapter. True when it moved.
        public bool Add(int current)
        {
            if (current <= 0) return false;
            if (current != Chapter) { Chapter = current; Steps = 0; }
            if (Steps >= Max) return false;
            Steps++; return true;
        }

        public string Serialize() => string.Format(CultureInfo.InvariantCulture, "p1;{0};{1}", Chapter, Steps);
        public static StorySteps Parse(string s)
        {
            var t = new StorySteps(); var p = (s ?? "").Split(';');
            if (p.Length != 3 || p[0] != "p1") return t;
            var v = MetaParse.Ints(p, 1, 2); if (v == null) return t;
            t.Chapter = v[0]; t.Steps = Math.Min(Max, v[1]);
            return t;
        }
    }
}
