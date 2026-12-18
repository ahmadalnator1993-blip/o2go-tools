using System;
using MomNext.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MomNext
{
    /// The jar of sweets (Core/Progress.cs SweetJar), kept in PlayerPrefs; one copy for the whole app.
    public static class SweetStore
    {
        static SweetJar _jar;
        public static SweetJar Jar => _jar ?? (_jar = SweetJar.Parse(PlayerPrefs.GetString(SweetJar.Key, "")));
        public static void Save() { PlayerPrefs.SetString(SweetJar.Key, Jar.Serialize()); PlayerPrefs.Save(); Wallet.Notify(); }
    }

    /// The season outfits (Core/Wardrobe.cs Events) for the shop's events tab and the season rewards: the same wardrobe the
    /// bedroom uses (its copy when the game is up, else the saved one).
    public static class EventOutfits
    {
        static BedroomView Room(HaraGame g) => g ? g.Bedroom : null;

        public static Wardrobe Load(HaraGame g)
        {
            var r = Room(g);
            return r && r.Clothes != null ? r.Clothes : Wardrobe.Parse(PlayerPrefs.GetString(BedroomView.WardrobeKey, ""));
        }

        static void Save(Wardrobe w) { PlayerPrefs.SetString(BedroomView.WardrobeKey, w.Serialize()); PlayerPrefs.Save(); }

        /// Buys a season outfit with run coins. False when owned already or the coins are short (nothing is taken then).
        public static bool Buy(HaraGame g, string id)
        {
            var w = Load(g); var o = Wardrobe.Find(id);
            if (o == null || !Wardrobe.IsEvent(id) || w.Owned.Contains(id)) return false;
            if (!Wallet.SpendCoins(o.Price)) return false;
            w.Owned.Add(id); Save(w);
            return true;
        }

        public static bool Wear(HaraGame g, string id)
        {
            var w = Load(g); var o = Wardrobe.Find(id);
            if (o == null || !w.Wear(id)) return false;
            Save(w);
            var r = Room(g); if (r) r.OnOutfit?.Invoke(o);
            return true;
        }

        /// A season's reward: its outfit, free. True when it was given now.
        public static bool Grant(HaraGame g, Season s)
        {
            var ev = Wardrobe.EventFor(s); if (ev == null) return false;
            var w = Load(g);
            if (!w.Grant(ev.Look.Id)) return false;
            Save(w);
            return true;
        }

        public static Color Swatch(Outfit o) => OfHex(o.Top);
        public static Color OfHex(uint c) => new Color(((c >> 16) & 255) / 255f, ((c >> 8) & 255) / 255f, (c & 255) / 255f);
    }

    /// «دولاب مزاج الماما» (Core/Progress.cs MoodWheel): one spin for each sweet earned in a run, from the result screens.
    /// Coins are paid at once; the head start, the free kiss and «الماما سامحتك» wait in the jar for the next run.
    public static class MoodWheelView
    {
        static readonly Color[] Faces = { UiKit.Sun, UiKit.Sky, UiKit.Orange, UiKit.Pink, UiKit.Leaf, UiKit.Purple, UiKit.Red, new Color(.2f, .82f, .78f) };

        static string Icon(MoodPrize p) => p == MoodPrize.HeadStart ? "shoe" : p == MoodPrize.FreeRevive ? "heart" : p == MoodPrize.Forgiven ? "hand"
            : p == MoodPrize.Sweet ? "sparkle" : p == MoodPrize.Coins250 ? "coins_pile" : "coin";

        public static GameObject Open(MenuHub hub, Action closed = null)
        {
            GameObject pop = null;
            pop = UiKit.Popup(hub.Root, "MoodWheel", hub.T("mood_title"), UiKit.Pink, new Vector2(.03f, .12f), new Vector2(.97f, .84f),
                () => { hub.Close(pop); closed?.Invoke(); }, out var body);

            var box = UiKit.Rect("WheelBox", body, new Vector2(.06f, .3f), new Vector2(.94f, .98f));
            var holder = UiKit.Rect("Holder", box, Vector2.zero, Vector2.one);
            var fit = holder.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent; fit.aspectRatio = 1;
            var rim = holder.gameObject.AddComponent<Image>(); rim.sprite = UiKit.Spr("ui_circle"); rim.color = UiKit.Ink; rim.raycastTarget = false;
            var wheel = UiKit.Rect("Wheel", holder, new Vector2(.035f, .035f), new Vector2(.965f, .965f));
            int n = MoodWheel.Segments.Length; float step = 360f / n;
            for (int i = 0; i < n; i++)
            {
                var seg = UiKit.Rect("Seg" + i, wheel, Vector2.zero, Vector2.one).gameObject.AddComponent<Image>();
                seg.sprite = UiKit.Spr("ui_circle"); seg.color = Faces[i % Faces.Length]; seg.raycastTarget = false;
                seg.type = Image.Type.Filled; seg.fillMethod = Image.FillMethod.Radial360; seg.fillOrigin = (int)Image.Origin360.Top;
                seg.fillClockwise = true; seg.fillAmount = 1f / n - .004f;
                seg.rectTransform.localEulerAngles = new Vector3(0, 0, -i * step);
                var p = MoodWheel.Segments[i];
                var lab = UiKit.Rect("Label" + i, wheel, Vector2.zero, Vector2.one);
                lab.localEulerAngles = new Vector3(0, 0, -(i * step + step / 2));
                UiKit.Icon(lab, "Icon", Icon(p), new Vector2(.43f, .78f), new Vector2(.57f, .92f));
                int c = MoodWheel.CoinsOf(p);
                if (c > 0)
                {
                    var t = UiKit.Txt(lab, "Amount", new Vector2(.38f, .65f), new Vector2(.62f, .78f), 30, TextAnchor.MiddleCenter, Color.white);
                    t.font = UiKit.Heavy; UiKit.Outlined(t, 3); t.text = UiKit.Num(c);
                }
            }
            var mid = UiKit.Rect("Hub", holder, new Vector2(.4f, .4f), new Vector2(.6f, .6f)).gameObject.AddComponent<Image>();
            mid.sprite = UiKit.Spr("ui_circle_btn"); mid.color = UiKit.Cream; mid.raycastTarget = false;
            UiKit.Icon(mid.transform, "Mom", "heart", new Vector2(.2f, .2f), new Vector2(.8f, .8f));
            var pointer = UiKit.Icon(holder, "Pointer", "arrow_up", new Vector2(.43f, .88f), new Vector2(.57f, 1.06f));
            pointer.rectTransform.localEulerAngles = new Vector3(0, 0, 180);

            var won = UiKit.Dark(body, "Won", new Vector2(0, .2f), new Vector2(1, .29f), 36);
            won.color = UiKit.Orange; won.font = UiKit.Heavy;
            ArabicLabel.Set(won, hub.T("mood_none"));
            var spin = UiKit.Btn(body, "Spin", new Vector2(.12f, .03f), new Vector2(.88f, .18f), UiKit.Leaf, 46);
            bool spinning = false;
            Action label = () =>
            {
                if (!spin) return;
                int left = SweetStore.Jar.Spins;
                spin.GetComponent<Image>().color = left > 0 ? UiKit.Leaf : UiKit.Slate;
                UiKit.Label(spin, left > 0 ? hub.T("mood_spin") + "  " + hub.F("mood_spins", left) : hub.T("mood_none"));
                spin.interactable = !spinning && left > 0;
            };
            label();
            spin.onClick.AddListener(() =>
            {
                if (spinning) return;
                var jar = SweetStore.Jar;
                if (jar.Spins <= 0) { label(); return; }
                jar.Spins--;
                int s = MoodWheel.Pick(UnityEngine.Random.value);
                var prize = MoodWheel.Segments[s];
                int coins = MoodWheel.CoinsOf(prize);
                if (coins > 0) Wallet.AddCoins(coins); else MoodWheel.Grant(prize, null, jar);   // paid now: closing mid-spin loses nothing
                SweetStore.Save();
                spinning = true; label();
                float from = wheel.localEulerAngles.z % 360f;
                float to = 360f * 5 + s * step + step / 2 + UnityEngine.Random.Range(-step * .3f, step * .3f);
                hub.Sfx("swipe", .5f);
                UiTween.Rotate(wheel, from, to, 3.2f, UiEase.OutCubic, 0, () =>
                {
                    spinning = false;
                    if (!hub || !wheel) return;
                    label();
                    hub.Sfx("yay", .8f); Haptics.Buzz();
                    string name = hub.T(MoodWheel.Key(prize));
                    ArabicLabel.Set(won, hub.F("mood_won", name) + (coins > 0 ? "" : "  ·  " + hub.T("mood_later")));
                    UiTween.Pop(won.transform, 0, .6f);
                });
            });
            UiTween.Pop(holder, .05f, .4f);
            return pop;
        }
    }

    /// The family member's tag on a mission card: a coloured stripe and a pill with the name and the sweets it pays.
    public static class FamilyBadge
    {
        public static void Add(MenuHub hub, RectTransform card, Mission m)
        {
            if (hub == null || card == null || m == null) return;
            var col = EventOutfits.OfHex(Family.Colour(m.Giver));
            var stripe = UiKit.Img(card, "FamStripe", Vector2.zero, Vector2.one, col);
            UiKit.At(stripe.rectTransform, new Vector2(0, .06f), new Vector2(.012f, .94f), hub.Rtl);
            var tag = UiKit.Img(card, "FamTag", Vector2.zero, Vector2.one, col);
            UiKit.At(tag.rectTransform, new Vector2(.16f, .9f), new Vector2(.6f, 1.12f), hub.Rtl);
            var t = UiKit.Txt(tag.transform, "T", new Vector2(.04f, 0), new Vector2(.96f, 1), 24, TextAnchor.MiddleCenter, Color.white);
            t.font = UiKit.Heavy;
            ArabicLabel.Set(t, hub.F("fam_tag", hub.T(m.GiverKey), m.Sweets) + "  ·  " + hub.T(Family.SizeKey(m.Giver)));
        }
    }
}
