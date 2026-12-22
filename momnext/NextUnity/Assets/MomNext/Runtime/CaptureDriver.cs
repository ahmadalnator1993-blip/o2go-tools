using System;
using System.IO;
using UnityEngine;
using MomNext.Core;

namespace MomNext
{
    /// CI only: started with  -momCapture <dir> [-momMode story|endless] [-momSeconds 40] [-momFps 20]
    /// Plays the run with the autopilot at a fixed game-time step and saves numbered frames plus a few named stills,
    /// so the build's real pictures can be looked at without a phone. Does nothing in a normal launch.
    public sealed class CaptureDriver : MonoBehaviour
    {
        string _dir; string _mode = "story"; float _seconds = 40; int _fps = 20; int _frame; int _time = -1; float _t; bool _menuShot, _started, _resultShot; float _resultWait; HaraGame _game; Autopilot _pilot;

        static string Arg(string[] a, string k) { int i = Array.IndexOf(a, k); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }

        /// True when the game was started for a gameplay capture (no first-launch language screen then).
#if MOM_TEST_ADS
        public static bool Capturing => true;   // the iOS Simulator ad test (SimAdTest) drives the game: no language screen, no popups
#else
        public static bool Capturing => Array.IndexOf(Environment.GetCommandLineArgs(), "-momCapture") >= 0;
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var a = Environment.GetCommandLineArgs();
            var dir = Arg(a, "-momCapture");
            if (string.IsNullOrEmpty(dir)) return;
            var go = new GameObject("CaptureDriver"); DontDestroyOnLoad(go);
            var c = go.AddComponent<CaptureDriver>(); c._dir = dir;
            c._mode = Arg(a, "-momMode") ?? "story";
            if (float.TryParse(Arg(a, "-momSeconds"), out var s)) c._seconds = s;
            if (int.TryParse(Arg(a, "-momFps"), out var f)) c._fps = f;
            if (int.TryParse(Arg(a, "-momTime"), out var tod)) c._time = tod;
        }

        void Start()
        {
            Directory.CreateDirectory(Path.Combine(_dir, "frames"));
            Time.captureFramerate = _fps;   // fixed game time per rendered frame, however slow the software renderer is
            _game = FindFirstObjectByType<HaraGame>();
            Debug.Log($"[capture] dir={_dir} mode={_mode} seconds={_seconds} fps={_fps} game={(_game != null)}");
        }

