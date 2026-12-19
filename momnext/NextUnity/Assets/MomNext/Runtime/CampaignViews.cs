using System;
using System.Collections.Generic;
using MomNext.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MomNext
{
    /// The campaign's colours and landmark icons, one set per world.
    public static class WorldLook
    {
        public static readonly Color[] Sky =
        {
            new Color(.98f, .78f, .5f),   // the neighbourhood: warm morning
            new Color(.55f, .86f, .5f),   // the market: green stalls
            new Color(.5f, .7f, .98f),    // above the city: open sky
            new Color(.42f, .3f, .62f),   // wedding nights
            new Color(.98f, .52f, .38f),  // the great escape
        };
        public static readonly Color[] Ground =
        {
            new Color(.93f, .62f, .36f), new Color(.36f, .7f, .36f), new Color(.34f, .52f, .86f), new Color(.27f, .18f, .44f), new Color(.86f, .34f, .26f),
        };
        public static readonly Color[] Node = { UiKit.Orange, UiKit.Leaf, UiKit.Sky, UiKit.Purple, UiKit.Red };
        public static readonly string[][] Landmarks =
        {
            new[] { "home", "cat", "food", "paw" },
            new[] { "cart", "food", "coins_pile", "gift" },
            new[] { "flag", "star", "sparkle", "globe" },
            new[] { "heart", "sparkle", "music", "crown" },
            new[] { "scooter", "shoe", "flame", "trophy" },
        };
        public static Color HardTint(Color c) => Color.Lerp(c, new Color(.25f, .1f, .2f), .45f);
    }

    /// The world map: the 30 stages as round stops on a winding road that climbs through the five worlds, each world on
    /// its own coloured band with its landmarks, its name and its star count, and the 12-star chest and the 18-star prize
    /// at its top. The current stage pulses with the chosen hero standing on it; locked stages show a lock; won ones their
    /// stars. A stage that opened since the map was last seen pops open. Tapping a stop opens its card.
    public static class WorldMapView
    {
        const float Step = 250f, Bottom = 300f, WorldGap = 330f;   // pixels on the 1080x1920 canvas
        const string SeenKey = "momnext_map_seen";

        public static GameObject Open(MenuHub hub, bool hard = false)
        {
            var g = hub.Game; bool rtl = hub.Rtl; var l = hub.Lang;
            CampaignStore.LoadConfig();
            var camp = CampaignStore.Campaign;
            if (hard && !camp.HardOpen) hard = false;

            var root = UiKit.Rect("WorldMap", hub.Root, Vector2.zero, Vector2.one);
            var bg = root.gameObject.AddComponent<Image>(); bg.color = hard ? new Color(.16f, .08f, .16f) : new Color(.99f, .9f, .74f); bg.raycastTarget = true;
            var cg = root.gameObject.AddComponent<CanvasGroup>(); cg.alpha = 0; UiTween.Fade(cg, 0, 1, .2f);
            GameObject self = root.gameObject;

            // ---------- the scrolling road ----------
            var view = UiKit.Rect("View", root, new Vector2(0, 0), new Vector2(1, .885f));
            view.gameObject.AddComponent<RectMask2D>();
            var vimg = view.gameObject.AddComponent<Image>(); vimg.color = new Color(0, 0, 0, 0); vimg.raycastTarget = true;
            var content = UiKit.Rect("Content", view, new Vector2(0, 0), new Vector2(1, 0));
            content.pivot = new Vector2(.5f, 0);
            var ys = new float[CampaignBook.Count + 1];
            float y = Bottom;
            for (int id = 1; id <= CampaignBook.Count; id++)
            {
                if (id > 1 && (id - 1) % CampaignBook.PerWorld == 0) y += WorldGap;
                ys[id] = y; y += Step;
            }
            float height = y + 300f;
            content.sizeDelta = new Vector2(0, height);
            var sr = view.gameObject.AddComponent<ScrollRect>();
            sr.content = content; sr.horizontal = false; sr.vertical = true; sr.movementType = ScrollRect.MovementType.Elastic;
            sr.inertia = true; sr.decelerationRate = .12f; sr.scrollSensitivity = 30; sr.viewport = view;

            // world bands, landmarks and banners
            for (int w = 0; w < CampaignBook.Worlds; w++)
            {
                int first = w * CampaignBook.PerWorld + 1, last = first + CampaignBook.PerWorld - 1;
                float y0 = ys[first] - (w == 0 ? Bottom : WorldGap * .5f + 40), y1 = ys[last] + WorldGap * .5f + 40;
                var band = Band(content, "World" + (w + 1), y0, y1, hard ? WorldLook.HardTint(WorldLook.Sky[w]) : WorldLook.Sky[w]);
                Ground(band, hard ? WorldLook.HardTint(WorldLook.Ground[w]) : WorldLook.Ground[w]);
                Decor(band, w, y1 - y0);
                Banner(content, w, ys[first] - (w == 0 ? 205f : 235f), camp, hard, l);
                Rewards(hub, content, w, ys[last] + 175f, camp, hard, self);
            }

            // the dotted road between stops
            for (int id = 1; id < CampaignBook.Count; id++)
            {
                var a = Pos(id, ys[id]); var b = Pos(id + 1, ys[id + 1]);
                bool done = camp.Won(id, hard);
                for (int k = 1; k <= 5; k++)
                {
                    float t = k / 6f;
                    var p = Vector2.Lerp(a, b, t) + new Vector2(Mathf.Sin(t * Mathf.PI) * 30f * (id % 2 == 0 ? 1 : -1), 0);
                    var dot = Dot(content, "Road" + id + "_" + k, p, 26f);
                    dot.color = done ? new Color(1f, .96f, .82f) : new Color(1, 1, 1, .45f);
                }
            }

            // the stops
            int current = camp.Current(hard);
            int seen = PlayerPrefs.GetInt(SeenKey + (hard ? "_hard" : ""), 1);
            RectTransform currentNode = null;
            for (int id = 1; id <= CampaignBook.Count; id++)
            {
                var node = Stop(hub, content, id, Pos(id, ys[id]), camp, hard, id == current, self);
                if (id == current) currentNode = node;
                if (id == current && current > seen && camp.IsOpen(id, hard))
                {   // newly open: the lock pops off, the stop pops in
                    UiTween.Pop(node, .5f, .2f);
                    bool world = id % CampaignBook.PerWorld == 1 && id > 1;
                    UiTween.After(node, .5f, () => { hub.Sfx("ring", .8f); hub.Toast(hub.T(world ? "c_new_world" : "c_new_stage")); });
                }
            }
            PlayerPrefs.SetInt(SeenKey + (hard ? "_hard" : ""), Mathf.Max(seen, current)); PlayerPrefs.Save();

            // the hero on the current stop
            if (currentNode)
            {
                var hero = UiKit.Rect("Hero", currentNode, new Vector2(.08f, .92f), new Vector2(.92f, 1.9f));
                var hi = hero.gameObject.AddComponent<Image>(); hi.sprite = UiKit.IconSprite("hero"); hi.preserveAspect = true; hi.raycastTarget = false;
                var sh = hero.gameObject.AddComponent<Shadow>(); sh.effectDistance = new Vector2(0, -6); sh.effectColor = new Color(0, 0, 0, .35f);
                hero.gameObject.AddComponent<UiBob>().Pixels = 14;
                if (!hard) MetaViews.StepsBadge(currentNode, current, hub);   // round v4 #24: every round moves the chapter a step
            }

            // scroll so the current stop sits a little under the middle, then glide the last part
            Canvas.ForceUpdateCanvases();
            float viewH = Mathf.Max(1, view.rect.height);
            float target = Mathf.Clamp01((ys[Mathf.Max(1, current)] - viewH * .42f) / Mathf.Max(1, height - viewH));
            float from = Mathf.Clamp01(target - .08f);
            sr.verticalNormalizedPosition = from;
            UiTween.Float(content, from, target, .8f, v => { if (sr) sr.verticalNormalizedPosition = v; }, UiEase.OutCubic, .15f);

            // ---------- the top bar ----------
            var bar = UiKit.Rect("Bar", root, new Vector2(0, .885f), new Vector2(1, 1));
            var bari = bar.gameObject.AddComponent<Image>(); bari.color = hard ? new Color(.3f, .12f, .24f) : UiKit.Purple; bari.raycastTarget = true;
            var fade = UiKit.Rect("Fade", root, new Vector2(0, .86f), new Vector2(1, .885f));
            var fi = fade.gameObject.AddComponent<Image>(); fi.sprite = UiKit.Spr("ui_fade_top"); fi.color = new Color(0, 0, 0, .25f); fi.raycastTarget = false;
            var back = UiKit.IconBtn(bar, "Back", "back", Vector2.zero, Vector2.one, UiKit.Orange);
            UiKit.At((RectTransform)back.transform.parent, new Vector2(.02f, .12f), new Vector2(.16f, .88f), rtl);
            back.onClick.AddListener(() => hub.Close(self));
            var title = UiKit.Title(bar, "Title", Vector2.zero, Vector2.one, 54);
            UiKit.At(title, new Vector2(.17f, .5f), new Vector2(.62f, .95f), rtl);
            title.alignment = UiKit.LineStart(rtl);
            ArabicLabel.Set(title, hub.T(hard ? "c_hard" : "c_campaign"));
            var stars = UiKit.Pill(bar, "Stars", "star", Vector2.zero, Vector2.one);
            UiKit.At((RectTransform)stars.transform.parent, new Vector2(.18f, .1f), new Vector2(.42f, .48f), rtl);
            stars.text = camp.TotalStars(hard) + "/" + CampaignBook.Count * 3;
            var coins = UiKit.Pill(bar, "Coins", "coin", Vector2.zero, Vector2.one);
            UiKit.At((RectTransform)coins.transform.parent, new Vector2(.44f, .1f), new Vector2(.7f, .48f), rtl);
            coins.text = UiKit.Num(Wallet.Coins);
            Action refresh = () => { if (coins) coins.text = UiKit.Num(Wallet.Coins); if (stars) stars.text = camp.TotalStars(hard) + "/" + CampaignBook.Count * 3; };
            Wallet.Changed += refresh;
            root.gameObject.AddComponent<OnDestroyHook>().Do = () => Wallet.Changed -= refresh;

            var mode = UiKit.Btn(bar, "Mode", Vector2.zero, Vector2.one, camp.HardOpen ? (hard ? UiKit.Sun : UiKit.Red) : UiKit.Slate, 30);
            UiKit.At((RectTransform)mode.transform, new Vector2(.72f, .16f), new Vector2(.98f, .84f), rtl);
            UiKit.Icon(mode.transform, "Icon", camp.HardOpen ? "flame" : "lock", new Vector2(.04f, .18f), new Vector2(.28f, .86f));
            mode.GetComponentInChildren<Text>().rectTransform.anchorMin = new Vector2(.26f, .12f);
            UiKit.Label(mode, hub.T(hard ? "c_normal" : "c_hard"));
            mode.onClick.AddListener(() =>
            {
                if (!camp.HardOpen) { hub.Toast(hub.T("c_hard_locked")); return; }
                hub.Close(self, () => hub.Push(Open(hub, !hard)));
            });
            root.SetAsLastSibling();
            return self;
        }

        static Vector2 Pos(int id, float y) => new Vector2(Mathf.Sin(id * 1.05f) * 300f, y);

        static RectTransform Band(RectTransform content, string name, float y0, float y1, Color c)
        {
            var r = UiKit.Rect(name, content, new Vector2(0, 0), new Vector2(1, 0));
            r.pivot = new Vector2(.5f, 0); r.anchoredPosition = new Vector2(0, y0); r.sizeDelta = new Vector2(0, y1 - y0);
            var i = r.gameObject.AddComponent<Image>(); i.color = c; i.raycastTarget = false;
            var glow = UiKit.Rect("Glow", r, new Vector2(-.2f, .35f), new Vector2(1.2f, 1.05f));
            var gi = glow.gameObject.AddComponent<Image>(); gi.sprite = UiKit.Spr("ui_glow"); gi.color = new Color(1, 1, 1, .22f); gi.raycastTarget = false;
            return r;
        }

        /// Rolling hills along both edges of a band, so the road seems to wind between them.
        static void Ground(RectTransform band, Color c)
        {
            for (int i = 0; i < 6; i++)
            {
                bool left = i % 2 == 0; float k = i / 6f;
                var h = UiKit.Rect("Hill" + i, band, new Vector2(left ? -.22f : .72f, k - .04f), new Vector2(left ? .28f : 1.22f, k + .2f));
                var hi = h.gameObject.AddComponent<Image>(); hi.sprite = UiKit.Spr("ui_circle"); hi.color = Color.Lerp(c, Color.white, .08f * (i % 3)); hi.raycastTarget = false;
            }
        }

        /// The world's landmarks: big soft icons standing on the hills at both edges.
        static void Decor(RectTransform band, int w, float h)
        {
            var icons = WorldLook.Landmarks[w];
            for (int i = 0; i < 6; i++)
            {
                bool left = i % 2 == 1; float k = .08f + i * .15f;
                var r = UiKit.Rect("Mark" + i, band, new Vector2(left ? .02f : .8f, k), new Vector2(left ? .2f : .98f, k + 130f / Mathf.Max(200, h)));
                var im = r.gameObject.AddComponent<Image>(); im.sprite = UiKit.IconSprite(icons[i % icons.Length]); im.preserveAspect = true;
                im.color = new Color(1, 1, 1, .85f); im.raycastTarget = false;
                var sh = r.gameObject.AddComponent<Shadow>(); sh.effectDistance = new Vector2(0, -8); sh.effectColor = new Color(0, 0, 0, .25f);
                var bob = r.gameObject.AddComponent<UiBob>(); bob.Pixels = 6; bob.Phase = i * .9f; bob.Speed = 1f;
            }
        }

        static void Banner(RectTransform content, int w, float y, CampaignSave camp, bool hard, Lang l)
        {
            var r = UiKit.Rect("Banner" + (w + 1), content, new Vector2(.1f, 0), new Vector2(.9f, 0));
            r.pivot = new Vector2(.5f, .5f); r.anchoredPosition = new Vector2(0, y); r.sizeDelta = new Vector2(0, 130);
            var i = r.gameObject.AddComponent<Image>(); i.sprite = UiKit.Spr("ui_ribbon"); i.type = Image.Type.Sliced;
            i.color = hard ? WorldLook.HardTint(WorldLook.Node[w]) : WorldLook.Node[w]; i.raycastTarget = false;
            var t = UiKit.Title(r, "Name", new Vector2(.12f, .36f), new Vector2(.88f, .96f), 46);
            ArabicLabel.Set(t, UiText.Format("c_world", l, w + 1) + "  " + CampaignBook.WorldName(w, l));
            var s = UiKit.Title(r, "Stars", new Vector2(.3f, .02f), new Vector2(.7f, .42f), 32, UiKit.Sun);
            s.text = "★ " + camp.WorldStars(w, hard) + "/" + CampaignBook.PerWorld * 3;
        }

        /// The 12-star chest and (normal mode) the 18-star prize, side by side above the world's last stop.
        static void Rewards(MenuHub hub, RectTransform content, int w, float y, CampaignSave camp, bool hard, GameObject map)
        {
            var row = UiKit.Rect("Rewards" + (w + 1), content, new Vector2(.22f, 0), new Vector2(.78f, 0));
            row.pivot = new Vector2(.5f, .5f); row.anchoredPosition = new Vector2(0, y); row.sizeDelta = new Vector2(0, 150);
            RewardStop(hub, row, "Chest", "gift", new Vector2(hard ? .3f : 0, 0), new Vector2(hard ? .7f : .46f, 1),
                camp.ChestClaimed(w, hard), camp.ChestReady(w, hard), GameConfig.ChestStars, camp.WorldStars(w, hard), () =>
                {
                    int c = camp.ClaimChest(w, hard);
                    if (c <= 0) return;
                    CampaignStore.Save(); Wallet.AddCoins(c);
                    hub.Sfx("yay", .9f); hub.Toast(hub.F("m_got_coins", UiKit.Num(c)));
                    hub.Close(map, () => hub.Push(Open(hub, hard)));
                });
            if (hard) return;
            RewardStop(hub, row, "Prize", "crown", new Vector2(.54f, 0), new Vector2(1, 1),
                camp.PrizeClaimed(w), camp.PrizeReady(w), CampaignBook.PerWorld * 3, camp.WorldStars(w, false), () =>
                {
                    var id = camp.ClaimPrize(w);
                    if (id == null) return;
                    CampaignStore.Garage.Skins.Add(id); CampaignStore.Save();
                    hub.Sfx("yay", .9f); hub.Toast(hub.F("c_prize_got", hub.T("prize_" + id)));
                    hub.Close(map, () => hub.Push(Open(hub, false)));
                });
        }

        static void RewardStop(MenuHub hub, RectTransform row, string name, string icon, Vector2 min, Vector2 max, bool claimed, bool ready, int need, int have, Action claim)
        {
            var b = UiKit.IconBtn(row, name, claimed ? "check" : icon, min, max, claimed ? UiKit.Slate : ready ? UiKit.Sun : new Color(.75f, .7f, .8f));
            var cap = UiKit.Txt(b.transform.parent, "Need", new Vector2(-.3f, -.32f), new Vector2(1.3f, .02f), 30, TextAnchor.MiddleCenter, Color.white);
            cap.font = UiKit.Heavy; UiKit.Outlined(cap, 2.5f);
            cap.text = claimed ? "✓" : "★ " + Mathf.Min(have, need) + "/" + need;
            if (ready) { b.gameObject.AddComponent<UiPulse>().Amount = .1f; UiKit.Badge(b.transform); }
            b.onClick.AddListener(() =>
            {
                if (claimed) return;
                if (!ready) { hub.Toast("★ " + have + "/" + need); return; }
                claim();
            });
        }

        static RectTransform Stop(MenuHub hub, RectTransform content, int id, Vector2 at, CampaignSave camp, bool hard, bool current, GameObject map)
        {
            var def = CampaignBook.Get(id);
            bool open = camp.IsOpen(id, hard), won = camp.Won(id, hard);
            float size = def.Boss ? 210f : 170f;
            var r = UiKit.Rect("Stage" + id, content, new Vector2(.5f, 0), new Vector2(.5f, 0));
            r.pivot = new Vector2(.5f, .5f); r.anchoredPosition = at; r.sizeDelta = new Vector2(size, size);
            var shadow = UiKit.Rect("Shadow", r, new Vector2(.08f, -.12f), new Vector2(.92f, .18f));
            var shi = shadow.gameObject.AddComponent<Image>(); shi.sprite = UiKit.Spr("ui_shadow") ?? UiKit.Spr("ui_circle"); shi.color = new Color(0, 0, 0, .3f); shi.raycastTarget = false;
            var face = r.gameObject.AddComponent<Image>(); face.sprite = UiKit.Spr("ui_circle_btn"); face.preserveAspect = true; face.raycastTarget = true;
            Color c = WorldLook.Node[def.World]; if (hard) c = WorldLook.HardTint(c);
            face.color = !open ? new Color(.62f, .6f, .66f) : current ? UiKit.Sun : c;
            var ring = r.gameObject.AddComponent<Outline>(); ring.effectColor = UiKit.Ink; ring.effectDistance = new Vector2(4, -4);
            var b = r.gameObject.AddComponent<Button>(); b.targetGraphic = face; r.gameObject.AddComponent<UiPress>();
            if (open)
            {
                var n = UiKit.Title(r, "N", new Vector2(0, .14f), new Vector2(1, .9f), def.Boss ? 80 : 68);
                n.text = id.ToString();
            }
            else UiKit.Icon(r, "Lock", "lock", new Vector2(.26f, .24f), new Vector2(.74f, .8f));
            if (def.Boss) UiKit.Icon(r, "Crown", "crown", new Vector2(.22f, .78f), new Vector2(.78f, 1.22f));
            // the three stars under the stop
            int s = camp.StarsOf(id, hard);
            if (won)
                for (int k = 0; k < 3; k++)
                {
                    bool on = (s & (1 << k)) != 0;
                    var st = UiKit.Icon(r, "Star" + k, "star", new Vector2(.02f + k * .33f, -.3f), new Vector2(.32f + k * .33f, .02f));
                    st.color = on ? Color.white : new Color(.2f, .15f, .25f, .45f);
                    st.rectTransform.localEulerAngles = new Vector3(0, 0, (1 - k) * 14f);
                }
            if (current && open) { var p = r.gameObject.AddComponent<UiPulse>(); p.Amount = .08f; p.Speed = 3.6f; }
            b.onClick.AddListener(() =>
            {
                UiKit.Click?.Invoke();
                if (!camp.IsOpen(id, hard)) { hub.Toast(hub.T("c_locked_stage")); return; }
                hub.Push(StageCard.Open(hub, id, hard));
            });
            return r;
        }

        static Image Dot(RectTransform content, string name, Vector2 at, float size)
        {
            var r = UiKit.Rect(name, content, new Vector2(.5f, 0), new Vector2(.5f, 0));
            r.pivot = new Vector2(.5f, .5f); r.anchoredPosition = at; r.sizeDelta = new Vector2(size, size);
            var i = r.gameObject.AddComponent<Image>(); i.sprite = UiKit.Spr("ui_circle"); i.raycastTarget = false;
            return i;
        }
    }

    /// Runs an action when its object goes (unsubscribing from static events).
    public sealed class OnDestroyHook : MonoBehaviour
    {
        public Action Do;
        void OnDestroy() { Do?.Invoke(); Do = null; }
    }

    /// A stage's card: its name and world, the distance, the three star goals (ticked once earned), the first-win reward,
    /// and the boosts to take in: a shield and a magnet (one from the stash, or free with an ad) and a vehicle trial (an
    /// ad). PLAY starts the stage; stash items are used only then, and an ad's boost belongs to this card only.
    public static class StageCard
    {
        public static GameObject Open(MenuHub hub, int id, bool hard)
        {
            var g = hub.Game; bool rtl = hub.Rtl; var l = hub.Lang;
            var def = CampaignBook.Get(id); var camp = CampaignStore.Campaign; var items = CampaignStore.Items;
            GameObject pop = null;
            Color ribbon = hard ? WorldLook.HardTint(WorldLook.Node[def.World]) : WorldLook.Node[def.World];
            pop = UiKit.Popup(hub.Root, "StageCard", UiText.Format("c_stage", l, id) + "  ·  " + CampaignBook.WorldName(def.World, l), ribbon, new Vector2(.04f, .08f), new Vector2(.96f, .86f), () => hub.Close(pop), out var body);

            var name = UiKit.Title(body, "Name", new Vector2(0, .89f), new Vector2(1, .99f), 60, UiKit.Orange);
            ArabicLabel.Set(name, def.Name(l));
            var where = UiKit.Dark(body, "World", new Vector2(0, .83f), new Vector2(1, .89f), 32);
            ArabicLabel.Set(where, Story.Title(id, l) + (def.Boss ? "  ·  " + hub.T("c_boss") + "  ·  " + hub.T("boss_card") : "") + (hard ? "  ·  " + hub.T("c_hard") : ""));
            var dist = UiKit.Pill(body, "Distance", "flag", new Vector2(.2f, .755f), new Vector2(.8f, .825f));
            ArabicLabel.Set(dist, UiText.Format("c_distance", l, UiKit.Num(def.Metres(hard))));

            int s = camp.StarsOf(id, hard);
            string[] goals = { hub.T("c_goal_finish"), UiText.Format("c_goal_coins", l, def.CoinGoal), hub.T(def.Boss ? "c_goal_clean_boss" : "c_goal_clean") };
            for (int k = 0; k < 3; k++)
            {
                float y1 = .735f - k * .085f;
                var row = (RectTransform)UiKit.Row(body, "Goal" + k, new Vector2(0, y1 - .075f), new Vector2(1, y1)).transform;
                var st = UiKit.At(UiKit.Icon(row, "Star", "star", Vector2.zero, Vector2.one), new Vector2(.02f, .1f), new Vector2(.12f, .9f), rtl);
                bool on = (s & (1 << k)) != 0;
                st.color = on ? Color.white : new Color(.3f, .25f, .3f, .4f);
                var t = UiKit.Dark(row, "T", Vector2.zero, Vector2.one, 34, UiKit.LineStart(rtl));
                UiKit.At(t, new Vector2(.15f, .08f), new Vector2(.86f, .92f), rtl);
                ArabicLabel.Set(t, goals[k]);
                if (on) UiKit.At(UiKit.Icon(row, "Done", "check", Vector2.zero, Vector2.one), new Vector2(.88f, .14f), new Vector2(.98f, .86f), rtl);
            }

            // the first win reward (paid once)
            var reward = (RectTransform)UiKit.Row(body, "Reward", new Vector2(0, .395f), new Vector2(1, .475f), new Color(1f, .93f, .62f)).transform;
            UiKit.At(UiKit.Icon(reward, "Coin", "coins_pile", Vector2.zero, Vector2.one), new Vector2(.02f, .08f), new Vector2(.13f, .92f), rtl);
            var rt = UiKit.Dark(reward, "T", Vector2.zero, Vector2.one, 34, UiKit.LineStart(rtl));
            UiKit.At(rt, new Vector2(.15f, .08f), new Vector2(.98f, .92f), rtl);
            int first = def.FirstWinBonus(hard) + (def.Boss ? GameConfig.WorldEndCoins * (hard ? 2 : 1) : 0);
            ArabicLabel.Set(rt, camp.Won(id, hard) ? hub.T("c_replay_hint") : hub.T("c_first_win") + "  +" + UiKit.Num(first));

            // boosts
            var bl = UiKit.Dark(body, "Boosts", new Vector2(0, .33f), new Vector2(1, .385f), 32);
            ArabicLabel.Set(bl, hub.T("c_boosts"));
            var chosen = new HashSet<string>(); var fromStash = new HashSet<string>(); var byAd = new HashSet<string>();
            Boost(hub, body, 0, Stash.Shield, "shield", "item_shield", RewardPlacements.FreeShield, items, chosen, fromStash, byAd);
            Boost(hub, body, 1, Stash.Magnet, "magnet", "item_magnet", RewardPlacements.FreeMagnet, items, chosen, fromStash, byAd);
            Boost(hub, body, 2, Stash.RideTrial, "scooter", "item_ride_trial", RewardPlacements.VehicleTrial, items, chosen, fromStash, byAd);

            var play = UiKit.Btn(body, "Play", new Vector2(.1f, .01f), new Vector2(.9f, .115f), UiKit.Leaf, 60);
            UiKit.Icon(play.transform, "Icon", "play", new Vector2(.06f, .16f), new Vector2(.2f, .9f));
            UiKit.Label(play, hub.T("c_play"));
            play.gameObject.AddComponent<UiPulse>().Amount = .035f;
            play.onClick.AddListener(() =>
            {
                var take = new List<string>();
                foreach (var k in chosen)
                {
                    if (byAd.Contains(k)) { take.Add(k); continue; }
                    if (fromStash.Contains(k) && CampaignStore.Items.Use(k)) take.Add(k);
                }
                CampaignStore.Save();
                hub.Go(() => g.MenuPlayStage(id, hard, take.ToArray()));
            });
            return pop;
        }

        static void Boost(MenuHub hub, RectTransform body, int slot, string item, string icon, string label, string placement, Stash items,
            HashSet<string> chosen, HashSet<string> fromStash, HashSet<string> byAd)
        {
            float x0 = slot / 3f + .01f, x1 = (slot + 1) / 3f - .01f;
            var card = UiKit.Panel(body, "Boost" + slot, new Vector2(x0, .13f), new Vector2(x1, .325f), UiKit.CreamDark).transform;
            UiKit.Icon(card, "Icon", icon, new Vector2(.28f, .52f), new Vector2(.72f, .96f));
            var name = UiKit.Dark(card, "Name", new Vector2(.02f, .36f), new Vector2(.98f, .54f), 26);
            ArabicLabel.Set(name, hub.T(label));
            var btn = UiKit.Btn(card, "Take", new Vector2(.06f, .04f), new Vector2(.94f, .34f), UiKit.Purple, 24);
            int have = items.Of(item);
            Action show = null;
            show = () =>
            {
                bool on = chosen.Contains(item);
                UiKit.Skin(btn, on ? UiKit.Leaf : have > 0 ? UiKit.Sky : UiKit.Purple, 24);
                UiKit.Label(btn, on ? hub.T("c_ready") : have > 0 ? hub.F("c_use_one", have) : hub.T("c_free_ad"));
            };
            show();
            btn.onClick.AddListener(() =>
            {
                if (chosen.Contains(item))
                {   // take it back out (an ad's boost stays earned for this card)
                    if (byAd.Contains(item)) return;
                    chosen.Remove(item); fromStash.Remove(item); show(); return;
                }
                if (have > 0) { chosen.Add(item); fromStash.Add(item); hub.Sfx("pick", .6f); UiTween.Pop(card, 0, .8f); show(); return; }
                if (!Money.AdReady) { hub.Toast(hub.T("m_ad_not_ready")); return; }
                btn.interactable = false;
                Money.Rewarded(placement, ok =>
                {
                    if (btn) btn.interactable = true;
                    if (!ok || byAd.Contains(item)) return;   // closed early: nothing; never twice
                    byAd.Add(item); chosen.Add(item);
                    hub.Sfx("yay", .7f); if (card) UiTween.Pop(card, 0, .7f);
                    show();
                });
            });
        }
    }

    /// The stage result: "You got away!" or "Caught!", the stars flying in one by one (new ones bigger, with a ring),
    /// the goals ticked, the run's coins and the first-win reward counting up into the total, what opened (next stage,
    /// a world, a chest, a prize, hard mode), then Double coins (ad, once), Next or Retry, and the map.
    public static class StageResultView
    {
        public static GameObject Show(MenuHub hub, HaraGame g, StageOutcome o, int runCoins, int metres)
        {
            if (hub == null) return null;
            hub.CloseAll();
            var l = hub.Lang; bool rtl = hub.Rtl; var def = CampaignBook.Get(o.Stage);
            var camp = CampaignStore.Campaign;
            GameObject pop = null;
            pop = UiKit.Popup(hub.Root, "StageResult", hub.T(o.Won ? "c_win" : "c_lose"), o.Won ? UiKit.Leaf : UiKit.Red,
                new Vector2(.04f, .07f), new Vector2(.96f, .86f), null, out var body);
            hub.Push(pop);
            var panel = body.parent;
            if (o.Won)
            {
                var rays = UiKit.Rect("Rays", pop.transform, new Vector2(-.3f, .45f), new Vector2(1.3f, 1.15f));
                var ri = rays.gameObject.AddComponent<Image>(); ri.sprite = UiKit.Spr("ui_rays"); ri.preserveAspect = true; ri.color = new Color(1f, .85f, .35f, .35f); ri.raycastTarget = false;
                rays.gameObject.AddComponent<UiSpin>().DegreesPerSecond = 12;
                rays.SetSiblingIndex(0);
            }

            var name = UiKit.Dark(body, "Stage", new Vector2(0, .9f), new Vector2(1, .99f), 38);
            ArabicLabel.Set(name, UiText.Format("c_stage", l, o.Stage) + "  " + def.Name(l) + (o.Hard ? "  ·  " + hub.T("c_hard") : ""));

            // three stars, flying in one after the other
            float delay = .35f;
            for (int k = 0; k < 3; k++)
            {
                bool on = (o.StarsNow & (1 << k)) != 0, fresh = (o.NewStars & (1 << k)) != 0;
                float lift = k == 1 ? .03f : 0;
                var slot = UiKit.Icon(body, "Slot" + k, "star", new Vector2(.08f + k * .29f, .7f + lift), new Vector2(.34f + k * .29f, .89f + lift));
                slot.color = new Color(.25f, .2f, .3f, .35f);
                if (!on) continue;
                var st = UiKit.Icon(slot.transform, "Star", "star", new Vector2(-.04f, -.04f), new Vector2(1.04f, 1.04f));
                st.transform.localScale = Vector3.zero;
                float d = delay; delay += .32f;
                UiTween.Scale(st.transform, Vector3.zero, Vector3.one, fresh ? .5f : .3f, UiEase.OutBack, d);
                UiTween.After(st, d, () => hub.Sfx(fresh ? "ring" : "pick", fresh ? .8f : .5f));
                if (fresh) UiTween.Rotate(st.transform, -40, 0, .5f, UiEase.OutBack, d);
            }

            // the goals, ticked
            string[] goals = { hub.T("c_goal_finish"), UiText.Format("c_goal_coins", l, def.CoinGoal), hub.T(def.Boss ? "c_goal_clean_boss" : "c_goal_clean") };
            for (int k = 0; k < 3; k++)
            {
                bool on = (o.StarsNow & (1 << k)) != 0;
                float y1 = .685f - k * .06f;
                var t = UiKit.Dark(body, "Goal" + k, new Vector2(.04f, y1 - .055f), new Vector2(.96f, y1), 28, UiKit.LineStart(rtl));
                ArabicLabel.Set(t, (on ? "✓  " : "•  ") + goals[k]);
                t.color = on ? new Color(.2f, .55f, .18f) : new Color(.45f, .35f, .3f);
            }

            // coins
            int first = o.FirstWinCoins;
            var coinsRow = (RectTransform)UiKit.Row(body, "Coins", new Vector2(0, .4f), new Vector2(1, .495f)).transform;
            UiKit.At(UiKit.Icon(coinsRow, "Icon", "coin", Vector2.zero, Vector2.one), new Vector2(.02f, .1f), new Vector2(.12f, .9f), rtl);
            var cl = UiKit.Dark(coinsRow, "Label", Vector2.zero, Vector2.one, 30, UiKit.LineStart(rtl));
            UiKit.At(cl, new Vector2(.14f, .06f), new Vector2(.62f, .94f), rtl);
            ArabicLabel.Set(cl, hub.T("c_run_coins") + (first > 0 ? "\n" + hub.T("c_first_win") + " +" + UiKit.Num(first) : ""));
            var total = UiKit.Title(coinsRow, "Total", Vector2.zero, Vector2.one, 64, UiKit.Sun);
            UiKit.At(total, new Vector2(.62f, .04f), new Vector2(.98f, .96f), rtl);
            total.text = "+0";
            int to = runCoins + first;
            UiTween.Float(total, 0, to, Mathf.Clamp(to / 120f, .6f, 1.4f), v => { if (total) total.text = "+" + UiKit.Num(Mathf.RoundToInt(v)); }, UiEase.OutCubic, delay);
            UiTween.After(total, delay + Mathf.Clamp(to / 120f, .6f, 1.4f), () => { if (total) UiTween.Pop(total.transform, 0, .8f); });

            // what opened
            var news = new List<string>();
            if (o.NewBest && runCoins > 0) news.Add(hub.T("c_new_best"));
            if (o.OpenedNext) news.Add(hub.T(o.Stage % CampaignBook.PerWorld == 0 ? "c_new_world" : "c_new_stage"));
            if (o.FirstWinCoins > 0 && def.Boss) news.Add(hub.F("c_world_bonus", GameConfig.WorldEndCoins * (o.Hard ? 2 : 1)));
            if (o.HardOpened) news.Add(hub.T("c_sub_hard"));
            var nt = UiKit.Dark(body, "News", new Vector2(.02f, .3f), new Vector2(.98f, .395f), 30);
            nt.color = UiKit.Orange; nt.font = UiKit.Heavy;
            // deep study #10/#18/#24/#29: the family's goals, today's challenge, the season and the sweets of this run
            string more = string.Join("  ·  ", HaraGame.ProgressLines);
            nt.resizeTextForBestFit = true; nt.resizeTextMinSize = 16; nt.resizeTextMaxSize = 30;
            ArabicLabel.Set(nt, string.Join("  ·  ", news) + (more.Length > 0 ? (news.Count > 0 ? "\n" : "") + more : ""));
            if (news.Count > 0 || more.Length > 0) UiTween.Pop(nt.transform, delay + .3f, .5f);

            // a chest or a prize that just became ready, to open right here
            float cx = .02f;
            if (o.ChestReady >= 0)
            {
                int w = o.ChestReady; bool hard = o.Hard;
                var b = UiKit.Btn(body, "Chest", new Vector2(cx, .215f), new Vector2(cx + .47f, .295f), UiKit.Sun, 28);
                UiKit.Icon(b.transform, "Icon", "gift", new Vector2(.03f, .12f), new Vector2(.24f, .92f));
                b.GetComponentInChildren<Text>().rectTransform.anchorMin = new Vector2(.22f, .1f);
                UiKit.Label(b, hub.T("c_chest_open"));
                b.gameObject.AddComponent<UiPulse>().Amount = .05f;
                b.onClick.AddListener(() =>
                {
                    int c = camp.ClaimChest(w, hard); if (c <= 0) return;
                    CampaignStore.Save(); Wallet.AddCoins(c);
                    hub.Sfx("yay", .9f); hub.Toast(hub.F("m_got_coins", UiKit.Num(c)));
                    b.gameObject.SetActive(false);
                });
                cx += .49f;
            }
            if (o.PrizeReady >= 0)
            {
                int w = o.PrizeReady;
                var b = UiKit.Btn(body, "Prize", new Vector2(cx, .215f), new Vector2(Mathf.Min(.98f, cx + .47f), .295f), UiKit.Pink, 28);
                UiKit.Icon(b.transform, "Icon", "crown", new Vector2(.03f, .12f), new Vector2(.24f, .92f));
                b.GetComponentInChildren<Text>().rectTransform.anchorMin = new Vector2(.22f, .1f);
                UiKit.Label(b, hub.T("c_prize"));
                b.gameObject.AddComponent<UiPulse>().Amount = .05f;
                b.onClick.AddListener(() =>
                {
                    var id = camp.ClaimPrize(w); if (id == null) return;
                    CampaignStore.Garage.Skins.Add(id); CampaignStore.Save();
                    hub.Sfx("yay", .9f); hub.Toast(hub.F("c_prize_got", hub.T("prize_" + id)));
                    b.gameObject.SetActive(false);
                });
                cx += .49f;
            }

            // «دولاب مزاج الماما» (deep study #24): the sweets this run earned buy spins
            bool wheelBelow = false;
            if (SweetStore.Jar.Spins > 0)
            {
                wheelBelow = cx > .9f;
                var wb = wheelBelow ? UiKit.Btn(body, "Mood", new Vector2(.62f, .12f), new Vector2(.9f, .2f), UiKit.Pink, 26)
                                    : UiKit.Btn(body, "Mood", new Vector2(cx, .215f), new Vector2(Mathf.Min(.98f, cx + .47f), .295f), UiKit.Pink, 28);
                UiKit.Icon(wb.transform, "Icon", "wheel", new Vector2(.03f, .12f), new Vector2(.24f, .92f));
                wb.GetComponentInChildren<Text>().rectTransform.anchorMin = new Vector2(.22f, .1f);
                UiKit.Label(wb, hub.F("mood_button", SweetStore.Jar.Spins));
                wb.gameObject.AddComponent<UiPulse>().Amount = .05f;
                wb.onClick.AddListener(() => hub.Push(MoodWheelView.Open(hub, () => { if (wb) { int n = SweetStore.Jar.Spins; wb.gameObject.SetActive(n > 0); UiKit.Label(wb, hub.F("mood_button", n)); } })));
            }

            // double coins (one ad, once)
            bool doubled = false;
            var dbl = UiKit.Btn(body, "Double", new Vector2(.1f, .12f), new Vector2(wheelBelow ? .6f : .9f, .2f), UiKit.Purple, 36);
            UiKit.Icon(dbl.transform, "Icon", "tv", new Vector2(.04f, .14f), new Vector2(.18f, .9f));
            dbl.GetComponentInChildren<Text>().rectTransform.anchorMin = new Vector2(.16f, .1f);
            UiKit.Label(dbl, hub.T("c_double") + "  +" + UiKit.Num(runCoins));
            dbl.gameObject.SetActive(runCoins > 0);
            dbl.onClick.AddListener(() =>
            {
                if (doubled) return;
                if (!Money.AdReady) { hub.Toast(hub.T("m_ad_not_ready")); return; }
                dbl.interactable = false;
                Money.Rewarded(RewardPlacements.DoubleCoins, ok =>
                {
                    if (!ok || doubled) { if (dbl) dbl.interactable = true; return; }
                    doubled = true; g.StageDoubleCoins();
                    hub.Sfx("yay", .8f); hub.Toast(hub.T("c_doubled"));
                    if (total) { total.text = "+" + UiKit.Num(to + runCoins); UiTween.Pop(total.transform, 0, .6f); }
                    if (dbl) dbl.gameObject.SetActive(false);
                });
            });

            // map · retry · next
            bool next = o.Won && o.Stage < CampaignBook.Count && camp.IsOpen(o.Stage + 1, o.Hard);
            var map = UiKit.IconBtn(body, "Map", "flag", Vector2.zero, Vector2.one, UiKit.Sky, hub.T("c_map"), 26);
            UiKit.At((RectTransform)map.transform.parent, new Vector2(.0f, .0f), new Vector2(.2f, .11f), rtl);
            map.onClick.AddListener(() => { hub.Close(pop); g.StageToMap(); });
            var retry = UiKit.Btn(body, "Retry", Vector2.zero, Vector2.one, next ? UiKit.Orange : UiKit.Leaf, 40);
            UiKit.At((RectTransform)retry.transform, new Vector2(.22f, .005f), new Vector2(next ? .52f : .98f, .105f), rtl);
            UiKit.Icon(retry.transform, "Icon", "replay", new Vector2(.04f, .14f), new Vector2(next ? .3f : .14f, .9f));
            UiKit.Label(retry, hub.T("c_retry"));
            retry.onClick.AddListener(() => { hub.Close(pop); g.StageRetry(); });
            if (next)
            {
                var nb = UiKit.Btn(body, "Next", Vector2.zero, Vector2.one, UiKit.Leaf, 46);
                UiKit.At((RectTransform)nb.transform, new Vector2(.54f, .005f), new Vector2(.98f, .105f), rtl);
                UiKit.Icon(nb.transform, "Icon", "play", new Vector2(.04f, .14f), new Vector2(.22f, .9f));
                nb.GetComponentInChildren<Text>().rectTransform.anchorMin = new Vector2(.2f, .1f);
                UiKit.Label(nb, hub.T(o.Hard ? "c_next" : "sy_next_chapter"));   // the story: Next opens the next chapter's panel
                nb.gameObject.AddComponent<UiPulse>().Amount = .04f;
                nb.onClick.AddListener(() => { hub.Close(pop); g.StageNext(o.Stage + 1, o.Hard); });
            }
            if (o.Won) hub.Sfx("yay", .7f); else hub.Sfx("lose", .6f);
            return pop;
        }
    }
}
