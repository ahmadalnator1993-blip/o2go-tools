using System;
using System.Collections.Generic;
using MomNext.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MomNext
{
    /// The story's saved one-time step (Core/Story.cs keeps the rules): the Prologue seen.
    public static class StoryStore
    {
        public static bool PrologueSeen => PlayerPrefs.GetInt(Story.PrologueKey, 0) == 1;
        public static void MarkPrologue() { PlayerPrefs.SetInt(Story.PrologueKey, 1); PlayerPrefs.Save(); }
    }

    /// The story's screens: the comic panel before a chapter (speech bubbles over round portraits, never a name, and the
    /// chapter's three goals; a tap or six seconds go on), the panel after a win (the consequence, the map pin walking on
    /// to the next stop, what the kid now carries and the teaser), and the Chapters list. Built from UiKit sprites only.
    public static class StoryViews
    {
        // ---------- portraits ----------
        static string WhoIcon(StoryWho w)
        {
            switch (w)
            {
                case StoryWho.Mom: return "shoe";
                case StoryWho.Kid: return "hero";
                case StoryWho.Neighbour: return "chat";
                case StoryWho.Seller: return "food";
                case StoryWho.Auntie: return "hand";
                case StoryWho.Teta: return "home";
                case StoryWho.Dad: return "dad";
                case StoryWho.Brother: return "hero";
                case StoryWho.Sister: return "hero";
                case StoryWho.Cat: return "cat";
                case StoryWho.Uncle: return "dad";
                case StoryWho.Driver: return "cart";
                default: return "music";
            }
        }

        static Color WhoColor(StoryWho w)
        {
            switch (w)
            {
                case StoryWho.Mom: return UiKit.Pink;
                case StoryWho.Kid: return UiKit.Sky;
                case StoryWho.Neighbour: return UiKit.Orange;
                case StoryWho.Seller: return UiKit.Sun;
                case StoryWho.Auntie: return UiKit.Purple;
                case StoryWho.Teta: return UiKit.Leaf;
                case StoryWho.Dad: return UiKit.Slate;
                case StoryWho.Brother: return UiKit.Orange;
                case StoryWho.Sister: return UiKit.Purple;
                case StoryWho.Cat: return UiKit.Sun;
                case StoryWho.Uncle: return UiKit.Red;
                case StoryWho.Driver: return UiKit.Sky;
                default: return UiKit.Pink;
            }
        }

        public static string PotIcon(PotState p)
        {
            switch (p)
            {
                case PotState.Whole: return "heart";
                case PotState.Shards: return "sparkle";
                case PotState.Pot: return "cart";
                case PotState.Seedling: return "star";
                case PotState.Gift: return "gift";
                default: return "home";
            }
        }

        static RectTransform Portrait(Transform p, string name, StoryWho who, Vector2 min, Vector2 max, bool rtl)
        {
            var r = UiKit.At(UiKit.Rect(name, p, min, max), min, max, rtl);
            var face = r.gameObject.AddComponent<Image>(); face.sprite = UiKit.Spr("ui_circle_btn"); face.preserveAspect = true;
            face.color = WhoColor(who); face.raycastTarget = false;
            var o = r.gameObject.AddComponent<Outline>(); o.effectColor = UiKit.Ink; o.effectDistance = new Vector2(5, -5);
            UiKit.Icon(r, "Icon", WhoIcon(who), new Vector2(.18f, .18f), new Vector2(.82f, .82f));
            return r;
        }

        /// A white speech bubble with a dark edge and two little dots running down towards its speaker.
        static RectTransform Bubble(Transform p, string name, string text, Vector2 min, Vector2 max, float tailX, bool rtl, int size = 40)
        {
            var b = UiKit.Img(p, name, min, max, Color.white);
            UiKit.At(b.rectTransform, min, max, rtl);
            var o = b.gameObject.AddComponent<Outline>(); o.effectColor = UiKit.Ink; o.effectDistance = new Vector2(4, -4);
            float tx = rtl ? 1 - tailX : tailX;
            for (int k = 0; k < 2; k++)
            {
                float s = k == 0 ? .055f : .035f, y = k == 0 ? -.06f : -.2f;
                var d = UiKit.Rect("Tail" + k, b.transform, new Vector2(tx - s, y - s * 1.6f), new Vector2(tx + s, y + s * 1.6f));
                var di = d.gameObject.AddComponent<Image>(); di.sprite = UiKit.Spr("ui_circle"); di.preserveAspect = true; di.color = Color.white; di.raycastTarget = false;
                var dout = d.gameObject.AddComponent<Outline>(); dout.effectColor = UiKit.Ink; dout.effectDistance = new Vector2(3, -3);
            }
            var t = UiKit.Dark(b.transform, "T", new Vector2(.05f, .08f), new Vector2(.95f, .92f), size);
            ArabicLabel.Set(t, text);
            return b.rectTransform;
        }

        static Action Once(GameObject root, Action then)
        {
            bool used = false;
            return () =>
            {
                if (used || root == null) return;
                used = true;
                UiKit.Close(root, then);
            };
        }

        static RectTransform Overlay(MenuHub hub, string name, float dimAlpha, out CanvasGroup cg)
        {
            var root = UiKit.Rect(name, hub.Root, Vector2.zero, Vector2.one);
            var dim = root.gameObject.AddComponent<Image>(); dim.color = new Color(.05f, .03f, .1f, dimAlpha); dim.raycastTarget = true;
            cg = root.gameObject.AddComponent<CanvasGroup>(); cg.alpha = 0; UiTween.Fade(cg, 0, 1, .2f);
            root.SetAsLastSibling();
            return root;
        }

        static void Ribbon(Transform panel, string text, Color c)
        {
            var rb = UiKit.Rect("Ribbon", panel, new Vector2(.08f, 1), new Vector2(.92f, 1));
            rb.offsetMin = new Vector2(0, -60); rb.offsetMax = new Vector2(0, 70);
            var ri = rb.gameObject.AddComponent<Image>(); ri.color = c; ri.raycastTarget = false;
            var rs = UiKit.Spr("ui_ribbon"); if (rs != null) { ri.sprite = rs; ri.type = Image.Type.Sliced; }
            var tt = UiKit.Title(rb, "Title", new Vector2(.12f, .24f), new Vector2(.88f, .9f), 46);
            ArabicLabel.Set(tt, text);
        }

        static string[] Goals(MenuHub hub, int id)
        {
            var def = CampaignBook.Get(id);
            if (def == null) return new[] { hub.T("sy_prologue_goal") };
            return new[] { hub.T("c_goal_finish"), hub.F("c_goal_coins", def.CoinGoal), hub.T(def.Boss ? "c_goal_clean_boss" : "c_goal_clean") };
        }

        // ---------- before the run ----------

        /// The chapter's comic panel. done runs once when it closes (a tap, or after seconds; 0 = only a tap).
        public static GameObject Before(MenuHub hub, int chapter, Action done, float seconds = 6f)
        {
            var ch = Story.Get(chapter);
            if (hub == null || ch == null) { done?.Invoke(); return null; }
            var l = hub.Lang; bool rtl = hub.Rtl; int w = ch.World;
            var root = Overlay(hub, "StoryBefore", .88f, out var cg);
            var close = Once(root.gameObject, done);
            var tap = root.gameObject.AddComponent<Button>(); tap.transition = Selectable.Transition.None;
            tap.onClick.AddListener(() => close());

            // the comic frame: the world's sky, its ground, the title ribbon
            var frame = UiKit.Panel(root, "Frame", new Vector2(.05f, .37f), new Vector2(.95f, .88f), WorldLook.Sky[w]);
            var fo = frame.gameObject.AddComponent<Outline>(); fo.effectColor = UiKit.Ink; fo.effectDistance = new Vector2(6, -6);
            UiKit.Img(frame.transform, "Ground", new Vector2(.015f, .015f), new Vector2(.985f, .3f), WorldLook.Ground[w]);
            var glow = UiKit.Rect("Glow", frame.transform, new Vector2(.1f, .45f), new Vector2(.9f, 1f));
            var gi = glow.gameObject.AddComponent<Image>(); gi.sprite = UiKit.Spr("ui_glow"); gi.color = new Color(1, 1, 1, .3f); gi.raycastTarget = false;
            Ribbon(frame.transform, Story.Title(chapter, l) + (ch.Finale ? "  ·  " + hub.T("sy_finale") : ""), WorldLook.Node[w]);
            UiTween.Pop(frame.transform);

            // the speakers in reading order: the first one on the side reading starts from
            var who = new List<StoryWho>();
            foreach (var b in ch.Before) if (!who.Contains(b.Who)) who.Add(b.Who);
            for (int s = 0; s < who.Count && s < 2; s++)
            {
                var pr = Portrait(frame.transform, "Who" + s, who[s], s == 0 ? new Vector2(.03f, .05f) : new Vector2(.67f, .05f), s == 0 ? new Vector2(.33f, .4f) : new Vector2(.97f, .4f), rtl);
                var bob = pr.gameObject.AddComponent<UiBob>(); bob.Pixels = 8; bob.Phase = s * 1.7f;
                UiTween.Pop(pr, .1f + s * .15f);
            }
            for (int k = 0; k < ch.Before.Length && k < 2; k++)
            {
                int side = Mathf.Max(0, who.IndexOf(ch.Before[k].Who));
                float y0 = k == 0 ? .64f : .41f, y1 = k == 0 ? .88f : .63f;
                var min = side == 0 ? new Vector2(.03f, y0) : new Vector2(.25f, y0);
                var max = side == 0 ? new Vector2(.75f, y1) : new Vector2(.97f, y1);
                var bub = Bubble(frame.transform, "Line" + k, UiText.Get(ch.Before[k].Key, l), min, max, side == 0 ? .18f : .82f, rtl);
                bub.localScale = Vector3.zero;
                float d = .3f + k * 1.3f;
                UiTween.Scale(bub, Vector3.zero, Vector3.one, .4f, UiEase.OutBack, d);
                UiTween.After(bub, d, () => hub.Sfx("pick", .5f));
            }

            // what the kid carries, on the ground strip
            var carry = UiKit.Rect("Carry", frame.transform, new Vector2(.36f, .04f), new Vector2(.64f, .26f));
            UiKit.Icon(carry, "Icon", PotIcon(ch.CarryBefore), new Vector2(.25f, .38f), new Vector2(.75f, 1f));
            var ct = UiKit.Txt(carry, "T", new Vector2(-.1f, 0), new Vector2(1.1f, .38f), 24, TextAnchor.MiddleCenter, Color.white);
            ArabicLabel.Set(ct, UiText.Get(Story.PotKey(ch.CarryBefore), l));

            // the chapter's goals
            var card = UiKit.Panel(root, "Goals", new Vector2(.07f, .12f), new Vector2(.93f, .345f), UiKit.Cream).transform;
            var head = UiKit.Dark(card, "Head", new Vector2(.04f, .76f), new Vector2(.96f, .97f), 34);
            ArabicLabel.Set(head, hub.T("sy_goals"));
            var goals = Goals(hub, chapter);
            int stars = chapter > 0 ? CampaignStore.Campaign.StarsOf(chapter, false) : 0;
            for (int k = 0; k < goals.Length; k++)
            {
                float y1 = .74f - k * .235f;
                var row = (RectTransform)UiKit.Row(card, "Goal" + k, new Vector2(.03f, y1 - .21f), new Vector2(.97f, y1)).transform;
                var st = UiKit.At(UiKit.Icon(row, "Star", chapter > 0 ? "star" : "flag", Vector2.zero, Vector2.one), new Vector2(.02f, .08f), new Vector2(.11f, .92f), rtl);
                if (chapter > 0) st.color = (stars & (1 << k)) != 0 ? Color.white : new Color(.3f, .25f, .3f, .45f);
                var t = UiKit.Dark(row, "T", Vector2.zero, Vector2.one, 30, UiKit.LineStart(rtl));
                UiKit.At(t, new Vector2(.14f, .06f), new Vector2(.98f, .94f), rtl);
                ArabicLabel.Set(t, goals[k]);
            }
            UiTween.SlideIn((RectTransform)card, new Vector2(0, -60), .35f, .15f);

            // tap to go on, and the time left
            var hint = UiKit.Txt(root, "Tap", new Vector2(.1f, .055f), new Vector2(.9f, .105f), 32, TextAnchor.MiddleCenter, Color.white);
            ArabicLabel.Set(hint, hub.T("sy_tap"));
            hint.gameObject.AddComponent<UiPulse>().Amount = .05f;
            if (seconds > 0)
            {
                var fill = UiKit.Meter(root, "Time", new Vector2(.3f, .03f), new Vector2(.7f, .047f), UiKit.Sun);
                UiKit.SetMeter(fill, 1);
                UiTween.Float(root, 1, 0, seconds, v => UiKit.SetMeter(fill, v), UiEase.Linear, 0, close);
            }
            hub.Sfx("ring", .6f);
            return root.gameObject;
        }

        // ---------- after a win ----------

        /// The consequence panel. next runs once on the main button (or after autoSeconds, when above 0); other, if
        /// given, is a second, smaller button.
        public static GameObject After(MenuHub hub, int chapter, string nextLabel, Action next, string otherLabel = null, Action other = null, float autoSeconds = 0)
        {
            var ch = Story.Get(chapter);
            if (hub == null || ch == null) { next?.Invoke(); return null; }
            var l = hub.Lang; bool rtl = hub.Rtl; int w = ch.World;
            var root = Overlay(hub, "StoryAfter", .72f, out var cg);
            var goNext = Once(root.gameObject, next);
            var goOther = Once(root.gameObject, other);

            if (ch.Finale || chapter == Story.Count)
            {
                var rays = UiKit.Rect("Rays", root, new Vector2(-.3f, .45f), new Vector2(1.3f, 1.1f));
                var ri = rays.gameObject.AddComponent<Image>(); ri.sprite = UiKit.Spr("ui_rays"); ri.preserveAspect = true; ri.color = new Color(1f, .85f, .35f, .35f); ri.raycastTarget = false;
                rays.gameObject.AddComponent<UiSpin>().DegreesPerSecond = 12;
            }
            var panel = UiKit.Panel(root, "Panel", new Vector2(.04f, .1f), new Vector2(.96f, .86f), UiKit.Cream);
            UiTween.Pop(panel.transform);
            Ribbon(panel.transform, chapter == Story.Count ? hub.T("sy_the_end") : ch.Prologue ? hub.T("sy_prologue_done") : hub.F("sy_chapter_done", chapter), UiKit.Leaf);
            var body = UiKit.Rect("Body", panel.transform, new Vector2(.04f, .03f), new Vector2(.96f, 1));
            body.offsetMax = new Vector2(0, -80);

            var title = UiKit.Dark(body, "Title", new Vector2(0, .9f), new Vector2(1, .995f), 36);
            ArabicLabel.Set(title, Story.Title(chapter, l));

            // the consequence, said by its speaker
            var pr = Portrait(body, "Who", ch.After.Who, new Vector2(0, .64f), new Vector2(.22f, .88f), rtl);
            UiTween.Pop(pr, .15f);
            var bub = Bubble(body, "After", UiText.Get(ch.After.Key, l), new Vector2(.25f, .63f), new Vector2(1, .89f), .08f, rtl, 36);
            bub.localScale = Vector3.zero;
            UiTween.Scale(bub, Vector3.zero, Vector3.one, .4f, UiEase.OutBack, .3f);

            // the map strip: this world's six stops, and the pin walking on to the next one
            int from = ch.Prologue ? -1 : (chapter - 1) % CampaignBook.PerWorld, to = from + 1;
            var strip = (RectTransform)UiKit.Row(body, "Map", new Vector2(0, .43f), new Vector2(1, .6f), WorldLook.Sky[w]).transform;
            var wn = UiKit.Txt(strip, "World", new Vector2(.02f, .74f), new Vector2(.98f, 1.02f), 26, TextAnchor.MiddleCenter, Color.white);
            ArabicLabel.Set(wn, hub.F("c_world", w + 1) + "  " + CampaignBook.WorldName(w, l));
            Func<int, float> X = s => { float x = .07f + (s + 1) * (.86f / 7f); return rtl ? 1 - x : x; };
            for (int s = -1; s <= CampaignBook.PerWorld; s++)
            {
                float x = X(s);
                bool reached = s <= to;
                if (s < 0 || s == CampaignBook.PerWorld)
                {
                    string ic = s < 0 ? (w == 0 ? "home" : "flag") : (w == CampaignBook.Worlds - 1 ? "home" : "flag");
                    UiKit.Icon(strip, "End" + (s + 1), ic, new Vector2(x - .055f, .1f), new Vector2(x + .055f, .62f));
                    continue;
                }
                var dot = UiKit.Rect("Stop" + s, strip, new Vector2(x - .04f, .16f), new Vector2(x + .04f, .56f));
                var di = dot.gameObject.AddComponent<Image>(); di.sprite = UiKit.Spr("ui_circle_btn"); di.preserveAspect = true; di.raycastTarget = false;
                di.color = s == to ? UiKit.Sun : reached ? WorldLook.Node[w] : new Color(1, 1, 1, .5f);
                var dot2 = dot.gameObject.AddComponent<Outline>(); dot2.effectColor = UiKit.Ink; dot2.effectDistance = new Vector2(3, -3);
                if (s == CampaignBook.PerWorld - 1) UiKit.Icon(dot, "Crown", "crown", new Vector2(.1f, .7f), new Vector2(.9f, 1.4f));
            }
            var pin = UiKit.Rect("Pin", strip, Vector2.zero, Vector2.zero);
            var pi = pin.gameObject.AddComponent<Image>(); pi.sprite = UiKit.IconSprite("hero"); pi.preserveAspect = true; pi.raycastTarget = false;
            Action<float> place = x => { if (pin) { pin.anchorMin = new Vector2(x - .05f, .34f); pin.anchorMax = new Vector2(x + .05f, .98f); pin.offsetMin = pin.offsetMax = Vector2.zero; } };
            float fx = X(from), tx = X(to);
            place(fx);
            UiTween.Float(pin, fx, tx, 1f, place, UiEase.OutCubic, .7f, () => hub.Sfx("ring", .6f));

            // what the kid carries now
            var potRow = (RectTransform)UiKit.Row(body, "Pot", new Vector2(0, .305f), new Vector2(1, .415f)).transform;
            bool changed = ch.CarryBefore != ch.CarryAfter;
            if (changed)
            {
                var old = UiKit.At(UiKit.Icon(potRow, "Old", PotIcon(ch.CarryBefore), Vector2.zero, Vector2.one), new Vector2(.02f, .08f), new Vector2(.12f, .92f), rtl);
                old.color = new Color(1, 1, 1, .55f);
                UiKit.At(UiKit.Icon(potRow, "Arrow", "play", Vector2.zero, Vector2.one), new Vector2(.13f, .25f), new Vector2(.19f, .75f), rtl)
                    .rectTransform.localEulerAngles = new Vector3(0, 0, rtl ? 180 : 0);
            }
            var now = UiKit.At(UiKit.Icon(potRow, "Now", PotIcon(ch.CarryAfter), Vector2.zero, Vector2.one), changed ? new Vector2(.2f, .04f) : new Vector2(.02f, .08f), changed ? new Vector2(.31f, .96f) : new Vector2(.12f, .92f), rtl);
            if (changed) { now.transform.localScale = Vector3.zero; UiTween.Scale(now.transform, Vector3.zero, Vector3.one, .5f, UiEase.OutBack, 1.4f); UiTween.After(now, 1.4f, () => hub.Sfx("yay", .5f)); }
            var pt = UiKit.Dark(potRow, "T", Vector2.zero, Vector2.one, 30, UiKit.LineStart(rtl));
            UiKit.At(pt, new Vector2(changed ? .33f : .14f, .06f), new Vector2(.98f, .94f), rtl);
            ArabicLabel.Set(pt, hub.F("sy_carry", UiText.Get(Story.PotKey(ch.CarryAfter), l)));

            // the teaser
            var teaser = (RectTransform)UiKit.Row(body, "Teaser", new Vector2(0, .15f), new Vector2(1, .29f), new Color(1f, .93f, .62f)).transform;
            var tt = UiKit.Dark(teaser, "T", Vector2.zero, Vector2.one, 30, UiKit.LineStart(rtl));
            UiKit.At(tt, new Vector2(.03f, .06f), new Vector2(.97f, .94f), rtl);
            ArabicLabel.Set(tt, hub.T("sy_next_label") + "  " + UiText.Get(ch.TeaserKey, l));
            UiTween.Pop(teaser, 1.8f, .8f);

            // the buttons
            bool two = other != null && !string.IsNullOrEmpty(otherLabel);
            var nb = UiKit.Btn(body, "Next", Vector2.zero, Vector2.one, UiKit.Leaf, 44);
            UiKit.At((RectTransform)nb.transform, two ? new Vector2(.36f, 0) : new Vector2(.1f, 0), new Vector2(two ? 1f : .9f, .12f), rtl);
            UiKit.Icon(nb.transform, "Icon", "play", new Vector2(.04f, .14f), new Vector2(.18f, .9f));
            nb.GetComponentInChildren<Text>().rectTransform.anchorMin = new Vector2(.16f, .1f);
            UiKit.Label(nb, nextLabel);
            nb.gameObject.AddComponent<UiPulse>().Amount = .04f;
            nb.onClick.AddListener(() => goNext());
            if (two)
            {
                var ob = UiKit.Btn(body, "Other", Vector2.zero, Vector2.one, UiKit.Sky, 34);
                UiKit.At((RectTransform)ob.transform, new Vector2(0, 0), new Vector2(.33f, .12f), rtl);
                UiKit.Label(ob, otherLabel);
                ob.onClick.AddListener(() => goOther());
            }
            if (autoSeconds > 0)
            {
                var fill = UiKit.Meter(body, "Auto", new Vector2(.3f, .125f), new Vector2(.7f, .14f), UiKit.Sun);
                UiKit.SetMeter(fill, 1);
                UiTween.Float(root, 1, 0, autoSeconds, v => UiKit.SetMeter(fill, v), UiEase.Linear, 0, goNext);
            }
            hub.Sfx("yay", .7f);
            return root.gameObject;
        }

        // ---------- the Chapters list ----------

        public static GameObject Chapters(MenuHub hub)
        {
            bool rtl = hub.Rtl; var l = hub.Lang;
            CampaignStore.LoadConfig();
            var camp = CampaignStore.Campaign; bool flag = StoryStore.PrologueSeen;
            int next = Story.Next(camp, flag);
            GameObject pop = null;
            pop = UiKit.Popup(hub.Root, "Chapters", hub.T("sy_chapters"), UiKit.Leaf, new Vector2(.04f, .05f), new Vector2(.96f, .9f), () => hub.Close(pop), out var body);

            bool over = next > Story.Count;
            var cont = MenuRow.Big(body, "Continue", .875f, .995f, over ? UiKit.Sun : UiKit.Leaf, over ? "crown" : "play", Story.RowLabel(camp, flag, l), Story.RowSub(camp, flag, l), rtl);
            if (!over) cont.gameObject.AddComponent<UiPulse>().Amount = .025f;
            cont.onClick.AddListener(() => { if (Story.Next(camp, flag) <= Story.Count) Play(hub, Story.Next(camp, flag)); });
            var count = UiKit.Dark(body, "Count", new Vector2(0, .82f), new Vector2(1, .87f), 30);
            ArabicLabel.Set(count, hub.F("sy_count", Story.DoneCount(camp, flag), Story.Count + 1));

            var view = UiKit.Rect("View", body, Vector2.zero, new Vector2(1, .815f));
            view.gameObject.AddComponent<RectMask2D>();
            var vimg = view.gameObject.AddComponent<Image>(); vimg.color = new Color(0, 0, 0, 0); vimg.raycastTarget = true;
            var content = UiKit.Rect("Content", view, new Vector2(0, 1), new Vector2(1, 1));
            content.pivot = new Vector2(.5f, 1);
            const float RowH = 170f, Gap = 14f;
            int n = Story.Count + 1;
            content.sizeDelta = new Vector2(0, n * (RowH + Gap));
            content.anchoredPosition = Vector2.zero;
            var sr = view.gameObject.AddComponent<ScrollRect>();
            sr.content = content; sr.viewport = view; sr.horizontal = false; sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic; sr.inertia = true; sr.decelerationRate = .12f; sr.scrollSensitivity = 30;
            for (int i = 0; i < n; i++) Row(hub, content, i, i * (RowH + Gap), RowH, camp, flag);

            // scroll so the chapter to play sits near the top
            Canvas.ForceUpdateCanvases();
            float viewH = Mathf.Max(1, view.rect.height), total = content.sizeDelta.y;
            int cur = Mathf.Clamp(next, 0, Story.Count);
            if (total > viewH) sr.verticalNormalizedPosition = Mathf.Clamp01(1 - (cur * (RowH + Gap) - viewH * .3f) / (total - viewH));
            return pop;
        }

        static void Row(MenuHub hub, RectTransform content, int i, float top, float h, CampaignSave camp, bool flag)
        {
            var l = hub.Lang; bool rtl = hub.Rtl;
            var holder = UiKit.Rect("Chapter" + i, content, new Vector2(0, 1), new Vector2(1, 1));
            holder.pivot = new Vector2(.5f, 1); holder.anchoredPosition = new Vector2(0, -top); holder.sizeDelta = new Vector2(0, h);
            var st = Story.State(i, camp, flag);
            string sub;
            if (st == ChapterState.Locked) sub = hub.T("sy_locked");
            else if (i == 0) sub = (st == ChapterState.Done ? hub.T("sy_done") + "  ·  " : "") + hub.T("sy_prologue_goal");
            else
            {
                var def = CampaignBook.Get(i);
                sub = (st == ChapterState.Done ? hub.T("sy_done") + "  ·  ★ " + camp.StarCount(i, false) + "/3  ·  " : "") + def.Name(l);
            }
            string icon = st == ChapterState.Done ? "check" : st == ChapterState.Current ? "play" : "lock";
            var card = MenuRow.Card(holder, "Card", 0, 1, icon, Story.Title(i, l), sub, rtl, .7f);
            var bg = card.GetComponent<Image>();
            if (bg && st == ChapterState.Current) bg.color = new Color(1f, .93f, .55f);
            if (bg && st == ChapterState.Locked) bg.color = new Color(.86f, .83f, .87f);
            if (st == ChapterState.Locked) return;
            bool current = st == ChapterState.Current;
            var b = MenuRow.End(card, "Play", current ? UiKit.Leaf : UiKit.Sky, hub.T(current ? "c_play" : "sy_replay"), current ? "play" : "replay", rtl, .27f, 32);
            if (current) b.gameObject.AddComponent<UiPulse>().Amount = .04f;
            int id = i;
            b.onClick.AddListener(() => Play(hub, id));
        }

        /// Plays a chapter: the Prologue (the 90-second chase) or the stage of the same number (its comic panel first).
        static void Play(MenuHub hub, int chapter)
        {
            var g = hub.Game;
            if (!g) return;
            if (chapter == 0) hub.Go(g.MenuPlayPrologue);
            else hub.Go(() => g.MenuPlayStage(chapter, false, null));
        }
    }
}
