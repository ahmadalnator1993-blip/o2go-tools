using UnityEngine;

namespace MomNext
{
    /// The kid hanging from a washing line or zipping down a wire (Ahmad, 19 Dec: «الولد لما يتشعلق في حبل هو ما بمسك بإيديه،
    /// بيمشي عليه مشي. لازم الحبل يكون ماسكه بإيديه التنتين»): after the animator and the other acting layers, the body is lifted
    /// so the shoulders hang right under the rope, both arms reach up and both hands close on it (hand over hand along a line,
    /// side by side on the wire's handle), the body swings like a pendulum under it and the legs dangle. Only the picture: the
    /// rules keep the feet where Core says (RunRules.LineReach under the rope).
    [DefaultExecutionOrder(175)]
    public sealed class KidHangPose : MonoBehaviour
    {
        public enum Grip { Line, Wire }
        /// Set by the game every frame: hanging now, how, and the rope's world height over the kid.
        public bool Active; public Grip Mode; public float RopeY;
        /// Off on reduced motion: no pendulum swing, no kicking legs.
        public bool Reduced;

        Animator _anim; Transform _basis, _hip, _head;
        readonly RunnerBody.Chain[] _arms = new RunnerBody.Chain[2], _legs = new RunnerBody.Chain[2];
        readonly Transform[] _hands = new Transform[2];
        PoseGuard _hipGuard, _headGuard; readonly PoseGuard[] _handGuards = new PoseGuard[2];
        float _w, _t; bool _ready, _told;

        /// The hands' world positions this frame (for the wire's handle and the tests in the capture).
        public Vector3 HandL => _hands[0] ? _hands[0].position : transform.position;
        public Vector3 HandR => _hands[1] ? _hands[1].position : transform.position;
        public float Weight => _w;

        public static KidHangPose Attach(GameObject model, Transform basis)
        {
            if (!model) return null;
            var p = model.GetComponent<KidHangPose>();
            if (p == null) p = model.AddComponent<KidHangPose>();
            p._basis = basis;
            return p;
        }

        void Start()
        {
            _anim = GetComponent<Animator>();
            if (!_basis) _basis = transform.parent ? transform.parent : transform;
            var nodes = GetComponentsInChildren<Transform>(true);
            Transform Bone(string s) { foreach (var t in nodes) if (t.name.EndsWith(s, System.StringComparison.OrdinalIgnoreCase)) return t; return null; }
            _hip = Bone("Hips"); _head = Bone("Head");
            for (int i = 0; i < 2; i++)
            {
                string side = i == 0 ? "Left" : "Right";
                _arms[i] = new RunnerBody.Chain { First = Bone(side + "Arm"), Mid = Bone(side + "ForeArm"), Last = Bone(side + "Hand") };
                _legs[i] = new RunnerBody.Chain { First = Bone(side + "UpLeg"), Mid = Bone(side + "Leg"), Last = Bone(side + "Foot") };
                _hands[i] = _arms[i].Last;
                _handGuards[i] = new PoseGuard(_hands[i]);
            }
            _hipGuard = new PoseGuard(_hip); _headGuard = new PoseGuard(_head);
            _ready = _anim && _hip && _arms[0].First && _arms[0].Mid && _arms[0].Last && _arms[1].First && _arms[1].Mid && _arms[1].Last;
            if (!_ready) Debug.Log("[MomNext] KidHangPose on " + name + ": bones not found, hanging keeps the clip's pose");
        }

        void LateUpdate()
        {
            if (!_ready || !_anim || !_anim.isInitialized) return;
            float dt = Time.deltaTime; if (dt <= 0) return;
            _w = Mathf.MoveTowards(_w, Active ? 1f : 0f, dt * 9f);
            _hipGuard.Begin(); _headGuard.Begin(); _handGuards[0].Begin(); _handGuards[1].Begin();
            if (_w > .001f) { _t += dt; Pose(); }
            _hipGuard.End(); _headGuard.End(); _handGuards[0].End(); _handGuards[1].End();
        }

