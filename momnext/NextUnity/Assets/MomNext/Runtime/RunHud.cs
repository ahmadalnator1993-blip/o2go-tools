using MomNext.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MomNext
{
    /// The run's screen in the new style: a pause button and a mute button in the top corner, score and coins in pills with
    /// icons, the distance big in the middle, chunky gap and anger meters with icons, bold outlined banners. The texts and
    /// meters HaraHud already drives are restyled and moved, not replaced; only score and coins get new pills (HaraHud's
    /// own two labels are hidden, their numbers are read from the game).
    public sealed class RunHud : MonoBehaviour
    {
        MenuHub _hub; HaraHud _hud;
        Button _pause, _mute; Image _muteIcon;
        Text _score, _coins;
        GameObject _scorePill, _coinsPill;
        int _lastScore = -1, _lastCoins = -1;
        Text _chain; GameObject _chainPill; int _lastChain = -1;   // the slipper dodge chain (play study #2)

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

        void Build(RectTransform root)
        {
            _pause = UiKit.IconBtn(root, "Pause", "pause", new Vector2(.02f, .925f), new Vector2(.14f, .988f), UiKit.Sky);
            _pause.onClick.AddListener(_hub.OpenPause);
            _mute = UiKit.IconBtn(root, "Mute", GameSettings.Music || GameSettings.Sfx ? "sound_on" : "sound_off", new Vector2(.15f, .932f), new Vector2(.25f, .985f), UiKit.Slate);
            _muteIcon = _mute.transform.Find("Icon").GetComponent<Image>();
            _mute.onClick.AddListener(() =>
            {
                bool on = !(GameSettings.Music || GameSettings.Sfx);
                GameSettings.Music = on; GameSettings.Sfx = on;
                _muteIcon.sprite = UiKit.IconSprite(on ? "sound_on" : "sound_off");
                if (_hub && _hub.Game) _hub.Game.ApplySettings();   // 19 Dec: the speaker button used to save the choice without applying it, so the next run came up silent
            });

            _score = UiKit.Pill(root, "ScorePill", "star", new Vector2(.6f, .935f), new Vector2(.98f, .985f));
            _coins = UiKit.Pill(root, "CoinsPill", "coin", new Vector2(.66f, .886f), new Vector2(.98f, .93f));
            _scorePill = _score.transform.parent.gameObject; _coinsPill = _coins.transform.parent.gameObject;
            _chain = UiKit.Pill(root, "ChainPill", "shoe", new Vector2(.82f, .838f), new Vector2(.99f, .882f));   // under the coins, right of the meters
            _chainPill = _chain.transform.parent.gameObject; _chainPill.SetActive(false);

            // HaraHud's own texts and meters, restyled in place
            if (_hud.Score) _hud.Score.enabled = false;
            if (_hud.Coins) _hud.Coins.enabled = false;
            Move(_hud.Distance, new Vector2(.27f, .93f), new Vector2(.59f, .99f)); Bold(_hud.Distance, 46, Color.white);
            Move(_hud.Clock, new Vector2(.27f, .93f), new Vector2(.59f, .99f)); Bold(_hud.Clock, 50, Color.white);
            Move(_hud.Best, new Vector2(.27f, .898f), new Vector2(.59f, .93f)); Bold(_hud.Best, 28, UiKit.Sun);
            Move(_hud.Band, new Vector2(.05f, .862f), new Vector2(.64f, .89f)); Bold(_hud.Band, 30, Color.white);
            if (_hud.Band) _hud.Band.alignment = TextAnchor.MiddleCenter;
            if (_hud.Cue) { Bold(_hud.Cue, 64, Color.white); var sh = _hud.Cue.gameObject.AddComponent<Shadow>(); sh.effectDistance = new Vector2(0, -7); sh.effectColor = new Color(0, 0, 0, .35f); }
            if (_hud.Bubble) { _hud.Bubble.font = UiKit.Heavy; }
            StyleMeter(_hud.GapFill, new Vector2(.2f, .842f), new Vector2(.8f, .86f), "shoe", UiKit.Sky);
            StyleMeter(_hud.AngerFill, new Vector2(.2f, .818f), new Vector2(.8f, .836f), "flame", UiKit.Red);
        }

        void StyleMeter(Image fill, Vector2 min, Vector2 max, string icon, Color c)
        {
            if (fill == null) return;
            var bg = fill.transform.parent.GetComponent<Image>();
            if (bg == null) return;
            Move(bg, min, max);
            var track = UiKit.Spr("ui_pill");
            if (track != null) { bg.sprite = track; bg.type = Image.Type.Sliced; bg.pixelsPerUnitMultiplier = 3f; }
            bg.color = new Color(.16f, .12f, .25f, .85f);
            var fs = UiKit.Spr("ui_pill_fill");
            if (fs != null) { fill.sprite = fs; fill.type = Image.Type.Sliced; fill.pixelsPerUnitMultiplier = 2f; }
            fill.color = c;
            var fr = fill.rectTransform; fr.offsetMin = new Vector2(0, 3); fr.offsetMax = new Vector2(0, -3);
            var ic = UiKit.Icon(bg.transform, "Icon", icon, new Vector2(-.09f, -.7f), new Vector2(-.01f, 1.7f));
            ic.preserveAspect = true;
        }

        public void Relabel() { _lastScore = _lastCoins = _lastChain = -1; }

        /// Every frame: the run's buttons and pills show only while the run's HUD shows.
        public void Tick()
        {
            var g = _hub.Game;
            bool run = g && g.MenuInRun;
            bool hud = _hud.Score ? _hud.Score.gameObject.activeSelf : run;
            if (_pause.transform.parent.gameObject.activeSelf != run) { _pause.transform.parent.gameObject.SetActive(run); _mute.transform.parent.gameObject.SetActive(run); }
            if (_scorePill.activeSelf != hud) { _scorePill.SetActive(hud); _coinsPill.SetActive(hud); }
            if (!hud && _chainPill.activeSelf) _chainPill.SetActive(false);
            if (!hud || !g) return;
            int s = g.RunScore, c = g.RunCoins;
            if (s != _lastScore) { _lastScore = s; _score.text = UiKit.Num(s); }
            int ch = g.RunDodgeChain;
            if (_chainPill.activeSelf != (ch >= 2)) _chainPill.SetActive(ch >= 2);
            if (ch != _lastChain) { bool up = ch > _lastChain && ch >= 2; _lastChain = ch; _chain.text = "×" + ch; if (up) UiTween.Pop(_chainPill.transform, 0, .86f); }
            if (c != _lastCoins) { bool bump = _lastCoins >= 0 && c > _lastCoins; _lastCoins = c; _coins.text = UiKit.Num(c); if (bump) UiTween.Pop(_coins.transform.parent, 0, .86f); }
            var want = GameSettings.Music || GameSettings.Sfx ? "sound_on" : "sound_off";
            if (_muteIcon.sprite != UiKit.IconSprite(want)) _muteIcon.sprite = UiKit.IconSprite(want);
        }
    }
}
