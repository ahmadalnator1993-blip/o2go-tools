using System;
using System.Collections.Generic;
using System.Globalization;
using MomNext.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MomNext
{
    /// The sibling race (idea 43): two players on one phone run the same street one after the other; the second one sees
    /// the first one's ghost; the longer run wins. The race is saved (AlbumKeys.Sibling) so the scene can reload between
    /// the two turns (with the result screen's ad gate, as after any run).
    public static class SiblingView
    {
        static readonly Color Ribbon = UiKit.Orange;

        public static GameObject Open(MenuHub hub)
        {
            var g = hub.Game; bool rtl = hub.Rtl;
            var race = AlbumStore.Sibling;
            GameObject pop = null;
            pop = UiKit.Popup(hub.Root, "Sibling", hub.T("sib_title"), Ribbon, new Vector2(.06f, .24f), new Vector2(.94f, .74f), () => hub.Close(pop), out var body);
            var how = UiKit.Dark(body, "How", new Vector2(.03f, .52f), new Vector2(.97f, .98f), 32); how.font = ArabicLabel.Font;
            if (race.Active && race.Turn > 1)
            {   // the first player has run: the second one's turn is waiting
                ArabicLabel.Set(how, hub.F("sib_p", 1) + ": " + hub.F("sib_result", race.Metres[0], race.Coins[0]));
                MenuRow.Big(body, "Go", .27f, .5f, UiKit.Leaf, "play", hub.F("sib_go", race.Turn), null, rtl).onClick.AddListener(() => hub.Go(g.AlbumSiblingBegin));
                MenuRow.Big(body, "Cancel", .02f, .24f, UiKit.Slate, "close", hub.T("sib_cancel"), null, rtl).onClick.AddListener(() => { AlbumStore.SaveSibling(null); hub.Close(pop); });
            }
            else
            {
                ArabicLabel.Set(how, hub.T("sib_how"));
                MenuRow.Big(body, "Start", .1f, .42f, UiKit.Leaf, "play", hub.T("sib_start"), hub.F("sib_go", 1), rtl).onClick.AddListener(() =>
                {
                    var r = SiblingRace.Begin((uint)UnityEngine.Random.Range(1, int.MaxValue));
                    AlbumStore.SaveSibling(r);
                    hub.Go(g.AlbumSiblingBegin);
                });
            }
            return pop;
        }

        /// Over the first player's result: pass the phone.
        public static GameObject Turn(MenuHub hub, SiblingRace race)
        {
            bool rtl = hub.Rtl;
            GameObject pop = null;
            pop = UiKit.Popup(hub.Root, "SiblingTurn", hub.F("sib_turn", race.Turn), Ribbon, new Vector2(.06f, .3f), new Vector2(.94f, .7f), () => hub.Close(pop), out var body);
            var line = UiKit.Dark(body, "P1", new Vector2(.03f, .62f), new Vector2(.97f, .97f), 38);
            ArabicLabel.Set(line, hub.F("sib_p", 1) + ": " + hub.F("sib_result", race.Metres[0], race.Coins[0]));
            MenuRow.Big(body, "Go", .3f, .6f, UiKit.Leaf, "play", hub.F("sib_go", race.Turn), null, rtl).onClick.AddListener(() =>
            {
                hub.Close(pop);
                if (hub.Game) hub.Game.AlbumSiblingNext();
            });
            MenuRow.Big(body, "Cancel", .02f, .27f, UiKit.Slate, "close", hub.T("sib_cancel"), null, rtl).onClick.AddListener(() => { AlbumStore.SaveSibling(null); hub.Close(pop); });
            return pop;
        }

        /// Over the second player's result: both runs and the winner.
        public static GameObject Result(MenuHub hub, SiblingRace race)
        {
            bool rtl = hub.Rtl;
            GameObject pop = null;
            System.Action done = () => { AlbumStore.SaveSibling(null); hub.Close(pop); };
            pop = UiKit.Popup(hub.Root, "SiblingResult", hub.T("sib_title"), Ribbon, new Vector2(.06f, .26f), new Vector2(.94f, .74f), () => done(), out var body);
            int w = race.Winner;
            var big = UiKit.Title(body, "Winner", new Vector2(.03f, .74f), new Vector2(.97f, .98f), 60, UiKit.Sun);
            ArabicLabel.Set(big, w < 0 ? hub.T("sib_draw") : hub.F("sib_wins", w + 1));
            for (int i = 0; i < SiblingRace.Players; i++)
            {
                var row = MenuRow.Card(body, "P" + i, .5f - i * .2f, .7f - i * .2f, i == w ? "crown" : "hero", hub.F("sib_p", i + 1), hub.F("sib_result", race.Metres[i], race.Coins[i]), rtl, .9f);
                if (i == w) { var img = row.GetComponent<Image>(); if (img) img.color = new Color(1f, .9f, .55f); }
            }
            var again = UiKit.Btn(body, "Again", Vector2.zero, Vector2.one, UiKit.Leaf, 36);
            UiKit.At((RectTransform)again.transform, new Vector2(.02f, .02f), new Vector2(.49f, .14f), rtl);
            UiKit.Label(again, hub.T("sib_again"));
            again.onClick.AddListener(() =>
            {
                AlbumStore.SaveSibling(SiblingRace.Begin((uint)UnityEngine.Random.Range(1, int.MaxValue)));
                hub.Close(pop);
                if (hub.Game) hub.Game.AlbumSiblingNext();
            });
            var ok = UiKit.Btn(body, "Done", Vector2.zero, Vector2.one, UiKit.Sky, 36);
            UiKit.At((RectTransform)ok.transform, new Vector2(.51f, .02f), new Vector2(.98f, .14f), rtl);
            UiKit.Label(ok, hub.T("sib_done"));
            ok.onClick.AddListener(() => done());
            if (hub.Game) hub.Sfx("yay", .8f);
            return pop;
        }
    }

    /// A friend's ghost (idea 20): the player's best daily or challenge run as a short code to copy, and a friend's code to
    /// paste and race. Offline: the code is the whole run (Core/SiblingRace.cs GhostCode), checked by replaying it.
    public static class GhostCodeView
    {
        public static GameObject Open(MenuHub hub)
        {
            var g = hub.Game; bool rtl = hub.Rtl;
            GameObject pop = null;
            pop = UiKit.Popup(hub.Root, "GhostCode", hub.T("gh_title"), UiKit.Sky, new Vector2(.04f, .2f), new Vector2(.96f, .8f), () => hub.Close(pop), out var body);
            var sub = UiKit.Dark(body, "Sub", new Vector2(.02f, .86f), new Vector2(.98f, 1), 30); sub.font = ArabicLabel.Font;
            ArabicLabel.Set(sub, hub.T("gh_sub"));
            var mine = GhostRecord.Parse(PlayerPrefs.GetString(AlbumKeys.Ghost, ""));
            var card = MenuRow.Card(body, "Mine", .64f, .84f, "hero", mine != null ? hub.F("gh_mine", mine.Distance) : hub.T("gh_none"), null, rtl, mine != null ? .6f : .96f);
            if (mine != null)
                MenuRow.End(card, "Copy", UiKit.Leaf, hub.T("gh_copy"), null, rtl, .36f, 30).onClick.AddListener(() =>
                {
                    if (!mine.Verify()) { hub.Toast(hub.T("gh_bad")); return; }
                    hub.Toast(hub.T(AlbumKit.Copy(GhostCode.Encode(mine)) ? "gh_copied" : "gh_bad"));
                });
            var fieldBox = UiKit.Rect("FieldBox", body, Vector2.zero, Vector2.one); UiKit.At(fieldBox, new Vector2(0, .44f), new Vector2(.72f, .6f), rtl);
            var field = AlbumKit.CodeField(fieldBox, "Field", Vector2.zero, Vector2.one, hub.T("gh_hint"));
            var paste = UiKit.Btn(body, "Paste", Vector2.zero, Vector2.one, UiKit.Purple, 30);
            UiKit.At((RectTransform)paste.transform, new Vector2(.75f, .44f), new Vector2(1, .6f), rtl);
            UiKit.Label(paste, hub.T("gh_paste"));
            paste.onClick.AddListener(() => field.text = AlbumKit.Paste().Trim());
            var info = UiKit.Dark(body, "Info", new Vector2(.02f, .0f), new Vector2(.98f, .16f), 30); info.font = ArabicLabel.Font;
            MenuRow.Big(body, "Race", .2f, .4f, UiKit.Sun, "play", hub.T("gh_race"), null, rtl).onClick.AddListener(() =>
            {
                var rec = GhostCode.Decode(field.text);
                if (rec == null || !rec.Verify()) { hub.Toast(hub.T("gh_bad")); ArabicLabel.Set(info, hub.T("gh_bad")); return; }
                ArabicLabel.Set(info, hub.F("gh_friend", rec.Distance));
                hub.Go(() => g.AlbumRaceGhost(rec));
            });
            return pop;
        }
    }

    /// Offline backup (idea 35): every progress key (Core/BackupCode.cs SaveKeys) as one checksummed code to copy, and a
    /// code to paste back. Purchases are not in it (Restore purchases brings them back from the store). After a restore the
    /// game asks to be closed and opened again, so nothing still in memory writes the old progress over the restored one.
    public static class BackupView
    {
        public static GameObject Open(MenuHub hub)
        {
            bool rtl = hub.Rtl;
            GameObject pop = null;
            pop = UiKit.Popup(hub.Root, "Backup", hub.T("bk_title"), UiKit.Purple, new Vector2(.04f, .16f), new Vector2(.96f, .84f), () => hub.Close(pop), out var body);
            var sub = UiKit.Dark(body, "Sub", new Vector2(.02f, .84f), new Vector2(.98f, 1), 30); sub.font = ArabicLabel.Font;
            ArabicLabel.Set(sub, hub.T("bk_sub"));
            MenuRow.Big(body, "Copy", .64f, .82f, UiKit.Leaf, "book", hub.T("bk_copy"), null, rtl).onClick.AddListener(() =>
            {
                string code = BackupCode.Export(Collect());
                hub.Toast(hub.T(AlbumKit.Copy(code) ? "bk_copied" : "bk_bad"));
            });
            var fieldBox = UiKit.Rect("FieldBox", body, Vector2.zero, Vector2.one); UiKit.At(fieldBox, new Vector2(0, .45f), new Vector2(.72f, .6f), rtl);
            var field = AlbumKit.CodeField(fieldBox, "Field", Vector2.zero, Vector2.one, hub.T("bk_hint"));
            var paste = UiKit.Btn(body, "Paste", Vector2.zero, Vector2.one, UiKit.Purple, 30);
            UiKit.At((RectTransform)paste.transform, new Vector2(.75f, .45f), new Vector2(1, .6f), rtl);
            UiKit.Label(paste, hub.T("gh_paste"));
            paste.onClick.AddListener(() => field.text = AlbumKit.Paste().Trim());
            bool armed = false;
            Button restore = null;
            restore = MenuRow.Big(body, "Restore", .24f, .42f, UiKit.Orange, "replay", hub.T("bk_restore"), null, rtl);
            restore.onClick.AddListener(() =>
            {
                if (!BackupCode.TryImport(field.text, DateTime.Now, out var entries)) { hub.Toast(hub.T("bk_bad")); armed = false; return; }
                if (!armed) { armed = true; hub.Toast(hub.T("bk_confirm")); UiKit.Label(restore, hub.T("bk_confirm")); return; }
                Apply(entries);
                Done(hub);
            });
            var note = UiKit.Dark(body, "Note", new Vector2(.02f, .0f), new Vector2(.98f, .2f), 28); note.font = ArabicLabel.Font;
            ArabicLabel.Set(note, hub.T("bk_note"));
            return pop;
        }

        static List<SaveEntry> Collect()
        {
            PlayerPrefs.Save();
            var inv = CultureInfo.InvariantCulture;
            var list = new List<SaveEntry>();
            foreach (var k in SaveKeys.All(DateTime.Now))
            {
                if (!PlayerPrefs.HasKey(k.Key)) continue;
                string v = k.Kind == SaveKind.Int ? PlayerPrefs.GetInt(k.Key, 0).ToString(inv)
                         : k.Kind == SaveKind.Float ? PlayerPrefs.GetFloat(k.Key, 0).ToString("R", inv)
                         : PlayerPrefs.GetString(k.Key, "");
                list.Add(new SaveEntry(k.Key, k.Kind, v));
            }
            return list;
        }

        /// The code replaces the progress: every progress key is cleared, then the code's values are written.
        static void Apply(List<SaveEntry> entries)
        {
            var inv = CultureInfo.InvariantCulture;
            foreach (var k in SaveKeys.All(DateTime.Now)) PlayerPrefs.DeleteKey(k.Key);
            foreach (var e in entries)
            {
                switch (e.Kind)
                {
                    case SaveKind.Int: PlayerPrefs.SetInt(e.Key, int.Parse(e.Value, NumberStyles.Integer, inv)); break;
                    case SaveKind.Float: PlayerPrefs.SetFloat(e.Key, float.Parse(e.Value, NumberStyles.Float, inv)); break;
                    default: PlayerPrefs.SetString(e.Key, e.Value ?? ""); break;
                }
            }
            PlayerPrefs.Save();
            GameSettings.Reload(); AlbumStore.Reload();
        }

        /// The last screen after a restore: no way back into the old game in memory, only closing it.
        static void Done(MenuHub hub)
        {
            hub.CloseAll();
            var pop = UiKit.Popup(hub.Root, "BackupDone", hub.T("bk_title"), UiKit.Leaf, new Vector2(.08f, .32f), new Vector2(.92f, .68f), null, out var body);
            var t = UiKit.Dark(body, "Done", new Vector2(.03f, .4f), new Vector2(.97f, .97f), 36); t.font = ArabicLabel.Font;
            ArabicLabel.Set(t, hub.T("bk_done"));
            MenuRow.Big(body, "Quit", .04f, .34f, UiKit.Orange, "close", hub.T("bk_close_game"), null, hub.Rtl).onClick.AddListener(Application.Quit);
            pop.transform.SetAsLastSibling();
        }
    }
}