        void Update()
        {
            if (_game == null) { _game = FindFirstObjectByType<HaraGame>(); return; }
            _t += Time.deltaTime;
            if (!_menuShot && _t > 1.5f) { ScreenCapture.CaptureScreenshot(Path.Combine(_dir, "0-menu.png")); _menuShot = true; return; }
            if (!_started && _t > 1.8f)
            {   // a few frames after the menu shot: the shot is written at the end of its own frame, before the menu hides
                if (_mode == "heroes") { StartCoroutine(Heroes()); _started = true; _t = 0; return; }
                if (_mode == "menus") { StartCoroutine(Menus()); _started = true; _t = 0; return; }
                if (_mode == "showcase") { StartCoroutine(Showcase()); _started = true; _t = 0; return; }   // round v4: every new thing in a run, one still each
                if (_mode == "stage")
                {   // the first stage, from the countdown to the finish line, the celebration and the result
                    _game.Pilot = new Autopilot(); _game.StageForCapture(1);
                    _started = true; _t = 0; return;
                }
                _game.Pilot = new Autopilot();
                if (_mode == "mom") { _game.MomTutorialForCapture(); _game.MenuPlayMom(); _started = true; _t = 0; return; }   // Play as Mom: the autopilot runs Mom and throws the slipper
                _pilot = _game.Pilot;
                if (_mode == "endless" || _mode == "knock" || _mode == "ride") _game.BeginEndlessForCapture(); else _game.BeginForCapture(false);
                if (_time >= 0 && _game.Weather) _game.Weather.SetTimeOfDay(_time);   // CI: show a chosen time of day
                _started = true; _t = 0; return;
            }
            if (!_started || _mode == "heroes" || _mode == "menus" || _mode == "showcase") return;
            if (_mode == "stage" && !_resultShot && GameObject.Find("StageResult") != null)
            {
                _resultWait += Time.deltaTime;
                if (_resultWait > 2.6f) { ScreenCapture.CaptureScreenshot(Path.Combine(_dir, "stage-result.png")); _resultShot = true; _seconds = _t + 1.5f; return; }   // one request per frame, or the frame shot replaces it
            }
            if (_mode == "ride" && _game.Endless != null)
            {   // the bike, then the scooter, then the electric scooter, from the game's own camera (the phone's view)
                var want = _t < 9 ? RideKind.Bike : _t < 18 ? RideKind.Scooter : RideKind.EScooter;
                var e = _game.Endless;
                if (e.Ride != want && !e.Finished) e.StartRide(want);
                if (e.Ride == want) e.RideLeft = e.RideTotal;
            }
            if (_mode == "knock")
            {   // the autopilot lets go for a moment every 8 s, so the run shows real knocks: the stumble, the thing flying
                // aside, Mom lunging, and the second knock that gets him caught
                float w = _t % 8f; _game.Pilot = w > 4.6f && w < 6.4f ? null : _pilot;
                foreach (var mk in new[] { 5.2f, 5.6f, 6.0f, 13.2f, 13.6f, 14.0f })
                    if (_t >= mk && _t - Time.deltaTime < mk) { ScreenCapture.CaptureScreenshot(Path.Combine(_dir, $"knock-{mk * 10:000}.png")); return; }
            }
            ScreenCapture.CaptureScreenshot(Path.Combine(_dir, "frames", $"f{_frame++:00000}.png"));
            foreach (var mark in new[] { 3f, 10f, 20f, 30f, 45f, 60f, 80f })
                if (_t >= mark && _t - Time.deltaTime < mark) ScreenCapture.CaptureScreenshot(Path.Combine(_dir, $"{_mode}-{mark:00}s.png"));
            if (_t >= _seconds) { Debug.Log($"[capture] done, {_frame} frames"); Application.Quit(0); }
        }
        /// Every campaign screen, in Arabic then English: the map (a few stages won first, so stars, the hero and a
        /// newly opened stop show), a stage card, the garage, the three goal tabs, the daily gift and the modes sheet.
        System.Collections.IEnumerator Menus()
        {
            var hub = _game.MenuForCapture; if (hub == null) { Application.Quit(0); yield break; }
            var camp = CampaignStore.Campaign;
            int[] hits = { 0, 0, 2, 0, 1, 3, 0 };
            for (int id = 1; id <= 7; id++)
                if (!camp.Won(id, false)) camp.Record(id, false, true, id % 3 == 0 ? 2 : CampaignBook.Get(id).CoinGoal + 3, hits[id - 1]);
            CampaignStore.Items.Add(MomNext.Core.Stash.Magnet, 2); CampaignStore.Items.Add(MomNext.Core.Stash.PremiumChest, 1);
            CampaignStore.Save();
            foreach (var l in new[] { MomNext.Core.Lang.Ar, MomNext.Core.Lang.En })
            {
                _game.SetLanguageForCapture(l); string tag = l.ToString().ToLowerInvariant();
                for (int f = 0; f < 8; f++) yield return null;
                yield return Shot("menu-" + tag);
                hub.OpenMap(); for (int f = 0; f < 40; f++) yield return null;
                yield return Shot("map-" + tag);
                hub.Push(StageCard.Open(hub, 8, false)); for (int f = 0; f < 20; f++) yield return null;
                yield return Shot("stagecard-" + tag);
                hub.CloseAll(); for (int f = 0; f < 6; f++) yield return null;
                hub.OpenGarage(); for (int f = 0; f < 20; f++) yield return null;
                yield return Shot("garage-" + tag);
                hub.CloseAll();
                for (int t = 0; t < 3; t++)
                {
                    hub.OpenGoals(t); for (int f = 0; f < 20; f++) yield return null;
                    yield return Shot("goals" + t + "-" + tag);
                    hub.CloseAll(); for (int f = 0; f < 4; f++) yield return null;
                }
                hub.OpenDaily(); for (int f = 0; f < 20; f++) yield return null;
                yield return Shot("daily-" + tag); hub.CloseAll();
                hub.OpenModes(); for (int f = 0; f < 20; f++) yield return null;
                yield return Shot("modes-" + tag); hub.CloseAll();
                // the new screens (Ahmad 18 Dec, the 44 ideas): the album and its trophies, the hara, the word, the family
                // missions, the season outfits, the mood wheel and the settings with the volume sliders and the backup code
                hub.OpenAlbum(0); for (int f = 0; f < 20; f++) yield return null;
                yield return Shot("album-" + tag); hub.CloseAll();
                hub.OpenAlbum(4); for (int f = 0; f < 20; f++) yield return null;
                yield return Shot("trophies-" + tag); hub.CloseAll();
                hub.OpenHara(); for (int f = 0; f < 20; f++) yield return null;
                yield return Shot("hara-" + tag); hub.CloseAll();
                hub.OpenWord(); for (int f = 0; f < 20; f++) yield return null;
                yield return Shot("word-" + tag); hub.CloseAll();
                hub.OpenMissions(); for (int f = 0; f < 20; f++) yield return null;
                yield return Shot("missions-" + tag); hub.CloseAll();
                hub.OpenShop(5); for (int f = 0; f < 20; f++) yield return null;
                yield return Shot("shop-events-" + tag); hub.CloseAll();
                hub.OpenShop(6); for (int f = 0; f < 20; f++) yield return null;
                yield return Shot("shop-floors-" + tag); hub.CloseAll();   // «أرضيات الشارع» (ShopView.Floors)
                SweetStore.Jar.Add(2); hub.Push(MoodWheelView.Open(hub)); for (int f = 0; f < 20; f++) yield return null;
                yield return Shot("moodwheel-" + tag); hub.CloseAll();
                hub.OpenSettings(); for (int f = 0; f < 20; f++) yield return null;
                yield return Shot("settings-" + tag); hub.CloseAll();
                hub.OpenSibling(); for (int f = 0; f < 20; f++) yield return null;
                yield return Shot("sibling-" + tag); hub.CloseAll();
                // round v4 (META): the "Every day" hub and each of its screens, the surprise boxes and the map's story steps
                MetaViews.SeedForCapture();
                foreach (var (shot, open) in MetaViews.CaptureScreens(hub))
                {
                    hub.Push(open()); for (int f = 0; f < 24; f++) yield return null;
                    yield return Shot(shot + "-" + tag); hub.CloseAll(); for (int f = 0; f < 4; f++) yield return null;
                }
                _game.MetaBoxesForCapture(2); for (int f = 0; f < 150; f++) yield return null;
                yield return Shot("meta-boxes-" + tag); hub.CloseAll();
                hub.OpenMap(); for (int f = 0; f < 40; f++) yield return null;
                yield return Shot("meta-map-steps-" + tag); hub.CloseAll();
                // the story (Ahmad 19 Dec: finishing a round must move the story on): a chapter's before and after panels and the list
                _game.StoryPanelForCapture(3, false); for (int f = 0; f < 20; f++) yield return null;
                yield return Shot("story-before-" + tag); hub.CloseAll();
                _game.StoryPanelForCapture(3, true); for (int f = 0; f < 20; f++) yield return null;
                yield return Shot("story-after-" + tag); hub.CloseAll();
                _game.StoryChaptersForCapture(); for (int f = 0; f < 20; f++) yield return null;
                yield return Shot("chapters-" + tag); hub.CloseAll();
                for (int f = 0; f < 6; f++) yield return null;
            }
            Debug.Log("[capture] menus done"); Application.Quit(0);
        }

