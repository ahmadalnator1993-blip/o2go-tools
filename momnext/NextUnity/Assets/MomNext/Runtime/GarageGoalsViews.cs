using System;
using MomNext.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MomNext
{
    /// The garage: the six vehicles, each with its icon, its ride time and what it does (crash-proof, coin magnet, high
    /// jump, quick lanes, smashes boxes); buy once with coins, equip one. The equipped one is ridden once per run from the
    /// yellow ride button. Under them, the stash: magnets, shields, vehicle trials and premium chests (open one here).
    public static class GarageView
    {
        public static string Icon(RideKind k) => k == RideKind.Cart ? "cart" : k == RideKind.Skate || k == RideKind.Roller ? "shoe" : "scooter";

        public static string Traits(MenuHub hub, RideKind k)
        {
            var s = new System.Collections.Generic.List<string>();
            if (Garage.Shielded(k)) s.Add(hub.T("g_t_shield"));
            if (Garage.Magnetic(k)) s.Add(hub.T("g_t_magnet"));
            if (Garage.HighJump(k)) s.Add(hub.T("g_t_jump"));
            if (Garage.QuickLanes(k)) s.Add(hub.T("g_t_lanes"));
            if (Garage.Smash(k)) s.Add(hub.T("g_t_smash"));
            return string.Join(" · ", s);
        }

        public static GameObject Open(MenuHub hub)
        {
            GameObject pop = null;
            pop = UiKit.Popup(hub.Root, "Garage", hub.T("g_garage"), UiKit.Orange, new Vector2(.03f, .07f), new Vector2(.97f, .87f), () => hub.Close(pop), out var body);
            Fill(hub, body, true);
            return pop;
        }

        static void Fill(MenuHub hub, RectTransform body, bool animate)
        {
            foreach (Transform c in body) UnityEngine.Object.Destroy(c.gameObject);
            bool rtl = hub.Rtl; var l = hub.Lang;
            CampaignStore.LoadConfig();
            var garage = CampaignStore.Garage;
            // two tabs: the rides, and the upgrade levels (deep study #14: every level has its own name and pips)
            string[] tabs = { "g_tab_rides", "g_tab_upgrades" };
            for (int i = 0; i < 2; i++)
            {
                int t = i;
                var tb = UiKit.Btn(body, "Tab" + i, Vector2.zero, Vector2.one, _tab == i ? UiKit.Sun : UiKit.Slate, 30);
                UiKit.At((RectTransform)tb.transform, new Vector2(i / 2f + .01f, .935f), new Vector2((i + 1) / 2f - .01f, .995f), rtl);
                UiKit.Label(tb, hub.T(tabs[i]));
                tb.onClick.AddListener(() => { _tab = t; hub.Sfx("pick", .5f); Fill(hub, body, false); });
            }
            if (_tab == 1) Upgrades(hub, body, () => Fill(hub, body, false));
            else Rides(hub, body, garage);
            StashTiles(hub, body);
            if (!animate) return;
            int a = 0; foreach (Transform c in body) UiTween.Pop(c, .03f + .035f * a++, .6f);
        }

        static int _tab;

        /// The six upgrades, each with its level's own name («مغناطيس جدتك», …), five pips coloured by tier, and Buy.
        static void Upgrades(MenuHub hub, RectTransform body, Action refill)
        {
            bool rtl = hub.Rtl; var l = hub.Lang;
            var ids = Economy.Upgrades; int n = ids.Length;
            float h = .7f / n;
            for (int i = 0; i < n; i++)
            {
                var id = ids[i]; int lv = Loadout.Level(id);
                float y1 = .925f - i * h, y0 = y1 - h + .01f;
                string name = hub.T("m_up_" + id) + "  ·  " + hub.T(UpgradeLook.NameKey(id, lv));
                var card = MenuRow.Card(body, "Up" + id, y0, y1, UpIcons[i % UpIcons.Length], name, hub.F("m_level", lv, Economy.UpgradeMax), rtl, .6f);
                bool[] pips = UpgradeLook.Pips(lv);
                var tier = UpgradeLook.Colour(lv);
                var col = new Color(((tier >> 16) & 255) / 255f, ((tier >> 8) & 255) / 255f, (tier & 255) / 255f);
                for (int k = 0; k < pips.Length; k++)
                {
                    var pip = UiKit.Img(card, "Pip" + k, Vector2.zero, Vector2.one, pips[k] ? col : new Color(0, 0, 0, .12f));
                    pip.sprite = UiKit.Spr("ui_circle"); pip.preserveAspect = true;
                    float x = .4f + k * .04f;
                    UiKit.At(pip.rectTransform, new Vector2(x, .1f), new Vector2(x + .035f, .4f), rtl);
                }
                if (lv >= Economy.UpgradeMax) { MenuRow.End(card, "Max", UiKit.Slate, hub.T("m_max"), null, rtl, .36f, 30).interactable = false; continue; }
                int price = Economy.UpgradePrice(lv);
                MenuRow.End(card, "Buy", Wallet.Coins >= price ? UiKit.Leaf : UiKit.Slate, UiKit.Num(price), "coin", rtl, .36f, 34).onClick.AddListener(() =>
                {
                    if (!Loadout.BuyLevel(id)) { hub.Toast(hub.T("m_need_coins")); return; }
                    hub.Sfx("yay", .6f); Haptics.Buzz();
                    int now = Loadout.Level(id);
                    hub.Toast(hub.T("m_up_" + id) + ": " + hub.T(UpgradeLook.NameKey(id, now)));
                    refill();
                });
            }
        }

        static readonly string[] UpIcons = { "magnet", "pillow", "scooter", "chat", "food", "dad", "shoe", "gift" };   // rush5: + the sandals, the Eid balloons

        static void Rides(MenuHub hub, RectTransform body, Garage garage)
        {
            bool rtl = hub.Rtl; var l = hub.Lang;
            var order = Garage.Order;
            float h = .7f / order.Length;
            for (int i = 0; i < order.Length; i++)
            {
                var k = order[i];
                float y1 = .925f - i * h, y0 = y1 - h + .01f;
                bool owns = garage.Owns(k), on = owns && garage.EquippedKind == k;
                var card = MenuRow.Card(body, "Ride" + k, y0, y1, Icon(k), UiText.Get("ride_" + k, l) + "  ·  " + UiText.Format("g_seconds", l, Mathf.RoundToInt(Garage.Seconds(k))),
                    Traits(hub, k), rtl, .6f);
                if (on) card.GetComponent<Image>().color = new Color(.8f, .95f, .72f);
                Button b;
                if (on) { b = MenuRow.End(card, "State", UiKit.Slate, hub.T("g_equipped"), "check", rtl, .36f, 30); b.interactable = false; }
                else if (owns)
                {
                    b = MenuRow.End(card, "Equip", UiKit.Sky, hub.T("g_equip"), null, rtl, .36f, 34);
                    b.onClick.AddListener(() => { garage.Equip(k); CampaignStore.Save(); hub.Sfx("pick", .6f); Fill(hub, body, false); });
                }
                else
                {
                    int price = Garage.Price(k);
                    b = MenuRow.End(card, "Buy", Wallet.Coins >= price ? UiKit.Leaf : UiKit.Slate, UiKit.Num(price), "coin", rtl, .36f, 34);
                    b.onClick.AddListener(() =>
                    {
                        int have = Wallet.Coins;
                        if (have < price) { hub.Toast(hub.F("g_need", UiKit.Num(price - have))); return; }
                        if (!Wallet.SpendCoins(price)) return;
                        int dummy = price;
                        if (!garage.Buy(k, ref dummy)) { Wallet.AddCoins(price); return; }   // never charged without the ride
                        garage.Equip(k); CampaignStore.Save();
                        hub.Sfx("yay", .8f); Haptics.Buzz();
                        Fill(hub, body, false);
                    });
                }
            }

        }

        static void StashTiles(MenuHub hub, RectTransform body)
        {
            // the stash
            var items = CampaignStore.Items;
            string[] kinds = { Stash.Magnet, Stash.Shield, Stash.RideTrial, Stash.PremiumChest };
            for (int i = 0; i < kinds.Length; i++)
            {
                var it = kinds[i];
                var tile = UiKit.Row(body, "Item" + i, new Vector2(i * .25f + .01f, .02f), new Vector2((i + 1) * .25f - .01f, .2f), UiKit.CreamDark);
                UiKit.Icon(tile.transform, "Icon", DailyGiftView.ItemIcon(it), new Vector2(.22f, .4f), new Vector2(.78f, .96f));
                var n = UiKit.Title(tile.transform, "N", new Vector2(.55f, .4f), new Vector2(1f, .72f), 40, UiKit.Orange);
                n.text = "×" + items.Of(it);
                var t = UiKit.Dark(tile.transform, "T", new Vector2(0, .02f), new Vector2(1, .4f), 22);
                ArabicLabel.Set(t, hub.T("item_" + it));
                if (it == Stash.PremiumChest && items.Of(it) > 0)
                {
                    tile.gameObject.AddComponent<UiPulse>().Amount = .06f;
                    var b = tile.gameObject.AddComponent<Button>(); b.targetGraphic = tile;
                    b.onClick.AddListener(() =>
                    {
                        if (!CampaignStore.OpenPremium(out var r, out var got)) return;
                        hub.Sfx("yay", .9f);
                        hub.Toast(hub.F("m_got_coins", UiKit.Num(r.Coins)) + (r.Gems > 0 ? "  " + hub.F("m_got_gems", r.Gems) : "") + "\n" + hub.F("login_got", hub.T("item_" + got)));
                        Fill(hub, body, false);
                    });
                }
            }
        }
    }

    /// Goals: three tabs. Today's three tasks (with a gem bonus for finishing all three, and a fourth task a rewarded ad
    /// opens), this week's three challenges, and the lifetime achievements. Each row shows its progress bar and a Claim
    /// button once done; every claim is saved at once so nothing pays twice.
    public static class GoalsView
    {
        static int _tab;

        public static GameObject Open(MenuHub hub, int tab = 0)
        {
            _tab = tab;
            GameObject pop = null;
            pop = UiKit.Popup(hub.Root, "Goals", hub.T("q_goals"), UiKit.Purple, new Vector2(.03f, .08f), new Vector2(.97f, .86f), () => hub.Close(pop), out var body);
            Fill(hub, body, true);
            return pop;
        }

        public static bool AnyReady()
        {
            var g = CampaignStore.Goals; return g.Claimable(CampaignStore.Today) > 0;
        }

        static string Line(MenuHub hub, Goal goal) => UiText.Format(goal.Key, hub.Lang, UiKit.Num(goal.Target));

        static void Fill(MenuHub hub, RectTransform body, bool animate)
        {
            foreach (Transform c in body) UnityEngine.Object.Destroy(c.gameObject);
            bool rtl = hub.Rtl; int today = CampaignStore.Today;
            var book = CampaignStore.Goals; book.Roll(today);

            string[] tabs = { "q_daily", "q_weekly", "q_achievements" };
            for (int i = 0; i < 3; i++)
            {
                int t = i;
                var b = UiKit.Btn(body, "Tab" + i, Vector2.zero, Vector2.one, _tab == i ? UiKit.Sun : UiKit.Slate, 32);
                UiKit.At((RectTransform)b.transform, new Vector2(i / 3f + .01f, .9f), new Vector2((i + 1) / 3f - .01f, .99f), rtl);
                UiKit.Label(b, hub.T(tabs[i]));
                b.onClick.AddListener(() => { _tab = t; Fill(hub, body, false); });
            }

            if (_tab == 0)
            {
                var list = GoalBook.DailyFor(book.Day);
                for (int i = 0; i < list.Length; i++)
                {
                    int slot = i;
                    Row(hub, body, i, list[i], book.DailyProgress[i], book.DailyDone(i), book.DailyTaken(i), () =>
                    {
                        if (book.ClaimDaily(today, slot, out var r)) Pay(hub, r);
                        Fill(hub, body, false);
                    });
                }
                Challenge(hub, body);
                // the all-three bonus
                bool all = book.DailyTaken(0) && book.DailyTaken(1) && book.DailyTaken(2);
                var allRow = MenuRow.Card(body, "All", .3f, .39f, "gem", hub.F("q_all_daily", GameConfig.AllDailyBonusGems), null, rtl, .62f);
                if (book.DailyAllClaimed) MenuRow.End(allRow, "Done", UiKit.Slate, hub.T("q_claimed"), "check", rtl, .34f, 28).interactable = false;
                else
                {
                    var b = MenuRow.End(allRow, "Claim", all ? UiKit.Leaf : UiKit.Slate, hub.T("q_claim"), null, rtl, .34f, 32);
                    b.interactable = all;
                    if (all) b.gameObject.AddComponent<UiPulse>().Amount = .05f;
                    b.onClick.AddListener(() => { if (book.ClaimAllDaily(today, out var r)) Pay(hub, r); Fill(hub, body, false); });
                }
                // the bonus task, opened by a rewarded ad
                if (book.BonusDay == today)
                {
                    var bonus = GoalBook.BonusFor(today);
                    Row(hub, body, 4, bonus, book.BonusProgress, book.BonusDone, book.BonusClaimed, () =>
                    {
                        if (book.ClaimBonus(out var r)) Pay(hub, r);
                        Fill(hub, body, false);
                    }, .2f);
                }
                else
                {
                    var b = UiKit.Btn(body, "Bonus", new Vector2(.06f, .11f), new Vector2(.94f, .2f), UiKit.Purple, 32);
                    UiKit.Icon(b.transform, "Icon", "tv", new Vector2(.04f, .14f), new Vector2(.16f, .9f));
                    b.GetComponentInChildren<Text>().rectTransform.anchorMin = new Vector2(.14f, .1f);
                    UiKit.Label(b, hub.T("q_bonus") + " · " + hub.T("q_bonus_open"));
                    b.onClick.AddListener(() =>
                    {
                        if (!Money.AdReady) { hub.Toast(hub.T("m_ad_not_ready")); return; }
                        b.interactable = false;
                        Money.Rewarded(RewardPlacements.BonusMission, ok =>
                        {
                            if (ok && book.OpenBonus(CampaignStore.Today)) { CampaignStore.Save(); hub.Sfx("yay", .7f); }
                            if (body) Fill(hub, body, false);
                        });
                    });
                }
                var later = UiKit.Dark(body, "Later", new Vector2(0, .0f), new Vector2(1, .08f), 26);
                ArabicLabel.Set(later, hub.T("q_new_in"));
            }
            else if (_tab == 1)
            {
                var list = GoalBook.WeeklyFor(book.Week);
                for (int i = 0; i < list.Length; i++)
                {
                    int slot = i;
                    Row(hub, body, i, list[i], book.WeeklyProgress[i], book.WeeklyDone(i), book.WeeklyTaken(i), () =>
                    {
                        if (book.ClaimWeekly(today, slot, out var r)) Pay(hub, r);
                        Fill(hub, body, false);
                    });
                }
            }
            else
            {
                // achievements: the claimable ones first, then the unfinished, then the claimed; eight show
                var list = new System.Collections.Generic.List<Goal>(GoalBook.Achievements);
                list.Sort((a, b) => Rank(book, a).CompareTo(Rank(book, b)));
                int n = Mathf.Min(8, list.Count);
                for (int i = 0; i < n; i++)
                {
                    var a = list[i];
                    Row(hub, body, i, a, book.Life(a.Kind), book.AchievementDone(a), book.AchievementsClaimed.Contains(a.Id), () =>
                    {
                        if (book.ClaimAchievement(a.Id, out var r)) Pay(hub, r);
                        Fill(hub, body, false);
                    }, -1, 8);
                }
            }
            if (!animate) return;
            int k = 0; foreach (Transform c in body) UiTween.Pop(c, .03f + .035f * k++, .6f);
        }

        /// Today's restriction challenge (deep study #29): roofs, no coins or no jumping for a stretch, paid on its own after
        /// the run that does it (HaraGame.Progress.cs), shown here between today's tasks and the all-three bonus.
        static void Challenge(MenuHub hub, RectTransform body)
        {
            bool rtl = hub.Rtl; var l = hub.Lang; int today = Loadout.Today;
            var ch = DailyChallenge.Parse(PlayerPrefs.GetString(DailyChallenge.Key, "")); ch.Roll(today);
            var kind = ch.Kind; int target = DailyChallenge.Target(kind);
            var card = MenuRow.Card(body, "Challenge", .4f, .535f, "flag", hub.T("chal_title") + ": " + UiText.Format(DailyChallenge.TextKey(kind), l, target),
                hub.F("chal_reward", DailyChallenge.Coins, DailyChallenge.Sweets), rtl, .62f);
            card.GetComponent<Image>().color = ch.Paid ? new Color(.8f, .95f, .72f) : new Color(1f, .9f, .78f);
            var meter = UiKit.Meter(card, "Bar", Vector2.zero, Vector2.one, ch.Paid ? UiKit.Leaf : UiKit.Orange);
            UiKit.At((RectTransform)meter.transform.parent, new Vector2(.04f, .03f), new Vector2(.62f, .12f), rtl);
            if (rtl) meter.transform.parent.localScale = new Vector3(-1, 1, 1);
            UiKit.SetMeter(meter, ch.Paid ? 1 : Mathf.Clamp01(ch.Progress / (float)target));
            if (ch.Paid) { MenuRow.End(card, "Done", UiKit.Slate, hub.T("q_claimed"), "check", rtl, .34f, 28).interactable = false; return; }
            var p = UiKit.Dark(card, "Progress", Vector2.zero, Vector2.one, 30);
            UiKit.At(p, new Vector2(.64f, .1f), new Vector2(.98f, .9f), rtl);
            p.text = UiKit.Num(Mathf.Min(ch.Progress, target)) + "/" + UiKit.Num(target);
        }

        static int Rank(GoalBook b, Goal a) => b.AchievementsClaimed.Contains(a.Id) ? 2 : b.AchievementDone(a) ? 0 : 1;

        static void Row(MenuHub hub, RectTransform body, int i, Goal goal, int progress, bool done, bool taken, Action claim, float top = -1, int rows = 3)
        {
            bool rtl = hub.Rtl;
            float h = rows > 3 ? .86f / rows : .17f;
            float y1 = top >= 0 ? top : .88f - i * h, y0 = y1 - h + .012f;
            string pay = (goal.Coins > 0 ? hub.F("m_got_coins", UiKit.Num(goal.Coins)) : "") + (goal.Gems > 0 ? "  " + hub.F("m_got_gems", goal.Gems) : "");
            var card = MenuRow.Card(body, "Goal" + i, y0, y1, null, Line(hub, goal), pay, rtl, .62f);
            var meter = UiKit.Meter(card, "Bar", Vector2.zero, Vector2.one, done ? UiKit.Leaf : UiKit.Sun);
            UiKit.At((RectTransform)meter.transform.parent, new Vector2(.04f, .03f), new Vector2(.62f, .14f), rtl);
            if (rtl) meter.transform.parent.localScale = new Vector3(-1, 1, 1);
            UiKit.SetMeter(meter, goal.Target <= 0 ? 1 : Mathf.Clamp01(progress / (float)goal.Target));
            if (taken) { MenuRow.End(card, "Done", UiKit.Slate, hub.T("q_claimed"), "check", rtl, .34f, 28).interactable = false; return; }
            if (done)
            {
                var b = MenuRow.End(card, "Claim", UiKit.Leaf, hub.T("q_claim"), null, rtl, .34f, 34);
                b.gameObject.AddComponent<UiPulse>().Amount = .05f;
                b.onClick.AddListener(() => claim());
                return;
            }
            var p = UiKit.Dark(card, "Progress", Vector2.zero, Vector2.one, 32);
            UiKit.At(p, new Vector2(.64f, .1f), new Vector2(.98f, .9f), rtl);
            p.text = UiKit.Num(Mathf.Min(progress, goal.Target)) + "/" + UiKit.Num(goal.Target);
        }

        static void Pay(MenuHub hub, Reward r)
        {
            CampaignStore.Save();
            Wallet.Grant(r);
            hub.Sfx("yay", .7f); Haptics.Buzz();
            hub.Toast((r.Coins > 0 ? hub.F("m_got_coins", UiKit.Num(r.Coins)) : "") + (r.Gems > 0 ? "  " + hub.F("m_got_gems", r.Gems) : ""));
        }
    }
}
