using System.Linq;
using UnityEngine;

namespace MomNext
{
    /// The runner glances back over his shoulder every few seconds while he runs (and right away when Mom gets close or
    /// after a knock): the spine, chest, neck and head turn toward her, his face shows fear (brows up and in, mouth open),
    /// he holds the look for a moment, then snaps forward and keeps running. A layer on top of whatever run clip plays.
    [DefaultExecutionOrder(170)]
    public sealed class KidLookBack : MonoBehaviour
    {
        Animator _anim; Transform _root, _spine, _chest, _neck, _head;
        GameObject _face; bool _ready;
        float _next, _start = -10, _side = 1;
        public const float Len = .95f;
        /// 0..1: how close Mom is; the glances come more often as she closes in.
        public float Fear;

        public static KidLookBack Attach(GameObject model)
        {
            if (model == null) return null;
            return model.GetComponent<KidLookBack>() ?? model.AddComponent<KidLookBack>();
        }

        public bool Looking => Time.time - _start < Len;
        /// Look back now (Mom lunged, a knock) unless a look is already on.
        public void Glance() { if (!Looking && Time.time - _start > Len + .4f) Begin(); }

        void Start()
        {
            _anim = GetComponent<Animator>(); _root = transform;
            var bones = GetComponentsInChildren<Transform>(true);
            Transform B(params string[] keys) { foreach (var k in keys) { var b = bones.FirstOrDefault(x => x.name.EndsWith(k, System.StringComparison.OrdinalIgnoreCase)); if (b) return b; } return null; }
            _spine = B("Spine01", "Spine1", "spine"); _chest = B("Spine02", "Spine2", "chest"); _neck = B("Neck"); _head = B("Head");
            _ready = _anim && _head;
            if (!_ready) { enabled = false; return; }
            _next = Time.time + 2f + Random.value;
            BuildFace(bones);
        }

        void Begin() { _start = Time.time; _side = -_side; _next = Time.time + Mathf.Lerp(4.2f, 2.2f, Fear) + Random.value * 1.3f; }

        /// Scared brows and an open mouth, placed on the front of the head from the mesh itself, shown only during a look.
        void BuildFace(Transform[] bones)
        {
            var smr = GetComponentsInChildren<SkinnedMeshRenderer>(true).OrderByDescending(r => r.sharedMesh ? r.sharedMesh.vertexCount : 0).FirstOrDefault();
            if (!smr || !smr.sharedMesh) return;
            var baked = new Mesh(); smr.BakeMesh(baked, true);
            var v = baked.vertices; Destroy(baked);
            // the head's own points: above the neck (or the top fifth of the body)
            float neckY = _neck ? _neck.position.y : _head.position.y - .05f;
            Vector3 fwd = _root.forward; fwd.y = 0; fwd.Normalize();
            float top = float.MinValue, front = float.MinValue; Vector3 c = Vector3.zero; int n = 0;
            foreach (var p0 in v)
            {
                var p = smr.transform.TransformPoint(p0);
                if (p.y < neckY) continue;
                top = Mathf.Max(top, p.y); c += p; n++;
            }
            if (n < 20) return;
            c /= n; float h = top - neckY; if (h < .05f) return;
            float eyeY = neckY + h * .52f, mouthY = neckY + h * .3f;
            foreach (var p0 in v)
            {   // how far forward the face reaches at eye height
                var p = smr.transform.TransformPoint(p0);
                if (Mathf.Abs(p.y - eyeY) < h * .12f) front = Mathf.Max(front, Vector3.Dot(p - c, fwd));
            }
            if (front <= 0) return;
            var right = Vector3.Cross(Vector3.up, fwd);
            _face = new GameObject("scared_face"); _face.transform.SetParent(_head, true);
            var shader = smr.sharedMaterial ? smr.sharedMaterial.shader : Shader.Find("Universal Render Pipeline/Lit");
            var m = new Material(shader); if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", null); m.mainTexture = null;
            var dark = new Color(.13f, .07f, .05f); if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", dark); if (m.HasProperty("_Color")) m.SetColor("_Color", dark);
            var mouthM = new Material(m); var mouthC = new Color(.35f, .06f, .07f); if (mouthM.HasProperty("_BaseColor")) mouthM.SetColor("_BaseColor", mouthC); if (mouthM.HasProperty("_Color")) mouthM.SetColor("_Color", mouthC);
            float w = h * .5f;
            void Part(string name, PrimitiveType t, Vector3 at, Vector3 size, Quaternion rot, Material mat)
            {
                var g = GameObject.CreatePrimitive(t); Object.Destroy(g.GetComponent<Collider>()); g.name = name;
                g.transform.SetParent(_face.transform, true); g.transform.position = at; g.transform.rotation = rot;
                g.transform.localScale = Vector3.one; var ls = g.transform.lossyScale;
                g.transform.localScale = new Vector3(size.x / ls.x, size.y / ls.y, size.z / ls.z);
                g.GetComponent<Renderer>().sharedMaterial = mat;
            }
            Vector3 face = c + fwd * (front + h * .01f);
            var look = Quaternion.LookRotation(fwd, Vector3.up);
            // worried brows: raised and slanting up toward the middle
            for (int s = -1; s <= 1; s += 2)
                Part("brow", PrimitiveType.Cube, new Vector3(0, eyeY + h * .14f, 0) + face - c.y * Vector3.up + right * s * w * .22f - fwd * h * .02f,
                     new Vector3(w * .26f, h * .035f, h * .03f), look * Quaternion.Euler(0, 0, s * -18f), m);
            // the mouth open in an O
            Part("mouth", PrimitiveType.Sphere, new Vector3(0, mouthY, 0) + face - c.y * Vector3.up - fwd * h * .03f, new Vector3(w * .2f, h * .14f, h * .05f), look, mouthM);
            _face.SetActive(false);
        }

        void LateUpdate()
        {
            if (!_ready || !_anim.isInitialized) return;
            var st = _anim.GetCurrentAnimatorStateInfo(0);
            bool running = st.IsName("Run") || st.IsName("Sprint");
            if (running && !Looking && Time.time >= _next) Begin();
            float t = Time.time - _start;
            float k = t >= Len || !running ? 0 : t < .22f ? Mathf.SmoothStep(0, 1, t / .22f) : t < .6f ? 1 : Mathf.SmoothStep(1, 0, (t - .6f) / (Len - .6f));
            if (_face && _face.activeSelf != k > .35f) _face.SetActive(k > .35f);
            if (k <= 0) return;
            // turn toward Mom behind him, over one shoulder then the other
            float yaw = _side * k;
            if (_spine) _spine.rotation = Quaternion.AngleAxis(yaw * 18, Vector3.up) * _spine.rotation;
            if (_chest) _chest.rotation = Quaternion.AngleAxis(yaw * 26, Vector3.up) * _chest.rotation;
            if (_neck) _neck.rotation = Quaternion.AngleAxis(yaw * 28, Vector3.up) * _neck.rotation;
            _head.rotation = Quaternion.AngleAxis(yaw * 48, Vector3.up) * Quaternion.AngleAxis(-8 * k, _root.right) * _head.rotation;
        }
    }
}
