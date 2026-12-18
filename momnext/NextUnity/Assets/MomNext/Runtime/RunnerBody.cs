using MomNext.Core;
using UnityEngine;

namespace MomNext
{
    /// Body acting on top of the hero's clips, taken from the codex-mom-v3 branch (its RunnerActing) and fitted to this
    /// branch: the torso leans into a lane change and the head looks where he's going; landings dip the hips; on the menu
    /// and the hero screen the idle hero looks around and waves now and then; and on a ride whose own clip the model lacks,
    /// hands go to the handlebars and feet to the pedals or the deck instead of running on top of it. The look back over
    /// the shoulder is KidLookBack's job, so this layer leaves the head alone while a look is on.
    [DefaultExecutionOrder(165)]
    public sealed class RunnerBody : MonoBehaviour
    {
        public float Lean;           // -1..1: lane target minus position, eased
        public bool Air, Slide, Reduced;
        float _driven = -10;
        /// Not driven by a run this moment: the menu or the hero screen.
        public bool Preview => Time.time - _driven > .3f;
        /// Called by the game every running frame.
        public void Drive(float lean, bool air, bool slide, RideKind ride, bool reduced) { Lean = lean; Air = air; Slide = slide; Ride = ride; Reduced = reduced; _driven = Time.time; }
        public RideKind Ride;
        public int Style;            // the hero's number: small differences in timing and which hand waves
        Animator _anim; Transform _basis, _head, _body, _hip; Chain[] _arms, _legs; KidLookBack _look;
        bool _airborne, _rideClip; float _bank, _landing, _weight, _elapsed; RideKind _last;

        public struct Chain
        {
            public Transform First, Mid, Last;
            /// Two-bone reach toward `end`, the elbow or knee bent toward `pole`, blended by `weight`.
            public void Aim(Vector3 end, Vector3 pole, float weight)
            {
                if (!First || !Mid || !Last || weight < .001f) return;
                Vector3 start = First.position, axis = end - start;
                float a = (start - Mid.position).magnitude, b = (Mid.position - Last.position).magnitude;
                if (a < .01f || b < .01f || axis.sqrMagnitude < .0001f) return;
                float d = Mathf.Clamp(axis.magnitude, Mathf.Abs(a - b) + .002f, a + b - .002f);
                axis.Normalize();
                float u = (a * a - b * b + d * d) / (2 * d);
                Vector3 bend = Vector3.ProjectOnPlane(pole, axis).normalized;
                Vector3 elbow = axis * u + bend * Mathf.Sqrt(Mathf.Max(0, a * a - u * u));
                var q = Quaternion.FromToRotation(Mid.position - start, elbow);
                First.rotation = Quaternion.Slerp(Quaternion.identity, q, weight) * First.rotation;
                q = Quaternion.FromToRotation(Last.position - Mid.position, start + axis * d - Mid.position);
                Mid.rotation = Quaternion.Slerp(Quaternion.identity, q, weight) * Mid.rotation;
            }
        }

        public static RunnerBody Attach(GameObject model, Transform basis, int style)
        {
            if (!model) return null;
            var b = model.GetComponent<RunnerBody>() ?? model.AddComponent<RunnerBody>();
            b._basis = basis; b.Style = style; b._elapsed = 0;
            return b;
        }

        void Start()
        {
            _anim = GetComponent<Animator>(); _look = GetComponent<KidLookBack>();
            var nodes = GetComponentsInChildren<Transform>(true);
            Transform Bone(string s) { foreach (var t in nodes) if (t.name.EndsWith(s, System.StringComparison.OrdinalIgnoreCase)) return t; return null; }
            _head = Bone("Head"); _body = Bone("Spine2") ?? Bone("Spine02"); _hip = Bone("Hips");
            _arms = new Chain[2]; _legs = new Chain[2];
            for (int i = 0; i < 2; i++)
            {
                string side = i == 0 ? "Left" : "Right";
                _arms[i] = new Chain { First = Bone(side + "Arm"), Mid = Bone(side + "ForeArm"), Last = Bone(side + "Hand") };
                _legs[i] = new Chain { First = Bone(side + "UpLeg"), Mid = Bone(side + "Leg"), Last = Bone(side + "Foot") };
            }
            if (!_basis) _basis = transform.parent ? transform.parent : transform;
        }

