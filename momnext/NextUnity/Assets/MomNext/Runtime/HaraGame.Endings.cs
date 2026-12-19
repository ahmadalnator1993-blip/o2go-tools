using System.Collections;
using System.Collections.Generic;
using MomNext.Core;
using UnityEngine;

namespace MomNext
{
    /// Ported from the web game: the ten capture endings (EndingShots), the "Why is Mom chasing you?" intro before an
    /// endless run, the second-chance offer (rewarded ad or coins) and the slow-motion near miss.
    /// Hooks in HaraGame.cs: EndingScene plays when Mom catches the kid, OnCaughtEndless is called when endless is caught,
    /// OnRunStart at the end of StartEndless.
    public sealed partial class HaraGame : MonoBehaviour
    {
        /// Set by gameplay when the aunt / uncle joined this run's chase; they then gather round in the ending.
        /// (They are also detected from the run's own events, so the ending works without gameplay setting them.)
        [System.NonSerialized] public bool AuntJoined, UncleJoined;
        /// For captures and tests: play this ending next instead of the bag's (-1: the bag decides).
        public static int ForcedEnding = -1;

        const string EndBagKey = "momnext_endbag";
        EndingShots _shots; CineOverlay _cineUi; ReviveView _reviveUi; Transform _endSlipper;
        int _introReason = -1;

        // ------------------------------------------------------------------ hooks

        /// Endless was caught: offer a second chance when it can be had, else play the ending.
        void OnCaughtEndless()
        {
            if (InStage && _e.Won) { StartCoroutine(StageWin()); return; }   // the finish line (HaraGame.Campaign.cs)
            if (FeelHitReplay()) return;   // the knock that lost the run again in slow motion first; it calls back here (HaraGame.Feel2.cs)
            if (ReviveOffered()) StartCoroutine(ReviveFlow());
            else StartCoroutine(EndingScene(EndAfterCaught));
        }

        /// What follows the capture ending: the stage result in a stage, the endless result otherwise.
        void EndAfterCaught() { if (InStage) FinishStage(false); else FinishEndless(); }

        /// A new endless segment starts (menu, daily, challenge code, after the story, play-as-Mom).
        void OnRunStart()
        {
            Time.timeScale = 1f;
            if (_shots != null) { _shots.Cleanup(); _shots = null; }   // the last ending's rest pose ends before the new run is set up
            AuntJoined = UncleJoined = false; _introReason = -1;
            if (_e == null) return;
            ProgressRunStart();   // HaraGame.Progress.cs: the run's watcher, the mood wheel's head start and «الماما سامحتك»
            MetaRunStart();       // HaraGame.Meta.cs: the run's boxes, key and event tokens
            ShardsRunStart();     // HaraGame.Shards.cs: the basil-pot shards on the street and the player's street floor
            if (_chase == null) StartCoroutine(RunWatch(_e));
            // after three runs straight into the run; a quick retry (deep study #3) never waits for the intro either
            if (EnsureCineUi() && _chase == null && !_e.AfterStory && !_replaying && _progress.Runs < 3 && !QuickRestart) StartCoroutine(IntroPlay(_e));
        }

        // ------------------------------------------------------------------ the capture endings

