using UnityEngine;

namespace MomNext
{
    /// Plays the Blender clips (Run, Jump, Slide, Stumble, LookBackLaugh, Throw, Idle) through an Animator when one is set up,
    /// or moves a placeholder procedurally so the scene still reads before the characters are imported.
    [DefaultExecutionOrder(100)]
    public sealed class CharacterRig : MonoBehaviour
    {
        public Animator Anim;
        /// How fast the planted foot moves back at normal rate in this model's Run clip, metres a second (momnext-animcheck:
        /// the kids' clips about 4.3, Mom's about 7.1). The clip plays at speed / NaturalRun so the feet keep up with the street,
        /// up to MaxRate, past which a faster cadence only reads as a blur.
        public float NaturalRun = 4.3f, MaxRate = 2.4f;
        /// Mom (ported from the codex-mom-v3 branch, Ahmad 18 Dec): her sprint clip plays at speed / RunDivisor between .9 and
        /// 1.6, the cadence that read as a real run there. 0 keeps the NaturalRun rule above.
        public float RunDivisor;
        string _state = ""; float _t;
        Transform _body;

        void Awake() { if (Anim == null) Anim = GetComponentInChildren<Animator>(); _body = transform.childCount > 0 ? transform.GetChild(0) : transform; KeepAnimating(Anim); FindBones(); }

        // ---- keeping the skeleton on its runner (codex RunAnchor) and on the ground while sliding ----
        // The Meshy clips carry the hips' own travel: the kids' Slide clip moves the hips almost 4 m forward over 1.5 s, and
        // with root motion off the body drifted up the street away from the runner, which from the chase camera read as a
        // slide in mid-air. Each frame after the animator the hips are held near their place over the runner, and while
        // sliding the lowest part of the body is brought down onto the street.
        Transform _hip; Transform[] _low = new Transform[0]; Vector3 _hipRest; bool _bonesFor; Animator _bonesAnim; int _slideLogs;
        void FindBones()
        {
            _bonesAnim = Anim; _hip = null; _low = new Transform[0];
            if (Anim == null) return;
            var all = Anim.GetComponentsInChildren<Transform>(true);
            foreach (var t in all) if (t.name.EndsWith("Hips", System.StringComparison.OrdinalIgnoreCase)) { _hip = t; break; }
            var low = new System.Collections.Generic.List<Transform>();
            foreach (var t in all)
            {
                var n = t.name;
                if (n.EndsWith("Foot") || n.EndsWith("ToeBase") || n.EndsWith("Hand") || n.EndsWith("Head") || n.EndsWith("Hips") || n.EndsWith("Leg") || n.EndsWith("ForeArm") || n.EndsWith("Spine")) low.Add(t);
            }
            _low = low.ToArray();
            _bonesFor = false;
        }

        void LateUpdate()
        {
            if (!HasClips || !Anim.isInitialized || Anim.speed == 0) return;
            if (_bonesAnim != Anim) FindBones();
            if (_hip == null) return;
            if (!_bonesFor) { _bonesFor = true; _hipRest = transform.InverseTransformPoint(_hip.position); }   // bind pose, before the first frame plays
            if (_state.StartsWith("Ride_")) return;   // RunnerBody seats the rider
            float k = Mathf.Clamp(Anim.transform.lossyScale.y, .3f, 3f);
            var p = transform.InverseTransformPoint(_hip.position);
            float lx = .085f * k, lz = .1f * k;
            p.x = _hipRest.x + Mathf.Clamp(p.x - _hipRest.x, -lx, lx);
            p.z = _hipRest.z + Mathf.Clamp(p.z - _hipRest.z, -lz, lz);
            _hip.position = transform.TransformPoint(p);
            if (_state != "Slide" && _state != "Roll") return;
            float ground = transform.position.y, lowest = float.MaxValue;
            foreach (var b in _low) if (b) lowest = Mathf.Min(lowest, b.position.y);
            float over = lowest - (ground + .06f * k);
            if (over > 0) _hip.position -= Vector3.up * Mathf.Min(over, .8f * k);
            if (_slideLogs < 4 && _t > .3f && _t < .35f) { _slideLogs++; Debug.Log("[MomNext] slide grounded " + name + " lowest above street " + (lowest - ground).ToString("F2") + " m, pulled down " + Mathf.Max(0, over).ToString("F2")); }
        }
        /// The runners are always on screen but their bounds can slip out of the phone's frustum (Mom at the bottom edge):
        /// a culled animator stops writing the skeleton and the acting layers on top pile up. Never cull the main cast.
        static void KeepAnimating(Animator a) { if (a) a.cullingMode = AnimatorCullingMode.AlwaysAnimate; }

