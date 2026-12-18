using System.Linq;
using UnityEngine;

namespace MomNext
{
    /// Mom's comic chase run (Ahmad, 18 Dec): the left hand holds the hem of her prayer gown up (ThobeLift, side "Left"),
    /// the right arm is raised high with the slipper and swings it forward and back in time with her steps, and her body
    /// waddles from side to side with a bobbing head. Applied over the Run clip after the animator, so any Mom model with a
    /// humanoid-named skeleton gets it; it eases out for every other state (throw, idle, stumble).
    [DefaultExecutionOrder(160)]
    public sealed class MomRunPose : MonoBehaviour
    {
        CharacterRig _rig; bool _rigLooked, _told;
        Animator _anim; Transform _root, _arm, _elbow, _hand, _spine, _chest, _head, _hips;
        float _amount, _scale = 1; bool _ready;
        PoseGuard[] _guards = new PoseGuard[0];
        /// Set by the game while Mom jumps an obstacle: the arms keep their pose over the Jump clip.
        public bool Airborne;
        /// 0..1 extra fury (Mom close behind or just after a knock): faster, wider swings.
        public float Fury;
        /// A slipper throw done by her own arm: wind back over the shoulder, whip forward, let go at ReleaseAt, follow through.
        public const float ReleaseAt = .24f, ThrowLen = .55f;
        float _throwAt = -10;
        public bool Live => _ready && enabled;
        public bool Throwing => Time.time - _throwAt < ThrowLen;
        public void Throw() { _throwAt = Time.time; }
        /// Where the slipper is right now (the hand bone), for the flight to start from at the moment she lets go.
        public Vector3 HandPos => _hand != null ? _hand.position : transform.position + Vector3.up * 1.5f;

        /// The way she runs: her own facing flattened (the street runs along +z); never the parent's, which may be turned.
        Vector3 RunFwd()
        {
            var f = Vector3.ProjectOnPlane(_hips ? _root.forward : Vector3.forward, Vector3.up);
            return f.sqrMagnitude < .01f ? Vector3.forward : f.normalized;
        }

        public static MomRunPose Attach(GameObject model)
        {
            if (model == null) return null;
            return model.GetComponent<MomRunPose>() ?? model.AddComponent<MomRunPose>();
        }

        void Start()
        {
            _anim = GetComponent<Animator>(); _root = transform;
            var bones = GetComponentsInChildren<Transform>(true);
            Transform Bone(params string[] keys)
            {
                foreach (var k in keys)
                {
                    var b = bones.FirstOrDefault(x => x.name.EndsWith(k, System.StringComparison.OrdinalIgnoreCase));
                    if (b != null) return b;
                }
                return null;
            }
            _hips = Bone("Hips"); _arm = Bone("RightArm"); _elbow = Bone("RightForeArm"); _hand = Bone("RightHand");
            _spine = Bone("Spine01", "Spine1", "Spine"); _chest = Bone("Spine02", "Spine2", "Chest"); _head = Bone("Head");
            _ready = _anim && _arm && _elbow && _hand && _hips;
            Debug.Log("[MomNext] MomRunPose on " + name + " ready=" + (_anim && _arm && _elbow && _hand && _hips) + " arm=" + (_arm ? _arm.name : "-") + " runState=" + (_anim && _anim.HasState(0, Animator.StringToHash("Run"))));
            if (!_ready) { enabled = false; return; }
            // never let the animator stop under her: a frozen skeleton makes every acting layer pile up and spin
            _anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            foreach (var sm in GetComponentsInChildren<SkinnedMeshRenderer>(true)) sm.updateWhenOffscreen = true;
            _guards = new[] { _spine, _chest, _head, _arm, _elbow, _hand }.Where(b => b != null).Select(b => new PoseGuard(b)).ToArray();
            var hd = _head ? _head : _hand;
            _scale = Mathf.Max(.3f, (_root.InverseTransformPoint(hd.position).y - _root.InverseTransformPoint(_hips.position).y) / .75f);
        }

