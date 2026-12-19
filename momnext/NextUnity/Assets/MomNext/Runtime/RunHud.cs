using MomNext.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MomNext
{
    /// The run's screen, calm and clean (round v5, Ahmad 19 Dec: "theirs is minimal, ours is busy"). One slim top row: the
    /// pause button (and a small see-through speaker beside it), the distance with the best under it in small text, the coins
    /// (and the score, small, under them). Under the row the chase bar with faces: the kid's face at the right end, Mom's face
    /// sliding along the bar towards him as the gap shrinks (green, amber, red; a quick shake when she is close; her face
    /// reddens and frowns with her temper, which used to be the "mood" line and the flame bar). Beside the bar the three ka'ek
    /// slots and the small round button that tosses one to Mom (EndlessDirector.Bribe.cs). HaraHud's texts and meters are
    /// restyled and moved, never removed: the gap meter's track is the chase bar, the mood line and the anger meter still run
    /// but are not drawn.
    public sealed class RunHud : MonoBehaviour
    {
        MenuHub _hub; HaraHud _hud;
        Button _pause, _mute; Image _muteIcon;
        Text _score, _coins;
        GameObject _scorePill, _coinsPill;
        int _lastScore = -1, _lastCoins = -1;
        Text _chain; GameObject _chainPill; int _lastChain = -1;   // the slipper dodge chain (play study #2)

        // the chase bar with faces
        RectTransform _bar, _momFace, _browL, _browR; Image _barFill, _momSkin, _momCheekL, _momCheekR, _kidMouth, _kidO;
        GameObject _kidBoy, _kidGirl;
        float _momX = -1, _shakeT, _nextShake; bool _danger;
        public static readonly Color Safe = new Color(.36f, .84f, .4f), Warm = new Color(1f, .74f, .2f), Close = new Color(1f, .3f, .28f);
        static readonly Color Skin = new Color(.95f, .76f, .6f), Scarf = new Color(.98f, .96f, .92f), Dark = new Color(.2f, .12f, .14f);

        // the ka'ek slots and the toss button
        GameObject _kaakRoot; readonly GameObject[] _slotIcon = new GameObject[EndlessDirector.KaakMax];
        Button _kaakBtn; CanvasGroup _kaakFade; UiPulse _kaakPulse; int _lastHeld = -1;

        public static RunHud Create(MenuHub hub, HaraHud hud)
        {
            var safe = hud.StartPanel.transform.parent;
            var root = UiKit.Rect("RunHud", safe, Vector2.zero, Vector2.one);
            root.SetSiblingIndex(Mathf.Max(0, hud.ResultPanel.transform.GetSiblingIndex()));   // under the result and the menus
            var v = root.gameObject.AddComponent<RunHud>();
            v._hub = hub; v._hud = hud;
            v.Build(root);
            return v;
        }

        static void Move(Component c, Vector2 min, Vector2 max)
        {
            if (c == null) return;
            var r = (RectTransform)c.transform; r.anchorMin = min; r.anchorMax = max; r.offsetMin = r.offsetMax = Vector2.zero;
        }

        static void Bold(Text t, int size, Color c)
        {
            if (t == null) return;
            t.font = UiKit.Heavy; t.fontSize = size; t.color = c;
            t.resizeTextForBestFit = true; t.resizeTextMinSize = Mathf.Max(14, size / 2); t.resizeTextMaxSize = size;
            UiKit.Outlined(t, Mathf.Clamp(size / 14f, 2.5f, 5f));
        }

        /// A filled circle (ui_circle), for the faces and the ka'ek drawings.
        static Image Dot(Transform p, string name, Vector2 min, Vector2 max, Color c)
        {
            var i = UiKit.Rect(name, p, min, max).gameObject.AddComponent<Image>();
            i.sprite = UiKit.Spr("ui_circle"); i.color = c; i.raycastTarget = false;
            return i;
        }

        /// A plain bar (brows, mouths, a cap's peak), turned by z degrees.
        static RectTransform Stroke(Transform p, string name, Vector2 min, Vector2 max, Color c, float z = 0)
        {
            var i = UiKit.Rect(name, p, min, max).gameObject.AddComponent<Image>();
            i.color = c; i.raycastTarget = false;
            var r = i.rectTransform; r.localEulerAngles = new Vector3(0, 0, z);
            return r;
        }

        /// A ka'ek ring drawn from circles: the golden-brown loop, the hole (in the colour behind it) and sesame dots.
        public static GameObject KaakIcon(Transform p, string name, Vector2 min, Vector2 max, Color hole)
        {
            var root = UiKit.Rect(name, p, min, max);
            Dot(root, "Shade", new Vector2(.02f, -.04f), new Vector2(1.02f, .96f), new Color(0, 0, 0, .25f));
            Dot(root, "Ring", Vector2.zero, Vector2.one, new Color(.9f, .6f, .24f));
            Dot(root, "Glow", new Vector2(.12f, .45f), new Vector2(.6f, .92f), new Color(1f, .86f, .5f, .55f));
            Dot(root, "Hole", new Vector2(.31f, .31f), new Vector2(.69f, .69f), hole);
            for (int i = 0; i < 7; i++)
            {
                float a = (i + .3f) * Mathf.PI * 2 / 7, x = .5f + .4f * Mathf.Cos(a), y = .5f + .4f * Mathf.Sin(a);
                Dot(root, "Sesame" + i, new Vector2(x - .045f, y - .03f), new Vector2(x + .045f, y + .03f), new Color(1f, .95f, .78f));
            }
            return root.gameObject;
        }

        void Build(RectTransform root)
        {
            // the top row: pause, a small see-through speaker, the distance with the best under it, the coins (score under them)
            _pause = UiKit.IconBtn(root, "Pause", "pause", new Vector2(.02f, .936f), new Vector2(.13f, .99f), UiKit.Sky);
            _pause.onClick.AddListener(_hub.OpenPause);
            _mute = UiKit.IconBtn(root, "Mute", GameSettings.Music || GameSettings.Sfx ? "sound_on" : "sound_off", new Vector2(.135f, .944f), new Vector2(.205f, .982f), UiKit.Slate);
            _mute.transform.parent.gameObject.AddComponent<CanvasGroup>().alpha = .6f;
            _muteIcon = _mute.transform.Find("Icon").GetComponent<Image>();
            _mute.onClick.AddListener(() =>
            {
                bool on = !(GameSettings.Music || GameSettings.Sfx);
                GameSettings.Music = on; GameSettings.Sfx = on;
                _muteIcon.sprite = UiKit.IconSprite(on ? "sound_on" : "sound_off");
                if (_hub && _hub.Game) _hub.Game.ApplySettings();   // 19 Dec: the speaker button used to save the choice without applying it, so the next run came up silent
            });

            _coins = UiKit.Pill(root, "CoinsPill", "coin", new Vector2(.68f, .943f), new Vector2(.98f, .988f));
            _score = UiKit.Pill(root, "ScorePill", "star", new Vector2(.76f, .912f), new Vector2(.98f, .941f));
            _scorePill = _score.transform.parent.gameObject; _coinsPill = _coins.transform.parent.gameObject;
            _scorePill.AddComponent<CanvasGroup>().alpha = .8f;   // quiet: the distance is the number that matters on the run
            _chain = UiKit.Pill(root, "ChainPill", "shoe", new Vector2(.8f, .825f), new Vector2(.98f, .862f));   // under the ka'ek button
            _chainPill = _chain.transform.parent.gameObject; _chainPill.SetActive(false);

            // HaraHud's own texts and meters, restyled in place
            if (_hud.Score) _hud.Score.enabled = false;
            if (_hud.Coins) _hud.Coins.enabled = false;
            Move(_hud.Distance, new Vector2(.22f, .947f), new Vector2(.66f, .99f)); Bold(_hud.Distance, 40, Color.white);
            Move(_hud.Clock, new Vector2(.22f, .947f), new Vector2(.66f, .99f)); Bold(_hud.Clock, 44, Color.white);
            Move(_hud.Best, new Vector2(.22f, .92f), new Vector2(.66f, .947f)); Bold(_hud.Best, 22, UiKit.Sun);
            Move(_hud.Band, new Vector2(.05f, .8f), new Vector2(.64f, .83f)); Bold(_hud.Band, 26, Color.white);   // Mom's mood: now her face on the bar
            if (_hud.Band) { _hud.Band.alignment = TextAnchor.MiddleCenter; _hud.Band.enabled = false; }
            if (_hud.Cue) { Bold(_hud.Cue, 64, Color.white); var sh = _hud.Cue.gameObject.AddComponent<Shadow>(); sh.effectDistance = new Vector2(0, -7); sh.effectColor = new Color(0, 0, 0, .35f); }
            if (_hud.Bubble) { _hud.Bubble.font = UiKit.Heavy; }
            ChaseBar(_hud.GapFill, new Vector2(.13f, .874f), new Vector2(.655f, .896f));
            HideMeter(_hud.AngerFill);   // her temper shows on her face now (red cheeks, frowning brows)
            KaakDock(root);
        }

        /// The gap meter becomes the chase bar: its track stays (HaraHud shows and hides it with the run), its own fill is not
        /// drawn; a fill from Mom's face to the kid's, the two faces on top.
        void ChaseBar(Image fill, Vector2 min, Vector2 max)
        {
            if (fill == null) return;
            var bg = fill.transform.parent.GetComponent<Image>();
            if (bg == null) return;
            Move(bg, min, max);
            var track = UiKit.Spr("ui_pill");
            if (track != null) { bg.sprite = track; bg.type = Image.Type.Sliced; bg.pixelsPerUnitMultiplier = 3f; }
            bg.color = new Color(.14f, .1f, .22f, .7f);
            fill.enabled = false;   // HaraHud still sets its size every frame (gap / 100): the bar reads it from there
            _bar = bg.rectTransform;
            var fr = UiKit.Rect("ChaseFill", _bar, new Vector2(.5f, 0), Vector2.one);
            fr.offsetMin = new Vector2(3, 3); fr.offsetMax = new Vector2(-3, -3);
            _barFill = fr.gameObject.AddComponent<Image>(); _barFill.raycastTarget = false; _barFill.color = Safe;
            var fs = UiKit.Spr("ui_pill_fill");
            if (fs != null) { _barFill.sprite = fs; _barFill.type = Image.Type.Sliced; _barFill.pixelsPerUnitMultiplier = 2f; }
            for (int i = 1; i < 4; i++) Stroke(_bar, "Tick" + i, new Vector2(i * .25f - .002f, .25f), new Vector2(i * .25f + .002f, .75f), new Color(1, 1, 1, .18f));
            KidFace(_bar); _momFace = MomFace(_bar);   // the kid first, so Mom passes over him when she catches up
        }

        static RectTransform FaceRoot(Transform bar, string name, float size)
        {
            var r = UiKit.Rect(name, bar, new Vector2(1, .5f), new Vector2(1, .5f));
            r.sizeDelta = new Vector2(size, size);
            Dot(r, "Shadow", new Vector2(-.04f, -.12f), new Vector2(1.04f, .96f), new Color(0, 0, 0, .3f));
            Dot(r, "Edge", new Vector2(-.06f, -.06f), new Vector2(1.06f, 1.06f), UiKit.Ink);
            return r;
        }

        /// Mom: a white headscarf framing her face, two eyes, brows that frown with her temper, cheeks that redden, a little
        /// slipper raised by her ear.
        RectTransform MomFace(Transform bar)
        {
            var r = FaceRoot(bar, "MomFace", 60);
            Dot(r, "Scarf", Vector2.zero, Vector2.one, Scarf);
            Stroke(r, "Slipper", new Vector2(.74f, .7f), new Vector2(1.08f, .84f), new Color(.22f, .45f, .85f), 35);
            _momSkin = Dot(r, "Face", new Vector2(.2f, .1f), new Vector2(.8f, .76f), Skin);
            Stroke(r, "ScarfBand", new Vector2(.2f, .66f), new Vector2(.8f, .74f), new Color(.86f, .84f, .8f));
            Dot(r, "EyeL", new Vector2(.32f, .4f), new Vector2(.43f, .51f), Dark);
            Dot(r, "EyeR", new Vector2(.57f, .4f), new Vector2(.68f, .51f), Dark);
            _browL = Stroke(r, "BrowL", new Vector2(.29f, .55f), new Vector2(.46f, .59f), Dark);
            _browR = Stroke(r, "BrowR", new Vector2(.54f, .55f), new Vector2(.71f, .59f), Dark);
            _momCheekL = Dot(r, "CheekL", new Vector2(.22f, .24f), new Vector2(.36f, .36f), new Color(1f, .3f, .3f, 0));
            _momCheekR = Dot(r, "CheekR", new Vector2(.64f, .24f), new Vector2(.78f, .36f), new Color(1f, .3f, .3f, 0));
            Stroke(r, "Mouth", new Vector2(.41f, .19f), new Vector2(.59f, .24f), Dark);
            return r;
        }

        /// The kid: a red cap with its peak (or, for the girl, hair in two tails with a pink bow), two eyes, a grin that turns
        /// into an "O" when Mom is close.
        RectTransform KidFace(Transform bar)
        {
            var r = FaceRoot(bar, "KidFace", 66);
            Dot(r, "Face", Vector2.zero, Vector2.one, Skin);
            var boy = UiKit.Rect("Boy", r, Vector2.zero, Vector2.one); _kidBoy = boy.gameObject;
            Dot(boy, "Cap", new Vector2(.02f, .56f), new Vector2(.98f, 1.06f), new Color(.88f, .22f, .24f));
            Stroke(boy, "Peak", new Vector2(.5f, .58f), new Vector2(1.12f, .68f), new Color(.66f, .12f, .16f));
            var girl = UiKit.Rect("Girl", r, Vector2.zero, Vector2.one); _kidGirl = girl.gameObject;
            var hair = new Color(.3f, .17f, .1f);
            Dot(girl, "Hair", new Vector2(.02f, .52f), new Vector2(.98f, 1.04f), hair);
            Dot(girl, "TailL", new Vector2(-.16f, .3f), new Vector2(.14f, .6f), hair);
            Dot(girl, "TailR", new Vector2(.86f, .3f), new Vector2(1.16f, .6f), hair);
            Dot(girl, "Bow", new Vector2(.62f, .82f), new Vector2(.92f, 1.08f), UiKit.Pink);
            _kidGirl.SetActive(false);
            Dot(r, "EyeL", new Vector2(.29f, .36f), new Vector2(.41f, .5f), Dark);
            Dot(r, "EyeR", new Vector2(.59f, .36f), new Vector2(.71f, .5f), Dark);
            _kidMouth = Stroke(r, "Grin", new Vector2(.36f, .16f), new Vector2(.64f, .23f), Dark).GetComponent<Image>();
            _kidO = Dot(r, "Oh", new Vector2(.43f, .12f), new Vector2(.57f, .29f), Dark); _kidO.enabled = false;
            return r;
        }

        /// A meter that is not drawn any more: it keeps running (HaraHud sets it), it just takes no room and no touches.
        static void HideMeter(Image fill)
        {
            if (fill == null) return;
            var bg = fill.transform.parent;
            var cg = bg.GetComponent<CanvasGroup>(); if (cg == null) cg = bg.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0; cg.blocksRaycasts = false; cg.interactable = false;
        }

        /// The three ka'ek slots and the small round button, right of the chase bar.
        void KaakDock(RectTransform root)
        {
            var dock = UiKit.Rect("Kaak", root, new Vector2(.675f, .862f), new Vector2(.985f, .91f)); _kaakRoot = dock.gameObject;
            var slots = UiKit.Rect("Slots", dock, new Vector2(0, .16f), new Vector2(.6f, .84f));
            var slotBg = new Color(.14f, .1f, .22f, .6f);
            for (int i = 0; i < EndlessDirector.KaakMax; i++)
            {
                var cell = UiKit.Rect("Slot" + i, slots, new Vector2(i / 3f, 0), new Vector2((i + 1) / 3f, 1));
                var fit = cell.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent; fit.aspectRatio = 1;
                Dot(cell, "Bg", new Vector2(.06f, .06f), new Vector2(.94f, .94f), slotBg);
                _slotIcon[i] = KaakIcon(cell, "Kaak", new Vector2(.12f, .12f), new Vector2(.88f, .88f), new Color(.14f, .1f, .22f, 1f));
                _slotIcon[i].SetActive(false);
            }
            _kaakBtn = UiKit.IconBtn(dock, "Toss", "kaak_none", new Vector2(.64f, 0), new Vector2(1f, 1f), HeroRunHud.Face);   // no such icon: the ring is drawn
            KaakIcon(_kaakBtn.transform, "Kaak", new Vector2(.17f, .17f), new Vector2(.83f, .83f), HeroRunHud.Face);
            _kaakFade = _kaakBtn.transform.parent.gameObject.AddComponent<CanvasGroup>();
            _kaakPulse = _kaakBtn.gameObject.AddComponent<UiPulse>(); _kaakPulse.Amount = .14f; _kaakPulse.Speed = 9f; _kaakPulse.enabled = false;
            _kaakBtn.onClick.AddListener(() =>
            {
                var g = _hub ? _hub.Game : null;
                if (g && g.BribeTap()) UiTween.Pop(_kaakBtn.transform, 0, .75f);
            });
            _kaakRoot.SetActive(false);
        }

        public void Relabel() { _lastScore = _lastCoins = _lastChain = _lastHeld = -1; }

        /// Every frame: the run's buttons and pills show only while the run's HUD shows.
        public void Tick()
        {
            var g = _hub.Game;
            bool run = g && g.MenuInRun;
            bool hud = _hud.Score ? _hud.Score.gameObject.activeSelf : run;
            if (_pause.transform.parent.gameObject.activeSelf != run) { _pause.transform.parent.gameObject.SetActive(run); _mute.transform.parent.gameObject.SetActive(run); }
            if (_scorePill.activeSelf != hud) { _scorePill.SetActive(hud); _coinsPill.SetActive(hud); }
            if (!hud && _chainPill.activeSelf) _chainPill.SetActive(false);
            if (_hud.Band && _hud.Band.enabled) _hud.Band.enabled = false;   // the mood line is Mom's face now
            bool kaak = hud && g && g.KaakShown;
            if (_kaakRoot.activeSelf != kaak) { _kaakRoot.SetActive(kaak); _lastHeld = -1; }
            if (!hud || !g) return;
            int s = g.RunScore, c = g.RunCoins;
            if (s != _lastScore) { _lastScore = s; _score.text = UiKit.Num(s); }
            int ch = g.RunDodgeChain;
            if (_chainPill.activeSelf != (ch >= 2)) _chainPill.SetActive(ch >= 2);
            if (ch != _lastChain) { bool up = ch > _lastChain && ch >= 2; _lastChain = ch; _chain.text = "×" + ch; if (up) UiTween.Pop(_chainPill.transform, 0, .86f); }
            if (c != _lastCoins) { bool bump = _lastCoins >= 0 && c > _lastCoins; _lastCoins = c; _coins.text = UiKit.Num(c); if (bump) UiTween.Pop(_coins.transform.parent, 0, .86f); }
            var want = GameSettings.Music || GameSettings.Sfx ? "sound_on" : "sound_off";
            if (_muteIcon.sprite != UiKit.IconSprite(want)) _muteIcon.sprite = UiKit.IconSprite(want);
            ChaseTick(g);
            if (kaak) KaakTick(g.Endless);
        }

        /// Mom's face slides along the bar towards the kid as the gap shrinks; the colour and the shake say how close she is.
        void ChaseTick(HaraGame g)
        {
            if (_bar == null || _hud.GapFill == null) return;
            float dt = Time.unscaledDeltaTime;
            float gapK = Mathf.Clamp01(_hud.GapFill.rectTransform.anchorMax.x);                              // HaraHud: gap / 100
            float anger = _hud.AngerFill ? Mathf.Clamp01(_hud.AngerFill.rectTransform.anchorMax.x) : 0;      // anger / 100
            float target = Mathf.Clamp(1f - gapK, 0, .9f);
            _momX = _momX < 0 ? target : Mathf.Lerp(_momX, target, Mathf.Clamp01(dt * 10f));
            _momFace.anchorMin = _momFace.anchorMax = new Vector2(_momX, .5f);
            var fr = _barFill.rectTransform; fr.anchorMin = new Vector2(_momX, 0); fr.anchorMax = Vector2.one;
            float gap = gapK * RunRules.MaxGap, danger0 = EndlessDirector.KaakDangerGap;
            _barFill.color = gap < danger0 ? Close
                : gap < 50 ? Color.Lerp(Close, Warm, (gap - danger0) / (50 - danger0))
                : Color.Lerp(Warm, Safe, Mathf.Clamp01((gap - 50) / 20f));
            // her temper on her face
            _momSkin.color = Color.Lerp(Skin, new Color(1f, .58f, .5f), anger * .55f);
            var ck = new Color(1f, .3f, .3f, Mathf.Clamp01(anger * 1.2f) * .85f); _momCheekL.color = ck; _momCheekR.color = ck;
            _browL.localEulerAngles = new Vector3(0, 0, -6 - 22 * anger); _browR.localEulerAngles = new Vector3(0, 0, 6 + 22 * anger);
            // the kid: boy or girl, a grin or an "oh no"
            bool girl = g.Girl;
            if (_kidGirl.activeSelf != girl) { _kidGirl.SetActive(girl); _kidBoy.SetActive(!girl); }
            bool danger = gap < danger0 && g.MenuInRun;
            _kidMouth.enabled = !danger; _kidO.enabled = danger;
            // a quick shake as she comes into the danger zone, again every second and a half while she stays there
            if (danger && (!_danger || Time.unscaledTime >= _nextShake)) { _shakeT = .4f; _nextShake = Time.unscaledTime + 1.5f; }
            _danger = danger;
            if (_shakeT > 0)
            {
                _shakeT -= dt; float k = Mathf.Clamp01(_shakeT / .4f), a = k * 7f;
                _bar.anchoredPosition = new Vector2(Mathf.Sin(Time.unscaledTime * 70f) * a, Mathf.Cos(Time.unscaledTime * 53f) * a * .4f);
                _momFace.localScale = Vector3.one * (1f + .12f * k);
            }
            else if (_bar.anchoredPosition != Vector2.zero) { _bar.anchoredPosition = Vector2.zero; _momFace.localScale = Vector3.one; }
        }

        /// The slots fill as rings are picked up; the button is see-through until a ring can be tossed and pulses when Mom is
        /// close.
        void KaakTick(EndlessDirector e)
        {
            if (e == null) return;
            int held = e.KaakHeld;
            if (held != _lastHeld)
            {
                for (int i = 0; i < _slotIcon.Length; i++)
                {
                    bool on = i < held;
                    if (_slotIcon[i].activeSelf != on) { _slotIcon[i].SetActive(on); if (on && _lastHeld >= 0) UiTween.Pop(_slotIcon[i].transform, 0, .4f); }
                }
                _lastHeld = held;
            }
            bool can = e.CanBribe;
            _kaakBtn.interactable = can;
            _kaakFade.alpha = Mathf.MoveTowards(_kaakFade.alpha, can ? 1f : .35f, Time.unscaledDeltaTime * 4f);
            bool pulse = can && e.KaakDanger;
            if (_kaakPulse.enabled != pulse) _kaakPulse.enabled = pulse;
        }
    }
}
