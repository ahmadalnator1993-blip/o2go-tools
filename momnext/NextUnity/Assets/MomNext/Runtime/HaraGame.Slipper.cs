using System.Collections;
using MomNext.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MomNext
{
    /// Play as Mom: her turquoise slipper (Family.png), thrown from the big button at the bottom right (MomThrowHud),
    /// by a tap anywhere on the right 45% of the street, or with T on a keyboard (Y for the double). Three slippers in
    /// her hands, one back every MomChase.Reload; auto-aim sends each at the kid's lane, and the reticle on him says when
    /// it is a sure hit (green). Holding the button throws two at once. The first throw of the first Mom run comes with
    /// a short lesson: time slows to a fifth, a hand points at the button, and play goes on only once she throws.
    public sealed partial class HaraGame
    {
        const string MomTutKey = "momnext_mom_throw_tut";
        MomThrowHud _throwHud; Camera _throwCam;
        float _momThrowUntil, _kidHitUntil, _cueHoldUntil, _kidDodgeAt = -9f, _kidDodgeDir = 1f, _kidLaughUntil;
        bool _momTutPending, _momTutOn, _momTutForce; float _momTutStartedU, _momTutNextU; int _momTutStep;
        float _lastThrowSec; SlipperAim _momAim;
        Vector2 _tapStart; float _tapStartU; bool _tapDown;

        void ShowThrowButton(bool on)
        {
            if (on && _throwHud == null)
            {
                var safe = (RectTransform)Hud.StartPanel.transform.parent;
                _throwHud = MomThrowHud.Create(safe);
                _throwHud.transform.SetSiblingIndex(Mathf.Max(0, Hud.ResultPanel.transform.GetSiblingIndex()));   // under the result and the menus
                _throwHud.OnThrow = twin => ThrowSlipper(twin);
                _throwCam = CamRig ? CamRig.GetComponent<Camera>() : null;
                if (_throwCam == null) _throwCam = Camera.main;
            }
            if (!on) EndMomTut(false);
            if (_throwHud != null) _throwHud.Show(on);
        }

        /// From BeginAsMom: the lesson waits for the player's first Mom run (and for the capture's MomTutorialForCapture),
        /// and the kid's ride and excuse buttons stay away from the throw button.
        void MomThrowBegin()
        {
            _momTutPending = PlayerPrefs.GetInt(MomTutKey, 0) == 0;
            if (_chase != null) _chase.FirstThrowSure = _momTutPending || _momTutForce;
            _momTutOn = false; _momTutStep = 0; _lastThrowSec = 0; _kidDodgeAt = -9f; _tapDown = false;
            if (_stageHud) _stageHud.Hide();
            if (_heroHud) _heroHud.Hide();
        }

        /// The capture driver shows the lesson on demand (in a Mom run it starts at once, otherwise at the next one).
        internal void MomTutorialForCapture()
        {
            _momTutForce = true;
            if (_chase != null && _chase.Throws == 0) _chase.FirstThrowSure = true;
        }

        void StartMomTut()
        {
            _momTutOn = true; _momTutForce = false; _momTutStartedU = Time.unscaledTime;
            if (!Paused) Time.timeScale = .2f;
            _throwHud.ShowTutorial(true, _lang);
            Sfx("warn", .7f);
        }

        void EndMomTut(bool thrown)
        {
            if (!_momTutOn) return;
            _momTutOn = false;
            if (!Paused && !_resuming) Time.timeScale = 1f;
            if (_throwHud) _throwHud.ShowTutorial(false, _lang);
            if (!thrown) return;
            _momTutPending = false;
            PlayerPrefs.SetInt(MomTutKey, 1); PlayerPrefs.Save();
            _momTutStep = 1; _momTutNextU = Time.unscaledTime + 2f;   // next: how to get in his lane, then "throw on green"
        }

        /// Her own arm throws (MomRunPose) when the rig has one; otherwise the old Throw clip.
        void MomArmThrow()
        {
            if (!_momPoseLooked && Mom) { _momPoseLooked = true; _momPose = Mom.GetComponentInChildren<MomRunPose>(); }
            if (_momPose && _momPose.Live) _momPose.Throw();
            if (_look) _look.Glance();   // he hears her wind up and looks back
        }

        static bool KidSteady(RunnerSim r) => !r.Airborne && !r.Sliding && Mathf.Abs(r.X - RunRules.LaneX(r.Lane)) < .35f;

        void ThrowSlipper(bool twin)
        {
            if (_chase == null || _kidRun == null || !_running || _replaying || Paused) return;
            if (twin ? !_chase.CanDouble : !_chase.CanThrow)
            {
                if (!_chase.Finished) { Hud.CueKey("mom_empty", 1f); _cueHoldUntil = Time.time + 1f; if (_throwHud) _throwHud.Nudge(); }
                return;
            }
            var kr = _kidRun.Runner; int me = _e.Runner.Lane;
            var o = _chase.Throw(me, kr.Lane, KidSteady(kr), twin);
            if (o == SlipperOutcome.NotThrown) return;
            bool lesson = _momTutOn;
            EndMomTut(true);
            _lastThrowSec = _chase.Seconds;
            _momThrowUntil = Time.time + .45f;
            MomArmThrow();
            if (_weapons) _weapons.Throw("slipper");
            Sfx("swipe", .9f); Haptics.Buzz();
            if (o == SlipperOutcome.Dodged) { _kidDodgeAt = Time.time + MomRunPose.ReleaseAt + .18f; _kidDodgeDir = kr.Lane == 2 ? -1f : kr.Lane == 0 ? 1f : (me < 1 ? 1f : -1f); }
            StartCoroutine(SlipperFlight(o, true, twin, lesson, 0f));
            if (twin)
            {   // the second slipper flies at the lane next to his, where he would have stepped
                int side = kr.Lane == 1 ? (me <= 1 ? 0 : 2) : 1;
                StartCoroutine(SlipperFlight(o == SlipperOutcome.TooFar ? o : SlipperOutcome.Dodged, false, true, false, RunRules.LaneX(side)));
            }
        }

        IEnumerator SlipperFlight(SlipperOutcome o, bool main, bool twin, bool lesson, float sideX)
        {
            // the slipper stays in her raised hand through the wind-up, and only leaves it as her arm whips forward
            for (float w = 0; w < MomRunPose.ReleaseAt; w += Time.deltaTime) yield return null;
            Vector3 from = _momPose && _momPose.Live ? _momPose.HandPos : _weapons ? _weapons.Hand : Mom.position + Vector3.up * 1.4f;
            if (!main) from += Vector3.right * .25f;
            var s = HeroModels.Spawn("slipper", null, from);
            if (s == null)
            {
                s = GameObject.CreatePrimitive(PrimitiveType.Capsule); Destroy(s.GetComponent<Collider>());
                s.transform.localScale = new Vector3(.14f, .07f, .3f); s.GetComponent<Renderer>().material.color = new Color(.2f, .8f, .78f);
            }
            else s.transform.localScale = Vector3.one * 1.6f;
            s.transform.position = from; SlipperTrail(s.transform);
            bool hit = main && (o == SlipperOutcome.Perfect || o == SlipperOutcome.Hit);
            float laneX = Kid.position.x;   // where he was when it left her hand: a sidestep leaves it landing there
            float shortZ = Mom.position.z + MomChase.ThrowRange * .75f;
            float t = 0, dur = .42f;
            while (t < dur && s != null)
            {
                t += Time.deltaTime; float e = Mathf.Clamp01(t / dur);
                Vector3 to;
                if (!main) to = new Vector3(sideX, Kid.position.y + .05f, Kid.position.z - .4f);
                else if (hit) to = Kid.position + Vector3.up * 1.1f;
                else if (o == SlipperOutcome.TooFar) to = new Vector3(laneX, Mom.position.y + .05f, shortZ);
                else to = new Vector3(laneX, Kid.position.y + .05f, Kid.position.z - .3f);
                s.transform.position = Vector3.Lerp(from, to, e) + Vector3.up * Mathf.Sin(e * Mathf.PI) * 1.4f;
                s.transform.Rotate(900 * Time.deltaTime, 300 * Time.deltaTime, 0, Space.Self);
                yield return null;
            }
            if (main)
            {
                switch (o)
                {
                    case SlipperOutcome.Perfect:
                        _kidHitUntil = Time.time + .8f;
                        Sfx("smack", 1f); Haptics.Buzz(); HitStop(.08f); if (CamRig) CamRig.Shake(.35f);
                        if (Fx) Fx.Coin(Kid.position);
                        if (lesson) { Sfx("yay", .8f); if (Fx) { Fx.Coin(Kid.position + Vector3.up * .5f); Fx.Coin(Kid.position + Vector3.right * .4f); } }
                        Cue(twin ? "mom_double" : "mom_perfect", 1.4f);
                        break;
                    case SlipperOutcome.Hit:
                        _kidHitUntil = Time.time + .7f;
                        Sfx("smack", .9f); Haptics.Buzz();
                        Cue(twin ? "mom_double" : "mom_hit", 1.4f);
                        break;
                    case SlipperOutcome.Dodged:
                        _kidLaughUntil = Time.time + .9f; if (_look) _look.Taunt();
                        Sfx("thump", .7f); Cue("mom_dodge", 1.4f);
                        break;
                    default: Sfx("thump", .55f); Cue("mom_short", 1.4f); break;
                }
            }
            else Sfx("thump", .4f);
            if (s != null) Destroy(s, hit ? .05f : .8f);
        }

        void Cue(string key, float hold) { Hud.CueKey(key, hold); _cueHoldUntil = Time.time + hold; }

        /// Play as Mom's taps: a short, still tap on the right 45% of the street (not on a button) throws, instead of
        /// moving her a lane right. Swipes anywhere still move her. Called with the frame's swipe result.
        Act MomTapFilter(Act a)
        {
            if (_chase == null || _throwHud == null || !_running || _replaying) return a;
            bool began, ended; Vector2 p; int finger = -1;
            if (Input.touchCount > 0)
            {
                var t = Input.GetTouch(0); p = t.position; finger = t.fingerId;
                began = t.phase == TouchPhase.Began; ended = t.phase == TouchPhase.Ended;
                if (t.phase == TouchPhase.Canceled) _tapDown = false;
            }
            else { p = Input.mousePosition; began = Input.GetMouseButtonDown(0); ended = Input.GetMouseButtonUp(0); }
            if (began)
            {
                var es = EventSystem.current;
                bool overUi = es != null && (finger >= 0 ? es.IsPointerOverGameObject(finger) : es.IsPointerOverGameObject());
                _tapDown = !overUi; _tapStart = p; _tapStartU = Time.unscaledTime;
            }
            if (ended && _tapDown)
            {
                _tapDown = false;
                float dp = Screen.dpi > 0 ? Screen.dpi / 160f : Screen.height / 800f;
                bool tap = (p - _tapStart).magnitude < 12f * dp && Time.unscaledTime - _tapStartU < .25f;
                if (tap && _tapStart.x > Screen.width * .55f)
                {
                    ThrowSlipper(false);
                    return a == Act.Right ? Act.None : a;
                }
            }
            return a;
        }

        /// Each frame of the chase (from ChasePoses, after the kid is placed): the aim, the lesson, the button and the
        /// reticle, and the throw, stumble and sidestep poses over the running ones.
        void SlipperTick()
        {
            if (_throwHud == null || _chase == null || _kidRun == null) return;
            if (Input.GetKeyDown(KeyCode.T)) ThrowSlipper(false);
            if (Input.GetKeyDown(KeyCode.Y)) ThrowSlipper(true);
            var kr = _kidRun.Runner;
            _momAim = _chase.Aim(_e.Runner.Lane, kr.Lane, KidSteady(kr));

            // the lesson: at 3 s of the first Mom run (or when the capture asks), slow time until she throws
            if (!_momTutOn && !_chase.Finished && _running && (_momTutForce || (_momTutPending && _chase.Throws == 0 && _chase.Seconds >= 3f))) StartMomTut();
            if (_momTutOn && !Paused && !_resuming && Time.timeScale > .2f) Time.timeScale = .2f;
            if (_momTutStep == 1 && Time.unscaledTime >= _momTutNextU) { Cue("mom_tut_swipe", 2.4f); _momTutStep = 2; }
            else if (_momTutStep == 2 && _momAim == SlipperAim.Green) { Cue("mom_tut_green", 1.6f); _momTutStep = 3; _momTutNextU = Time.unscaledTime + 4f; }
            else if (_momTutStep == 3 && Time.unscaledTime >= _momTutNextU) { Cue("mom_tut_hold", 2.4f); _momTutStep = 0; }

            // the capture autopilot: after a beat in the lesson, then on green, or when she is about to reach him anyway
            if (Pilot != null && _chase.CanThrow && (_momTutOn ? Time.unscaledTime - _momTutStartedU > 2.5f : (_momAim == SlipperAim.Green || _chase.Gap < 4f)))
                ThrowSlipper(false);

            // no throw for 8 s with a slipper in hand and him in range: the button bounces once
            if (!_momTutOn && _chase.CanThrow && _momAim != SlipperAim.TooFar && _chase.Seconds - _lastThrowSec > 8f) { _lastThrowSec = _chase.Seconds; _throwHud.Nudge(); }

            _throwHud.Tick(_chase, _momAim, Kid.position + Vector3.up * 2.1f, _throwCam, _lang);

            if (Time.time < _momThrowUntil && !(_momPose && _momPose.Live) && MomRig.Has("Throw")) MomRig.Play("Throw", .05f);
            if (Time.time < _kidHitUntil) KidRig.Play("Stumble", .05f);
            else if (Time.time < _kidLaughUntil && KidRig.Has("LookBackLaugh")) KidRig.Play("LookBackLaugh", .05f);
            float dk = (Time.time - _kidDodgeAt) / .55f;   // the sidestep: out to the side and back, as the slipper lands where he was
            if (dk > 0 && dk < 1) Kid.position += Vector3.right * _kidDodgeDir * Mathf.Sin(dk * Mathf.PI) * 1.1f;
        }
    }
}
