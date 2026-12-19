using MomNext.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MomNext
{
    /// The result screen in the new style, on HaraHud's own ResultPanel (so every existing line still lands in it): a cream
    /// card with the title on a ribbon, the score big, best / coins / metres in pills, the existing rows under them, then
    /// "Double coins" (rewarded ad, once per run), the replay, a big PLAY AGAIN and a Home button. Shown whenever the game
    /// turns the panel on; the numbers are read from the game at that moment.
    public sealed class ResultView : MonoBehaviour
    {
        MenuHub _hub; HaraHud _hud;
        RectTransform _card, _rays;
        Text _big, _bigLabel, _best, _coins, _metres;
        GameObject _stats;
        Button _double, _home, _mood, _beat;   // _beat: «تحدّى صاحبك» (round v4 #49)
        Color _labelColour;
        bool _counting;   // the score is still counting up: a tap shows the final number at once (deep study #3)
        static string _doubledRun;   // the run whose coins were already doubled
        bool _built;

        public static ResultView Attach(MenuHub hub, HaraHud hud)
        {
            var v = hud.ResultPanel.AddComponent<ResultView>();
            v._hub = hub; v._hud = hud;
            v.Build();
            if (hud.ResultPanel.activeInHierarchy) v.OnEnable();
            return v;
        }

        void Build()
        {
            if (_built) return; _built = true;
            var p = (RectTransform)_hud.ResultPanel.transform;
            var bg = p.GetComponent<Image>(); if (bg) bg.color = new Color(.06f, .03f, .12f, .62f);

            _rays = UiKit.Rect("Rays", p, new Vector2(-.3f, .45f), new Vector2(1.3f, 1.15f));
            var ri = _rays.gameObject.AddComponent<Image>(); ri.sprite = UiKit.Spr("ui_rays"); ri.preserveAspect = true; ri.color = new Color(1f, .85f, .35f, .35f); ri.raycastTarget = false;
            _rays.gameObject.AddComponent<UiSpin>().DegreesPerSecond = 12;
            _rays.SetAsFirstSibling(); if (bg) _rays.SetSiblingIndex(0);

            _card = (RectTransform)UiKit.Panel(p, "Card", new Vector2(.05f, .3f), new Vector2(.95f, .83f), UiKit.Cream).transform;
            var rb = UiKit.Rect("Ribbon", _card, new Vector2(.06f, 1), new Vector2(.94f, 1)); rb.offsetMin = new Vector2(0, -70); rb.offsetMax = new Vector2(0, 80);
            var ribbon = rb.gameObject.AddComponent<Image>(); ribbon.sprite = UiKit.Spr("ui_ribbon"); ribbon.type = Image.Type.Sliced; ribbon.color = UiKit.Orange; ribbon.raycastTarget = false;
            if (_hud.ResultTitle)
            {
                var t = _hud.ResultTitle; t.transform.SetParent(rb, false);
                var tr = t.rectTransform; tr.anchorMin = new Vector2(.16f, .2f); tr.anchorMax = new Vector2(.84f, .92f); tr.offsetMin = tr.offsetMax = Vector2.zero;
                t.font = UiKit.Heavy; t.fontSize = 64; t.color = Color.white; t.resizeTextForBestFit = true; t.resizeTextMinSize = 28; t.resizeTextMaxSize = 64;
                UiKit.Outlined(t, 5);
            }
            _bigLabel = UiKit.Dark(_card, "BigLabel", new Vector2(.05f, .82f), new Vector2(.95f, .89f), 34);
            _big = UiKit.Title(_card, "Big", new Vector2(.05f, .66f), new Vector2(.95f, .83f), 130, UiKit.Sun);
            _stats = UiKit.Rect("Stats", _card, new Vector2(.03f, .54f), new Vector2(.97f, .64f)).gameObject;
            _best = UiKit.Pill(_stats.transform, "Best", "trophy", new Vector2(.02f, 0), new Vector2(.33f, 1));
            _coins = UiKit.Pill(_stats.transform, "Coins", "coin", new Vector2(.35f, 0), new Vector2(.65f, 1));
            _metres = UiKit.Pill(_stats.transform, "Metres", "shoe", new Vector2(.67f, 0), new Vector2(.98f, 1));
            if (_hud.ResultBody)
            {
                var b = _hud.ResultBody; b.transform.SetParent(_card, false);
                var br = b.rectTransform; br.anchorMin = new Vector2(.06f, .04f); br.anchorMax = new Vector2(.94f, .52f); br.offsetMin = br.offsetMax = Vector2.zero;
                b.font = ArabicLabel.Font; b.fontSize = 34; b.color = UiKit.TextDark; b.alignment = TextAnchor.UpperCenter;
                b.resizeTextForBestFit = true; b.resizeTextMinSize = 18; b.resizeTextMaxSize = 34; b.verticalOverflow = VerticalWrapMode.Truncate; b.lineSpacing = 1.05f;
                foreach (var o in b.GetComponents<Shadow>()) Destroy(o);   // Outline is a Shadow too
            }

            // buttons under the card
            _double = UiKit.Btn(p, "DoubleCoins", new Vector2(.05f, .2f), new Vector2(.6f, .285f), UiKit.Purple, 38);
            UiKit.Icon(_double.transform, "Icon", "tv", new Vector2(.03f, .16f), new Vector2(.22f, .94f));
            _double.GetComponentInChildren<Text>().rectTransform.anchorMin = new Vector2(.2f, .14f);
            _double.onClick.AddListener(Double);
            if (_hud.Replay)
            {
                UiKit.Skin(_hud.Replay, UiKit.Sky, 30);
                var rr = (RectTransform)_hud.Replay.transform; rr.anchorMin = new Vector2(.62f, .2f); rr.anchorMax = new Vector2(.95f, .285f); rr.offsetMin = rr.offsetMax = Vector2.zero;
            }
            if (_hud.Retry)
            {
                UiKit.Skin(_hud.Retry, UiKit.Leaf, 60);
                var r = (RectTransform)_hud.Retry.transform; r.anchorMin = new Vector2(.22f, .06f); r.anchorMax = new Vector2(.95f, .175f); r.offsetMin = r.offsetMax = Vector2.zero;
                UiKit.Icon(_hud.Retry.transform, "Icon", "replay", new Vector2(.04f, .18f), new Vector2(.2f, .92f));
                var lt = _hud.Retry.GetComponentInChildren<Text>(); if (lt) lt.rectTransform.anchorMin = new Vector2(.18f, .14f);
                _hud.Retry.gameObject.AddComponent<UiPulse>().Amount = .035f;
            }
            // «دولاب مزاج الماما» (deep study #24): spins bought by the run's sweets, in the card's corner beside the score
            _mood = UiKit.IconBtn(_card, "Mood", "wheel", new Vector2(.015f, .655f), new Vector2(.17f, .83f), UiKit.Pink, "", 22);
            _mood.gameObject.AddComponent<UiPulse>().Amount = .06f;
            _mood.onClick.AddListener(() => _hub.Push(MoodWheelView.Open(_hub, ShowMood)));
            _labelColour = _bigLabel.color;   // round v4: the label turns into "X m left to your record" (#37)
            _beat = UiKit.IconBtn(_card, "Beat", "hand", new Vector2(.83f, .655f), new Vector2(.985f, .83f), UiKit.Sky, "", 22);   // challenge a friend (#49)
            _beat.onClick.AddListener(() => { if (_hub.Game) MetaViews.Share(_hub, _hub.Game.RunMetres, _hub.Game.MetaRunSeed); });
            var skip = _card.gameObject.AddComponent<Button>(); skip.transition = Selectable.Transition.None;
            skip.onClick.AddListener(FinishCount);   // a tap on the card ends the count-up
            _home = UiKit.IconBtn(p, "Home", "home", new Vector2(.03f, .065f), new Vector2(.2f, .17f), UiKit.Orange);
            _home.onClick.AddListener(() => AdGate.Then(_hub.Home));
            ResultNativeSlot.Attach(_hub, p);   // the native ad card in the empty band at the top
        }

        void OnEnable()
        {
            if (!_built || _hub == null || !_hub.Game) return;
            var g = _hub.Game; var l = _hub.Lang;
            AdGate.RunEnded(g.GetInstanceID());   // the forced ad (if due) shows when the player leaves this screen
            bool endless = g.ResultEndless, chase = g.ResultChase;
            _stats.SetActive(!chase);
            _big.gameObject.SetActive(true); _bigLabel.gameObject.SetActive(true);
            // Play as Mom: the big number is the catch time, or how far he got away
            if (chase)
            {
                var inv = System.Globalization.CultureInfo.InvariantCulture;
                ArabicLabel.Set(_bigLabel, UiText.Get(g.ChaseWon ? "chase_big_won" : "chase_big_lost", l));
                ArabicLabel.Set(_big, g.ChaseWon ? UiText.Format("chase_secs", l, g.ChaseSeconds.ToString("0.0", inv)) : UiText.Format("chase_gap", l, Mathf.CeilToInt(g.ChaseGap)));
            }
            else
            {
                ArabicLabel.Set(_bigLabel, UiText.Get("m_score", l));
                ArabicLabel.Set(_big, UiKit.Num(g.RunScore));   // digits: hands the label back to plain best-fit after a chase
            }
            string rk = endless && !chase && !g.InStage ? RecordGap.KeyFor(g.RunMetres, g.BestMetres) : null;   // round v4 #37: "80 m left to your record!"
            if (rk != null) ArabicLabel.Set(_bigLabel, UiText.Format(rk, l, UiKit.Num(RecordGap.Left(g.RunMetres, g.BestMetres))));
            _bigLabel.color = rk != null ? new Color(.8f, .22f, .18f) : _labelColour;
            _beat.transform.parent.gameObject.SetActive(endless && !chase && !g.InStage && g.RunMetres > 0);
            { var bc = UiKit.Caption(_beat); if (bc) ArabicLabel.Set(bc, UiText.Get("me_beat_btn", l)); }
            ArabicLabel.Set(_best, endless ? UiText.Format("m_metres", l, UiKit.Num(g.BestMetres)) : UiKit.Num(g.BestScore));
            _coins.text = "+" + UiKit.Num(g.RunCoins);
            _metres.transform.parent.gameObject.SetActive(endless);
            ArabicLabel.Set(_metres, UiText.Format("m_metres", l, UiKit.Num(g.RunMetres)));
            bool newBest = endless && g.RunMetres > 0 && g.RunMetres >= g.BestMetres;
            _rays.gameObject.SetActive(newBest || (chase && g.ChaseWon));
            UiKit.Label(_double, UiText.Get("m_double", l));
            _double.gameObject.SetActive(endless && g.RunCoins > 0 && !string.IsNullOrEmpty(g.RunId) && _doubledRun != g.RunId);
            UiTween.Pop(_card, 0, .6f);
            if (newBest) _hub.Sfx("yay", .8f);
            int i = 0;
            foreach (var t in new Transform[] { _double.transform, _hud.Replay ? _hud.Replay.transform : null, _hud.Retry ? _hud.Retry.transform : null, _home.transform.parent })
                if (t && t.gameObject.activeSelf) UiTween.Pop(t, .12f + .05f * i++, .5f);
            ShowMood();
            if (chase) return;
            // the number counts up; a tap shows it at once
            int to = g.RunScore; _counting = true;
            UiTween.Float(_big, 0, to, Mathf.Clamp(to / 1500f, .5f, 1.2f), v => { if (_big) _big.text = UiKit.Num(Mathf.RoundToInt(v)); }, UiEase.OutCubic, .15f, () => _counting = false);
        }

        void FinishCount()
        {
            if (!_counting || _hub == null || !_hub.Game) return;
            _counting = false;
            UiTween.Kill(_big);
            ArabicLabel.Set(_big, UiKit.Num(_hub.Game.RunScore));
        }

        /// The wheel shows while the jar holds a spin (never in Play as Mom).
        void ShowMood()
        {
            if (!_mood || _hub == null || !_hub.Game) return;
            int n = SweetStore.Jar.Spins;
            bool on = n > 0 && !_hub.Game.ResultChase;
            _mood.transform.parent.gameObject.SetActive(on);
            var cap = UiKit.Caption(_mood); if (cap) ArabicLabel.Set(cap, _hub.F("mood_button", n));
        }

        void Update()
        {
            if (_double && _double.gameObject.activeSelf) _double.interactable = Money.AdReady;
        }

        /// Credits the run's coins again, once, after a finished rewarded ad (placement "double_coins").
        void Double()
        {
            var g = _hub.Game; if (!g) return;
            string run = g.RunId; int coins = g.RunCoins;
            if (string.IsNullOrEmpty(run) || _doubledRun == run || coins <= 0) return;
            if (!Money.AdReady) { _hub.Toast(_hub.T("m_ad_not_ready")); return; }
            _double.interactable = false;
            Money.Rewarded("double_coins", ok =>
            {
                if (!ok || _doubledRun == run) { if (_double) _double.interactable = true; return; }
                _doubledRun = run;
                Wallet.AddCoins(coins);
                if (_double) _double.gameObject.SetActive(false);
                if (_coins) { _coins.text = "+" + UiKit.Num(coins * 2); UiTween.Pop(_coins.transform.parent, 0, .6f); }
                _hub.Sfx("yay", .8f);
                _hub.Toast(_hub.F("m_got_coins", UiKit.Num(coins)) + "\n" + _hub.T("m_doubled"));
            });
        }
    }
}
