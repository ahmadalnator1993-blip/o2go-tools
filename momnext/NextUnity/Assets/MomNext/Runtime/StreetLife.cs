using System.Collections.Generic;
using MomNext.Core;
using UnityEngine;

namespace MomNext
{
    /// The living street around the chase (V5 items 05, 07, 09, 10), all pooled and switched on only near the runner:
    /// - neighbours on the pavement who turn to watch, laugh, cheer and point as he runs past with Mom behind him;
    /// - pigeons on the kerb that take off when he comes close;
    /// - leaves and dust blowing across the street;
    /// - the season's decorations strung across the street (lanterns, lights, flags, balloons, snowflakes) that sway,
    ///   with bulbs that glow brighter as the evening comes (Weather.Glow), and the season's token in place of some coins;
    /// - things that break when he knocks into them: fruit flying off a stall, crate planks, cardboard, newspapers,
    ///   at most 28 pieces moving at once.
    /// None of it touches the lanes: the pavement starts at 3.4 m, the outer lanes are at 1.9 m.
    [DefaultExecutionOrder(240)]
    public sealed class StreetLife : MonoBehaviour
    {
        public Transform Runner;
        public Weather Weather;
        public Material Template;          // any lit material of the scene: the shader the pieces are drawn with
        public System.Func<double, float> HeightAt;   // street height at a distance (slopes and roofs), or null
        public bool Reduced;

        readonly Dictionary<int, Material> _mats = new Dictionary<int, Material>();
        bool _built; float _t;

        // ---------- materials ----------
        Material M(Color c, float emit = 0, float smooth = .3f)
        {
            int key = ((int)(c.r * 255) << 24) ^ ((int)(c.g * 255) << 16) ^ ((int)(c.b * 255) << 8) ^ (int)(emit * 50) ^ ((int)(smooth * 10) << 4);
            if (_mats.TryGetValue(key, out var m)) return m;
            var sh = Template ? Template.shader : Shader.Find("Universal Render Pipeline/Lit");
            m = new Material(sh) { name = "Life" + key, enableInstancing = true };
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", null);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c); if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (emit > 0 && m.HasProperty("_EmissionColor")) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * emit); }
            return _mats[key] = m;
        }

        static GameObject P(PrimitiveType t, Transform parent, Vector3 pos, Vector3 scale, Material m, Vector3 euler = default)
        {
            var g = GameObject.CreatePrimitive(t); Object.Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localScale = scale; g.transform.localEulerAngles = euler;
            var r = g.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g;
        }

        float H(double z) => HeightAt == null ? 0 : HeightAt(z);

        // ---------- the run ----------
        float _zBase;   // world z where distance 0 is
        public void BeginRun(float zBase, Season season)
        {
            Build();
            _zBase = zBase; _season = season;
            for (int i = 0; i < _watch.Count; i++) { _watch[i].Z = -1e6f; _watch[i].Go.SetActive(false); }
            for (int i = 0; i < _birds.Count; i++) { _birds[i].Z = -1e6f; _birds[i].Go.SetActive(false); }
            _nextWatch = 25; _nextBird = 14; _nextDecor = 18;
            BuildDecor();
            foreach (var d in _decor) d.Go.SetActive(false);
            foreach (var p in _bits) { p.Life = 0; p.T.gameObject.SetActive(false); }
            Running = true;
        }

        public bool Running;
        public void EndRun() { Running = false; }

        void Build()
        {
            if (_built) return; _built = true;
            BuildWatchers(); BuildBirds(); BuildLeaves(); BuildBits();
        }

        void LateUpdate()
        {
            if (!_built || !Runner) return;
            float dt = Time.deltaTime; _t += dt;
            float z = Runner.position.z;
            if (Running) { TickWatchers(z, dt); TickBirds(z, dt); TickDecor(z, dt); }
            TickLeaves(z, dt);
            TickBits(dt);
            LateUpdatePointing();   // after the Animator has posed them this frame
        }

        // ---------- neighbours watching ----------
        sealed class Watcher { public GameObject Go; public Transform T; public Animator A; public float Z, Side; public bool Reacted; public int Kind; public Transform Arm; }
        readonly List<Watcher> _watch = new List<Watcher>();
        float _nextWatch;
        static readonly string[] WatchIds = { "neighbor", "grandpa", "guest_woman2", "football_kid2", "guest_man2", "kaak_seller", "grandma", "guest_woman1" };

