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
        CharacterRig _rig; bool _rigLooked, _told;
        Animator _anim; SkinnedMeshRenderer _cloth; Transform _arm, _elbow, _hand, _hip, _root;
        float _side, _amount, _scale = 1; int _shape = -1; bool _ready;

        /// "Right" (Fahd) or "Left" (Mom holds the hem of her prayer gown up with her left hand; the right waves the slipper).
        public string Side = "Right";
        /// How high and how far out the hem is gathered, relative to Fahd's.
        public float Lift = 1f;
        /// Mom: the whole hem comes up to her knees while she runs, and her legs (trousers and shoes) show underneath,
        /// taking real steps with the leg bones.
        public bool ShowLegs;
        /// Mom, as on the codex-mom-v3 branch (Ahmad 18 Dec): her left hand gathers a wider fold of the gown higher at her
        /// side, so her real legs show stepping underneath (no stand-in shins).
        public bool Mother;
        Transform[] _legParts = new Transform[0];
        PoseGuard _gArm, _gElbow;
        /// Set by the game while she jumps an obstacle: the hem stays gathered over the Jump clip.
        public bool Airborne;

        public static ThobeLift Attach(GameObject model, string side = "Right", float lift = 1f)
        {
            if (model == null) return null;
            var t = model.GetComponent<ThobeLift>();
            if (t == null) { t = model.AddComponent<ThobeLift>(); t.Side = side; t.Lift = lift; t.Mother = side == "Left"; }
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
            if (!_anim || !_hip || !_arm || !_elbow || !_hand || !_cloth || !_cloth.sharedMesh || !_cloth.sharedMesh.isReadable) { Debug.Log("[MomNext] ThobeLift off on " + name + ": anim=" + (bool)_anim + " hip=" + (bool)_hip + " arm=" + (bool)_arm + " cloth=" + (bool)_cloth + " readable=" + (_cloth && _cloth.sharedMesh && _cloth.sharedMesh.isReadable)); enabled = false; return; }
            try { Bake(); _ready = _shape >= 0; if (_ready && ShowLegs) BuildLegs(bones); }
            catch (System.Exception e) { Debug.LogWarning("[" + name + "] hem lift off: " + e.Message); }
            Debug.Log("[MomNext] ThobeLift on " + name + " side=" + Side + " ready=" + _ready + " legs=" + _legParts.Length + " cloth=" + _cloth.name + " bones=" + _cloth.bones.Length + " legBones=" + _cloth.bones.Count(b => b && b.name.Contains("Leg")) + " renderers=" + GetComponentsInChildren<SkinnedMeshRenderer>(true).Length);
            if (!_ready) { enabled = false; return; }
            _anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            _gArm = new PoseGuard(_arm); _gElbow = new PoseGuard(_elbow);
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
            float knee = ShowLegs ? KneeHeight() - lo : -1, hem = knee + .06f * k;
            for (int i = 0; i < pts.Length; i++)
            {
                var p = local[i]; p.y -= lo;
                if (ShowLegs && p.y < hem)
                {   // the hem folds up to just above the knee all the way round, so the shins and shoes show
                    float up = (hem - p.y) * .78f;
                    var hd = new Vector3(0, up, 0);
                    delta[i] = _cloth.transform.InverseTransformVector(_root.TransformVector(hd)); n++;
                    continue;
                }
                float s = p.x * _side * (Mother ? .76f : 1f), wy = waist - lo;
                float w = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.01f * k, .16f * k, s))
                        * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.137f * k, .235f * k, p.y))
                        * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(wy + .12f * k, wy - .08f * k, p.y))
                        * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.308f * k, .225f * k, s));
                if (w <= 0) continue;
                float lift = Mathf.Lerp(.16f, .06f, Mathf.InverseLerp(.24f * k, wy, p.y)) * k * (Mother ? 1.22f : Lift);
                var d = new Vector3(_side * ((Mother ? .072f : .042f) + .009f * Mathf.Sin(p.y / k * 54)) * k, lift, .018f * k) * w;
                delta[i] = _cloth.transform.InverseTransformVector(_root.TransformVector(d)); n++;
            }
            if (n == 0) return;
            var copy = Instantiate(_cloth.sharedMesh); copy.name = _cloth.sharedMesh.name + "_gather";
            copy.AddBlendShapeFrame("Gather", 100, delta, null, null);
            _cloth.sharedMesh = copy; _shape = copy.GetBlendShapeIndex("Gather");
        }

        float KneeHeight()
        {
            var bones = GetComponentsInChildren<Transform>(true);
            var kn = bones.FirstOrDefault(b => b.name.EndsWith("LeftLeg", System.StringComparison.OrdinalIgnoreCase))
                  ?? bones.FirstOrDefault(b => b.name.EndsWith("shin.L", System.StringComparison.OrdinalIgnoreCase));
            return kn ? _root.InverseTransformPoint(kn.position).y : _root.InverseTransformPoint(_hip.position).y * .5f;
        }

        /// Trouser shins and shoes on the leg bones, shown while the hem is up.
        void BuildLegs(Transform[] bones)
        {
            Transform B(params string[] keys) { foreach (var key in keys) { var b = bones.FirstOrDefault(x => x.name.EndsWith(key, System.StringComparison.OrdinalIgnoreCase)); if (b) return b; } return null; }
            var shader = _cloth.sharedMaterial ? _cloth.sharedMaterial.shader : Shader.Find("Universal Render Pipeline/Lit");
            Material Mat(Color c) { var m = new Material(shader); m.mainTexture = null; if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", null); if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c); if (m.HasProperty("_Color")) m.SetColor("_Color", c); return m; }
            var trouser = Mat(new Color(.16f, .18f, .26f)); var shoe = Mat(new Color(.09f, .07f, .06f));
            var parts = new System.Collections.Generic.List<Transform>();
            foreach (var side in new[] { "Left", "Right" })
            {
                var knee = B(side + "Leg", side == "Left" ? "shin.L" : "shin.R"); var foot = B(side + "Foot", side == "Left" ? "foot.L" : "foot.R");
                if (!knee || !foot) continue;
                var toe = B(side + "ToeBase", side + "Toe_End", side + "Toe");
                float shin = Vector3.Distance(knee.position, foot.position); if (shin < .05f) continue;
                var c = GameObject.CreatePrimitive(PrimitiveType.Capsule); Object.Destroy(c.GetComponent<Collider>());
                c.name = "leg_" + side; c.transform.SetParent(knee, true);
                c.transform.position = (knee.position + foot.position) * .5f;
                c.transform.up = (knee.position - foot.position).normalized;
                float r = shin * .17f; c.transform.localScale = Vector3.one; var ls = c.transform.lossyScale;
                c.transform.localScale = new Vector3(r * 2 / ls.x, shin * .55f / ls.y, r * 2 / ls.z);
                c.GetComponent<Renderer>().sharedMaterial = trouser; parts.Add(c.transform);
                var sh = GameObject.CreatePrimitive(PrimitiveType.Capsule); Object.Destroy(sh.GetComponent<Collider>());
                sh.name = "shoe_" + side; sh.transform.SetParent(foot, true);
                Vector3 fwd = toe ? (toe.position - foot.position) : _root.forward * shin * .3f; fwd.y = 0;
                if (fwd.sqrMagnitude < 1e-4f) fwd = _root.forward * shin * .3f;
                sh.transform.position = foot.position + fwd.normalized * shin * .12f - Vector3.up * shin * .05f;
                sh.transform.rotation = Quaternion.LookRotation(Vector3.up, fwd.normalized);   // the capsule lies along the foot
                sh.transform.localScale = Vector3.one; var ss = sh.transform.lossyScale;
                sh.transform.localScale = new Vector3(shin * .22f / ss.x, shin * .3f / ss.y, shin * .14f / ss.z);
                sh.GetComponent<Renderer>().sharedMaterial = shoe; parts.Add(sh.transform);
            }
            _legParts = parts.ToArray();
        }

        void OnDisable() { _amount = 0; if (_ready && _cloth) _cloth.SetBlendShapeWeight(_shape, 0); }

        void LateUpdate()
        {
            if (!_ready || !_anim.isInitialized) return;
            var st = _anim.GetCurrentAnimatorStateInfo(0);
            bool running = CharacterRig.Running(_anim, ref _rig, ref _rigLooked) || Airborne;
            _amount = Mathf.MoveTowards(_amount, running ? 1 : 0, Time.deltaTime * 8);
            _gArm.Begin(); _gElbow.Begin();
            Gather(st);
            _gArm.End(); _gElbow.End();
        }

        void Gather(AnimatorStateInfo st)
        {
            float bounce = .5f + .5f * Mathf.Sin(st.normalizedTime * Mathf.PI * 4);
            _cloth.SetBlendShapeWeight(_shape, _amount * (84 + 16 * bounce));
            foreach (var p in _legParts) if (p && p.gameObject.activeSelf != _amount > .25f) p.gameObject.SetActive(_amount > .25f);
            if (_amount <= 0) return;
            var basis = _root.parent ? _root.parent : _root;
            Vector3 outward = basis.right * _side, fwd = basis.forward;
            var wish = _hip.position + (outward * (Mother ? .307f : .225f) + fwd * .06f + Vector3.up * (.008f + .027f * bounce) * Lift) * _scale;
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
