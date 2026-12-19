using System;
using MomNext.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MomNext
{
    /// The shop, in six tabs (the sixth: season outfits for coins, ShopView.Events): coin packs, no ads and the season pass (real money, store prices); gems into coins;
    /// upgrades (levels 0..5, PlayerPrefs momnext_up_<id>); pets (momnext_pet, momnext_pet_<id>); and free coins for a
    /// rewarded ad (placement "chest", 5 a day, PlayerPrefs momnext_chest) with the daily gift and the lucky wheel.
    public sealed class ShopView : MonoBehaviour
    {
        public const string ChestKey = "momnext_chest";
        public const string GemsAdKey = "momnext_gems_ad"; public const int GemsAdCap = 5, GemsPerAd = 5;
        static readonly string[] TabIcons = { "coin", "gem", "arrow_up", "paw", "tv", "shirt", "sparkle" };
        static readonly string[] TabKeys = { "m_tab_coins", "m_tab_gems", "m_tab_upgrades", "m_tab_pets", "m_tab_free", "ev_tab", "fl_tab" };   // ev_tab: the season outfits (deep study #19); fl_tab: the street floors (ShopView.Floors)
        static readonly string[] UpIcons = { "magnet", "pillow", "scooter", "chat", "food", "dad", "shoe", "gift" };   // Economy.Upgrades order (rush5: the sandals, the Eid balloons)

        MenuHub _hub; RectTransform _content; Text _coins, _gems; Button[] _tabs; int _tab; bool _dirty;
        Action _refresh;

        public static GameObject Open(MenuHub hub, int tab)
        {
            GameObject pop = null;
            pop = UiKit.Popup(hub.Root, "Shop", hub.T("m_shop"), UiKit.Orange, new Vector2(.02f, .04f), new Vector2(.98f, .9f), () => hub.Close(pop), out var body);
            var v = pop.AddComponent<ShopView>();
            v._hub = hub;
            bool rtl = hub.Rtl;
            v._tabs = new Button[TabKeys.Length];
            for (int i = 0; i < TabKeys.Length; i++)
            {
                int t = i;
                float x0 = i / (float)TabKeys.Length, x1 = (i + 1) / (float)TabKeys.Length;
                var b = UiKit.Btn(body, "Tab" + i, Vector2.zero, Vector2.one, UiKit.Slate, 26);
                UiKit.At((RectTransform)b.transform, new Vector2(x0 + .006f, .905f), new Vector2(x1 - .006f, .995f), rtl);
                UiKit.Icon(b.transform, "Icon", TabIcons[i], new Vector2(.28f, .42f), new Vector2(.72f, .98f));
                var lt = b.GetComponentInChildren<Text>(); lt.rectTransform.anchorMin = new Vector2(.02f, .04f); lt.rectTransform.anchorMax = new Vector2(.98f, .44f);
                ArabicLabel.Set(lt, hub.T(TabKeys[i]));
                b.onClick.AddListener(() => v.Show(t));
                v._tabs[i] = b;
            }
            v._coins = UiKit.Pill(body, "Coins", "coin", Vector2.zero, Vector2.one);
            UiKit.At((RectTransform)v._coins.transform.parent, new Vector2(.04f, .835f), new Vector2(.46f, .895f), rtl);
            v._gems = UiKit.Pill(body, "Gems", "gem", Vector2.zero, Vector2.one);
            UiKit.At((RectTransform)v._gems.transform.parent, new Vector2(.54f, .835f), new Vector2(.96f, .895f), rtl);
            v._content = UiKit.Rect("Content", body, new Vector2(0, 0), new Vector2(1, .825f));

            v._refresh = () => v._dirty = true;
            Wallet.Changed += v._refresh;
            Money.Purchased += v.OnBought;
            try { Money.OnChanged(v._refresh, true); } catch (Exception e) { Debug.LogWarning("[MomNext] shop: " + e.Message); }
            v.Show(Mathf.Clamp(tab, 0, TabKeys.Length - 1));
            return pop;
        }

        void OnBought(string id) => _dirty = true;

        void OnDestroy()
        {
            Wallet.Changed -= _refresh;
            Money.Purchased -= OnBought;
            try { Money.OnChanged(_refresh, false); } catch { }
        }

        void Update()
        {
            if (!_dirty) return;
            _dirty = false;
            Show(_tab, false);
        }

        void Show(int tab, bool animate = true)
        {
            _tab = tab;
            for (int i = 0; i < _tabs.Length; i++) _tabs[i].GetComponent<Image>().color = i == tab ? UiKit.Sun : UiKit.Slate;
            _coins.text = UiKit.Num(Wallet.Coins); _gems.text = UiKit.Num(Wallet.Gems);
            foreach (Transform c in _content) Destroy(c.gameObject);
            switch (tab)
            {
                case 0: Coins(); break;
                case 1: Gems(); break;
                case 2: Upgrades(); break;
                case 3: Pets(); break;
                case 5: Events(); break;
                case 6: Floors(); break;
                default: Free(); break;
            }
            if (!animate) return;
            int k = 0; foreach (Transform c in _content) UiTween.Pop(c, .02f + .035f * k++, .7f);
        }

        // ---------- the street floors («أرضيات الشارع», Core/StreetFloors.cs) ----------
        /// Six looks for the endless road: the old stone free, the others for run coins or free when Teta glues the basil pot
        /// (every ten shards, Core/Shards.cs). The one laid is painted on the street at once (FloorPaint).
        void Floors()
        {
            bool rtl = _hub.Rtl;
            var closet = ShardStore.Floors; var jar = ShardStore.Jar;
            var list = StreetFloors.All; float h = .88f / list.Length;
            var note = UiKit.Dark(_content, "Note", new Vector2(0, .895f), new Vector2(1, .995f), 26);
            note.font = ArabicLabel.Font;
            ArabicLabel.Set(note, _hub.F("fl_note", jar.Pieces, ShardRules.PerPot));
            string next = closet.NextLocked();
            for (int i = 0; i < list.Length; i++)
            {
                var f = list[i]; string id = f.Id;
                bool owned = closet.Owns(id), on = closet.On == id;
                string sub = _hub.T(f.DescKey);
                if (!owned) sub += "\n" + (id == next ? _hub.T("fl_next_pot") : _hub.T("fl_or_pot"));
                else if (f.Price == 0) sub += "\n" + _hub.T("fl_free");
                var card = MenuRow.Card(_content, "Fl" + id, .88f - h * (i + 1) + .006f, .88f - h * i - .006f, null, _hub.T(f.NameKey), sub, rtl, .62f);
                // a little piece of the road: its colour, its marks and the kerb
                var sw = UiKit.Img(card, "Swatch", Vector2.zero, Vector2.one, ShardStore.Hex(f.Road));
                UiKit.At(sw.rectTransform, new Vector2(.02f, .12f), new Vector2(.13f, .88f), rtl);
                UiKit.Img(sw.transform, "Kerb", new Vector2(0, 0), new Vector2(1, .22f), ShardStore.Hex(f.Kerb));
                if (f.Pattern != FloorPattern.Stone)
                    for (int k = 0; k < 3; k++) UiKit.Img(sw.transform, "Mark" + k, new Vector2(.2f + k * .25f, .45f), new Vector2(.32f + k * .25f, .62f), ShardStore.Hex(f.Mark));
                var t = card.Find("Title"); if (t) { var tr = (RectTransform)t; UiKit.At(tr, new Vector2(.16f, tr.anchorMin.y), new Vector2(.62f, tr.anchorMax.y), rtl); }
                var st = card.Find("Sub"); if (st) { var sr = (RectTransform)st; UiKit.At(sr, new Vector2(.16f, sr.anchorMin.y), new Vector2(.62f, sr.anchorMax.y), rtl); }
                if (on) { MenuRow.End(card, "On", UiKit.Slate, _hub.T("fl_on"), "check", rtl, .34f, 28).interactable = false; continue; }
                if (owned)
                {
                    MenuRow.End(card, "Lay", UiKit.Sky, _hub.T("fl_lay"), "sparkle", rtl, .34f, 30).onClick.AddListener(() =>
                    {
                        if (!ShardStore.Lay(id)) return;
                        _hub.Sfx("pick", .6f); _hub.Toast(_hub.F("fl_laid", _hub.T(f.NameKey))); _dirty = true;
                    });
                    continue;
                }
                int price = f.Price;
                MenuRow.End(card, "Buy", Wallet.Coins >= price ? UiKit.Leaf : UiKit.Slate, UiKit.Num(price), "coin", rtl, .34f, 32).onClick.AddListener(() =>
                {
                    if (!ShardStore.Buy(id)) { _hub.Toast(_hub.T("m_need_coins")); return; }
                    _hub.Sfx("yay", .7f); Haptics.Buzz();
                    _hub.Toast(_hub.F("fl_laid", _hub.T(f.NameKey)));
                    _dirty = true;
                });
            }
        }

        // ---------- season outfits (deep study #19) ----------
        /// Every season's outfit: free while its season runs (from the season's tokens), and after it for run coins only,
        /// never for real money. Owned ones can be worn from here or from the bedroom.
        void Events()
        {
            bool rtl = _hub.Rtl; var g = _hub.Game;
            var w = EventOutfits.Load(g);
            var now = Seasons.Current(DateTime.Now);
            var list = Wardrobe.Events; float h = .9f / list.Length;
            var note = UiKit.Dark(_content, "Note", new Vector2(0, .91f), new Vector2(1, .99f), 26);
            ArabicLabel.Set(note, _hub.T("ev_note"));
            for (int i = 0; i < list.Length; i++)
            {
                var ev = list[i]; var o = ev.Look; string id = o.Id;
                bool owned = w.Owned.Contains(id), worn = w.Worn == id, live = ev.Season == now;
                var def = Seasons.Def(ev.Season);
                string season = def != null ? _hub.T(def.Key) : "";
                string sub = live ? _hub.F("ev_free_now", season) : _hub.F("ev_from", season);
                var card = MenuRow.Card(_content, "Ev" + id, .9f - h * (i + 1) + .006f, .9f - h * i - .006f, null, _hub.T(ev.Key), sub, rtl, .62f);
                var sw = UiKit.Img(card, "Swatch", Vector2.zero, Vector2.one, EventOutfits.Swatch(o));
                sw.sprite = UiKit.Spr("ui_circle"); sw.preserveAspect = true;
                UiKit.At(sw.rectTransform, new Vector2(.02f, .12f), new Vector2(.13f, .88f), rtl);
                var sw2 = UiKit.Img(sw.transform, "Bottom", new Vector2(.25f, .0f), new Vector2(.75f, .4f), EventOutfits.OfHex(o.Bottom));
                sw2.sprite = UiKit.Spr("ui_circle"); sw2.preserveAspect = true;
                if (worn) { MenuRow.End(card, "Worn", UiKit.Slate, _hub.T("ev_worn"), "check", rtl, .34f, 28).interactable = false; continue; }
                if (owned)
                {
                    MenuRow.End(card, "Wear", UiKit.Sky, _hub.T("ev_wear"), "shirt", rtl, .34f, 30).onClick.AddListener(() =>
                    {
                        if (EventOutfits.Wear(_hub.Game, id)) { _hub.Sfx("pick", .6f); _dirty = true; }
                    });
                    continue;
                }
                int price = o.Price;
                MenuRow.End(card, "Buy", Wallet.Coins >= price ? UiKit.Leaf : UiKit.Slate, UiKit.Num(price), "coin", rtl, .34f, 32).onClick.AddListener(() =>
                {
                    if (!EventOutfits.Buy(_hub.Game, id)) { _hub.Toast(_hub.T("m_need_coins")); return; }
                    _hub.Sfx("yay", .7f); Haptics.Buzz();
                    _hub.Toast(_hub.T(ev.Key));
                    _dirty = true;
                });
            }
        }

        // ---------- tabs ----------
        void Coins()
        {
            bool rtl = _hub.Rtl; float h = 1f / 5;
            for (int i = 0; i < Economy.CoinPacks.Length; i++)
            {
                var id = Economy.CoinPacks[i];
                var card = MenuRow.Card(_content, id, 1 - h * (i + 1) + .008f, 1 - h * i - .008f, "coins_pile", _hub.F("m_pack", UiKit.Num(Economy.PackCoins(id))), _hub.T("m_pack_sub"), rtl);
                MenuRow.End(card, "Buy", UiKit.Leaf, Price(id), null, rtl, .3f).onClick.AddListener(() => Buy(id));
            }
            bool noAds = Safe(() => Money.NoAds);
            var ads = MenuRow.Card(_content, "NoAds", 1 - h * 4 + .008f, 1 - h * 3 - .008f, "noads", _hub.T("m_remove_ads"), _hub.T("m_noads_sub"), rtl);
            Owned(MenuRow.End(ads, "Buy", noAds ? UiKit.Slate : UiKit.Leaf, noAds ? _hub.T("m_owned") : Price(Economy.NoAds), null, rtl, .3f), noAds, Economy.NoAds);
            bool pass = Money.SeasonPass;
            var sp = MenuRow.Card(_content, "Season", 0 + .008f, h - .008f, "crown", _hub.T("m_season"), _hub.T("m_season_sub"), rtl);
            Owned(MenuRow.End(sp, "Buy", pass ? UiKit.Slate : UiKit.Purple, pass ? _hub.T("m_owned") : Price(Economy.SeasonPass), null, rtl, .3f), pass, Economy.SeasonPass);
        }

        void Owned(Button b, bool owned, string id)
        {
            if (owned) { b.interactable = false; return; }
            b.onClick.AddListener(() => Buy(id));
        }

        void Gems()
        {
            bool rtl = _hub.Rtl;
            var card = UiKit.Row(_content, "Exchange", new Vector2(.02f, .42f), new Vector2(.98f, .98f)).transform;
            var title = UiKit.Dark(card, "Title", new Vector2(.05f, .78f), new Vector2(.95f, .96f), 46); ArabicLabel.Set(title, _hub.T("m_gems_title"));
            UiKit.At(UiKit.Icon(card, "From", "gem", Vector2.zero, Vector2.one), new Vector2(.1f, .38f), new Vector2(.32f, .74f), rtl);
            UiKit.At(UiKit.Icon(card, "Arrow", rtl ? "back" : "play", Vector2.zero, Vector2.one), new Vector2(.42f, .46f), new Vector2(.58f, .66f), false);
            UiKit.At(UiKit.Icon(card, "To", "coins_pile", Vector2.zero, Vector2.one), new Vector2(.68f, .38f), new Vector2(.9f, .74f), rtl);
            var rate = UiKit.Dark(card, "Rate", new Vector2(.05f, .26f), new Vector2(.95f, .4f), 36);
            ArabicLabel.Set(rate, _hub.F("m_gems_rate", Economy.GemsPerExchange, UiKit.Num(Economy.CoinsPerExchange)));
            var b = UiKit.Btn(card, "Go", new Vector2(.2f, .04f), new Vector2(.8f, .24f), UiKit.Leaf, 44);
            UiKit.Label(b, _hub.T("m_exchange"));
            b.onClick.AddListener(() =>
            {
                if (!Wallet.ExchangeGems()) { _hub.Toast(_hub.T("m_need_gems")); return; }
                _hub.Sfx("pick", .7f); _hub.Toast(_hub.F("m_got_coins", UiKit.Num(Economy.CoinsPerExchange)));
            });
            var have = UiKit.Dark(_content, "Have", new Vector2(.02f, .28f), new Vector2(.98f, .38f), 36);
            ArabicLabel.Set(have, _hub.F("m_gems_have", UiKit.Num(Wallet.Gems)));
            var where = UiKit.Dark(_content, "Where", new Vector2(.04f, .06f), new Vector2(.96f, .26f), 30); where.font = ArabicLabel.Font;
            ArabicLabel.Set(where, _hub.T("m_gems_where"));
        }

        void Upgrades()
        {
            bool rtl = _hub.Rtl; int n = Economy.Upgrades.Length; float h = 1f / n;
            for (int i = 0; i < n; i++)
            {
                var id = Economy.Upgrades[i]; int lv = Loadout.Level(id);
                var sub = _hub.F("m_level", lv, Economy.UpgradeMax) + "  " + _hub.T("m_upd_" + id);
                var tk = UpgradeTimes.LineKey(id, lv, out var tNow, out var tNext);   // rush5: a timed upgrade shows its seconds now and next
                if (tk != null) sub = _hub.F("m_level", lv, Economy.UpgradeMax) + "  ·  " + (tNext != null ? _hub.F(tk, tNow, tNext) : _hub.F(tk, tNow));
                var card = MenuRow.Card(_content, id, 1 - h * (i + 1) + .006f, 1 - h * i - .006f, UpIcons[i % UpIcons.Length], _hub.T("m_up_" + id), sub, rtl, .66f);
                if (lv >= Economy.UpgradeMax) { MenuRow.End(card, "Max", UiKit.Slate, _hub.T("m_max"), null, rtl, .3f).interactable = false; continue; }
                int price = Economy.UpgradePrice(lv);
                MenuRow.End(card, "Buy", Wallet.Coins >= price ? UiKit.Leaf : UiKit.Slate, UiKit.Num(price), "coin", rtl, .3f).onClick.AddListener(() =>
                {
                    if (!Loadout.BuyLevel(id)) { _hub.Toast(_hub.T("m_need_coins")); return; }
                    _hub.Sfx("yay", .5f); Haptics.Buzz();
                });
            }
        }

        void Pets()
        {
            bool rtl = _hub.Rtl;
            string[] pets = { "none", "cat", "dog" }; string[] icons = { "close", "cat", "dog" };
            float h = 1f / 4;
            for (int i = 0; i < pets.Length; i++)
            {
                var id = pets[i]; bool owned = Loadout.OwnsPet(id), chosen = Loadout.Pet == id;
                var card = MenuRow.Card(_content, id, 1 - h * (i + 1) + .008f, 1 - h * i - .008f, icons[i], _hub.T("m_pet_" + id), i == 0 ? null : _hub.T("m_pet_sub"), rtl, .5f);
                if (chosen) { var b = MenuRow.End(card, "Chosen", UiKit.Sky, _hub.T("m_chosen"), "check", rtl, .3f); b.interactable = false; continue; }
                if (owned) { MenuRow.End(card, "Choose", UiKit.Leaf, _hub.T("m_choose"), null, rtl, .3f).onClick.AddListener(() => { Loadout.ChoosePet(id); _hub.Sfx("pick", .6f); }); continue; }
                int price = Economy.PetPrice(id);
                var buy = MenuRow.End(card, "Buy", Wallet.Coins >= price ? UiKit.Leaf : UiKit.Slate, UiKit.Num(price), "coin", rtl, .22f, 30);
                buy.onClick.AddListener(() =>
                {
                    if (!Loadout.BuyPet(id)) { _hub.Toast(_hub.T("m_need_coins")); return; }
                    _hub.Sfx("yay", .6f); Haptics.Buzz();
                });
                // one run with this pet, for a rewarded ad (RunBoost)
                bool trying = RunBoost.TrialPet == id;
                var tryBtn = MenuRow.End(card, "Try", trying ? UiKit.Sky : UiKit.Purple, _hub.T(trying ? "m_try_ready" : "m_try"), "tv", rtl, .22f, 26);
                UiKit.At((RectTransform)tryBtn.transform, new Vector2(.52f, .12f), new Vector2(.74f, .9f), rtl);
                tryBtn.interactable = !trying;
                tryBtn.onClick.AddListener(() =>
                {
                    if (!Money.AdReady) { _hub.Toast(_hub.T("m_ad_not_ready")); return; }
                    Money.Rewarded(RewardPlacements.PetTrial, ok =>
                    {
                        if (!ok) return;
                        RunBoost.TrialPet = id; _dirty = true;
                        if (_hub) { _hub.Sfx("yay", .6f); _hub.Toast(_hub.F("m_pet_trial_set", _hub.T("m_pet_" + id))); }
                    });
                });
            }
        }

        void Free()
        {
            bool rtl = _hub.Rtl; int today = Loadout.Today;
            var cap = DailyCap.Parse(PlayerPrefs.GetString(ChestKey, ""));
            int left = cap.Left(today, Economy.ChestCap);
            var chest = MenuRow.Card(_content, "Chest", .66f, .98f, "coins_pile", _hub.T("m_free_title"), _hub.F("m_free_sub", UiKit.Num(Economy.ChestCoins)) + "\n" + _hub.F("m_left_today", left), rtl);
            var w = MenuRow.End(chest, "Watch", left > 0 ? UiKit.Purple : UiKit.Slate, _hub.T("m_watch"), "tv", rtl, .34f, 38);
            w.interactable = left > 0;
            if (left > 0) w.gameObject.AddComponent<UiPulse>().Amount = .04f;
            w.onClick.AddListener(() =>
            {
                if (!Money.AdReady) { _hub.Toast(_hub.T("m_ad_not_ready")); return; }
                Money.Rewarded("chest", ok =>
                {
                    if (!ok) return;
                    var c = DailyCap.Parse(PlayerPrefs.GetString(ChestKey, ""));
                    if (!c.Use(Loadout.Today, Economy.ChestCap)) return;
                    PlayerPrefs.SetString(ChestKey, c.Serialize()); PlayerPrefs.Save();
                    Wallet.AddCoins(Economy.ChestCoins);
                    if (_hub) { _hub.Sfx("yay", .6f); _hub.Toast(_hub.F("m_got_coins", UiKit.Num(Economy.ChestCoins))); }
                });
            });
            // free gems: a rewarded ad for a few gems, a few times a day
            var gcap = DailyCap.Parse(PlayerPrefs.GetString(GemsAdKey, ""));
            int gleft = gcap.Left(today, GemsAdCap);
            var gemsCard = MenuRow.Card(_content, "FreeGems", .44f, .64f, "gem", _hub.F("m_free_gems", GemsPerAd), _hub.F("m_left_today", gleft), rtl);
            var gw = MenuRow.End(gemsCard, "Watch", gleft > 0 ? UiKit.Purple : UiKit.Slate, _hub.T("m_watch"), "tv", rtl, .34f, 38);
            gw.interactable = gleft > 0;
            gw.onClick.AddListener(() =>
            {
                if (!Money.AdReady) { _hub.Toast(_hub.T("m_ad_not_ready")); return; }
                Money.Rewarded(RewardPlacements.FreeGems, ok =>
                {
                    if (!ok) return;
                    var c = DailyCap.Parse(PlayerPrefs.GetString(GemsAdKey, ""));
                    if (!c.Use(Loadout.Today, GemsAdCap)) return;
                    PlayerPrefs.SetString(GemsAdKey, c.Serialize()); PlayerPrefs.Save();
                    Wallet.AddGems(GemsPerAd); _dirty = true;
                    if (_hub) { _hub.Sfx("yay", .6f); _hub.Toast(_hub.F("m_got_gems", GemsPerAd)); }
                });
            });
            var gift = MenuRow.Card(_content, "Daily", .23f, .42f, "gift", _hub.T("m_daily_gift"), null, rtl);
            MenuRow.End(gift, "Open", UiKit.Sun, _hub.T("m_open"), null, rtl, .3f).onClick.AddListener(_hub.OpenDaily);
            var wheel = MenuRow.Card(_content, "Wheel", .02f, .21f, "wheel", _hub.T("m_wheel"), null, rtl);
            MenuRow.End(wheel, "Open", UiKit.Sun, _hub.T("m_open"), null, rtl, .3f).onClick.AddListener(_hub.OpenWheel);
        }

        // ---------- money ----------
        void Buy(string id)
        {
            try
            {
                Money.Buy(id, ok => { if (_hub) _hub.Toast(_hub.T(ok ? "m_thanks" : "m_buy_failed")); _dirty = true; });
            }
            catch (Exception e) { Debug.LogWarning("[MomNext] buy " + id + ": " + e.Message); _hub.Toast(_hub.T("m_buy_failed")); }
        }

        static string Price(string id) { try { return Money.Price(id); } catch { return "…"; } }
        static bool Safe(Func<bool> f) { try { return f(); } catch { return false; } }
    }
}