        void BuildWatchers()
        {
            var root = new GameObject("Watchers").transform; root.SetParent(transform, false);
            for (int i = 0; i < 6; i++)
            {
                var id = WatchIds[i % WatchIds.Length];
                var holder = new GameObject("watcher_" + id).transform; holder.SetParent(root, false);
                var m = HeroModels.Spawn(id, holder, Vector3.zero, 0);
                Animator a = null;
                if (m == null)
                {   // no model in this build: a simple figure so the street still reacts
                    P(PrimitiveType.Capsule, holder, new Vector3(0, .85f, 0), new Vector3(.5f, .8f, .4f), M(Color.HSVToRGB(i * .17f % 1, .5f, .8f)));
                    P(PrimitiveType.Sphere, holder, new Vector3(0, 1.8f, 0), Vector3.one * .36f, M(new Color(.86f, .66f, .5f)));
                }
                else a = m.GetComponentInChildren<Animator>();
                Transform arm = null;
                if (m != null) foreach (var t in m.GetComponentsInChildren<Transform>(true)) if (t.name.EndsWith("RightArm", System.StringComparison.OrdinalIgnoreCase)) { arm = t; break; }
                holder.gameObject.SetActive(false);
                _watch.Add(new Watcher { Go = holder.gameObject, T = holder, A = a, Kind = i, Arm = arm, Z = -1e6f });
            }
        }

        static void Play(Animator a, params string[] states)
        {
            if (!a || !a.runtimeAnimatorController) return;
            foreach (var s in states) if (a.HasState(0, Animator.StringToHash(s))) { a.CrossFadeInFixedTime(s, .15f); return; }
        }

        void TickWatchers(float z, float dt)
        {
            float ahead = z + 75f;
            if (_nextWatch < ahead - _zBase && QualityTiers.Tier >= 0)
            {
                Watcher free = null; foreach (var w in _watch) if (!w.Go.activeSelf) { free = w; break; }
                if (free != null)
                {
                    free.Z = _zBase + _nextWatch; free.Side = Random.value < .5f ? -1 : 1; free.Reacted = false;
                    free.T.position = new Vector3(free.Side * (4.05f + Random.value * .4f), H(_nextWatch) + .16f, free.Z);
                    free.T.rotation = Quaternion.Euler(0, free.Side > 0 ? -90 : 90, 0);   // facing the street
                    free.Go.SetActive(true); Play(free.A, "Idle");
                }
                _nextWatch += 16f + Random.value * 18f;
            }
            foreach (var w in _watch)
            {
                if (!w.Go.activeSelf) continue;
                float d = w.Z - z;
                if (d < -12f) { w.Go.SetActive(false); continue; }
                // turn to follow the runner as he comes and goes
                var to = Runner.position - w.T.position; to.y = 0;
                if (to.sqrMagnitude > .01f) w.T.rotation = Quaternion.Slerp(w.T.rotation, Quaternion.LookRotation(to), dt * 4f);
                if (!w.Reacted && d < 11f) { w.Reacted = true; Play(w.A, w.Kind % 3 == 0 ? "Laugh" : w.Kind % 3 == 1 ? "Victory" : "LookBackLaugh", "Victory", "Idle"); }
            }
        }

        void LateUpdatePointing()
        {   // the children and neighbours point at the chase: right arm out toward the runner while he's close
            if (!Runner) return;
            foreach (var w in _watch)
            {
                if (!w.Go.activeSelf || !w.Arm || !w.Reacted) continue;
                float d = Mathf.Abs(w.Z - Runner.position.z); if (d > 9f) continue;
                float k = 1 - d / 9f;
                var want = (Runner.position + Vector3.up * 1.2f - w.Arm.position).normalized;
                var cur = w.Arm.rotation * Vector3.down;   // the arm hangs down in the bind pose
                w.Arm.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(cur, want), k * .8f) * w.Arm.rotation;
            }
        }

        // ---------- pigeons ----------
        sealed class Bird { public GameObject Go; public Transform T, WingL, WingR; public float Z, Fly; public Vector3 Dir; }
        readonly List<Bird> _birds = new List<Bird>();
        float _nextBird;

