using System.Collections.Generic;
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
        /// Hands up over the head: hanging from a washing line or holding a bunch of balloons (Core/Upper.cs). Set each frame.
        public bool HandsUp;
        float _up;
        public int Style;            // the hero's number: small differences in timing and which hand waves
        Animator _anim; Transform _basis, _head, _body, _hip, _spine; Chain[] _arms, _legs; KidLookBack _look;
        // the mounted ride's real shape, measured from its mesh in the basis' frame (Fit): grips, saddle, crank, deck
        bool _fit; Vector3 _gripL, _gripR, _seat, _crank; float _pedalR = .1f, _deckY, _deckMid, _deckLen = .8f; RideKind _fitKind;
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
            _head = Bone("Head"); _spine = Bone("Spine"); _body = Bone("Spine2") ?? Bone("Spine02"); _hip = Bone("Hips");
            _arms = new Chain[2]; _legs = new Chain[2];
            for (int i = 0; i < 2; i++)
            {
                string side = i == 0 ? "Left" : "Right";
                _arms[i] = new Chain { First = Bone(side + "Arm"), Mid = Bone(side + "ForeArm"), Last = Bone(side + "Hand") };
                _legs[i] = new Chain { First = Bone(side + "UpLeg"), Mid = Bone(side + "Leg"), Last = Bone(side + "Foot") };
            }
            if (!_basis) _basis = transform.parent ? transform.parent : transform;
        }

        /// Measures the ride the hero just got on (Ahmad, 18 Dec: on the scooter and the bike «الانيميشن تبعه مش حقيقي ...
        /// متداخل مع البسكليت»): the hand grips, the saddle and the crank of a bike, the deck of a scooter, taken from the
        /// ride's own mesh, so hands close on the grips, he sits on the saddle and his feet go round on the pedals or stand
        /// on the deck instead of running through it. A ride modelled facing backwards is turned round; the ride is slid
        /// along so its saddle (or the middle of its deck) is under him.
        public void Fit(Transform ride, RideKind k)
        {
            _fit = false; _fitKind = k;
            if (!ride || !_basis || (k != RideKind.Bike && k != RideKind.Scooter && k != RideKind.EScooter)) return;
            var pts = Points(ride);
            if (pts.Count < 60) { Debug.Log($"[MomNext] ride fit {k}: no readable mesh ({pts.Count} points)"); return; }
            Box(pts, out var lo, out var hi);
            float mid = (lo.z + hi.z) * .5f;
            // which end is the front: the scooter's stem is its highest part; the bike's handlebar is wider than its saddle
            float f;
            if (k == RideKind.Bike) f = Spread(pts, lo, hi, mid, 1) >= Spread(pts, lo, hi, mid, -1) ? 1 : -1;
            else { var top = pts[0]; foreach (var p in pts) if (p.y > top.y) top = p; f = top.z >= mid ? 1 : -1; }
            if (f < 0)
            {
                ride.localRotation = Quaternion.Euler(0, 180, 0) * ride.localRotation;
                for (int i = 0; i < pts.Count; i++) { var p = pts[i]; pts[i] = new Vector3(-p.x, p.y, -p.z); }
                Box(pts, out lo, out hi); mid = (lo.z + hi.z) * .5f;
            }
            float H = Mathf.Max(.05f, hi.y - lo.y), L = Mathf.Max(.1f, hi.z - lo.z);
            // grips: the top of the front half, its two outer ends
            float ftop = lo.y; foreach (var p in pts) if (p.z > mid && p.y > ftop) ftop = p.y;
            Vector3 sl = Vector3.zero, sr = Vector3.zero; int nl = 0, nr = 0; float minX = 0, maxX = 0;
            foreach (var p in pts) if (p.z > mid && p.y > ftop - .07f * H) { minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x); }
            foreach (var p in pts)
            {
                if (p.z <= mid || p.y <= ftop - .07f * H) continue;
                if (p.x < minX * .65f) { sl += p; nl++; } else if (p.x > maxX * .65f) { sr += p; nr++; }
            }
            if (nl == 0 && nr == 0) return;
            _gripL = nl > 0 ? sl / nl : Vector3.Scale(sr / nr, new Vector3(-1, 1, 1));
            _gripR = nr > 0 ? sr / nr : Vector3.Scale(_gripL, new Vector3(-1, 1, 1));
            float shift;
            if (k == RideKind.Bike)
            {   // saddle: the top of the back half near the middle line
                float stop = lo.y; foreach (var p in pts) if (p.z < mid - .02f * L && Mathf.Abs(p.x) < .1f && p.y > stop) stop = p.y;
                Vector3 ss = Vector3.zero; int ns = 0;
                foreach (var p in pts) if (p.z < mid - .02f * L && Mathf.Abs(p.x) < .1f && p.y > stop - .025f * H) { ss += p; ns++; }
                _seat = ns > 0 ? ss / ns : new Vector3(0, lo.y + .9f * H, mid - .1f * L);
                _seat.y = stop;
                var cr = Find(ride, "crank");
                _crank = cr ? _basis.InverseTransformPoint(cr.position) : new Vector3(0, lo.y + .34f * H, mid);
                if (cr && (_crank.y < lo.y + .15f * H || _crank.y > lo.y + .55f * H || Mathf.Abs(_crank.z - mid) > .25f * L)) _crank = new Vector3(0, lo.y + .34f * H, mid);
                _crank.x = 0;
                _pedalR = Mathf.Clamp(.088f * L, .07f, .13f);
                shift = -(_seat.z + .02f);
            }
            else
            {   // deck: the highest level in the lower half that runs along most of the ride's length (wheels only cover
                // its two ends, the stem only its front)
                const int cells = 24; float best = -1; float dlo = mid - .3f * L, dhi = mid + .3f * L;
                for (float y = lo.y + .5f * H; y >= lo.y; y -= .01f)
                {
                    var hit = new bool[cells]; int n = 0; float a = hi.z, b = lo.z;
                    foreach (var p in pts)
                    {
                        if (p.y < y - .012f || p.y > y + .012f || Mathf.Abs(p.x) > .12f) continue;
                        int c = Mathf.Clamp((int)((p.z - lo.z) / L * cells), 0, cells - 1);
                        if (!hit[c]) { hit[c] = true; n++; }
                        a = Mathf.Min(a, p.z); b = Mathf.Max(b, p.z);
                    }
                    if (n >= cells * .45f) { best = y; dlo = a; dhi = b; break; }
                }
                _deckY = best >= 0 ? best : lo.y + .15f * H;
                // the run of the deck itself: the longest unbroken stretch of cells around the middle at that level
                _deckMid = (dlo + dhi) * .5f; _deckLen = Mathf.Clamp(dhi - dlo, .3f * L, .8f * L);
                shift = -_deckMid;
            }
            ride.localPosition += new Vector3(0, 0, shift);
            _gripL.z += shift; _gripR.z += shift; _seat.z += shift; _crank.z += shift; _deckMid += shift;
            _fit = true;
            Debug.Log($"[MomNext] ride fit {k}: turned={(f < 0)} size={L:0.00}x{H:0.00} lo={lo:F2} hi={hi:F2} gripL={_gripL:F2} gripR={_gripR:F2} seat={_seat:F2} crank={_crank:F2} pedal={_pedalR:0.00} deckY={_deckY:0.00} deckLen={_deckLen:0.00}");
        }

        List<Vector3> Points(Transform ride)
        {
            var pts = new List<Vector3>(); var tmp = new Mesh();
            foreach (var smr in ride.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!smr.sharedMesh || !smr.sharedMesh.isReadable) continue;
                smr.BakeMesh(tmp, true);
                var m = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
                var v = tmp.vertices; for (int i = 0; i < v.Length; i += 2) pts.Add(_basis.InverseTransformPoint(m.MultiplyPoint3x4(v[i])));
            }
            foreach (var mf in ride.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.sharedMesh || !mf.sharedMesh.isReadable) continue;
                var v = mf.sharedMesh.vertices; for (int i = 0; i < v.Length; i += 2) pts.Add(_basis.InverseTransformPoint(mf.transform.TransformPoint(v[i])));
            }
            Destroy(tmp);
            return pts;
        }

        static void Box(List<Vector3> pts, out Vector3 lo, out Vector3 hi)
        {
            lo = hi = pts[0];
            foreach (var p in pts) { lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); }
        }

        /// How wide the top of one half of the ride is (a handlebar is wide, a saddle narrow).
        static float Spread(List<Vector3> pts, Vector3 lo, Vector3 hi, float mid, float side)
        {
            float top = lo.y; foreach (var p in pts) if ((p.z - mid) * side > 0 && p.y > top) top = p.y;
            float a = 0, b = 0; float H = hi.y - lo.y;
            foreach (var p in pts) if ((p.z - mid) * side > 0 && p.y > top - .1f * H) { a = Mathf.Min(a, p.x); b = Mathf.Max(b, p.x); }
            return b - a;
        }

        static Transform Find(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name.EndsWith(name, System.StringComparison.OrdinalIgnoreCase)) return t;
            return null;
        }

        /// Sitting on the saddle with the feet round the pedals, or standing on the deck and kicking off the ground.
        void Mounted(float dt, Vector3 up, Vector3 right, Vector3 fwd)
        {
            Vector3 W(Vector3 p) => _basis.TransformPoint(p);
            float footY = 0; int nf = 0;
            for (int i = 0; i < 2; i++) if (_legs[i].Last) { footY += Vector3.Dot(_legs[i].Last.position - _basis.position, up); nf++; }
            footY = nf > 0 ? Mathf.Clamp(footY / nf, .03f, .14f) : .07f;
            float hipH = Vector3.Dot(_hip.position - _basis.position, up);
            float w = _weight;
            if (_fitKind == RideKind.Bike)
            {
                var hipTo = W(_seat) + up * .07f;
                _hip.position = Vector3.Lerp(_hip.position, hipTo, w);
                LeanTo(W((_gripL + _gripR) * .5f), 18, w);
                float a = _elapsed * 10f;
                for (int i = 0; i < 2; i++)
                {
                    float s = i == 0 ? -1 : 1, ph = a + (i == 0 ? 0 : Mathf.PI);
                    var foot = _crank + new Vector3(s * .1f, _pedalR * Mathf.Sin(ph) + .045f, _pedalR * Mathf.Cos(ph));
                    _legs[i].Aim(W(foot), fwd + up * .4f + right * s * .12f, w);
                }
            }
            else
            {
                bool kick = _fitKind == RideKind.Scooter;
                float T = 1.05f, u = (_elapsed % T) / T, push = 0;
                Vector3 front = new Vector3(-.045f, _deckY + footY, _deckMid + .16f * _deckLen);
                Vector3 rest = new Vector3(.05f, _deckY + footY, _deckMid - .22f * _deckLen);
                Vector3 back = rest;
                if (kick)
                {
                    Vector3 down = new Vector3(.17f, footY, _deckMid + .05f * _deckLen), off = new Vector3(.17f, footY, _deckMid - .75f * _deckLen);
                    if (u < .2f) { float k = u / .2f; back = Vector3.Lerp(rest, down, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * .06f; }
                    else if (u < .55f) { float k = (u - .2f) / .35f; back = Vector3.Lerp(down, off, k); push = Mathf.Sin(k * Mathf.PI); }
                    else if (u < .82f) { float k = (u - .55f) / .27f; back = Vector3.Lerp(off, rest, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * .14f; }
                }
                var hipTo = W(new Vector3(0, _deckY + hipH - (kick ? .04f + .07f * push : .08f), _deckMid - .02f * _deckLen));
                _hip.position = Vector3.Lerp(_hip.position, hipTo, w);
                LeanTo(W((_gripL + _gripR) * .5f), kick ? 6 + 8 * push : 8, w);
                _legs[0].Aim(W(front), fwd + up * .2f - right * .1f, w);
                _legs[1].Aim(W(back), fwd + up * .2f + right * .1f, w);
            }
            _arms[0].Aim(W(_gripL), -up * .6f - right * .8f - fwd * .3f, w);
            _arms[1].Aim(W(_gripR), -up * .6f + right * .8f - fwd * .3f, w);
        }

        /// Bends the back forward, at least `min` degrees and more if the grips are out of reach.
        void LeanTo(Vector3 grips, float min, float w)
        {
            var pivot = _spine ? _spine : _body; if (!pivot || !_arms[0].First) return;
            var right = _basis.right;
            Vector3 sh = ((_arms[0].First.position) + (_arms[1].First ? _arms[1].First.position : _arms[0].First.position)) * .5f;
            float reach = 0;
            if (_arms[0].Mid && _arms[0].Last) reach = (_arms[0].First.position - _arms[0].Mid.position).magnitude + (_arms[0].Mid.position - _arms[0].Last.position).magnitude;
            float ang = min;
            for (; ang < 45; ang += 3)
            {
                var p = pivot.position + Quaternion.AngleAxis(ang, right) * (sh - pivot.position);
                if (reach <= 0 || (grips - p).magnitude < reach * .93f) break;
            }
            pivot.rotation = Quaternion.AngleAxis(ang * w, right) * pivot.rotation;
            if (_head) _head.rotation = Quaternion.AngleAxis(-ang * .6f * w, right) * _head.rotation;   // eyes on the road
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
            _up = Mathf.MoveTowards(_up, HandsUp ? 1 : 0, dt * 8);
            if (_up > 0 && _head)
            {   // both hands up to a point over his head (the line or the balloons' strings), legs hanging a little bent
                float sway = Reduced ? 0 : Mathf.Sin(_elapsed * 5.5f) * .04f;
                for (int i = 0; i < 2; i++)
                {
                    float sd = i == 0 ? -1 : 1;
                    var hand = _basis.position + up * RunRules.LineReach + right * sd * .14f + fwd * sway;
                    _arms[i].Aim(hand, right * sd - fwd, _up);
                    var foot = _basis.position + up * .1f + right * sd * .1f - fwd * (.12f + sd * sway);
                    _legs[i].Aim(foot, fwd + up * .3f, _up * .7f);
                }
            }
            if (_weight <= 0) return;
            if (_fit && _last == _fitKind) { Mounted(dt, up, right, fwd); return; }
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
