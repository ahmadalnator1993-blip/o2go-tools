using System.Collections.Generic;
using MomNext.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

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
        float _z, _zBase, _carpetLift; bool _running, _shown, _momOnPhone, _cine; int _milestone;
        Lang _lang;
        static bool _retryEndless, _retryMom;
        GhostRunner _replay; EndlessDirector _origE; float _replayTick; int _replayEnd; bool _replaying;
        MomChase _chase; EndlessDirector _kidRun; Autopilot _kidPilot; const string ChaseBestKey = "momnext_chase_best";   // one-tap retry goes straight back into endless
        /// Set by the CI capture (and later the menu's attract mode). A person's swipe always wins over it.
        public Autopilot Pilot;

        const string BestKey = "momnext_best", TutorialKey = "momnext_tutorial", LangKey = "momnext_lang", EndlessKey = "momnext_endless_v1";

        public GameObject[] HeroModels;
        public GameObject Picker;
        public UnityEngine.UI.Button OpenPicker, PreviousHero, NextHero, EquipHero, WatchHero, ClosePicker, BackToMenu;
        public UnityEngine.UI.Text HeroInfo;
        const string HeroKey = "momnext_cast_v3";
        HeroSave _cast = new HeroSave();
        int _choice, _visible = -1;
        bool _confirm, _watching;
        Hero ActiveHero => (Hero)_cast.selected;
        bool Arabic => _lang == Lang.Ar;

        public UnityEngine.UI.Text WalletText,MenuBest,HeroName,HeroIndex,HeroAbility;
        public UnityEngine.UI.Button CodeSwitch;
        public UnityEngine.UI.Image UnlockMeter;
        bool _codeOpen;
        void RefreshHome(){
            if(!WalletText)return;
            WalletText.text=_progress.BankedCoins.ToString();
            ArabicLabel.Set(MenuBest,UiText.Format("best_distance",_lang,_progress.BestDistance));
            BtnLabel(CodeSwitch,_codeOpen?"×":L("duel"));
            bool skip=PlayerPrefs.GetInt(TutorialKey,0)==1;
            Hud.SkipButton.SetActive(skip&&!_codeOpen);
            Hud.Code.gameObject.SetActive(_codeOpen);
            var r=CodeSwitch.GetComponent<RectTransform>();
            r.anchorMin=new Vector2(_codeOpen?.789f:skip?.51f:.19f,.337f);
            r.anchorMax=new Vector2(skip||_codeOpen?.934f:.81f,.419f);
            r.offsetMin=r.offsetMax=Vector2.zero;
        }
        void ToggleCode(){
            _codeOpen=!_codeOpen;RefreshHome();
            if(_codeOpen)Hud.Code.ActivateInputField();
            else Hud.Code.text="";
        }
        void PulseMenu(){
            if(CamRig.ReducedMotion){Hud.Start.transform.localScale=Vector3.one;return;}
            if(Hud.StartPanel.activeSelf && !startPress.Held){
                float pulse=Mathf.Max(0,Mathf.Sin(Time.unscaledTime*2.75f));
                Hud.Start.transform.localScale=Vector3.one*(1+.024f*pulse*pulse);
            }
        }
        void SaveCast()
        {
            PlayerPrefs.SetString(HeroKey, JsonUtility.ToJson(_cast));
            PlayerPrefs.SetString(EndlessKey, _progress.Serialize());
            SaveSnapshot();
        }
        void InitCast()
        {
            if (!Picker) return;
            if (PlayerPrefs.HasKey(HeroKey)) {
                try { _cast = JsonUtility.FromJson<HeroSave>(PlayerPrefs.GetString(HeroKey)) ?? new HeroSave(); }
                catch (System.ArgumentException) { _cast = new HeroSave(); }
            }
            if (_cast.views == null || _cast.views.Length != 16) _cast.views = new int[16];
            _cast.Record(0);
            if (!_cast.Has(_cast.selected)) _cast.selected=0;
            DisplayHero(_cast.selected);
            Picker.SetActive(false);
            OpenPicker.onClick.AddListener(()=>{ Hud.StartPanel.SetActive(false); Picker.SetActive(true); Browse(_cast.selected); });
            ClosePicker.onClick.AddListener(CloseCast);
            PreviousHero.onClick.AddListener(()=>Browse(_choice+15));
            NextHero.onClick.AddListener(()=>Browse(_choice+1));
            EquipHero.onClick.AddListener(()=>{
                if (!_cast.Has(_choice)) {
                    if (!_confirm) { _confirm=true; RefreshCast(); return; }
                    if (!_cast.Buy(_choice,ref _progress.BankedCoins)) return;
                }
                _cast.selected=_choice; SaveCast(); CloseCast();
            });
            WatchHero.onClick.AddListener(()=>{ int hero=_choice;
                if(!_watching&&!_cast.Has(hero))RequestVideo(Placement.HeroStep,()=>{
                    _cast.CreditRewardedView(hero);SaveCast();
                }); });
            BackToMenu.onClick.AddListener(()=>ReloadStage(stage!=null?-1:0));
            CastLabels();
        }
        void CastLabels()
        {
            if(!Picker)return;
            RefreshHome();
            BtnLabel(OpenPicker, L("heroes"));
            BtnLabel(BackToMenu, L("menu"));
            BtnLabel(ClosePicker, L("room_back"));
        }
        void DisplayHero(int i)
        {
            if (_visible==i) return;
            if (_roomKid) Destroy(_roomKid.gameObject);
            _roomKid=null;
            for(int j=0;j<HeroModels.Length;j++)HeroModels[j].SetActive(i==j);
            KidRig.Anim=HeroModels[i].GetComponentInChildren<Animator>();
            BindActing(i);KidRig.Play("Idle");Wear();
            var bag=Kid.GetComponent<ClubGear>();if(bag)bag.Change(Wardrobe.All[0]);
            Girl=i>=8; _visible=i;
            if(Bedroom && Bedroom.Clothes!=null) OutfitPaint.Apply(Kid,Bedroom.Clothes.Current);
        }
        void Browse(int index) { _choice=index%16; _confirm=false; DisplayHero(_choice); RefreshCast(); }
        void CloseCast() {
            _watching=false; DisplayHero(_cast.selected); Picker.SetActive(false); Hud.StartPanel.SetActive(true);RefreshHome();
        }
        static void BtnLabel(UnityEngine.UI.Button b,string value) {
            ArabicLabel.Set(b.GetComponentInChildren<UnityEngine.UI.Text>(true),value);
        }
        void RefreshCast()
        {
            StoreButton();
            int i=_choice, t=i%8;
            bool own=_cast.Has(i);
            string name=Heroes.DisplayName((Hero)i, Arabic);
            string desc=L("perk_"+i);
            string status=own?L("open"):string.Format(L("metres"),_cast.metres,Heroes.Metres[t]);
            ArabicLabel.Set(HeroName,name);
            HeroIndex.text=(i+1)+" / 16   Lv "+passport.HeroLevel(i);
            ArabicLabel.Set(HeroAbility,desc);
            UnlockMeter.color=own?new Color(.18f,.97f,.82f):new Color(1,.79f,.13f);
            UnlockMeter.fillAmount=own?1f:Mathf.Clamp01((float)_cast.metres/Mathf.Max(1,Heroes.Metres[t]));
            ArabicLabel.Set(HeroInfo,status+"   "+UiText.Format("room_coins",_lang,_progress.BankedCoins)+"\n"+L("free_perk"));
            EquipHero.interactable=!_watching && (own || _progress.BankedCoins>=Heroes.Cost[t]);
            BtnLabel(EquipHero,own?L("equip"):UiText.Format(_confirm?"confirm":"outfit_buy",_lang,Heroes.Cost[t]));
            bool canWatch=!own&&Available(Placement.HeroStep);
            WatchHero.gameObject.SetActive(canWatch);
            Box(ClosePicker,.05f,.045f,canWatch?.24f:.90f,.199f);
            BtnLabel(WatchHero,OfferText(L("hero_video")+" "+_cast.views[i]+"/"+Heroes.Ads[t]));
            PreviousHero.interactable=NextHero.interactable=WatchHero.interactable=!_watching;
        }
        void Start()
        {
            Application.targetFrameRate = QualityTiers.Tier==0?30:60;
            Screen.orientation = ScreenOrientation.Portrait;
            AudioListener.volume=PlayerPrefs.GetInt(SoundKey,1)==0?0:1;
            _voices = VoiceTable.FromCsv(VoicesCsv.text);
            RecoverData();_progress = EndlessProgress.Parse(PlayerPrefs.GetString(EndlessKey, ""));
            _sfx = gameObject.AddComponent<AudioSource>();
            _voice = gameObject.AddComponent<AudioSource>();
            _music = gameObject.AddComponent<AudioSource>(); _music.loop = true; _music.volume = .45f;
            _music.clip = Resources.Load<AudioClip>("Audio/menu-music"); _music.Play();
            _runAudio = gameObject.AddComponent<RunAudio>(); _runAudio.Music = _music;
            DecorFade.Runner = Kid; DecorFade.Cam = CamRig.GetComponent<Camera>();
            if (Weather) Weather.Runner = Kid;
            _lang = UiText.Language(PlayerPrefs.GetInt(LangKey, 0));
            Hud.SetLang(_lang); CastLabels();
            Hud.ResultPanel.SetActive(false);
            Hud.StartPanel.SetActive(true); Hud.PlayHud(false);
            Hud.SkipButton.SetActive(PlayerPrefs.GetInt(TutorialKey, 0) == 1);
            SetupMap();
            Hud.Skip.onClick.AddListener(() => Begin(true));
            if (Hud.Endless) Hud.Endless.onClick.AddListener(BeginEndless);
            BindControls();SetupMenus();SetupWelcome();
            if (Hud.Daily) Hud.Daily.onClick.AddListener(BeginDaily);
            if (Hud.AsMom) Hud.AsMom.onClick.AddListener(BeginAsMom);
            if (Hud.Replay) { Hud.Replay.onClick.AddListener(StartReplay); Hud.Replay.gameObject.SetActive(false); }
            if (Bedroom)
            {
                Bedroom.Init(_progress, p => { PlayerPrefs.SetString(EndlessKey, p.Serialize()); SaveSnapshot(); });
                if (Hud.Room) Hud.Room.onClick.AddListener(() => OpenRoom(true));
                Bedroom.Back.onClick.AddListener(() => OpenRoom(false));
                Bedroom.OnOutfit = o => OutfitPaint.Apply(Kid, o);
                if (Bedroom.Clothes != null) OutfitPaint.Apply(Kid, Bedroom.Clothes.Current);
            }
            if (Hud.Quality && Tiers) Hud.Quality.onClick.AddListener(() => { Tiers.Cycle(); Hud.SetQuality(QualityTiers.Tier); });
            Hud.SetQuality(QualityTiers.Tier);
            Hud.Retry.onClick.AddListener(() => { if(stage!=null){ReloadStage(stage.Id);return;} if(_e!=null)replaySprint=_e.Mode; _retryMom = _chase != null; _retryEndless = _e != null && !_daily && _chase == null; _retryDaily = _e != null && _daily; SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); });
            InitCast(); SetupTour(); SetupStore(); SetupArcade(); SetupLines(); SetupShowroom(); ThemeMenus();
            if(MomRig.Anim){
                toss=MomRig.Anim.gameObject.AddComponent<SlipperChase>();
                toss.Setup(Mom,Kid,Art);
                if(!toss.Ready){Debug.LogError("[Chase] missing hand");Destroy(toss);toss=null;}
            }
             Wear(); KidRig.Play("Idle"); MomRig.Play("Idle");
            if(resumeMap!=0){int id=resumeMap;resumeMap=0;if(id<0)OpenMap();else StartMap(id);}
            else if(replaySprint!=Sprint.Free){var modeToPlay=replaySprint;replaySprint=Sprint.Free;_retryEndless=false;Race(modeToPlay);}
            else if (_retryEndless) { _retryEndless = false; BeginEndless(); }
            else if (_retryDaily) { _retryDaily = false; BeginDaily(); }
            else if (_retryMom) { _retryMom = false; BeginAsMom(); }
        }

        /// On the menu the camera stands in front of the kid, so the kid (and Mom behind, in the doorway of the street) sits
        /// in the free band between the title and the buttons instead of behind the start button.
        void MenuCamera(float dt)
        {
            if(acting)acting.Reduced=CamRig.ReducedMotion;
            var cam = CamRig.transform;
            var k = Kid.position;
            // Keep the raised slipper inside the portrait frame and below the title.
            bool solo=Picker.activeSelf;
            if(acting)acting.HomePose=!solo&&Hud.StartPanel.activeSelf;
            float aspect=Screen.width/(float)Mathf.Max(Screen.height,1);
            float fit=Mathf.Max(1f,.45f/Mathf.Max(.2f,aspect));
            Mom.position=k+(solo?new Vector3(9f,0,-2f):new Vector3(.92f,0,-1.68f));
            float sway=CamRig.ReducedMotion?0:Mathf.Sin(Time.time*.35f)*.12f;
            var want=k+(solo?new Vector3(.72f+sway,1.32f,3.32f-zoom)
                            :new Vector3(.46f+sway,.72f,4.04f*fit));
            var focus=k+(solo?new Vector3(0,.29f,0):new Vector3(.32f,.61f,0));
            float blend=1f-Mathf.Exp(-dt*6f);
            cam.position=Vector3.Lerp(cam.position,want,blend);
            cam.rotation=Quaternion.Slerp(cam.rotation,Quaternion.LookRotation(focus-cam.position),blend);
            KidRig.Tick(dt,0,0,false); MomRig.Tick(dt,0,0,false);
        }

        void OpenRoom(bool open)
        {
            if (open && _roomKid == null)
            {   // a copy of the kid stands in the room to try outfits on
                var c = Instantiate(Kid.gameObject, Bedroom.transform); c.name = "RoomKid";
                foreach(var copy in c.GetComponentsInChildren<BagAnchor>(true)){copy.gameObject.SetActive(false);Destroy(copy.gameObject);}
                foreach(var cape in c.GetComponentsInChildren<CapeFollow>(true)){cape.Fabric=null;cape.Trim=null;Destroy(cape.gameObject);}
                foreach(var pose in c.GetComponentsInChildren<RunnerActing>(true))pose.enabled=false;
                foreach (var t in c.GetComponentsInChildren<Transform>(true))
                    if (t != c.transform && (t.name == "BlobShadow" || t.name == "ShieldBubble" || t.name == "Carpet")) t.gameObject.SetActive(false);
                c.transform.localPosition = new Vector3(.5f, 0, -.4f); c.transform.localRotation = Quaternion.Euler(0, 15, 0);   // facing the room camera
                _roomKid = c.GetComponent<CharacterRig>(); if (_roomKid) _roomKid.Play("Idle");
                Bedroom.Kid = c.transform;
            }
            if (_roomKid) _roomKid.gameObject.SetActive(open);
            Bedroom.Show(open, _lang);
            Hud.StartPanel.SetActive(!open);if(!open)RefreshHome();
            if (!open && Bedroom.Clothes != null) OutfitPaint.Apply(Kid, Bedroom.Clothes.Current);
        }
        CharacterRig _roomKid;

        public GameObject Welcome;
        public UnityEngine.UI.Text Wordmark,ChooseLabel;
        public UnityEngine.UI.Button[] Languages;
        public UnityEngine.UI.Button AudioToggle,GraphicsToggle,DoneSettings;
        static bool welcomed;
        const string SoundKey="momnext_sound";
        string L(string key)=>UiText.Get(key,_lang);
        void SettingsLabels(){
            ArabicLabel.Set(ChooseLabel,L("choose"));
            for(int i=0;i<Languages.Length;i++){
                BtnLabel(Languages[i],UiText.NativeNames[i]);
                Languages[i].image.color=i==(int)_lang?new Color(1,.77f,.15f):new Color(.96f,.98f,1);
            }
            BtnLabel(MotionMode,L(CamRig.ReducedMotion?"motion_low":"motion_full"));
            BtnLabel(AudioToggle,L(AudioListener.volume>0?"sound_on":"sound_off"));
            BtnLabel(GraphicsToggle,UiText.Format("quality",_lang,L("quality_"+QualityTiers.Tier)));
            BtnLabel(DoneSettings,L("room_back"));
        }
        void ShowSettings(){
            Hud.StartPanel.SetActive(false);Welcome.SetActive(true);
            Welcome.transform.SetAsLastSibling();DoneSettings.gameObject.SetActive(welcomed);
            SettingsLabels();
        }
        void SelectLanguage(int index){
            _lang=UiText.Language(index);
            PlayerPrefs.SetInt(LangKey,(int)_lang);PlayerPrefs.Save();
            welcomed=true;Welcome.SetActive(false);Hud.StartPanel.SetActive(true);
            Hud.SetLang(_lang);LogoWords();ArcadeLabels();CastLabels();UpdateOffers();TourLabels();BtnLabel(Hud.Start,MapTitle());
        }
        public UnityEngine.UI.Button PauseRun,ResumeRun,LeaveRun,MotionMode;
        public UnityEngine.UI.Text PauseHeading,LiveCombo,TimedPower;
        public UnityEngine.UI.Image PowerMeter;
        public GameObject BreakPanel,RunStrip,ComboCard,PowerCard;
        public UnityEngine.UI.Image RouteFill,PauseCard,CountCard,CountBar;
        const string MotionKey="momnext_reduced_motion";
        bool _paused,_leaveConfirm;
        float _delay;
        int lastCombo=-1,lastSecond=-1;
        PowerKind lastPower;
        void BindControls(){
            CamRig.ReducedMotion=PlayerPrefs.GetInt(MotionKey,0)!=0;
            PauseRun.onClick.AddListener(Pause);
            ResumeRun.onClick.AddListener(Resume);
            MotionMode.onClick.AddListener(()=>{
                CamRig.ReducedMotion=!CamRig.ReducedMotion;
                PlayerPrefs.SetInt(MotionKey,CamRig.ReducedMotion?1:0);PlayerPrefs.Save();
                SettingsLabels();
            });
            LeaveRun.onClick.AddListener(()=>{
                if(!_leaveConfirm){_leaveConfirm=true;BtnLabel(LeaveRun,L("leave_confirm"));return;}
                Unfreeze();
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            });
        }
        void CountdownLayout(bool counting){
            PauseCard.gameObject.SetActive(!counting);
            CountCard.gameObject.SetActive(counting);
            CountBar.transform.parent.gameObject.SetActive(counting);
            var shade=BreakPanel.GetComponent<UnityEngine.UI.Image>();
            var color=shade.color;color.a=counting?.17f:.79f;shade.color=color;
            var title=PauseHeading.rectTransform;
            title.anchorMin=counting?new Vector2(.42f,.701f):new Vector2(.12f,.554f);
            title.anchorMax=counting?new Vector2(.58f,.779f):new Vector2(.88f,.67f);
            title.offsetMin=title.offsetMax=Vector2.zero;
            CountBar.rectTransform.anchorMax=Vector2.one;
        }
        void Pause(){
            if((recover&&recover.activeSelf)||!_running || _cine || _replaying || Pilot!=null)return;
            StopLines(false);_paused=true;_delay=0;_leaveConfirm=false;_input.Reset();
            Time.timeScale=0;AudioListener.pause=true;
            BreakPanel.SetActive(true);BreakPanel.transform.SetAsLastSibling();CountdownLayout(false);
            ResumeRun.gameObject.SetActive(true);LeaveRun.gameObject.SetActive(true);
            ArabicLabel.Set(PauseHeading,L("pause_title"));
            BtnLabel(ResumeRun,L("resume"));BtnLabel(LeaveRun,L("leave_run"));
        }
        void Resume(){
            if(!_paused||_delay>0)return;
            ResumeRun.gameObject.SetActive(false);LeaveRun.gameObject.SetActive(false);
            _delay=3;CountdownLayout(true);ArabicLabel.Set(PauseHeading,"3");
        }
        void Unfreeze(){
            if(!_paused)return;
            _paused=false;_delay=0;Time.timeScale=1;AudioListener.pause=false;_input.Reset();
            if(BreakPanel)BreakPanel.SetActive(false);
        }
        void OnApplicationPause(bool lost){if(lost){StopLines(false);SaveSnapshot();Pause();}}
        void OnApplicationFocus(bool focused){if(!focused)Pause();}
        void OnDestroy(){StopLines(true);Unfreeze();if(rageBeat)Destroy(rageBeat);if(click)Destroy(click);if(cityLoop)Destroy(cityLoop);if(starIcon){Destroy(starIcon.texture);Destroy(starIcon);}
#if MOM_REWARD_QA
            if(Ads is PreviewVideo)Ads=null;
#endif
        }
        void LateUpdate(){
            UpdateTour();ShowroomTick();PollOffers();
            bool show=_running&&!recover.activeSelf&&!_cine&&!_replaying&&!_paused;
            if(PauseRun.gameObject.activeSelf!=show)PauseRun.gameObject.SetActive(show);
            DrawTools(show);
            if(RunStrip.activeSelf!=_running)RunStrip.SetActive(_running);
            bool onRoute=_running&&_e!=null&&stage!=null;
            var track=RouteFill.transform.parent.gameObject;
            if(track.activeSelf!=onRoute)track.SetActive(onRoute);
            if(onRoute)RouteFill.rectTransform.anchorMax=new Vector2(Mathf.Clamp01((float)_e.DistanceMetres/Mathf.Max(1,stage.Metres)),1);
            bool comboOn=_running&&_e!=null&&_e.Combo>=2;
            bool powerOn=_running&&_e!=null&&_e.Power!=PowerKind.None;
            if(ComboCard.activeSelf!=comboOn)ComboCard.SetActive(comboOn);
            if(PowerCard.activeSelf!=powerOn)PowerCard.SetActive(powerOn);
            if(!_running||_e==null){
                LiveCombo.enabled=false;TimedPower.enabled=false;PowerMeter.transform.parent.gameObject.SetActive(false);return;
            }
            int combo=_e.Combo;
            LiveCombo.enabled=combo>=2;
            if(combo!=lastCombo){
                lastCombo=combo;
                if(combo>=2)ArabicLabel.Set(LiveCombo,RankText(combo)+" "+combo+"  ×"+(int)_e.Multiplier);
            }
            bool active=_e.Power!=PowerKind.None;
            TimedPower.enabled=active;
            if(PowerMeter.transform.parent.gameObject.activeSelf!=active)PowerMeter.transform.parent.gameObject.SetActive(active);
            if(!active){lastPower=PowerKind.None;return;}
            int seconds=Mathf.CeilToInt(_e.PowerLeft);
            if(_e.Power!=lastPower||seconds!=lastSecond){
                lastPower=_e.Power;lastSecond=seconds;
                ArabicLabel.Set(TimedPower,L("power_"+lastPower)+"  "+seconds);
            }
            PowerMeter.rectTransform.anchorMax=new Vector2(Mathf.Clamp01(_e.PowerFraction),1);
        }
        bool HandleBreak(){
            if(Input.GetKeyDown(KeyCode.Escape)){
                if(recover.activeSelf)Decline();
                else if(albumPanel.activeSelf)albumPanel.SetActive(false);
                else if(lobby.activeSelf)CloseLeague();
                else if(club.activeSelf)CloseClub();
                else if(modal.activeSelf)modal.SetActive(false);
                else if(_paused){if(_delay>0)Pause();else Resume();}
                else if(_running)Pause();
                else if(Hud.ResultPanel.activeSelf)BackToMenu.onClick.Invoke();
                else if(atlas.activeSelf)HideMap();
                else if(Picker.activeSelf)CloseCast();
                else if(Bedroom && Bedroom.Open)OpenRoom(false);
                else if(Welcome.activeSelf&&welcomed)SelectLanguage((int)_lang);
                else if(_codeOpen&&homeSheet.activeSelf)ToggleCode();
                else if(homeSheet.activeSelf)SetSheet(false);
                else if(_codeOpen)ToggleCode();
                return true;
            }
            if(!_paused)return false;
            if(_delay>0){
                int n=Mathf.CeilToInt(_delay);
                _delay-=Mathf.Min(.15f,Time.unscaledDeltaTime);
                if(!CamRig.ReducedMotion)CountBar.rectTransform.anchorMax=new Vector2(Mathf.Clamp01(_delay/3f),1);
                if(_delay<=0)Unfreeze();
                else if(n!=Mathf.CeilToInt(_delay))ArabicLabel.Set(PauseHeading,Mathf.CeilToInt(_delay).ToString());
            }
            return true;
        }

        void SetupWelcome(){
            CodeSwitch.onClick.AddListener(ToggleCode);
            Hud.LangToggle.onClick.AddListener(ShowSettings);
            for(int i=0;i<Languages.Length;i++){
                int choice=i;Languages[i].onClick.AddListener(()=>SelectLanguage(choice));
            }
            AudioToggle.onClick.AddListener(()=>{
                int v=AudioListener.volume>0?0:1;AudioListener.volume=v;
                PlayerPrefs.SetInt(SoundKey,v);PlayerPrefs.Save();SettingsLabels();
            });
            GraphicsToggle.onClick.AddListener(()=>{if(Tiers)Tiers.Cycle();Hud.SetQuality(QualityTiers.Tier);SettingsLabels();});
            DoneSettings.onClick.AddListener(()=>SelectLanguage((int)_lang));
            if(!welcomed && !GetComponentInChildren<CaptureDriver>() && FindFirstObjectByType<CaptureDriver>()==null)ShowSettings();
            else Welcome.SetActive(false);
        }

        void Begin(bool skip)
        {
            _d = new HaraDirector(HaraData.FromJson(HaraJson.text), Seed + (uint)Random.Range(0, 100000), skip) { Girl = Girl };
            if (Weather) Weather.SetTimeOfDay(0);
            Hud.StartPanel.SetActive(false); Hud.PlayHud(true);
            _music.clip = Resources.Load<AudioClip>("Audio/run-music"); _music.Play();
            _running = true; _input.Reset();
            KidRig.Play("Run"); MomRig.Play("Run");
            if (skip) Hud.CueKey("countdown", 1.5f);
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
            if (Weather) Weather.SetTimeOfDay((int)(seed % 4));   // morning, day, sunset or night: the look only, never the street
            _e = new EndlessDirector(seed,false,(_daily || _seededRun || Pilot != null) ? Hero.Boy : ActiveHero) { Girl = Girl, Recording = new GhostRecord { Seed = seed } };
            usedShield=RewardGate.CanUseShield(PlayerPrefs.GetInt(ShieldKey,0)==1,_daily,_seededRun,Pilot!=null);
            if(usedShield){ArmShield(_e);PlayerPrefs.SetInt(ShieldKey,0);PlayerPrefs.Save();}
            StartEndless();
            if (_ghost != null) Hud.CueKey("ghost_on", 2f);
            _music.clip = Resources.Load<AudioClip>("Audio/run-music"); _music.Play();
            Hud.CueKey("countdown", 1.5f);
        }

        /// Play as Mom: the same street, the player is Mom and the kid runs ahead, played by the autopilot a few metres
        /// further down the same plan, so he dodges the very obstacles Mom is about to meet.
        void BeginAsMom()
        {
            uint seed = Seed + (uint)Random.Range(0, 100000);
            _runSeed = seed; _ghost = null;
            _chase = new MomChase(seed); _chase.Run.Girl = Girl;
            _e = _chase.Run;
            _kidRun = new EndlessDirector(seed) { PlayingMom = true, Invulnerable = true, PowersOn = false, MischiefOn = false, Girl = Girl };
            _kidPilot = new Autopilot();
            if (Weather) Weather.SetTimeOfDay((int)(seed % 3));   // morning, day or sunset: the school run is in daylight
            StartEndless();
            CamRig.Target = Mom;
            _music.clip = Resources.Load<AudioClip>("Audio/run-music"); _music.Play();
            Hud.CueKey("chase_start", 2.4f);
        }

        void FinishChase()
        {
            _shown = true; _running = false;
            float best = PlayerPrefs.GetFloat(ChaseBestKey, 0);
            if (_chase.Won && (best <= 0 || _chase.Seconds < best)) { best = _chase.Seconds; PlayerPrefs.SetFloat(ChaseBestKey, best); PlayerPrefs.Save(); }
            KidRig.Play(_chase.Won ? "Stumble" : "LookBackLaugh"); MomRig.Play(_chase.Won ? "Throw" : "Idle");
            Sfx(_chase.Won ? "yay" : "lose", .9f);
            Hud.ShowChaseResult(_chase.Won, _chase.Seconds, best, _chase.Gap);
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
            _e = EndlessDirector.ContinueFrom(_d, Pilot == null ? ActiveHero : Hero.Boy);
            StartEndless();
        }

        void StartEndless()
        {
            Hud.StartPanel.SetActive(false); Hud.PlayHud(true);
            _running = true; _shown = false; _input.Reset();
            _zBase = _z;StartArcadeRun();EquipRun();
            if(stage!=null||(!_e.AfterStory&&_chase==null)){
                var decor=new GameObject("Festival").AddComponent<FestivalStreet>();
                decor.Build(Kid,stage?.Id??1,_zBase,stage==null?float.PositiveInfinity:stage.Metres,stage==null?aqua:Accent(stage));
            }
            ReleaseAllViews();
            if (Street) Street.Clear();
            KidRig.Play("Run"); MomRig.Play("Run");
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if(offers.Busy||HandleBreak()||recover.activeSelf)return;
            if (_cine) return;   // the caught scene moves the camera itself
            if (!_running && !_shown)
            {
                Hud.TickNotice(dt);PulseMenu();
                if (Bedroom && Bedroom.Open)
                {
                    var c = CamRig.transform; float k = Mathf.Clamp01(dt * 3.5f);
                    c.position = Vector3.Lerp(c.position, Bedroom.CamPose.position, k); c.rotation = Quaternion.Slerp(c.rotation, Bedroom.CamPose.rotation, k);
                }
                else MenuCamera(dt);
                return;
            }
            if (!_running) { CamRig.Follow(0, 100, dt, true); return; }
            if (_e != null) { UpdateEndless(dt); return; }

            var a = _input.Poll();
            if (a != Act.None) { _d.Input(a); Sfx(a == Act.Jump ? "jump" : a == Act.Slide ? "slide" : "swipe", .5f); }
            else if (Pilot != null) Pilot.Drive(_d);
            _d.Update(dt);

            float v = _d.Speed;
            _z += v * dt;
            var r = _d.Runner;ActRun(r);
            Kid.position = new Vector3(r.X, r.Y, _z);
            Kid.localScale = !KidRig.HasClips && r.Sliding && !r.Airborne ? new Vector3(1, .55f, 1) : Vector3.one;   // the Slide clip does the ducking when the model is in
            float momBack = VisibleGap(_d.Gap);
            Mom.position = new Vector3(Mathf.Lerp(Mom.position.x, r.X * .58f-.66f, dt * 3), 0, _z - momBack);

            Animate(r, v, _d.Finished, dt);
            SyncHazards(_d.Hazards, v, null);
            foreach (var e in _d.Events) OnEvent(e);
            _d.Events.Clear();

            if (Fx) Fx.Tick(dt, v, r.Airborne, r.Sliding, 0);
            if (_runAudio) _runAudio.Tick(dt, _running ? v : 0, r.Airborne, r.Sliding);
            Hud.Tick(dt, _d.Score, _d.Coins, _d.Gap, _d.Anger, _d.AngerBand, _d.Clock);
            CamRig.Air=0;CamRig.BaseY = 0; BlobShadow.Ground = 0;
            CamRig.Follow(v, _d.Gap, dt, _d.Phase == Phase.Training);

            if (_d.Finished && !_shown)
            {
                if (!_d.Caught && ContinueEndless) { _shown = true; StartCoroutine(EscapeScene(ContinueAfterStory)); }
                else if (_d.Caught) { _shown = true; StartCoroutine(CaughtScene(Finish)); }
                else Finish();
            }
        }

        void UpdateEndless(float dt)
        {
            if (_replaying)
            {   // slow motion, slowest over the last two seconds
                _replayTick += dt * 120f * (_replayEnd - _replayTick < 240 ? .3f : .55f);
                _replay.StepTo((int)_replayTick);
                if (_replayTick >= _replayEnd + 60) { EndReplay(); return; }
            }
            else
            {
                var a = _input.Poll();
                if (a != Act.None) { _e.Input(a); Sfx(a == Act.Jump ? "jump" : a == Act.Slide ? "slide" : "swipe", .5f); }
                else if (Pilot != null) Pilot.Drive(_e);
                double beforeStep=_e.Clock;
                // Slow the first lessons only while the projectile is aimed at the kid.
                // Leave simulation ticks, airborne timing and expert play untouched.
                if(stage!=null)dt*=_e.LessonSpeed(dangerLane,untilShoe,hard);
                if (_chase != null) _chase.Update(dt); else {if(focusTime>0){focusTime-=dt;dt*=.61f;}_e.Update(dt*_e.Pace);}
                if(stage!=null&&a!=Act.None)Debug.Log("[Trick] "+a+" at "+beforeStep);
                if(_e.Plan.Stage!=null&&beforeStep<2.55&&_e.Clock>=2.55)Debug.Log("[Sky] Map approach");
            }

            var plan = _e.Plan;
            float v = _e.Speed*_e.Pace;
            _z = _zBase + (float)_e.Distance;                       // world z follows the director exactly
            float baseY = _e.FloorAt(_e.Distance,_e.Runner.X);
            var r = _e.Runner;
            _carpetLift = Mathf.MoveTowards(_carpetLift, _e.Power == PowerKind.Carpet ? 1.3f : 0, dt * 4f);
            Kid.position = new Vector3(r.X, r.Y + baseY + _carpetLift + _e.Lift + _e.DeckLift, _z);
            if (Shield) Shield.SetActive(_e.ParryReady||_e.DadLeft>0||_e.Power == PowerKind.Backpack || _e.Power == PowerKind.Grandma);
            if (Carpet) Carpet.SetActive(_carpetLift > .05f);
            if (Grandma && _e.Power == PowerKind.Grandma) Grandma.position = new Vector3(Mathf.Lerp(Grandma.position.x, r.X * .5f, dt * 4), baseY, _z - 2.2f);
            else if (Grandma && Grandma.position.z > _z - 40 && Grandma.position.z < _z) Grandma.position = new Vector3(0, 0, 999);
            Kid.localScale = !KidRig.HasClips && r.Sliding && !r.Airborne ? new Vector3(1, .55f, 1) : Vector3.one;   // the Slide clip does the ducking when the model is in
            float momBack = AimDistance(dt);
            float motherX=Mathf.Lerp(Mom.position.x,r.X*.58f-.66f,dt*3);
            Mom.position = new Vector3(motherX,_e.FloorAt(_e.Distance-momBack,motherX),_z-momBack);

            if (_chase != null) ChasePoses(r, baseY, dt); else Animate(r, v, _e.Finished, dt);
            if (_ghost != null && _ghostView && !_replaying)
            {
                _ghost.StepTo(_e.Ticks);
                var gd = _ghost.Director; var gr = gd.Runner;
                float gz = _zBase + (float)gd.Distance;
                _ghostView.position = new Vector3(gr.X, gr.Y + gd.Lift + gd.DeckLift + gd.FloorAt(gd.Distance,gr.X), gz);
                if (_ghostRig) { _ghostRig.Play(gr.Airborne ? "Jump" : gr.Sliding ? "Slide" : gd.Finished ? "Stumble" : "Run"); _ghostRig.Tick(dt, gd.Finished ? 0 : v, gr.Y, gr.Sliding); }
                if (gd.Finished && !_ghostCaughtShown) { _ghostCaughtShown = true; Hud.CueKey("ghost_caught", 2f); }
                if (gd.Finished && gz < _z - 15) _ghostView.gameObject.SetActive(false);
            }
            bool phone = _e.Power == PowerKind.Phone && _chase == null;
            if (phone != _momOnPhone) { _momOnPhone = phone; MomRig.Play(phone ? "Idle" : "Run"); }
            if (Street){Street.Materials=Art;Street.Sync(plan,_e.Distance,_zBase);}
            if (Weather) Weather.Tick(dt, _e.Rain, _e.Blackout);
            SyncHazards(_e.Hazards,v,_e.FloorFor);
            foreach (var e in _e.Events) OnEndlessEvent(e);
            _e.Events.Clear();

            if (Fx) {Fx.Raining=_e.Rain;Fx.Tick(dt,v,r.Airborne,r.Sliding,baseY);}
            if (_runAudio) _runAudio.Tick(dt, _running ? v : 0, r.Airborne, r.Sliding);
            Hud.TickEndless(dt, _e.Score, _e.Coins, _e.DistanceMetres, _progress.BestDistance, _e.Gap, _e.Anger, _e.AngerBand);
            CamRig.Air=Mathf.Clamp01((_e.Lift+_e.DeckLift)/3);
            CamRig.BaseY = baseY+_e.Lift*.81f+_e.DeckLift*.68f; BlobShadow.Ground = baseY;
            CamRig.Grade=Mathf.Clamp(_e.FloorAt(_e.Distance+6,r.X)-baseY,-1.25f,1.25f);
            CamRig.Follow(v, _e.Gap, dt, false);

            DrawRide();DrawFlight();ArcadeStep(dt);ActRun(_chase!=null?_kidRun.Runner:r);
            if(_e.Finished&&!_shown&&_e.Mode!=Sprint.Free){FinishRace();return;}
            if(_e.Finished&&!_shown&&OfferRevive())return;
            if(stage!=null){
                Hud.Best.text=stage.Id+" / 30";
                if(_e.OnTram)ArabicLabel.Set(Hud.Band,T("ترام|Tram|Tram|Tramvay|Tranvía")+"   +80");
                else if(_e.Aloft)ArabicLabel.Set(Hud.Band,T("بالجو|Air|Vol|Uçuş|Vuelo")+"  "+_e.FlightCoins+"/15");
                else if(_e.StyleChain>0)ArabicLabel.Set(Hud.Band,T("حركات|Tricks|Figures|Hareket|Trucos")+"  "+_e.StyleChain+" / "+(3+3*(_e.StyleChain/3)));
                Hud.Distance.text=_e.DistanceMetres+" / "+stage.Metres+" m";
                int goal=stage.Id+4;
                bool met=_e.PickedCoins>=goal;
                Hud.Score.color=met?aqua:Color.white;
                Hud.Score.text=met?"✓ "+goal+" / "+goal:_e.PickedCoins+" / "+goal;
                if(_e.Finished)EndMap();
                return;
            }
            int ms = _e.DistanceMetres / 500;
            if (ms > _milestone && !_replaying) { _milestone = ms; Hud.SetCue(UiText.Format("milestone", _lang, ms * 500), 1.8f); Sfx("yay", .6f); }
            if (_chase != null) { if (_chase.Finished && !_shown) FinishChase(); return; }
            if (_e.Finished && !_shown) { _shown = true; StartCoroutine(CaughtScene(FinishEndless)); }
        }

        /// The last ten seconds of the run again, replayed from the recorded swipes on the same seed (Core/Daily.cs),
        /// so it is the real run and not a recording of the screen. Nothing is saved or shared.
        void StartReplay()
        {
            var rec = (_origE ?? _e)?.Recording;
            if (rec == null || _replaying) return;
            var end = _origE ?? _e;
            _origE = end; _replay = new GhostRunner(rec,end.HeroId); _replayEnd = end.Ticks;
            int start = Mathf.Max(0, _replayEnd - 1200);
            if(usedShield)ArmShield(_replay.Director);
            _replay.Director.Mount(mounted);_replay.Director.MagnetLeft=magnetic;
            _replay.StepTo(start); _replayTick = start;
            _e = _replay.Director;
            ReleaseAllViews(); if (Street) Street.Clear();
            if (_ghostView) _ghostView.gameObject.SetActive(false);
            Hud.ResultPanel.SetActive(false); Hud.PlayHud(true);
            KidRig.Play("Run"); MomRig.Play("Run");
            _replaying = true; _running = true;
            Hud.CueKey("replay_on", 2f);
        }

        void EndReplay()
        {
            _replaying = false; _running = false;
            _e = _origE;
            KidRig.Play("Stumble"); MomRig.Play("Idle");
            Hud.PlayHud(false); Hud.ResultPanel.SetActive(true);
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
            MomRig.Play(r.Airborne || r.Sliding ? "Throw" : "Run");   // her model has no jump or slide clip: a quick lunge reads as one
            MomRig.Tick(dt, _e.Speed, r.Y, r.Sliding);
            if (_chase.Seconds > 2.5f) Hud.SetCue(UiText.Format("chase_gap", _lang, Mathf.CeilToInt(_chase.Gap)) + "   " + Mathf.CeilToInt(_chase.SecondsLeft) + "s", .2f);
        }

        void Animate(RunnerSim r, float v, bool finished, float dt)
        {
            if (stumble>0){stumble-=dt;KidRig.Play("Stumble");}
            else if (r.Airborne||(_e!=null&&_e.Aloft)) KidRig.Play("Jump");
            else if (r.Sliding) KidRig.Play("Slide");
            else if (!finished) KidRig.Play("Run");
            KidRig.Tick(dt, v, r.Y, r.Sliding);
            MomRig.Tick(dt, v, 0, false);
        }

        void SyncHazards(List<Hazard> list, float speed, System.Func<Hazard, float> baseY)
        {
            if(toss){toss.Running=true;toss.Reduced=CamRig.ReducedMotion;}
            var live = new HashSet<int>();
            foreach (var h in list)
            {
                live.Add(h.Id);
                if (!_views.TryGetValue(h.Id, out var g)) { g = Art.Get(h.Type,h.Type==HazType.Throw?0:h.Skin); _views[h.Id] = g; }
                float x = h.AllLanes ? 0 : RunRules.LaneX(h.Lane);
                float y = baseY == null ? 0 : baseY(h);
                g.transform.position = new Vector3(x, y, _z + h.Dist);
                bool wide = h.AllLanes && h.Type != HazType.RoofGap;   // the roof gap is built full width
                g.transform.localScale = wide ? new Vector3(3.2f, 1, 1) : Vector3.one;
                if(h.Broken){g.SetActive(false);continue;}
                if(_e!=null&&_e.OffSkyRoute(h)){
                    if(g.activeSelf)g.SetActive(false);
                    continue;
                }
                if(h.Skin>=500){DrawCable(h,g.transform.GetChild(0),y);continue;}
                if (h.Type == HazType.Pickup) { var s = g.transform.Find("spin");if(s)s.localScale=Vector3.one*(h.Tag=="card"?1.75f:1); if (s) {
                        s.localPosition=Vector3.up*(h.Altitude>0?h.Altitude+.78f:h.Tag=="crest"?2.1f:h.Tag=="launch"||h.Tag=="land"?1.62f:h.Tag=="vault"?2.15f:h.Tag=="rise"||h.Tag=="fall"?1.79f:.9f);
                        if(s.childCount>0)s.localScale=Vector3.one*(h.Tag=="card"?1.95f:h.Tag=="crest"?1.94f:h.Tag=="upper"||h.Tag=="vault"?1.63f:1.29f);
                        else s.localScale=new Vector3(.59f,.065f,.59f);
                        if(_e!=null&&h.Altitude>0){
                            // Keep the next flight visible in the distance without hiding the road below.
                            bool following=_e.Aloft&&h.T-_e.Clock<EndlessDirector.FlightDuration;
                            s.localScale*=following?1f:.64f;
                        }else if(_e!=null&&_e.Aloft&&_e.Lift>.65f&&h.Tag!="card"&&_e.MagnetLeft<=0)
                            s.localScale*=.47f;
                        if(!CamRig.ReducedMotion)s.Rotate(0,160*Time.deltaTime,0,Space.World);
                    } if (h.Resolved && h.Dist < 0.5f) g.SetActive(false); }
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
                if(h.Skin!=0&&h.Type!=HazType.Throw){
                    var moving=g.transform.Find("Motion");
                    if(moving){
                        float left=Mathf.Max(0,h.Dist/Mathf.Max(1,speed));
                        if(h.Skin>=100)MoveStreetProp(moving,h,left);
                        if(_e!=null&&EndlessDirector.IsTram(h)){
                            float length=(float)(_e.Plan.Kin.Dist(h.T+.4)-h.At);
                            moving.localScale=new Vector3(1,1,(length+.32f)/3.28f);
                        }
                        if(h.Skin==1)moving.localScale=new Vector3(1,Mathf.Lerp(1,.42f,Mathf.SmoothStep(0,1,(left-.65f)*2)),1);
                        if(h.Skin==3)moving.localRotation=Quaternion.Euler(11*Mathf.Sin(left*4),0,0);
                        if(h.Skin==4)moving.localPosition=Vector3.right*(h.Lane==0?-1:1)*.33f*Mathf.SmoothStep(0,1,left);
                        if(h.Skin==5)moving.localRotation=Quaternion.Euler(180*left,0,0);
                    }
                }
                if (h.Type == HazType.Melon) { var m = g.transform.Find("melon"); if (m) m.Rotate(-400 * Time.deltaTime, 0, 0, Space.World); }
                if (h.Type == HazType.Throw)
                {
                    TrackThrow(h,g.transform,speed,y);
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
            var t = (HazType)System.Enum.Parse(typeof(HazType), g.name);
            Art.Release(t, g);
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
                case "coin": CoinSound(); if (Fx) Fx.Coin(Kid.position); break;
                case "rage_start":BeginFury();break;
                case "rage_win":Hud.SetCue(Fury+"   +"+arg,2);Sfx("yay",.9f);break;
                case "card":Hud.SetCue(T("بطاقة الحارة|Postcard|Carte|Kart|Postal"),1.45f);Sfx("yay",.7f);break;
                case "precision": Focus();Hud.SetCue(T("بالوقت المثالي|Perfect!|Parfait !|Kusursuz!|¡Perfecto!")+"  +2",.75f);Sfx("pick",.72f);break;
                case "roof_chain": Hud.SetCue(T("قفزة السوق!|Market leap!|Saut du marché !|Pazar atlayışı!|¡Salto del mercado!")+"  +9   ★120",1.1f);Sfx("yay",.8f);if(Fx)Fx.Coin(Kid.position);break;
                case "parkour": Hud.SetCue(T("باركور!|Parkour!|Parkour !|Parkur!|¡Parkour!")+" +75",.7f);Sfx("yay",.53f);break;
                case "hide":Hud.SetCue(T("ضيّعتها!|Lost her!|Semée !|Atlattın!|¡La despistaste!"),.73f);break;
                case "near_miss": Focus();Hud.SetCue(T("يا دوب!|So close!|De justesse !|Kıl payı!|¡Por poco!"),.58f);Sfx("near",.55f);break;
                case "hit": stumble=.23f; if(Fx&&(arg=="Stall"||arg=="Melon"))Fx.Scatter(Kid.position); PulsePhone();Sfx("hit", .9f); CamRig.Shake(.6f); KidRig.Play("Stumble"); if (Fx) Fx.Hit(Kid.position, CurrentSpeed); break;
                case "bell": Sfx("ring", .9f); break;
                case "throw_warning": if(Fx)Fx.Sweat(Kid.position); Sfx("warn", .8f);CallOut(); break;
                case "perfect_dodge": if(acting)acting.Taunt();Sfx("near", .7f); break;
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

        void OnEndlessEvent(string e)
        {
            int c = e.IndexOf(':'); string k = c < 0 ? e : e.Substring(0, c), arg = c < 0 ? "" : e.Substring(c + 1);
            switch (k)
            {
                case "hop_hint": break;
                case "regrip": Hud.SetCue(T("قفزة الحبل|Line hop|Saut du fil|İp atlayışı|Salto de cuerda")+"  +100",.69f);Sfx("yay",.61f);break;
                case "counter": ShowCounter();break;
                case "smash":
                    Debug.Log("[Trick] Smashed "+arg);
                    if(int.TryParse(arg,out int smashed)&&_views.TryGetValue(smashed,out var obj)&&obj&&Fx){
                        Fx.Scatter(obj.transform.position);Fx.Festival(obj.transform.position+Vector3.up,yellow);
                    }
                    Sfx("hit",.51f);CamRig.Shake(.19f);break;
                case "street_star": if(Fx)Fx.Festival(Kid.position+Vector3.up,yellow);
                    Hud.SetCue(T("3 حركات! مغناطيس|3 tricks! Magnet|3 figures ! Aimant|3 hareket! Mıknatıs|¡3 trucos! Imán"),1.2f);Sfx("yay",.8f);break;
                case "balloon_hint": Debug.Log("[Sky] Balloon ahead");break;
                case "rope_hint": Debug.Log("[Sky] Line ahead");break;
                case "balloon": Debug.Log("[Sky] Flying");Sfx("yay",.65f);break;
                case "line": Debug.Log("[Sky] Hanging");Sfx("pick",.78f);break;
                case "sky_combo": Hud.SetCue("15/15   +12   ★250",1.2f);Sfx("yay",.9f);break;
                case "sky_dive":
                    if(Fx)Fx.Festival(Kid.position+Vector3.up,yellow);
                    Hud.SetCue(T("هبوط قوي|Power landing|Atterrissage|Sert iniş|Aterrizaje")+"  +120",.85f);
                    Sfx("yay",.68f);break;
                case "tram": Sfx("pick",.66f);if(Fx)Fx.Coin(Kid.position);break;
                case "kick":
                    if(Fx)Fx.Festival(Kid.position,yellow);
                    Hud.SetCue(T("قفزة الترام|Tram launch|Saut du tram|Tramvay atlayışı|Salto del tranvía")+"   +140   ◉5",.85f);
                    Sfx("yay",.78f);break;
                case "sky_land": CamRig.Shake(.15f);break;
                case "coin": CoinSound(); if (Fx) Fx.Coin(Kid.position); break;
                case "rage_start":BeginFury();break;
                case "rage_win":Hud.SetCue(Fury+"   +"+arg,2);Sfx("yay",.9f);break;
                case "card":Hud.SetCue(T("بطاقة الحارة|Postcard|Carte|Kart|Postal"),1.45f);Sfx("yay",.7f);break;
                case "precision": Focus();Hud.SetCue(T("بالوقت المثالي|Perfect!|Parfait !|Kusursuz!|¡Perfecto!")+"  +2",.75f);Sfx("pick",.72f);break;
                case "roof_chain": Hud.SetCue(T("قفزة السوق!|Market leap!|Saut du marché !|Pazar atlayışı!|¡Salto del mercado!")+"  +9   ★120",1.1f);Sfx("yay",.8f);if(Fx)Fx.Coin(Kid.position);break;
                case "parkour": Hud.SetCue(T("باركور!|Parkour!|Parkour !|Parkur!|¡Parkour!")+" +75",.7f);Sfx("yay",.53f);break;
                case "hide":Hud.SetCue(T("ضيّعتها!|Lost her!|Semée !|Atlattın!|¡La despistaste!"),.73f);break;
                case "near_miss": Focus();Hud.SetCue(T("يا دوب!|So close!|De justesse !|Kıl payı!|¡Por poco!"),.58f);Sfx("near",.55f);break;
                case "hit": stumble=.23f; if(Fx&&(arg=="Stall"||arg=="Melon"))Fx.Scatter(Kid.position); PulsePhone();Sfx("hit", .9f); CamRig.Shake(.6f); KidRig.Play("Stumble"); if (Fx) Fx.Hit(Kid.position, CurrentSpeed); break;
                case "throw_warning": if(Fx)Fx.Sweat(Kid.position); Sfx("warn", .8f);CallOut(); break;
                case "perfect_dodge": if(acting)acting.Taunt();Sfx("near", .7f); break;
                case "section": { var key = UiText.ForSection(e); if (key != null) Hud.CueKey(key, 2.2f); break; }
                case "event": { var key = UiText.ForEvent(e); if (key != null) Hud.CueKey(key, 2.6f); Sfx(EventSfx(arg), .7f); break; }
                case "shortcut_bonus": Hud.CueKey("shortcut_bonus", 1.6f); Sfx("yay", .8f); break;
                case "power": Hud.CueKey("power_" + arg, 2.2f); Sfx("yay", .8f); if (Fx) Fx.Coin(Kid.position); break;
                case "power_block": Hud.CueKey("power_block", 1.2f); Sfx("near", .8f); if (Fx) Fx.Land(Kid.position, Kid.position.y); break;
                case "power_pass": Sfx("near", .5f); break;
                case "mischief": Hud.CueKey("mischief_" + arg, 1.6f); Sfx(arg == "doorbell" ? "ring" : arg == "splash" ? "crunch" : "thump", .8f); if (Fx) Fx.Coin(Kid.position); break;
                case "boil_over": Hud.CueKey("boil_over", 2f); Sfx("warn", .9f); MomRig.Play("Throw"); break;
                case "endless_start": if (arg == "story") Hud.CueKey("story_done", 3f); break;
                case "caught": Sfx("lose", 1f); break;
            }
        }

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
            var who = UiText.Get(line.Speaker == "Mom" ? "who_mom" : line.Speaker == "Grandma" ? "who_grandma" : Girl ? "who_girl" : "who_boy", _lang);
            Hud.Say(who, L("voice_"+line.Id));
            ReadLine(line.Id,L("voice_"+line.Id));
        }

        AudioSource bells;
        AudioClip cityLoop;
        float lastCoinAt;
        int tone;
        // A rising pentatonic phrase for each five airborne pickups.
        static readonly float[] skyNotes={1f,1.12246f,1.25992f,1.49831f,1.68179f};
        void CoinSound(){
            if(!bells)bells=gameObject.AddComponent<AudioSource>();
            tone=Time.time-lastCoinAt<.65f?(tone+1)%6:0;lastCoinAt=Time.time;
            int flightNote=_e!=null&&_e.Aloft?_e.FlightCoins:0;
            bells.pitch=flightNote>0?skyNotes[(flightNote-1)%5]*(1+.08f*((flightNote-1)/5)):1+tone*.082f;
            var note=Resources.Load<AudioClip>("Audio/sfx/pick");
            if(note)bells.PlayOneShot(note,.42f);
        }
        void Sfx(string name, float vol)
        {
            if (string.IsNullOrEmpty(name)) return;
            var c = Resources.Load<AudioClip>("Audio/sfx/" + name);
            if (c) _sfx.PlayOneShot(c, vol);
        }

        /// The comic ending when Mom catches the kid: she closes in, the camera swings round to face them, the slipper comes out,
        /// then the result. About 2.4 seconds; a tap skips it.
        System.Collections.IEnumerator CaughtScene(System.Action then)
        {
            _cine = true; _running = false;
            var cam = CamRig.transform;
            Vector3 kid = Kid.position, momFrom = Mom.position, camFrom = cam.position; Quaternion camRotFrom = cam.rotation;
            int gag=PlayerPrefs.GetInt("mom_gag",0)%10;
            PlayerPrefs.SetInt("mom_gag",(gag+1)%10);
            var cameo=Guest(gag,kid);var momTo = kid + new Vector3(gag%2==0?.9f:-.9f, 0, -1.1f);
            bool punch=false;
            if(follower)follower.SetActive(false);if(drumming)drumming.Stop();
            var camTo = kid + new Vector3(-2.6f, 2.2f, 4.2f);
            KidRig.Play("Stumble"); MomRig.Play("Run");
            float t = 0;
            while (t < 2.4f)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / .9f));
                Mom.position = Vector3.Lerp(momFrom, momTo, k);
                Mom.rotation = Quaternion.Slerp(Mom.rotation, Quaternion.LookRotation(kid - Mom.position + Vector3.forward * .01f), Time.deltaTime * 6);
                Entrance(gag,cameo,kid,t);
                if(t>.8f&&!punch){
                    punch=true;Hud.SetCue(T(punchlines[gag]),1.45f);
                    Sfx(gag==7?"kick":gag==4?"ring":"near",.68f);
                    KidRig.Play(gag==2||gag==4?"Slide":gag==0||gag==8?"Jump":"LookBackLaugh");
                }
                if (t > .9f) MomRig.Play(gag==3||gag==9?"Idle":"Throw");
                float c = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / 1.4f));
                cam.position = Vector3.Lerp(camFrom, camTo, c);
                cam.rotation = Quaternion.Slerp(camRotFrom, Quaternion.LookRotation((kid + momTo) * .5f + Vector3.up * 1.1f - cam.position), c);
                KidRig.Tick(Time.deltaTime, 0, 0, false); MomRig.Tick(Time.deltaTime, 0, 0, false);
                if (t > .5f && (Input.touchCount > 0 || Input.GetMouseButtonDown(0))) break;
                yield return null;
            }
            if(cameo)Destroy(cameo);
            then();
            _cine = false;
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

        void FinishEndless()
        {
            _shown = true; _running = false;
            int ownedBefore=_cast.owned;
            if(Pilot==null && !_replaying) { _cast.Record(_e.DistanceMetres); PlayerPrefs.SetString(HeroKey,JsonUtility.ToJson(_cast)); }
            bool newBest = _progress.Record(_e.DistanceMetres, _e.Coins);
            PlayerPrefs.SetString(EndlessKey, _progress.Serialize());
            PlayerPrefs.SetInt(BestKey, Mathf.Max(PlayerPrefs.GetInt(BestKey, 0), _e.Score));
            PlayerPrefs.Save();
            if (Weather) Weather.Tick(10f, false, false);   // full light for the result screen
            KidRig.Play("Stumble"); MomRig.Play("Idle");
            var completed=Bedroom?Bedroom.ApplyRun(RunStats.From(_e)):null;
            Hud.ShowEndlessResult(_e.Score, _e.DistanceMetres, _progress.BestDistance, newBest, _e.Coins, _progress.BankedCoins, _e.LossCause);
            if(ownedBefore!=_cast.owned){
                var added=new List<string>();
                for(int i=0;i<16;i++)if((ownedBefore & (1<<i))==0 && _cast.Has(i))added.Add(Heroes.DisplayName((Hero)i,Arabic));
                Hud.AppendResult(UiText.Format("unlocked_now",_lang,string.Join(" + ",added)));
            }
            if (Hud.Replay) Hud.Replay.gameObject.SetActive(!_e.Assisted&&!_e.Revived && _e.Recording != null && _e.Recording.At.Count > 0);
            if (completed!=null) foreach (var m in completed)
                    Hud.AppendResult(string.Format(UiText.Get("mission_met", _lang), UiText.Format(m.Key, _lang, m.Target), m.Reward));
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

            }
            TrackRun();ShowAwards();
            int from = Mathf.Max(0, _e.Log.Count - 200);
            Debug.Log("[MomNext] endless result " + _e.Digest() + "\n" + string.Join("\n", _e.Log.GetRange(from, _e.Log.Count - from)));
        }

        float CurrentSpeed => _e != null ? _e.Speed : _d != null ? _d.Speed : 0;

        /// For automated captures: the directors, read-only.
        public HaraDirector Director => _d;
        public EndlessDirector Endless => _e;
        public void BeginForCapture(bool skip) => Begin(skip);
        public void BeginEndlessForCapture() => BeginEndless();
    }
}
