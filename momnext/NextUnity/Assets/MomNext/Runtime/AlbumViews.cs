using System.Collections.Generic;
using MomNext.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MomNext
{
    /// The sticker album (idea 41) and the failure trophies (idea 22): four pages of nine stickers and a trophy list.
    public static class AlbumView
    {
        static readonly Color Ribbon = UiKit.Pink;

        public static GameObject Open(MenuHub hub, int tab = 0)
        {
            bool rtl = hub.Rtl; var l = hub.Lang;
            GameObject pop = null;
            pop = UiKit.Popup(hub.Root, "Album", hub.T("al_album"), Ribbon, new Vector2(.03f, .06f), new Vector2(.97f, .88f), () => hub.Close(pop), out var body);
            var sub = UiKit.Dark(body, "Sub", new Vector2(0, .925f), new Vector2(1, 1), 28);
            sub.font = ArabicLabel.Font;
            var labels = new string[StickerBook.Pages + 1];
            for (int i = 0; i < StickerBook.Pages; i++) labels[i] = hub.T(StickerBook.PageKeys[i]);
            labels[StickerBook.Pages] = hub.T("al_trophies");
            var area = UiKit.Rect("Page", body, new Vector2(0, 0), new Vector2(1, .825f));
            Button[] tabs = null;
            System.Action<int> show = null;
            show = k =>
            {
                AlbumKit.ShowTab(tabs, k, Ribbon);
                AlbumKit.Clear(area);
                if (k < StickerBook.Pages) { Page(hub, area, k, rtl); ArabicLabel.Set(sub, hub.T("al_album_sub") + "  " + AlbumStore.Stickers.Count + "/" + StickerBook.All.Length); }
                else { TrophyList(hub, area, rtl); ArabicLabel.Set(sub, hub.T("al_trophies_sub") + "  " + AlbumStore.Trophies.WonCount + "/" + Trophies.All.Length); }
            };
            tabs = AlbumKit.Tabs(body, new Vector2(0, .835f), new Vector2(1, .915f), labels, Ribbon, rtl, k => { UiKit.Click?.Invoke(); show(k); });
            show(Mathf.Clamp(tab, 0, StickerBook.Pages));
            return pop;
        }

        static void Page(MenuHub hub, RectTransform area, int page, bool rtl)
        {
            var album = AlbumStore.Stickers;
            var head = UiKit.Dark(area, "Head", new Vector2(0, .91f), new Vector2(1, 1), 32);
            int have = album.OnPage(page);
            ArabicLabel.Set(head, hub.T(StickerBook.PageKeys[page]) + "  " + have + "/" + StickerBook.PerPage + "  ·  "
                + (album.PageDone(page) ? "★" : hub.F("al_page_bonus", StickerBook.PageBonus)));
            int i = 0;
            foreach (var d in StickerBook.OnPage(page))
            {
                int col = i % 3, row = i / 3; i++;
                var min = new Vector2(col / 3f + .012f, .9f - (row + 1) * .3f + .012f);
                var max = new Vector2((col + 1) / 3f - .012f, .9f - row * .3f - .012f);
                Sticker(hub, area, d, album.Has(d.Id), min, max, rtl);
            }
            int k = 0; foreach (Transform t in area) UiTween.Pop(t, .02f * k++, .7f);
        }

        static void Sticker(MenuHub hub, RectTransform area, StickerDef d, bool have, Vector2 min, Vector2 max, bool rtl)
        {
            var cell = UiKit.Rect("St_" + d.Id, area, Vector2.zero, Vector2.one);
            UiKit.At(cell, min, max, rtl);
            var c = new Color(d.R, d.G, d.B);
            var card = UiKit.Img(cell, "Card", Vector2.zero, Vector2.one, have ? c : new Color(.72f, .7f, .74f));
            if (d.Rarity != StickerRarity.Common)
            {   // a gold or purple edge for rare and epic
                var edge = UiKit.Img(cell, "Edge", new Vector2(-.02f, -.02f), new Vector2(1.02f, 1.02f), d.Rarity == StickerRarity.Epic ? UiKit.Purple : UiKit.Sun);
                edge.transform.SetAsFirstSibling();
            }
            var icon = UiKit.Icon(cell, "Icon", d.Icon, new Vector2(.22f, .34f), new Vector2(.78f, .9f));
            if (!have) icon.color = new Color(0, 0, 0, .25f);
            var name = UiKit.Txt(cell, "Name", new Vector2(.04f, .03f), new Vector2(.96f, .33f), 26, TextAnchor.MiddleCenter, have ? Color.white : new Color(1, 1, 1, .85f));
            name.font = UiKit.Heavy;
            ArabicLabel.Set(name, have ? hub.T(d.Key) : "?");
            if (d.Rarity != StickerRarity.Common)
            {
                var tag = UiKit.Txt(cell, "Rarity", new Vector2(.04f, .82f), new Vector2(.96f, .99f), 22, TextAnchor.MiddleCenter, Color.white);
                ArabicLabel.Set(tag, hub.T(d.Rarity == StickerRarity.Epic ? "al_epic" : "al_rare"));
            }
            if (have) cell.gameObject.AddComponent<UiBob>().Pixels = 2;
            card.raycastTarget = false;
        }

        static void TrophyList(MenuHub hub, RectTransform area, bool rtl)
        {
            var book = AlbumStore.Trophies;
            int n = Trophies.All.Length;
            var content = AlbumKit.Scroll(area, "List", Vector2.zero, Vector2.one, n, 150);
            float h = 1f / n;
            for (int i = 0; i < n; i++)
            {
                var t = Trophies.All[i];
                var p = book.Progress(t);
                bool won = book.Won(t.Id);
                string sub = (won ? "★ " : p.Now + "/" + p.Of + "  ·  ") + hub.F("al_coins", t.Coins);
                var card = MenuRow.Card(content, "Tr_" + t.Id, 1 - h * (i + 1) + .004f, 1 - h * i - .004f, t.Icon, hub.T(t.Key), sub, rtl, .8f);
                var img = card.GetComponent<Image>();
                if (img && won) img.color = new Color(1f, .9f, .55f);
                if (!won)
                {
                    var ic = card.Find("Icon"); var ii = ic ? ic.GetComponent<Image>() : null;
                    if (ii) ii.color = new Color(1, 1, 1, .45f);
                }
                var badge = UiKit.Icon(card, "Mark", won ? "trophy" : "lock", Vector2.zero, Vector2.one);
                UiKit.At((RectTransform)badge.transform, new Vector2(.84f, .14f), new Vector2(.97f, .86f), rtl);
                badge.preserveAspect = true;
                if (!won) badge.color = new Color(1, 1, 1, .5f);
            }
        }
    }

    /// Fix up the hara (idea 16): three streets of places, each fixed up three times with coins; a finished street pays gems
    /// and a sticker and opens the next one. Every place is drawn from plain shapes that get brighter with each level.
    public static class HaraView
    {
        static readonly Color Ribbon = UiKit.Leaf;

        public static GameObject Open(MenuHub hub)
        {
            bool rtl = hub.Rtl;
            GameObject pop = null;
            pop = UiKit.Popup(hub.Root, "Hara", hub.T("al_hara"), Ribbon, new Vector2(.03f, .05f), new Vector2(.97f, .88f), () => hub.Close(pop), out var body);
            var sub = UiKit.Dark(body, "Sub", Vector2.zero, Vector2.one, 26, UiKit.LineStart(rtl));
            sub.font = ArabicLabel.Font; UiKit.At(sub, new Vector2(0, .925f), new Vector2(.6f, 1), rtl);
            ArabicLabel.Set(sub, hub.T("al_hara_sub"));
            var coinsBox = UiKit.Rect("CoinsBox", body, Vector2.zero, Vector2.one); UiKit.At(coinsBox, new Vector2(.64f, .93f), new Vector2(.98f, .995f), rtl);
            var coins = UiKit.Pill(coinsBox, "Coins", "coin", Vector2.zero, Vector2.one);
            var labels = new string[HaraPlan.Streets];
            for (int i = 0; i < labels.Length; i++) labels[i] = hub.T(HaraPlan.StreetKeys[i]);
            var area = UiKit.Rect("Street", body, new Vector2(0, .075f), new Vector2(1, .835f));
            var foot = UiKit.Dark(body, "Foot", new Vector2(0, 0), new Vector2(1, .07f), 28);
            foot.font = ArabicLabel.Font;
            Button[] tabs = null; int shown = 0;
            System.Action<int> show = null;
            show = s =>
            {
                shown = s;
                var hara = AlbumStore.Hara;
                AlbumKit.ShowTab(tabs, s, Ribbon);
                AlbumKit.Clear(area);
                coins.text = UiKit.Num(Wallet.Coins);
                Street(hub, area, s, rtl, () => show(shown));
                int stars = hara.Stars(s), of = HaraPlan.StreetSize(s) * HaraPlan.Levels;
                string next = s + 1 < HaraPlan.Streets ? hub.F("al_hara_next", hub.T(HaraPlan.StreetKeys[s + 1])) : hub.T("al_hara_all");
                ArabicLabel.Set(foot, "★ " + stars + "/" + of + "  ·  " + (hara.StreetDone(s) && s + 1 == HaraPlan.Streets ? hub.T("al_hara_all") : next));
            };
            tabs = AlbumKit.Tabs(body, new Vector2(0, .845f), new Vector2(1, .915f), labels, Ribbon, rtl, s =>
            {
                UiKit.Click?.Invoke();
                if (!AlbumStore.Hara.Open(s)) { hub.Toast(hub.F("al_hara_locked", hub.T(HaraPlan.StreetKeys[Mathf.Max(0, s - 1)]))); return; }
                show(s);
            });
            int first = 0; for (int s = HaraPlan.Streets - 1; s >= 0; s--) if (AlbumStore.Hara.Open(s) && !AlbumStore.Hara.StreetDone(s)) { first = s; break; }
            show(first);
            return pop;
        }

        static void Street(MenuHub hub, RectTransform area, int street, bool rtl, System.Action redraw)
        {
            var places = new List<HaraPlace>(HaraPlan.OnStreet(street));
            int rows = (places.Count + 1) / 2;
            for (int i = 0; i < places.Count; i++)
            {
                int col = i % 2, row = i / 2;
                var min = new Vector2(col * .5f + .01f, 1 - (row + 1) / (float)rows + .008f);
                var max = new Vector2((col + 1) * .5f - .01f, 1 - row / (float)rows - .008f);
                Place(hub, area, places[i], min, max, rtl, redraw);
            }
            int k = 0; foreach (Transform t in area) UiTween.Pop(t, .03f * k++, .7f);
        }

        static void Place(MenuHub hub, RectTransform area, HaraPlace p, Vector2 min, Vector2 max, bool rtl, System.Action redraw)
        {
            var hara = AlbumStore.Hara;
            int lv = hara.Level(p.Id);
            var cell = UiKit.Rect("P_" + p.Id, area, Vector2.zero, Vector2.one); UiKit.At(cell, min, max, rtl);
            UiKit.Row(cell, "Bg", Vector2.zero, Vector2.one);
            var draw = UiKit.Rect("Drawing", cell, new Vector2(.04f, .4f), new Vector2(.96f, .97f));
            Building(draw, p, lv);
            // name and stars
            var name = UiKit.Dark(cell, "Name", new Vector2(.04f, .24f), new Vector2(.62f, .4f), 28, UiKit.LineStart(rtl));
            UiKit.At(name, new Vector2(.04f, .24f), new Vector2(.62f, .4f), rtl);
            ArabicLabel.Set(name, hub.T(p.Key));
            for (int s = 0; s < HaraPlan.Levels; s++)
            {
                var st = UiKit.Icon(cell, "Star" + s, "star", Vector2.zero, Vector2.one);
                UiKit.At((RectTransform)st.transform, new Vector2(.64f + s * .11f, .25f), new Vector2(.74f + s * .11f, .39f), rtl);
                st.preserveAspect = true;
                st.color = s < lv ? Color.white : new Color(.3f, .25f, .3f, .35f);
            }
            // the fix button
            int cost = hara.NextCost(p.Id);
            bool open = hara.Open(p.Street);
            var b = UiKit.Btn(cell, "Fix", new Vector2(.06f, .03f), new Vector2(.94f, .22f), cost < 0 ? UiKit.Slate : open ? UiKit.Sun : UiKit.Slate, 30);
            var t = b.GetComponentInChildren<Text>();
            if (cost >= 0)
            {
                UiKit.Icon(b.transform, "Coin", "coin", new Vector2(.04f, .14f), new Vector2(.2f, .9f));
                t.rectTransform.anchorMin = new Vector2(.2f, .14f);
                ArabicLabel.Set(t, hub.F("al_fix", UiKit.Num(cost)));
            }
            else { ArabicLabel.Set(t, hub.T("al_max")); b.interactable = false; }
            b.onClick.AddListener(() =>
            {
                var h = AlbumStore.Hara;
                int coins = Wallet.Coins, before = coins;
                var res = h.Fix(p.Id, ref coins);
                switch (res)
                {
                    case FixResult.NoCoins: hub.Toast(hub.T("m_need_coins")); return;
                    case FixResult.Locked: hub.Toast(hub.F("al_hara_locked", hub.T(HaraPlan.StreetKeys[Mathf.Max(0, p.Street - 1)]))); return;
                    case FixResult.Maxed: case FixResult.Unknown: return;
                }
                if (!Wallet.SpendCoins(before - coins)) { AlbumStore.Reload(); hub.Toast(hub.T("m_need_coins")); return; }   // the wallet moved meanwhile: nothing changes
                AlbumStore.Save();
                hub.Sfx("yay", .7f);
                if (res == FixResult.StreetDone)
                {
                    int gems = HaraPlan.StreetGems(p.Street);
                    Wallet.AddGems(gems);
                    string gift = AlbumStore.GiveSticker(hub.Lang);
                    hub.Toast(hub.F("al_hara_street_done", hub.T(HaraPlan.StreetKeys[p.Street]), gems) + "\n" + gift);
                }
                else hub.Toast(hub.F("al_hara_fixed", hub.T(p.Key)));
                redraw();
            });
        }

        /// A little building from rectangles: grey and cracked at level 0, painted, roofed, lit and decorated as it is fixed.
        static void Building(RectTransform r, HaraPlace p, int lv)
        {
            var paint = new Color(p.R, p.G, p.B);
            var grey = new Color(.62f, .6f, .62f);
            float k = lv / (float)HaraPlan.Levels;
            var wall = Color.Lerp(grey, paint, .25f + .75f * k);
            UiKit.Img(r, "Ground", new Vector2(0, 0), new Vector2(1, .1f), lv >= 2 ? new Color(.45f, .72f, .4f) : new Color(.55f, .5f, .45f));
            UiKit.Img(r, "Wall", new Vector2(.14f, .08f), new Vector2(.86f, .72f), wall);
            if (lv >= 1) UiKit.Img(r, "Roof", new Vector2(.08f, .68f), new Vector2(.92f, .84f), Color.Lerp(paint, Color.black, .3f));
            if (lv >= 2)
            {   // a striped awning over the door
                for (int i = 0; i < 6; i++)
                    UiKit.Img(r, "Awning" + i, new Vector2(.26f + i * .08f, .44f), new Vector2(.34f + i * .08f, .52f), i % 2 == 0 ? Color.white : Color.Lerp(paint, UiKit.Red, .5f));
            }
            var door = UiKit.Img(r, "Door", new Vector2(.43f, .08f), new Vector2(.57f, .42f), lv >= 1 ? new Color(.5f, .32f, .2f) : new Color(.35f, .3f, .28f));
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? .2f : .64f;
                var lit = lv >= 2 ? new Color(1f, .9f, .45f) : lv == 1 ? new Color(.75f, .88f, 1f) : new Color(.28f, .26f, .3f);
                var w = UiKit.Img(r, "Window" + i, new Vector2(x, .48f), new Vector2(x + .16f, .64f), lit);
                if (lv == 0) w.transform.localRotation = Quaternion.Euler(0, 0, i == 0 ? 8 : -6);   // crooked shutters
            }
            if (lv == 0)
            {   // cracks across the wall
                var c1 = UiKit.Img(r, "Crack1", new Vector2(.2f, .25f), new Vector2(.4f, .27f), new Color(.25f, .22f, .24f)); c1.transform.localRotation = Quaternion.Euler(0, 0, 25);
                var c2 = UiKit.Img(r, "Crack2", new Vector2(.62f, .2f), new Vector2(.8f, .22f), new Color(.25f, .22f, .24f)); c2.transform.localRotation = Quaternion.Euler(0, 0, -30);
            }
            var ic = UiKit.Icon(r, "Sign", p.Icon, new Vector2(.4f, .74f), new Vector2(.6f, .98f));
            ic.preserveAspect = true; if (lv == 0) ic.color = new Color(1, 1, 1, .4f);
            if (lv >= HaraPlan.Levels)
            {   // lights on the roof and a little flag
                for (int i = 0; i < 5; i++)
                    UiKit.Img(r, "Bulb" + i, new Vector2(.12f + i * .17f, .86f), new Vector2(.17f + i * .17f, .91f), i % 2 == 0 ? UiKit.Sun : UiKit.Pink);
                var sp = UiKit.Icon(r, "Sparkle", "sparkle", new Vector2(.82f, .76f), new Vector2(1f, 1f)); sp.preserveAspect = true;
                sp.gameObject.AddComponent<UiPulse>().Amount = .15f;
            }
            door.raycastTarget = false;
        }
    }

    /// The word of the day (idea 21): which letters are found, the streak and today's prize.
    public static class WordView
    {
        public static GameObject Open(MenuHub hub)
        {
            var w = AlbumStore.Word; int day = Loadout.Today;
            GameObject pop = null;
            pop = UiKit.Popup(hub.Root, "Word", hub.T("al_word_title"), UiKit.Sun, new Vector2(.06f, .3f), new Vector2(.94f, .7f), () => hub.Close(pop), out var body);
            var tiles = UiKit.Rect("Tiles", body, new Vector2(.05f, .55f), new Vector2(.95f, .95f));
            WordStrip.Draw(tiles, w, hub.Rtl, 64);
            int streak = w.StreakOn(day);
            var sub = UiKit.Dark(body, "Sub", new Vector2(.03f, .27f), new Vector2(.97f, .53f), 30); sub.font = ArabicLabel.Font;
            ArabicLabel.Set(sub, w.Done ? hub.T("al_word_finished") : hub.F("al_word_sub", streak));
            var prize = UiKit.Dark(body, "Prize", new Vector2(.03f, .02f), new Vector2(.97f, .25f), 34);
            int next = WordHunt.Prize(w.Done ? streak : streak + 1);
            ArabicLabel.Set(prize, w.Done ? hub.F("al_word_done", WordHunt.Prize(Mathf.Max(1, streak))) : hub.F("al_word_prize", next)
                + (WordHunt.StickerDay(w.Done ? streak : streak + 1) && !w.Done ? "  +  " + hub.T("al_streak_gift") : ""));
            return pop;
        }
    }

    /// The word's letters as tiles: found ones gold, the rest dim. Arabic reads from the right.
    public static class WordStrip
    {
        public static void Draw(RectTransform r, WordHuntState w, bool rtlWord, int size)
        {
            AlbumKit.Clear(r);
            string word = w.Word; int n = word.Length;
            bool rtl = ArabicText.IsRtl(word.Length > 0 ? word[0] : 'a');
            float wTile = 1f / Mathf.Max(n, 1);
            for (int i = 0; i < n; i++)
            {
                bool got = i < w.Got;
                var min = new Vector2(i * wTile + wTile * .08f, 0); var max = new Vector2((i + 1) * wTile - wTile * .08f, 1);
                var tile = UiKit.Rect("L" + i, r, Vector2.zero, Vector2.one); UiKit.At(tile, min, max, rtl);
                var bg = tile.gameObject.AddComponent<Image>(); bg.raycastTarget = false; bg.preserveAspect = true;
                var sp = UiKit.Spr("ui_circle"); if (sp != null) bg.sprite = sp;
                bg.color = got ? UiKit.Sun : new Color(.25f, .2f, .32f, .65f);
                var t = UiKit.Txt(tile, "T", new Vector2(0, .06f), new Vector2(1, .98f), size, TextAnchor.MiddleCenter, got ? Color.white : new Color(1, 1, 1, .45f));
                t.font = UiKit.Heavy;
                ArabicLabel.Set(t, word[i].ToString());
            }
        }
    }
}