        void BuildBirds()
        {
            var root = new GameObject("Birds").transform; root.SetParent(transform, false);
            var grey = M(new Color(.55f, .57f, .62f)); var dark = M(new Color(.32f, .34f, .4f)); var beak = M(new Color(.95f, .6f, .2f));
            for (int i = 0; i < 8; i++)
            {
                var b = new GameObject("pigeon").transform; b.SetParent(root, false);
                P(PrimitiveType.Sphere, b, new Vector3(0, .12f, 0), new Vector3(.16f, .14f, .26f), grey);
                P(PrimitiveType.Sphere, b, new Vector3(0, .22f, .12f), Vector3.one * .1f, dark);
                P(PrimitiveType.Cube, b, new Vector3(0, .21f, .18f), new Vector3(.025f, .025f, .05f), beak);
                P(PrimitiveType.Cube, b, new Vector3(0, .12f, -.16f), new Vector3(.1f, .02f, .1f), dark);
                var wl = new GameObject("wingL").transform; wl.SetParent(b, false); wl.localPosition = new Vector3(-.07f, .15f, 0);
                P(PrimitiveType.Cube, wl, new Vector3(-.1f, 0, 0), new Vector3(.2f, .015f, .14f), dark);
                var wr = new GameObject("wingR").transform; wr.SetParent(b, false); wr.localPosition = new Vector3(.07f, .15f, 0);
                P(PrimitiveType.Cube, wr, new Vector3(.1f, 0, 0), new Vector3(.2f, .015f, .14f), dark);
                b.gameObject.SetActive(false);
                _birds.Add(new Bird { Go = b.gameObject, T = b, WingL = wl, WingR = wr, Z = -1e6f });
            }
        }

        void TickBirds(float z, float dt)
        {
            if (_nextBird < z + 60f - _zBase)
            {
                int flock = 2 + Random.Range(0, 3); float side = Random.value < .5f ? -1 : 1;
                for (int k = 0; k < flock; k++)
                {
                    Bird free = null; foreach (var b in _birds) if (!b.Go.activeSelf) { free = b; break; }
                    if (free == null) break;
                    free.Z = _zBase + _nextBird + Random.value * 2.5f; free.Fly = -1;
                    free.T.position = new Vector3(side * (3.55f + Random.value * .9f), H(free.Z - _zBase) + .16f, free.Z);
                    free.T.rotation = Quaternion.Euler(0, Random.value * 360, 0);
                    free.Dir = new Vector3(side * (.6f + Random.value * .5f), .9f + Random.value * .4f, .5f + Random.value).normalized;
                    free.Go.SetActive(true);
                }
                _nextBird += 22f + Random.value * 26f;
            }
            foreach (var b in _birds)
            {
                if (!b.Go.activeSelf) continue;
                float d = b.Z - z;
                if (b.Fly < 0)
                {   // pecking about until he's close
                    b.T.localRotation = Quaternion.Euler(Mathf.Max(0, Mathf.Sin(_t * 7 + b.Z) * 25), b.T.localEulerAngles.y, 0);
                    if (d < 10f + Random.value) b.Fly = 0;
                }
                else
                {
                    b.Fly += dt;
                    b.T.position += b.Dir * (6f + b.Fly * 4f) * dt;
                    b.T.rotation = Quaternion.Slerp(b.T.rotation, Quaternion.LookRotation(b.Dir), dt * 8);
                    float flap = Mathf.Sin(b.Fly * 38f) * 55f;
                    b.WingL.localRotation = Quaternion.Euler(0, 0, flap); b.WingR.localRotation = Quaternion.Euler(0, 0, -flap);
                    if (b.Fly > 3.5f) b.Go.SetActive(false);
                }
                if (d < -15f) b.Go.SetActive(false);
            }
        }

        // ---------- leaves and dust ----------
        Transform[] _leaves; Vector3[] _leafV;

