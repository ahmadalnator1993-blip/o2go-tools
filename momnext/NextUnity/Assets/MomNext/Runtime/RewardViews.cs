using MomNext.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MomNext
{
    /// The daily gift: a seven-day calendar (Core/ShopRules.cs DailyGift, PlayerPrefs momnext_daily_gift). Claim once a
    /// day, or watch a rewarded ad (placement "daily_x2") to take it doubled.
    public static class DailyGiftView
    {
        public const string Key = "momnext_daily_gift";

        public const string ExtraKey = "momnext_daily_extra_day";
        public static DailyGift Load() => DailyGift.Parse(PlayerPrefs.GetString(Key, ""));
        public static string ItemIcon(string item) => item == Stash.Magnet ? "magnet" : item == Stash.Shield ? "shield" : item == Stash.RideTrial ? "scooter" : "gift";
        static void Save(DailyGift g) { PlayerPrefs.SetString(Key, g.Serialize()); PlayerPrefs.Save(); }

        public static GameObject Open(MenuHub hub)
        {
            GameObject pop = null;
            pop = UiKit.Popup(hub.Root, "DailyGift", hub.T("m_daily_gift"), UiKit.Leaf, new Vector2(.03f, .14f), new Vector2(.97f, .82f), () => hub.Close(pop), out var body);
            Fill(hub, body, true);
            return pop;
        }

        static void Fill(MenuHub hub, RectTransform body, bool animate)
        {
            foreach (Transform c in body) Object.Destroy(c.gameObject);
            bool rtl = hub.Rtl; var l = hub.Lang;
            int today = Loadout.Today;
            var gift = Load();
            bool ready = gift.Ready(today);
            int cur = gift.DayFor(today);
            int claimedUpTo = ready ? cur - 1 : cur;

            for (int d = 1; d <= DailyGift.Days; d++)
            {
                // days 1-4 on the first line, 5-7 under them (day 7, the big one, wider)
                bool top = d <= 4;
                float x0, x1, y0, y1;
                if (top) { x0 = (d - 1) * .25f; x1 = x0 + .25f; y0 = .62f; y1 = .98f; }
                else if (d < 7) { x0 = (d - 5) * .25f; x1 = x0 + .25f; y0 = .24f; y1 = .6f; }
                else { x0 = .5f; x1 = 1f; y0 = .24f; y1 = .6f; }
                var r = DailyGift.Rewards[d - 1];
                bool done = d <= claimedUpTo, now = ready && d == cur;
                var tile = UiKit.Row(body, "Day" + d, Vector2.zero, Vector2.one, now ? UiKit.Sun : done ? new Color(.75f, .93f, .7f) : UiKit.CreamDark);
                UiKit.At(tile.rectTransform, new Vector2(x0 + .012f, y0), new Vector2(x1 - .012f, y1), rtl);
                var day = UiKit.Dark(tile.transform, "Day", new Vector2(0, .78f), new Vector2(1, .97f), 28);
                ArabicLabel.Set(day, UiText.Format("m_day", l, d));
                bool item = !string.IsNullOrEmpty(r.Item);
                UiKit.Icon(tile.transform, "Icon", item ? ItemIcon(r.Item) : r.Gems > 0 ? "gem" : d >= 5 ? "coins_pile" : "coin", new Vector2(.18f, .3f), new Vector2(.82f, .78f));
                var amount = UiKit.Dark(tile.transform, "Amount", new Vector2(0, .04f), new Vector2(1, .3f), item ? 24 : 32);
                amount.font = UiKit.Heavy;
                if (item) ArabicLabel.Set(amount, hub.T("item_" + r.Item));
                else amount.text = UiKit.Num(r.Coins) + (r.Gems > 0 ? " +" + r.Gems : "");
                if (done) UiKit.Icon(tile.transform, "Check", "check", new Vector2(.55f, .55f), new Vector2(1f, 1f));
                if (now) tile.gameObject.AddComponent<UiPulse>().Amount = .05f;
            }

            if (ready)
            {
                var claim = UiKit.Btn(body, "Claim", Vector2.zero, Vector2.one, UiKit.Leaf, 46);
                UiKit.At((RectTransform)claim.transform, new Vector2(.02f, .02f), new Vector2(.42f, .2f), rtl);
                UiKit.Label(claim, hub.T("m_claim"));
                var x2 = UiKit.Btn(body, "ClaimX2", Vector2.zero, Vector2.one, UiKit.Purple, 44);
                UiKit.At((RectTransform)x2.transform, new Vector2(.46f, .02f), new Vector2(.98f, .2f), rtl);
                UiKit.Icon(x2.transform, "Icon", "tv", new Vector2(.04f, .16f), new Vector2(.24f, .92f));
                var xt = x2.GetComponentInChildren<Text>(); xt.rectTransform.anchorMin = new Vector2(.22f, .14f);
                ArabicLabel.Set(xt, hub.T("m_claim_x2"));
                x2.gameObject.AddComponent<UiPulse>().Amount = .04f;
                claim.onClick.AddListener(() => Claim(hub, body, false));
                x2.onClick.AddListener(() =>
                {
                    if (!Money.AdReady) { hub.Toast(hub.T("m_ad_not_ready")); return; }
                    Money.Rewarded("daily_x2", ok => { if (ok) Claim(hub, body, true); });
                });
            }
            else
            {
                var back = UiKit.Dark(body, "ComeBack", new Vector2(0, .12f), new Vector2(1, .22f), 36);
                ArabicLabel.Set(back, hub.T("m_come_back"));
                if (PlayerPrefs.GetInt(ExtraKey, -1) != today)
                {   // one extra chest a day, for a rewarded ad watched to the end
                    var extra = UiKit.Btn(body, "Extra", Vector2.zero, Vector2.one, UiKit.Purple, 36);
                    UiKit.At((RectTransform)extra.transform, new Vector2(.12f, .0f), new Vector2(.88f, .11f), rtl);
                    UiKit.Icon(extra.transform, "Icon", "tv", new Vector2(.04f, .14f), new Vector2(.18f, .9f));
                    extra.GetComponentInChildren<Text>().rectTransform.anchorMin = new Vector2(.16f, .1f);
                    UiKit.Label(extra, hub.T("login_extra"));
                    extra.gameObject.AddComponent<UiPulse>().Amount = .04f;
                    extra.onClick.AddListener(() =>
                    {
                        if (!Money.AdReady) { hub.Toast(hub.T("m_ad_not_ready")); return; }
                        extra.interactable = false;
                        Money.Rewarded(RewardPlacements.DailyChest, ok =>
                        {
                            if (!ok || PlayerPrefs.GetInt(ExtraKey, -1) == Loadout.Today) { if (extra) extra.interactable = true; return; }
                            PlayerPrefs.SetInt(ExtraKey, Loadout.Today); PlayerPrefs.Save();
                            var got = Stash.OpenPremium(Random.value, out var it);
                            got.Item = it; Wallet.Grant(got);
                            hub.Sfx("yay", .8f);
                            hub.Toast(hub.F("m_got_coins", UiKit.Num(got.Coins)) + (got.Gems > 0 ? "  " + hub.F("m_got_gems", got.Gems) : "") + "\n" + hub.F("login_got", hub.T("item_" + it)));
                            if (body) Fill(hub, body, false);
                        });
                    });
                }
            }
            if (!animate) return;
            int k = 0; foreach (Transform t in body) UiTween.Pop(t, .04f + .04f * k++, .6f);
        }

        static void Claim(MenuHub hub, RectTransform body, bool doubled)
        {
            var g = Load();
            if (!g.Claim(Loadout.Today, doubled, out var got)) return;
            Save(g);
            Wallet.Grant(got);
            int sweets = GiftSweets.For(g.Streak);   // the daily gift brings sweets too (deep study #8/#24); no spins from it
            SweetStore.Jar.Add(sweets, false); SweetStore.Save();
            if (!hub) return;
            hub.Sfx("yay", .7f); Haptics.Buzz();
            hub.Toast((string.IsNullOrEmpty(got.Item) ? hub.F("m_got_coins", UiKit.Num(got.Coins)) + (got.Gems > 0 ? "  " + hub.F("m_got_gems", got.Gems) : "")
                : hub.F("login_got", hub.T("item_" + got.Item))) + "\n" + hub.F("sweets_got", sweets));
            if (body) Fill(hub, body, false);
        }
    }

    /// The lucky wheel (Core/ShopRules.cs LuckyWheel, PlayerPrefs momnext_wheel): one free spin a day and two more for
    /// rewarded ads (placement "wheel"). The prize is picked and paid before the wheel turns; the wheel only shows it.
    public static class WheelView
    {
        public const string Key = "momnext_wheel";
        static readonly Color[] Faces = { UiKit.Sun, UiKit.Sky, UiKit.Orange, UiKit.Leaf, UiKit.Pink, UiKit.Purple, UiKit.Red, new Color(.2f, .82f, .78f) };

        public static LuckyWheel Load() => LuckyWheel.Parse(PlayerPrefs.GetString(Key, ""));
        static void Save(LuckyWheel w) { PlayerPrefs.SetString(Key, w.Serialize()); PlayerPrefs.Save(); }

        public static GameObject Open(MenuHub hub)
        {
            GameObject pop = null;
            pop = UiKit.Popup(hub.Root, "Wheel", hub.T("m_wheel"), UiKit.Purple, new Vector2(.03f, .12f), new Vector2(.97f, .84f), () => hub.Close(pop), out var body);

            var box = UiKit.Rect("WheelBox", body, new Vector2(.06f, .24f), new Vector2(.94f, .98f));
            var holder = UiKit.Rect("Holder", box, Vector2.zero, Vector2.one);
            var fit = holder.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent; fit.aspectRatio = 1;
            var rim = holder.gameObject.AddComponent<Image>(); rim.sprite = UiKit.Spr("ui_circle"); rim.color = UiKit.Ink; rim.raycastTarget = false;
            var sh = holder.gameObject.AddComponent<Shadow>(); sh.effectDistance = new Vector2(0, -12); sh.effectColor = new Color(0, 0, 0, .3f);
            var wheel = UiKit.Rect("Wheel", holder, new Vector2(.035f, .035f), new Vector2(.965f, .965f));
            int n = LuckyWheel.Prizes.Length; float step = 360f / n;
            for (int i = 0; i < n; i++)
            {
                var seg = UiKit.Rect("Seg" + i, wheel, Vector2.zero, Vector2.one).gameObject.AddComponent<Image>();
                seg.sprite = UiKit.Spr("ui_circle"); seg.color = Faces[i % Faces.Length]; seg.raycastTarget = false;
                seg.type = Image.Type.Filled; seg.fillMethod = Image.FillMethod.Radial360; seg.fillOrigin = (int)Image.Origin360.Top;
                seg.fillClockwise = true; seg.fillAmount = 1f / n - .004f;
                seg.rectTransform.localEulerAngles = new Vector3(0, 0, -i * step);
                var p = LuckyWheel.Prizes[i];
                var lab = UiKit.Rect("Label" + i, wheel, Vector2.zero, Vector2.one);
                lab.localEulerAngles = new Vector3(0, 0, -(i * step + step / 2));
                UiKit.Icon(lab, "Icon", p.Gems > 0 ? "gem" : p.Coins >= 500 ? "coins_pile" : "coin", new Vector2(.43f, .76f), new Vector2(.57f, .9f));
                var t = UiKit.Txt(lab, "Amount", new Vector2(.38f, .63f), new Vector2(.62f, .76f), 34, TextAnchor.MiddleCenter, Color.white);
                t.font = UiKit.Heavy; UiKit.Outlined(t, 3); t.text = p.Gems > 0 ? "×" + p.Gems : UiKit.Num(p.Coins);
            }
            var hub0 = UiKit.Rect("Hub", holder, new Vector2(.4f, .4f), new Vector2(.6f, .6f)).gameObject.AddComponent<Image>();
            hub0.sprite = UiKit.Spr("ui_circle_btn"); hub0.color = UiKit.Cream; hub0.raycastTarget = false;
            UiKit.Icon(hub0.transform, "Star", "star", new Vector2(.2f, .2f), new Vector2(.8f, .8f));
            // the pointer at the top: a downward arrow
            var pointer = UiKit.Icon(holder, "Pointer", "arrow_up", new Vector2(.43f, .88f), new Vector2(.57f, 1.06f));
            pointer.rectTransform.localEulerAngles = new Vector3(0, 0, 180);
            var glow = UiKit.Rect("Glow", body, new Vector2(.06f, .24f), new Vector2(.94f, .98f)).gameObject.AddComponent<Image>();
            glow.sprite = UiKit.Spr("ui_glow"); glow.preserveAspect = true; glow.color = new Color(1, .95f, .6f, .0f); glow.raycastTarget = false;
            glow.transform.SetAsFirstSibling();

            var spin = UiKit.Btn(body, "Spin", new Vector2(.12f, .03f), new Vector2(.88f, .2f), UiKit.Leaf, 46);
            var st = spin.GetComponentInChildren<Text>();
            var tv = UiKit.Icon(spin.transform, "Icon", "tv", new Vector2(.04f, .16f), new Vector2(.2f, .92f));
            bool spinning = false;
            System.Action label = () =>
            {
                if (!spin) return;
                var w = Load(); int today = Loadout.Today;
                bool free = w.FreeReady(today); int ads = w.AdsLeft(today);
                spin.GetComponent<Image>().color = free ? UiKit.Leaf : ads > 0 ? UiKit.Purple : UiKit.Slate;
                tv.enabled = !free && ads > 0;
                st.rectTransform.anchorMin = new Vector2(tv.enabled ? .2f : .05f, .14f);
                ArabicLabel.Set(st, free ? hub.T("m_spin_free") : ads > 0 ? hub.F("m_spin_ad", ads) : hub.T("m_spin_none"));
                spin.interactable = !spinning && (free || ads > 0);
            };
            label();

            System.Action<bool> turn = ad =>
            {
                var w = Load(); int today = Loadout.Today;
                if (!w.Use(today, ad)) { label(); return; }
                Save(w);
                int prize = LuckyWheel.Pick(Random.value);
                var p = LuckyWheel.Prizes[prize];
                Wallet.Grant(new Reward(p.Coins, p.Gems));   // paid now, so closing the popup mid-spin loses nothing
                spinning = true; label();
                float from = wheel.localEulerAngles.z % 360f;
                float to = 360f * 5 + prize * step + step / 2 + Random.Range(-step * .3f, step * .3f);
                hub.Sfx("swipe", .5f);
                UiTween.Rotate(wheel, from, to, 3.6f, UiEase.OutCubic, 0, () =>
                {
                    spinning = false;
                    if (!hub || !wheel) return;
                    label();
                    hub.Sfx("yay", .8f); Haptics.Buzz();
                    hub.Toast(p.Gems > 0 ? hub.F("m_got_gems", p.Gems) : hub.F("m_got_coins", UiKit.Num(p.Coins)));
                    glow.color = new Color(1, .95f, .6f, .9f);
                    UiTween.Float(glow, .9f, 0, 1.2f, a => { if (glow) glow.color = new Color(1, .95f, .6f, a); });
                });
            };
            spin.onClick.AddListener(() =>
            {
                if (spinning) return;
                var w = Load(); int today = Loadout.Today;
                if (w.FreeReady(today)) { turn(false); return; }
                if (w.AdsLeft(today) <= 0) return;
                if (!Money.AdReady) { hub.Toast(hub.T("m_ad_not_ready")); return; }
                Money.Rewarded("wheel", ok => { if (ok && wheel) turn(true); });
            });
            UiTween.Pop(holder, .05f, .4f);
            return pop;
        }
    }
}
