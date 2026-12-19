using System.Collections.Generic;
using MomNext.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MomNext
{
    /// Round v4 feel (Ahmad 19 Dec, fifty-list 41 42 44 45 46 47 48), on top of the run. The rules are in Core/Feel.cs.
    /// Hooks in HaraGame.cs: Feel2Begin at the end of StartEndless, Feel2Tick in UpdateEndless after the director's step,
    /// Feel2ReplayStep in UpdateEndless's replay branch; in HaraGame.Endings.cs: FeelHitReplay at the top of OnCaughtEndless,
    /// FeelDailyChanceOpen in ReviveOffered and FeelDailyShow / FeelUseDailyChance in ReviveFlow.
    ///  - 41: the slippery rain and the dark night get a word the first time (Weather.cs draws them, the director slips).
    ///  - 42: the music's intensity follows Mom's distance (RunAudio.SetDanger).
    ///  - 44: a light buzz on every jump and landing, a firm one on a knock, all through one gate (FeelHaptics).
    ///  - 45: the run watches the frame rate and drops a tier on a struggling phone (QualityTiers.Watch).
    ///  - 46: the first run's ghost hand: the swipe to make, drawn at the right moment, slowing the street the first time.
    ///  - 47: caught: the knock that lost the run again in slow motion, rebuilt from the run's own swipes, then the offer.
    ///  - 48: today's free chance on the second-chance card, on top of the sweets revive.
    public sealed partial class HaraGame
    {
        // ------------------------------------------------------------------ per run

        int _feelHits, _feelJumps, _lastHitTick, _cLanes, _cJumps, _cSlides; bool _feelAir, _rainTold, _nightTold, _wasNight;
        struct FeelSample { public int Tick, Hits, Lane; public float Gap; }
        readonly List<FeelSample> _feelSamples = new List<FeelSample>();

        /// End of StartEndless: a fresh run (endless, a stage, play-as-Mom).
        void Feel2Begin()
        {
            CoachShow(CoachMove.None);
            if (_coachSlowed) { _coachSlowed = false; if (!Paused) Time.timeScale = 1f; }
            _coach = null;
            if (_e == null || _chase != null || _replaying) return;
            var r = _e.Runner;
            _feelHits = _e.Hits; _feelJumps = r.Jumps + r.DoubleJumps + r.Launches; _feelAir = r.InAir; _lastHitTick = 0;
            _cLanes = r.LaneChanges; _cJumps = r.Jumps + r.DoubleJumps; _cSlides = r.Slides;
            _feelSamples.Clear(); _rainTold = _nightTold = false; _wasNight = Weather && Weather.Night;
            if (_e.Recording == null) _e.Recording = new GhostRecord { Seed = _runSeed };   // stages too: their swipes rebuild the slow-motion replay
            if (Weather) Weather.Extras = QualityTiers.Extras;
            // the autopilot of the CI captures gets no lesson (CoachHintForCapture shows the hand on purpose)
            if (PlayerPrefs.GetInt(Coach.Key, 0) == 0 && !_e.AfterStory && Pilot == null) { _coach = new Coach(); _cLanes = r.LaneChanges; }
        }

        /// UpdateEndless, after the director's step and before its events.
        void Feel2Tick(float dt)
        {
            if (_e == null || _chase != null || _replaying) return;
            var r = _e.Runner;
            // 44: the vibration
            int jumps = r.Jumps + r.DoubleJumps + r.Launches;
            if (jumps > _feelJumps) FeelHaptics.Pulse(BuzzKind.Jump);
            _feelJumps = jumps;
            bool air = r.InAir;
            if (_feelAir && !air && !_e.Finished) FeelHaptics.Pulse(BuzzKind.Land);
            _feelAir = air;
            if (_e.Hits > _feelHits) { _lastHitTick = _e.Ticks; FeelHaptics.Pulse(BuzzKind.Hit); }
            _feelHits = _e.Hits;
            // 47: what the replay must match (a sample every twentieth of a second, the last eight seconds)
            if (_feelSamples.Count == 0 || _e.Ticks - _feelSamples[_feelSamples.Count - 1].Tick >= 6)
            {
                _feelSamples.Add(new FeelSample { Tick = _e.Ticks, Hits = _e.Hits, Lane = r.Lane, Gap = _e.Gap });
                if (_feelSamples.Count > 170) _feelSamples.RemoveAt(0);
            }
            // 42: the music
            if (_runAudio) _runAudio.SetDanger(_e.Finished ? 1f : MusicIntensity.Target(_e.Gap, _e.AngerBand, _e.MomRage > 0));
            // 41: the weather
            if (Weather) { Weather.RunSpeed = _e.Speed; Weather.Extras = QualityTiers.Extras; }
            if (!_rainTold && r.Slip > 0 && r.SinceLane < .25f && !_e.Finished) { _rainTold = true; Hud.CueKey("feel_rain_slip", 1.8f); }
            bool night = Weather && Weather.Night;
            if (night && !_wasNight && !_nightTold && _e.Real > 3f) { _nightTold = true; Hud.CueKey("feel_night", 1.6f); }
            _wasNight = night;
            // 45: a struggling phone
            if (Tiers && Tiers.Watch(Time.unscaledDeltaTime)) { Hud.CueKey("feel_perf_auto", 2.4f); Hud.SetQuality(QualityTiers.Tier); }
            // 46: the ghost hand
            CoachTick();
        }

        // ------------------------------------------------------------------ 46: the ghost hand of the first run

        Coach _coach; bool _coachSlowed; CoachMove _coachShown; float _coachAnim;
        RectTransform _coachRoot, _coachHand, _coachArrow; Text _coachWord; CanvasGroup _coachStroke;

        void CoachTick()
        {
            if (_coach == null) return;
            var r = _e.Runner;
            if (r.LaneChanges > _cLanes) _coach.Swiped(r.Lane < r.FromLane ? Act.Left : Act.Right);
            _cLanes = r.LaneChanges;
            int j = r.Jumps + r.DoubleJumps; if (j > _cJumps) _coach.Swiped(Act.Jump); _cJumps = j;
            if (r.Slides > _cSlides) _coach.Swiped(Act.Slide); _cSlides = r.Slides;
            var m = _resuming ? CoachMove.None : _coach.Update(_e);
            CoachShow(m);
            bool slow = m != CoachMove.None && _coach.Slow;
            if (slow != _coachSlowed) { _coachSlowed = slow; if (!Paused && !_resuming) Time.timeScale = slow ? Coach.SlowScale : 1f; }
            else if (slow && !Paused && !_resuming && Time.timeScale > .99f) Time.timeScale = Coach.SlowScale;   // a hit-stop or a pause gave it back
            if (!_coach.Over) return;
            if (_coachSlowed) { _coachSlowed = false; if (!Paused) Time.timeScale = 1f; }
            CoachShow(CoachMove.None);
            if (!_e.Finished || _coach.AllLearned)
            {   // caught before he learned it all: the hand comes back next run
                PlayerPrefs.SetInt(Coach.Key, 1); PlayerPrefs.Save();
                if (_coach.Hints > 0 && !_e.Finished) { Hud.CueKey("feel_coach_done", 1.8f); Sfx("yay", .5f); }
            }
            _coach = null;
        }

        void EnsureCoachUi()
        {
            if (_coachRoot != null || Hud == null || Hud.StartPanel == null) return;
            var safe = Hud.StartPanel.transform.parent;
            _coachRoot = UiKit.Rect("CoachHand", safe, Vector2.zero, Vector2.one);
            _coachWord = UiKit.Title(_coachRoot, "Word", new Vector2(.08f, .5f), new Vector2(.92f, .57f), 66, UiKit.Sun);
            _coachWord.raycastTarget = false;
            var stroke = UiKit.Rect("Stroke", _coachRoot, new Vector2(.5f, .36f), new Vector2(.5f, .36f));
            _coachStroke = stroke.gameObject.AddComponent<CanvasGroup>(); _coachStroke.blocksRaycasts = false; _coachStroke.interactable = false;
            _coachArrow = UiKit.Icon(stroke, "Arrow", "arrow_up", new Vector2(.5f, .5f), new Vector2(.5f, .5f)).rectTransform;
            _coachArrow.sizeDelta = new Vector2(150, 150);
            var ai = _coachArrow.GetComponent<Image>(); if (ai && ai.sprite) ai.color = new Color(1f, 1f, 1f, .75f);
            _coachHand = UiKit.Icon(stroke, "Hand", "hand", new Vector2(.5f, .5f), new Vector2(.5f, .5f)).rectTransform;
            _coachHand.sizeDelta = new Vector2(190, 190);
            _coachRoot.gameObject.SetActive(false);
        }

        static string CoachKey(CoachMove m) => m == CoachMove.Left ? "feel_coach_left" : m == CoachMove.Right ? "feel_coach_right" : m == CoachMove.Jump ? "feel_coach_jump" : "feel_coach_slide";

        /// Shows (or hides, with None) the ghost hand drawing one swipe again and again, with its word above.
        void CoachShow(CoachMove m)
        {
            if (m == CoachMove.None)
            {
                if (_coachRoot && _coachRoot.gameObject.activeSelf) _coachRoot.gameObject.SetActive(false);
                _coachShown = CoachMove.None; return;
            }
            EnsureCoachUi();
            if (_coachRoot == null) return;
            if (m != _coachShown)
            {
                _coachShown = m; _coachAnim = 0;
                _coachRoot.gameObject.SetActive(true); _coachRoot.SetAsLastSibling();
                ArabicLabel.Set(_coachWord, UiText.Get(CoachKey(m), _lang));
                UiTween.Pop(_coachWord.transform, 0, .6f);
                Sfx("swipe", .3f);
            }
            _coachAnim += Time.unscaledDeltaTime;
            Vector2 dir = m == CoachMove.Left ? Vector2.left : m == CoachMove.Right ? Vector2.right : m == CoachMove.Jump ? Vector2.up : Vector2.down;
            float u = Mathf.Repeat(_coachAnim / .85f, 1f);                       // one stroke every 0.85 s of real time
            float k = Mathf.SmoothStep(0, 1, Mathf.Clamp01(u / .65f));
            _coachHand.anchoredPosition = dir * Mathf.Lerp(-130f, 150f, k) + new Vector2(36f, -70f);   // the fingertip draws the stroke
            _coachHand.localScale = Vector3.one * (u < .12f ? Mathf.Lerp(1.15f, .95f, u / .12f) : .95f);   // pressed down at the start
            _coachArrow.anchoredPosition = dir * 30f;
            _coachArrow.localEulerAngles = new Vector3(0, 0, m == CoachMove.Left ? 90f : m == CoachMove.Right ? -90f : m == CoachMove.Slide ? 180f : 0f);
            _coachStroke.alpha = u < .1f ? u / .1f : u > .82f ? Mathf.Max(0, (1 - u) / .18f) : 1f;
        }

        // ------------------------------------------------------------------ 47: the slow-motion replay of the last knock

        ReplayStepper _hrStep; bool _hitReplay, _hitReplayDone, _hrCapture; int _hrHits; float _hrT;
        Vector3 _hrKid, _hrMom; EndlessDirector _hrOrigBefore; Text _hrBadge, _hrSkip;

        /// Top of OnCaughtEndless: true when the slow-motion replay starts (the offer or the ending follow it).
        bool FeelHitReplay()
        {
            if (_hitReplayDone || _e == null || _chase != null || _replaying || !_e.Caught || _e.Won || _e.Recording == null) return false;
            if (Pilot != null) return false;   // the CI captures' autopilot keeps its old timing (HitReplayForCapture shows it on purpose)
            if (!HitReplay.Window(_lastHitTick, _e.Ticks, out var from, out var to)) return false;
            return StartHitReplay(from, to, false);
        }

        bool StartHitReplay(int from, int to, bool capture)
        {
            int si = _feelSamples.FindIndex(s => s.Tick >= from);
            if (si < 0) return false;
            var sample = _feelSamples[si];
            var fresh = FeelReplayDirector();
            if (fresh == null) return false;
            var st = HitReplay.Stepper(fresh, _e.Recording);
            st.StepTo(sample.Tick);
            if (st.Director.Ticks != sample.Tick || !HitReplay.Matches(sample.Hits, st.Director.Hits, sample.Lane, st.Director.Runner.Lane, sample.Gap, st.Director.Gap))
            {
                Debug.Log("[MomNext] slow-motion replay skipped: the run could not be rebuilt exactly");
                return false;
            }
            _hrOrigBefore = _origE; _origE = _e; _hrStep = st; _e = st.Director;
            _replayTick = sample.Tick; _replayEnd = to; _hrHits = st.Director.Hits; _hrT = 0; _hrCapture = capture;
            _hrKid = Kid.position; _hrMom = Mom.position;
            ReleaseAllViews(); if (Street) Street.Clear();
            if (_ghostView) _ghostView.gameObject.SetActive(false);
            CoachShow(CoachMove.None);
            KidRig.Play("Run"); MomRig.Play("Run");
            _hitReplay = _replaying = true; _running = true;
            ReplayBadge(true);
            return true;
        }

        /// The director as the live run was set up: the same street (endless seed or stage), hero, upgrades, pet, season, boost.
        EndlessDirector FeelReplayDirector()
        {
            var live = _e; EndlessDirector d;
            if (live.AfterStory) return null;
            if (InStage)
            {
                var def = CampaignBook.Get(_stageId);
                if (def == null) return null;
                d = new EndlessDirector(new StagePlan(def, _stageHard)) { MaxRevives = live.MaxRevives, ReviveGrace = live.ReviveGrace };
            }
            else d = new EndlessDirector(_runSeed);
            d.Girl = live.Girl; d.PowersOn = live.PowersOn;
            if (!string.IsNullOrEmpty(live.HeroId)) d.ApplyHero(HeroCatalog.Find(live.HeroId));
            if (!live.Upg.Equals(default(Upgrades))) d.ApplyUpgrades(live.Upg);
            if (live.Pet != PetKind.None) d.SetPet(live.Pet);
            d.ActiveSeason = live.ActiveSeason; d.LevelBonus = live.LevelBonus;
            if (live.Boosted) d.FirstRunBoost();
            return d;
        }

        /// UpdateEndless while the slow-motion replay runs: steps it; false when it has ended (the caller returns).
        bool Feel2ReplayStep(float dt)
        {
            _hrT += Time.unscaledDeltaTime;
            float pace = _replayEnd - _replayTick < 70 ? HitReplay.Pace * .6f : HitReplay.Pace;   // slowest right at the knock
            _replayTick += dt * 120f * pace;
            _hrStep.StepTo(Mathf.Min((int)_replayTick, _replayEnd));
            var d = _hrStep.Director;
            if (d.Hits > _hrHits)
            {   // the knock: a beat, the sound, and what it was
                _hrHits = d.Hits;
                Sfx("hit", .8f); if (CamRig) CamRig.Shake(.4f); if (Fx) Fx.Hit(Kid.position, d.Speed);
                string cause = d.LossCause;
                Hud.SetCue(!string.IsNullOrEmpty(cause) && UiText.Has("haz_" + cause, _lang) ? UiText.Format("feel_replay_by", _lang, UiText.Get("haz_" + cause, _lang)) : UiText.Get("feel_replay_what", _lang), 2.2f);
            }
            if (_hrT > .35f && Tapped()) { EndHitReplay(); return false; }
            if (_replayTick >= _replayEnd + 30 || (d.Finished && _replayTick >= d.Ticks + 30)) { EndHitReplay(); return false; }
            return true;
        }

        void EndHitReplay()
        {
            _hitReplay = _replaying = false;
            _e = _origE; _origE = _hrOrigBefore; _hrStep = null;
            ReplayBadge(false);
            ReleaseAllViews(); if (Street) Street.Clear();
            _z = _zBase + (float)_e.Distance;   // the street as it was at the catch
            Kid.position = _hrKid; Mom.position = _hrMom;
            var plan = _e.Plan;
            if (Street) Street.Sync(plan, _e.Distance, _zBase);
            SyncHazards(_e.Hazards, 0, h => plan.VisualHeightAt(h.At));
            if (_hrCapture) { _hrCapture = false; return; }   // a capture: the live run goes on
            KidRig.Play("Stumble"); MomRig.Play("Idle");
            _hitReplayDone = true;
            OnCaughtEndless();   // the second-chance offer or the ending, as if it had just happened
            _hitReplayDone = false;
        }

        void ReplayBadge(bool on)
        {
            if (_hrBadge == null && on)
            {
                var safe = Hud && Hud.StartPanel ? Hud.StartPanel.transform.parent : null;
                if (safe == null) return;
                _hrBadge = UiKit.Title(safe, "ReplayBadge", new Vector2(.06f, .8f), new Vector2(.94f, .86f), 58, new Color(1f, .35f, .3f));
                _hrSkip = UiKit.Txt(safe, "ReplaySkip", new Vector2(.1f, .08f), new Vector2(.9f, .13f), 38, TextAnchor.MiddleCenter, Color.white);
                _hrBadge.raycastTarget = _hrSkip.raycastTarget = false;
            }
            if (_hrBadge == null) return;
            _hrBadge.gameObject.SetActive(on); _hrSkip.gameObject.SetActive(on);
            if (!on) return;
            _hrBadge.transform.SetAsLastSibling(); _hrSkip.transform.SetAsLastSibling();
            ArabicLabel.Set(_hrBadge, "● " + UiText.Get("feel_replay", _lang));
            ArabicLabel.Set(_hrSkip, UiText.Get("feel_replay_skip", _lang));
            UiTween.Pop(_hrBadge.transform, 0, .6f);
        }

        // ------------------------------------------------------------------ 48: today's free chance

        Button _feelFree; System.Action _feelFreeAct;

        /// Today's free chance can undo this catch (normal runs and stages; never daily routes or challenge codes).
        bool FeelDailyChanceOpen()
            => _e != null && _e.Caught && !_e.Won && !_daily && !_seededRun && _chase == null && !_replaying && Pilot == null
               && DailyChance.Available(PlayerPrefs.GetString(DailyChance.Key, ""), System.DateTime.Now);

        /// After ReviveView.Show: the free button on the card (and the paid ones hidden when the run's own revive is spent).
        bool FeelDailyShow(ReviveView view, EndlessDirector e, System.Action onFree, bool force = false)
        {
            if (view == null) return false;
            bool open = force || FeelDailyChanceOpen();
            var card = view.transform.Find("Card");
            if (card == null) return false;
            if (_feelFree == null && open)
            {
                _feelFree = UiKit.Btn(card, "FeelFree", new Vector2(.08f, .415f), new Vector2(.92f, .525f), new Color(.2f, .78f, .62f), 46);
                _feelFree.onClick.AddListener(() => _feelFreeAct?.Invoke());
            }
            if (_feelFree) _feelFree.gameObject.SetActive(open);
            var left = card.Find("Left"); if (left) left.gameObject.SetActive(!open);
            if (!open) return false;
            _feelFreeAct = onFree;
            UiKit.Label(_feelFree, UiText.Get("feel_daily_free", _lang));
            _feelFree.interactable = true;
            if (e != null && !e.CanRevive)
            {   // the run's own revive is spent: only today's chance (or no thanks)
                var ad = card.Find("Ad"); if (ad) ad.gameObject.SetActive(false);
                var coins = card.Find("Coins"); if (coins) coins.gameObject.SetActive(false);
            }
            UiTween.Pop(_feelFree.transform, .05f, .7f);
            return true;
        }

        void FeelDailyHide(ReviveView view)
        {
            _feelFreeAct = null;
            if (_feelFree) _feelFree.gameObject.SetActive(false);
            var card = view ? view.transform.Find("Card") : null;
            var left = card ? card.Find("Left") : null; if (left) left.gameObject.SetActive(true);
        }

        /// The free chance was taken: the catch is undone and today's chance is used.
        bool FeelUseDailyChance(EndlessDirector e)
        {
            if (e == null || !e.ReviveDaily()) return false;
            PlayerPrefs.SetString(DailyChance.Key, DailyChance.Day(System.DateTime.Now)); PlayerPrefs.Save();
            FeelHaptics.Pulse(BuzzKind.Win);
            return true;
        }

        // ------------------------------------------------------------------ the settings' rows

        internal bool MenuPerfOn => QualityTiers.PerfMode;
        internal void MenuPerfMode(bool on) { if (Tiers) Tiers.SetPerfMode(on); Hud.SetQuality(QualityTiers.Tier); if (Weather) Weather.Extras = QualityTiers.Extras; }
        /// «تعلّم وانت بتلعب»: the ghost hand teaches the next run again (it replaces the old training run).
        internal void MenuCoachAgain() { PlayerPrefs.SetInt(Coach.Key, 0); PlayerPrefs.Save(); }

        // ------------------------------------------------------------------ captures

        /// The ghost hand drawing one swipe (1 left, 2 right, 3 jump, 4 slide) over the running street. Call during a run.
        public void CoachHintForCapture(int move) { var m = (CoachMove)Mathf.Clamp(move, 1, 4); _coachShown = CoachMove.None; CoachShow(m); _coachAnim = .3f; CoachShow(m); }
        /// The slow-motion replay of the last knock, without a catch (the run goes on after it). Call during a run after a knock.
        public bool HitReplayForCapture() => _e != null && !_replaying && _lastHitTick > 0 && StartHitReplay(Mathf.Max(0, _lastHitTick - HitReplay.Before), Mathf.Min(_e.Ticks, _lastHitTick + HitReplay.After), true);
        /// The second-chance card with today's free chance on it. Call during a run.
        public void DailyChanceForCapture() { if (!EnsureCineUi()) return; _reviveUi.Show(_lang, Girl, true, 1, 3, false); FeelDailyShow(_reviveUi, _e, null, true); }
        /// Night now (the fog closes in to the fair radius) or rain now (the slippery street). The look and, for rain, the rules.
        public void NightForCapture() { if (Weather) { Weather.Cycle = false; Weather.SetClock(4f); } }
        public void RainForCapture() { if (_e != null) _e.Rain = true; }
        /// The chase music at this intensity (0..1) for the next frames.
        public void ChaseMusicForCapture(float k) { if (_runAudio) _runAudio.SetDanger(k); }
        public void PerfModeForCapture(bool on) => MenuPerfMode(on);
    }

    /// Every buzz of the game (fifty-list 44): the kind decides how long and how strong, one gate spaces them
    /// (Core/Feel.cs HapticRules, HapticGate), and nothing buzzes when the settings' vibration switch is off.
    /// Android 8+ gets a soft one-shot of the kind's strength; older phones a plain short buzz.
    public static class FeelHaptics
    {
        static readonly HapticGate _gate = new HapticGate();
#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject _vib; static int _sdk = -1; static bool _broken;
#endif

        public static void Pulse(BuzzKind k)
        {
            if (!GameSettings.Vibe || !_gate.Allow(k, Time.unscaledTime)) return;
            Send(HapticRules.Millis(k), HapticRules.Amplitude(k));
        }

        /// The endings' old buzz(ms): the kind that length stands for.
        public static void Millis(int ms) => Pulse(HapticRules.ForMillis(ms));

        static void Send(int ms, int amp)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (_broken) { if (amp >= 150) Handheld.Vibrate(); return; }
            try
            {
                if (_vib == null)
                {
                    using (var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    using (var act = up.GetStatic<AndroidJavaObject>("currentActivity"))
                        _vib = act.Call<AndroidJavaObject>("getSystemService", "vibrator");
                    using (var ver = new AndroidJavaClass("android.os.Build$VERSION")) _sdk = ver.GetStatic<int>("SDK_INT");
                }
                if (_vib == null) { _broken = true; return; }
                if (_sdk >= 26)
                {
                    using (var fx = new AndroidJavaClass("android.os.VibrationEffect"))
                    using (var eff = fx.CallStatic<AndroidJavaObject>("createOneShot", (long)ms, amp))
                        _vib.Call("vibrate", eff);
                }
                else _vib.Call("vibrate", (long)ms);
            }
            catch (System.Exception) { _broken = true; }
#elif UNITY_IOS && !UNITY_EDITOR
            if (amp >= 150) Handheld.Vibrate();
#endif
        }
    }
}