        void LateUpdate()
        {
            if (!_anim || !_anim.isInitialized || !_hip || Time.deltaTime <= 0 || _anim.speed == 0) return;
            float dt = Time.deltaTime; _elapsed += dt;
            var state = _anim.GetCurrentAnimatorStateInfo(0);
            var up = _basis.up; var right = _basis.right; var fwd = _basis.forward;
            if (Preview)
            {   // menu and hero screen: look around, and a little wave every few seconds
                if (Reduced || !state.IsName("Idle") && !state.IsName("Select")) return;
                float t = _elapsed * (1.65f + .13f * (Style % 5));
                float look = Mathf.Sin(t + Style) * 7;
                float greet = Mathf.Pow(Mathf.Max(0, Mathf.Sin(_elapsed * 1.3f + .43f)), 4f);
                if (_head) _head.rotation = Quaternion.AngleAxis(look, up) * Quaternion.AngleAxis(4 * Mathf.Sin(t * 2), fwd) * _head.rotation;
                if (_body) _body.rotation = Quaternion.AngleAxis(-look * .6f, up) * _body.rotation;
                int hand = Style % 2; float side = hand == 0 ? -1 : 1;
                if (_head && _arms[hand].First)
                {
                    var wish = _head.position + right * side * (.34f + .072f * Mathf.Sin(_elapsed * 14)) + up * (.05f + .05f * (Style % 3)) + fwd * .13f;
                    _arms[hand].Aim(wish, right * side - up * 2, greet);
                }
                return;
            }
            if (_airborne && !Air) _landing = 1;
            _airborne = Air;
            _landing = Mathf.MoveTowards(_landing, 0, dt * 5);
            _bank = Mathf.MoveTowards(_bank, Lean, dt * 7);
            if (Ride != RideKind.None && Ride != _last) _rideClip = _anim.HasState(0, Animator.StringToHash("Ride_" + Ride));
            if (Ride != RideKind.None) _last = Ride;
            _weight = Mathf.MoveTowards(_weight, Ride != RideKind.None && !_rideClip ? 1 : 0, dt * 9);
            if (Slide || state.IsName("Stumble") || state.IsName("LookBackLaugh")) return;
            bool looking = _look && _look.Looking;
            if (!Reduced)
            {   // lean into the lane change, a small dip on landing
                float dip = Mathf.Sin(_landing * Mathf.PI);
                _hip.position -= up * (dip * .057f);
                if (_body) _body.rotation = Quaternion.AngleAxis(-_bank * 12, fwd) * Quaternion.AngleAxis(dip * 13, right) * _body.rotation;
                if (_head && !looking) _head.rotation = Quaternion.AngleAxis(_bank * 13, up) * _head.rotation;
            }
            if (_weight <= 0) return;
            bool bike = _last == RideKind.Bike, cart = _last == RideKind.Cart, board = _last == RideKind.Skate, skates = _last == RideKind.Roller;
            float phase = _elapsed * 9;
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1 : 1;
                Vector3 V(float x, float y, float z) => _basis.position + right * x + up * y + fwd * z;
                if (!cart)
                {
                    float z = bike ? .09f + s * .13f * Mathf.Cos(phase) : skates ? s * .15f * Mathf.Cos(phase) : s * .18f;
                    float y = bike ? .119f + s * .121f * Mathf.Sin(phase) : .072f;
                    _legs[i].Aim(V(s * (board ? .052f : .116f), y, z), fwd + right * s * .15f, _weight);
                }
                if (board || skates) _arms[i].Aim(V(s * .61f, .83f + s * .085f * Mathf.Sin(phase * .42f), -s * .13f), -up - fwd, _weight * .82f);
                else _arms[i].Aim(V(.185f * s, bike ? .69f : cart ? .85f : .93f, cart ? .31f : .4f), -up + right * s * .55f, _weight);
            }
        }
    }
}
