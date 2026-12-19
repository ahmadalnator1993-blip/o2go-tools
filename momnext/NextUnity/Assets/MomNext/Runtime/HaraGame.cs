using System.Collections.Generic;
using MomNext.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MomNext
{
    /// Runs the Hara demo and the endless run: one director owns the rules (HaraDirector, then EndlessDirector);
    /// this class only shows them and feeds them input.
    public sealed partial class HaraGame : MonoBehaviour
    {
        public TextAsset HaraJson, VoicesCsv;
        public Transform Kid, Mom, Grandma;
        public CharacterRig KidRig, MomRig;
        public CameraRig CamRig;
        public HaraHud Hud;
        public HaraPalette Art;
        public EndlessStreet Street;
        public Weather Weather;
        public Fx Fx;
        public GameObject Shield, Carpet;   // power visuals on the runner
        public QualityTiers Tiers;
        public BedroomView Bedroom;
        // daily route, challenge codes and the local ghost (Core/Daily.cs)
        uint _runSeed; bool _daily, _seededRun, _ghostCaughtShown; static bool _retryDaily;
        GhostRunner _ghost; Transform _ghostView; CharacterRig _ghostRig;
        const string GhostKey = "momnext_ghost_", DailyBestKey = "momnext_daily_";
        MaterialPropertyBlock _mpb;
        public bool Girl;
        public uint Seed = 2026;
        [Tooltip("After the 90-second story, keep running in endless (its own clock, no permanent protection) instead of ending.")]
        public bool ContinueEndless = true;

        HaraDirector _d; EndlessDirector _e; EndlessProgress _progress = new EndlessProgress();
        VoiceTable _voices; readonly SwipeInput _input = new SwipeInput();
        readonly Dictionary<int, GameObject> _views = new Dictionary<int, GameObject>();
        AudioSource _sfx, _music, _voice; RunAudio _runAudio;
        StreetLife _life; MomNext.Core.SeasonDef _seasonDef; int _seasonTokensShown;
        float _z, _zBase, _carpetLift; bool _running, _shown, _momOnPhone, _cine; int _milestone;
        Lang _lang;
        static bool _retryEndless, _retryMom;
        GhostRunner _replay; EndlessDirector _origE; float _replayTick; int _replayEnd; bool _replaying;
        MomChase _chase; EndlessDirector _kidRun; Autopilot _kidPilot; const string ChaseBestKey = "momnext_chase_best";   // one-tap retry goes straight back into endless
        /// Set by the CI capture (and later the menu's attract mode). A person's swipe always wins over it.
        public Autopilot Pilot;

        // V3 heroes: the select screen, the run buttons, the people on the pavement, the run's metre credit
        HeroSelectView _heroes; HeroRunHud _heroHud; EventCast _cast; Button _heroesBtn;
        string _runId; bool _heroRun; int _creditedAt; float _djUntil;
        readonly List<string> _unlocked = new List<string>();
        Transform _rideView; RideKind _rideShown;
        const int CreditStep = 250;

        const string BestKey = "momnext_best", TutorialKey = "momnext_tutorial", LangKey = "momnext_lang", EndlessKey = "momnext_endless_v1";

        void Start()
        {
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.Portrait;
            _voices = VoiceTable.FromCsv(VoicesCsv.text);
            _progress = EndlessProgress.Parse(PlayerPrefs.GetString(EndlessKey, ""));
            Monetize.Init(); Monetize.InGameplay = () => this != null && (_running || _cine); Monetize.OnPurchased = sku => { int c = Monetize.CoinsFor(sku); if (c > 0) { _progress.BankedCoins += c; PlayerPrefs.SetString(EndlessKey, _progress.Serialize()); PlayerPrefs.Save(); } };   // real ads + Play store; bought coin packs go into the wallet
            _sfx = gameObject.AddComponent<AudioSource>();
            _voice = gameObject.AddComponent<AudioSource>();
            _music = gameObject.AddComponent<AudioSource>(); _music.loop = true; _music.volume = .45f;
            _music.clip = Resources.Load<AudioClip>("Audio/menu-music"); _music.Play();
            _runAudio = gameObject.AddComponent<RunAudio>(); _runAudio.Music = _music; gameObject.AddComponent<MusicGuard>().Game = this;   // the run's music is always back when the switch is on (HaraGame.Music.cs)
            DecorFade.Runner = Kid; DecorFade.Cam = CamRig.GetComponent<Camera>();
            if (Street) Street.FadeMat = Art ? Art.Fade : null;   // the washing lines over the clothesline street fade when the camera meets them
            SetUpMomRun();
            if (Weather) Weather.Runner = Kid;
            _life = new GameObject("StreetLife").AddComponent<StreetLife>(); _life.Runner = Kid; _life.Weather = Weather;   // neighbours, pigeons, leaves, season decorations, breaking props
            int li = PlayerPrefs.GetInt(LangKey, 0);
            _lang = li >= 0 && li < UiText.AllLangs.Length ? (Lang)li : Lang.Ar;
            Hud.SetLang(_lang);
            Hud.ResultPanel.SetActive(false);
            Hud.StartPanel.SetActive(true); Hud.PlayHud(false);
            Hud.SkipButton.SetActive(PlayerPrefs.GetInt(TutorialKey, 0) == 1);
            Hud.Start.onClick.AddListener(() => Begin(false));
            Hud.Skip.onClick.AddListener(() => Begin(true));
            if (Hud.Endless) Hud.Endless.onClick.AddListener(BeginEndless);
            if (Hud.LangToggle) Hud.LangToggle.onClick.AddListener(ToggleLang);
            if (Hud.Daily) Hud.Daily.onClick.AddListener(BeginDaily);
            if (Hud.AsMom) Hud.AsMom.onClick.AddListener(BeginAsMom);
            if (Hud.Replay) { Hud.Replay.onClick.AddListener(StartReplay); Hud.Replay.gameObject.SetActive(false); }
            if (Bedroom)
            {
                Bedroom.Init(_progress, p => { PlayerPrefs.SetString(EndlessKey, p.Serialize()); PlayerPrefs.Save(); });
                if (Hud.Room) Hud.Room.onClick.AddListener(() => OpenRoom(true));
                Bedroom.Back.onClick.AddListener(() => OpenRoom(false));
                Bedroom.OnOutfit = o => { if (ClassicPlaying) OutfitPaint.Apply(Kid, o); };
            }
            SetupHeroes(); SetupLanguage();
            if (Hud.Quality && Tiers) Hud.Quality.onClick.AddListener(() => { Tiers.Cycle(); Hud.SetQuality(QualityTiers.Tier); });
            Hud.SetQuality(QualityTiers.Tier);
            Hud.Retry.onClick.AddListener(() => AdGate.Then(() => { _retryMom = _chase != null; _retryEndless = _e != null && !_daily && _chase == null; _retryDaily = _e != null && _daily; SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }));
            MomRig.NaturalRun = 7.1f; MomRig.RunDivisor = 11f;   // her sprint clip from the codex-mom-v3 branch, at the cadence it had there
            KidRig.Play("Idle"); MomRig.Play("Idle");
            SetupMenus();   // HaraGame.Menus.cs: the main menu, shop, settings, pause and result screens
            if (_retryEndless) { _retryEndless = false; BeginEndless(); }
            else if (_retryDaily) { _retryDaily = false; BeginDaily(); }
            else if (_retryMom) { _retryMom = false; BeginAsMom(); }
            else StartPending();   // a stage asked for by the result screen, or the world map (HaraGame.Campaign.cs)
        }

        /// On the menu the camera stands in front of the kid, so the kid (and Mom behind, in the doorway of the street) sits
        /// in the free band between the title and the buttons instead of behind the start button.
        void MenuCamera(float dt)
        {
            var cam = CamRig.transform;
            var k = Kid.position;
            float sway = Mathf.Sin(Time.time * .35f) * .35f;
            var want = k + new Vector3(1.1f + sway, 1.25f, 3.9f);
            cam.position = Vector3.Lerp(cam.position, want, Mathf.Clamp01(dt * 3f));
            cam.rotation = Quaternion.Slerp(cam.rotation, Quaternion.LookRotation(k + new Vector3(0, .15f, 0) - cam.position), Mathf.Clamp01(dt * 3f));
            KidRig.Tick(dt, 0, 0, false); MomRig.Tick(dt, 0, 0, false);
        }

        void OpenRoom(bool open)
        {
            if (open && _roomKid == null)
            {   // a copy of the kid stands in the room to try outfits on
                var c = Instantiate(Kid.gameObject, Bedroom.transform); c.name = "RoomKid";
                foreach (var t in c.GetComponentsInChildren<Transform>(true))
                    if (t != c.transform && (t.name == "BlobShadow" || t.name == "ShieldBubble" || t.name == "Carpet")) t.gameObject.SetActive(false);
                c.transform.localPosition = new Vector3(.5f, 0, -.4f); c.transform.localRotation = Quaternion.Euler(0, 15, 0);   // facing the room camera
                _roomKid = c.GetComponent<CharacterRig>(); if (_roomKid) _roomKid.Play("Idle");
                Bedroom.Kid = c.transform;
            }
            if (_roomKid) _roomKid.gameObject.SetActive(open);
            Bedroom.Show(open, _lang);
            Hud.StartPanel.SetActive(!open);
            if (!open && Bedroom.Clothes != null && ClassicPlaying) OutfitPaint.Apply(Kid, Bedroom.Clothes.Current);
        }

        // ---------- V3 heroes ----------
        static bool ClassicPlaying { get { var h = HeroStore.Playing; return h == null || h.Free; } }

        void SetupHeroes()
        {
            var safe = Hud.StartPanel.transform.parent;
            _heroes = HeroSelectView.Create(safe, new Vector3(0, 0, -800));
            _heroes.Wallet = () => _progress;
            _heroes.SaveWallet = () => PlayerPrefs.SetString(EndlessKey, _progress.Serialize());
            _heroes.Sfx = n => Sfx(n, .7f);
            _heroes.Equipped = ApplyHeroModel;
            _heroes.Play = girl => PlayFromHeroes();
            _heroes.Closed = () => { if (!_running && !_shown) Hud.StartPanel.SetActive(true); };
            _heroHud = HeroRunHud.Create(safe);
            _heroHud.OnExcuse = () => { if (_e != null && _chase == null && !_replaying && _running) _e.Input(Act.Excuse); };
            _heroHud.OnChat = () => { if (_e != null && _chase == null && !_replaying && _running) _e.Input(Act.Chat); };
            _heroHud.transform.SetSiblingIndex(Mathf.Max(0, Hud.ResultPanel.transform.GetSiblingIndex()));
            _cast = new GameObject("EventCast").AddComponent<EventCast>();
            if (Hud.Room) Hud.Room.gameObject.SetActive(false);   // the room is dropped (Ahmad, 18 Dec)
            _heroesBtn = UiKit.Btn(Hud.StartPanel.transform, "Heroes", new Vector2(.3f, .425f), new Vector2(.7f, .475f), new Color(.13f, .83f, .93f), 40);
            _heroesBtn.onClick.AddListener(() => { Hud.StartPanel.SetActive(false); _heroes.Show(true, _lang); });
            UiKit.Label(_heroesBtn, UiText.Get("heroes", _lang));
            ApplyHeroModel();
            SetupHeroesV4();   // round v4: the hero's button power, levels, looks and trail (HaraGame.Heroes.cs)
            // the family cast (when it is in the build) replaces the scene's mom stand-in for grandma
            if (Grandma && HeroModels.Has("grandma")) HeroModels.Swap(Grandma, Grandma.GetComponent<CharacterRig>(), "grandma");
        }

        /// The runner wears the equipped hero of the tab last played (its own model when the cast is in the build);
        /// the bedroom's outfits recolour the classic kids only, since every other hero has its own clothes.
        void ApplyHeroModel()
        {
            var h = HeroStore.Playing;
            Girl = HeroStore.PlayGirl;
            bool swapped = h != null && HeroModels.Swap(Kid, KidRig, h.Id);
            if (!swapped) HeroModels.Restore(Kid, KidRig);
            KidRig.Play("Idle", 0);
            if (Bedroom && Bedroom.Clothes != null && ClassicPlaying) OutfitPaint.Apply(Kid, Bedroom.Clothes.Current);
            if (_ghostView) { Destroy(_ghostView.gameObject); _ghostView = null; }   // the ghost is copied from the runner: make it again
            if (_roomKid) { Destroy(_roomKid.gameObject); _roomKid = null; }
        }

        void PlayFromHeroes()
        {
            if (_e != null || _d != null) { _retryEndless = true; SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); return; }
            BeginEndless();
        }

        /// Credits the run's metres to the lifetime total (each run id once, only new metres count); unlocks are celebrated
        /// on the result screen.
        void CreditRun(bool final)
        {
            if (_e == null || _replaying || _chase != null || string.IsNullOrEmpty(_runId)) return;
            int m = _e.DistanceMetres;
            if (!final && m < _creditedAt + CreditStep) return;
            _creditedAt = m;
            var got = HeroStore.Credit(_runId, m, _e.HeroId);   // round v4: the hero who ran earns his cards
            if (got.Count > 0) { _unlocked.AddRange(got); if (!final) { Hud.CueKey("unlocked_title", 2.2f); Sfx("yay", .9f); } }
        }

        void ShowRide(RideKind k)
        {
            _rideShown = k;
            if (_rideView) { Destroy(_rideView.gameObject); _rideView = null; }
            if (k == RideKind.None) return;
            _rideView = new GameObject("Ride").transform; _rideView.SetParent(Kid, false);
            if (HeroModels.Spawn(HaraPalette.RideModel(k), _rideView, Vector3.zero) == null && Art) Art.RidePrimitive(k, _rideView);
            PrizeLook.Apply(_rideView, k);   // a claimed world prize: gold bike, star skate, golden scooter
            if (_bodyAct) _bodyAct.Fit(_rideView, k);   // hands on the grips, seat on the saddle, feet on the pedals or the deck
            var a = _rideView.GetComponentInChildren<Animator>();
            if (a && a.HasState(0, Animator.StringToHash("Roll"))) a.Play("Roll");
        }
        CharacterRig _roomKid;

        LanguagePicker _langPicker;
        const string LangChosenKey = "momnext_lang_chosen";

        /// The menu's language button opens the language screen (five languages).
        void ToggleLang()
        {
            if (_langPicker) _langPicker.Show(false, _lang);
        }

        void SetupLanguage()
        {
            var canvas = Hud.StartPanel.GetComponentInParent<Canvas>();
            _langPicker = LanguagePicker.Create(canvas ? canvas.transform : Hud.StartPanel.transform.parent);
            _langPicker.Picked = SetLanguage;
            // the very first launch opens on the language screen with the logo
            if (PlayerPrefs.GetInt(LangChosenKey, 0) == 0 && !CaptureDriver.Capturing) _langPicker.Show(true, _lang);
        }

        void SetLanguage(Lang l)
        {
            _lang = l;
            PlayerPrefs.SetInt(LangKey, (int)l); PlayerPrefs.SetInt(LangChosenKey, 1); PlayerPrefs.Save();
            Hud.SetLang(_lang);
            UiKit.Label(_heroesBtn, UiText.Get("heroes", _lang));
            if (_heroes && _heroes.Open) _heroes.Show(true, _lang);
        }

        public bool LanguageForCapture() { if (_langPicker == null) return false; _langPicker.Show(true, _lang); return true; }
        public void CloseLanguageForCapture() { if (_langPicker) _langPicker.gameObject.SetActive(false); }
        public void SetLanguageForCapture(Lang l) { _lang = l; Hud.SetLang(l); if (_heroes && _heroes.Open) _heroes.Show(true, l); }

        void Begin(bool skip)
        {
            _d = new HaraDirector(HaraData.FromJson(HaraJson.text), Seed + (uint)Random.Range(0, 100000), skip) { Girl = Girl };
            if (Weather) Weather.SetTimeOfDay(0);
            Hud.StartPanel.SetActive(false); Hud.PlayHud(true);
            _music.clip = Resources.Load<AudioClip>("Audio/run-music"); _music.Play();
            _running = true; _input.Reset();
            KidRig.Play("Run"); MomRig.Play("Run");
            if (skip) MomCountStart();   // round v5: Mom counts to three over her head (HaraGame.Bribe.cs), was the "countdown" line
        }

        /// Endless straight from the menu.
        void BeginEndless()
        {
            uint seed = Seed + (uint)Random.Range(0, 100000);
            var code = Hud.Code ? Hud.Code.text : "";
            if (!string.IsNullOrWhiteSpace(code))
            {
                if (!ChallengeCode.TryDecode(code, out seed)) { Hud.CueKey("code_bad", 2f); return; }
                LoadGhost(seed); _seededRun = true;
            }
            StartSeeded(seed);
        }

        /// Today's street, the same for everyone; the best local run of it comes back as a ghost.
        void BeginDaily()
        {
            uint seed = DailyRoute.Today();
            _daily = _seededRun = true; LoadGhost(seed);
            StartSeeded(seed);
        }

        void StartSeeded(uint seed)
        {
            _runSeed = seed;
            if (Weather) { Weather.SetTimeOfDay((int)(seed % 4)); Weather.Cycle = true; }   // starts at morning, day, sunset or night and turns as he runs: the look only, never the street
            _e = new EndlessDirector(seed) { Girl = Girl, Recording = new GhostRecord { Seed = seed } }; ResetSurprises();
            _e.ActiveSeason = _daily || _seededRun ? MomNext.Core.Season.None : MomNext.Core.Seasons.Current(System.DateTime.Now);   // equal rules for daily and challenge runs
            _seasonDef = MomNext.Core.Seasons.Def(_e.ActiveSeason); _seasonTokensShown = 0;
            // the hero's ability only in a normal endless run; daily routes and challenge codes are equal rules for everyone
            _heroRun = !_daily && !_seededRun;
            if (_heroRun)
            {
                var h = HeroStore.Playing;
                var trial = RunBoost.TakeTrialHero();   // a locked hero tried for one run with a rewarded ad
                if (trial != null)
                {
                    h = trial; Girl = _e.Girl = trial.Girl; _trialModel = true;
                    if (!HeroModels.Swap(Kid, KidRig, trial.Id)) HeroModels.Restore(Kid, KidRig);
                    Hud.CueKey("trial_on", 2f);
                }
                else if (_trialModel)
                {   // back to the equipped hero after a trial
                    _trialModel = false; Girl = _e.Girl = HeroStore.PlayGirl;
                    if (!(h != null && HeroModels.Swap(Kid, KidRig, h.Id))) HeroModels.Restore(Kid, KidRig);
                }
                ApplyRunHero(h);   // round v4: the hero at his level, his button power, the key his ghost records (HaraGame.Heroes.cs)
            }
            if (_heroRun) CastSetup();   // the shop's upgrades and pet (HaraGame.Cast.cs)
            if (_heroRun && Bedroom && Bedroom.Book != null) _e.LevelBonus = MissionBook.BonusFor(Bedroom.Book.Level);   // the mischief level adds to the score
            StartEndless();
            if (_heroRun && _progress.Runs == 0) _e.FirstRunBoost();   // the very first run starts strong: the magnet and early balloons (its cue comes as an event)
            if (_heroRun) EnsureStageHud().Begin(_e, null, false, _lang, StageRideKind());   // endless: the garage ride button only
            if (_ghost != null) Hud.CueKey("ghost_on", 2f);
            _music.clip = Resources.Load<AudioClip>("Audio/run-music"); _music.Play();
            MomCountStart();   // round v5: Mom counts to three over her head (HaraGame.Bribe.cs), was the "countdown" line
        }

        /// Play as Mom: the same street, the player is Mom and the kid runs ahead, played by the autopilot a few metres
        /// further down the same plan, so he dodges the very obstacles Mom is about to meet.
        void BeginAsMom()
        {
            uint seed = Seed + (uint)Random.Range(0, 100000);
            _runSeed = seed; _ghost = null;
            _chase = new MomChase(seed); _chase.Run.Girl = Girl;
            _e = _chase.Run;
            _kidRun = new EndlessDirector(seed) { Invulnerable = true, PowersOn = false, MischiefOn = false, Girl = Girl };
            _kidPilot = new Autopilot();
            if (Weather) Weather.SetTimeOfDay((int)(seed % 3));   // morning, day or sunset: the school run is in daylight
            StartEndless();
            CamRig.Target = Mom;
            var loop = FindFirstObjectByType<StreetLoop>(); if (loop) loop.Runner = Mom;   // the camera trails Mom, so the street must stay laid behind her, not behind the kid
            _music.clip = Resources.Load<AudioClip>("Audio/run-music"); _music.Play();
            Hud.CueKey("chase_start", 2.4f);
            ShowThrowButton(true);
            MomThrowBegin();   // the slipper lesson and a clear corner for the button (HaraGame.Slipper.cs)
        }

        void FinishChase()
        {
            _shown = true; _running = false; ShowThrowButton(false);
            float best = PlayerPrefs.GetFloat(ChaseBestKey, 0);
            if (_chase.Won && (best <= 0 || _chase.Seconds < best)) { best = _chase.Seconds; PlayerPrefs.SetFloat(ChaseBestKey, best); PlayerPrefs.Save(); }
            KidRig.Play(_chase.Won ? "Stumble" : "LookBackLaugh"); MomRig.Play(_chase.Won ? "Throw" : "Idle");
            Sfx(_chase.Won ? "yay" : "lose", .9f);
            Hud.ShowChaseResult(_chase.Won, _chase.Seconds, best, _chase.Gap, _chase.SlipperHits, _chase.Throws);
        }

        /// Endless after the story finale: same speed, gap, score and coins; a new clock and street plan.
        void LoadGhost(uint seed)
        {
            _ghost = null;
            var g = GhostRecord.Parse(PlayerPrefs.GetString(GhostKey + seed, ""));
            if (g == null || g.Seed != seed || !g.Verify()) return;   // only a ghost that replays to its own result is shown
            _ghost = new GhostRunner(g);
            if (_ghostView == null)
            {
                var v = Instantiate(Kid.gameObject); v.name = "Ghost";
                foreach (var t in v.GetComponentsInChildren<Transform>(true))
                    if (t != v.transform && (t.name == "BlobShadow" || t.name == "ShieldBubble" || t.name == "Carpet")) t.gameObject.SetActive(false);
                foreach (var bs in v.GetComponentsInChildren<BlobShadow>(true)) Destroy(bs);
                foreach (var r in v.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = new Material[r.sharedMaterials.Length];
                    for (int i = 0; i < mats.Length; i++) mats[i] = Art.Bubble;
                    r.sharedMaterials = mats; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                _ghostView = v.transform; _ghostRig = v.GetComponent<CharacterRig>();
            }
            _ghostView.gameObject.SetActive(true); _ghostCaughtShown = false;
        }

        void ContinueAfterStory()
        {
            _e = EndlessDirector.ContinueFrom(_d); ResetSurprises();
            CastSetup();
            StartEndless();
        }

        void StartEndless()
        {
            Hud.StartPanel.SetActive(false); Hud.PlayHud(true);
            if (_heroes && _heroes.Open) _heroes.Show(false, _lang);
            _runId = _chase == null ? System.Guid.NewGuid().ToString("N") : null; _creditedAt = 0; _unlocked.Clear();
            if (_cast) _cast.Clear();
            ShowRide(RideKind.None);
            _running = true; _shown = false; _input.Reset();
            _zBase = _z;
            if (_districts == null) _districts = FindFirstObjectByType<Districts>();
            if (_districts) _districts.Origin = _zBase;
            DistrictLook.Fixed = _e != null && _e.Level != null ? LiveDistricts.ForStage(_e.Level.Def.Id) : -1;   // rush6: a stage keeps its world's whole look
            ReleaseAllViews();
            if (Street) Street.Clear();
            KidRig.Play("Run"); MomRig.Play("Run");
            OnRunStart();   // the intro and the per-run watcher (HaraGame.Endings.cs)
            if (_life) { var plan0 = _e != null ? _e.Plan : null; double d0 = _e != null ? _e.Distance : 0; _life.HeightAt = plan0 == null ? null : (System.Func<double, float>)(m => plan0.VisualHeightAt(d0 + m)); _life.Reduced = CamRig && CamRig.ReducedMotion; _life.BeginRun(_zBase, _e != null && _chase == null ? _e.ActiveSeason : MomNext.Core.Season.None); }
            if (_seasonDef != null && _e != null && _chase == null) Hud.SetCue(UiText.Format("season_title", _lang, UiText.Get(_seasonDef.Key, _lang)), 2.6f);
            CastBegin();
            MarkersBegin();   // the best-distance and rival lines on the road (HaraGame.Feel.cs)
            PlayRunStart();   // the first stage run's boost, Teta and the shoes put away (HaraGame.Play.cs)
            Feel2Begin();     // the ghost hand, the haptics, the music and the replay's record (HaraGame.Feel2.cs)
            ChaseRunStart();  // round v4: the weekly boss, the camera and the pickup reset (HaraGame.Chase.cs)
        }

        void Update()
        {
            float dt = Time.deltaTime;
            KidLayers();
            if (_cine) return;   // the caught scene moves the camera itself
            if (!_running && !_shown)
            {
                if (_heroes && _heroes.Open)
                {
                    var c = CamRig.transform; float k = Mathf.Clamp01(dt * 5f);
                    c.position = Vector3.Lerp(c.position, _heroes.CamPose.position, k); c.rotation = Quaternion.Slerp(c.rotation, _heroes.CamPose.rotation, k);
                }
                else if (Bedroom && Bedroom.Open)
                {
                    var c = CamRig.transform; float k = Mathf.Clamp01(dt * 3.5f);
                    c.position = Vector3.Lerp(c.position, Bedroom.CamPose.position, k); c.rotation = Quaternion.Slerp(c.rotation, Bedroom.CamPose.rotation, k);
                }
                else MenuCamera(dt);
                return;
            }
            if (!_running) { CamRig.Follow(0, 100, dt, true); if (_heroHud) _heroHud.Hide(); return; }
            MomCountFrame(dt);   // round v5: Mom's count to three at the start (HaraGame.Bribe.cs)
            if (_e != null) { UpdateEndless(dt); return; }

            var a = _input.Poll();
            if (a != Act.None) { _d.Input(a); Sfx(a == Act.Jump ? "jump" : a == Act.Slide ? "slide" : "swipe", .5f); }
            else if (Pilot != null) Pilot.Drive(_d);
            _d.Update(dt);

            float v = _d.Speed;
            _z += v * dt;
            var r = _d.Runner;
            Kid.position = new Vector3(r.X, r.Y, _z);
            Kid.localScale = !KidRig.HasClips && r.Sliding && !r.Airborne ? new Vector3(1, .55f, 1) : Vector3.one;   // the Slide clip does the ducking when the model is in
            float momBack = 4f + _d.Gap * .12f;
            Mom.position = new Vector3(Mathf.Lerp(Mom.position.x, r.X * .7f, dt * 3), 0, _z - momBack);

            Animate(r, v, _d.Finished, dt);
            SyncHazards(_d.Hazards, v, null);
            foreach (var e in _d.Events) OnEvent(e);
            _d.Events.Clear();

            if (Fx) Fx.Tick(dt, v, r.Airborne, r.Sliding, 0);
            if (_runAudio) _runAudio.Tick(dt, _running ? v : 0, r.Airborne, r.Sliding);
            Hud.Tick(dt, _d.Score, _d.Coins, _d.Gap, _d.Anger, _d.AngerBand, _d.Clock);
            CamRig.BaseY = 0; BlobShadow.Ground = 0;
            CamRig.Follow(v, _d.Gap, dt, _d.Phase == Phase.Training);

            if (_d.Finished && !_shown)
            {
                if (_storyPrologue) { _shown = true; bool caught = _d.Caught; StartCoroutine(caught ? EndingScene(() => StoryPrologueEnd(true)) : EscapeScene(() => StoryPrologueEnd(false))); }   // the Story menu's Prologue (HaraGame.Story.cs)
                else if (!_d.Caught && ContinueEndless) { _shown = true; StartCoroutine(EscapeScene(ContinueAfterStory)); }
                else if (_d.Caught) { _shown = true; StartCoroutine(EndingScene(Finish)); }
                else Finish();
            }
        }

        void UpdateEndless(float dt)
        {
            if (_replaying)
            {
                if (_hitReplay) { if (!Feel2ReplayStep(dt)) return; }   // the slow-motion replay of the last knock (HaraGame.Feel2.cs)
                else
                {   // slow motion, slowest over the last two seconds
                _replayTick += dt * 120f * (_replayEnd - _replayTick < 240 ? .3f : .55f);
                _replay.StepTo((int)_replayTick);
                if (_replayTick >= _replayEnd + 60) { EndReplay(); return; }
                }
            }
            else
            {
                var a = _input.Poll();
                if (_resuming) a = Act.None;   // the three-two-one after a pause
                if (_chase != null) a = MomTapFilter(a);   // Play as Mom: a tap on the right throws the slipper (HaraGame.Slipper.cs)
                if (a != Act.None) { _e.Input(a); Sfx(a == Act.Jump ? "jump" : a == Act.Slide ? "slide" : "swipe", .5f); }
                else if (Pilot != null) Pilot.Drive(_e);
                if (_chase != null) _chase.Update(dt); else _e.Update(dt);
                Feel2Tick(dt);   // haptics, music, weather words, frame watch, ghost hand (HaraGame.Feel2.cs)
            }

            var plan = _e.Plan;
            float v = _e.GroundSpeed;                                // slower under him while he stumbles
            _z = _zBase + (float)_e.Distance;                       // world z follows the director exactly
            float baseY = plan.VisualHeightAt(_e.Distance);          // rooftops lift the picture, never the rules
            var r = _e.Runner;
            _carpetLift = Mathf.MoveTowards(_carpetLift, _e.Power == PowerKind.Carpet ? 1.3f : 0, dt * 4f);
            Kid.position = new Vector3(r.X, r.Y + baseY + _carpetLift, _z);
            if (Shield) Shield.SetActive(_e.Power == PowerKind.Backpack || _e.Power == PowerKind.Grandma);
            if (Carpet) Carpet.SetActive(_carpetLift > .05f);
            Kid.localScale = !KidRig.HasClips && r.Sliding && !r.Airborne ? new Vector3(1, .55f, 1) : Vector3.one;   // the Slide clip does the ducking when the model is in
            float momBack = MomBack(_e.Gap, dt);                     // always in the picture, on his heels after a knock
            GrandmaTick(r, baseY, momBack, v, dt);
            DangerTick(_e.Gap, dt, _chase == null && !_e.Finished && !_replaying);
            Mom.position = _chase == null ? MomPath(r, plan.VisualHeightAt(_e.Distance - momBack), _z - momBack, dt)
                : new Vector3(Mathf.Lerp(Mom.position.x, r.X * .7f, dt * 3), plan.VisualHeightAt(_e.Distance - momBack), _z - momBack);

            if (_e.Ride != _rideShown) ShowRide(_e.Ride);
            if (_chase != null) ChasePoses(r, baseY, dt); else Animate(r, v, _e.Finished, dt);
            if (_chase == null) { CastUpdate(dt, baseY); MarkersTick(); PlayUpdate(dt); LiveUpdate(dt); }
            else if (_weapons) _weapons.Tick();   // Play as Mom: only her slipper, none of the street cast
            if (_heroHud) { if (_chase != null) _heroHud.Hide(); else _heroHud.Tick(_e, _lang, _chase == null && !_replaying, _heroRun && !_replaying); }   // Play as Mom: nothing near her throw button
            BribeFrame(dt);    // round v5: the ka'ek in the air and in Mom's hands (HaraGame.Bribe.cs)
            HeroesFrame(dt);   // round v4: the trail, the cards earned, the button's first lesson (HaraGame.Heroes.cs)
            ComboTick();
            MovesFrame(r, baseY, dt);   // the double jump, the two-handed hang, walls, wires, rails, the chain (HaraGame.Moves.cs)
            if (_cast && _chase == null) _cast.Tick(_z, _e.DistanceMetres, baseY);
            CreditRun(false);
            if (_ghost != null && _ghostView && !_replaying)
            {
                _ghost.StepTo(_e.Ticks);
                var gd = _ghost.Director; var gr = gd.Runner;
                float gz = _zBase + (float)gd.Distance;
                _ghostView.position = new Vector3(gr.X, gr.Y + plan.VisualHeightAt(gd.Distance), gz);
                if (_ghostRig) { _ghostRig.Play(gr.Airborne ? "Jump" : gr.Sliding ? "Slide" : gd.Finished ? "Stumble" : "Run"); _ghostRig.Tick(dt, gd.Finished ? 0 : v, gr.Y, gr.Sliding); }
                if (gd.Finished && !_ghostCaughtShown) { _ghostCaughtShown = true; Hud.CueKey("ghost_caught", 2f); }
                if (gd.Finished && gz < _z - 15) _ghostView.gameObject.SetActive(false);
            }
            bool phone = _e.Power == PowerKind.Phone && _chase == null;
            if (phone != _momOnPhone) { _momOnPhone = phone; MomRig.Play(phone ? "Idle" : "Run"); }
            if (Street) Street.Sync(plan, _e.Distance, _zBase);
            if (Weather) Weather.Tick(dt, _e.Rain, _e.Blackout);
            SyncHazards(_e.Hazards, v, h => plan.VisualHeightAt(h.At));
            foreach (var e in _e.Events) OnEndlessEvent(e);
            _e.Events.Clear();

            if (Fx) Fx.Tick(dt, v, r.Airborne, r.Sliding, baseY);
            if (_runAudio) _runAudio.Tick(dt, _running ? v : 0, r.Airborne, r.Sliding);
            Hud.TickEndless(dt, _e.Score, _e.Coins, _e.DistanceMetres, _progress.BestDistance, _e.Gap, _e.Anger, _e.AngerBand);
            StageTick(dt);
            if (_chase == null) ChaseUpdate(dt);   // round v4: Mom ahead, Dad's pickup, the close chase's camera (HaraGame.Chase.cs)
            CamRig.BaseY = baseY; BlobShadow.Ground = baseY;
            CamRig.Follow(v, _e.Gap, dt, false);

            int ms = _e.DistanceMetres / 500;
            if (ms > _milestone && !_replaying) { _milestone = ms; Hud.SetCue(UiText.Format("milestone", _lang, ms * 500), 1.8f); Sfx("yay", .6f); }
            if (_chase != null) { if (_chase.Finished && !_shown) FinishChase(); return; }
            if (_e.Finished && !_shown) { _shown = true; OnCaughtEndless(); }   // second chance or a capture ending (HaraGame.Endings.cs)
        }

        /// The last ten seconds of the run again, replayed from the recorded swipes on the same seed (Core/Daily.cs),
        /// so it is the real run and not a recording of the screen. Nothing is saved or shared.
        void StartReplay()
        {
            var rec = (_origE ?? _e)?.Recording;
            if (rec == null || _replaying) return;
            var end = _origE ?? _e;
            _origE = end; _replay = new GhostRunner(rec); _replayEnd = end.Ticks;
            int start = Mathf.Max(0, _replayEnd - 1200);
            _replay.StepTo(start); _replayTick = start;
            _e = _replay.Director;
            ReleaseAllViews(); if (Street) Street.Clear();
            if (_ghostView) _ghostView.gameObject.SetActive(false);
            Hud.ResultPanel.SetActive(false);
            KidRig.Play("Run"); MomRig.Play("Run");
            _replaying = true; _running = true;
            Hud.CueKey("replay_on", 2f);
        }

        void EndReplay()
        {
            _replaying = false; _running = false;
            _e = _origE;
            KidRig.Play("Stumble"); MomRig.Play("Idle");
            Hud.ResultPanel.SetActive(true);
        }

        /// Play as Mom: the player's runner pose goes to Mom; the kid is the autopilot's run, kept Gap metres ahead.
        void ChasePoses(RunnerSim r, float baseY, float dt)
        {
            Mom.position = new Vector3(r.X, r.Y + baseY, _z);
            float target = (float)_e.Distance + _chase.Gap;
            for (int i = 0; i < 360 && _kidRun.Distance < target; i++) { _kidPilot.Drive(_kidRun); _kidRun.Update(1f / 120f); _kidRun.Events.Clear(); }
            var kr = _kidRun.Runner; var plan = _e.Plan;
            Kid.position = new Vector3(kr.X, kr.Y + plan.VisualHeightAt(_kidRun.Distance), _zBase + (float)_kidRun.Distance);
            Kid.localScale = Vector3.one;
            if (kr.Airborne) KidRig.Play("Jump"); else if (kr.Sliding) KidRig.Play("Slide"); else KidRig.Play("Run");
            KidRig.Tick(dt, _kidRun.Speed, kr.Y, kr.Sliding);
            MomRig.Play(r.Airborne ? (MomRig.Has("Jump") ? "Jump" : "Throw") : r.Sliding ? (MomRig.Has("Slide") ? "Slide" : "Throw") : "Run");
            MomRig.Tick(dt, _e.Speed, r.Y, r.Sliding);
            if (_chase.Seconds > 2.5f && Time.time > _cueHoldUntil) Hud.SetCue(UiText.Format("chase_gap", _lang, Mathf.CeilToInt(_chase.Gap)) + "  ·  " + UiText.Format("chase_left", _lang, Mathf.CeilToInt(_chase.SecondsLeft)), .2f);
            SlipperTick();
        }

        void Animate(RunnerSim r, float v, bool finished, float dt)
        {
            KidLayers();
            if (CastKidPose(r, v, dt)) return;
            if (_e != null && _e.Ride == RideKind.None && StumblePose(dt)) { KidRig.Tick(dt, v, r.Y, r.Sliding); MomRig.Tick(dt, v, 0, false); return; }
            if (_e != null && _e.Ride != RideKind.None && !finished) KidRig.Play("Ride_" + _e.Ride);
            else if (r.Hanging || r.Floating) KidRig.Play("Jump");   // RunnerBody puts his hands up on the line or the strings
            else if (r.Airborne && Time.time < _djUntil) KidRig.Play("DoubleJump");
            else if (r.Airborne) KidRig.Play("Jump");
            else if (r.Sliding) KidRig.Play("Slide");
            else if (!finished) KidRig.Play("Run");
            KidRig.Tick(dt, v, r.Y, r.Sliding);
            MomRig.Tick(dt, v, 0, false);
            if (_bodyAct) _bodyAct.HandsUp = r.Hanging || r.Floating;
            KidBalloons(r);
            if (_bodyAct) _bodyAct.Drive(Mathf.Clamp(RunRules.LaneX(r.Lane) - r.X, -1, 1), r.Airborne, r.Sliding, _e != null && !finished ? _e.Ride : RideKind.None, CamRig && CamRig.ReducedMotion);
        }

        void SyncHazards(List<Hazard> list, float speed, System.Func<Hazard, float> baseY)
        {
            var live = new HashSet<int>();
            foreach (var h in list)
            {
                live.Add(h.Id);
                if (!_views.TryGetValue(h.Id, out var g)) { g = Art.Get(h.Type, HazardProp(h)); _views[h.Id] = g; g.transform.rotation = Quaternion.identity; Art.Skin(g, DistrictLook.QuarterAt(_e != null ? _e.Distance + h.Dist : 0), h.Id); }
                float x = h.AllLanes ? 0 : RunRules.LaneX(h.Lane);
                float y = baseY == null ? 0 : baseY(h);
                if (h.Type == HazType.Pickup || h.Type == HazType.Food) y += h.Height;   // coins up on the car roofs, along a washing line, in the sky
                g.transform.position = new Vector3(x, y, _z + h.Dist);
                bool wide = h.AllLanes && h.Type != HazType.RoofGap;   // the roof gap is built full width
                g.transform.localScale = wide ? new Vector3(3.2f, 1, 1) : Vector3.one;
                if (h.Type != HazType.Throw && BehindMom(g, h.Type, h.Length)) { if (g.activeSelf) g.SetActive(false); continue; }
                if (h.Length > 0) UpperView(h, g);
                if (h.Type == HazType.Pickup) { var s = g.transform.Find("spin"); if (s) s.Rotate(0, 200 * Time.deltaTime, 0, Space.World); if (_life) _life.ShowToken(g, _e != null && _e.ActiveSeason != MomNext.Core.Season.None && MomNext.Core.Seasons.IsToken(h.Id)); if (h.Resolved && h.Dist < 0.5f) g.SetActive(false); }
                if (h.Type == HazType.Power)
                {
                    var s2 = g.transform.Find("spin");
                    if (s2)
                    {
                        s2.Rotate(0, 150 * Time.deltaTime, 0, Space.World); s2.localPosition = new Vector3(0, 1.1f + Mathf.Sin(Time.time * 3 + h.Id) * .15f, 0);
                        var box = s2.Find("box");
                        if (box) { _mpb ??= new MaterialPropertyBlock(); var c = PowerColor(h.Tag); _mpb.SetColor("_BaseColor", c); _mpb.SetColor("_EmissionColor", c * .8f); box.GetComponent<Renderer>().SetPropertyBlock(_mpb); }
                    }
                    if (h.Resolved && h.Dist < 0.5f) g.SetActive(false);
                }
                if (h.Type == HazType.Ride)
                {   // the ride named by the tag waits on the lane, turning slowly; gone once taken
                    foreach (Transform ch in g.transform) { bool want = ch.name == h.Tag; if (ch.name != "contact" && ch.name != "glow" && ch.gameObject.activeSelf != want) ch.gameObject.SetActive(want); }
                    var on = g.transform.Find(h.Tag); if (on) on.localRotation = Quaternion.Euler(0, Mathf.Sin(Time.time + h.Id) * 25f, 0);
                    if (h.Resolved && h.Dist < 0.5f) g.SetActive(false);
                }
                if (h.Type == HazType.Puddle)
                    for (int i = 0; i < 3; i++)
                    {
                        var rp = g.transform.Find("ripple" + i);
                        if (rp) { float u = Mathf.Repeat(Time.time * .8f + i * .33f, 1f); rp.localScale = new Vector3(.15f + u * .5f, .002f, .15f + u * .5f); }
                    }
                if (h.Type == HazType.Melon) { var m = g.transform.Find("melon"); if (m) m.Rotate(-400 * Time.deltaTime, 0, 0, Space.World); }
                if (h.Type == HazType.Throw)
                {
                    var sl = g.transform.Find("slipper");
                    if (sl) { SlipperTrail(sl); if (h.Dist > Mathf.Max(1, h.Warn * speed) * .95f) sl.GetComponent<TrailRenderer>().Clear(); }   // a pooled view starts clean
                    if (sl) { float k = Mathf.Clamp01(1 - h.Dist / Mathf.Max(1, h.Warn * speed)); sl.localPosition = new Vector3(0, .6f + Mathf.Sin(k * Mathf.PI) * 2.5f, -Mathf.Lerp(-8, 0, k)); sl.Rotate(0, 720 * Time.deltaTime, 0, Space.World); }
                    RingView(h, g, speed);   // the landing target closes in as it flies (HaraGame.Rush.cs)
                }
                if (h.Type == HazType.Cat)
                {   // the lane mark is there from the start; the cat itself dashes in over the last 1.2 s
                    var c = g.transform.Find("cat");
                    if (c)
                    {
                        float from = h.Lane == 0 ? -3.6f : 3.6f;
                        float k = Mathf.Clamp01(1 - h.Dist / Mathf.Max(1f, 1.2f * speed));
                        c.localPosition = new Vector3(Mathf.Lerp(from, 0, k), 0, 0);
                        c.localRotation = Quaternion.Euler(0, from < 0 ? 0 : 180, 0);
                    }
                }
                if (h.Type == HazType.Bell)
                {
                    string want = h.Tag == "football" || h.Tag == "splash" ? h.Tag : "door";
                    foreach (var n in new[] { "door", "football", "splash" }) { var c = g.transform.Find(n); if (c && c.gameObject.activeSelf != (n == want)) c.gameObject.SetActive(n == want); }
                    var fb = g.transform.Find("football");
                    if (fb) fb.localPosition = h.Resolved && h.Tag == "football" && h.Dist < 0 ? new Vector3(0, -h.Dist * .3f, -h.Dist * 1.6f) : Vector3.zero;   // kicked down the street
                }
                CastView(h, g, speed);
                MoveView(h, g, speed, x);   // street surprises arrive on the move
                KnockView(h, g);            // a knocked thing flies out of the lane
                RushView(h, g, speed);      // a bounced slipper and the crate it knocks away (HaraGame.Rush.cs)
                PlayView(h, g);             // rims and grow-in, the letter, the auntie, the gas lorry (HaraGame.Play.cs)
                LiveView(h, g);             // the live street's motion (HaraGame.Live.cs)
                var gl = g.transform.Find("glow");
                bool lit = h.Lit || (Weather && Weather.Night);
                if (gl && gl.gameObject.activeSelf != lit) gl.gameObject.SetActive(lit);
            }
            var dead = new List<int>();
            foreach (var kv in _views) if (!live.Contains(kv.Key)) dead.Add(kv.Key);
            foreach (var id in dead) Drop(id);
        }

        void Drop(int id)
        {
            var g = _views[id]; _views.Remove(id);
            ForgetView(id);
            g.transform.rotation = Quaternion.identity; g.transform.localScale = Vector3.one;
            Art.Release(g.name, g);
        }

        void ReleaseAllViews()
        {
            foreach (var id in new List<int>(_views.Keys)) Drop(id);
        }

        string CueText(string arabic)
        {
            if (_lang == Lang.Ar || _d == null) return arabic;
            foreach (var b in _d.Data.Beats) if (b.Cue == arabic) return UiText.Get("cue_" + b.Id, _lang);
            return arabic;
        }

        void OnEvent(string e)
        {
            int c = e.IndexOf(':'); string k = c < 0 ? e : e.Substring(0, c), arg = c < 0 ? "" : e.Substring(c + 1);
            switch (k)
            {
                case "prompt": Hud.SetCue(CueText(_d.Data.Get(arg).Cue), 2.2f); Sfx("warn", .4f); break;
                case "success": Sfx("yay", .7f); break;
                case "retry": Sfx("thump", .6f); break;
                case "tutorial_complete": PlayerPrefs.SetInt(TutorialKey, 1); PlayerPrefs.Save(); break;
                case "cue": if (arg.Length > 0) Hud.SetCue(CueText(arg), 2.5f); break;
                case "coin": Sfx("pick", .5f); if (Fx) Fx.Coin(Kid.position); break;
                case "hit": Sfx("hit", .9f); Haptics.Buzz(); CamRig.Shake(.6f); KidRig.Play("Stumble"); if (Fx) Fx.Hit(Kid.position, CurrentSpeed); break;
                case "bell": Sfx("ring", .9f); break;
                case "car_bump": Sfx("thump", .7f); Haptics.Buzz(); CamRig.Shake(.25f); break;   // knocked off a parked car's bumper into the next lane
                case "hang": Sfx("swipe", .6f); break;
                case "balloon": Sfx("yay", .6f); break;
                case "balloon_end": Sfx("pick", .4f); break;
                case "throw_warning": Sfx("warn", .8f); MomArmThrow(); if (!(_momPose && _momPose.Live)) MomRig.Play("Throw"); break;
                case "perfect_dodge": Sfx("near", .7f); if (_look) _look.Taunt(); break;   // a cheeky look back after the slipper misses
                case "voice": Voice(arg); break;
                case "route": Hud.CueKey(arg == "stairs" ? "route_stairs" : "route_market", 1.6f); break;
                case "route_bonus": Sfx("yay", .8f); break;
                case "beat":
                    if (arg == "merge") { Mom.position = new Vector3(2.2f, 0, _z + 6); }
                    if (arg == "grandma" && Grandma) Grandma.position = new Vector3(0, 0, _z + 18);
                    break;
                case "caught": Sfx("lose", 1f); break;
            }
        }

        int _busRoofs, _springs;   // the first two of each get a word on screen, then only the sound

        void OnEndlessEvent(string e)
        {
            int c = e.IndexOf(':'); string k = c < 0 ? e : e.Substring(0, c), arg = c < 0 ? "" : e.Substring(c + 1);
            if (BribeOnEvent(e, k, arg)) return;   // round v5: the ka'ek for Mom (HaraGame.Bribe.cs)
            if (StageOnEvent(k, arg)) return;
            if (RushOnEvent(k, arg)) return;   // close calls, the slipper smash and the two chains' popups (HaraGame.Rush.cs)
            if (MovesOnEvent(k, arg)) return;   // the kid's new verbs (HaraGame.Moves.cs)
            if (ChaseOnEvent(e, k, arg)) return;   // round v4: Mom and the chase (HaraGame.Chase.cs)
            if (HeroOnEvent(k, arg)) return;   // round v4: the hero's button power and the pet's warnings (HaraGame.Heroes.cs)
            if (PlayOnEvent(e, k, arg)) return;   // the play study's shouts, chains, Teta, aunties and worlds (HaraGame.Play.cs)
            if (LiveOnEvent(e, k, arg)) return;   // the live street's warnings, districts and alleys (HaraGame.Live.cs)
            if (CastOnEvent(e, k, arg)) return;
            switch (k)
            {
                case "season_token": Sfx("pick", .8f); if (Fx) Fx.Coin(Kid.position + Vector3.up * .4f); if (_seasonDef != null && ++_seasonTokensShown % 5 == 0) Hud.SetCue(UiText.Format("season_run_tokens", _lang, _seasonTokensShown + " " + UiText.Get("token_" + _seasonDef.Token, _lang)), 1.2f); break;
                case "coin": Sfx("pick", .5f); if (Fx) Fx.Coin(Kid.position); break;
                case "letter": Sfx("yay", .8f); OnLetter(); break;   // the golden letter of the word hunt (EndlessDirector.Play.cs)
                case "hit":
                    Sfx("hit", .9f); Haptics.Buzz(); CamRig.Shake(.6f); KidRig.Play("Stumble"); if (Fx) Fx.Hit(Kid.position, CurrentSpeed);
                    HitStop(.08f); CamRig.Kick(new Vector3(_e.Runner.X > 0 ? -.22f : .22f, -.1f, -.35f));   // a frozen beat, then the picture is punched back
                    break;
                case "throw_warning": Sfx("warn", .8f); MomArmThrow(); if (!(_momPose && _momPose.Live)) MomRig.Play("Throw"); break;
                case "perfect_dodge": Sfx("near", .7f); if (_look) _look.Taunt(); HitStop(.05f); break;   // a cheeky look back after the slipper misses
                case "meter_full": Hud.CueKey("meter_full", 2f); Sfx("ring", .8f); Haptics.Buzz(); break;
                case "meter_chat":
                    Hud.CueKey("meter_chat_cue", 2.2f); Sfx("ring", 1f); if (MomRig) MomRig.Play("Idle"); if (Fx) Fx.Land(Mom.position, Mom.position.y);
                    SayAs("who_mom", UiText.Get("who_mom", _lang), UiText.Get("meter_chat_mom", _lang)); break;
                case "rage_end": break;
                case "roof": Sfx("yay", .45f); if (Fx) Fx.Land(Kid.position, Kid.position.y); break;
                case "bus_roof": Sfx("yay", .6f); Haptics.Buzz(); if (Fx) Fx.Land(Kid.position, Kid.position.y); if (++_busRoofs <= 2) Hud.CueKey("bus_roof", 1.2f); break;
                case "minibus_horn": MinibusHorn(arg); break;   // runner study v3: an oncoming minibus (HaraGame.Upper.cs)
                case "spring": Sfx("swipe", .9f); Sfx("yay", .5f); Haptics.Buzz(); CamRig.Kick(new Vector3(0, .25f, -.2f)); if (Fx) Fx.Land(Kid.position, 0); if (++_springs <= 2) Hud.CueKey("spring_cue", 1.1f); break;
                case "near_miss": Hud.CueKey("near_miss", 1f); Sfx("near", .6f); break;
                case "grace_pass": Hud.SetCue(EndingText.Get("close_call", _lang, Girl), .8f); Sfx("near", .5f); break;   // a hazard passed through during the revive's grace
                case "excuse":
                    SayAs("who_boy", UiText.Get(Girl ? "who_girl" : "who_boy", _lang), UiText.Get("excuse_used", _lang));
                    KidRig.Play("Tease"); MomRig.Play("Idle"); Sfx("yay", .6f); break;
                case "excuse_end": MomRig.Play("Run"); break;
                case "hero_shield": Hud.CueKey("hero_shield", 1.6f); Sfx("near", .9f); CamRig.Shake(.25f); if (Fx) Fx.Land(Kid.position, Kid.position.y); break;
                case "hero_dry": Hud.CueKey("hero_dry", 1.4f); Sfx("near", .5f); break;
                case "slip": Hud.CueKey("slip", 1.4f); Sfx("hit", .7f); CamRig.Shake(.3f); KidRig.Play("Fall"); break;
                case "stumble": OnKnock(); break;
                case "move_warning": OnSurpriseWarning(arg); break;
                case "double_jump": _djUntil = Time.time + .6f; KidRig.Play("DoubleJump"); Sfx("jump", .7f); Hud.CueKey("double_jump", .8f); break;
                case "ride": Hud.SetCue(UiText.Format("ride_on", _lang, UiText.Get("ride_" + arg, _lang)), 1.6f); Sfx("yay", .7f); break;
                case "ride_crash": Hud.SetCue(UiText.Format("ride_crash", _lang, UiText.Get("ride_" + arg, _lang)), 1.6f); Sfx("hit", .8f); KidRig.Play("Ride_Crash"); break;
                case "ride_end": break;
                case "section": { var key = UiText.ForSection(e); if (key != null) Hud.CueKey(key, 2.2f); break; }
                case "event": { var key = UiText.ForEvent(e); if (key != null) Hud.CueKey(key, 2.6f); Sfx(EventSfx(arg), .7f); if (_cast && _chase == null && !_replaying) _cast.Event(arg, _z, _e.Plan.VisualHeightAt(_e.Distance)); break; }
                case "shortcut_bonus": Hud.CueKey("shortcut_bonus", 1.6f); Sfx("yay", .8f); break;
                case "power": Hud.CueKey("power_" + arg, 2.2f); Sfx("yay", .8f); if (Fx) Fx.Coin(Kid.position); break;
                case "power_block" when arg == "Grandma":
                    _grandmaBlockUntil = Time.time + .9f; Hud.CueKey("grandma_block", 1.4f); Sfx("near", .8f); if (MomRig) MomRig.Play("Stumble");
                    if (Fx && Grandma) Fx.Land(Grandma.position, Grandma.position.y); break;
                case "power_block": Hud.CueKey("power_block", 1.2f); Sfx("near", .8f); if (Fx) Fx.Land(Kid.position, Kid.position.y); break;
                case "power_pass": Sfx("near", .5f); break;
                case "mischief": Hud.CueKey("mischief_" + arg, 1.6f); Sfx(arg == "doorbell" ? "ring" : arg == "splash" ? "crunch" : "thump", .8f); if (Fx) Fx.Coin(Kid.position); break;
                case "boil_over": Hud.CueKey("rage_cue", 2f); Sfx("warn", 1f); CamRig.Shake(.3f); Haptics.Buzz(); MomRig.Play("Throw"); break;   // she speeds up for three seconds
                case "storm_start": Sfx("warn", 1f); CamRig.Shake(.35f); MomRig.Play("Throw"); break;
                case "storm_survived": Hud.CueKey("storm_survived", 2.4f); Sfx("yay", 1f); if (Fx) { Fx.Coin(Kid.position); Fx.Coin(Kid.position + Vector3.up * .4f); } break;
                case "storm_over": Hud.CueKey("storm_over", 1.8f); break;
                case "stage":
                    {
                        int n = int.Parse(arg, System.Globalization.CultureInfo.InvariantCulture);
                        Hud.SetCue(UiText.Format("stage_reached", _lang, n + 1, UiText.Get("district_" + (n % Districts.Count), _lang), EndlessDirector.StageCoins(n)), 2.6f);
                        Sfx("yay", .9f); if (Fx) Fx.Coin(Kid.position); CamRig.Shake(.12f);
                        break;
                    }
                case "endless_start": if (arg == "story") Hud.CueKey("story_done", 3f); break;
                case "caught": Sfx("lose", 1f); break;
            }
        }

        Districts _districts;
        bool _trialModel;   // the runner wears a hero tried for one run (RunBoost)

        static Color PowerColor(string kind)
        {
            switch (kind)
            {
                case "Grandma": return new Color(.62f, .45f, .85f);
                case "Phone": return new Color(.25f, .75f, .95f);
                case "Shawarma": return new Color(.95f, .6f, .2f);
                case "Carpet": return new Color(.85f, .2f, .5f);
                case "Backpack": return new Color(.25f, .8f, .4f);
                case "Soap": return new Color(.6f, .95f, 1f);
                case "Cat": return new Color(1f, .85f, .3f);
                case "Spring": return new Color(.4f, 1f, .45f);
                case "EidBalloon": return new Color(1f, .45f, .75f);   // rush5: the Eid balloons' pink box
            }
            return Color.white;
        }

        static string EventSfx(string arg)
        {
            if (arg.StartsWith("dad")) return "dad";
            switch (arg)
            {
                case "wedding": return "yay";
                case "school": return "ring";
                case "cat": return "near";
                case "blackout": return "thump";
                case "fruit": return "crunch";
                case "aunt": case "uncle": return "warn";
            }
            return "";
        }

        void Voice(string ev)
        {
            var line = _voices.ForEvent(ev);
            if (line == null) return;
            var whoKey = line.Speaker == "Mom" ? "who_mom" : line.Speaker == "Grandma" ? "who_grandma" : Girl ? "who_girl" : "who_boy";
            var who = UiText.Get(whoKey, _lang);
            var text = _lang == Lang.Ar ? line.Ar
                : _lang != Lang.En && UiText.Has("voice_" + line.Id, _lang) ? UiText.Get("voice_" + line.Id, _lang)
                : !string.IsNullOrEmpty(line.En) ? line.En : line.Ar;
            SayAs(whoKey, who, text);
            var clip = Resources.Load<AudioClip>("Voices/" + line.Id);   // recorded with consent; until then the bubble alone
            if (clip) _voice.PlayOneShot(clip);
        }

        void Sfx(string name, float vol)
        {
            if (string.IsNullOrEmpty(name)) return;
            var c = Resources.Load<AudioClip>("Audio/sfx/" + name);
            if (c) _sfx.PlayOneShot(c, vol);
        }

        /// The comic ending of the story chapter when the kid gets away: the camera runs ahead and turns round, the kid
        /// looks back laughing while Mom stops for breath far behind, then the run carries on as endless. About 2.2 s; a tap skips it.
        System.Collections.IEnumerator EscapeScene(System.Action then)
        {
            _cine = true; _running = false;
            var cam = CamRig.transform;
            Vector3 camFrom = cam.position; Quaternion camRotFrom = cam.rotation;
            Vector3 kidFrom = Kid.position, momFrom = Mom.position;
            KidRig.Play("LookBackLaugh"); MomRig.Play("Idle");
            Hud.CueKey("escape_chapter", 2.2f); Sfx("yay", .9f);
            float t = 0;
            while (t < 2.2f)
            {
                t += Time.deltaTime;
                var kid = kidFrom + Vector3.forward * (t * 2.2f);           // still jogging away
                Kid.position = kid;
                Mom.position = Vector3.Lerp(momFrom, momFrom + Vector3.forward * 1.5f, Mathf.Clamp01(t / .8f));
                float c = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / 1.2f));
                var camTo = kid + new Vector3(1.8f, 1.7f, 4.6f);
                cam.position = Vector3.Lerp(camFrom, camTo, c);
                cam.rotation = Quaternion.Slerp(camRotFrom, Quaternion.LookRotation(kid + Vector3.up * 1.1f - cam.position), c);
                KidRig.Tick(Time.deltaTime, 0, 0, false); MomRig.Tick(Time.deltaTime, 0, 0, false);
                if (t > .5f && (Input.touchCount > 0 || Input.GetMouseButtonDown(0))) break;
                yield return null;
            }
            Kid.position = kidFrom; Mom.position = momFrom;   // the run picks up from where the story ended
            _cine = false;
            then();
        }

        void Finish()
        {
            _shown = true; _running = false;
            int best = Mathf.Max(PlayerPrefs.GetInt(BestKey, 0), _d.Score);
            PlayerPrefs.SetInt(BestKey, best); PlayerPrefs.Save();
            KidRig.Play(_d.Caught ? "Stumble" : "LookBackLaugh"); MomRig.Play("Idle");
            Hud.ShowResult(_d.Caught, _d.Score, best, _d.LossCause, _d.PrankCause);
            Debug.Log("[MomNext] result " + string.Join("\n", _d.Log));
        }

        static Material _trailMat;
        /// A soft turquoise streak behind a flying slipper, so the throw reads at a glance (V5 item 12).
        static void SlipperTrail(Transform sl)
        {
            if (sl.GetComponent<TrailRenderer>()) return;
            var tr = sl.gameObject.AddComponent<TrailRenderer>();
            if (_trailMat == null) { _trailMat = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default")); var c = new Color(.55f, 1f, .95f, .55f); _trailMat.color = c; if (_trailMat.HasProperty("_BaseColor")) _trailMat.SetColor("_BaseColor", c); }
            tr.sharedMaterial = _trailMat; tr.time = .22f; tr.startWidth = .16f; tr.endWidth = 0; tr.minVertexDistance = .08f;
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; tr.numCapVertices = 2;
        }

        /// The season's goals after a run: tokens this run, total, metres; the reward is paid once, when all three are met.
        void SeasonResult()
        {
            if (_life) _life.EndRun();
            if (_seasonDef == null || _e == null || _chase != null) return;
            var now = System.DateTime.Now; var key = MomNext.Core.Seasons.SaveKey(_e.ActiveSeason, now);
            var sp = MomNext.Core.SeasonProgress.Parse(PlayerPrefs.GetString(key, ""));
            int got = _e.SeasonTokens * (Monetize.SeasonPass ? 2 : 1);   // the season pass doubles every run's tokens
            int newly = sp.AddRun(_seasonDef, got, _e.DistanceMetres);
            var tok = UiText.Get("token_" + _seasonDef.Token, _lang);
            Hud.AppendResult(UiText.Format("season_title", _lang, UiText.Get(_seasonDef.Key, _lang)) + " · " + UiText.Format("season_run_tokens", _lang, got + " " + tok) + (Monetize.SeasonPass ? " ×2" : ""));
            for (int i = 0; i < newly; i++) Hud.AppendResult(UiText.Get("season_goal_done", _lang));
            if (sp.CanClaim(_seasonDef))
            {
                sp.Claimed = true; Wallet.AddCoins(_seasonDef.RewardCoins); HeroStore.AddGems(_seasonDef.RewardGems);
                Hud.AppendResult(UiText.Get("season_claimed", _lang) + " · " + UiText.Format("season_reward", _lang, _seasonDef.RewardCoins, _seasonDef.RewardGems));
            }
            else if (!sp.Claimed) Hud.AppendResult(UiText.Format("season_goal_total", _lang, sp.Tokens + "/" + _seasonDef.TokenGoalTotal, tok));
            PlayerPrefs.SetString(key, sp.Serialize()); PlayerPrefs.Save();
        }

        void FinishEndless()
        {
            _shown = true; _running = false;
            CreditRun(true);
            int levelBonus = _chase == null ? _e.PayLevelBonus() : 0;
            int levelBefore = Bedroom && Bedroom.Book != null ? Bedroom.Book.Level : 0;
            bool newBest = _progress.Record(_e.DistanceMetres, _e.Coins);
            if (_chase == null) CountGoals(RunTally.From(_e));   // the daily and weekly goals count every run (HaraGame.Campaign.cs)
            if (_stageHud) _stageHud.Hide();
            PlayerPrefs.SetString(EndlessKey, _progress.Serialize());
            PlayerPrefs.SetInt(BestKey, Mathf.Max(PlayerPrefs.GetInt(BestKey, 0), _e.Score));
            PlayerPrefs.Save();
            if (Weather) Weather.Tick(10f, false, false);   // full light for the result screen
            KidRig.Play("Stumble"); MomRig.Play("Idle");
            Hud.ShowEndlessResult(_e.Score, _e.DistanceMetres, _progress.BestDistance, newBest, _e.Coins, _progress.BankedCoins, _e.LossCause);
            if (Hud.Replay) Hud.Replay.gameObject.SetActive(_e.Recording != null && _e.Recording.At.Count > 0);
            if (levelBonus > 0) Hud.AppendResult(UiText.Format("level_bonus", _lang, levelBonus));
            if (Bedroom)
            {
                var met = Bedroom.ApplyRun(RunStats.From(_e));
                foreach (var m in met) Hud.AppendResult(string.Format(UiText.Get("mission_met", _lang), UiText.Format(m.Key, _lang, m.Target), m.Reward));
                if (met.Count > 0) { HeroStore.AddGems(met.Count * HeroStore.GemsPerMission); Hud.AppendResult(UiText.Format("mission_gems", _lang, met.Count * HeroStore.GemsPerMission)); }
                var book = Bedroom.Book;
                if (book != null && _chase == null)
                {
                    if (book.Level > levelBefore) Hud.AppendResult(UiText.Format("mission_level_up", _lang, book.Level));
                    Hud.AppendResult(UiText.Format("mission_level", _lang, book.Level, Mathf.RoundToInt(MissionBook.BonusFor(book.Level) * 100)) + " · " + UiText.Format("mission_level_next", _lang, book.ToNextLevel));
                }
            }
            {   // Street Legends: each neighbour passed for the first time this week pays once
                var lad = WeeklyLadder.Parse(PlayerPrefs.GetString(WeeklyLadder.Key, ""));
                var won = lad.ApplyChecked(_e.DistanceMetres, _e.Ticks, _e.Speed, WeeklyLadder.ThisWeek());   // an impossible distance for its clock earns nothing (Core/WeeklyLadder.cs)
                PlayerPrefs.SetString(WeeklyLadder.Key, lad.Serialize()); PlayerPrefs.Save();
                foreach (var r in won) { Wallet.AddCoins(r.Coins); Hud.AppendResult(UiText.Format("ladder_beat", _lang, UiText.Get(r.NameKey, _lang), r.Coins)); }
                if (won.Count > 0) Hud.AppendResult(UiText.Format("ladder_rank", _lang, lad.Rank, WeeklyLadder.Count + 1));
            }
            SeasonResult();
            ProgressAfterRun(false, false);   // HaraGame.Progress.cs: family missions, sweets, the mood wheel, challenges
            AlbumAfterRun(false);             // HaraGame.Album.cs: stickers, failure trophies, the word hunt, the hara
            MetaAfterRun(false, false);       // HaraGame.Meta.cs: streak, pass, event, big challenge, league, story step, boxes
            ShardsAfterRun();                 // HaraGame.Shards.cs: the run's basil-pot shards, Teta's glued pot and its street floor
            Hud.AppendResult(HeroStore.Book.NextUnlockLine(_lang));
            if (_unlocked.Count > 0 && _heroes) _heroes.Celebrate(new List<string>(_unlocked), _lang);
            if (_heroHud) _heroHud.Hide();
            if (_e.Recording != null)
            {
                var rec = _e.Recording; rec.Distance = _e.DistanceMetres; rec.Ticks = _e.Ticks;
                var old = GhostRecord.Parse(PlayerPrefs.GetString(GhostKey + _runSeed, ""));
                if (_seededRun && (old == null || rec.Distance > old.Distance)) { PlayerPrefs.SetString(GhostKey + _runSeed, rec.Serialize()); PlayerPrefs.Save(); }
                if (_daily)
                {
                    int best = Mathf.Max(PlayerPrefs.GetInt(DailyBestKey + _runSeed, 0), _e.DistanceMetres);
                    PlayerPrefs.SetInt(DailyBestKey + _runSeed, best); PlayerPrefs.Save();
                    Hud.AppendResult(UiText.Format("daily_best", _lang, best));
                }
                Hud.AppendResult(UiText.Format("challenge_code", _lang, ChallengeCode.Encode(_runSeed)));
            }
            int from = Mathf.Max(0, _e.Log.Count - 200);
            Debug.Log("[MomNext] endless result " + _e.Digest() + "\n" + string.Join("\n", _e.Log.GetRange(from, _e.Log.Count - from)));
        }

        float CurrentSpeed => _e != null ? _e.Speed : _d != null ? _d.Speed : 0;

        /// For automated captures: the directors, read-only.
        public HaraDirector Director => _d;
        public EndlessDirector Endless => _e;
        public void BeginForCapture(bool skip) => Begin(skip);
        public void BeginEndlessForCapture() => BeginEndless();
        public MenuHub MenuForCapture => _menu;
        public void StageForCapture(int id) => BeginStage(id, false, null);
        public HeroSelectView HeroesForCapture() { if (_heroes == null) return null; Hud.StartPanel.SetActive(false); _heroes.Show(true, _lang); return _heroes; }
    }
}