        /// Round v4 (Ahmad 19 Dec): an endless run where the kid can't be caught, and each new move, live obstacle, chase
        /// moment, hero power and feel effect is called up in turn and photographed from the game's own camera.
        System.Collections.IEnumerator Showcase()
        {
            yield return PowersShopShot();   // rush5: the shop's upgrade times, from the menu before the run
            _game.Pilot = new Autopilot(); _game.BeginEndlessForCapture();
            for (int f = 0; f < 10; f++) yield return null;
            if (_game.Endless != null) _game.Endless.Invulnerable = true;
            for (int f = 0; f < 50; f++) yield return null;
            yield return Shot("sc-00-run");
            yield return EnvShotForCapture();   // round v5: clean daylight pictures of the street's new look
            yield return DistrictShots();       // rush6: every quarter's own street, light, obstacles and vehicles
            foreach (var m in new[] { "double", "line", "wire", "wall", "trampoline", "grind", "flip", "perfect", "chain" })
            {
                bool ok = _game.MovesForCapture(m); Debug.Log("[capture] moves " + m + " " + ok);
                for (int f = 0; f < 14; f++) yield return null;
                yield return Shot("sc-moves-" + m);
                for (int f = 0; f < 30; f++) yield return null;
            }
            // the rush study: the slipper's closing landing ring mid-flight, a bounced slipper smashing a crate, a close call
            bool ring = _game.RushForCapture("ring"); Debug.Log("[capture] rush ring " + ring);
            for (int f = 0; f < 22; f++) yield return null;
            yield return Shot("sc-rush-ring");
            for (int f = 0; f < 60; f++) yield return null;
            bool smash = _game.RushForCapture("smash"); Debug.Log("[capture] rush smash " + smash);
            for (int f = 0; f < 9; f++) yield return null;
            yield return Shot("sc-rush-smash");
            for (int f = 0; f < 50; f++) yield return null;
            bool close = _game.RushForCapture("close"); Debug.Log("[capture] rush close " + close);
            for (int f = 0; f < 6; f++) yield return null;
            yield return Shot("sc-rush-close");
            for (int f = 0; f < 30; f++) yield return null;
            _game.LiveLineupForCapture(2.0f); for (int f = 0; f < 4; f++) yield return null;
            yield return Shot("sc-live-far");
            _game.LiveLineupForCapture(0.6f); for (int f = 0; f < 4; f++) yield return null;
            yield return Shot("sc-live-near");
            _game.ClearLiveLineupForCapture(); for (int f = 0; f < 20; f++) yield return null;
            bool ahead = false; for (int i = 0; i < 6 && !ahead; i++) { ahead = _game.MomAheadForCapture(); if (!ahead) for (int f = 0; f < 20; f++) yield return null; }
            for (int f = 0; f < 34; f++) yield return null;
            yield return Shot("sc-chase-mom-ahead");
            for (int f = 0; f < 40; f++) yield return null;
            bool pick = false; for (int i = 0; i < 6 && !pick; i++) { pick = _game.PickupForCapture(); if (!pick) for (int f = 0; f < 20; f++) yield return null; }
            for (int f = 0; f < 30; f++) yield return null;
            yield return Shot("sc-chase-pickup");
            for (int f = 0; f < 60; f++) yield return null;
            _game.BossForCapture(); for (int f = 0; f < 50; f++) yield return null;
            yield return Shot("sc-chase-boss");
            _game.CloseChaseForCapture(); for (int f = 0; f < 30; f++) yield return null;
            yield return Shot("sc-chase-close");
            for (int f = 0; f < 80; f++) yield return null;
            _game.SkateLeadForCapture(); for (int f = 0; f < 20; f++) yield return null;
            yield return Shot("sc-chase-skate");
            _game.MomLineForCapture(); for (int f = 0; f < 10; f++) yield return null;
            yield return Shot("sc-chase-line");
            for (int f = 0; f < 80; f++) yield return null;
            bool power = _game.HeroPowerForCapture(); Debug.Log("[capture] hero power " + power);
            for (int f = 0; f < 12; f++) yield return null;
            yield return Shot("sc-hero-power");
            _game.HeroPetWarnForCapture(true); for (int f = 0; f < 10; f++) yield return null;
            yield return Shot("sc-hero-pet");
            _game.CoachHintForCapture(3); for (int f = 0; f < 12; f++) yield return null;
            yield return Shot("sc-feel-coach");
            _game.RainForCapture(); for (int f = 0; f < 40; f++) yield return null;
            yield return Shot("sc-feel-rain");
            _game.NightForCapture(); for (int f = 0; f < 30; f++) yield return null;
            yield return Shot("sc-feel-night");
            // round v5 (rush2): the ka'ek slots full, the chase bar with Mom close, a ring in the air, Mom munching (HaraGame.Bribe.cs)
            _game.BribeForCapture(false); for (int f = 0; f < 8; f++) yield return null;
            yield return Shot("sc-bribe-slots");
            if (_game.Endless != null) _game.Endless.Gap = 21f;
            for (int f = 0; f < 24; f++) yield return null;
            yield return Shot("sc-bribe-bar-close");
            bool tossed = false; for (int i = 0; i < 10 && !tossed; i++) { tossed = _game.BribeForCapture(true); if (!tossed) for (int f = 0; f < 20; f++) yield return null; }
            Debug.Log("[capture] ka'ek toss " + tossed);
            for (int f = 0; f < 30 && tossed && _game.KaakFlight < 0; f++) yield return null;   // the toss starts on the next tick
            for (int f = 0; f < 90 && _game.KaakFlight < .4f && _game.KaakFlight >= 0; f++) yield return null;
            yield return Shot("sc-bribe-toss");
            for (int f = 0; f < 90 && _game.KaakFlight >= 0; f++) yield return null;
            for (int f = 0; f < 10; f++) yield return null;
            yield return Shot("sc-bribe-eat");
            yield return Powers2Shots();   // rush5: the sandals mid-jump, the balloons' flight, the pass line, the festive street
            if (_game.Endless != null) _game.Endless.Invulnerable = false;
            for (int f = 0; f < 200; f++) yield return null;
            bool replay = _game.HitReplayForCapture(); Debug.Log("[capture] hit replay " + replay);
            for (int f = 0; f < 16; f++) yield return null;
            yield return Shot("sc-feel-replay");
            for (int f = 0; f < 40; f++) yield return null;
            _game.DailyChanceForCapture(); for (int f = 0; f < 16; f++) yield return null;
            yield return Shot("sc-feel-daily-chance");
            yield return TetaShowcase();   // «تيتا بتنقذك!», «شقف الحبقة» and «أرضيات الشارع» (HaraGame.Shards.cs)
            Debug.Log("[capture] showcase done"); Application.Quit(0);
        }

