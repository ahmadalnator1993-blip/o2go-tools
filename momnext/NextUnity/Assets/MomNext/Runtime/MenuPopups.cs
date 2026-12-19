using System.Collections.Generic;
using MomNext.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MomNext
{
    /// Row building blocks shared by the popups: a card with an icon, a title and a line under it, and a button at the end.
    /// In Arabic every row is mirrored (icon on the right, text right-aligned, button on the left).
    public static class MenuRow
    {
        public static RectTransform Card(RectTransform body, string name, float y0, float y1, string icon, string title, string sub, bool rtl, float textEnd = .6f)
        {
            var card = (RectTransform)UiKit.Row(body, name, new Vector2(0, y0), new Vector2(1, y1)).transform;
            if (!string.IsNullOrEmpty(icon)) UiKit.At(UiKit.Icon(card, "Icon", icon, Vector2.zero, Vector2.one), new Vector2(.02f, .1f), new Vector2(.14f, .9f), rtl);
            float x0 = string.IsNullOrEmpty(icon) ? .04f : .16f;
            var t = UiKit.Dark(card, "Title", Vector2.zero, Vector2.one, 38, UiKit.LineStart(rtl));
            UiKit.At(t, new Vector2(x0, string.IsNullOrEmpty(sub) ? .1f : .46f), new Vector2(textEnd, .94f), rtl);
            ArabicLabel.Set(t, title);
            if (!string.IsNullOrEmpty(sub))
            {
                var s = UiKit.Dark(card, "Sub", Vector2.zero, Vector2.one, 26, UiKit.LineStart(rtl));
                s.color = new Color(.45f, .32f, .22f); s.font = ArabicLabel.Font;
                UiKit.At(s, new Vector2(x0, .06f), new Vector2(textEnd, .48f), rtl);
                ArabicLabel.Set(s, sub);
            }
            return card;
        }

        public static Button End(RectTransform card, string name, Color c, string label, string icon, bool rtl, float width = .36f, int size = 36)
        {
            var b = UiKit.Btn(card, name, Vector2.zero, Vector2.one, c, size);
            UiKit.At((RectTransform)b.transform, new Vector2(.98f - width, .12f), new Vector2(.98f, .9f), rtl);
            var t = b.GetComponentInChildren<Text>();
            if (!string.IsNullOrEmpty(icon))
            {
                UiKit.Icon(b.transform, "Icon", icon, new Vector2(.04f, .18f), new Vector2(.3f, .92f));
                t.rectTransform.anchorMin = new Vector2(.28f, .14f);
            }
            ArabicLabel.Set(t, label);
            return b;
        }

        /// A wide button with an icon at the start and a small second line (modes sheet, pause menu).
        public static Button Big(RectTransform body, string name, float y0, float y1, Color c, string icon, string title, string sub, bool rtl)
        {
            var b = UiKit.Btn(body, name, new Vector2(.02f, y0), new Vector2(.98f, y1), c, 46);
            UiKit.At(UiKit.Icon(b.transform, "Icon", icon, Vector2.zero, Vector2.one), new Vector2(.03f, .16f), new Vector2(.17f, .92f), rtl);
            var t = b.GetComponentInChildren<Text>();
            t.alignment = UiKit.LineStart(rtl);
            UiKit.At(t, new Vector2(.2f, string.IsNullOrEmpty(sub) ? .14f : .44f), new Vector2(.96f, .94f), rtl);
            ArabicLabel.Set(t, title);
            if (!string.IsNullOrEmpty(sub))
            {
                var s = UiKit.Txt(b.transform, "Sub", Vector2.zero, Vector2.one, 26, UiKit.LineStart(rtl), new Color(1, 1, 1, .95f));
                UiKit.At(s, new Vector2(.2f, .14f), new Vector2(.96f, .46f), rtl);
                ArabicLabel.Set(s, sub);
            }
            return b;
        }
    }

    /// Modes: endless (the main one), the 90-second story (and from second 20 once the training is done), the daily
    /// challenge and play as Mom.
    public static class ModesSheet
    {
        public static GameObject Open(MenuHub hub)
        {
            var g = hub.Game; bool rtl = hub.Rtl;
            GameObject pop = null;
            pop = UiKit.Popup(hub.Root, "Modes", hub.T("m_modes"), UiKit.Purple, new Vector2(.04f, .05f), new Vector2(.96f, .86f), () => hub.Close(pop), out var body);
            bool skip = g.TutorialDone;
            int n = (skip ? 7 : 6) + 2; float h = 1f / n;   // + the sibling race and a friend's ghost (AlbumCodes.cs)
            int i = 0;
            System.Func<float> y = () => 1 - h * (i + 1) + .012f;
            var camp = CampaignStore.Campaign;
            MenuRow.Big(body, "Campaign", y(), y() + h - .024f, UiKit.Red, "star", hub.T("c_campaign"),
                hub.T("c_sub_campaign") + "  ★" + camp.TotalStars(false) + "/90", rtl).onClick.AddListener(() => { hub.Close(pop); hub.OpenMap(); }); i++;
            MenuRow.Big(body, "Endless", y(), y() + h - .024f, UiKit.Sun, "play", hub.T("start_endless"), hub.T("m_sub_endless"), rtl).onClick.AddListener(() => hub.Go(g.MenuPlayEndless)); i++;
            bool pro = StoryStore.PrologueSeen;   // the story (StoryViews.cs): where it stands, and its Chapters list
            MenuRow.Big(body, "Story", y(), y() + h - .024f, UiKit.Leaf, "book", Story.RowLabel(camp, pro, hub.Lang), Story.RowSub(camp, pro, hub.Lang), rtl).onClick.AddListener(() => { hub.Close(pop); hub.OpenChapters(); }); i++;
            if (skip) { MenuRow.Big(body, "Skip", y(), y() + h - .024f, UiKit.Sky, "replay", hub.T("start_skip"), hub.T("m_sub_skip"), rtl).onClick.AddListener(() => hub.Go(() => g.MenuPlayStory(true))); i++; }
            MenuRow.Big(body, "Daily", y(), y() + h - .024f, UiKit.Purple, "flag", hub.T("start_daily"), hub.T("m_sub_daily"), rtl).onClick.AddListener(() => hub.Go(g.MenuPlayDaily)); i++;
            MenuRow.Big(body, "Ladder", y(), y() + h - .024f, UiKit.Orange, "trophy", hub.T("m_ladder"), hub.T("m_sub_ladder"), rtl).onClick.AddListener(() => hub.Push(LadderView.Open(hub))); i++;
            MenuRow.Big(body, "Mom", y(), y() + h - .024f, UiKit.Pink, "heart", hub.T("start_mom"), hub.T("m_sub_mom"), rtl).onClick.AddListener(() => hub.Go(g.MenuPlayMom)); i++;
            MenuRow.Big(body, "Sibling", y(), y() + h - .024f, UiKit.Orange, "hand", hub.T("sib_title"), hub.T("sib_sub"), rtl).onClick.AddListener(hub.OpenSibling); i++;
            MenuRow.Big(body, "Ghost", y(), y() + h - .024f, UiKit.Sky, "hero", hub.T("gh_title"), hub.T("gh_sub"), rtl).onClick.AddListener(hub.OpenGhostCode);
            int k = 0; foreach (Transform t in body) UiTween.Pop(t, .05f + .045f * k++, .6f);
            return pop;
        }
    }

    /// Pause: resume (big), settings, home, and quick music / sound switches.
    public static class PauseView
    {
        public static GameObject Open(MenuHub hub)
        {
            bool rtl = hub.Rtl;
            var pop = UiKit.Popup(hub.Root, "Pause", hub.T("m_paused"), UiKit.Sky, new Vector2(.08f, .24f), new Vector2(.92f, .74f), null, out var body);
            MenuRow.Big(body, "Resume", .7f, .97f, UiKit.Leaf, "play", hub.T("m_resume"), null, rtl).onClick.AddListener(hub.Resume);
            MenuRow.Big(body, "Settings", .43f, .66f, UiKit.Sky, "gear", hub.T("m_settings"), null, rtl).onClick.AddListener(hub.OpenSettings);
            MenuRow.Big(body, "Home", .17f, .4f, UiKit.Orange, "home", hub.T("m_home"), null, rtl).onClick.AddListener(() => { hub.CloseAll(); hub.Home(); });
            var music = UiKit.IconBtn(body, "Music", GameSettings.Music ? "music" : "music_off", new Vector2(.2f, 0), new Vector2(.45f, .15f), UiKit.Slate);
            var sound = UiKit.IconBtn(body, "Sound", GameSettings.Sfx ? "sound_on" : "sound_off", new Vector2(.55f, 0), new Vector2(.8f, .15f), UiKit.Slate);
            var mi = music.transform.Find("Icon").GetComponent<Image>(); var si = sound.transform.Find("Icon").GetComponent<Image>();
            music.onClick.AddListener(() => { GameSettings.Music = !GameSettings.Music; mi.sprite = UiKit.IconSprite(GameSettings.Music ? "music" : "music_off"); });
            sound.onClick.AddListener(() => { GameSettings.Sfx = !GameSettings.Sfx; si.sprite = UiKit.IconSprite(GameSettings.Sfx ? "sound_on" : "sound_off"); });
            return pop;
        }
    }

    /// Missions over Core/Missions.cs: the three goals with their rewards, how many are done, and swapping one goal for
    /// 100 coins or a rewarded ad (placement "mission_swap"). Goals are paid at the end of a run, as before.
    public static class MissionsView
    {
        static readonly string[] Icons = { "shoe", "coin", "star", "sparkle", "chat", "heart", "shoe", "flag" };   // MissionKind order

        public static GameObject Open(MenuHub hub)
        {
            GameObject pop = null;
            pop = UiKit.Popup(hub.Root, "Missions", hub.T("m_missions"), UiKit.Purple, new Vector2(.04f, .16f), new Vector2(.96f, .82f), () => hub.Close(pop), out var body);
            Fill(hub, body);
            return pop;
        }

        static void Fill(MenuHub hub, RectTransform body)
        {
            foreach (Transform c in body) Object.Destroy(c.gameObject);
            var g = hub.Game; bool rtl = hub.Rtl; var l = hub.Lang;
            var book = g.MenuMissions ?? MissionBook.Parse(PlayerPrefs.GetString(BedroomView.MissionKey, ""));
            var head = UiKit.Dark(body, "Done", new Vector2(0, .9f), new Vector2(1, .99f), 34);
            ArabicLabel.Set(head, UiText.Format("m_missions_done", l, book.Done));
            for (int s = 0; s < MissionBook.Slots; s++)
            {
                var m = book.Slot(s); int slot = s;
                float y1 = .88f - s * .27f, y0 = y1 - .25f;
                var card = MenuRow.Card(body, "Mission" + s, y0, y1, Icons[(int)m.Kind % Icons.Length], UiText.Format(m.Key, l, m.Target), UiText.Format("m_got_coins", l, m.Reward), rtl, .62f);
                FamilyBadge.Add(hub, card, m);   // progress worker: who gives this goal (Dad, sister, Teta) and its sweets
                var coin = MenuRow.End(card, "SwapCoins", UiKit.Sun, UiKit.Num(Economy.MissionSwapCoins), "coin", rtl, .17f, 30);
                UiKit.At((RectTransform)coin.transform, new Vector2(.63f, .14f), new Vector2(.8f, .86f), rtl);
                var ad = MenuRow.End(card, "SwapAd", UiKit.Purple, hub.T("m_swap"), "tv", rtl, .17f, 28);
                UiKit.At((RectTransform)ad.transform, new Vector2(.81f, .14f), new Vector2(.98f, .86f), rtl);
                coin.onClick.AddListener(() =>
                {
                    if (!Wallet.SpendCoins(Economy.MissionSwapCoins)) { hub.Toast(hub.T("m_need_coins")); return; }
                    Swap(hub, book, slot); Fill(hub, body);
                });
                ad.onClick.AddListener(() =>
                {
                    if (!Money.AdReady) { hub.Toast(hub.T("m_ad_not_ready")); return; }
                    Money.Rewarded("mission_swap", ok => { if (ok && body) { Swap(hub, book, slot); Fill(hub, body); } });
                });
            }
            var note = UiKit.Dark(body, "Note", new Vector2(0, 0), new Vector2(1, .07f), 26); note.font = ArabicLabel.Font;
            ArabicLabel.Set(note, hub.T("m_missions_note"));
        }

        static void Swap(MenuHub hub, MissionBook book, int slot)
        {
            book.Active[slot] = book.Next++;
            if (hub.Game.MenuMissions == book) hub.Game.SaveMissions();
            else { PlayerPrefs.SetString(BedroomView.MissionKey, book.Serialize()); PlayerPrefs.Save(); }
            hub.Sfx("pick", .6f);
        }
    }

    /// Street Legends (Core/WeeklyLadder.cs): this week's eight people of the neighbourhood and the player, highest first.
    public static class LadderView
    {
        public static GameObject Open(MenuHub hub)
        {
            GameObject pop = null;
            pop = UiKit.Popup(hub.Root, "Ladder", hub.T("m_ladder"), UiKit.Orange, new Vector2(.04f, .08f), new Vector2(.96f, .9f), () => hub.Close(pop), out var body);
            bool rtl = hub.Rtl; var l = hub.Lang;
            var lad = WeeklyLadder.Parse(PlayerPrefs.GetString(WeeklyLadder.Key, ""));
            lad.Roll(WeeklyLadder.ThisWeek());
            var head = UiKit.Dark(body, "Rank", new Vector2(0, .93f), new Vector2(1, .995f), 32);
            ArabicLabel.Set(head, UiText.Format("ladder_rank", l, lad.Rank, WeeklyLadder.Count + 1));
            string[] icons = { "cat", "heart", "home", "food", "hand", "heart", "dad", "crown" };
            var rows = new List<(int metres, string name, string sub, bool you, string icon)>();
            foreach (var r in lad.Rivals) rows.Add((r.Metres, UiText.Get(r.NameKey, l), UiText.Format("ladder_reward", l, r.Metres, r.Coins), false, r.Index < lad.Beaten ? "check" : icons[r.Index]));
            rows.Add((lad.Best, hub.T("ladder_you"), UiText.Format("ladder_m", l, lad.Best), true, "hero"));
            rows.Sort((a, b) => b.metres != a.metres ? b.metres.CompareTo(a.metres) : (a.you ? -1 : 1));
            float top = .92f, step = .75f / rows.Count;
            for (int i = 0; i < rows.Count; i++)
            {
                var r = rows[i];
                var card = MenuRow.Card(body, "Row" + i, top - (i + 1) * step + .006f, top - i * step - .006f, r.icon, (i + 1) + ".  " + r.name, r.sub, rtl, .95f);
                var bg = card.GetComponent<Image>();
                if (bg && r.you) bg.color = new Color(1f, .93f, .55f);
                UiTween.Pop(card, .04f + .035f * i, .6f);
            }
            if (lad.CanDouble)
            {   // the week's prizes once more, for a rewarded ad
                int extra = lad.EarnedCoins;
                var x2 = UiKit.Btn(body, "Double", new Vector2(.1f, .085f), new Vector2(.9f, .16f), UiKit.Purple, 32);
                UiKit.Icon(x2.transform, "Icon", "tv", new Vector2(.03f, .15f), new Vector2(.13f, .85f));
                ArabicLabel.Set(x2.GetComponentInChildren<Text>(), UiText.Format("ladder_double", l, extra));
                x2.gameObject.AddComponent<UiPulse>().Amount = .04f;
                x2.onClick.AddListener(() =>
                {
                    if (!Money.AdReady) { hub.Toast(hub.T("m_ad_not_ready")); return; }
                    Money.Rewarded(RewardPlacements.LadderDouble, ok =>
                    {
                        if (!ok) return;
                        var now = WeeklyLadder.Parse(PlayerPrefs.GetString(WeeklyLadder.Key, ""));
                        now.Roll(WeeklyLadder.ThisWeek());
                        if (!now.CanDouble) return;
                        int c = now.EarnedCoins; now.Doubled = true;
                        PlayerPrefs.SetString(WeeklyLadder.Key, now.Serialize()); PlayerPrefs.Save();
                        Wallet.AddCoins(c);
                        hub.Sfx("yay", .7f); hub.Toast(hub.F("m_got_coins", UiKit.Num(c)));
                        if (pop) x2.gameObject.SetActive(false);
                    });
                });
            }
            var note = UiKit.Dark(body, "Note", new Vector2(0, 0), new Vector2(1, .075f), 24); note.font = ArabicLabel.Font;
            ArabicLabel.Set(note, hub.T("ladder_note"));
            return pop;
        }
    }
}
