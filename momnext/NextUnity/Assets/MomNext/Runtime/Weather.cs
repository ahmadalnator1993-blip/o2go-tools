using MomNext.Core;
using UnityEngine;

namespace MomNext
{
    /// Rain and blackout pictures for the endless events. Since round v4 (fifty-list 41) the weather changes play too, always
    /// where the player can see it: in the rain the street is slippery (Core/Feel.cs RainGrip: a lane change slides a little,
    /// shown with a skid splash), and at night or in a blackout the fog closes in, never nearer than a fair distance for the
    /// speed he runs (NightView). In a blackout the runner carries a headlight cone and every obstacle switches on its glow
    /// strip (Hazard.Lit), so nothing becomes unreadable.
    public sealed class Weather : MonoBehaviour
    {
        public Light Sun;
        public Light Headlight;          // spot light on the runner, pointing down the lane
        public Transform Runner;
        public GameObject WetSheen;      // glossy transparent plane under the runner while it rains
        public Material RainMat;
        public int Drops = 140;

        float _rain, _dark, _sun0, _head0;
        /// The run's speed (m/s), set by the game every running frame: the night fog keeps a fair view for it.
        public float RunSpeed = 13f;
        /// Share of rain drops kept (performance mode and the low tier keep fewer, Core/Feel.cs PerfRules.Extras).
        public float Extras = 1f;
        float _fogS0 = NightView.DayStart, _fogE0 = NightView.DayEnd, _fogS = -1, _fogE = -1; bool _fogLinear;
        // Time of day (presentation only, like the weather). The clock runs 0 sunrise, 1 morning, 2 afternoon, 3 sunset,
        // 4 night and back to sunrise, blending smoothly between them; in an endless run it turns about one step every
        // 40 seconds, so a long run sees the sun go down and the street lamps and windows come on. At night every obstacle
        // keeps its glow strip on and the runner's headlight stays on at low power, so the street reads as well as by day.
        public float Clock { get; private set; } = 2f;
        public bool Cycle;                       // the clock turns by itself (endless runs); a fixed time switches it off
        public float CycleRate = 1f / 40f;       // steps per second
        public float Glow { get; private set; }  // 0 daylight .. 1 night: lamps and windows
        public int TimeOfDay => Clock < .5f || Clock >= 4.5f ? 1 : Clock < 1.5f ? 1 : Clock < 2.5f ? 0 : Clock < 3.5f ? 2 : 3;
        public bool Night => Glow > .6f;
        float _daySun; Color _daySunCol, _dayAmb, _dayEqu, _dayGnd, _dayFog; Quaternion _daySunRot; Material _sky; Color _dayTint; float _dayExp, _dayAtmo;
        Key[] _keys;
        struct Key { public Quaternion Rot; public Color Col, Sky, Eq, Gnd, Fog, Tint; public float Pow, Exp, Atmo, Head, Glow; }
        readonly System.Collections.Generic.List<Material> _windows = new System.Collections.Generic.List<Material>(), _lamps = new System.Collections.Generic.List<Material>();
        readonly System.Collections.Generic.List<Color> _win0 = new System.Collections.Generic.List<Color>(), _lamp0 = new System.Collections.Generic.List<Color>();
        float _glowShown = -1;
        Color _amb0, _equ0, _gnd0, _fog0;
        Transform[] _drops;
        bool _init; float _cycleAcc;
        // round v5 (rush6): each quarter's own light (DistrictLook.Tone, Core DistrictLooks.Tone) on top of the time of day
        Color _sunCol0 = Color.white, _tint0 = Color.white; float _lampFloor, _lampShown = -1;