        /// Round v5 (the street's look, Ahmad 19 Dec): clean pictures of the street for the before and after, in daylight with
        /// every screen overlay hidden: the run from the game's own camera, a market stretch seen from the kerb, the roofs from
        /// above as on a roof run, and the whole street wide. The camera is posed after the game has moved it each frame.
        System.Collections.IEnumerator EnvShotForCapture()
        {
            if (_game.Weather) _game.Weather.SetTimeOfDay(0);
            var hidden = new System.Collections.Generic.List<Canvas>();
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) if (c.enabled) { c.enabled = false; hidden.Add(c); }
            for (int f = 0; f < 8; f++) yield return null;
            yield return Shot("sc-env-day");
            var cam = Camera.main;
            if (cam != null && _game.Kid != null)
            {
                float fov = cam.fieldOfView;
                string[] names = { "sc-env-market", "sc-env-roofs", "sc-env-wide" };
                Vector3[] from = { new Vector3(-2.7f, 1.8f, -3f), new Vector3(1.5f, 11.5f, -8f), new Vector3(0f, 7.5f, -14f) };
                Vector3[] to = { new Vector3(-5.2f, 2.8f, 22f), new Vector3(0f, 7.5f, 34f), new Vector3(0f, 3.2f, 34f) };
                float[] fovs = { 58f, 60f, 64f };
                for (int i = 0; i < names.Length; i++)
                {
                    for (int f = 0; f <= 6; f++)
                    {
                        var k = _game.Kid.position; var at = new Vector3(0, 0, k.z);
                        cam.transform.position = at + from[i]; cam.transform.rotation = Quaternion.LookRotation(to[i] - from[i]); cam.fieldOfView = fovs[i];
                        if (f < 6) yield return null;
                    }
                    yield return Shot(names[i]);
                }
                cam.fieldOfView = fov;
            }
            foreach (var c in hidden) if (c) c.enabled = true;
            for (int f = 0; f < 4; f++) yield return null;
        }

        /// Round v5 (rush6), Ahmad 19 Dec: every quarter its own buildings, obstacles, vehicles and light. With the overlays hidden
        /// as in EnvShotForCapture, the run is put in each quarter in turn (DistrictLook.Fixed, as a campaign stage's world is):
        /// sc-district-N is the street wide from behind the runner, sc-district-N-obstacles a close look at the quarter's own jump,
        /// duck and dodge looks with its crossing car behind them.
        System.Collections.IEnumerator DistrictShots()
        {
            if (_game.Weather) _game.Weather.SetTimeOfDay(0);
            var hidden = new System.Collections.Generic.List<Canvas>();
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) if (c.enabled) { c.enabled = false; hidden.Add(c); }
            var cam = Camera.main;
            float fov = cam != null ? cam.fieldOfView : 60f;
            int was = DistrictLook.Fixed;
            var views = new System.Collections.Generic.List<GameObject>();
            for (int q = 0; q < Districts.Count; q++)
            {
                DistrictLook.Fixed = q;
                for (int f = 0; f < 10; f++) yield return null;   // the chunks switch to the quarter and its light comes in
                if (cam != null && _game.Kid != null)
                {
                    for (int f = 0; f <= 6; f++)
                    {
                        var at = new Vector3(0, 0, _game.Kid.position.z);
                        cam.transform.position = at + new Vector3(0f, 7.5f, -14f); cam.transform.rotation = Quaternion.LookRotation(new Vector3(0f, 3.2f, 34f) - new Vector3(0f, 7.5f, -14f)); cam.fieldOfView = 64f;
                        if (f < 6) yield return null;
                    }
                    yield return Shot("sc-district-" + q);
                    if (_game.Art != null)
                    {
                        float z0 = _game.Kid.position.z + 12f;
                        HazType[] moves = { HazType.Box, HazType.Rug, HazType.Wall };
                        for (int lane = 0; lane < 3; lane++)
                        {
                            var own = DistrictLooks.Own(moves[lane], q);
                            string look = own != null && own.Length > 0 ? own[0] : DistrictLooks.General(moves[lane])[q % DistrictLooks.General(moves[lane]).Length];
                            var g = _game.Art.Get(moves[lane], "v_" + look + "_0");
                            if (g == null) continue;
                            g.transform.position = new Vector3(RunRules.LaneX(lane), 0, z0); g.transform.rotation = Quaternion.identity; g.transform.localScale = Vector3.one;
                            views.Add(g);
                        }
                        var car = _game.Art.Get(HazType.Wall, "live_car");
                        if (car != null) { _game.Art.Skin(car, q, q); car.transform.position = new Vector3(0, 0, z0 + 8f); car.transform.rotation = Quaternion.identity; car.transform.localScale = Vector3.one; views.Add(car); }
                        for (int f = 0; f <= 4; f++)
                        {
                            float kz = _game.Kid.position.z;
                            foreach (var v in views) if (v) v.transform.position = new Vector3(v.transform.position.x, 0, kz + (v.name.EndsWith("live_car") ? 20f : 12f));
                            cam.transform.position = new Vector3(0f, 2.6f, kz + 3f); cam.transform.rotation = Quaternion.LookRotation(new Vector3(0f, 1.1f, kz + 14f) - cam.transform.position); cam.fieldOfView = 58f;
                            if (f < 4) yield return null;
                        }
                        yield return Shot("sc-district-" + q + "-obstacles");
                        foreach (var v in views) if (v) _game.Art.Release(v.name, v);
                        views.Clear();
                    }
                }
                Debug.Log("[capture] district " + q);
            }
            DistrictLook.Fixed = was;
            if (cam != null) cam.fieldOfView = fov;
            foreach (var c in hidden) if (c) c.enabled = true;
            for (int f = 0; f < 10; f++) yield return null;
        }

        /// Teta's second-chance card (short of the record, then past it), a basil-pot shard on the street with its count in
        /// the HUD, Teta's glued-pot popup and the shop's street floors.
        System.Collections.IEnumerator TetaShowcase()
        {
            _game.TetaCardForCapture(false); for (int f = 0; f < 12; f++) yield return null;
            yield return Shot("sc-teta-card");
            _game.TetaCardForCapture(true); for (int f = 0; f < 30; f++) yield return null;
            yield return Shot("sc-teta-card-record");
            _game.HideTetaForCapture(); for (int f = 0; f < 4; f++) yield return null;
            bool shard = _game.ShardForCapture(); Debug.Log("[capture] shard " + shard);
            for (int f = 0; f < 10; f++) yield return null;
            yield return Shot("sc-teta-shard");
            var hub = _game.MenuForCapture;
            if (hub != null)
            {
                _game.ShardPotForCapture(); for (int f = 0; f < 70; f++) yield return null;
                yield return Shot("sc-teta-pot"); hub.CloseAll(); for (int f = 0; f < 6; f++) yield return null;
                hub.OpenShop(6); for (int f = 0; f < 24; f++) yield return null;
                yield return Shot("sc-teta-floors"); hub.CloseAll();
            }
        }

        /// rush5: the upgrades tab of the shop, with each timed upgrade's seconds now and next.
        System.Collections.IEnumerator PowersShopShot()
        {
            var hub = _game.MenuForCapture; if (hub == null) yield break;
            hub.OpenShop(2); for (int f = 0; f < 20; f++) yield return null;
            yield return Shot("sc-pow-shop-times");
            hub.CloseAll(); for (int f = 0; f < 6; f++) yield return null;
        }

        /// rush5: the spring sandals in the air and on landing, the Eid balloons' flight, the line to the next neighbour on the
        /// weekly board, and the festive street with the lantern cart.
        System.Collections.IEnumerator Powers2Shots()
        {
            bool ok = _game.SandalsForCapture(); Debug.Log("[capture] sandals " + ok);
            for (int f = 0; f < 8; f++) yield return null;
            yield return Shot("sc-pow-sandals-jump");
            for (int f = 0; f < 24; f++) yield return null;
            ok = _game.SandalJumpForCapture(); for (int f = 0; f < 15; f++) yield return null;
            yield return Shot("sc-pow-sandals-land");
            for (int f = 0; f < 10; f++) yield return null;
            ok = _game.BalloonForCapture(); Debug.Log("[capture] balloon " + ok);
            for (int f = 0; f < 30; f++) yield return null;
            yield return Shot("sc-pow-balloon");
            for (int f = 0; f < 150; f++) yield return null;
            yield return Shot("sc-pow-balloon-landed");
            ok = _game.PassLineForCapture(); Debug.Log("[capture] pass line " + ok);
            for (int f = 0; f < 12; f++) yield return null;
            yield return Shot("sc-pow-pass-line");
            ok = _game.FestiveForCapture(true); Debug.Log("[capture] festive " + ok);
            for (int f = 0; f < 40; f++) yield return null;
            yield return Shot("sc-pow-festive");
            FestiveStreet.Force = false;
        }

        System.Collections.IEnumerator Shot(string name)
        {
            ScreenCapture.CaptureScreenshot(Path.Combine(_dir, name + ".png"));
            yield return null; yield return null;
        }

            /// The character screen: every boy and girl on the stage, one still each, a short turning clip, then the celebration.
        System.Collections.IEnumerator Heroes()
        {
            // the opening language screen first, as a new player sees it
            if (_game.LanguageForCapture())
            {
                for (int f = 0; f < 10; f++) yield return null;
                ScreenCapture.CaptureScreenshot(Path.Combine(_dir, "language.png"));
                yield return null; yield return null;
                _game.CloseLanguageForCapture();
            }
            var v = _game.HeroesForCapture(); if (v == null) { Application.Quit(0); yield break; }
            for (int f = 0; f < 60; f++) yield return null;   // let the camera finish its move from the menu
            foreach (var girl in new[] { false, true })
                for (int i = 0; i < 8; i++)
                {
                    v.ShowFor(girl, i);
                    for (int f = 0; f < 18; f++) yield return null;      // settle (camera, Select pose)
                    ScreenCapture.CaptureScreenshot(Path.Combine(_dir, $"hero-{(girl ? "g" : "b")}{i}.png"));
                    yield return null;   // one capture per frame: a second request in the same frame replaces the first
                    for (int f = 0; f < 12; f++) { ScreenCapture.CaptureScreenshot(Path.Combine(_dir, "frames", $"f{_frame++:00000}.png")); yield return null; }
                }
            foreach (var l in new[] { MomNext.Core.Lang.En, MomNext.Core.Lang.Tr })
            {
                _game.SetLanguageForCapture(l); v.ShowFor(true, 7);
                for (int f = 0; f < 18; f++) yield return null;
                ScreenCapture.CaptureScreenshot(Path.Combine(_dir, $"hero-g7-{l.ToString().ToLowerInvariant()}.png"));
                yield return null;
            }
            _game.SetLanguageForCapture(MomNext.Core.Lang.Ar);
            v.Celebrate(new System.Collections.Generic.List<string> { "tala" }, MomNext.Core.Lang.Ar);
            for (int f = 0; f < 30; f++) { ScreenCapture.CaptureScreenshot(Path.Combine(_dir, "frames", $"f{_frame++:00000}.png")); yield return null; }
            ScreenCapture.CaptureScreenshot(Path.Combine(_dir, "hero-unlocked.png"));
            yield return null; yield return null;
            Debug.Log($"[capture] heroes done, {_frame} frames"); Application.Quit(0);
        }
    }
}
