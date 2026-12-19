using MomNext.Core;
using UnityEngine;

namespace MomNext
{
    /// One cast member shown by the runtime (aunt, uncle, Dad running with the kid, the sister, the street cat...): the Blender
    /// model from Resources/Cast with its own Animator, or a palette figure when the model is not in the build.
    public sealed class CastActor
    {
        public readonly string Id;
        public readonly Transform T;
        public readonly CharacterRig Rig;
        public readonly bool HasModel;

        CastActor(string id, Transform t, CharacterRig rig, bool model) { Id = id; T = t; Rig = rig; HasModel = model; }

        public static CastActor Make(string id, Transform parent, HaraPalette art, Color fallback, float height = 1.7f)
        {
            var root = new GameObject("Actor_" + id).transform; root.SetParent(parent, false);
            var m = HeroModels.Spawn(id, root, Vector3.zero);
            if (m == null)
            {   // a plain figure in the palette until the cast models are imported
                var holder = new GameObject("Placeholder").transform; holder.SetParent(root, false);
                var mat = art != null ? (art.Limestone != null ? art.Limestone : art.Wall) : null;
                float h = height;
                Part(PrimitiveType.Capsule, holder, new Vector3(0, h * .45f, 0), new Vector3(h * .3f, h * .45f, h * .25f), mat, fallback);
                Part(PrimitiveType.Sphere, holder, new Vector3(0, h * .98f, 0), Vector3.one * h * .2f, mat, new Color(.85f, .68f, .55f));
            }
            var rig = root.gameObject.AddComponent<CharacterRig>();   // Awake finds the model's Animator
            var a = new CastActor(id, root, rig, m != null);
            rig.Play("Idle");
            return a;
        }

        static void Part(PrimitiveType p, Transform parent, Vector3 pos, Vector3 scale, Material m, Color c)
        {
            var g = GameObject.CreatePrimitive(p);
            Object.Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localScale = scale;
            if (m != null) g.GetComponent<Renderer>().sharedMaterial = m;
            HaraPalette.Tint(g, c);
        }

        public bool Visible => T.gameObject.activeSelf;
        public void Show(bool on) { if (T.gameObject.activeSelf != on) T.gameObject.SetActive(on); }
        public void Play(string s) => Rig.Play(s);
        public void Tick(float dt, float speed) => Rig.Tick(dt, speed, 0, false);
        public Vector3 Hand => T.position + T.rotation * new Vector3(.35f, 1.35f, .2f);
        public void Destroy() { if (T) Object.Destroy(T.gameObject); }
    }

    /// The aunt and the uncle (Mom's sister and brother) who join the chase at 26 s and 42 s and follow Mom for the rest of
    /// the run, at the web game's offsets. They come in from behind, fall when the football hits them, and get back up.
    public sealed class Chasers : MonoBehaviour
    {
        public HaraPalette Art;
        CastActor _aunt, _uncle, _umm;
        readonly Follower _a = new Follower(-1.3f, .7f), _u = new Follower(1.35f, 1f);
        /// Round v4: the weekly boss Um Mohammad from next door runs on Mom's other side (EndlessDirector.Chase.cs).
        readonly Follower _m = new Follower(1.5f, 1.5f);

        sealed class Follower
        {
            public readonly float Dx, Dz;
            public float Lag = -1, FrozenZ; public bool Down; public float ActUntil;
            public Follower(float dx, float dz) { Dx = dx; Dz = dz; }
        }

        public void Clear()
        {
            _a.Lag = _u.Lag = _m.Lag = -1; _a.Down = _u.Down = _m.Down = false;
            if (_aunt != null) _aunt.Show(false);
            if (_uncle != null) _uncle.Show(false);
            if (_umm != null) _umm.Show(false);
        }

        public Vector3 AuntHand => _aunt != null && _aunt.Visible ? _aunt.Hand : Vector3.zero;
        public Vector3 UncleHand => _uncle != null && _uncle.Visible ? _uncle.Hand : Vector3.zero;
        public Transform Aunt => _aunt != null && _aunt.Visible ? _aunt.T : null;
        public Transform Uncle => _uncle != null && _uncle.Visible ? _uncle.T : null;
        public Vector3 UmmHand => _umm != null && _umm.Visible ? _umm.Hand : Vector3.zero;
        public Transform Umm => _umm != null && _umm.Visible ? _umm.T : null;

        /// A relative's throw: a quick arm swing ("Role" is the aunt's wave and the uncle's shout in the cast clips).
        public void Throw(string who)
        {
            var f = who == "aunt" ? _a : who == "uncle" ? _u : who == "umm" ? _m : null;
            if (f != null) f.ActUntil = Time.time + .5f;
        }

        public void Tick(EndlessDirector e, Transform mom, float dt)
        {
            if (e.AuntJoined && _aunt == null) _aunt = CastActor.Make("aunt", transform, Art, new Color(.55f, .25f, .45f));
            if (e.UncleJoined && _uncle == null) _uncle = CastActor.Make("uncle", transform, Art, new Color(.3f, .4f, .3f), 1.8f);
            Follow(_aunt, _a, e.AuntJoined, e.AuntDown > 0, e, mom, dt);
            Follow(_uncle, _u, e.UncleJoined, e.UncleDown > 0, e, mom, dt);
            if (e.BossUp && _umm == null) _umm = CastActor.Make("neighbor", transform, Art, new Color(.7f, .45f, .6f));   // the balcony neighbour's model
            Follow(_umm, _m, e.BossUp, false, e, mom, dt);
        }

        void Follow(CastActor who, Follower f, bool joined, bool down, EndlessDirector e, Transform mom, float dt)
        {
            if (who == null) return;
            bool show = joined && !e.Finished;
            who.Show(show);
            if (!show) { f.Lag = -1; return; }
            var m = mom.position;
            float tx = Mathf.Clamp(m.x + f.Dx, -2.8f, 2.8f), tz = m.z - f.Dz;
            if (f.Lag < 0) f.Lag = 14f;                                   // joins from behind and catches up
            if (down && !f.Down) { f.Down = true; f.FrozenZ = who.T.position.z; }
            if (!down && f.Down) { f.Down = false; f.Lag = Mathf.Max(0, tz - who.T.position.z); }
            Vector3 p;
            if (f.Down) p = new Vector3(who.T.position.x, m.y, f.FrozenZ);     // on the ground; the street runs on without them
            else
            {
                f.Lag = Mathf.MoveTowards(f.Lag, 0, 5f * dt);
                p = new Vector3(Mathf.Lerp(who.T.position.x, tx, Mathf.Clamp01(dt * 4)), m.y, tz - f.Lag);
            }
            who.T.position = p;
            who.T.rotation = Quaternion.identity;
            who.Play(f.Down ? "Fall" : Time.time < f.ActUntil ? "Role" : "Run");
            who.Tick(dt, f.Down ? 0 : e.Speed);
        }
    }
}
