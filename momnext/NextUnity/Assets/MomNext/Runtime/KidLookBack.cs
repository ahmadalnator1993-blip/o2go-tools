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
        CharacterRig _rig; bool _rigLooked, _told;
        Animator _anim; Transform _root, _spine, _chest, _neck, _head;
        GameObject _face, _sweat; bool _ready; SkinnedMeshRenderer _skin; int _startled = -1; Vector3 _sweat0;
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
        public void Glance() { if (!Looking && Time.time - _start > Len + .4f) { _taunt = false; Begin(); } }
        /// After a dodged slipper: a cheeky look back at her with a grin and the tongue out (V5 item 15). Only the upper body,
        /// so the legs, lanes and input carry on as they were.
        public void Taunt() { if (!Looking && Time.time - _start > Len + .2f) { _taunt = true; Begin(); } }
        bool _taunt; Transform _mouth, _tongue; Vector3 _mouthScale; readonly System.Collections.Generic.List<GameObject> _brows = new System.Collections.Generic.List<GameObject>();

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
            BakeStartled();
        }

        void Begin() { _start = Time.time; _side = -_side; _next = Time.time + Mathf.Lerp(5.5f, 4f, Fear) + Random.value * 1.5f; }   // V5: a look back every 4 to 7 s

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
            // a cartoon sweat drop at the temple, on the side away from the look
            var sweatM = new Material(m); var sc = new Color(.55f, .85f, 1f); if (sweatM.HasProperty("_BaseColor")) sweatM.SetColor("_BaseColor", sc); if (sweatM.HasProperty("_Color")) sweatM.SetColor("_Color", sc);
            if (sweatM.HasProperty("_Smoothness")) sweatM.SetFloat("_Smoothness", .9f);
            Part("sweat", PrimitiveType.Sphere, new Vector3(0, eyeY + h * .1f, 0) + face - c.y * Vector3.up + right * w * .52f - fwd * h * .12f, new Vector3(w * .1f, h * .15f, w * .1f), look, sweatM);
            _sweat = _face.transform.Find("sweat").gameObject; _sweat0 = _sweat.transform.localPosition;
            var tongueM = new Material(m); var tc = new Color(.95f, .42f, .5f); if (tongueM.HasProperty("_BaseColor")) tongueM.SetColor("_BaseColor", tc); if (tongueM.HasProperty("_Color")) tongueM.SetColor("_Color", tc);
            Part("tongue", PrimitiveType.Sphere, new Vector3(0, mouthY - h * .07f, 0) + face - c.y * Vector3.up + fwd * h * .01f, new Vector3(w * .14f, h * .09f, h * .07f), look, tongueM);
            _mouth = _face.transform.Find("mouth"); _mouthScale = _mouth.localScale; _tongue = _face.transform.Find("tongue");
            foreach (Transform ch in _face.transform) if (ch.name == "brow") _brows.Add(ch.gameObject);
            _face.SetActive(false);
        }

        /// A "Startled" blend shape made from the hero's own face (when the mesh is readable): the brows and upper lids
        /// lift, the mouth opens a little. Same idea as the earlier branch's editor bake, done here so every hero gets it.
        void BakeStartled()
        {
            var r = GetComponentsInChildren<SkinnedMeshRenderer>(true).OrderByDescending(x => x.sharedMesh ? x.sharedMesh.vertexCount : 0).FirstOrDefault();
            if (!r || !r.sharedMesh || !r.sharedMesh.isReadable) return;
            int have = r.sharedMesh.GetBlendShapeIndex("Startled");
            if (have >= 0) { _skin = r; _startled = have; return; }
            var baked = new Mesh(); r.BakeMesh(baked, false); var v = baked.vertices; Destroy(baked);
            if (v.Length == 0 || v.Length != r.sharedMesh.vertexCount) return;
            var pivot = _root.InverseTransformPoint(_head.position);
            float top = 0, front = 0;
            for (int i = 0; i < v.Length; i++)
            {
                v[i] = _root.InverseTransformPoint(r.transform.TransformPoint(v[i])) - pivot;
                top = Mathf.Max(top, v[i].y); if (v[i].y > 0) front = Mathf.Max(front, v[i].z);
            }
            if (top < .05f || front < .03f) return;
            var delta = new Vector3[v.Length]; int count = 0;
            for (int i = 0; i < v.Length; i++)
            {
                var q = v[i]; float y = q.y / top, x = Mathf.Abs(q.x) / top;
                if (x > .48f || y < -.04f || y > .73f || q.z < front * .46f) continue;
                float mask = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.46f, .86f, q.z / front)) * (1 - Mathf.SmoothStep(0, 1, x / .48f));
                float G(float c, float w) => Mathf.Exp(-Mathf.Pow((y - c) / w, 2));
                float lift = top * mask * (.06f * G(.48f, .12f) - .028f * G(.294f, .072f) - .038f * G(.12f, .085f));   // brows up, lids up, jaw down
                if (Mathf.Abs(lift) < .00008f) continue;
                delta[i] = r.transform.InverseTransformVector(_root.TransformVector(Vector3.up * lift)); count++;
            }
            if (count < 12) return;
            var copy = Instantiate(r.sharedMesh); copy.name = r.sharedMesh.name + "_startled";
            copy.AddBlendShapeFrame("Startled", 100, delta, null, null);
            r.sharedMesh = copy; _skin = r; _startled = copy.GetBlendShapeIndex("Startled");
        }

        void LateUpdate()
        {
            if (!_ready || !_anim.isInitialized) return;
            var st = _anim.GetCurrentAnimatorStateInfo(0);
            bool running = CharacterRig.Running(_anim, ref _rig, ref _rigLooked);
            if (running && !Looking && Time.time >= _next) Begin();
            float t = Time.time - _start;
            float k = t >= Len || !running ? 0 : t < .22f ? Mathf.SmoothStep(0, 1, t / .22f) : t < .6f ? 1 : Mathf.SmoothStep(1, 0, (t - .6f) / (Len - .6f));
            if (_face && _face.activeSelf != k > .35f) _face.SetActive(k > .35f);
            if (_face && k > .35f)
            {   // scared: worried brows, an O mouth, sweat. Cheeky: a wide grin with the tongue out, no brows, no sweat
                foreach (var b in _brows) if (b.activeSelf == _taunt) b.SetActive(!_taunt);
                if (_tongue && _tongue.gameObject.activeSelf != _taunt) _tongue.gameObject.SetActive(_taunt);
                if (_sweat && _sweat.activeSelf == _taunt) _sweat.SetActive(!_taunt);
                if (_mouth) _mouth.localScale = _taunt ? Vector3.Scale(_mouthScale, new Vector3(1.9f, .45f, 1f)) : _mouthScale;
            }
            if (_skin && _startled >= 0) _skin.SetBlendShapeWeight(_startled, _taunt ? 0 : 100 * k);
            if (_sweat && k > .35f) _sweat.transform.localPosition = _sweat0 - Vector3.up * (t * .05f) / Mathf.Max(.01f, _sweat.transform.parent.lossyScale.y);   // it runs down a little
            if (k <= 0) return;
            // turn toward Mom behind him, over one shoulder then the other
            float yaw = _side * k;
            if (_spine) _spine.rotation = Quaternion.AngleAxis(yaw * 18, Vector3.up) * _spine.rotation;
            if (_chest) _chest.rotation = Quaternion.AngleAxis(yaw * 26, Vector3.up) * _chest.rotation;
            if (_neck) _neck.rotation = Quaternion.AngleAxis(yaw * 28, Vector3.up) * _neck.rotation;
            float wobble = _taunt ? Mathf.Sin(t * 22f) * 9f * k : 0;   // a cheeky head waggle
            _head.rotation = Quaternion.AngleAxis(yaw * 48, Vector3.up) * Quaternion.AngleAxis(wobble, _root.forward) * Quaternion.AngleAxis(-8 * k, _root.right) * _head.rotation;
        }
    }
}