        void BuildLeaves()
        {
            var root = new GameObject("Leaves").transform; root.SetParent(transform, false);
            _leaves = new Transform[14]; _leafV = new Vector3[14];
            var cols = new[] { new Color(.75f, .55f, .2f), new Color(.6f, .65f, .25f), new Color(.82f, .74f, .6f) };
            for (int i = 0; i < _leaves.Length; i++)
            {
                var g = P(PrimitiveType.Quad, root, Vector3.zero, i % 3 == 2 ? Vector3.one * .07f : new Vector3(.13f, .08f, 1), M(cols[i % 3], 0, .1f));
                _leaves[i] = g.transform; Respawn(i, 0, true);
            }
        }

        void Respawn(int i, float z, bool anywhere)
        {
            _leaves[i].position = new Vector3(Random.Range(-7f, 7f), Random.Range(.2f, 3.5f), z + (anywhere ? Random.Range(-4f, 34f) : Random.Range(18f, 36f)));
            _leafV[i] = new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(-.5f, .25f), Random.Range(-1f, .6f));
        }

        void TickLeaves(float z, float dt)
        {
            if (_leaves == null) return;
            bool on = QualityTiers.Tier > 0 && !Reduced;
            float wind = Mathf.Sin(_t * .35f) * 1.4f;
            for (int i = 0; i < _leaves.Length; i++)
            {
                var l = _leaves[i];
                if (l.gameObject.activeSelf != on) l.gameObject.SetActive(on);
                if (!on) continue;
                var v = _leafV[i] + new Vector3(wind, Mathf.Sin(_t * 3 + i) * .4f, 0);
                l.position += v * dt;
                l.rotation = Quaternion.Euler(_t * (90 + i * 13), _t * (60 + i * 7), _t * 40);
                if (l.position.z < z - 5f || l.position.y < .03f || Mathf.Abs(l.position.x) > 9f) Respawn(i, z, false);
            }
        }

        // ---------- the season's decorations ----------
        Season _season;
        sealed class Decor { public GameObject Go; public Transform T; public List<Transform> Hang = new List<Transform>(); public float Z; public List<Material> Bulbs = new List<Material>(); }
        readonly List<Decor> _decor = new List<Decor>();
        Season _decorBuiltFor = (Season)(-1);
        float _nextDecor;
        const float DecorEvery = 37f;

        void BuildDecor()
        {
            if (_decorBuiltFor == _season) return;
            foreach (var d in _decor) Destroy(d.Go);
            _decor.Clear(); _decorBuiltFor = _season;
            if (_season == Season.None) return;
            for (int i = 0; i < 4; i++) _decor.Add(MakeDecor(_season, i));
        }

        Decor MakeDecor(Season s, int index)
        {
            var d = new Decor(); var root = new GameObject("SeasonDecor_" + s).transform; root.SetParent(transform, false);
            d.Go = root.gameObject; d.T = root;
            var rope = M(new Color(.25f, .2f, .18f));
            // the rope across the street, sagging in the middle
            const int N = 13;
            for (int j = 0; j < N - 1; j++)
            {
                float x0 = -5.4f + j * 10.8f / (N - 1), x1 = x0 + 10.8f / (N - 1);
                float y0 = Sag(x0), y1 = Sag(x1);
                var seg = P(PrimitiveType.Cylinder, root, new Vector3((x0 + x1) / 2, (y0 + y1) / 2, 0), new Vector3(.025f, (x1 - x0) * .52f, .025f), rope);
                seg.transform.localRotation = Quaternion.FromToRotation(Vector3.up, new Vector3(x1 - x0, y1 - y0, 0));
            }
            Color[] party = { new Color(1f, .25f, .3f), new Color(1f, .78f, .15f), new Color(.2f, .75f, .4f), new Color(.2f, .55f, 1f), new Color(.75f, .35f, 1f) };
            for (int j = 1; j < N - 1; j++)
            {
                float x = -5.4f + j * 10.8f / (N - 1), y = Sag(x);
                var hang = new GameObject("hang").transform; hang.SetParent(root, false); hang.localPosition = new Vector3(x, y, 0);
                d.Hang.Add(hang);
                var c = party[(j + index) % party.Length];
                switch (s)
                {
                    case Season.Ramadan:
                        if (j % 2 == 0) { Lantern(hang, new Color(1f, .75f, .25f), d); }
                        else { var crescent = P(PrimitiveType.Cylinder, hang, new Vector3(0, -.3f, 0), new Vector3(.32f, .02f, .32f), M(new Color(1f, .85f, .4f), 1.2f), new Vector3(90, 0, 0)); P(PrimitiveType.Cylinder, crescent.transform, new Vector3(.25f, 0, 0), new Vector3(.8f, 1.2f, .8f), M(new Color(.16f, .2f, .38f))); }
                        break;
                    case Season.Eid:
                        Balloon(hang, c); break;
                    case Season.Christmas: case Season.NewYear: case Season.Wedding:
                        Bulb(hang, s == Season.Wedding ? new Color(1f, .9f, .7f) : c, d);
                        if (j % 3 == 0) { if (s == Season.Christmas) Star(hang); else if (s == Season.Wedding) Heart(hang); else Balloon(hang, party[(j + 2) % party.Length]); }
                        break;
                    case Season.Football:
                        Flag(hang, j % 2 == 0 ? new Color(.85f, .1f, .15f) : new Color(1f, 1f, 1f), j % 2 == 0 ? new Color(1f, 1f, 1f) : new Color(.1f, .5f, .2f)); break;
                    case Season.Summer: case Season.BackToSchool:
                        Flag(hang, c, new Color(1f, .95f, .8f)); break;
                    case Season.Winter: case Season.SnowDay:
                        Snowflake(hang); break;
                }
            }
            root.gameObject.SetActive(false);
            return d;
        }

        static float Sag(float x) => 5.9f - .9f * (1 - (x / 5.4f) * (x / 5.4f));

        void Lantern(Transform h, Color c, Decor d)
        {
            var glow = M(c, 1.4f); d.Bulbs.Add(glow);
            P(PrimitiveType.Cylinder, h, new Vector3(0, -.08f, 0), new Vector3(.02f, .08f, .02f), M(new Color(.3f, .25f, .2f)));
            P(PrimitiveType.Cylinder, h, new Vector3(0, -.35f, 0), new Vector3(.2f, .18f, .2f), glow);
            P(PrimitiveType.Cylinder, h, new Vector3(0, -.15f, 0), new Vector3(.24f, .03f, .24f), M(new Color(.75f, .55f, .2f), 0, .7f));
            P(PrimitiveType.Cylinder, h, new Vector3(0, -.54f, 0), new Vector3(.24f, .03f, .24f), M(new Color(.75f, .55f, .2f), 0, .7f));
        }
        void Bulb(Transform h, Color c, Decor d)
        {
            var glow = M(c, 1.6f); d.Bulbs.Add(glow);
            P(PrimitiveType.Sphere, h, new Vector3(0, -.1f, 0), Vector3.one * .13f, glow);
        }
        void Balloon(Transform h, Color c)
        {
            P(PrimitiveType.Cylinder, h, new Vector3(0, -.25f, 0), new Vector3(.006f, .25f, .006f), M(Color.white));
            P(PrimitiveType.Sphere, h, new Vector3(0, -.72f, 0), new Vector3(.36f, .44f, .36f), M(c, 0, .75f));
        }
        void Flag(Transform h, Color a, Color b)
        {
            var f = P(PrimitiveType.Cube, h, new Vector3(0, -.24f, 0), new Vector3(.36f, .42f, .01f), M(a, 0, .1f), new Vector3(0, 0, 45));
            P(PrimitiveType.Cube, f.transform, new Vector3(0, 0, -.6f), new Vector3(.5f, .5f, .9f), M(b, 0, .1f));
        }
        void Star(Transform h)
        {
            var gold = M(new Color(1f, .82f, .2f), .9f, .7f);
            for (int k = 0; k < 3; k++) P(PrimitiveType.Cube, h, new Vector3(0, -.42f, 0), new Vector3(.4f, .1f, .04f), gold, new Vector3(0, 0, k * 60));
        }
        void Heart(Transform h)
        {
            var red = M(new Color(.95f, .2f, .35f), .4f);
            P(PrimitiveType.Sphere, h, new Vector3(-.08f, -.38f, 0), Vector3.one * .2f, red);
            P(PrimitiveType.Sphere, h, new Vector3(.08f, -.38f, 0), Vector3.one * .2f, red);
            P(PrimitiveType.Cube, h, new Vector3(0, -.5f, 0), new Vector3(.2f, .2f, .12f), red, new Vector3(0, 0, 45));
        }
        void Snowflake(Transform h)
        {
            var ice = M(new Color(.85f, .95f, 1f), .5f, .8f);
            for (int k = 0; k < 3; k++) P(PrimitiveType.Cube, h, new Vector3(0, -.4f, 0), new Vector3(.46f, .045f, .03f), ice, new Vector3(0, 0, k * 60));
        }

        void TickDecor(float z, float dt)
        {
            if (_decor.Count == 0) return;
            if (_nextDecor < z + 110f - _zBase)
            {
                Decor free = null; foreach (var d in _decor) if (!d.Go.activeSelf || d.Z < z - 10f) { free = d; break; }
                if (free != null)
                {
                    free.Z = _zBase + _nextDecor;
                    free.T.position = new Vector3(0, H(_nextDecor), free.Z);
                    free.Go.SetActive(true);
                }
                _nextDecor += DecorEvery;
            }
            float glow = Weather ? Weather.Glow : 0;
            // the strings hang at about the chase camera's height, so they come down before they reach its lens
            // (otherwise a star or a balloon fills the screen for a moment as it passes over Mom)
            var cam = Camera.main; float cut = cam && cam.transform.forward.z > .3f ? Mathf.Max(z - 12f, cam.transform.position.z + 5f) : z - 12f;
            foreach (var d in _decor)
            {
                if (!d.Go.activeSelf) continue;
                if (d.Z < cut) { d.Go.SetActive(false); continue; }
                for (int i = 0; i < d.Hang.Count; i++)
                {   // swaying in the wind
                    float a = Reduced ? 0 : Mathf.Sin(_t * 1.7f + i * .7f + d.Z) * 9f;
                    d.Hang[i].localRotation = Quaternion.Euler(a * .4f, 0, a);
                }
            }
            // the bulbs and lanterns: soft by day, bright at sunset and night
            if (Mathf.Abs(glow - _decorGlow) > .03f)
            {
                _decorGlow = glow;
                foreach (var d in _decor) foreach (var m in d.Bulbs)
                {
                    if (!m.HasProperty("_EmissionColor") || !m.HasProperty("_BaseColor")) continue;
                    m.SetColor("_EmissionColor", m.GetColor("_BaseColor") * Mathf.Lerp(.6f, 2.6f, glow));
                }
            }
        }
        float _decorGlow = -1;

        // ---------- season tokens on the coin trail ----------
        readonly Dictionary<Season, GameObject> _tokenProto = new Dictionary<Season, GameObject>();

        /// Turns a coin view into the season's token (or back into a coin). Called every frame for each coin on screen.
        public void ShowToken(GameObject coin, bool token)
        {
            var spin = coin.transform.Find("spin");
            var tk = coin.transform.Find("season_token");
            if (token && tk == null && _season != Season.None)
            {
                tk = MakeToken(_season).transform; tk.SetParent(coin.transform, false); tk.localPosition = new Vector3(0, .9f, 0); tk.name = "season_token";
            }
            if (spin && spin.gameObject.activeSelf == token) spin.gameObject.SetActive(!token);
            if (tk)
            {
                if (tk.gameObject.activeSelf != token) tk.gameObject.SetActive(token);
                if (token) { tk.Rotate(0, 150 * Time.deltaTime, 0, Space.World); tk.localPosition = new Vector3(0, .9f + Mathf.Sin(Time.time * 4) * .08f, 0); }
            }
        }

        GameObject MakeToken(Season s)
        {
            var root = new GameObject("token").transform;
            var gold = M(new Color(1f, .8f, .2f), .5f, .7f);
            switch (s)
            {
                case Season.Ramadan:
                    P(PrimitiveType.Cylinder, root, Vector3.zero, new Vector3(.32f, .26f, .32f), M(new Color(1f, .7f, .25f), 1.5f));
                    P(PrimitiveType.Cylinder, root, new Vector3(0, .28f, 0), new Vector3(.38f, .04f, .38f), gold);
                    P(PrimitiveType.Cylinder, root, new Vector3(0, -.28f, 0), new Vector3(.38f, .04f, .38f), gold);
                    P(PrimitiveType.Sphere, root, new Vector3(0, .38f, 0), Vector3.one * .1f, gold);
                    break;
                case Season.Eid:   // a maamoul cookie with sugar on top
                    P(PrimitiveType.Cylinder, root, Vector3.zero, new Vector3(.44f, .12f, .44f), M(new Color(.85f, .62f, .32f)));
                    P(PrimitiveType.Sphere, root, new Vector3(0, .1f, 0), new Vector3(.38f, .14f, .38f), M(new Color(.98f, .96f, .92f)));
                    break;
                case Season.Summer:
                    P(PrimitiveType.Cylinder, root, new Vector3(0, -.12f, 0), new Vector3(.18f, .2f, .18f), M(new Color(.85f, .6f, .3f)));
                    P(PrimitiveType.Sphere, root, new Vector3(0, .16f, 0), Vector3.one * .3f, M(new Color(1f, .6f, .75f), .2f, .6f));
                    P(PrimitiveType.Sphere, root, new Vector3(0, .36f, 0), Vector3.one * .22f, M(new Color(.7f, 1f, .75f), .2f, .6f));
                    break;
                case Season.BackToSchool:   // a yellow pencil (HaraGame.Progress season work)
                    P(PrimitiveType.Cube, root, Vector3.zero, new Vector3(.12f, .5f, .12f), M(new Color(1f, .8f, .15f)));
                    P(PrimitiveType.Cube, root, new Vector3(0, .3f, 0), new Vector3(.08f, .1f, .08f), M(new Color(.95f, .55f, .6f)));
                    break;
                case Season.SnowDay:
                case Season.Winter:
                    var ice = M(new Color(.8f, .95f, 1f), 1f, .9f);
                    for (int k = 0; k < 3; k++) P(PrimitiveType.Cube, root, Vector3.zero, new Vector3(.55f, .06f, .05f), ice, new Vector3(0, 0, k * 60));
                    break;
                case Season.Christmas:
                    P(PrimitiveType.Cube, root, Vector3.zero, Vector3.one * .4f, M(new Color(.85f, .15f, .2f), .3f));
                    P(PrimitiveType.Cube, root, Vector3.zero, new Vector3(.42f, .42f, .09f), gold);
                    P(PrimitiveType.Cube, root, Vector3.zero, new Vector3(.09f, .42f, .42f), gold);
                    break;
                case Season.NewYear:
                    P(PrimitiveType.Cylinder, root, Vector3.zero, new Vector3(.14f, .3f, .14f), M(new Color(.3f, .5f, 1f), .5f));
                    P(PrimitiveType.Cube, root, new Vector3(0, .36f, 0), new Vector3(.18f, .12f, .18f), M(new Color(1f, .3f, .4f), .6f), new Vector3(45, 0, 45));
                    P(PrimitiveType.Sphere, root, new Vector3(0, -.34f, 0), Vector3.one * .1f, M(new Color(1f, .85f, .3f), 2f));
                    break;
                case Season.Football:
                    P(PrimitiveType.Sphere, root, Vector3.zero, Vector3.one * .42f, M(Color.white, .15f, .4f));
                    for (int k = 0; k < 4; k++) P(PrimitiveType.Sphere, root, Quaternion.Euler(0, k * 90, k * 40) * new Vector3(0, 0, .18f), Vector3.one * .12f, M(new Color(.1f, .1f, .12f)));
                    break;
                case Season.Wedding:
                    P(PrimitiveType.Cylinder, root, new Vector3(0, -.2f, 0), new Vector3(.04f, .22f, .04f), M(new Color(.2f, .55f, .25f)));
                    P(PrimitiveType.Sphere, root, new Vector3(0, .1f, 0), new Vector3(.3f, .26f, .3f), M(new Color(.9f, .15f, .3f), .3f, .5f));
                    break;
            }
            return root.gameObject;
        }

        // ---------- things that break ----------
        sealed class Bit { public Transform T; public Vector3 V, Spin; public float Life, Floor; public Renderer R; }
        readonly List<Bit> _bits = new List<Bit>();
        int _bitNext;
        public const int MaxBits = 28;

        void BuildBits()
        {
            var root = new GameObject("Debris").transform; root.SetParent(transform, false);
            for (int i = 0; i < MaxBits; i++)
            {
                var g = P(i % 3 == 0 ? PrimitiveType.Sphere : PrimitiveType.Cube, root, Vector3.zero, Vector3.one * .15f, M(Color.white));
                g.SetActive(false);
                _bits.Add(new Bit { T = g.transform, R = g.GetComponent<Renderer>() });
            }
        }

        /// A burst of pieces at `at` for a knocked obstacle: what flies depends on what it was.
        public void Burst(HazType t, Vector3 at, float speed)
        {
            if (!_built) return;
            int n; Color[] cols; Vector3 size; bool round;
            switch (t)
            {
                case HazType.Stall: case HazType.Food: n = 9; cols = new[] { new Color(1f, .55f, .1f), new Color(.9f, .15f, .15f), new Color(.95f, .85f, .2f), new Color(.4f, .75f, .25f) }; size = Vector3.one * .16f; round = true; break;
                case HazType.Melon: n = 6; cols = new[] { new Color(.25f, .6f, .25f), new Color(.95f, .3f, .35f) }; size = new Vector3(.28f, .1f, .2f); round = false; break;
                case HazType.Box: n = 6; cols = new[] { new Color(.72f, .55f, .35f), new Color(.65f, .48f, .3f) }; size = new Vector3(.38f, .03f, .3f); round = false; break;
                case HazType.Wall: n = 7; cols = new[] { new Color(.6f, .42f, .25f), new Color(.5f, .35f, .2f) }; size = new Vector3(.6f, .05f, .12f); round = false; break;
                case HazType.Crowd: case HazType.Laundry: n = 6; cols = new[] { new Color(.92f, .92f, .88f), new Color(.85f, .85f, .8f) }; size = new Vector3(.32f, .01f, .24f); round = false; break;   // newspapers, cloth
                case HazType.Rug: n = 5; cols = new[] { new Color(.55f, .25f, .45f), new Color(.85f, .7f, .3f) }; size = new Vector3(.25f, .02f, .25f); round = false; break;
                default: n = 4; cols = new[] { new Color(.8f, .75f, .65f) }; size = Vector3.one * .12f; round = false; break;
            }
            if (QualityTiers.Tier == 0) n = Mathf.Max(3, n / 2);
            bool paper = t == HazType.Crowd || t == HazType.Laundry;
            for (int i = 0; i < n; i++)
            {
                var b = _bits[_bitNext]; _bitNext = (_bitNext + 1) % _bits.Count;
                b.T.gameObject.SetActive(true);
                b.T.position = at + new Vector3(Random.Range(-.4f, .4f), Random.Range(.3f, 1f), Random.Range(-.2f, .3f));
                b.T.localScale = round ? size * Random.Range(.8f, 1.25f) : Vector3.Scale(size, new Vector3(Random.Range(.7f, 1.2f), 1, Random.Range(.7f, 1.2f)));
                b.T.rotation = Random.rotation;
                b.R.sharedMaterial = M(cols[i % cols.Length], 0, round ? .6f : .2f);
                b.V = new Vector3(Random.Range(-3.5f, 3.5f), Random.Range(3f, 6.5f) * (paper ? .8f : 1), speed * Random.Range(.25f, .6f));
                b.Spin = new Vector3(Random.Range(-600f, 600f), Random.Range(-400f, 400f), Random.Range(-600f, 600f));
                b.Life = paper ? 2.2f : 1.6f; b.Floor = at.y;
            }
        }

        void TickBits(float dt)
        {
            foreach (var b in _bits)
            {
                if (b.Life <= 0) continue;
                b.Life -= dt;
                bool paper = b.T.localScale.y < .02f;
                b.V.y -= (paper ? 4f : 16f) * dt;
                if (paper) b.V.x += Mathf.Sin(Time.time * 6 + b.Spin.x) * 8f * dt;   // newspapers flutter
                b.T.position += b.V * dt;
                b.T.Rotate(b.Spin * dt, Space.World);
                if (b.T.position.y < b.Floor + .05f) { var p = b.T.position; p.y = b.Floor + .05f; b.T.position = p; b.V.y = Mathf.Abs(b.V.y) * .35f; b.V.x *= .6f; b.V.z *= .6f; b.Spin *= .5f; }
                if (b.Life < .3f) b.T.localScale *= Mathf.Clamp01(1 - dt / .3f);
                if (b.Life <= 0) b.T.gameObject.SetActive(false);
            }
        }

    }
}