        /// A new model was swapped in (HeroModels): play its clips from now on.
        public void Rebind(Animator a)
        {
            Anim = a; KeepAnimating(a); FindBones(); var s = _state; _state = "";
            if (a != null) { a.Rebind(); Play(string.IsNullOrEmpty(s) ? "Idle" : s, 0); }
        }

        /// The state the game last asked for ("Run" even when the model's run state has another name and only plays as the
        /// default), so the acting layers (MomRunPose, ThobeLift, KidLookBack) know she is running whatever the clip is called.
        public string State => _state;

        /// True when the model under this animator is running: by the rig's asked-for state when there is a rig, else by the clip.
        public static bool Running(Animator a, ref CharacterRig rig, ref bool looked)
        {
            if (!looked) { looked = true; rig = a ? a.GetComponentInParent<CharacterRig>() : null; }
            if (rig != null && rig.Anim == a) return (rig._state == "Run" || rig._state == "Sprint") && !a.IsInTransition(0);
            var st = a.GetCurrentAnimatorStateInfo(0);
            return (st.IsName("Run") || st.IsName("Sprint")) && !a.IsInTransition(0);
        }

        public bool Has(string state) => HasClips && Anim.HasState(0, Animator.StringToHash(state));

        public bool HasClips => Anim != null && Anim.runtimeAnimatorController != null;

        public void Play(string state, float fade = .08f)
        {
            if (state == _state) return;
            _state = state; _t = 0;
            if (HasClips && Anim.HasState(0, Animator.StringToHash(state))) Anim.CrossFadeInFixedTime(state, fade);
            else if (HasClips && Fallback(state) is string f && Anim.HasState(0, Animator.StringToHash(f))) Anim.CrossFadeInFixedTime(f, fade);
        }

        /// Older models (the classic boy, girl and Mom) have fewer clips: the nearest one stands in.
        static string Fallback(string s)
        {
            switch (s)
            {
                case "Sprint": case "Walk": return "Run";
                case "DoubleJump": case "FastDrop": return "Jump";
                case "Roll": return "Slide";
                case "Land": case "Recover": case "LaneLeft": case "LaneRight": return "Run";
                case "Laugh": case "Tease": case "LookBack": return "LookBackLaugh";
                case "Fall": case "Defeat": case "Ride_Crash": return "Stumble";
                case "Victory": case "Select": return "LookBackLaugh";
                case "Role": case "Sit": case "Wave": return "Idle";
            }
            return s.StartsWith("Ride_") ? "Idle" : null;   // a hero with no ride clip stands still on it and RunnerBody seats him (never runs through the bike)
        }

        public void Tick(float dt, float speed, float y, bool sliding)
        {
            _t += dt;
            // The run clips cover about 4 m/s at normal rate (measured by momnext-animcheck); the game runs 11 to 20 m/s, so at
            // the old speed/11 rate the feet slid along the ground like skates. Play faster with the speed, up to a cadence
            // that still reads as running rather than a blur.
            if (HasClips)
            {
                float natural = NaturalRun * Mathf.Clamp(Anim.transform.lossyScale.y, .5f, 2f);
                bool run = _state == "Run" || _state == "Sprint";
                Anim.speed = !run ? 1f : RunDivisor > 0 ? Mathf.Clamp(speed / RunDivisor, .9f, 1.6f) : Mathf.Clamp(speed / Mathf.Max(1f, natural), 1f, MaxRate);
                return;
            }
            // placeholder motion
            float bob = _state == "Run" ? Mathf.Abs(Mathf.Sin(_t * speed * .9f)) * .08f : 0;
            _body.localPosition = new Vector3(0, bob, 0);
            _body.localRotation = Quaternion.Euler(sliding ? -70 : _state == "Stumble" ? 20 * Mathf.Sin(_t * 20) : 0, _state == "LookBackLaugh" ? 150 * Mathf.Sin(Mathf.Min(1, _t) * Mathf.PI) : 0, 0);
        }
    }
}
