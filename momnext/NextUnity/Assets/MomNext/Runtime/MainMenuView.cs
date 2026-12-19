using System.Collections.Generic;
using MomNext.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MomNext
{
    /// The main menu: the hero stands big in the middle (the menu camera frames the kid, Mom peeks from behind), the logo on
    /// top, coins and gems at the top with + buttons to the shop, a pulsing TAP TO PLAY that starts the endless run, and round
    /// buttons around the edges: shop, room, missions on one side, daily gift, lucky wheel, heroes on the other, modes and
    /// settings. Built inside the old StartPanel, whose own buttons are hidden (their actions are called directly).
    public sealed class MainMenuView : MonoBehaviour
    {
        MenuHub _hub;
        Text _coins, _gems, _best, _tap, _hero, _modesLabel, _heroesLabel;
        Button _shop, _room, _missions, _daily, _wheel, _settings, _modes, _heroes, _play, _super, _legends, _garage, _goals, _gift, _album, _hara;
        RectTransform _word; string _wordShown;   // the word hunt's strip under the logo
        GameObject _dailyBadge, _wheelBadge, _goalsBadge, _giftBadge;
        Button _meta; GameObject _metaBadge;   // round v4: the "Every day" hub (MetaViews.cs)
        const string GiftKey = "momnext.timedgift", SeenKey = "momnext.unlock.";
        float _nextTick;
        readonly List<Transform> _anim = new List<Transform>();
        int _lastCoins = -1, _lastGems = -1, _lastBest = -1; string _lastHero;

        public static MainMenuView Create(MenuHub hub, Transform startPanel)
        {
            // the old menu's own widgets step aside; the new menu calls the same actions
            foreach (Transform c in startPanel) c.gameObject.SetActive(false);
            var root = UiKit.Rect("MainMenu", startPanel, Vector2.zero, Vector2.one);
            var v = root.gameObject.AddComponent<MainMenuView>();
            v._hub = hub;
            v.Build(root);
            v.Relabel();
            MenuBannerSpace.Attach(hub, root);   // room for the banner under the menu, never on its buttons
            return v;
        }

        void Build(RectTransform root)
        {
            var g = _hub.Game;
            // soft dark fades at the top and the bottom, so the white labels read over the street
            var top = UiKit.Rect("FadeTop", root, new Vector2(-.05f, .8f), new Vector2(1.05f, 1.05f)).gameObject.AddComponent<Image>();
            top.sprite = UiKit.Spr("ui_fade_top"); top.color = new Color(.08f, .03f, .14f, .6f); top.raycastTarget = false;
            var bottom = UiKit.Rect("FadeBottom", root, new Vector2(-.05f, -.05f), new Vector2(1.05f, .3f)).gameObject.AddComponent<Image>();
            bottom.sprite = UiKit.Spr("ui_fade_top"); bottom.color = new Color(.08f, .03f, .14f, .55f); bottom.raycastTarget = false;
            bottom.rectTransform.localScale = new Vector3(1, -1, 1);

            // the big invisible tap area over the hero
            var tap = UiKit.Rect("TapArea", root, new Vector2(.2f, .27f), new Vector2(.8f, .69f)).gameObject.AddComponent<Image>();
            tap.color = new Color(0, 0, 0, 0); tap.raycastTarget = true;
            var tapBtn = tap.gameObject.AddComponent<Button>(); tapBtn.transition = Selectable.Transition.None;
            tapBtn.onClick.AddListener(Play);

            // top bar
            _settings = UiKit.IconBtn(root, "Settings", "gear", new Vector2(.02f, .925f), new Vector2(.15f, .99f), UiKit.Slate);
            _settings.onClick.AddListener(_hub.OpenSettings);
            _meta = UiKit.IconBtn(root, "MetaHub", "star", new Vector2(.165f, .925f), new Vector2(.295f, .99f), UiKit.Pink);
            _meta.onClick.AddListener(_hub.OpenMeta);
            _metaBadge = UiKit.Badge(_meta.transform);
            _coins = UiKit.Pill(root, "Coins", "coin", new Vector2(.36f, .932f), new Vector2(.67f, .985f), () => _hub.OpenShop(0));
            _gems = UiKit.Pill(root, "Gems", "gem", new Vector2(.7f, .932f), new Vector2(.98f, .985f), () => _hub.OpenShop(1));

            // logo
            var tex = Resources.Load<Texture2D>("MomNextLogo");
            var logoBox = UiKit.Rect("LogoBox", root, new Vector2(.2f, .785f), new Vector2(.8f, .928f));   // above the hero's head, never over it
            if (tex)
            {
                var logo = UiKit.Rect("Logo", logoBox, Vector2.zero, Vector2.one).gameObject.AddComponent<RawImage>();
                logo.texture = tex; logo.raycastTarget = false;
                var fit = logo.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent; fit.aspectRatio = (float)tex.width / tex.height;
            }
            else ArabicLabel.Set(UiKit.Title(logoBox, "Title", Vector2.zero, Vector2.one, 86, UiKit.Sun), UiText.Get("title", _hub.Lang));
            logoBox.gameObject.AddComponent<UiBob>().Pixels = 8;
            _anim.Add(logoBox);

            _best = UiKit.Pill(root, "Best", "trophy", new Vector2(.3f, .7f), new Vector2(.7f, .742f));

            // side buttons, start side (left in English, right in Arabic is done by Relabel's mirror)
            _shop = Side(root, "Shop", "cart", .56f, false, UiKit.Orange, () => _hub.OpenShop(0));
            _room = Side(root, "Room", "shirt", .44f, false, UiKit.Sky, () => _hub.Go(g.MenuRoom));
            _room.transform.parent.gameObject.SetActive(false);   // Ahmad, 18 Dec: the room is dropped ("موضوع الغرف خلص")
            _missions = Side(root, "Missions", "trophy", .44f, false, UiKit.Purple, _hub.OpenMissions);
            _daily = Side(root, "Daily", "gift", .56f, true, UiKit.Pink, _hub.OpenDaily);
            _wheel = Side(root, "Wheel", "wheel", .44f, true, UiKit.Sun, _hub.OpenWheel);
            _heroes = Side(root, "Heroes", "hero", .32f, true, UiKit.Leaf, () => _hub.Go(g.MenuHeroes));
            // a super run for a rewarded ad (every shop upgrade at the top for one run), and the week's street legends
            _super = Side(root, "Super", "flame", .32f, false, UiKit.Pink, SuperRun);
            _super.gameObject.AddComponent<UiPulse>().Amount = .05f;
            _legends = Side(root, "Legends", "crown", .32f, true, UiKit.Orange, () => _hub.Push(LadderView.Open(_hub)));
            // the campaign's garage and goals, on top of each column
            _garage = Side(root, "Garage", "scooter", .675f, false, UiKit.Red, () => _hub.OpenGarage());
            _goals = Side(root, "Goals", "check", .675f, true, UiKit.Purple, () => _hub.OpenGoals());
            // the old missions list and the side heroes circle repeat the goals board and the big heroes button: one way in to each
            _missions.transform.parent.gameObject.SetActive(false);
            _heroes.transform.parent.gameObject.SetActive(false);
            // a gift every six hours, in the left column where the room used to be (deep study: a reason to come back)
            _gift = Side(root, "Gift6h", "gift", .44f, false, UiKit.Leaf, ClaimGift);
            _giftBadge = UiKit.Badge(_gift.transform);
            _dailyBadge = UiKit.Badge(_daily.transform); _wheelBadge = UiKit.Badge(_wheel.transform); _goalsBadge = UiKit.Badge(_goals.transform);
            // the album (stickers and fail trophies) and the hara to fix up, on top of the two columns; today's word under the logo
            _album = Side(root, "Album", "book", .79f, false, UiKit.Pink, () => _hub.OpenAlbum());
            _hara = Side(root, "Hara", "home", .79f, true, UiKit.Leaf, _hub.OpenHara);
            _word = UiKit.Rect("WordStrip", root, new Vector2(.3f, .748f), new Vector2(.7f, .785f));
            var wb = _word.gameObject.AddComponent<Image>(); wb.color = new Color(0, 0, 0, 0); wb.raycastTarget = true;
            var wbtn = _word.gameObject.AddComponent<Button>(); wbtn.transition = Selectable.Transition.None;
            wbtn.onClick.AddListener(() => { UiKit.Click?.Invoke(); _hub.OpenWord(); });

            // hero name (tap: the heroes screen)
            var heroPill = UiKit.Rect("HeroName", root, new Vector2(.28f, .235f), new Vector2(.72f, .275f));
            var hpBg = heroPill.gameObject.AddComponent<Image>(); hpBg.sprite = UiKit.Spr("ui_pill"); hpBg.type = Image.Type.Sliced; hpBg.pixelsPerUnitMultiplier = 1.8f;
            hpBg.color = new Color(.2f, .14f, .32f, .8f);
            var hpBtn = heroPill.gameObject.AddComponent<Button>(); hpBtn.transition = Selectable.Transition.None;
            hpBtn.onClick.AddListener(() => { UiKit.Click?.Invoke(); _hub.Go(g.MenuHeroes); });
            _hero = UiKit.Txt(heroPill, "Name", new Vector2(.05f, .05f), new Vector2(.95f, .95f), 36, TextAnchor.MiddleCenter, Color.white);
            _hero.font = UiKit.Heavy;

            // TAP TO PLAY
            _tap = UiKit.Title(root, "TapToPlay", new Vector2(.05f, .16f), new Vector2(.95f, .232f), 80, UiKit.Sun);
            var p = _tap.gameObject.AddComponent<UiPulse>(); p.Amount = .06f; p.Speed = 4f;

            // bottom row: modes, the big play button, heroes
            _modes = UiKit.Btn(root, "Modes", new Vector2(.03f, .035f), new Vector2(.34f, .118f), UiKit.Purple, 40);
            _modesLabel = _modes.GetComponentInChildren<Text>();
            IconInButton(_modes, "flag");
            _modes.onClick.AddListener(_hub.OpenModes);
            _play = UiKit.IconBtn(root, "Play", "play", new Vector2(.36f, .018f), new Vector2(.64f, .152f), UiKit.Leaf);
            _play.gameObject.AddComponent<UiPulse>().Amount = .05f;
            _play.onClick.AddListener(Play);
            var heroesBig = UiKit.Btn(root, "HeroesBig", new Vector2(.66f, .035f), new Vector2(.97f, .118f), UiKit.Sky, 40);
            _heroesLabel = heroesBig.GetComponentInChildren<Text>();
            IconInButton(heroesBig, "hero");
            heroesBig.onClick.AddListener(() => _hub.Go(g.MenuHeroes));

            _anim.AddRange(new Transform[] { _settings.transform.parent, _coins.transform.parent, _gems.transform.parent, _best.transform.parent,
                _shop.transform.parent, _room.transform.parent, _gift.transform.parent, _missions.transform.parent, _daily.transform.parent, _wheel.transform.parent, _heroes.transform.parent, _super.transform.parent, _legends.transform.parent, _garage.transform.parent, _goals.transform.parent,
                _album.transform.parent, _hara.transform.parent, _word,
                _modes.transform, _play.transform.parent, heroesBig.transform, heroPill });
            _anim.Add(_meta.transform.parent);
        }

        Button Side(RectTransform root, string name, string icon, float y, bool end, Color c, System.Action a)
        {
            var b = UiKit.IconBtn(root, name, icon, Vector2.zero, Vector2.one, c, "", 28);
            var r = (RectTransform)b.transform.parent;
            r.anchorMin = new Vector2(end ? .815f : .025f, y); r.anchorMax = new Vector2(end ? .975f : .185f, y + .105f);
            b.onClick.AddListener(() => a());
            var bob = r.gameObject.AddComponent<UiBob>(); bob.Pixels = 5; bob.Phase = y * 9 + (end ? 1 : 0);
            return b;
        }

        /// An icon at the start of a wide button, the label moved over.
        static void IconInButton(Button b, string icon)
        {
            var i = UiKit.Icon(b.transform, "Icon", icon, new Vector2(.04f, .16f), new Vector2(.3f, .94f));
            var t = b.GetComponentInChildren<Text>();
            if (t) { t.rectTransform.anchorMin = new Vector2(.28f, .14f); t.rectTransform.anchorMax = new Vector2(.96f, .96f); }
        }

        /// Watch a rewarded ad, then the run starts with every shop upgrade at the top level (RunBoost).
        void SuperRun()
        {
            var g = _hub.Game;
            if (!g || !g.MenuOnMenu || _hub.AnyOpen) return;
            if (RunBoost.SuperRun) { Play(); return; }
            if (!Money.AdReady) { _hub.Toast(_hub.T("m_ad_not_ready")); return; }
            Money.Rewarded(RewardPlacements.SuperRun, ok =>
            {
                if (!ok || !this) return;
                RunBoost.SuperRun = true;
                _hub.Toast(_hub.T("m_super_ready"));
                Play();
            });
        }

        void Play()
        {
            var g = _hub.Game;
            if (!g || !g.MenuOnMenu || _hub.AnyOpen) return;
            _hub.Sfx("yay", .5f);
            if (RunBoost.SuperRun) { _hub.Go(g.MenuPlayEndless); return; }   // the super run is an endless run
            _hub.OpenMap();                                                  // the campaign is the main mode

        }

        void OnEnable()
        {
            for (int i = 0; i < _anim.Count; i++) if (_anim[i]) UiTween.Pop(_anim[i], i * .03f, .4f);
            _lastCoins = _lastGems = _lastBest = -1; _lastHero = null;
            Refresh();
        }

        /// Labels in the current language; in Arabic the side columns swap so reading starts on the right.
        public void Relabel()
        {
            var l = _hub.Lang; bool rtl = _hub.Rtl;
            ArabicLabel.Set(_tap, UiText.Get("m_tap_play", l));
            ArabicLabel.Set(_modesLabel, UiText.Get("m_modes", l));
            ArabicLabel.Set(_heroesLabel, UiText.Get("heroes", l));
            Cap(_shop, "m_shop"); Cap(_room, "start_room"); Cap(_missions, "m_missions");
            Cap(_daily, "m_daily_gift"); Cap(_wheel, "m_wheel"); Cap(_heroes, "heroes");
            Cap(_super, "m_super"); Cap(_legends, "m_ladder"); Cap(_garage, "g_garage"); Cap(_goals, "q_goals");
            Cap(_album, "al_album"); Cap(_hara, "al_hara"); _wordShown = null;
            foreach (var b in new[] { _shop, _room, _missions, _daily, _wheel, _heroes, _super, _legends, _garage, _goals, _gift, _album, _hara })
            {
                var r = (RectTransform)b.transform.parent;
                bool end = b == _daily || b == _wheel || b == _heroes || b == _legends || b == _goals || b == _hara;
                bool right = end != rtl;
                r.anchorMin = new Vector2(right ? .815f : .025f, r.anchorMin.y); r.anchorMax = new Vector2(right ? .975f : .185f, r.anchorMax.y);
            }
            _lastBest = -1; _lastHero = null;
            Refresh();
        }

        void Cap(Button b, string key) { var t = UiKit.Caption(b); if (t) ArabicLabel.Set(t, UiText.Get(key, _hub.Lang)); }

        /// Numbers and badges (a few times a second while the menu shows).
        public void Refresh()
        {
            if (!isActiveAndEnabled || _hub == null || !_hub.Game) return;
            int c = Wallet.Coins, gm = Wallet.Gems, best = _hub.Game.BestMetres;
            if (c != _lastCoins) { bool bump = _lastCoins >= 0; _lastCoins = c; _coins.text = UiKit.Num(c); if (bump) UiTween.Pop(_coins.transform, 0, .8f); }
            if (gm != _lastGems) { _lastGems = gm; _gems.text = UiKit.Num(gm); }
            if (best != _lastBest) { _lastBest = best; ArabicLabel.Set(_best, UiText.Format("m_best", _hub.Lang, UiKit.Num(best))); _best.transform.parent.gameObject.SetActive(best > 0); }
            var h = HeroStore.Playing;
            var name = h != null ? h.Name(_hub.Lang) : UiText.Get("heroes", _hub.Lang);
            if (name != _lastHero) { _lastHero = name; ArabicLabel.Set(_hero, name); }
            int today = Loadout.Today;
            _dailyBadge.SetActive(DailyGiftView.Load().Ready(today));
            _wheelBadge.SetActive(WheelView.Load().FreeReady(today));
            _goalsBadge.SetActive(GoalsView.AnyReady());
            if (_metaBadge) _metaBadge.SetActive(MetaViews.AnyReady());
            GiftRefresh();
            Doors();
            WordRefresh();
        }

        /// Today's word as letter tiles (found ones gold); drawn again when a letter, the day or the language changes.
        void WordRefresh()
        {
            if (_word == null) return;
            bool open = Unlocks.Open(Wallet.Runs, AlbumDoor);
            if (_word.gameObject.activeSelf != open) _word.gameObject.SetActive(open);
            if (!open) return;
            var w = AlbumStore.Word;
            string key = w.Day + ":" + w.Got;
            if (key == _wordShown) return;
            _wordShown = key;
            var tiles = _word.Find("Tiles") as RectTransform;
            if (tiles == null) tiles = UiKit.Rect("Tiles", _word, Vector2.zero, Vector2.one);
            WordStrip.Draw(tiles, w, _hub.Rtl, 40);
        }

        const int AlbumDoor = Unlocks.Missions, HaraDoor = Unlocks.Shop;   // the album after the first run, the hara after the second

        void Update()
        {
            if (Time.unscaledTime < _nextTick) return;
            _nextTick = Time.unscaledTime + 1f;
            GiftRefresh();
        }

        static long NowMinutes => (long)System.Math.Floor((System.DateTime.UtcNow - new System.DateTime(2026, 1, 1, 0, 0, 0, System.DateTimeKind.Utc)).TotalMinutes);

        void GiftRefresh()
        {
            if (_gift == null) return;
            var g = TimedGift.Parse(PlayerPrefs.GetString(GiftKey, ""));
            long now = NowMinutes; bool ready = g.Ready(now);
            _giftBadge.SetActive(ready);
            var cap = UiKit.Caption(_gift);
            if (cap)
            {
                long w = g.Wait(now);
                ArabicLabel.Set(cap, ready ? "+" + g.Next : (w / 60) + ":" + (w % 60).ToString("00"));
            }
        }

        void ClaimGift()
        {
            var g = TimedGift.Parse(PlayerPrefs.GetString(GiftKey, ""));
            long now = NowMinutes;
            if (!g.Claim(now, out int coins)) { _hub.Toast(UiText.Format("gift_timed_wait", _hub.Lang, (g.Wait(now) / 60) + ":" + (g.Wait(now) % 60).ToString("00"))); return; }
            PlayerPrefs.SetString(GiftKey, g.Serialize()); PlayerPrefs.Save();
            Wallet.AddCoins(coins); _hub.Sfx("yay", .7f);
            _hub.Toast(UiText.Format("gift_timed_ready", _hub.Lang, coins));
            UiTween.Pop(_gift.transform.parent, 0, .6f);
            Refresh();
        }

        /// Doors that open with play (deep study: a few features at a time keeps the first days clear and brings news later).
        void Doors()
        {
            int runs = Wallet.Runs;
            Door(_goals, runs, Unlocks.Missions, "q_goals"); Door(_super, runs, Unlocks.Shop, "m_super"); Door(_wheel, runs, Unlocks.Shop, "m_wheel");
            Door(_garage, runs, Unlocks.Garage, "g_garage"); Door(_legends, runs, Unlocks.Ladder, "m_ladder");
            Door(_album, runs, AlbumDoor, "al_album"); Door(_hara, runs, HaraDoor, "al_hara");
            Door(_meta, runs, Unlocks.Missions, "me_hub");
        }

        void Door(Button b, int runs, int need, string nameKey)
        {
            if (b == null) return;
            var go = b.transform.parent.gameObject; bool open = Unlocks.Open(runs, need);
            if (go.activeSelf != open) go.SetActive(open);
            if (!open) return;
            var key = SeenKey + b.transform.parent.name;
            if (PlayerPrefs.GetInt(key, 0) == 1) return;
            PlayerPrefs.SetInt(key, 1); PlayerPrefs.Save();
            if (need > 0 && runs - need < 2) {   // only a door that just opened, not every door on an old save
                UiTween.Pop(go.transform, .2f, .4f); _hub.Toast(UiText.Get("unlock_new", _hub.Lang) + " " + UiText.Get(nameKey, _hub.Lang)); }
        }
    }
}