        IEnumerator EndingScene(System.Action then)
        {
            _cine = true; _running = false;
            Time.timeScale = 1f;
            if (_shots != null) { _shots.Cleanup(); _shots = null; }
            if (!EnsureCineUi()) { then(); _cine = false; yield break; }
            var bag = EndingBag.Parse(PlayerPrefs.GetString(EndBagKey, ""));
            int idx = ForcedEnding >= 0 ? ForcedEnding % EndingShots.Count : bag.Next(n => Random.Range(0, n));
            PlayerPrefs.SetString(EndBagKey, bag.Serialize()); PlayerPrefs.Save();
            bool canSkip = true;   // deep study #3: a tap skips the ending from the very first run, so a retry is quick
            if (_music) _music.Pause();
            if (_heroHud) _heroHud.Hide();
            var s = _shots = NewShots();
            s.Begin(idx);
            _cineUi.BeginEnding(_lang, canSkip);
            SayAs("who_mom", UiText.Get("who_mom", _lang), EndingText.Get("v_gotcha", _lang, Girl));
            Buzz(60);
            var cam = CamRig.GetComponent<Camera>();
            float t = 0;
            while (!s.Done)
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, .05f); t += dt;
                s.Step(dt);
                if (s.JustHit)
                {
                    _cineUi.Impact(EndingText.Get("end_i_" + idx, _lang, Girl), EndingText.Get("end_m_" + idx, _lang, Girl));
                    SayAs("who_boy", UiText.Get(Girl ? "who_girl" : "who_boy", _lang), EndingText.Get("v_ouch", _lang, Girl));
                }
                _cineUi.Tick(dt, cam, s.HeadPos());
                if (canSkip && t > .15f && Tapped()) { s.SkipToEnd(); break; }
                yield return null;
            }
            _cineUi.Hide();
            bag.MarkSeen(); PlayerPrefs.SetString(EndBagKey, bag.Serialize()); PlayerPrefs.Save();
            if (_music) _music.UnPause();
            then();
            if (_introReason >= 0) Hud.AppendResult(EndingText.Format("because", _lang, Girl, EndingText.Get("reason_" + _introReason, _lang, Girl)));
            _cine = false;
            // the rest pose stays alive under the result screen (Mom telling him off, the aunt and uncle)
            while (!_running && _shown && _shots == s)
            {
                s.Step(Mathf.Min(Time.unscaledDeltaTime, .05f));
                yield return null;
            }
            if (_shots == s) { s.Cleanup(); _shots = null; }   // else OnRunStart already cleaned it up
        }

        EndingShots NewShots()
        {
            if (_endSlipper == null) _endSlipper = MakeEndSlipper();
            return new EndingShots
            {
                Kid = Kid, Mom = Mom, KidRig = KidRig, MomRig = MomRig,
                Cam = CamRig.transform, Camera = CamRig.GetComponent<Camera>(), Slipper = _endSlipper,
                Ground = CamRig.BaseY,
                AuntJoined = AuntJoined || Joined(EventKind.Aunt), UncleJoined = UncleJoined || Joined(EventKind.Uncle),
                StarMat = Art ? Art.Pickup : null,
                Sound = EndSound, Buzz = Buzz,
            };
        }

        /// Did an event of this kind start in the current endless run?
        bool Joined(EventKind k)
        {
            if (_e == null || _chase != null) return false;
            foreach (var ev in _e.Plan.Events) if (ev.Kind == k && ev.T0 <= _e.Clock) return true;
            return false;
        }

        void EndSound(string name, float vol)
        {
            if (name.StartsWith("say:"))
            {
                var who = name.Substring(4);
                SayAs("who_" + who, EndingText.Get("who_" + who, _lang), EndingText.Get("v_" + who, _lang, Girl));
                return;
            }
            Sfx(name, vol);
        }

        /// The turquoise flip-flop with the yellow strap (cast model "slipper"), larger than life so it reads in flight.
        Transform MakeEndSlipper()
        {
            var pivot = new GameObject("EndSlipper").transform;
            var g = HeroModels.Spawn("slipper", pivot, Vector3.zero);
            if (g != null)
            {
                g.transform.localScale = Vector3.one * 2.4f;
                var a = g.GetComponent<Animator>(); if (a) a.enabled = false;
            }
            else if (Art && Art.MSlipper) { var k = Instantiate(Art.MSlipper, pivot, false); k.transform.localPosition = Vector3.zero; }
            else
            {
                var c = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                var col = c.GetComponent<Collider>(); if (col) Destroy(col);
                c.transform.SetParent(pivot, false); c.transform.localScale = new Vector3(.25f, .12f, .55f); c.transform.localRotation = Quaternion.Euler(90, 0, 0);
                if (Art && Art.Slipper) c.GetComponent<Renderer>().sharedMaterial = Art.Slipper;
            }
            foreach (var r in pivot.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pivot.gameObject.SetActive(false);
            return pivot;
        }

        // ------------------------------------------------------------------ the second chance

        bool ReviveOffered()
        {
            if (_e == null || _chase != null || _replaying || _daily || _seededRun || !EnsureCineUi()) return false;   // equal rules on shared streets
            if (FeelDailyChanceOpen() && _e.Real >= ReviveRules.MinRunSeconds) return true;   // today's free chance (HaraGame.Feel2.cs)
            if (!_e.CanRevive || _e.Real < ReviveRules.MinRunSeconds) return false;
            return Monetize.RewardedReady || SorryRevive.CanPay(SweetStore.Jar, _e.ReviveCost);   // «بوس إيد أمك»: sweets or one ad
        }

        IEnumerator ReviveFlow()
        {
            _cine = true; _running = false;
            if (_music) _music.Pause();
            var e = _e;
            int cost = e.ReviveCost; var jar = SweetStore.Jar;
            _reviveUi.Show(_lang, Girl, Monetize.RewardedReady, cost, jar.Sweets, jar.FreeRevives > 0);
            _reviveUi.SetRun(e.DistanceMetres, _progress.BestDistance);   // «تيتا بتنقذك!»: this run against the best (ReviveView.cs)
            Buzz(80);
            int choice = 0; bool adBusy = false; float adWait = 0;
            FeelDailyShow(_reviveUi, e, () => { if (choice == 0 && !adBusy) choice = 3; });   // today's free chance (HaraGame.Feel2.cs)
            _reviveUi.OnAd = () =>
            {
                if (choice != 0 || adBusy) return;
                adBusy = true; _reviveUi.Busy(true);
                Monetize.ShowRewarded("revive", ok => { adBusy = false; if (choice == 0) choice = ok ? 1 : -2; });
            };
            _reviveUi.OnCoins = () => { if (choice == 0 && !adBusy && SorryRevive.CanPay(jar, cost)) choice = 2; };
            _reviveUi.OnNo = () => { if (choice == 0 && !adBusy) choice = -1; };
            float left = ReviveRules.OfferSeconds, t = 0;
            while (choice == 0)
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, .05f); t += dt;
                if (adBusy) { adWait += Time.unscaledDeltaTime; if (adWait > 120) { adBusy = false; choice = -2; } }   // no answer from the ad: give up
                else left -= dt;
                if (left <= 0 && !adBusy && choice == 0) choice = -1;
                _reviveUi.Tick(left / ReviveRules.OfferSeconds, left, dt);
                HoldCaughtPose(t);
                yield return null;
            }
            _reviveUi.Hide();
            _reviveUi.OnAd = _reviveUi.OnCoins = _reviveUi.OnNo = null;
            FeelDailyHide(_reviveUi);
            if (choice == 3) { if (_e == e && FeelUseDailyChance(e)) { ResumeAfterRevive(); yield break; } choice = -1; }
            if (choice == 2 && !SorryRevive.Pay(jar, cost)) choice = -1;   // the sweets (or the wheel's free kiss) pay
            if (choice == 2) SweetStore.Save();
            if (choice > 0 && _e == e && e.Revive()) { ResumeAfterRevive(); yield break; }
            if (KidRig.HasClips) KidRig.Anim.speed = 1;
            if (MomRig.HasClips) MomRig.Anim.speed = 1;
            if (choice == -2) Hud.SetCue(EndingText.Get("rev_wait", _lang), 1.6f);
            StartCoroutine(EndingScene(EndAfterCaught));
        }

        /// While the offer waits: the kid looks back, Mom wags her hand right behind.
        void HoldCaughtPose(float t)
        {
            KidRig.Play(KidRig.Has("LookBack") ? "LookBack" : "Idle");
            if (KidRig.HasClips) KidRig.Anim.speed = 1; else KidRig.Tick(Time.unscaledDeltaTime, 0, 0, false);
            MomScold(t);
        }

        void MomScold(float t)
        {
            if (MomRig.Has("Throw")) { MomRig.Play("Throw", 0); MomRig.Anim.speed = 0; MomRig.Anim.Play("Throw", 0, Mathf.PingPong(t * 1.8f, 1) * .55f); }
            else { MomRig.Play("Idle"); if (!MomRig.HasClips) MomRig.Tick(Time.unscaledDeltaTime, 0, 0, false); }
        }

        void ResumeAfterRevive()
        {
            if (MomRig.HasClips) MomRig.Anim.speed = 1;
            if (Fx) Fx.Land(Mom.position, Mom.position.y);
            _cine = false; _shown = false; _running = true; _input.Reset();
            KidRig.Play("Run"); MomRig.Play("Run");
            if (_music) _music.UnPause();
            Hud.SetCue(EndingText.Get("revived", _lang, Girl), 1.8f);
            SayAs("who_boy", UiText.Get(Girl ? "who_girl" : "who_boy", _lang), EndingText.Get("v_sorry", _lang, Girl));
            Sfx("yay", .8f); CamRig.Shake(.25f);
        }

        // ------------------------------------------------------------------ the intro

        /// "Why is Mom chasing you?": the reason card, the mess on the floor, Mom telling him off, then RUN!!! and the
        /// camera swings behind the kid. About 2.5 s; a tap skips it. The run's clock waits.
        IEnumerator IntroPlay(EndlessDirector e)
        {
            _cine = true;
            int reason = _introReason = Random.Range(0, IntroScene.Reasons);
            float g = e.Plan.VisualHeightAt(e.Distance);
            var kp = new Vector3(e.Runner.X, g, _z);
            Kid.position = kp; Kid.rotation = Quaternion.Euler(0, 151, 0); Kid.localScale = Vector3.one;
            Mom.position = kp + new Vector3(.15f, 0, -2.3f); Mom.rotation = Quaternion.Euler(0, 23, 0);
            var prop = IntroScene.Build(reason, kp + new Vector3(-1.15f, 0, -.55f), 0, Art ? Art.Limestone : null, out var sister);
            if (sister) sister.Play(sister.Has("Role") ? "Role" : "Idle");
            if (Street) Street.Sync(e.Plan, e.Distance, _zBase);
            SyncHazards(e.Hazards, 0, h => e.Plan.VisualHeightAt(h.At));
            CamRig.BaseY = g; BlobShadow.Ground = g;
            _cineUi.BeginIntro(EndingText.Get("intro_q", _lang), EndingText.Get("reason_" + reason, _lang, Girl));
            SayAs("who_mom", UiText.Get("who_mom", _lang), EndingText.Get("v_intro_" + Random.Range(0, 3), _lang, Girl));
            Sfx("warn", .7f);
            var cam = CamRig.transform; var camera = CamRig.GetComponent<Camera>();
            float momBack = 4f + e.Gap * .12f, t = 0; bool ran = false;
            Vector3 runPos = Vector3.zero; Quaternion runRot = Quaternion.identity;
            while (t < 2.5f && _e == e && _running)
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, .05f); t += dt;
                if (t < 1.6f)
                {
                    KidRig.Play(KidRig.Has("Defeat") ? "Defeat" : "Idle");
                    if (!KidRig.HasClips) KidRig.Tick(dt, 0, 0, false);
                    MomScold(t);
                    cam.position = kp + new Vector3(3.1f - t * .2f, 2.1f, 2.2f - t * .25f);
                    cam.rotation = Quaternion.LookRotation(kp + new Vector3(-.2f, 1f, -1f) - cam.position);
                }
                else
                {
                    if (!ran)
                    {
                        ran = true; runPos = cam.position; runRot = cam.rotation;
                        _cineUi.IntroRun(EndingText.Get("intro_run", _lang, Girl));
                        Sfx("swipe", .9f);
                        SayAs("who_boy", UiText.Get(Girl ? "who_girl" : "who_boy", _lang), EndingText.Get("v_didnt", _lang, Girl));
                        if (MomRig.HasClips) MomRig.Anim.speed = 1;
                    }
                    float k = Mathf.SmoothStep(0, 1, (t - 1.6f) / .9f);
                    Kid.rotation = Quaternion.Slerp(Kid.rotation, Quaternion.identity, Mathf.Min(1, dt * 8));
                    KidRig.Play("Run"); KidRig.Tick(dt, 11, 0, false);
                    MomRig.Play("Run"); MomRig.Tick(dt, 11, 0, false);
                    Mom.rotation = Quaternion.Slerp(Mom.rotation, Quaternion.identity, Mathf.Min(1, dt * 6));
                    // the kid pulls away: Mom drops back to her place in the chase
                    Mom.position = Vector3.Lerp(kp + new Vector3(.15f, 0, -2.3f), new Vector3(kp.x * .7f, g, kp.z - momBack), k);
                    var followPos = new Vector3(kp.x * .45f, g, kp.z) + CamRig.Offset;
                    var followLook = new Vector3(kp.x * .6f, 1.2f + g, kp.z + CamRig.LookAhead);
                    cam.position = Vector3.Lerp(runPos, followPos, k);
                    cam.rotation = Quaternion.Slerp(runRot, Quaternion.LookRotation(followLook - followPos), k);
                }
                if (sister && !sister.HasClips) sister.Tick(dt, 0, 0, false);
                _cineUi.Tick(dt, camera, Kid.position);
                if (t > .4f && Tapped()) break;
                yield return null;
            }
            Kid.rotation = Quaternion.identity; Mom.rotation = Quaternion.identity;
            if (MomRig.HasClips) MomRig.Anim.speed = 1;
            if (_running && _e == e) { KidRig.Play("Run"); MomRig.Play("Run"); }
            _cineUi.Hide();
            _input.Reset();
            if (_e == e) _cine = false;
            if (prop) Destroy(prop, 12f);
        }

        // ------------------------------------------------------------------ during the run

        /// Per run: notes the aunt and uncle joining, slows time for a beat on a near miss (the web game's slowmo(.45, .35)),
        /// and makes the kid blink while the revive's grace lasts.
        IEnumerator RunWatch(EndlessDirector e)
        {
            int near = e.NearMisses;
            bool blinking = false; var rends = new List<Renderer>();
            while (_e == e)
            {
                var ev = e.ActiveEvent;
                if (ev != null) { if (ev.Kind == EventKind.Aunt) AuntJoined = true; else if (ev.Kind == EventKind.Uncle) UncleJoined = true; }
                if (e.NearMisses > near)
                {
                    near = e.NearMisses;
                    if (_running && !_cine && !CamRig.ReducedMotion) StartCoroutine(SlowMo(.45f, .35f));
                }
                bool blink = e.Grace > 0 && _running && !_cine && !e.Finished;
                if (blink)
                {
                    if (!blinking) { rends.Clear(); foreach (var r in Kid.GetComponentsInChildren<Renderer>()) if (r.enabled) rends.Add(r); blinking = true; }
                    bool on = Mathf.Repeat(Time.unscaledTime * 10f, 1f) > .4f;
                    foreach (var r in rends) if (r) r.enabled = on;
                }
                else if (blinking) { foreach (var r in rends) if (r) r.enabled = true; blinking = false; }
                yield return null;
            }
            if (blinking) foreach (var r in rends) if (r) r.enabled = true;
        }

        IEnumerator SlowMo(float seconds, float f)
        {
            if (Time.timeScale < .99f) yield break;   // already slowed (or paused by someone else): leave it alone
            Time.timeScale = f;
            float t = 0;
            while (t < seconds) { t += Time.unscaledDeltaTime; yield return null; }
            if (Mathf.Approximately(Time.timeScale, f)) Time.timeScale = 1f;
        }

        // ------------------------------------------------------------------ helpers

        bool EnsureCineUi()
        {
            if (_cineUi != null) return true;
            Canvas canvas = Hud && Hud.ResultPanel ? Hud.ResultPanel.GetComponentInParent<Canvas>(true) : null;
            if (canvas == null) canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null) return false;
            canvas = canvas.rootCanvas;
            _cineUi = CineOverlay.Create(canvas);
            _reviveUi = ReviveView.Create(canvas);
            if (GetComponent<TimeScaleGuard>() == null) gameObject.AddComponent<TimeScaleGuard>();
            return true;
        }

        static bool Tapped() => Input.GetMouseButtonDown(0) || (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began);

        /// A short buzz on the phone (the web game's buzz(ms)).
        static void Buzz(int ms) => FeelHaptics.Millis(ms);   // one gate and the vibration switch for every buzz (HaraGame.Feel2.cs)
    }

    /// Time is never left slowed when the game object goes away (a scene reload in the middle of a slow-motion beat).
    sealed class TimeScaleGuard : MonoBehaviour
    {
        void OnDestroy() { Time.timeScale = 1f; }
    }
}
