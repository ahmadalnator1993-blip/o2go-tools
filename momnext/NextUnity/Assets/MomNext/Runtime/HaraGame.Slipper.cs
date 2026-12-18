using System.Collections;
using MomNext.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MomNext
{
    /// Play as Mom: her turquoise slipper (Family.png). A round button (or T on a keyboard) throws it once the kid is
    /// within MomChase.ThrowRange; in his lane it hits, he stumbles and she gains ground, anywhere else it lands beside
    /// him. A fresh slipper comes back to her hand after MomChase.ThrowCooldown (the button fills back up meanwhile).
    public sealed partial class HaraGame
    {
        Button _throwBtn; Image _throwFill; Text _throwCap; UiPulse _throwPulse;
        float _momThrowUntil, _kidHitUntil, _cueHoldUntil;

        void ShowThrowButton(bool on)
        {
            if (on && _throwBtn == null)
            {
                var safe = (RectTransform)Hud.StartPanel.transform.parent;
                _throwBtn = UiKit.IconBtn(safe, "SlipperThrow", "shoe", new Vector2(.70f, .15f), new Vector2(.96f, .31f), UiKit.Orange, UiText.Get("chase_throw", _lang), 30);
                var root = _throwBtn.transform.parent;
                _throwCap = root.Find("Caption") ? root.Find("Caption").GetComponent<Text>() : null;
                var ring = UiKit.Rect("Ring", _throwBtn.transform, Vector2.zero, Vector2.one).gameObject.AddComponent<Image>();
                ring.sprite = UiKit.Spr("ui_circle"); ring.type = Image.Type.Filled; ring.fillMethod = Image.FillMethod.Radial360;
                ring.fillOrigin = (int)Image.Origin360.Top; ring.color = new Color(0, 0, 0, .45f); ring.raycastTarget = false; ring.preserveAspect = true;
                _throwFill = ring;
                _throwPulse = _throwBtn.gameObject.AddComponent<UiPulse>(); _throwPulse.Amount = .07f; _throwPulse.Speed = 5f;
                _throwBtn.onClick.AddListener(ThrowSlipper);
            }
            if (_throwBtn != null) _throwBtn.transform.parent.gameObject.SetActive(on);
        }

        /// Her own arm throws (MomRunPose) when the rig has one; otherwise the old Throw clip.
        void MomArmThrow()
        {
            if (!_momPoseLooked && Mom) { _momPoseLooked = true; _momPose = Mom.GetComponentInChildren<MomRunPose>(); }
            if (_momPose && _momPose.Live) _momPose.Throw();
            if (_look) _look.Glance();   // he hears her wind up and looks back
        }

        void ThrowSlipper()
        {
            if (_chase == null || !_running || _replaying) return;
            if (!_chase.CanThrow)
            {
                if (_chase.ThrowReadyIn <= 0 && !_chase.Finished) { Hud.CueKey("chase_throw_near", 1.2f); _cueHoldUntil = Time.time + 1.2f; }
                return;
            }
            bool same = _kidRun != null && _kidRun.Runner.Lane == _e.Runner.Lane;
            bool hit = _chase.Throw(same);
            _momThrowUntil = Time.time + .45f;
            MomArmThrow();
            if (_weapons) _weapons.Throw("slipper");
            Sfx("swipe", .9f); Haptics.Buzz();
            StartCoroutine(SlipperFlight(hit));
        }

        IEnumerator SlipperFlight(bool hit)
        {
            // the slipper stays in her raised hand through the wind-up, and only leaves it as her arm whips forward
            for (float w = 0; w < MomRunPose.ReleaseAt; w += Time.deltaTime) yield return null;
            Vector3 from = _momPose && _momPose.Live ? _momPose.HandPos : _weapons ? _weapons.Hand : Mom.position + Vector3.up * 1.4f;
            var s = HeroModels.Spawn("slipper", null, from);
            if (s == null)
            {
                s = GameObject.CreatePrimitive(PrimitiveType.Capsule); Destroy(s.GetComponent<Collider>());
                s.transform.localScale = new Vector3(.14f, .07f, .3f); s.GetComponent<Renderer>().material.color = new Color(.2f, .8f, .78f);
            }
            else s.transform.localScale = Vector3.one * 1.6f;
            s.transform.position = from; SlipperTrail(s.transform);
            float t = 0, dur = .42f;
            while (t < dur && s != null)
            {
                t += Time.deltaTime; float e = Mathf.Clamp01(t / dur);
                Vector3 to = hit ? Kid.position + Vector3.up * 1.1f : Kid.position + new Vector3(Kid.position.x > 0 ? -1.6f : 1.6f, .05f, -.6f);
                s.transform.position = Vector3.Lerp(from, to, e) + Vector3.up * Mathf.Sin(e * Mathf.PI) * 1.4f;
                s.transform.Rotate(900 * Time.deltaTime, 300 * Time.deltaTime, 0, Space.Self);
                yield return null;
            }
            if (hit)
            {
                _kidHitUntil = Time.time + .7f;
                Sfx("smack", 1f); Haptics.Buzz();
                Hud.CueKey("chase_slipper_hit", 1.4f); _cueHoldUntil = Time.time + 1.4f;
            }
            else { Sfx("thump", .7f); Hud.CueKey("chase_slipper_miss", 1.2f); _cueHoldUntil = Time.time + 1.2f; }
            if (s != null) Destroy(s, hit ? .05f : .8f);
        }

        /// Each frame of the chase: the button's state and the throw and stumble poses over the running ones.
        void SlipperTick()
        {
            if (_throwBtn == null || _chase == null) return;
            if (Input.GetKeyDown(KeyCode.T)) ThrowSlipper();
            bool ready = _chase.CanThrow;
            // the capture autopilot throws when he is in Mom's lane, or when she is about to reach him anyway
            if (Pilot != null && ready && _kidRun != null && (_kidRun.Runner.Lane == _e.Runner.Lane || _chase.Gap < 4f)) { ThrowSlipper(); ready = _chase.CanThrow; }
            _throwBtn.interactable = !_chase.Finished;
            if (_throwFill) _throwFill.fillAmount = _chase.ThrowReadyIn > 0 ? _chase.ThrowReadyIn / MomChase.ThrowCooldown : ready ? 0 : 1f;
            if (_throwPulse) _throwPulse.enabled = ready;
            if (_throwCap) _throwCap.color = ready ? Color.white : new Color(1, 1, 1, .6f);
            if (Time.time < _momThrowUntil && !(_momPose && _momPose.Live) && MomRig.Has("Throw")) MomRig.Play("Throw", .05f);
            if (Time.time < _kidHitUntil) KidRig.Play("Stumble", .05f);
        }
    }
}
