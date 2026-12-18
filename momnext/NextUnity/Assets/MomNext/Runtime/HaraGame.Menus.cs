using MomNext.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MomNext
{
    /// The menus' side of the game (MenuHub and the screens it opens): set-up, settings applied to the audio, pause, home,
    /// and read-only views of the run for the result screen. Kept apart from the run code in HaraGame.cs.
    public sealed partial class HaraGame
    {
        MenuHub _menu;

        /// Called once at the end of Start, after the old menu is wired, so every old action keeps working.
        void SetupMenus()
        {
            Time.timeScale = 1; AudioListener.pause = false;
            Wallet.Current = _progress;
            if (_sfx) _sfx.ignoreListenerPause = true;   // button clicks still sound on the pause screen
            UiKit.Click = () => Sfx("swipe", .28f);
            try { Money.Hook(); } catch (System.Exception ex) { Debug.LogWarning("[MomNext] store and ads not ready: " + ex.Message); }
            var canvas = Hud.StartPanel.GetComponentInParent<Canvas>();
            _menu = (canvas ? canvas.gameObject : Hud.gameObject).AddComponent<MenuHub>();
            _menu.Init(this, (RectTransform)Hud.StartPanel.transform.parent, canvas ? canvas.transform : Hud.transform);
            ApplySettings();
        }

        /// Music and sound switches from the Settings screen.
        internal void ApplySettings()
        {
            if (_music) _music.mute = !GameSettings.Music;
            foreach (var s in GetComponents<AudioSource>()) if (s != _music) s.mute = !GameSettings.Sfx;
        }

        // ---------- what the screens read ----------
        internal Lang MenuLang => _lang;
        internal EndlessProgress MenuWallet => _progress;
        internal void MenuSaveWallet() { PlayerPrefs.SetString(EndlessKey, _progress.Serialize()); PlayerPrefs.Save(); Wallet.Notify(); }
        internal void MenuSfx(string name, float vol = .7f) => Sfx(name, vol);
        internal bool MenuOnMenu => !_running && !_shown && !_cine && Hud.StartPanel.activeInHierarchy;
        internal bool MenuInRun => _running && !_cine && !_replaying;
        internal bool MenuStory => _d != null && _e == null;
        internal bool TutorialDone => PlayerPrefs.GetInt(TutorialKey, 0) == 1;
        internal MissionBook MenuMissions => Bedroom ? Bedroom.Book : null;
        internal void SaveMissions() { if (Bedroom && Bedroom.Book != null) { PlayerPrefs.SetString(BedroomView.MissionKey, Bedroom.Book.Serialize()); PlayerPrefs.Save(); } }
        internal string RunId => _runId;
        internal bool ResultEndless => _e != null && _chase == null;
        internal bool ResultChase => _chase != null;
        internal bool ChaseWon => _chase != null && _chase.Won;
        internal float ChaseSeconds => _chase != null ? _chase.Seconds : 0;
        internal float ChaseGap => _chase != null ? _chase.Gap : 0;
        internal int RunScore => _e != null ? _e.Score : _d != null ? _d.Score : 0;
        internal int RunCoins => _e != null ? _e.Coins : _d != null ? _d.Coins : 0;
        internal int RunMetres => _e != null ? _e.DistanceMetres : 0;
        internal int BestScore => PlayerPrefs.GetInt(BestKey, 0);
        internal int BestMetres => _progress.BestDistance;
        internal bool Paused { get; private set; }

        // ---------- what the screens do (the old menu's actions) ----------
        internal void MenuPlayEndless() { if (Hud.Code) Hud.Code.text = ""; BeginEndless(); }
        internal void MenuPlayStory(bool skip) => Begin(skip && TutorialDone);
        internal void MenuPlayDaily() => BeginDaily();
        internal void MenuPlayMom() => BeginAsMom();
        internal void MenuRoom() => OpenRoom(true);
        internal void MenuHeroes() { if (_heroes == null) return; Hud.StartPanel.SetActive(false); _heroes.Show(true, _lang); }
        internal void MenuLanguage() => ToggleLang();
        internal void MenuQuality() { if (Tiers) Tiers.Cycle(); Hud.SetQuality(QualityTiers.Tier); }

        /// A friend's challenge code: false (nothing starts) when it does not decode.
        internal bool MenuPlayCode(string code)
        {
            if (string.IsNullOrWhiteSpace(code) || !ChallengeCode.TryDecode(code.Trim(), out _)) return false;
            if (Hud.Code) Hud.Code.text = code.Trim();
            BeginEndless();
            return true;
        }

        internal void MenuReplayTutorial()
        {
            PlayerPrefs.SetInt(TutorialKey, 0); PlayerPrefs.Save();
            if (Hud.SkipButton) Hud.SkipButton.SetActive(false);
            Begin(false);
        }

        /// Pause on/off during a run: the world stops (timeScale 0), the sound pauses, a swipe made meanwhile is dropped.
        internal void MenuPause(bool on)
        {
            if (on == Paused) return;
            if (on && !MenuInRun) return;
            Paused = on;
            AudioListener.pause = on;
            if (on) { Time.timeScale = 0; return; }
            _input.Reset();
            if (_running && !_cine && !_replaying) StartCoroutine(ResumeCount());   // back in with a three-two-one, not straight into a hazard
            else Time.timeScale = 1;
        }

        /// Back to the main menu. A run left half-way still banks its coins and metres, so leaving is never a loss.
        internal void MenuHome()
        {
            if (_e != null && _running && !_replaying && _chase == null && !_e.Finished)
            {
                CreditRun(true);
                _progress.Record(_e.DistanceMetres, _e.Coins);
                MenuSaveWallet();
                if (InStage) { CampaignStore.Campaign.Record(_stageId, _stageHard, false, _e.Coins, _e.Hits); CampaignStore.Save(); }
            }
            Paused = false; Time.timeScale = 1; AudioListener.pause = false;
            _retryEndless = _retryDaily = _retryMom = false;
            _openMap = InStage;   // a stage left half-way goes back to the map
            ScreenFader.Pending = true;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