        void Init()
        {
            if (_init) return;
            _init = true;
            _sun0 = Sun ? Sun.intensity : 1f;
            _amb0 = RenderSettings.ambientSkyColor; _equ0 = RenderSettings.ambientEquatorColor; _gnd0 = RenderSettings.ambientGroundColor; _fog0 = RenderSettings.fogColor;
            _daySun = _sun0; _dayAmb = _amb0; _dayEqu = _equ0; _dayGnd = _gnd0; _dayFog = _fog0;
            _fogLinear = RenderSettings.fog && RenderSettings.fogMode == FogMode.Linear;
            if (_fogLinear) { _fogS0 = RenderSettings.fogStartDistance; _fogE0 = RenderSettings.fogEndDistance; }
            if (Sun) { _daySunCol = Sun.color; _daySunRot = Sun.transform.rotation; _sunCol0 = _daySunCol; }
            if (RenderSettings.skybox && RenderSettings.skybox.HasProperty("_SkyTint"))
            {
                _sky = new Material(RenderSettings.skybox) { name = "SkyRuntime" }; RenderSettings.skybox = _sky;
                _dayTint = _sky.GetColor("_SkyTint"); _tint0 = _dayTint; _dayExp = _sky.GetFloat("_Exposure"); _dayAtmo = _sky.GetFloat("_AtmosphereThickness");
            }
            _drops = new Transform[Drops];
            var root = new GameObject("Rain").transform; root.SetParent(transform, false);
            for (int i = 0; i < Drops; i++)
            {
                var d = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(d.GetComponent<Collider>());
                d.transform.SetParent(root, false); d.transform.localScale = new Vector3(.02f, .55f, .02f);
                if (RainMat) d.GetComponent<Renderer>().sharedMaterial = RainMat;
                d.SetActive(false); _drops[i] = d.transform;
            }
            if (Headlight) Headlight.enabled = false;
            if (WetSheen) WetSheen.SetActive(false);
            BuildKeys();
            BuildSplashes();
        }

        static Key K(Vector2 rot, Color col, float pow, Color sky, Color eq, Color gnd, Color fog, Color tint, float exp, float atmo, float head, float glow)
            => new Key { Rot = Quaternion.Euler(rot.x, rot.y, 0), Col = col, Pow = pow, Sky = sky, Eq = eq, Gnd = gnd, Fog = fog, Tint = tint, Exp = exp, Atmo = atmo, Head = head, Glow = glow };

