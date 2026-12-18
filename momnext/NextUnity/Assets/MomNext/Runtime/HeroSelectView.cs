using System;
using System.Collections;
using System.Collections.Generic;
using MomNext.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MomNext
{
    /// The character screen (V3): BOYS and GIRLS tabs, the hero turning on a little stage (drag to spin, swipe to change),
    /// the name, the one ability in plain words, four honest stats against the classic kid, what it takes to own the hero
    /// with progress bars, and the ways to get it: run metres (automatic), coins and gems (both confirmed first), test
    /// rewarded ads (debug builds only, counted only when the ad finishes) and, for six of the boys, a store purchase that
    /// stays off until a real store is in the build. Equip, then PLAY. Built at runtime inside the SafeArea.
    public sealed class HeroSelectView : MonoBehaviour
    {
        public Transform CamPose;
        public bool Open { get; private set; }
        public Func<EndlessProgress> Wallet;
        public Action SaveWallet;                 // the coin wallet is saved by the game (EndlessProgress)
        public Action<bool> Play;                 // PLAY with the shown tab's hero (true = girl)
        public Action<string> Sfx;
        public Action Equipped;                   // the equipped hero changed: the game swaps the runner's model
        public Action Closed;

        Lang _lang; bool _girl; int _index; List<HeroDef> _list;
        Transform _stage, _turn; GameObject _model; float _spin, _spinVel;
        GameObject _panel, _confirm, _party;
        Image _abilityPic;
        Text _title, _wallet, _name, _state, _ability, _abilityIcon, _compare, _note, _confirmText, _partyName, _partyTitle;
        Button _back, _tabB, _tabG, _prev, _next, _equip, _play, _coins, _gems, _adBtn, _buy, _restore, _yes, _no, _partyEquip, _partyPlay, _partySkip;
        readonly Text[] _statLabel = new Text[4], _statPct = new Text[4];
        readonly Image[] _statFill = new Image[4];
        Text _reqMetres, _reqAds; Image _reqMetresFill, _reqAdsFill;
        Action _onYes; string _adHero; List<string> _partyQueue = new List<string>();
        readonly List<RectTransform> _confetti = new List<RectTransform>();

        static readonly string[] StatKeys = { "stat_speed", "stat_jump", "stat_agility", "stat_defence" };
        static readonly Color Gold = new Color(.98f, .75f, .15f), Sky = new Color(.13f, .83f, .93f), Pink = new Color(.95f, .5f, .62f),
                              Plum = new Color(.62f, .45f, .85f), Card = new Color(.08f, .07f, .12f, .82f), Pale = new Color(.95f, .95f, .95f);

        // ---------- build ----------
        public static HeroSelectView Create(Transform safe, Vector3 stageAt)
        {
            var root = UiKit.Rect("HeroSelect", safe, Vector2.zero, Vector2.one);
            var v = root.gameObject.AddComponent<HeroSelectView>();
            v.BuildStage(stageAt); v.BuildUi(root); v.BuildConfirm(root); v.BuildParty(root);
            v._panel.SetActive(false); v._confirm.SetActive(false); v._party.SetActive(false);
            Monetize.Changed += v.StoreChanged;   // prices arrive from Play after the screen is built
            return v;
        }

        void BuildStage(Vector3 at)
        {
            _stage = new GameObject("HeroStage").transform; _stage.position = at;
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(floor.GetComponent<Collider>());
            floor.name = "Podium"; floor.transform.SetParent(_stage, false); floor.transform.localPosition = new Vector3(0, -.05f, 0); floor.transform.localScale = new Vector3(2.2f, .05f, 2.2f);
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard")); m.color = new Color(.98f, .8f, .35f);
            floor.GetComponent<Renderer>().sharedMaterial = m;
            var back = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(back.GetComponent<Collider>());
            back.name = "Backdrop"; back.transform.SetParent(_stage, false); back.transform.localPosition = new Vector3(0, 2.5f, -3f); back.transform.localScale = new Vector3(14, 8, 1);
            back.transform.localRotation = Quaternion.Euler(0, 180, 0);
            var bm = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color")); bm.color = new Color(.36f, .62f, .9f);
            back.GetComponent<Renderer>().sharedMaterial = bm;
            var lg = new GameObject("StageLight").AddComponent<Light>(); lg.type = LightType.Point; lg.range = 9; lg.intensity = 2.2f; lg.color = new Color(1, .95f, .85f);
            lg.transform.SetParent(_stage, false); lg.transform.localPosition = new Vector3(1.2f, 2.6f, 2.4f);
            _turn = new GameObject("Turntable").transform; _turn.SetParent(_stage, false);
            CamPose = new GameObject("HeroCam").transform; CamPose.SetParent(_stage, false);
            CamPose.localPosition = new Vector3(0, .8f, 3.9f);   // whole body between the tabs and the card (about 16% to 47% of the screen)
            CamPose.localRotation = Quaternion.LookRotation(new Vector3(0, -.12f, 0) - CamPose.localPosition);
        }

        void BuildUi(Transform root)
        {
            _panel = UiKit.Rect("Panel", root, Vector2.zero, Vector2.one).gameObject;
            var p = _panel.transform;
            var drag = UiKit.Img(p, "DragArea", new Vector2(0, .5f), new Vector2(1, .86f), new Color(0, 0, 0, 0), true);
            var dh = drag.gameObject.AddComponent<DragHandler>(); dh.View = this;

            _back = UiKit.Btn(p, "Back", new Vector2(.03f, .935f), new Vector2(.28f, .985f), Pale, 36);
            _title = UiKit.Txt(p, "Title", new Vector2(.3f, .93f), new Vector2(.97f, .99f), 58, TextAnchor.MiddleCenter, Gold);
            _title.gameObject.AddComponent<Outline>().effectColor = new Color(.25f, .12f, .05f, .9f);
            _wallet = UiKit.Txt(p, "Wallet", new Vector2(.03f, .905f), new Vector2(.97f, .935f), 30, TextAnchor.MiddleCenter);
            _tabB = UiKit.Btn(p, "TabBoys", new Vector2(.06f, .855f), new Vector2(.49f, .9f), Sky, 40);
            _tabG = UiKit.Btn(p, "TabGirls", new Vector2(.51f, .855f), new Vector2(.94f, .9f), Pink, 40);
            _prev = UiKit.Btn(p, "Prev", new Vector2(.02f, .64f), new Vector2(.14f, .7f), new Color(1, 1, 1, .85f), 54);
            _next = UiKit.Btn(p, "Next", new Vector2(.86f, .64f), new Vector2(.98f, .7f), new Color(1, 1, 1, .85f), 54);
            UiKit.Label(_prev, "<"); UiKit.Label(_next, ">");

            var card = UiKit.Img(p, "Card", new Vector2(.02f, .115f), new Vector2(.98f, .5f), Card).transform;
            _name = UiKit.Txt(card, "Name", new Vector2(.25f, .86f), new Vector2(.97f, .99f), 54, TextAnchor.MiddleRight, Gold);
            _state = UiKit.Txt(card, "State", new Vector2(.03f, .87f), new Vector2(.3f, .98f), 30, TextAnchor.MiddleLeft, Pale);
            var icon = UiKit.Img(card, "AbilityIcon", new Vector2(.86f, .7f), new Vector2(.97f, .84f), Plum);
            icon.sprite = UiKit.Spr("ui_circle"); icon.preserveAspect = true;
            _abilityIcon = UiKit.Txt(icon.transform, "Glyph", Vector2.zero, Vector2.one, 40, TextAnchor.MiddleCenter);
            _abilityPic = UiKit.Icon(icon.transform, "Pic", "star", new Vector2(.14f, .14f), new Vector2(.86f, .86f));
            _ability = UiKit.Txt(card, "Ability", new Vector2(.03f, .69f), new Vector2(.84f, .86f), 32, TextAnchor.MiddleRight);
            _compare = UiKit.Txt(card, "Compare", new Vector2(.03f, .62f), new Vector2(.97f, .69f), 24, TextAnchor.MiddleCenter, new Color(.8f, .8f, .85f));
            for (int i = 0; i < 4; i++)
            {
                float y0 = .555f - i * .07f;
                _statLabel[i] = UiKit.Txt(card, "Stat" + i, new Vector2(.7f, y0), new Vector2(.97f, y0 + .06f), 28, TextAnchor.MiddleRight);
                _statFill[i] = UiKit.Meter(card, "StatBar" + i, new Vector2(.2f, y0 + .015f), new Vector2(.68f, y0 + .045f), Sky);
                _statPct[i] = UiKit.Txt(card, "StatPct" + i, new Vector2(.03f, y0), new Vector2(.19f, y0 + .06f), 26, TextAnchor.MiddleLeft);
                UiKit.Img(_statFill[i].transform.parent, "Classic", new Vector2(.497f, -.2f), new Vector2(.503f, 1.2f), Color.white);   // the classic kid's mark
            }
            _reqMetres = UiKit.Txt(card, "ReqMetres", new Vector2(.03f, .2f), new Vector2(.97f, .26f), 28, TextAnchor.MiddleCenter);
            _reqMetresFill = UiKit.Meter(card, "ReqMetresBar", new Vector2(.1f, .175f), new Vector2(.9f, .195f), Gold);
            _reqAds = UiKit.Txt(card, "ReqAds", new Vector2(.03f, .12f), new Vector2(.97f, .17f), 26, TextAnchor.MiddleCenter);
            _reqAdsFill = UiKit.Meter(card, "ReqAdsBar", new Vector2(.1f, .1f), new Vector2(.9f, .118f), Plum);
            _note = UiKit.Txt(card, "Note", new Vector2(.03f, .01f), new Vector2(.97f, .09f), 26, TextAnchor.MiddleCenter, new Color(1f, .85f, .55f));

            _coins = UiKit.Btn(p, "Coins", new Vector2(.02f, .072f), new Vector2(.34f, .112f), Gold, 28);
            _gems = UiKit.Btn(p, "Gems", new Vector2(.02f, .072f), new Vector2(.34f, .112f), Plum, 28);
            _adBtn = UiKit.Btn(p, "Ad", new Vector2(.35f, .072f), new Vector2(.65f, .112f), Pale, 26);
            _buy = UiKit.Btn(p, "Buy", new Vector2(.66f, .072f), new Vector2(.98f, .112f), Pale, 24);
            _restore = UiKit.Btn(p, "Restore", new Vector2(.70f, .80f), new Vector2(.98f, .835f), new Color(1, 1, 1, .7f), 24);
            _restore.gameObject.SetActive(false);   // shown on the boys' tab, where the purchases are
            _equip = UiKit.Btn(p, "Equip", new Vector2(.04f, .01f), new Vector2(.46f, .065f), Sky, 40);
            _play = UiKit.Btn(p, "Play", new Vector2(.5f, .01f), new Vector2(.96f, .065f), Gold, 48);

            _back.onClick.AddListener(() => Show(false, _lang));
            _tabB.onClick.AddListener(() => Tab(false)); _tabG.onClick.AddListener(() => Tab(true));
            _prev.onClick.AddListener(() => Step(-1)); _next.onClick.AddListener(() => Step(1));
            _equip.onClick.AddListener(EquipShown);
            _play.onClick.AddListener(() =>
            {
                if (Shown != null && !HeroStore.Book.Owns(Shown.Id)) { TryWithAd(); return; }   // a locked hero: one run to try it, for an ad
                if (HeroStore.Book.Owns(Shown.Id)) EquipShown(); HeroStore.PlayGirl = _girl; Show(false, _lang); Play?.Invoke(_girl);
            });
            _coins.onClick.AddListener(AskCoins); _gems.onClick.AddListener(AskGems);
            _adBtn.onClick.AddListener(StartTestAd);
            _buy.onClick.AddListener(BuyShown);
            _restore.onClick.AddListener(RestoreBought);
        }

        void BuildConfirm(Transform root)
        {
            _confirm = UiKit.Img(root, "Confirm", Vector2.zero, Vector2.one, new Color(0, 0, 0, .65f), true).gameObject;
            var box = UiKit.Img(_confirm.transform, "Box", new Vector2(.08f, .38f), new Vector2(.92f, .62f), new Color(.15f, .13f, .2f, .97f)).transform;
            _confirmText = UiKit.Txt(box, "Text", new Vector2(.05f, .45f), new Vector2(.95f, .95f), 42, TextAnchor.MiddleCenter);
            _yes = UiKit.Btn(box, "Yes", new Vector2(.52f, .08f), new Vector2(.95f, .38f), Gold, 40);
            _no = UiKit.Btn(box, "No", new Vector2(.05f, .08f), new Vector2(.48f, .38f), Pale, 40);
            _yes.onClick.AddListener(() => { _confirm.SetActive(false); var a = _onYes; _onYes = null; a?.Invoke(); });
            _no.onClick.AddListener(() => { _confirm.SetActive(false); _onYes = null; });
        }

        void BuildParty(Transform root)
        {
            _party = UiKit.Img(root, "Unlocked", Vector2.zero, Vector2.one, new Color(.1f, .05f, .2f, .78f), true).gameObject;
            var t = _party.transform;
            for (int i = 0; i < 70; i++)
            {
                var c = UiKit.Img(t, "Confetti" + i, new Vector2(.5f, 1), new Vector2(.5f, 1), Color.HSVToRGB(UnityEngine.Random.value, .75f, 1f)).rectTransform;
                c.sizeDelta = new Vector2(UnityEngine.Random.Range(14, 26), UnityEngine.Random.Range(22, 40)); _confetti.Add(c);
            }
            _partyTitle = UiKit.Txt(t, "Title", new Vector2(.05f, .7f), new Vector2(.95f, .8f), 56, TextAnchor.MiddleCenter, Gold);
            _partyTitle.gameObject.AddComponent<Outline>().effectColor = new Color(.25f, .12f, .05f, .9f);
            _partyName = UiKit.Txt(t, "Name", new Vector2(.05f, .58f), new Vector2(.95f, .7f), 90, TextAnchor.MiddleCenter);
            _partyName.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(0, -8);
            _partyEquip = UiKit.Btn(t, "EquipNow", new Vector2(.12f, .2f), new Vector2(.88f, .27f), Sky, 44);
            _partyPlay = UiKit.Btn(t, "PlayNow", new Vector2(.12f, .11f), new Vector2(.88f, .18f), Gold, 48);
            _partySkip = UiKit.Btn(t, "Skip", new Vector2(.3f, .03f), new Vector2(.7f, .08f), Pale, 32);
            _partyEquip.onClick.AddListener(() => { var id = PartyHero; if (id != null && HeroStore.Book.Equip(id)) { HeroStore.Save(); Equipped?.Invoke(); } NextParty(); });
            _partyPlay.onClick.AddListener(() =>
            {
                var h = HeroCatalog.Find(PartyHero);
                if (h != null && HeroStore.Book.Equip(h.Id)) { HeroStore.Save(); HeroStore.PlayGirl = h.Girl; Equipped?.Invoke(); }
                _partyQueue.Clear(); _party.SetActive(false); if (Open) Show(false, _lang);
                Play?.Invoke(h != null ? h.Girl : HeroStore.PlayGirl);
            });
            _partySkip.onClick.AddListener(NextParty);
        }

        // ---------- show and pick ----------
        HeroDef Shown => _list != null && _list.Count > 0 ? _list[Mathf.Clamp(_index, 0, _list.Count - 1)] : null;

        public void Show(bool open, Lang lang)
        {
            _lang = lang; Open = open; _panel.SetActive(open);
            if (!open)
            {
                _confirm.SetActive(false);
                if (_model) { Destroy(_model); _model = null; }
                Closed?.Invoke(); return;
            }
            Tab(HeroStore.PlayGirl);
        }

        static void Place(RectTransform r, Vector2 min, Vector2 max) { r.anchorMin = min; r.anchorMax = max; r.offsetMin = r.offsetMax = Vector2.zero; }

        /// CI capture: shows one hero.
        public void ShowFor(bool girl, int index) { if (_girl != girl || _list == null) Tab(girl); _index = index; _spin = 25; ShowModel(); Refresh(); }

        void Tab(bool girl)
        {
            _girl = girl; _list = HeroCatalog.Of(girl);
            _index = Mathf.Max(0, _list.FindIndex(h => h.Id == HeroStore.Book.Equipped(girl)));
            _tabB.GetComponent<Image>().color = girl ? new Color(Sky.r, Sky.g, Sky.b, .45f) : Sky;
            _tabG.GetComponent<Image>().color = girl ? Pink : new Color(Pink.r, Pink.g, Pink.b, .45f);
            ShowModel(); Refresh();
        }

        void Step(int d)
        {
            if (_list == null || _list.Count == 0) return;
            _index = (_index + d + _list.Count) % _list.Count; _spin = 0; _spinVel = d * -240f;
            Sfx?.Invoke("swipe"); ShowModel(); Refresh();
        }

        void ShowModel()
        {
            if (_model) Destroy(_model);
            var h = Shown; if (h == null) return;
            _model = HeroModels.Spawn(h.Id, _turn, Vector3.zero);
            if (_model == null)
            {   // the hero's model is not in this build yet: an honest stand-in, coloured by tab
                _model = GameObject.CreatePrimitive(PrimitiveType.Capsule); Destroy(_model.GetComponent<Collider>());
                _model.transform.SetParent(_turn, false); _model.transform.localPosition = new Vector3(0, .8f, 0); _model.transform.localScale = new Vector3(.55f, .8f, .55f);
                var m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard")); m.color = _girl ? Pink : Sky;
                _model.GetComponent<Renderer>().sharedMaterial = m;
            }
            var a = _model.GetComponentInChildren<Animator>();
            if (a != null && a.runtimeAnimatorController != null)
                StartCoroutine(SelectThenIdle(a));
        }

        static IEnumerator SelectThenIdle(Animator a)
        {
            if (a.HasState(0, Animator.StringToHash("Select"))) a.CrossFadeInFixedTime("Select", .1f);
            yield return new WaitForSeconds(1.6f);
            if (a && a.HasState(0, Animator.StringToHash("Idle"))) a.CrossFadeInFixedTime("Idle", .3f);
        }

        void Refresh()
        {
            var h = Shown; if (h == null) return;
            var b = HeroStore.Book; var w = Wallet?.Invoke();
            bool owns = b.Owns(h.Id), on = b.Equipped(_girl) == h.Id;
            ArabicLabel.Set(_title, UiText.Get("heroes", _lang));
            ArabicLabel.Set(_wallet, UiText.Format("banked", _lang, w != null ? w.BankedCoins : 0) + "     " + UiText.Format("gems", _lang, b.Gems));
            UiKit.Label(_back, UiText.Get("room_back", _lang));
            UiKit.Label(_tabB, UiText.Get("tab_boys", _lang)); UiKit.Label(_tabG, UiText.Get("tab_girls", _lang));
            ArabicLabel.Set(_name, h.Name(_lang));
            _name.alignment = _lang == Lang.Ar ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            ArabicLabel.Set(_state, UiText.Get(on ? "equipped" : owns ? "owned" : "locked", _lang));
            _state.alignment = _lang == Lang.Ar ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
            bool rtl = _lang == Lang.Ar;   // name on the reading side, state on the other
            Place(_name.rectTransform, rtl ? new Vector2(.25f, .86f) : new Vector2(.03f, .86f), rtl ? new Vector2(.97f, .99f) : new Vector2(.75f, .99f));
            Place(_state.rectTransform, rtl ? new Vector2(.03f, .87f) : new Vector2(.7f, .87f), rtl ? new Vector2(.3f, .98f) : new Vector2(.97f, .98f));
            _state.color = on ? new Color(.5f, 1f, .6f) : owns ? Pale : new Color(1f, .6f, .55f);
            ArabicLabel.Set(_ability, h.Desc(_lang));
            _ability.alignment = _lang == Lang.Ar ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            _abilityPic.sprite = UiKit.IconSprite(AbilityIcon(h.Stat)) ?? UiKit.IconSprite("star"); _abilityPic.color = Color.white;
            _abilityIcon.text = _abilityPic.sprite != null ? "" : Glyph(h.Stat);
            ArabicLabel.Set(_compare, UiText.Get("compare", _lang));
            var stats = HeroMods.For(h).Stats();
            for (int i = 0; i < 4; i++)
            {
                ArabicLabel.Set(_statLabel[i], UiText.Get(StatKeys[i], _lang));
                int pct = Mathf.RoundToInt((stats[i] - 1f) * 100f);
                ArabicLabel.Set(_statPct[i], pct == 0 ? "—" : (pct > 0 ? "+" : "") + UiText.Format("stat_pct", _lang, pct));
                UiKit.SetMeter(_statFill[i], stats[i] / 2f);
                _statFill[i].color = pct > 0 ? new Color(.4f, .95f, .55f) : pct < 0 ? new Color(1f, .6f, .5f) : Sky;
            }
            // what it takes, with progress
            bool metres = h.HasMetres && !owns;
            _reqMetres.gameObject.SetActive(metres); _reqMetresFill.transform.parent.gameObject.SetActive(metres);
            if (metres)
            {
                long have = Math.Min(b.LifetimeMetres, h.LifetimeMetres);
                ArabicLabel.Set(_reqMetres, UiText.Format("req_metres", _lang, have, h.LifetimeMetres));
                UiKit.SetMeter(_reqMetresFill, (float)have / h.LifetimeMetres);
            }
            bool ads = h.HasAds && !owns;   // Google's rewarded ads on Android (test units in the debug APK), a fake test ad in the Editor
            _reqAds.gameObject.SetActive(ads); _reqAdsFill.transform.parent.gameObject.SetActive(ads);
            if (ads) { ArabicLabel.Set(_reqAds, UiText.Format("req_ads", _lang, b.Ads(h.Id), h.Rewarded)); UiKit.SetMeter(_reqAdsFill, (float)b.Ads(h.Id) / h.Rewarded); }
            // the ways to get it
            _coins.gameObject.SetActive(!owns && h.HasCoins);
            if (h.HasCoins) { UiKit.Label(_coins, UiText.Format("req_coins", _lang, h.CoinCost)); _coins.interactable = w != null && w.BankedCoins >= h.CoinCost; }
            _gems.gameObject.SetActive(!owns && h.HasGems);
            if (h.HasGems) { UiKit.Label(_gems, UiText.Format("req_gems", _lang, h.Gems, b.Gems)); _gems.interactable = b.Gems >= h.Gems; }
            _adBtn.gameObject.SetActive(ads);
            if (ads) UiKit.Label(_adBtn, UiText.Get("watch_ad", _lang));
            _buy.gameObject.SetActive(!owns && h.HasPurchase);
            if (h.HasPurchase)   // offered only when Play knows the product and gave its price; never a fake purchase
            {
                string price = Monetize.Price(h.ProductId);
                UiKit.Label(_buy, price.Length > 0 ? UiText.Format("buy_price", _lang, price) : UiText.Get("store_off", _lang)); _buy.interactable = price.Length > 0;
            }
            _restore.gameObject.SetActive(!_girl);
            UiKit.Label(_restore, UiText.Get("restore", _lang));
            _equip.gameObject.SetActive(owns);
            UiKit.Label(_equip, UiText.Get(on ? "equipped" : "equip", _lang)); _equip.interactable = owns && !on;
            UiKit.Label(_play, UiText.Get(owns ? "play" : "m_try_hero", _lang));
            _play.interactable = true;
            if (!owns && !string.IsNullOrEmpty(_noteText) && Time.unscaledTime < _noteUntil) ArabicLabel.Set(_note, _noteText);
            else { ArabicLabel.Set(_note, owns ? "" : b.NextUnlockLine(_lang)); _noteText = ""; }
        }

        string _noteText = ""; float _noteUntil;
        void Note(string s) { _noteText = s; _noteUntil = Time.unscaledTime + 3f; ArabicLabel.Set(_note, s); }

        /// A drawn icon for the ability card (the text glyph stays as a fallback when a sprite is missing).
        static string AbilityIcon(HeroStat s)
        {
            switch (s)
            {
                case HeroStat.RunSpeed: case HeroStat.StartBoost: return "flame";
                case HeroStat.JumpHeight: case HeroStat.DoubleJump: case HeroStat.AirTime: return "arrow_up";
                case HeroStat.LaneDuration: return "hand";
                case HeroStat.ObstacleShield: return "shield";
                case HeroStat.RideDuration: return "scooter";
                case HeroStat.RunCoins: return "coins_pile";
                case HeroStat.WarningLead: return "info";
                case HeroStat.StunDuration: return "sparkle";
                case HeroStat.PuddleImmunity: return "shoe";
                case HeroStat.ExtraExcuses: return "chat";
                case HeroStat.NearMissScore: return "trophy";
                case HeroStat.Magnet: return "magnet";
            }
            return "star";
        }

        static string Glyph(HeroStat s)
        {
            switch (s)
            {
                case HeroStat.RunSpeed: return ">>";
                case HeroStat.JumpHeight: case HeroStat.DoubleJump: return "^";
                case HeroStat.LaneDuration: return "<>";
                case HeroStat.ObstacleShield: return "O";
                case HeroStat.RideDuration: return "o-o";
                case HeroStat.RunCoins: return "$";
                case HeroStat.WarningLead: return "!";
                case HeroStat.StunDuration: return "*";
                case HeroStat.PuddleImmunity: return "~";
                case HeroStat.ExtraExcuses: return "+1";
                case HeroStat.NearMissScore: return "x2";
                case HeroStat.Magnet: return "U";
                case HeroStat.AirTime: return "^^";
                case HeroStat.StartBoost: return ">>!";
            }
            return "";
        }

        void EquipShown()
        {
            var h = Shown; if (h == null || !HeroStore.Book.Equip(h.Id)) return;
            HeroStore.PlayGirl = _girl; HeroStore.Save(); Sfx?.Invoke("pick"); Equipped?.Invoke(); Refresh();
        }

        // ---------- coins and gems: confirmed, all or nothing ----------
        void Ask(string text, Action yes)
        {
            ArabicLabel.Set(_confirmText, text); UiKit.Label(_yes, UiText.Get("yes", _lang)); UiKit.Label(_no, UiText.Get("no", _lang));
            _onYes = yes; _confirm.SetActive(true);
        }

        void AskCoins()
        {
            var h = Shown; var w = Wallet?.Invoke(); if (h == null || w == null) return;
            if (w.BankedCoins < h.CoinCost) { Note(UiText.Get("not_enough", _lang)); return; }
            Ask(UiText.Format("confirm_coins", _lang, h.Name(_lang), h.CoinCost), () =>
            {
                var r = HeroStore.Book.BuyWithCoins(h.Id, Wallet(), true);
                if (r == BuyResult.Ok) { HeroStore.SaveWith(SaveWallet); Won(h.Id); }
                else Note(UiText.Get(r == BuyResult.NotEnough ? "not_enough" : "locked", _lang));
                Refresh();
            });
        }

        void AskGems()
        {
            var h = Shown; if (h == null) return;
            if (HeroStore.Book.Gems < h.Gems) { Note(UiText.Get("not_enough", _lang)); return; }
            Ask(UiText.Format("confirm_gems", _lang, h.Name(_lang), h.Gems), () =>
            {
                var r = HeroStore.Book.BuyWithGems(h.Id, true);
                if (r == BuyResult.Ok) { HeroStore.Save(); Won(h.Id); }
                else Note(UiText.Get("not_enough", _lang));
                Refresh();
            });
        }

        // ---------- try a locked hero for one run (RunBoost), for a rewarded ad ----------
        void TryWithAd()
        {
            var h = Shown; if (h == null || !string.IsNullOrEmpty(_adHero)) return;
            if (!Monetize.RewardedReady) { Note(UiText.Get("ads_off", _lang)); return; }
            _adHero = "#trial";
            Monetize.ShowRewarded(RewardPlacements.HeroTrial, ok =>
            {
                _adHero = null;
                if (!this) return;
                if (!ok) { Note(UiText.Get(Monetize.LastRewardError == "closed" ? "ad_closed_early" : "ads_off", _lang)); return; }
                RunBoost.TrialHero = h.Id;
                Show(false, _lang); Play?.Invoke(h.Girl);
            });
        }

        // ---------- rewarded ad (Monetize: Google's ads on Android, a fake test ad in the Editor; counts only when earned) ----------
        void StartTestAd()
        {
            var h = Shown; if (h == null || !string.IsNullOrEmpty(_adHero)) return;
            if (!Monetize.RewardedReady) { Note(UiText.Get("ads_off", _lang)); return; }
            _adHero = h.Id;
            Monetize.ShowRewarded(RewardPlacements.HeroUnlock, EndTestAd);
        }

        void EndTestAd(bool completed)
        {
            var id = _adHero; _adHero = null;
            if (!this || string.IsNullOrEmpty(id)) return;
            if (!completed) { Note(UiText.Get(Monetize.LastRewardError == "closed" ? "ad_closed_early" : "ads_off", _lang)); return; }
            var got = new List<string>();
            HeroStore.Book.CreditReward(id, Guid.NewGuid().ToString("N"), true, got);
            HeroStore.Save();
            Note(UiText.Get("test_ad_done", _lang));
            foreach (var g in got) Won(g);
            Refresh();
        }

        // ---------- Google Play purchase of a hero (only heroes whose product exists on Play) and restore ----------
        void BuyShown()
        {
            var h = Shown; if (h == null || !h.HasPurchase) return;
            if (Monetize.Price(h.ProductId).Length == 0) { Note(UiText.Get("store_off", _lang)); return; }
            string id = h.Id;
            Monetize.Buy(h.ProductId, ok =>
            {
                if (!this) return;
                if (ok) { Note(UiText.Get("buy_done", _lang)); if (HeroStore.Book.Owns(id)) Won(id); }
                else if (Monetize.LastStoreError == "pending") Note(UiText.Get("buy_pending", _lang));
                else if (Monetize.LastStoreError != "cancel") Note(UiText.Get("buy_failed", _lang));
                Refresh();
            });
        }

        void RestoreBought()
        {
            if (!Monetize.StoreReady) { Note(UiText.Get("store_off", _lang)); return; }
            Monetize.Restore(n =>
            {
                if (!this) return;
                Note(n > 0 ? UiText.Format("restored_n", _lang, n) : UiText.Get("restored_none", _lang));
                Refresh();
            });
        }

        void StoreChanged() { if (this && Open) Refresh(); }
        void OnDestroy() => Monetize.Changed -= StoreChanged;

        // ---------- unlock celebration ----------
        string PartyHero => _partyQueue.Count > 0 ? _partyQueue[0] : null;

        void Won(string id) { Sfx?.Invoke("yay"); Celebrate(new List<string> { id }, _lang); }

        /// Shows the celebration for each newly unlocked hero in turn (after a run, a purchase or an ad). Skippable.
        public void Celebrate(List<string> ids, Lang lang)
        {
            if (ids == null || ids.Count == 0) return;
            _lang = lang;
            foreach (var id in ids) if (!_partyQueue.Contains(id)) _partyQueue.Add(id);
            if (!_party.activeSelf) ShowParty();
        }

        void ShowParty()
        {
            var h = HeroCatalog.Find(PartyHero); if (h == null) { _partyQueue.Clear(); _party.SetActive(false); return; }
            _party.SetActive(true); _party.transform.SetAsLastSibling();
            ArabicLabel.Set(_partyTitle, UiText.Get("unlocked_title", _lang));
            ArabicLabel.Set(_partyName, h.Name(_lang)); _partyName.color = h.Girl ? Pink : Sky;
            UiKit.Label(_partyEquip, UiText.Get("equip_now", _lang)); UiKit.Label(_partyPlay, UiText.Get("play_now", _lang)); UiKit.Label(_partySkip, UiText.Get("skip", _lang));
            for (int i = 0; i < _confetti.Count; i++) _confetti[i].anchoredPosition = new Vector2(UnityEngine.Random.Range(-560f, 560f), UnityEngine.Random.Range(0f, 900f));
            _partyT = 0; Sfx?.Invoke("yay");
        }

        void NextParty()
        {
            if (_partyQueue.Count > 0) _partyQueue.RemoveAt(0);
            if (_partyQueue.Count > 0) ShowParty(); else _party.SetActive(false);
            if (Open) Refresh();
        }
        float _partyT;

        // ---------- every frame ----------
        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (_party.activeSelf)
            {
                _partyT += dt;
                for (int i = 0; i < _confetti.Count; i++)
                {
                    var c = _confetti[i]; var p = c.anchoredPosition;
                    p.y -= (380 + (i % 7) * 60) * dt; p.x += Mathf.Sin(_partyT * 3 + i) * 90 * dt;
                    if (p.y < -2400) p.y = UnityEngine.Random.Range(0f, 200f);
                    c.anchoredPosition = p; c.localRotation = Quaternion.Euler(0, 0, _partyT * (90 + i * 7));
                }
                _partyName.transform.localScale = Vector3.one * (1f + .06f * Mathf.Sin(_partyT * 6f)) * Mathf.Min(1f, .4f + _partyT * 2.5f);
            }
            if (!Open || _turn == null) return;
            if (!_dragging) { _spinVel = Mathf.Lerp(_spinVel, 18f, dt * 2f); }
            _spin += _spinVel * dt;
            _turn.localRotation = Quaternion.Euler(0, _spin, 0);
            if (_model && _model.GetComponentInChildren<Animator>() == null) _model.transform.localPosition = new Vector3(0, .8f + Mathf.Sin(Time.time * 2) * .03f, 0);
        }

        // ---------- drag to spin, quick swipe to change ----------
        bool _dragging; Vector2 _dragStart; float _dragT;
        internal void DragBegin(Vector2 p) { _dragging = true; _dragStart = p; _dragT = Time.unscaledTime; _spinVel = 0; }
        internal void DragMove(Vector2 delta) { _spin -= delta.x * .45f; }
        internal void DragEnd(Vector2 p)
        {
            _dragging = false;
            var d = p - _dragStart; float t = Time.unscaledTime - _dragT;
            if (t < .35f && Mathf.Abs(d.x) > Screen.width * .2f && Mathf.Abs(d.x) > Mathf.Abs(d.y)) Step(d.x < 0 ? 1 : -1);
            else _spinVel = 0;
        }

        sealed class DragHandler : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
        {
            public HeroSelectView View;
            public void OnBeginDrag(PointerEventData e) => View.DragBegin(e.position);
            public void OnDrag(PointerEventData e) => View.DragMove(e.delta);
            public void OnEndDrag(PointerEventData e) => View.DragEnd(e.position);
        }
    }
}