        void LateUpdate()
        {
            if (!_ready || !_anim.isInitialized) return;
            if (!_told && Time.timeSinceLevelLoad > 8) { _told = true; Debug.Log("[MomNext] MomRunPose running=" + CharacterRig.Running(_anim, ref _rig, ref _rigLooked) + " rig=" + (_rig ? _rig.State : "none") + " amount=" + _amount); }
            var st = _anim.GetCurrentAnimatorStateInfo(0);
            bool running = CharacterRig.Running(_anim, ref _rig, ref _rigLooked) || Airborne;
            float tt = Time.time - _throwAt; bool throwing = tt < ThrowLen;
            _amount = Mathf.MoveTowards(_amount, running || throwing ? 1 : 0, Time.deltaTime * (throwing ? 30 : 6));
            for (int i = 0; i < _guards.Length; i++) _guards[i].Begin();
            if (_amount <= 0) { for (int i = 0; i < _guards.Length; i++) _guards[i].End(); return; }
            Pose(st, tt, throwing);
            for (int i = 0; i < _guards.Length; i++) _guards[i].End();
        }

        void Pose(AnimatorStateInfo st, float tt, bool throwing)
        {
            float ph = st.normalizedTime * Mathf.PI * 2;           // one clip loop = two steps
            float step = Mathf.Sin(ph * 2), swing = Mathf.Sin(ph * 2 + .6f);
            Vector3 up = Vector3.up, fwd = RunFwd(), right = Vector3.Cross(up, fwd);
            float fury = Mathf.Clamp01(Fury);

            // waddle: the whole upper body rolls from foot to foot and leans into the chase
            if (_spine) _spine.rotation = Quaternion.AngleAxis(step * (6 + 3 * fury) * _amount, fwd) * Quaternion.AngleAxis((5 + 3 * fury) * _amount, right) * _spine.rotation;
            if (_chest) _chest.rotation = Quaternion.AngleAxis(-step * 4 * _amount, up) * _chest.rotation;
            if (_head) _head.rotation = Quaternion.AngleAxis(-step * 5 * _amount, fwd) * _head.rotation;

            // the slipper arm: high over her head, swinging forward and back like she's about to throw it
            var shoulder = _arm.position;
            var wish = shoulder + (up * .38f + right * .1f + fwd * (.06f + swing * (.16f + .08f * fury))) * _scale;
            float flick = swing * 8;
            if (throwing)
            {   // wind-up behind her head, the whip forward past her face, the follow-through down, back to carrying it high
                Vector3 back = up * .42f + right * .14f - fwd * .3f, out_ = up * .22f + right * .06f + fwd * .5f, down = up * .02f + right * .1f + fwd * .36f;
                Vector3 o = tt < .18f ? Vector3.Lerp(up * .38f + right * .1f, back, Mathf.SmoothStep(0, 1, tt / .18f))
                          : tt < .3f ? Vector3.Lerp(back, out_, Mathf.SmoothStep(0, 1, (tt - .18f) / .12f))
                          : tt < .4f ? Vector3.Lerp(out_, down, (tt - .3f) / .1f)
                          : Vector3.Lerp(down, up * .38f + right * .1f, (tt - .4f) / (ThrowLen - .4f));
                wish = shoulder + o * _scale;
                flick = tt < .18f ? -30 : tt < .3f ? 35 : 10;
                if (_chest) _chest.rotation = Quaternion.AngleAxis(tt < .18f ? 14 : -10, up) * _chest.rotation;   // the shoulders turn into it
            }
            float upper = Vector3.Distance(shoulder, _elbow.position), lower = Vector3.Distance(_hand.position, _elbow.position);
            if (upper < .01f || lower < .01f) return;
            var axis = (wish - shoulder).normalized;
            float len = Mathf.Clamp(Vector3.Distance(shoulder, wish), Mathf.Abs(upper - lower) + .002f, upper + lower - .002f);
            float along = (upper * upper - lower * lower + len * len) / (2 * len);
            var bend = Vector3.ProjectOnPlane(right - fwd * .4f, axis).normalized;
            var joint = shoulder + axis * along + bend * Mathf.Sqrt(Mathf.Max(0, upper * upper - along * along));
            _arm.rotation = Quaternion.Slerp(_arm.rotation, Quaternion.FromToRotation(_elbow.position - shoulder, joint - shoulder) * _arm.rotation, _amount);
            _elbow.rotation = Quaternion.Slerp(_elbow.rotation, Quaternion.FromToRotation(_hand.position - _elbow.position, shoulder + axis * len - _elbow.position) * _elbow.rotation, _amount);
            // the wrist flicks the slipper at the top of each swing
            _hand.rotation = Quaternion.AngleAxis(flick * _amount, right) * _hand.rotation;
        }
    }
}