        void BuildKeys()
        {
            _keys = new[]
            {
                K(new Vector2(5, 72), new Color(1f, .64f, .42f), .62f, new Color(.86f, .78f, .92f), new Color(1f, .8f, .72f), new Color(.86f, .76f, .72f), new Color(.96f, .72f, .6f), new Color(.72f, .5f, .58f), .95f, 1.5f, 1.2f, .3f),   // sunrise
                K(new Vector2(20, 55), new Color(1f, .84f, .66f), .88f, new Color(.92f, .92f, 1f), new Color(1f, .93f, .86f), Color.white, new Color(.94f, .87f, .8f), new Color(.58f, .6f, .82f), 1.1f, 1.1f, 0, 0),        // morning
                new Key { Rot = _daySunRot, Col = _daySunCol, Pow = 1f, Sky = Color.white, Eq = Color.white, Gnd = Color.white, Fog = _dayFog, Tint = _dayTint, Exp = _dayExp, Atmo = _dayAtmo },  // afternoon (the scene's own light)
                K(new Vector2(8, -62), new Color(1f, .58f, .32f), .8f, new Color(.82f, .7f, .85f), new Color(1f, .74f, .6f), new Color(.8f, .66f, .6f), new Color(.93f, .6f, .42f), new Color(.8f, .45f, .42f), 1f, 1.7f, .6f, .45f),  // sunset
                K(new Vector2(38, 20), new Color(.55f, .66f, 1f), .3f, new Color(.34f, .38f, .55f), new Color(.3f, .3f, .4f), new Color(.28f, .28f, .32f), new Color(.07f, .09f, .15f), new Color(.08f, .1f, .22f), .22f, .6f, 3.2f, 1f),  // night
            };
            // the lamps and windows of the street: shared materials, so one change lights every pooled chunk
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null) continue;
                    var n = m.name.Replace(" (Instance)", "").ToLowerInvariant();
                    bool lamp = n == "lampglow" || n == "light_bulb" || n == "festivebulb";
                    bool win = n == "glass";
                    if (!lamp && !win) continue;
                    var list = lamp ? _lamps : _windows; if (list.Contains(m)) continue;
                    list.Add(m); (lamp ? _lamp0 : _win0).Add(m.HasProperty("_EmissionColor") && m.IsKeywordEnabled("_EMISSION") ? m.GetColor("_EmissionColor") : Color.black);
                }
        }

        /// A fixed time of day (stages, the school run, the night capture): 0 day, 1 morning, 2 sunset, 3 night. Stops the clock.
        public void SetTimeOfDay(int t)
        {
            Cycle = false;
            SetClock(t switch { 1 => 1f, 2 => 3f, 3 => 4f, _ => 2f });
        }

        /// Any point of the day, blended between its two neighbours (5 wraps to 0, sunrise).
        public void SetClock(float c)
        {
            Init();
            Clock = Mathf.Repeat(c, 5f);
            int i = Mathf.FloorToInt(Clock) % 5; var a = _keys[i]; var b = _keys[(i + 1) % 5];
            float k = Mathf.SmoothStep(0, 1, Clock - Mathf.Floor(Clock));
            _sunCol0 = Color.Lerp(a.Col, b.Col, k);
            if (Sun) { Sun.color = _sunCol0; Sun.transform.rotation = Quaternion.Slerp(a.Rot, b.Rot, k); }
            _sun0 = _daySun * Mathf.Lerp(a.Pow, b.Pow, k);
            _amb0 = _dayAmb * Color.Lerp(a.Sky, b.Sky, k); _equ0 = _dayEqu * Color.Lerp(a.Eq, b.Eq, k); _gnd0 = _dayGnd * Color.Lerp(a.Gnd, b.Gnd, k); _fog0 = Color.Lerp(a.Fog, b.Fog, k);
            _tint0 = Color.Lerp(a.Tint, b.Tint, k);
            if (_sky) { _sky.SetColor("_SkyTint", _tint0); _sky.SetFloat("_Exposure", Mathf.Lerp(a.Exp, b.Exp, k)); _sky.SetFloat("_AtmosphereThickness", Mathf.Lerp(a.Atmo, b.Atmo, k)); }
            _head0 = Mathf.Lerp(a.Head, b.Head, k);
            Glow = Mathf.Lerp(a.Glow, b.Glow, k);
            ShowGlow();
            if (_rain < 0) _rain = 0;
            Tick(0, _rain > .5f, _dark > .5f);   // apply now
        }

        void ShowGlow()
        {
            if (Mathf.Abs(Glow - _glowShown) < .02f && Mathf.Abs(_lampFloor - _lampShown) < .02f) return;
            _glowShown = Glow; _lampShown = _lampFloor;
            float lampGlow = Mathf.Max(Glow, _lampFloor);
            for (int i = 0; i < _windows.Count; i++)
            {
                var m = _windows[i]; if (!m || !m.HasProperty("_EmissionColor")) continue;
                var c = Color.Lerp(_win0[i], new Color(1.25f, .86f, .42f), Glow * .9f);
                if (c.maxColorComponent > .02f) m.EnableKeyword("_EMISSION"); else m.DisableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c);
            }
            for (int i = 0; i < _lamps.Count; i++)
            {
                var m = _lamps[i]; if (!m || !m.HasProperty("_EmissionColor")) continue;
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", _lamp0[i].maxColorComponent > .01f ? _lamp0[i] * Mathf.Lerp(.35f, 2.2f, lampGlow) : new Color(2.4f, 1.9f, 1.1f) * lampGlow);
            }
        }

        public void Tick(float dt, bool rain, bool blackout)
        {
            Init();
            if (Cycle && dt > 0 && dt < .5f) { Clock = Mathf.Repeat(Clock + dt * CycleRate, 5f); _cycleAcc += dt; if (_cycleAcc > .25f) { _cycleAcc = 0; SetClock(Clock); } }
            _rain = _rain < 0 ? 0 : Mathf.MoveTowards(_rain, rain ? 1 : 0, dt * 1.5f);
            _dark = Mathf.MoveTowards(_dark, blackout ? 1 : 0, dt * 2.5f);

            var tone = DistrictLook.Tone;   // the quarter's own light, blended at each border (Districts.cs)
            if (Sun)
            {
                Sun.intensity = _sun0 * tone.SunPow * Mathf.Lerp(1f, .45f, _rain) * Mathf.Lerp(1f, .06f, _dark);
                Sun.color = DistrictLook.Mul(_sunCol0, tone.SunR, tone.SunG, tone.SunB);
            }
            float amb = Mathf.Lerp(1f, .75f, _rain) * Mathf.Lerp(1f, .18f, _dark);
            RenderSettings.ambientSkyColor = DistrictLook.Mul(_amb0, tone.SkyR, tone.SkyG, tone.SkyB) * amb;
            RenderSettings.ambientEquatorColor = DistrictLook.Mul(_equ0, tone.EqR, tone.EqG, tone.EqB) * amb;
            RenderSettings.ambientGroundColor = DistrictLook.Mul(_gnd0, tone.EqR, tone.EqG, tone.EqB) * amb;
            RenderSettings.fogColor = Color.Lerp(Color.Lerp(DistrictLook.Mul(_fog0, tone.FogR, tone.FogG, tone.FogB), new Color(.55f, .58f, .62f), _rain), new Color(.05f, .06f, .09f), _dark);
            if (_sky) _sky.SetColor("_SkyTint", DistrictLook.Mul(_tint0, tone.TintR, tone.TintG, tone.TintB));
            if (Mathf.Abs(tone.Lamp - _lampFloor) > .02f) { _lampFloor = tone.Lamp; ShowGlow(); }   // the bazaar's lanterns glow even by day
            if (_fogLinear)
            {   // the night closes the view in, never nearer than NightView's fair radius for this speed
                NightView.Fog(Glow, _dark > .5f, RunSpeed, _fogS0, _fogE0, out var fs, out var fe);
                if (_fogS < 0 || dt <= 0) { _fogS = fs; _fogE = fe; }
                else { _fogS = Mathf.MoveTowards(_fogS, fs, dt * 40f); _fogE = Mathf.MoveTowards(_fogE, fe, dt * 60f); if (_fogS < fs) _fogS = fs; }   // the clear part never lags behind the fair radius
                RenderSettings.fogStartDistance = _fogS; RenderSettings.fogEndDistance = Mathf.Max(_fogE, _fogS + NightView.MinFade);
            }

            if (Headlight)
            {
                float hl = Mathf.Max(6f * _dark, _head0);
                Headlight.enabled = hl > 0.05f;
                Headlight.intensity = hl;
                if (Runner) { Headlight.transform.position = Runner.position + new Vector3(0, 2.2f, -.6f); Headlight.transform.rotation = Quaternion.LookRotation(new Vector3(0, -.28f, 1f)); }
            }
            if (WetSheen)
            {
                WetSheen.SetActive(_rain > 0.01f);
                if (Runner) WetSheen.transform.position = new Vector3(0, .01f, Runner.position.z + 20f);
            }
            if (Runner == null) return;
            TickSplashes(dt);
            int live = Mathf.RoundToInt(_drops.Length * _rain * Mathf.Clamp01(Extras));
            for (int i = 0; i < _drops.Length; i++)
            {
                var d = _drops[i];
                bool on = i < live;
                if (d.gameObject.activeSelf != on) d.gameObject.SetActive(on);
                if (!on) continue;
                var p = d.position - new Vector3(0, 22f * dt, 0);
                if (p.y < Runner.position.y - .5f || p.z < Runner.position.z - 6f || p.z > Runner.position.z + 40f)
                    p = Runner.position + new Vector3(Random.Range(-7f, 7f), Random.Range(4f, 10f), Random.Range(-2f, 38f));   // presentation only, not the run's seed
                d.position = p;
            }
        }

        // ---------- footstep splashes and the sound of rain ----------
        Transform[] _splash; float[] _splashAge; int _splashNext; float _stepT; AudioSource _rainSrc; float _lastFootY, _lastX;

        void BuildSplashes()
        {
            _splash = new Transform[10]; _splashAge = new float[10];
            var root = new GameObject("Splashes").transform; root.SetParent(transform, false);
            Material m = RainMat ? new Material(RainMat) { name = "SplashMat" } : null;
            for (int i = 0; i < _splash.Length; i++)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(g.GetComponent<Collider>());
                g.name = "Splash"; g.transform.SetParent(root, false); if (m) g.GetComponent<Renderer>().sharedMaterial = m;
                g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                g.SetActive(false); _splash[i] = g.transform; _splashAge[i] = 9;
            }
            _rainSrc = gameObject.AddComponent<AudioSource>(); _rainSrc.loop = true; _rainSrc.playOnAwake = false; _rainSrc.volume = 0; _rainSrc.spatialBlend = 0;
            _rainSrc.clip = RainClip();
        }

        static AudioClip RainClip()
        {   // two seconds of soft filtered noise with a few drips: loops without a seam because both ends fade to the same noise floor
            const int rate = 22050; int n = rate * 2; var d = new float[n]; var rnd = new System.Random(7); float lp = 0, lp2 = 0;
            for (int i = 0; i < n; i++)
            {
                float w = (float)(rnd.NextDouble() * 2 - 1); lp += (w - lp) * .18f; lp2 += (lp - lp2) * .35f;
                d[i] = lp2 * .55f;
            }
            for (int k = 0; k < 26; k++)
            {
                int at = rnd.Next(0, n - 800); float f = 900 + (float)rnd.NextDouble() * 1400;
                for (int j = 0; j < 700; j++) d[at + j] += Mathf.Sin(j * f * 2 * Mathf.PI / rate) * Mathf.Exp(-j / 120f) * .12f;
            }
            var c = AudioClip.Create("RainLoop", n, 1, rate, false); c.SetData(d, 0); return c;
        }

        void TickSplashes(float dt)
        {
            if (_splash == null || Runner == null) return;
            if (_rainSrc)
            {
                float want = _rain * .32f * AudioListener.volume;
                _rainSrc.volume = Mathf.MoveTowards(_rainSrc.volume, want, dt * .6f);
                if (_rainSrc.volume > .005f && !_rainSrc.isPlaying) _rainSrc.Play(); else if (_rainSrc.volume <= .005f && _rainSrc.isPlaying) _rainSrc.Stop();
            }
            float y = Runner.position.y;
            bool grounded = y < .12f;
            _stepT += dt;
            bool landed = grounded && _lastFootY > .4f;
            _lastFootY = y;
            float vx = dt > 0 ? (Runner.position.x - _lastX) / dt : 0; _lastX = Runner.position.x;
            bool skid = _rain > .3f && grounded && Mathf.Abs(vx) > 5f && _stepT > .06f;   // the slippery lane change (RainGrip) throws up water
            if (_rain > .3f && grounded && (_stepT > .27f || landed || skid))
            {
                _stepT = 0;
                var t = _splash[_splashNext]; _splashAge[_splashNext] = 0; _splashNext = (_splashNext + 1) % _splash.Length;
                t.gameObject.SetActive(true);
                t.position = Runner.position + new Vector3(Random.Range(-.18f, .18f), .02f, Random.Range(-.1f, .25f));
                t.localScale = landed ? new Vector3(.9f, .01f, .9f) : skid ? new Vector3(.7f, .01f, .45f) : new Vector3(.35f, .01f, .35f);
            }
            for (int i = 0; i < _splash.Length; i++)
            {
                if (_splashAge[i] > .45f) { if (_splash[i].gameObject.activeSelf) _splash[i].gameObject.SetActive(false); continue; }
                _splashAge[i] += dt; float k = _splashAge[i] / .45f;
                var s0 = _splash[i].localScale; float g = 1 + dt * 5.5f;
                _splash[i].localScale = new Vector3(s0.x * g, .01f + .05f * Mathf.Sin(k * Mathf.PI), s0.z * g);
            }
        }

        void OnDisable()
        {
            if (!_init) return;
            if (Sun) { Sun.intensity = _daySun; Sun.color = _daySunCol; Sun.transform.rotation = _daySunRot; }
            _amb0 = _dayAmb; _equ0 = _dayEqu; _gnd0 = _dayGnd; _fog0 = _dayFog;
            RenderSettings.ambientSkyColor = _amb0; RenderSettings.ambientEquatorColor = _equ0; RenderSettings.ambientGroundColor = _gnd0; RenderSettings.fogColor = _fog0;
            if (_fogLinear) { RenderSettings.fogStartDistance = _fogS0; RenderSettings.fogEndDistance = _fogE0; _fogS = _fogE = -1; }
            Glow = 0; _glowShown = -1; _lampFloor = 0; _lampShown = -1; ShowGlow();
            if (_sky) _sky.SetColor("_SkyTint", _dayTint);
        }
    }
}
