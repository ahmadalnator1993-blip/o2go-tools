using System.Linq;
using UnityEngine;

namespace MomNext
{
    /// Fahd lifts the front of his thobe with one hand while he runs, the way people do so the hem doesn't catch the feet.
    /// On first use a "Gather" blend shape is baked from the model's rest pose (lower front of the thobe pulled up and to the
    /// hand's side), then each frame it eases in while the Run or Sprint state plays and a two-bone solve brings the hand
    /// to the gathered cloth at the hip. Ported from the codex-mom-v3 branch (there it was baked in the editor), with the
    /// envelope scaled by the model's own height so it fits whichever Fahd model is in the build.
    [DefaultExecutionOrder(150)]
    public sealed class ThobeLift : MonoBehaviour
    {
        Animator _anim; SkinnedMeshRenderer _cloth; Transform _arm, _elbow, _hand, _hip, _root;
        float _side, _amount, _scale = 1; int _shape = -1; bool _ready;

        /// "Right" (Fahd) or "Left" (Mom holds the hem of her prayer gown up with her left hand; the right waves the slipper).
        public string Side = "Right";
        /// How high and how far out the hem is gathered, relative to Fahd's.
        public float Lift = 1f;

        public static ThobeLift Attach(GameObject model, string side = "Right", float lift = 1f)
        {
            if (model == null) return null;
            var t = model.GetComponent<ThobeLift>();
            if (t == null) { t = model.AddComponent<ThobeLift>(); t.Side = side; t.Lift = lift; }
            return t;
        }

        void Start()
        {
            _anim = GetComponent<Animator>();
            _root = transform;
            var bones = GetComponentsInChildren<Transform>(true);
            Transform Bone(string key) => bones.FirstOrDefault(b => b.name.EndsWith(key, System.StringComparison.OrdinalIgnoreCase));
            _hip = Bone("Hips"); _arm = Bone(Side + "Arm"); _elbow = Bone(Side + "ForeArm"); _hand = Bone(Side + "Hand");
            _cloth = GetComponentsInChildren<SkinnedMeshRenderer>(true).OrderByDescending(r => r.sharedMesh ? r.sharedMesh.vertexCount : 0).FirstOrDefault();
            if (!_anim || !_hip || !_arm || !_elbow || !_hand || !_cloth || !_cloth.sharedMesh || !_cloth.sharedMesh.isReadable) { enabled = false; return; }
            try { Bake(); _ready = _shape >= 0; }
            catch (System.Exception e) { Debug.LogWarning("[" + name + "] hem lift off: " + e.Message); }
            if (!_ready) enabled = false;
        }

        void Bake()
        {
            _side = Mathf.Sign(_root.InverseTransformPoint(_arm.position).x - _root.InverseTransformPoint(_hip.position).x);
            var rest = new Mesh(); _cloth.BakeMesh(rest, true);
            var pts = rest.vertices;
            float lo = float.MaxValue, hi = float.MinValue;
            var local = new Vector3[pts.Length];
            for (int i = 0; i < pts.Length; i++) { local[i] = _root.InverseTransformPoint(_cloth.transform.TransformPoint(pts[i])); lo = Mathf.Min(lo, local[i].y); hi = Mathf.Max(hi, local[i].y); }
            Destroy(rest);
            _scale = Mathf.Max(.2f, (hi - lo) / 1.35f);   // the envelope was tuned on a 1.35 m Fahd
            float waist = _root.InverseTransformPoint(_hip.position).y, k = _scale;
            var delta = new Vector3[pts.Length]; int n = 0;
            for (int i = 0; i < pts.Length; i++)
            {
                var p = local[i]; p.y -= lo;
                float s = p.x * _side, wy = waist - lo;
                float w = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.01f * k, .16f * k, s))
                        * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.137f * k, .235f * k, p.y))
                        * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(wy + .12f * k, wy - .08f * k, p.y))
                        * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.308f * k, .225f * k, s));
                if (w <= 0) continue;
                float lift = Mathf.Lerp(.16f, .06f, Mathf.InverseLerp(.24f * k, wy, p.y)) * k * Lift;
                var d = new Vector3(_side * (.042f + .009f * Mathf.Sin(p.y / k * 54)) * k, lift, .018f * k) * w;
                delta[i] = _cloth.transform.InverseTransformVector(_root.TransformVector(d)); n++;
            }
            if (n == 0) return;
            var copy = Instantiate(_cloth.sharedMesh); copy.name = _cloth.sharedMesh.name + "_gather";
            copy.AddBlendShapeFrame("Gather", 100, delta, null, null);
            _cloth.sharedMesh = copy; _shape = copy.GetBlendShapeIndex("Gather");
        }

        void OnDisable() { _amount = 0; if (_ready && _cloth) _cloth.SetBlendShapeWeight(_shape, 0); }

        void LateUpdate()
        {
            if (!_ready || !_anim.isInitialized) return;
            var st = _anim.GetCurrentAnimatorStateInfo(0);
            bool running = (st.IsName("Run") || st.IsName("Sprint")) && !_anim.IsInTransition(0);
            _amount = Mathf.MoveTowards(_amount, running ? 1 : 0, Time.deltaTime * 8);
            float bounce = .5f + .5f * Mathf.Sin(st.normalizedTime * Mathf.PI * 4);
            _cloth.SetBlendShapeWeight(_shape, _amount * (84 + 16 * bounce));
            if (_amount <= 0) return;
            var basis = _root.parent ? _root.parent : _root;
            Vector3 outward = basis.right * _side, fwd = basis.forward;
            var wish = _hip.position + (outward * .225f + fwd * .06f + Vector3.up * (.008f + .027f * bounce) * Lift) * _scale;
            var a = _arm.position; float upper = Vector3.Distance(a, _elbow.position), lower = Vector3.Distance(_hand.position, _elbow.position);
            if (upper < .01f || lower < .01f) return;
            var axis = (wish - a).normalized;
            float len = Mathf.Clamp(Vector3.Distance(a, wish), Mathf.Abs(upper - lower) + .002f, upper + lower - .002f);
            float along = (upper * upper - lower * lower + len * len) / (2 * len);
            var bend = Vector3.ProjectOnPlane(outward - fwd * .9f, axis).normalized;
            var joint = a + axis * along + bend * Mathf.Sqrt(Mathf.Max(0, upper * upper - along * along));
            _arm.rotation = Quaternion.Slerp(_arm.rotation, Quaternion.FromToRotation(_elbow.position - a, joint - a) * _arm.rotation, _amount);
            _elbow.rotation = Quaternion.Slerp(_elbow.rotation, Quaternion.FromToRotation(_hand.position - _elbow.position, a + axis * len - _elbow.position) * _elbow.rotation, _amount);
        }
    }
}
