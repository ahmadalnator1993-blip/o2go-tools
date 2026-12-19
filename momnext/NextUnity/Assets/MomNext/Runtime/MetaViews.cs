using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using MomNext.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MomNext
{
    /// The meta features' saves (Core/Meta*.cs), read once and written on every change.
    public static class MetaStore
    {
        public const int KeyGems = 15;
        static MetaBag _bag; static MetaStats _stats; static DailyShop _shop; static BigDaily _big; static PlayStreak _streak;
        static Fridge _fridge; static StorySteps _steps; static HaraPass _pass; static EventProgress _event; static League _league; static FriendBoard _friends;

        public static MetaBag Bag => _bag ??= MetaBag.Parse(PlayerPrefs.GetString(MetaBag.Key, ""));
        public static MetaStats Stats => _stats ??= MetaStats.Parse(PlayerPrefs.GetString(MetaStats.Key, ""));
        public static DailyShop Shop => _shop ??= DailyShop.Parse(PlayerPrefs.GetString(DailyShop.Key, ""));
        public static BigDaily Big => _big ??= BigDaily.Parse(PlayerPrefs.GetString(BigDaily.Key, ""));
        public static PlayStreak Streak => _streak ??= PlayStreak.Parse(PlayerPrefs.GetString(PlayStreak.Key, ""));
        public static Fridge Fridge => _fridge ??= Fridge.Parse(PlayerPrefs.GetString(Fridge.Key, ""));
        public static StorySteps Steps => _steps ??= StorySteps.Parse(PlayerPrefs.GetString(StorySteps.Key, ""));
        public static HaraPass Pass => _pass ??= HaraPass.Parse(PlayerPrefs.GetString(HaraPass.Key, ""));
        public static EventProgress Event => _event ??= EventProgress.Parse(PlayerPrefs.GetString(EventProgress.Key, ""));
        public static League League => _league ??= League.Parse(PlayerPrefs.GetString(League.Key, ""));
        public static FriendBoard Friends
        {
            get
            {
                if (_friends != null) return _friends;
                _friends = FriendBoard.Parse(PlayerPrefs.GetString(FriendBoard.Key, ""));
                if (_friends.MyId <= 0) { _friends.MyId = FriendBoard.NewId((uint)(DateTime.UtcNow.Ticks ^ (DateTime.UtcNow.Ticks >> 32))); SaveFriends(); }
                return _friends;
            }
        }

        static void Put(string key, string value) { PlayerPrefs.SetString(key, value); PlayerPrefs.Save(); Wallet.Notify(); }
        public static void SaveBag() => Put(MetaBag.Key, Bag.Serialize());
        public static void SaveStats() => Put(MetaStats.Key, Stats.Serialize());
        public static void SaveShop() => Put(DailyShop.Key, Shop.Serialize());
        public static void SaveBig() => Put(BigDaily.Key, Big.Serialize());
        public static void SaveStreak() => Put(PlayStreak.Key, Streak.Serialize());
        public static void SaveFridge() => Put(Fridge.Key, Fridge.Serialize());
        public static void SaveSteps() => Put(StorySteps.Key, Steps.Serialize());
        public static void SavePass() => Put(HaraPass.Key, Pass.Serialize());
        public static void SaveEvent() => Put(EventProgress.Key, Event.Serialize());
        public static void SaveLeague() => Put(League.Key, League.Serialize());
        public static void SaveFriends() => Put(FriendBoard.Key, (_friends ?? new FriendBoard()).Serialize());

        /// After a backup code was restored: read everything again.
        public static void Reload() { _bag = null; _stats = null; _shop = null; _big = null; _streak = null; _fridge = null; _steps = null; _pass = null; _event = null; _league = null; _friends = null; }

        /// Pays a prize: coins and gems to the wallet, keys to the bag, power items to the stash.
        public static void Grant(Prize p)
        {
            if (p.Coins > 0) Wallet.AddCoins(p.Coins);
            if (p.Gems > 0) Wallet.AddGems(p.Gems);
            if (!p.HasItem) return;
            if (p.Item == MetaItems.Key) { Bag.AddKeys(p.Count); Stats.Keys += p.Count; SaveBag(); SaveStats(); }
            else if (MetaItems.IsStash(p.Item)) { CampaignStore.Items.Add(p.Item, p.Count); CampaignStore.Save(); }
        }

        public static bool SpendGems(int n)
        {
            var b = HeroStore.Book;
            if (n < 0 || b.Gems < n) return false;
            b.Gems -= n; HeroStore.Save(); Wallet.Notify();
            return true;
        }

        public static string MyCode(int best) => FriendCode.Encode(Friends.MyId, Math.Max(0, best));
        public static bool PassOwned { get { try { return Money.SeasonPass; } catch { return false; } } }
    }

    /// The meta screens (round v4), in the menus' own style: the "Every day" hub and, from it, the streak, Mom's fridge,
    /// the daily shop, the big challenge, the weekly event, the Hara pass, Teta's big chest, the league, the friends board
    /// and the stats; the surprise boxes over the result screen; the story's steps on the map; and "beat my score".
    public static class MetaViews
    {
        static int Today => Loadout.Today;
        static int Week => WeeklyLadder.ThisWeek();
        static readonly Color Muted = new Color(.45f, .32f, .22f);

        // ---------- helpers ----------

        static GameObject Pop(MenuHub hub, string name, string title, Color c, Vector2 min, Vector2 max, out RectTransform body, Action closed = null)
        {
            GameObject pop = null;
            pop = UiKit.Popup(hub.Root, name, title, c, min, max, () => hub.Close(pop), out body);
            if (closed != null) pop.AddComponent<OnDestroyHook>().Do = closed;
            return pop;
        }

        static string Pz(MenuHub hub, Prize p) => MetaText.Prize(p, hub.Lang);

        public static string ItemIcon(string item) => item == MetaItems.Key ? "lock" : item == Stash.Magnet ? "magnet" : item == Stash.Shield ? "shield"
            : item == Stash.RideTrial ? "scooter" : item == Stash.PremiumChest ? "gift" : item == "gems" ? "gem" : "coins_pile";
        static string PrizeIcon(Prize p) => p.HasItem ? ItemIcon(p.Item) : p.Gems > 0 ? "gem" : "coins_pile";

        static Text Line(RectTransform p, string name, float y0, float y1, int size, string text, Color? c = null, bool start = false, bool rtl = false)
        {
            var t = UiKit.Dark(p, name, new Vector2(.03f, y0), new Vector2(.97f, y1), size, start ? UiKit.LineStart(rtl) : TextAnchor.MiddleCenter);
            if (c.HasValue) t.color = c.Value;
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 18; t.resizeTextMaxSize = size;
            ArabicLabel.Set(t, text);
            return t;
        }

        static void Yay(MenuHub hub, Transform t) { hub.Sfx("yay", .8f); Haptics.Buzz(); if (t) UiTween.Pop(t, 0, .6f); }

        static void Got(MenuHub hub, Prize p) { MetaStore.Grant(p); hub.Toast(hub.F("me_got", Pz(hub, p))); }

        /// Something in the hub is waiting (the main menu's badge).
        public static bool AnyReady()
        {
            try
            {
                int today = Today;
                if (MetaStore.Fridge.Ready(today)) return true;
                if (MetaStore.Streak.CanRestore(today)) return true;
                if (MetaStore.Bag.CanOpenChest) return true;
                var pass = MetaStore.Pass; pass.Roll(HaraPass.IdOf(DateTime.UtcNow));
                if (pass.Ready(MetaStore.PassOwned) > 0) return true;
                return BigReady(today);
            }
            catch (Exception e) { Debug.LogWarning("[MomNext] meta badge: " + e.Message); return false; }
        }

        static bool SmallDone(int today) { var c = DailyChallenge.Parse(PlayerPrefs.GetString(DailyChallenge.Key, "")); c.Roll(today); return c.Paid; }
        static bool BigReady(int today) => MetaStore.Big.Ready(today, SmallDone(today));

        // ---------- the hub ----------

        public static GameObject Hub(MenuHub hub)
        {
            bool rtl = hub.Rtl;
            var pop = Pop(hub, "MetaHub", hub.T("me_hub"), UiKit.Pink, new Vector2(.03f, .05f), new Vector2(.97f, .9f), out var body);
            var area = UiKit.Rect("Area", body, Vector2.zero, Vector2.one);
            Action draw = null;
            draw = () =>
            {
                if (!area) return;
                AlbumKit.Clear(area);
                int today = Today; var l = hub.Lang;
                var k = MetaStore.Streak; var fr = MetaStore.Fridge; var bag = MetaStore.Bag; var big = MetaStore.Big; big.Roll(today);
                var pass = MetaStore.Pass; pass.Roll(HaraPass.IdOf(DateTime.UtcNow)); bool owned = MetaStore.PassOwned;
                var theme = WeeklyEvent.Current; var ev = MetaStore.Event; ev.Roll(Week);
                var lg = MetaStore.League; int best = hub.Game ? hub.Game.BestMetres : 0; var fb = MetaStore.Friends;
                var rows = new List<(string name, string icon, string title, string sub, bool ready, Color c, Func<GameObject> open)>
                {
                    ("Streak", "flame", hub.F("me_streak_days", k.Current(today)), k.CanRestore(today) ? hub.F("me_streak_broken", k.RestoreTo(today)) : k.LastDay == today ? hub.T("me_streak_today") : hub.T("me_streak_play"),
                        k.CanRestore(today), UiKit.Orange, () => Streak(hub, draw)),
                    ("Fridge", "food", hub.T("me_fridge"), fr.Ready(today) ? hub.T("me_fridge_sub") : hub.T("me_fridge_done"), fr.Ready(today), UiKit.Sky, () => FridgeView(hub, draw)),
                    ("Shop", "cart", hub.T("me_shop"), hub.T("me_shop_sub"), false, UiKit.Leaf, () => Shop(hub, draw)),
                    ("Big", "trophy", hub.T("me_big"), UiText.Format(BigDaily.TextKey(big.Kind), l, BigDaily.Target(big.Kind)) + "  " + hub.F("me_big_progress", big.Value, BigDaily.Target(big.Kind)),
                        BigReady(today), UiKit.Red, () => Big(hub, draw)),
                    ("Event", "star", hub.T(theme.Key), hub.F("me_ev_points", ev.Points) + "  ·  " + hub.F("me_ev_days", WeeklyEvent.DaysLeft(DateTime.UtcNow)), false, UiKit.Purple, () => EventView(hub, draw)),
                    ("Pass", "crown", hub.T("me_pass"), hub.F("me_pass_tier", pass.Tier, HaraPass.Tiers) + "  ·  " + hub.F("me_pass_days", HaraPass.DaysLeft(DateTime.UtcNow)),
                        pass.Ready(owned) > 0, UiKit.Sun, () => Pass(hub, draw)),
                    ("Chest", "gift", hub.T("me_chest"), hub.F("me_chest_keys", bag.Keys, MetaBag.KeysPerChest), bag.CanOpenChest, UiKit.Pink, () => Chest(hub, draw)),
                    ("League", "crown", hub.T(League.TierKey(lg.Tier)), hub.F("me_lg_week", lg.Week == Week ? lg.Beaten : 0, WeeklyLadder.Count), false, UiKit.Orange, () => LeagueView(hub, draw)),
                    ("Friends", "hand", hub.T("me_friends"), fb.Friends.Count > 0 ? hub.F("me_fr_place", fb.Place(best), fb.Friends.Count + 1) : hub.T("me_fr_sub"), false, UiKit.Sky, () => Friends(hub, draw)),
                    ("Stats", "info", hub.T("me_stats"), hub.T("me_st_runs") + ": " + UiKit.Num(MetaStore.Stats.Runs), false, UiKit.Slate, () => Stats(hub)),
                };
                int n = rows.Count;
                var content = AlbumKit.Scroll(area, "List", Vector2.zero, Vector2.one, n, 170);
                for (int i = 0; i < n; i++)
                {
                    var r = rows[i];
                    float y1 = 1f - (float)i / n, y0 = 1f - (float)(i + 1) / n;
                    var card = MenuRow.Card(content, r.name, y0 + .004f, y1 - .004f, r.icon, r.title, r.sub, rtl, .68f);
                    var b = MenuRow.End(card, "Open", r.ready ? UiKit.Leaf : r.c, r.ready ? hub.T("me_ready") : hub.T("me_open"), null, rtl, .28f, 30);
                    var open = r.open;
                    b.onClick.AddListener(() => hub.Push(open()));
                    if (r.ready) UiKit.Badge(b.transform);
                }
                int kk = 0; foreach (Transform t in content) UiTween.Pop(t, .03f + .03f * kk++, .7f);
            };
            draw();
            return pop;
        }

        // ---------- the streak (#34) ----------

        public static GameObject Streak(MenuHub hub, Action changed = null)
        {
            bool rtl = hub.Rtl;
            var pop = Pop(hub, "MetaStreak", hub.T("me_streak"), UiKit.Orange, new Vector2(.06f, .2f), new Vector2(.94f, .8f), out var body, changed);
            var area = UiKit.Rect("Area", body, Vector2.zero, Vector2.one);
            Action draw = null;
            draw = () =>
            {
                if (!area) return;
                AlbumKit.Clear(area);
                int today = Today; var k = MetaStore.Streak; int cur = k.Current(today);
                UiKit.Icon(area, "Flame", "flame", new Vector2(.36f, .7f), new Vector2(.64f, .98f)).gameObject.AddComponent<UiPulse>().Amount = .05f;
                var big = UiKit.Title(area, "Count", new Vector2(.05f, .58f), new Vector2(.95f, .72f), 72, UiKit.Sun);
                ArabicLabel.Set(big, hub.F("me_streak_days", cur));
                Line(area, "Best", .51f, .58f, 30, hub.F("me_streak_best", Math.Max(k.Best, cur)), Muted);
                // the last seven days as dots
                for (int i = 0; i < 7; i++)
                {
                    int day = today - 6 + i;
                    bool on = day <= k.LastDay && day > k.LastDay - k.Count;
                    var d = UiKit.Img(area, "Day" + i, Vector2.zero, Vector2.one, on ? UiKit.Orange : new Color(.8f, .72f, .62f));
                    d.sprite = UiKit.Spr("ui_circle"); d.preserveAspect = true;
                    float x = .12f + i * .11f;
                    UiKit.At(d.rectTransform, new Vector2(x, .41f), new Vector2(x + .09f, .49f), rtl);
                    if (day == today) UiKit.At(UiKit.Icon(d.transform, "Today", on ? "check" : "play", Vector2.zero, Vector2.one), new Vector2(.2f, .2f), new Vector2(.8f, .8f), false);
                }
                int next = PlayStreak.NextMilestone(cur);
                Line(area, "Next", .32f, .4f, 30, hub.F("me_streak_next", next - cur, Pz(hub, PlayStreak.ForDay(next))));
                if (k.CanRestore(today))
                {
                    Line(area, "Broken", .22f, .31f, 30, hub.F("me_streak_broken", k.RestoreTo(today)), new Color(.8f, .25f, .2f));
                    var ad = UiKit.Btn(area, "Ad", Vector2.zero, Vector2.one, UiKit.Purple, 32);
                    UiKit.At((RectTransform)ad.transform, new Vector2(.02f, .02f), new Vector2(.54f, .19f), rtl);
                    UiKit.Icon(ad.transform, "Icon", "tv", new Vector2(.03f, .16f), new Vector2(.2f, .9f));
                    UiKit.Label(ad, hub.T("me_streak_ad"));
                    ad.onClick.AddListener(() =>
                    {
                        if (!Money.AdReady) { hub.Toast(hub.T("m_ad_not_ready")); return; }
                        Money.Rewarded(RewardPlacements.StreakRestore, ok => { if (ok) Restore(hub, draw); });
                    });
                    var gems = UiKit.Btn(area, "Gems", Vector2.zero, Vector2.one, Wallet.Gems >= PlayStreak.RestoreGems ? UiKit.Leaf : UiKit.Slate, 32);
                    UiKit.At((RectTransform)gems.transform, new Vector2(.56f, .02f), new Vector2(.98f, .19f), rtl);
                    UiKit.Icon(gems.transform, "Icon", "gem", new Vector2(.03f, .16f), new Vector2(.22f, .9f));
                    UiKit.Label(gems, hub.F("me_streak_gems", PlayStreak.RestoreGems));
                    gems.onClick.AddListener(() =>
                    {
                        if (!MetaStore.SpendGems(PlayStreak.RestoreGems)) { hub.Toast(hub.T("me_need_gems")); return; }
                        Restore(hub, draw);
                    });
                }
                else Line(area, "Today", .1f, .3f, 32, k.LastDay == today ? hub.T("me_streak_today") : hub.T("me_streak_play"), k.LastDay == today ? new Color(.2f, .55f, .2f) : (Color?)null);
            };
            draw();
            return pop;
        }

        static void Restore(MenuHub hub, Action draw)
        {
            var k = MetaStore.Streak;
            if (!k.Restore(Today)) return;
            MetaStore.SaveStreak();
            hub.Toast(hub.F("me_streak_back", k.Count)); hub.Sfx("yay", .8f);
            draw?.Invoke();
        }

        // ---------- Mom's fridge (#50) ----------

        public static GameObject FridgeView(MenuHub hub, Action changed = null)
        {
            bool rtl = hub.Rtl;
            var pop = Pop(hub, "MetaFridge", hub.T("me_fridge"), UiKit.Sky, new Vector2(.06f, .1f), new Vector2(.94f, .86f), out var body, changed);
            var area = UiKit.Rect("Area", body, Vector2.zero, Vector2.one);
            Action draw = null;
            draw = () =>
            {
                if (!area) return;
                AlbumKit.Clear(area);
                int today = Today; var f = MetaStore.Fridge; bool ready = f.Ready(today);
                int shown = ready ? today : f.Day;
                var prizes = Fridge.PrizesFor(shown); var looks = Fridge.LooksFor(shown);
                var sub = Line(area, "Sub", .9f, .99f, 30, ready ? hub.T("me_fridge_sub") : hub.T("me_fridge_done"), Muted);
                sub.font = ArabicLabel.Font;
                // the fridge: a tall white box with a handle and three shelves
                var box = UiKit.Panel(area, "Fridge", new Vector2(.12f, .14f), new Vector2(.88f, .88f), new Color(.93f, .97f, 1f)).rectTransform;
                var handle = UiKit.Img(box, "Handle", Vector2.zero, Vector2.one, new Color(.7f, .76f, .84f));
                UiKit.At(handle.rectTransform, new Vector2(.9f, .35f), new Vector2(.94f, .65f), rtl);
                for (int i = 0; i < Fridge.Dishes; i++)
                {
                    int slot = i;
                    float y1 = .96f - i * .31f, y0 = y1 - .27f;
                    var shelf = UiKit.Img(box, "Shelf" + i, new Vector2(.06f, y0 - .015f), new Vector2(.86f, y0), new Color(.72f, .82f, .92f));
                    bool open = !ready;
                    bool mine = open && f.Pick == i;
                    var b = UiKit.Btn(box, "Dish" + i, new Vector2(.08f, y0 + .01f), new Vector2(.84f, y1), mine ? UiKit.Sun : open ? new Color(.85f, .82f, .78f) : UiKit.Orange, 34);
                    UiKit.Icon(b.transform, "Icon", open ? PrizeIcon(prizes[i]) : "food", new Vector2(.03f, .12f), new Vector2(.24f, .9f));
                    var t = b.GetComponentInChildren<Text>(); t.rectTransform.anchorMin = new Vector2(.24f, .1f); t.rectTransform.anchorMax = new Vector2(.98f, .92f);
                    t.resizeTextForBestFit = true; t.resizeTextMinSize = 18; t.resizeTextMaxSize = 34;
                    UiKit.Label(b, open ? Pz(hub, prizes[i]) : hub.T("me_dish_" + looks[i]));
                    if (!open)
                    {
                        b.gameObject.AddComponent<UiBob>().Pixels = 4;
                        b.onClick.AddListener(() =>
                        {
                            if (!MetaStore.Fridge.Open(Today, slot, out var p)) return;
                            MetaStore.SaveFridge(); MetaStore.Stats.Fridges++; MetaStore.SaveStats();
                            MetaStore.Grant(p);
                            hub.Toast(hub.F("me_fridge_got", Pz(hub, p)));
                            hub.Sfx("yay", .8f); Haptics.Buzz();
                            draw();
                        });
                    }
                    else b.interactable = mine;
                }
                if (!ready && f.Pick >= 0)
                {
                    var others = new List<string>();
                    for (int i = 0; i < Fridge.Dishes; i++) if (i != f.Pick) others.Add(Pz(hub, prizes[i]));
                    Line(area, "Got", .07f, .13f, 30, hub.F("me_fridge_got", Pz(hub, prizes[f.Pick])), new Color(.2f, .5f, .2f));
                    Line(area, "Others", 0f, .07f, 24, hub.F("me_fridge_other", string.Join(" · ", others)), Muted).font = ArabicLabel.Font;
                }
            };
            draw();
            return pop;
        }

        // ---------- the daily shop (#30) ----------

        public static GameObject Shop(MenuHub hub, Action changed = null)
        {
            bool rtl = hub.Rtl;
            var pop = Pop(hub, "MetaShop", hub.T("me_shop"), UiKit.Leaf, new Vector2(.03f, .12f), new Vector2(.97f, .86f), out var body, changed);
            var area = UiKit.Rect("Area", body, Vector2.zero, Vector2.one);
            Action draw = null;
            draw = () =>
            {
                if (!area) return;
                AlbumKit.Clear(area);
                int today = Today; var shop = MetaStore.Shop; var offers = shop.Today(today);
                var coins = UiKit.Pill(area, "Coins", "coin", Vector2.zero, Vector2.one); coins.text = UiKit.Num(Wallet.Coins);
                UiKit.At((RectTransform)coins.transform.parent, new Vector2(.04f, .91f), new Vector2(.46f, .99f), rtl);
                var gems = UiKit.Pill(area, "Gems", "gem", Vector2.zero, Vector2.one); gems.text = UiKit.Num(Wallet.Gems);
                UiKit.At((RectTransform)gems.transform.parent, new Vector2(.54f, .91f), new Vector2(.96f, .99f), rtl);
                float h = .17f;
                for (int i = 0; i < offers.Length; i++)
                {
                    int slot = i; var o = offers[i]; bool bought = shop.IsBought(i);
                    float y1 = .89f - i * (h + .012f), y0 = y1 - h;
                    string title = o.Item == "coins" ? hub.F("me_prize_coins", UiKit.Num(o.Count)) : o.Item == "gems" ? hub.F("me_prize_gems", o.Count)
                        : o.Count > 1 ? hub.F("me_prize_items", hub.T(MetaText.ItemKey(o.Item)), o.Count) : hub.T(MetaText.ItemKey(o.Item));
                    string sub = o.Ad ? hub.T("me_shop_free") : hub.F("me_shop_was", UiKit.Num(o.WasPrice), o.OffPercent);
                    var card = MenuRow.Card(area, "Offer" + i, y0, y1, ItemIcon(o.Item), title, sub, rtl, .62f);
                    if (bought) { MenuRow.End(card, "Bought", UiKit.Slate, hub.T("me_shop_bought"), "check", rtl, .34f, 28).interactable = false; continue; }
                    if (o.Ad)
                    {
                        MenuRow.End(card, "Ad", UiKit.Purple, hub.T("me_pass_free"), "tv", rtl, .34f, 30).onClick.AddListener(() =>
                        {
                            if (!Money.AdReady) { hub.Toast(hub.T("m_ad_not_ready")); return; }
                            Money.Rewarded(RewardPlacements.ShopFree, ok =>
                            {
                                if (!ok) return;
                                int c = 0, g = 0;
                                if (!MetaStore.Shop.Buy(Today, slot, ref c, ref g, out var got)) return;
                                MetaStore.SaveShop(); Got(hub, got.Prize); hub.Sfx("yay", .7f); draw();
                            });
                        });
                        continue;
                    }
                    bool can = o.Gems ? Wallet.Gems >= o.Price : Wallet.Coins >= o.Price;
                    MenuRow.End(card, "Buy", can ? UiKit.Leaf : UiKit.Slate, UiKit.Num(o.Price), o.Gems ? "gem" : "coin", rtl, .34f, 32).onClick.AddListener(() =>
                    {
                        if (o.Gems ? Wallet.Gems < o.Price : Wallet.Coins < o.Price) { hub.Toast(hub.T(o.Gems ? "me_need_gems" : "me_need_coins")); return; }
                        if (MetaStore.Shop.IsBought(slot)) return;
                        bool paid = o.Gems ? MetaStore.SpendGems(o.Price) : Wallet.SpendCoins(o.Price);
                        if (!paid) return;
                        int c = int.MaxValue / 2, g = int.MaxValue / 2;
                        MetaStore.Shop.Buy(Today, slot, ref c, ref g, out _);
                        MetaStore.SaveShop(); Got(hub, o.Prize); hub.Sfx("yay", .6f); Haptics.Buzz(); draw();
                    });
                }
                bool canRe = shop.CanReroll(today, Wallet.Gems);
                var re = UiKit.Btn(area, "Reroll", Vector2.zero, Vector2.one, canRe ? UiKit.Purple : UiKit.Slate, 32);
                UiKit.At((RectTransform)re.transform, new Vector2(.12f, .1f), new Vector2(.88f, .19f), rtl);
                UiKit.Icon(re.transform, "Icon", "replay", new Vector2(.03f, .16f), new Vector2(.16f, .9f));
                UiKit.Label(re, hub.F("me_shop_reroll", DailyShop.RerollGems));
                re.interactable = shop.Rerolls < DailyShop.MaxRerolls;
                re.onClick.AddListener(() =>
                {
                    if (Wallet.Gems < DailyShop.RerollGems) { hub.Toast(hub.T("me_need_gems")); return; }
                    if (!MetaStore.Shop.CanReroll(Today, Wallet.Gems) || !MetaStore.SpendGems(DailyShop.RerollGems)) return;
                    int g = int.MaxValue / 2; MetaStore.Shop.Reroll(Today, ref g);
                    MetaStore.SaveShop(); hub.Sfx("pick", .7f); draw();
                });
                Line(area, "Note", 0f, .085f, 26, hub.T("me_shop_tomorrow"), Muted).font = ArabicLabel.Font;
                int kk = 0; foreach (Transform t in area) UiTween.Pop(t, .02f + .03f * kk++, .75f);
            };
            draw();
            return pop;
        }

        // ---------- the big challenge (#33) ----------

        public static GameObject Big(MenuHub hub, Action changed = null)
        {
            bool rtl = hub.Rtl;
            var pop = Pop(hub, "MetaBig", hub.T("me_big"), UiKit.Red, new Vector2(.06f, .22f), new Vector2(.94f, .78f), out var body, changed);
            var area = UiKit.Rect("Area", body, Vector2.zero, Vector2.one);
            Action draw = null;
            draw = () =>
            {
                if (!area) return;
                AlbumKit.Clear(area);
                int today = Today; var l = hub.Lang; var big = MetaStore.Big; big.Roll(today);
                var small = DailyChallenge.Parse(PlayerPrefs.GetString(DailyChallenge.Key, "")); small.Roll(today);
                int target = BigDaily.Target(big.Kind);
                UiKit.Icon(area, "Icon", "trophy", new Vector2(.4f, .76f), new Vector2(.6f, .99f));
                Line(area, "Goal", .62f, .76f, 46, UiText.Format(BigDaily.TextKey(big.Kind), l, UiKit.Num(target)));
                var meter = UiKit.Meter(area, "Meter", new Vector2(.08f, .53f), new Vector2(.92f, .6f), UiKit.Red);
                UiKit.SetMeter(meter, target > 0 ? (float)big.Value / target : 0);
                Line(area, "Value", .45f, .53f, 30, hub.F("me_big_progress", UiKit.Num(big.Value), UiKit.Num(target)), Muted);
                string smallText = small.Paid ? hub.T("me_big_small_ok")
                    : hub.T("me_big_small") + ": " + UiText.Format(DailyChallenge.TextKey(small.Kind), l, DailyChallenge.Target(small.Kind)) + " (" + small.Progress + "/" + DailyChallenge.Target(small.Kind) + ")";
                Line(area, "Small", .33f, .44f, 28, smallText, small.Paid ? new Color(.2f, .55f, .2f) : (Color?)null).font = ArabicLabel.Font;
                Line(area, "Prize", .22f, .32f, 32, hub.F("me_big_prize", Pz(hub, BigDaily.Reward)));
                if (big.Paid) { Line(area, "Paid", .02f, .18f, 36, hub.T("me_big_paid"), new Color(.2f, .55f, .2f)); return; }
                bool ready = big.Ready(today, small.Paid);
                var b = UiKit.Btn(area, "Claim", Vector2.zero, Vector2.one, ready ? UiKit.Leaf : UiKit.Slate, 40);
                UiKit.At((RectTransform)b.transform, new Vector2(.18f, .03f), new Vector2(.82f, .19f), rtl);
                UiKit.Label(b, hub.T("me_big_claim"));
                b.interactable = ready;
                if (ready) b.gameObject.AddComponent<UiPulse>().Amount = .04f;
                b.onClick.AddListener(() =>
                {
                    var bd = MetaStore.Big;
                    if (!bd.Pay(Today, SmallDone(Today))) return;
                    MetaStore.SaveBig(); Got(hub, BigDaily.Reward); Yay(hub, area); draw();
                });
            };
            draw();
            return pop;
        }

        // ---------- the weekly event (#32) ----------

        public static GameObject EventView(MenuHub hub, Action changed = null)
        {
            bool rtl = hub.Rtl; var l = hub.Lang;
            var pop = Pop(hub, "MetaEvent", hub.T("me_ev"), UiKit.Purple, new Vector2(.05f, .14f), new Vector2(.95f, .84f), out var body, changed);
            var t = WeeklyEvent.Current; var ev = MetaStore.Event; ev.Roll(Week);
            var name = UiKit.Title(body, "Name", new Vector2(.03f, .86f), new Vector2(.97f, .99f), 64, UiKit.Sun);
            ArabicLabel.Set(name, hub.T(t.Key));
            Line(body, "Sub", .78f, .86f, 30, hub.T(t.SubKey)).font = ArabicLabel.Font;
            Line(body, "Mul", .7f, .78f, 28, hub.F("me_ev_mul", hub.T(t.TokenKey), t.MaxMul.ToString("0.0", CultureInfo.InvariantCulture)), Muted).font = ArabicLabel.Font;
            Line(body, "Points", .61f, .7f, 40, hub.F("me_ev_points", UiKit.Num(ev.Points)));
            for (int i = 0; i < WeeklyEvent.Goals.Length; i++)
            {
                float y1 = .6f - i * .15f, y0 = y1 - .135f;
                bool paid = (ev.Paid & (1 << i)) != 0;
                var card = MenuRow.Card(body, "Goal" + i, y0, y1, PrizeIcon(WeeklyEvent.Prizes[i]), Pz(hub, WeeklyEvent.Prizes[i]), hub.F("me_ev_goal", UiKit.Num(WeeklyEvent.Goals[i])), rtl, .66f);
                var m = UiKit.Meter(card, "Meter", Vector2.zero, Vector2.one, paid ? UiKit.Leaf : UiKit.Purple);
                UiKit.At((RectTransform)m.transform.parent, new Vector2(.7f, .3f), new Vector2(.97f, .7f), rtl);
                UiKit.SetMeter(m, paid ? 1 : Mathf.Clamp01((float)ev.Points / WeeklyEvent.Goals[i]));
                if (paid) UiKit.At(UiKit.Icon(card, "Paid", "check", Vector2.zero, Vector2.one), new Vector2(.8f, .2f), new Vector2(.9f, .8f), rtl);
            }
            Line(body, "Days", .07f, .14f, 30, hub.F("me_ev_days", WeeklyEvent.DaysLeft(DateTime.UtcNow)));
            Line(body, "Next", 0f, .07f, 26, hub.F("me_ev_next", hub.T(WeeklyEvent.For(Week + 1).Key)), Muted);
            int kk = 0; foreach (Transform c in body) UiTween.Pop(c, .03f + .03f * kk++, .75f);
            return pop;
        }

        // ---------- the Hara pass (#31) ----------

        public static GameObject Pass(MenuHub hub, Action changed = null)
        {
            bool rtl = hub.Rtl;
            var pop = Pop(hub, "MetaPass", hub.T("me_pass"), UiKit.Sun, new Vector2(.02f, .04f), new Vector2(.98f, .9f), out var body, changed);
            var area = UiKit.Rect("Area", body, Vector2.zero, Vector2.one);
            Action draw = null; Action<string> bought = null;
            draw = () =>
            {
                if (!area) return;
                AlbumKit.Clear(area);
                var p = MetaStore.Pass; p.Roll(HaraPass.IdOf(DateTime.UtcNow)); bool owned = MetaStore.PassOwned;
                Line(area, "Tier", .935f, .995f, 40, hub.F("me_pass_tier", p.Tier, HaraPass.Tiers) + "   ·   " + hub.F("me_pass_days", HaraPass.DaysLeft(DateTime.UtcNow)));
                var meter = UiKit.Meter(area, "Xp", new Vector2(.06f, .9f), new Vector2(.94f, .93f), UiKit.Sun);
                UiKit.SetMeter(meter, p.TierFraction);
                Line(area, "Xp", .865f, .9f, 22, hub.T("me_pass_xp"), Muted).font = ArabicLabel.Font;
                if (owned) Line(area, "Owned", .8f, .86f, 30, hub.T("me_pass_owned"), new Color(.65f, .45f, .05f));
                else
                {
                    var buy = UiKit.Btn(area, "Buy", Vector2.zero, Vector2.one, UiKit.Purple, 30);
                    UiKit.At((RectTransform)buy.transform, new Vector2(.06f, .8f), new Vector2(.94f, .86f), rtl);
                    UiKit.Icon(buy.transform, "Icon", "crown", new Vector2(.02f, .1f), new Vector2(.12f, .92f));
                    UiKit.Label(buy, hub.T("me_pass_buy") + "  ·  " + Money.Price(Economy.SeasonPass));
                    buy.onClick.AddListener(() => Money.Buy(Economy.SeasonPass, ok => { if (ok) { hub.Toast(hub.T("me_pass_owned")); draw(); } }));
                }
                // column heads
                var hf = UiKit.Dark(area, "HeadFree", Vector2.zero, Vector2.one, 30); UiKit.At(hf, new Vector2(.14f, .755f), new Vector2(.56f, .795f), rtl); ArabicLabel.Set(hf, hub.T("me_pass_free"));
                var hp = UiKit.Dark(area, "HeadPaid", Vector2.zero, Vector2.one, 30); UiKit.At(hp, new Vector2(.58f, .755f), new Vector2(1f, .795f), rtl); ArabicLabel.Set(hp, "★ " + hub.T("me_pass_paid"));
                hp.color = new Color(.65f, .45f, .05f);
                var content = AlbumKit.Scroll(area, "Tiers", new Vector2(0, .06f), new Vector2(1, .75f), HaraPass.Tiers, 150);
                for (int i = 0; i < HaraPass.Tiers; i++)
                {
                    int tier = i + 1;
                    float y1 = 1f - (float)i / HaraPass.Tiers, y0 = 1f - (float)(i + 1) / HaraPass.Tiers;
                    bool reached = tier <= p.Tier;
                    var row = (RectTransform)UiKit.Row(content, "T" + tier, new Vector2(0, y0 + .002f), new Vector2(1, y1 - .002f), reached ? UiKit.CreamDark : new Color(.88f, .84f, .8f)).transform;
                    var num = UiKit.Title(row, "N", Vector2.zero, Vector2.one, 40, reached ? UiKit.Sun : new Color(.7f, .66f, .62f));
                    UiKit.At(num, new Vector2(.0f, .1f), new Vector2(.13f, .9f), rtl); num.text = tier.ToString(CultureInfo.InvariantCulture);
                    Cell(hub, row, tier, false, new Vector2(.14f, .08f), new Vector2(.565f, .92f), p, owned, rtl, draw);
                    Cell(hub, row, tier, true, new Vector2(.575f, .08f), new Vector2(.995f, .92f), p, owned, rtl, draw);
                }
                // scroll to the first tier with something to take (or the current one)
                int focus = 1; for (int t = 1; t <= p.Tier; t++) if (p.CanClaim(t, false, owned) || p.CanClaim(t, true, owned)) { focus = t; break; } else focus = Math.Min(HaraPass.Tiers, p.Tier + 1);
                content.anchoredPosition = new Vector2(0, Mathf.Max(0, (focus - 2) * 150f));
                Line(area, "Note", 0f, .055f, 22, hub.T("me_pass_note"), Muted).font = ArabicLabel.Font;
            };
            bought = id => { if (id == Economy.SeasonPass && area) draw(); };
            Money.Purchased += bought;
            pop.AddComponent<OnDestroyHook>().Do = () => Money.Purchased -= bought;
            draw();
            return pop;
        }

        static void Cell(MenuHub hub, RectTransform row, int tier, bool paid, Vector2 min, Vector2 max, HaraPass p, bool owned, bool rtl, Action draw)
        {
            var prize = paid ? HaraPass.PaidAt(tier) : HaraPass.FreeAt(tier);
            var cell = (RectTransform)UiKit.Row(row, paid ? "Paid" : "Free", Vector2.zero, Vector2.one, paid ? new Color(1f, .9f, .62f) : new Color(1f, .97f, .9f)).transform;
            UiKit.At(cell, min, max, rtl);
            UiKit.At(UiKit.Icon(cell, "Icon", PrizeIcon(prize), Vector2.zero, Vector2.one), new Vector2(.02f, .14f), new Vector2(.2f, .86f), rtl);
            var t = UiKit.Dark(cell, "T", Vector2.zero, Vector2.one, 24, UiKit.LineStart(rtl)); t.font = ArabicLabel.Font;
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 14; t.resizeTextMaxSize = 24;
            UiKit.At(t, new Vector2(.22f, .06f), new Vector2(.6f, .94f), rtl);
            ArabicLabel.Set(t, Pz(hub, prize));
            if (p.Claimed(tier, paid)) { UiKit.At(UiKit.Icon(cell, "Done", "check", Vector2.zero, Vector2.one), new Vector2(.7f, .2f), new Vector2(.9f, .8f), rtl); return; }
            if (paid && !owned) { UiKit.At(UiKit.Icon(cell, "Lock", "lock", Vector2.zero, Vector2.one), new Vector2(.7f, .2f), new Vector2(.9f, .8f), rtl); return; }
            if (tier > p.Tier) return;
            var b = UiKit.Btn(cell, "Claim", Vector2.zero, Vector2.one, UiKit.Leaf, 26);
            UiKit.At((RectTransform)b.transform, new Vector2(.62f, .14f), new Vector2(.98f, .86f), rtl);
            UiKit.Label(b, hub.T("me_pass_claim"));
            b.gameObject.AddComponent<UiPulse>().Amount = .05f;
            b.onClick.AddListener(() =>
            {
                var pp = MetaStore.Pass;
                if (!pp.Claim(tier, paid, MetaStore.PassOwned, out var got)) return;
                MetaStore.SavePass(); Got(hub, got); hub.Sfx("yay", .6f); draw();
            });
        }

        // ---------- Teta's big chest (#28) ----------

        public static GameObject Chest(MenuHub hub, Action changed = null)
        {
            bool rtl = hub.Rtl;
            var pop = Pop(hub, "MetaChest", hub.T("me_chest"), UiKit.Pink, new Vector2(.06f, .2f), new Vector2(.94f, .8f), out var body, changed);
            var area = UiKit.Rect("Area", body, Vector2.zero, Vector2.one);
            Action draw = null;
            draw = () =>
            {
                if (!area) return;
                AlbumKit.Clear(area);
                var bag = MetaStore.Bag;
                var chest = UiKit.Icon(area, "Chest", "gift", new Vector2(.3f, .58f), new Vector2(.7f, .98f));
                if (bag.CanOpenChest) chest.gameObject.AddComponent<UiPulse>().Amount = .07f;
                for (int i = 0; i < MetaBag.KeysPerChest; i++)
                {
                    var key = UiKit.Icon(area, "Key" + i, "lock", Vector2.zero, Vector2.one);
                    float x = .27f + i * .17f;
                    UiKit.At(key.rectTransform, new Vector2(x, .46f), new Vector2(x + .12f, .56f), rtl);
                    key.color = i < bag.Keys ? Color.white : new Color(1, 1, 1, .28f);
                }
                Line(area, "Keys", .38f, .46f, 34, hub.F("me_chest_keys", bag.Keys, MetaBag.KeysPerChest));
                Line(area, "Inside", .3f, .38f, 26, hub.T("me_chest_inside"), Muted).font = ArabicLabel.Font;
                if (bag.CanOpenChest)
                {
                    var open = UiKit.Btn(area, "Open", Vector2.zero, Vector2.one, UiKit.Leaf, 42);
                    UiKit.At((RectTransform)open.transform, new Vector2(.15f, .12f), new Vector2(.85f, .27f), rtl);
                    UiKit.Label(open, hub.T("me_chest_open"));
                    open.gameObject.AddComponent<UiPulse>().Amount = .04f;
                    open.onClick.AddListener(() =>
                    {
                        if (!MetaStore.Bag.OpenChest(UnityEngine.Random.value, out var p)) return;
                        MetaStore.Stats.Chests++; MetaStore.SaveBag(); MetaStore.SaveStats();
                        Got(hub, p); Yay(hub, area); draw();
                    });
                }
                else Line(area, "Need", .14f, .28f, 28, hub.T("me_chest_need"), Muted).font = ArabicLabel.Font;
                var buy = UiKit.Btn(area, "BuyKey", Vector2.zero, Vector2.one, Wallet.Gems >= MetaStore.KeyGems ? UiKit.Purple : UiKit.Slate, 30);
                UiKit.At((RectTransform)buy.transform, new Vector2(.2f, .0f), new Vector2(.8f, .1f), rtl);
                UiKit.Icon(buy.transform, "Icon", "gem", new Vector2(.03f, .14f), new Vector2(.16f, .9f));
                UiKit.Label(buy, hub.F("me_chest_buy_key", MetaStore.KeyGems));
                buy.onClick.AddListener(() =>
                {
                    if (!MetaStore.SpendGems(MetaStore.KeyGems)) { hub.Toast(hub.T("me_need_gems")); return; }
                    MetaStore.Bag.AddKeys(1); MetaStore.SaveBag(); hub.Sfx("pick", .8f); draw();
                });
            };
            draw();
            return pop;
        }

        // ---------- the league (#36) ----------

        /// "Up to the silver league! · Week's prize: ..." for a settled week.
        public static string LeagueLine(League lg, int move, Prize prize, Lang l, bool withPrize)
        {
            string tier = UiText.Get(League.TierKey(lg.Tier), l);
            string s = move > 0 ? UiText.Format("me_lg_moved_up", l, tier) : move < 0 ? UiText.Format("me_lg_moved_down", l, tier) : UiText.Format("me_lg_stayed", l, tier);
            if (withPrize && !prize.Empty) s += "  ·  " + UiText.Format("me_lg_prize", l, MetaText.Prize(prize, l));
            if (withPrize && !prize.Empty) MetaStore.Grant(prize);
            return s;
        }

        static Color TierColour(LeagueTier t) { uint c = UpgradeLook.TierColours[1 + (int)t]; return new Color(((c >> 16) & 255) / 255f, ((c >> 8) & 255) / 255f, (c & 255) / 255f); }

        public static GameObject LeagueView(MenuHub hub, Action changed = null)
        {
            bool rtl = hub.Rtl; var l = hub.Lang;
            var pop = Pop(hub, "MetaLeague", hub.T("me_league"), UiKit.Orange, new Vector2(.05f, .16f), new Vector2(.95f, .82f), out var body, changed);
            int week = Week;
            var lad = WeeklyLadder.Parse(PlayerPrefs.GetString(WeeklyLadder.Key, "")); lad.Roll(week);
            var lg = MetaStore.League;
            string settled = null;
            if (lg.Observe(week, lad.Beaten, out var prize, out var move)) settled = LeagueLine(lg, move, prize, l, true);
            MetaStore.SaveLeague();
            var crown = UiKit.Icon(body, "Crown", "crown", new Vector2(.36f, .74f), new Vector2(.64f, .99f));
            crown.color = TierColour(lg.Tier);
            crown.gameObject.AddComponent<UiBob>().Pixels = 6;
            var name = UiKit.Title(body, "Tier", new Vector2(.03f, .63f), new Vector2(.97f, .75f), 60, TierColour(lg.Tier));
            ArabicLabel.Set(name, hub.T(League.TierKey(lg.Tier)));
            // the three tiers as steps
            for (int i = 0; i < 3; i++)
            {
                var t = (LeagueTier)i;
                var step = UiKit.Img(body, "Step" + i, Vector2.zero, Vector2.one, (int)lg.Tier >= i ? TierColour(t) : new Color(.8f, .75f, .7f));
                step.sprite = UiKit.Spr("ui_pill"); step.type = Image.Type.Sliced;
                float x = .1f + i * .28f;
                UiKit.At(step.rectTransform, new Vector2(x, .555f), new Vector2(x + .24f, .6f + .03f * i), rtl);
            }
            Line(body, "Week", .45f, .54f, 32, hub.F("me_lg_week", lad.Beaten, WeeklyLadder.Count));
            int up = League.UpAt(lg.Tier), keep = League.KeepAt(lg.Tier);
            string goal = lg.Tier == LeagueTier.Gold ? (lad.Beaten >= keep ? hub.T("me_lg_safe") : hub.F("me_lg_keep", keep))
                : lad.Beaten >= up ? hub.T("me_lg_safe") : hub.F("me_lg_up", up) + (keep > 0 && lad.Beaten < keep ? "  ·  " + hub.F("me_lg_keep", keep) : "");
            Line(body, "Goal", .37f, .45f, 30, goal, UiKit.Purple);
            Line(body, "Prize", .3f, .37f, 26, hub.F("me_lg_prize", Pz(hub, League.WeekPrize(lg.Tier, Math.Max(1, lad.Beaten)))), Muted);
            if (settled != null) Line(body, "Settled", .21f, .3f, 28, settled, new Color(.2f, .5f, .2f));
            else if (lg.LastWeek != int.MinValue) Line(body, "Last", .21f, .3f, 26, LeagueLine(lg, lg.LastMove, default, l, false), Muted);
            Line(body, "Rules", .12f, .21f, 24, hub.T("me_lg_rules"), Muted).font = ArabicLabel.Font;
            var b = UiKit.Btn(body, "Ladder", Vector2.zero, Vector2.one, UiKit.Orange, 36);
            UiKit.At((RectTransform)b.transform, new Vector2(.15f, .0f), new Vector2(.85f, .11f), rtl);
            UiKit.Icon(b.transform, "Icon", "trophy", new Vector2(.03f, .14f), new Vector2(.16f, .9f));
            UiKit.Label(b, hub.T("me_lg_ladder"));
            b.onClick.AddListener(() => hub.Push(LadderView.Open(hub)));
            if (settled != null) Yay(hub, name.transform);
            return pop;
        }

        // ---------- friends (#35) and beat my score (#49) ----------

        public static GameObject Friends(MenuHub hub, Action changed = null)
        {
            bool rtl = hub.Rtl;
            var pop = Pop(hub, "MetaFriends", hub.T("me_friends"), UiKit.Sky, new Vector2(.03f, .05f), new Vector2(.97f, .9f), out var body, changed);
            int best = hub.Game ? hub.Game.BestMetres : 0;
            string code = MetaStore.MyCode(best);
            var mine = MenuRow.Card(body, "Mine", .885f, .995f, "hero", hub.F("me_fr_mine", code), hub.T("me_fr_local"), rtl, .56f);
            var copy = UiKit.Btn(mine, "Copy", Vector2.zero, Vector2.one, UiKit.Leaf, 28);
            UiKit.At((RectTransform)copy.transform, new Vector2(.58f, .14f), new Vector2(.77f, .88f), rtl);
            UiKit.Label(copy, hub.T("me_fr_copy"));
            copy.onClick.AddListener(() => hub.Toast(hub.T(AlbumKit.Copy(code) ? "me_fr_copied" : "me_fr_bad")));
            var share = UiKit.Btn(mine, "Share", Vector2.zero, Vector2.one, UiKit.Orange, 26);
            UiKit.At((RectTransform)share.transform, new Vector2(.79f, .14f), new Vector2(.985f, .88f), rtl);
            UiKit.Label(share, hub.T("me_beat_btn"));
            share.onClick.AddListener(() => Share(hub, best, 0));
            // add a friend: his code and the name to show
            var codeBox = UiKit.Rect("CodeBox", body, Vector2.zero, Vector2.one); UiKit.At(codeBox, new Vector2(0, .79f), new Vector2(.5f, .87f), rtl);
            var field = AlbumKit.CodeField(codeBox, "Code", Vector2.zero, Vector2.one, hub.T("me_fr_code_hint"));
            var nameBox = UiKit.Rect("NameBox", body, Vector2.zero, Vector2.one); UiKit.At(nameBox, new Vector2(.52f, .79f), new Vector2(.78f, .87f), rtl);
            var nameField = AlbumKit.CodeField(nameBox, "Name", Vector2.zero, Vector2.one, hub.T("me_fr_name_hint"));
            nameField.characterLimit = FriendBoard.NameMax;
            var add = UiKit.Btn(body, "Add", Vector2.zero, Vector2.one, UiKit.Purple, 32);
            UiKit.At((RectTransform)add.transform, new Vector2(.8f, .79f), new Vector2(1f, .87f), rtl);
            UiKit.Label(add, hub.T("me_fr_add"));
            var info = Line(body, "Info", .73f, .785f, 28, hub.T("me_fr_sub"), Muted); info.font = ArabicLabel.Font;
            var listArea = UiKit.Rect("ListArea", body, new Vector2(0, 0), new Vector2(1, .725f));
            Action draw = null;
            draw = () =>
            {
                if (!listArea) return;
                AlbumKit.Clear(listArea);
                var fb = MetaStore.Friends; var ranked = fb.Ranked(best);
                if (fb.Friends.Count == 0) { Line(listArea, "Empty", .7f, .9f, 30, hub.T("me_fr_empty"), Muted).font = ArabicLabel.Font; }
                int n = ranked.Count;
                var content = AlbumKit.Scroll(listArea, "List", new Vector2(0, 0), new Vector2(1, fb.Friends.Count == 0 ? .68f : 1f), n, 130);
                for (int i = 0; i < n; i++)
                {
                    var f = ranked[i]; bool me = f.Name == null;
                    float y1 = 1f - (float)i / n, y0 = 1f - (float)(i + 1) / n;
                    var row = (RectTransform)UiKit.Row(content, "F" + i, new Vector2(0, y0 + .003f), new Vector2(1, y1 - .003f), me ? new Color(1f, .9f, .6f) : UiKit.CreamDark).transform;
                    var place = UiKit.Title(row, "Place", Vector2.zero, Vector2.one, 44, i == 0 ? UiKit.Sun : UiKit.Sky);
                    UiKit.At(place, new Vector2(.01f, .1f), new Vector2(.12f, .9f), rtl); place.text = (i + 1).ToString(CultureInfo.InvariantCulture);
                    var nm = UiKit.Dark(row, "Name", Vector2.zero, Vector2.one, 36, UiKit.LineStart(rtl)); UiKit.At(nm, new Vector2(.14f, .1f), new Vector2(.62f, .9f), rtl);
                    ArabicLabel.Set(nm, me ? hub.T("me_fr_you") : f.Name);
                    var m = UiKit.Dark(row, "Metres", Vector2.zero, Vector2.one, 36); UiKit.At(m, new Vector2(.62f, .1f), new Vector2(.88f, .9f), rtl);
                    ArabicLabel.Set(m, hub.F("me_fr_m", UiKit.Num(f.Metres)));
                    if (!me)
                    {
                        int id = f.Id;
                        var x = UiKit.IconBtn(row, "Remove", "close", Vector2.zero, Vector2.one, UiKit.Slate);
                        UiKit.At((RectTransform)x.transform.parent, new Vector2(.9f, .2f), new Vector2(.99f, .8f), rtl);
                        x.onClick.AddListener(() => { if (MetaStore.Friends.Remove(id)) { MetaStore.SaveFriends(); draw(); } });
                    }
                }
            };
            add.onClick.AddListener(() =>
            {
                var fb = MetaStore.Friends;
                var res = fb.Add(field.text, nameField.text, Today);
                string nameShown = FriendBoard.CleanName(nameField.text);
                string msg;
                switch (res)
                {
                    case FriendAdd.Added: msg = hub.F("me_fr_added", nameShown.Length > 0 ? nameShown : "#" + fb.Friends.Count); break;
                    case FriendAdd.Updated:
                        {
                            FriendCode.TryDecode(field.text, out var fid, out var fm);
                            var fr = fb.Friends.Find(x => x.Id == fid);
                            msg = hub.F("me_fr_updated", fr != null ? fr.Name : nameShown, UiKit.Num(fm)); break;
                        }
                    case FriendAdd.Same: msg = hub.T("me_fr_same"); break;
                    case FriendAdd.Lower: msg = hub.T("me_fr_lower"); break;
                    case FriendAdd.Self: msg = hub.T("me_fr_self"); break;
                    case FriendAdd.Full: msg = hub.T("me_fr_full"); break;
                    default: msg = hub.T("me_fr_bad"); break;
                }
                ArabicLabel.Set(info, msg); hub.Toast(msg);
                if (res == FriendAdd.Added || res == FriendAdd.Updated) { MetaStore.SaveFriends(); field.text = ""; nameField.text = ""; hub.Sfx("yay", .6f); draw(); }
                else if (res == FriendAdd.Same || res == FriendAdd.Lower) MetaStore.SaveFriends();
            });
            draw();
            return pop;
        }

        /// «تحدّى صاحبك»: the share sheet with the distance, the street's code (endless runs) and the friend code.
        public static void Share(MenuHub hub, int metres, uint seed)
        {
            if (hub == null) return;
            int best = hub.Game ? hub.Game.BestMetres : metres;
            string text = BeatMe.Text(hub.Lang, Math.Max(0, metres), seed, MetaStore.MyCode(best));
            hub.StartCoroutine(ShareLater(hub, text, hub.T("me_beat_title")));
        }

        static IEnumerator ShareLater(MenuHub hub, string text, string title)
        {
            yield return new WaitForEndOfFrame();
            bool ok = ShareKit.ShareScreen(text, title);
#if !UNITY_ANDROID || UNITY_EDITOR
            if (ok && hub) hub.Toast(hub.T("me_fr_copied"));
#endif
            if (!ok && hub) hub.Toast(hub.T("me_fr_bad"));
        }

        // ---------- stats (#38) ----------

        public static GameObject Stats(MenuHub hub)
        {
            bool rtl = hub.Rtl;
            var pop = Pop(hub, "MetaStats", hub.T("me_stats"), UiKit.Slate, new Vector2(.04f, .06f), new Vector2(.96f, .88f), out var body);
            var rows = MetaStore.Stats.Rows(Math.Max(MetaStore.Streak.Best, MetaStore.Streak.Count));
            var content = AlbumKit.Scroll(body, "List", Vector2.zero, Vector2.one, rows.Count, 112);
            for (int i = 0; i < rows.Count; i++)
            {
                float y1 = 1f - (float)i / rows.Count, y0 = 1f - (float)(i + 1) / rows.Count;
                var row = (RectTransform)UiKit.Row(content, "S" + i, new Vector2(0, y0 + .003f), new Vector2(1, y1 - .003f), i % 2 == 0 ? UiKit.CreamDark : new Color(1f, .93f, .8f)).transform;
                var k = UiKit.Dark(row, "K", Vector2.zero, Vector2.one, 32, UiKit.LineStart(rtl)); UiKit.At(k, new Vector2(.04f, .08f), new Vector2(.7f, .92f), rtl);
                ArabicLabel.Set(k, hub.T(rows[i].Key));
                var v = UiKit.Title(row, "V", Vector2.zero, Vector2.one, 40, UiKit.Orange); UiKit.At(v, new Vector2(.7f, .08f), new Vector2(.97f, .92f), rtl);
                v.text = rows[i].Value.ToString("#,0", CultureInfo.InvariantCulture);
            }
            return pop;
        }

        // ---------- the surprise boxes (#27) ----------

        /// Opens the run's boxes: each one shakes, pops and shows its prize; everything is paid at once, so nothing is lost
        /// when the popup is closed early.
        public static GameObject BoxOpen(MenuHub hub, int boxes, int metres)
        {
            bool rtl = hub.Rtl;
            boxes = Mathf.Clamp(boxes, 1, RunLoot.MaxBoxes);
            var pop = Pop(hub, "MetaBoxes", hub.T("me_box_title"), UiKit.Purple, new Vector2(.06f, .26f), new Vector2(.94f, .74f), out var body);
            var prizes = new Prize[boxes];
            for (int i = 0; i < boxes; i++) { prizes[i] = SurpriseBox.Open(UnityEngine.Random.value, metres); MetaStore.Grant(prizes[i]); }
            var bag = MetaStore.Bag; bag.BoxesOpened += boxes; MetaStore.SaveBag();
            MetaStore.Stats.Boxes += boxes; MetaStore.SaveStats();
            Line(body, "Count", .84f, .98f, 34, hub.F("me_box_count", boxes));
            for (int i = 0; i < boxes; i++)
            {
                float w = 1f / boxes, x0 = i * w + .02f, x1 = (i + 1) * w - .02f;
                var slot = UiKit.Rect("Box" + i, body, Vector2.zero, Vector2.one); UiKit.At(slot, new Vector2(x0, .3f), new Vector2(x1, .82f), rtl);
                var icon = UiKit.Icon(slot, "Gift", "gift", new Vector2(.1f, .3f), new Vector2(.9f, 1f));
                var prizeIcon = UiKit.Icon(slot, "Prize", PrizeIcon(prizes[i]), new Vector2(.2f, .38f), new Vector2(.8f, .95f));
                prizeIcon.gameObject.SetActive(false);
                var t = UiKit.Dark(slot, "T", new Vector2(0, 0), new Vector2(1, .3f), 30); t.resizeTextForBestFit = true; t.resizeTextMinSize = 16; t.resizeTextMaxSize = 30;
                ArabicLabel.Set(t, "?");
                float at = .35f + i * .55f; var p = prizes[i];
                UiTween.Rotate(icon.transform, -12, 12, .3f, UiEase.OutCubic, at - .3f);
                UiTween.After(icon, at, () =>
                {
                    if (!icon) return;
                    icon.gameObject.SetActive(false); prizeIcon.gameObject.SetActive(true);
                    UiTween.Pop(prizeIcon.transform, 0, .3f);
                    ArabicLabel.Set(t, Pz(hub, p)); hub.Sfx("pick", .9f);
                });
            }
            var b = UiKit.Btn(body, "Collect", Vector2.zero, Vector2.one, UiKit.Leaf, 42);
            UiKit.At((RectTransform)b.transform, new Vector2(.2f, .02f), new Vector2(.8f, .2f), rtl);
            UiKit.Label(b, hub.T("me_box_collect"));
            b.onClick.AddListener(() => hub.Close(pop));
            UiTween.After(b, .4f + boxes * .55f, () => hub.Sfx("yay", .7f));
            if (bag.CanOpenChest) UiTween.After(b, .8f + boxes * .55f, () => hub.Toast(hub.T("me_res_chest_ready")));
            return pop;
        }

        // ---------- for the capture driver ----------

        /// A save with something on every meta screen: three keys, a five-day streak, pass XP, event points, two friends,
        /// two story steps on the current chapter and a fresh fridge.
        public static void SeedForCapture()
        {
            int t = Loadout.Today, week = Week;
            var b = MetaStore.Bag; if (b.Keys < MetaBag.KeysPerChest) b.AddKeys(MetaBag.KeysPerChest - b.Keys); MetaStore.SaveBag();
            var k = MetaStore.Streak; if (k.Count < 2) { for (int d = t - 5; d < t; d++) k.Play(d); MetaStore.SaveStreak(); }
            var p = MetaStore.Pass; p.Roll(HaraPass.IdOf(DateTime.UtcNow)); if (p.Xp < 500) p.Add(500); MetaStore.SavePass();
            var ev = MetaStore.Event; ev.Roll(week); if (ev.Points < 420) ev.Add(week, 420 - ev.Points); MetaStore.SaveEvent();
            var fb = MetaStore.Friends;
            if (fb.Friends.Count == 0) { fb.Add(FriendCode.Encode(31337, 1450), "Sami", t); fb.Add(FriendCode.Encode(4242, 620), "Lina", t); MetaStore.SaveFriends(); }
            var st = MetaStore.Steps; int cur = CampaignStore.Campaign.Current(false); while (st.For(cur) < 2 && st.Add(cur)) { } MetaStore.SaveSteps();
            var s = MetaStore.Stats; if (s.Runs == 0) { s.Add(new RunSummary { Metres = 940, Coins = 88, Jumps = 41, Dodges = 17, Hits = 2, Score = 4200, BestCombo = 12 }, t); MetaStore.SaveStats(); }
            if (!StoryStore.PrologueSeen) StoryStore.MarkPrologue();
        }

        /// Every meta screen, by capture name, in the order the capture takes them.
        public static List<(string, Func<GameObject>)> CaptureScreens(MenuHub hub) => new List<(string, Func<GameObject>)>
        {
            ("meta-hub", () => Hub(hub)), ("meta-streak", () => Streak(hub)), ("meta-fridge", () => FridgeView(hub)), ("meta-shop", () => Shop(hub)),
            ("meta-big", () => Big(hub)), ("meta-event", () => EventView(hub)), ("meta-pass", () => Pass(hub)), ("meta-chest", () => Chest(hub)),
            ("meta-league", () => LeagueView(hub)), ("meta-friends", () => Friends(hub)), ("meta-stats", () => Stats(hub)),
        };

        // ---------- the story's steps on the map (#24) ----------

        /// A small pill under the map's current stop: the steps taken on it, or that Mom is tired.
        public static void StepsBadge(RectTransform node, int chapter, MenuHub hub)
        {
            if (node == null || hub == null || !StoryStore.PrologueSeen) return;
            int steps = MetaStore.Steps.For(chapter);
            if (steps <= 0) return;
            var pill = UiKit.Pill(node, "Steps", "shoe", new Vector2(-.6f, -.42f), new Vector2(1.6f, -.06f));
            ArabicLabel.Set(pill, steps >= StorySteps.Max ? hub.T("me_steps_full") : hub.F("me_steps", steps, StorySteps.Max));
            pill.resizeTextForBestFit = true; pill.resizeTextMinSize = 16; pill.resizeTextMaxSize = 30;
            pill.transform.parent.gameObject.AddComponent<UiPulse>().Amount = .04f;
        }
    }
}
