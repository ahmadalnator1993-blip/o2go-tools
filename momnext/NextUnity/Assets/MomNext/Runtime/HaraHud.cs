using MomNext.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MomNext
{
    /// Screen text and meters. Everything sits inside the SafeArea panel; only the start and result panels' buttons take touches.
    /// Strings come from UiText in Arabic or English; ArabicLabel joins Arabic and leaves English lines as they are.
    public sealed class HaraHud : MonoBehaviour
    {
        public Text Cue, Score, Coins, Bubble, Band, ResultTitle, ResultBody, Clock;
        public Text Distance, Best, Title;                 // endless
        public Image GapFill, AngerFill;
        public GameObject ResultPanel, StartPanel, SkipButton;
        public Button Retry, Start, Skip, Endless, LangToggle, Daily, Quality, Room, AsMom, Replay;
        public InputField Code;
        public Lang Lang;
        float _bubbleT, _cueT;

        /// The run's meters and counters show only during a run, so they never sit over the menu title or the bedroom.
        public void PlayHud(bool on)
        {
            foreach (var c in new Component[] { Score, Coins, Clock, Band, Distance, Best }) if (c) c.gameObject.SetActive(on);
            if (GapFill) GapFill.transform.parent.gameObject.SetActive(on);
            if (AngerFill) AngerFill.transform.parent.gameObject.SetActive(on);
        }

        public void SetCue(string s, float hold = 2.5f) { ArabicLabel.Set(Cue, s); _cueT = hold; }
        public void CueKey(string key, float hold = 2.5f) => SetCue(UiText.Get(key, Lang), hold);
        public void Say(string who, string s) => Say(who, s, null);
        /// With the speaker given, the line comes out of a speech bubble over their head with no name (Ahmad, 18 Dec);
        /// a speaker who isn't on screen gets the plain caption, also with no name (Ahmad, 19 Dec).
        public void Say(string who, string s, Transform speaker)
        {
            VoiceLines.Say(s, Lang);   // rush5: the line's own recording, if Ahmad has dropped one in (Runtime/VoiceLines.cs)
            if (speaker != null && Speech() is SpeechBubble b && b.Show(s, speaker)) { _bubbleT = 0; if (Bubble) Bubble.enabled = false; return; }
            if (_speech) _speech.Hide();
            ArabicLabel.Set(Bubble, s); _bubbleT = 2.2f; if (Bubble) Bubble.enabled = true;   // no speaker name, ever (Ahmad, 19 Dec): the line alone
        }
        SpeechBubble _speech;
        SpeechBubble Speech()
        {
            if (_speech) return _speech;
            if (!Bubble || !Bubble.canvas) return null;
            _speech = SpeechBubble.Build(Bubble.transform.parent, Bubble.canvas);
            return _speech;
        }

        /// Relabels the start and result panels in the chosen language.
        public void SetLang(Lang lang)
        {
            Lang = lang;
            ArabicLabel.Set(Title, UiText.Get("title", lang));
            Label(Start, "start_story"); Label(Skip, "start_skip"); Label(Endless, "start_endless");
            Label(Retry, "retry"); Label(LangToggle, "lang_toggle"); Label(Daily, "start_daily"); Label(Room, "start_room"); Label(AsMom, "start_mom"); Label(Replay, "replay");
            if (Code && Code.placeholder is Text ph) ArabicLabel.Set(ph, UiText.Get("code_hint", lang));
            SetQuality(QualityTiers.Tier);
        }

        public void SetQuality(int tier)
        {
            if (Quality == null) return;
            var t = Quality.GetComponentInChildren<Text>(true);
            if (t) { var st = t.GetComponent<ArabicStatic>(); var s = UiText.Format("quality", Lang, UiText.Get("quality_" + tier, Lang)); if (st) st.Logical = s; ArabicLabel.Set(t, s); }
        }

        /// Extra lines under the endless result (daily best, challenge code), already in the chosen language.
        public void AppendResult(string line) { if (ResultBody && !string.IsNullOrEmpty(line)) ArabicLabel.Set(ResultBody, _lastBody = _lastBody + "\n" + line); }
        string _lastBody = "";

        void Label(Button b, string key)
        {
            if (b == null) return;
            var t = b.GetComponentInChildren<Text>(true);
            if (t == null) return;
            var st = t.GetComponent<ArabicStatic>(); if (st) st.Logical = UiText.Get(key, Lang);
            ArabicLabel.Set(t, UiText.Get(key, Lang));
        }

        public void Tick(float dt, int score, int coins, float gap, float anger, int band, float clock)
        {
            Common(dt, score, coins, gap, anger, band);
            if (Clock) Clock.text = Mathf.FloorToInt(clock) + "s";
            if (Distance) Distance.enabled = false;
            if (Best) Best.enabled = false;
        }

        public void TickEndless(float dt, int score, int coins, int metres, int best, float gap, float anger, int band)
        {
            Common(dt, score, coins, gap, anger, band);
            if (Clock) Clock.text = "";
            if (Distance) { Distance.enabled = true; ArabicLabel.Set(Distance, UiText.Format("distance", Lang, metres)); }
            if (Best) { Best.enabled = true; ArabicLabel.Set(Best, UiText.Format("best_distance", Lang, Mathf.Max(best, metres))); }
        }

        int _coinsShown = -1; float _coinPunch;
        void Common(float dt, int score, int coins, float gap, float anger, int band)
        {
            if (coins > _coinsShown && _coinsShown >= 0) _coinPunch = 1f;   // the counter jumps as a coin lands in it
            _coinsShown = coins;
            if (Coins) { _coinPunch = Mathf.MoveTowards(_coinPunch, 0, dt * 6f); float s = 1f + .28f * _coinPunch; Coins.rectTransform.localScale = new Vector3(s, s, 1); }
            ArabicLabel.Set(Score, UiText.Format("score", Lang, score));
            ArabicLabel.Set(Coins, UiText.Format("coins", Lang, coins));
            ArabicLabel.Set(Band, UiText.Format("mood", Lang, UiText.Get("mood_" + Mathf.Clamp(band, 0, 4), Lang)));
            Fill(GapFill, gap / 100f);
            Fill(AngerFill, anger / 100f);
            _bubbleT -= dt; _cueT -= dt;
            if (Bubble) Bubble.enabled = _bubbleT > 0;
            if (Cue) Cue.enabled = _cueT > 0;
        }

        static void Fill(Image i, float k)
        {
            if (i == null) return;
            var rt = i.rectTransform; rt.anchorMax = new Vector2(Mathf.Clamp01(k), rt.anchorMax.y);
        }

        public void ShowResult(bool caught, int score, int best, string cause, string prank)
        {
            ResultPanel.SetActive(true);
            ArabicLabel.Set(ResultTitle, UiText.Get(caught ? "caught" : "story_result", Lang));
            var body = UiText.Format("score", Lang, score) + "\n" + UiText.Format("best_score", Lang, best);
            if (caught && cause.Length > 0) body += "\n" + UiText.Format("last_hit", Lang, UiText.Get("haz_" + cause, Lang));
            if (prank.Length > 0) body += "\n" + UiText.Get("prank_bell", Lang);
            ArabicLabel.Set(ResultBody, body);
        }

        public void ShowChaseResult(bool won, float seconds, float best, float gap, int hits = 0, int throws = 0)
        {
            ResultPanel.SetActive(true);
            ArabicLabel.Set(ResultTitle, UiText.Get(won ? "chase_won" : "chase_lost", Lang));
            var body = won ? UiText.Format("chase_time", Lang, seconds.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture))
                           : UiText.Format("chase_gap", Lang, Mathf.CeilToInt(gap));
            if (best > 0) body += "\n" + UiText.Format("chase_best", Lang, best.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture));
            if (throws > 0) body += "\n" + UiText.Format("chase_slippers", Lang, hits, throws);
            ArabicLabel.Set(ResultBody, _lastBody = body);
        }

        public void ShowEndlessResult(int score, int metres, int best, bool newBest, int coins, int banked, string cause)
        {
            ResultPanel.SetActive(true);
            ArabicLabel.Set(ResultTitle, UiText.Get(newBest ? "new_best" : "caught", Lang));
            var body = UiText.Format("distance", Lang, metres) + "\n" + UiText.Format("best_distance", Lang, best)
                     + "\n" + UiText.Format("score", Lang, score) + "\n" + UiText.Format("coins", Lang, coins) + "   " + UiText.Format("banked", Lang, banked);
            if (cause.Length > 0) body += "\n" + UiText.Format("last_hit", Lang, UiText.Get("haz_" + cause, Lang));
            ArabicLabel.Set(ResultBody, _lastBody = body);
        }
    }
}