        void Pose()
        {
            Vector3 up = Vector3.up;
            Vector3 fwd = Vector3.ProjectOnPlane(_basis ? _basis.forward : Vector3.forward, up);
            if (fwd.sqrMagnitude < .01f) fwd = Vector3.forward;
            fwd.Normalize();
            Vector3 right = Vector3.Cross(up, fwd);
            var at = _basis ? _basis.position : transform.position;
            var rope = new Vector3(at.x, RopeY, at.z);
            bool line = Mode == Grip.Line;

            // where each hand closes on the rope: hand over hand along a line, side by side on the wire's handle
            var target = new Vector3[2];
            for (int i = 0; i < 2; i++)
            {
                float sd = i == 0 ? -1 : 1;
                float along = line ? (Reduced ? .06f + .08f * i : .1f + .1f * Mathf.Sin(_t * 6.2f + i * Mathf.PI)) : .05f;
                target[i] = rope + fwd * along + right * sd * (line ? .03f : .07f);
            }

            // lift the body so both shoulders hang under the rope, within the arm's reach (nearly straight arms)
            float lift = float.MaxValue;
            for (int i = 0; i < 2; i++)
            {
                var sh = _arms[i].First.position;
                float reach = ((_arms[i].First.position - _arms[i].Mid.position).magnitude + (_arms[i].Mid.position - _arms[i].Last.position).magnitude) * .95f;
                var d = target[i] - sh; float hz = new Vector2(d.x, d.z).magnitude;
                float v = hz < reach ? Mathf.Sqrt(reach * reach - hz * hz) : 0f;
                lift = Mathf.Min(lift, target[i].y - v - sh.y);
            }
            float k = Mathf.Clamp(_basis ? _basis.lossyScale.y : 1f, .3f, 3f);
            lift = Mathf.Clamp(lift, -.8f * k, 1.6f * k);
            _hip.position += up * (lift * _w);
            if (!_told) { _told = true; Debug.Log("[MomNext] KidHangPose " + name + " mode=" + Mode + " lift=" + lift.ToString("F2") + " rope=" + RopeY.ToString("F2")); }

            // the body swings under the rope like a pendulum (the line), or leans back holding on (the wire)
            float swing = line ? (Reduced ? 0f : Mathf.Sin(_t * 3.1f) * 7f) : -12f + (Reduced ? 0f : Mathf.Sin(_t * 11f) * 1.5f);
            var q = Quaternion.AngleAxis(swing * _w, right);
            _hip.position = rope + q * (_hip.position - rope);
            _hip.rotation = q * _hip.rotation;

            // both arms up, elbows a little out to the sides and back, both hands on the rope
            for (int i = 0; i < 2; i++)
            {
                float sd = i == 0 ? -1 : 1;
                _arms[i].Aim(target[i], right * sd - fwd * .35f, _w);
                if (_hands[i]) _hands[i].rotation = Quaternion.AngleAxis(-22f * _w, right) * _hands[i].rotation;   // fingers curl over it
            }

            // the legs hang: walking in the air under a line, together and forward on the wire
            for (int i = 0; i < 2; i++)
            {
                if (!_legs[i].First || !_legs[i].Mid || !_legs[i].Last) continue;
                float sd = i == 0 ? -1 : 1;
                var hj = _legs[i].First.position;
                float len = (_legs[i].First.position - _legs[i].Mid.position).magnitude + (_legs[i].Mid.position - _legs[i].Last.position).magnitude;
                float kick = line ? (Reduced ? 0f : Mathf.Sin(_t * 6.2f + i * Mathf.PI) * .16f * len) : .28f * len;
                var foot = hj - up * (len * .9f) + fwd * kick + right * sd * .02f;
                _legs[i].Aim(foot, fwd + up * .2f, _w);
            }

            // eyes up the street, chin up a touch
            if (_head) _head.rotation = Quaternion.AngleAxis(-8f * _w, right) * _head.rotation;
        }
    }
}
