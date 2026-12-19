using System.Collections.Generic;
using MomNext.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MomNext
{
    /// Owns the new screens: the main menu (MainMenuView), the run's top bar and pause button (RunHud), the result screen
    /// (ResultView) and the popups (Modes, Settings, Shop, Daily gift, Lucky wheel, Missions, Pause, Credits). Popups stack;
    /// the phone's Back key closes the top one, or pauses a run. Built at runtime by HaraGame.SetupMenus.
    public sealed class MenuHub : MonoBehaviour
    {
        public HaraGame Game { get; private set; }
        public RectTransform Safe { get; private set; }
        public Transform Root { get; private set; }   // the canvas: popups, toasts and the fader cover the whole screen
        public Lang Lang => Game ? Game.MenuLang : Lang.Ar;
        public bool Rtl => UiText.RightToLeft(Lang);

        MainMenuView _main; RunHud _run; ResultView _result;
        readonly List<GameObject> _stack = new List<GameObject>();
        GameObject _pause;
        Lang _shownLang; float _tick;

        public void Init(HaraGame game, RectTransform safe, Transform root)
        {
            Game = game; Safe = safe; Root = root; _shownLang = Lang;
            _main = MainMenuView.Create(this, game.Hud.StartPanel.transform);
            _run = RunHud.Create(this, game.Hud);
            _result = ResultView.Attach(this, game.Hud);
            GameSettings.Changed += OnSettings;
            BonusIntro.Hook(this);
            ScreenFader.FadeInIfPending(Root);
        }

        void OnDestroy() { GameSettings.Changed -= OnSettings; }
        void OnSettings() { if (Game) Game.ApplySettings(); }

        public string T(string key) => UiText.Get(key, Lang);
        public string F(string key, params object[] a) => UiText.Format(key, Lang, a);
        public void Toast(string text) => UiKit.Toast(Root, text);
        public void Sfx(string name, float vol = .7f) { if (Game) Game.MenuSfx(name, vol); }

        // ---------- popups ----------
        public bool AnyOpen { get { _stack.RemoveAll(g => g == null); return _stack.Count > 0; } }

        public GameObject Push(GameObject popup) { if (popup) _stack.Add(popup); return popup; }

        public void Close(GameObject popup, System.Action then = null)
        {
            _stack.Remove(popup);
            if (popup == _pause) _pause = null;
            UiKit.Close(popup, then);
        }

        public void CloseAll() { foreach (var g in _stack.ToArray()) if (g) Destroy(g); _stack.Clear(); _pause = null; }

        public void OpenModes() => Push(ModesSheet.Open(this));
        public void OpenSettings() => Push(SettingsView.Open(this));
        public void OpenShop(int tab = 0) => Push(ShopView.Open(this, tab));
        public void OpenDaily() => Push(DailyGiftView.Open(this));
        public void OpenWheel() => Push(WheelView.Open(this));
        public void OpenMissions() => Push(MissionsView.Open(this));
        public void OpenCredits() => Push(SettingsView.Credits(this));
        public void OpenMap(bool hard = false) => Push(WorldMapView.Open(this, hard));
        public void OpenChapters() => Push(StoryViews.Chapters(this));   // the story's Chapters list (StoryViews.cs)
        public void OpenGarage() => Push(GarageView.Open(this));
        public void OpenGoals(int tab = 0) => Push(GoalsView.Open(this, tab));
        // the album's screens (AlbumViews.cs, AlbumCodes.cs)
        public void OpenAlbum(int tab = 0) => Push(AlbumView.Open(this, tab));
        public void OpenHara() => Push(HaraView.Open(this));
        public void OpenWord() => Push(WordView.Open(this));
        public void OpenSibling() => Push(SiblingView.Open(this));
        public void OpenGhostCode() => Push(GhostCodeView.Open(this));
        public void OpenBackup() => Push(BackupView.Open(this));
        public void OpenMeta() => Push(MetaViews.Hub(this));   // round v4: the "Every day" hub (MetaViews.cs)

        public void OpenPause()
        {
            if (!Game || !Game.MenuInRun || _pause) return;
            Game.MenuPause(true);
            _pause = Push(PauseView.Open(this));
        }

        public void Resume()
        {
            if (_pause) Close(_pause);
            _pause = null;
            foreach (var g in _stack.ToArray()) if (g) Close(g);
            if (Game) Game.MenuPause(false);
        }

        // ---------- starting things, with a short fade over the cut ----------
        public void Go(System.Action start)
        {
            CloseAll();
            ScreenFader.Through(Root, () => start?.Invoke());
        }

        public void Home()
        {
            ScreenFader.Through(Root, () => { if (Game) Game.MenuHome(); }, .2f, .2f);
        }

        void Update()
        {
            if (!Game) return;
            if (Lang != _shownLang) { _shownLang = Lang; CloseAll(); _main.Relabel(); _run.Relabel(); }
            _tick -= Time.unscaledDeltaTime;
            if (_tick <= 0) { _tick = .25f; _main.Refresh(); }
            _run.Tick();
            if (HaraGame.AlbumSiblingPending && Game.MenuOnMenu && !AnyOpen) { HaraGame.AlbumSiblingPending = false; Go(Game.AlbumSiblingBegin); }   // the sibling race's next turn after the reload
            if (Input.GetKeyDown(KeyCode.Escape)) Back();
        }

        void Back()
        {
            _stack.RemoveAll(g => g == null);
            if (_stack.Count > 0)
            {
                var top = _stack[_stack.Count - 1];
                if (top == _pause) Resume(); else Close(top);
                return;
            }
            if (Game.MenuInRun) OpenPause();
        }

        void OnApplicationPause(bool paused) { if (paused && Game && Game.MenuInRun) OpenPause(); }
    }
}
