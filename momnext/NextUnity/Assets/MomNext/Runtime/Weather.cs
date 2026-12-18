using UnityEngine;

namespace MomNext
{
    /// Rain and blackout pictures for the endless events. Both change the look only: lanes, timing and grip stay the same,
    /// so a rule never changes without the player being able to see it. In a blackout the runner carries a headlight cone and
    /// every obstacle switches on its glow strip (Hazard.Lit), so nothing becomes unreadable.
    public sealed class Weather : MonoBehaviour
    {
        public Light Sun;
        public Light Headlight;          // spot light on the runner, pointing down the lane
        public Transform Runner;
        public GameObject WetSheen;      // glossy transparent plane under the runner while it rains
        public Material RainMat;
        public int Drops = 140;

        float _rain, _dark, _sun0, _head0;
        // Time of day (presentation only, like the weather): 0 day, 1 morning, 2 sunset, 3 night. At night every obstacle
        // keeps its glow strip on and the runner's headlight stays on at low power, so the street reads as well as by day.
        public int TimeOfDay { get; private set; }
        public bool Night => TimeOfDay == 3;
        float _daySun; Color _daySunCol, _dayAmb, _dayEqu, _dayGnd, _dayFog; Quaternion _daySunRot; Material _sky; Color _dayTint; float _dayExp, _dayAtmo;
        Color _amb0, _equ0, _gnd0, _fog0;
        Transform[] _drops;
        bool _init;

        void Init()
        {
            if (_init) return;
            _init = true;
            _sun0 = Sun ? Sun.intensity : 1f;
            _amb0 = RenderSettings.ambientSkyColor; _equ0 = RenderSettings.ambientEquatorColor; _gnd0 = RenderSettings.ambientGroundColor; _fog0 = RenderSettings.fogColor;
            _daySun = _sun0; _dayAmb = _amb0; _dayEqu = _equ0; _dayGnd = _gnd0; _dayFog = _fog0;
            if (Sun) { _daySunCol = Sun.color; _daySunRot = Sun.transform.rotation; }
            if (RenderSettings.skybox && RenderSettings.skybox.HasProperty("_SkyTint"))
            {
                _sky = new Material(RenderSettings.skybox) { name = "SkyRuntime" }; RenderSettings.skybox = _sky;
                _dayTint = _sky.GetColor("_SkyTint"); _dayExp = _sky.GetFloat("_Exposure"); _dayAtmo = _sky.GetFloat("_AtmosphereThickness");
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
        }

        public void SetTimeOfDay(int t)
        {
            Init();
            TimeOfDay = Mathf.Clamp(t, 0, 3);
            // sun angle (x, y), sun colour, sun power, ambient multipliers, fog, sky tint, exposure, haze
            Vector2 rot; Color col, sky, eq, gnd, fog, tint; float pow, exp, atmo; _head0 = 0;
            switch (TimeOfDay)
            {
                case 1: rot = new Vector2(20, 55); col = new Color(1f, .84f, .66f); pow = .88f; sky = new Color(.92f, .92f, 1f); eq = new Color(1f, .93f, .86f); gnd = Color.white; fog = new Color(.94f, .87f, .8f); tint = new Color(.58f, .6f, .82f); exp = 1.1f; atmo = 1.1f; break;
                case 2: rot = new Vector2(8, -62); col = new Color(1f, .58f, .32f); pow = .8f; sky = new Color(.82f, .7f, .85f); eq = new Color(1f, .74f, .6f); gnd = new Color(.8f, .66f, .6f); fog = new Color(.93f, .6f, .42f); tint = new Color(.8f, .45f, .42f); exp = 1f; atmo = 1.7f; break;
                case 3: rot = new Vector2(38, 20); col = new Color(.55f, .66f, 1f); pow = .39f; sky = new Color(.42f, .46f, .65f); eq = new Color(.37f, .37f, .49f); gnd = new Color(.28f, .28f, .32f); fog = new Color(.07f, .09f, .15f); tint = new Color(.08f, .1f, .22f); exp = .22f; atmo = .6f; _head0 = 3.2f; break;
                default: rot = Vector2.zero; col = _daySunCol; pow = 1f; sky = eq = gnd = Color.white; fog = _dayFog; tint = _dayTint; exp = _dayExp; atmo = _dayAtmo; break;
            }
            if (Sun) { Sun.color = col; Sun.transform.rotation = TimeOfDay == 0 ? _daySunRot : Quaternion.Euler(rot.x, rot.y, 0); }
            _sun0 = _daySun * pow;
            _amb0 = _dayAmb * sky; _equ0 = _dayEqu * eq; _gnd0 = _dayGnd * gnd; _fog0 = fog;
            if (_sky) { _sky.SetColor("_SkyTint", tint); _sky.SetFloat("_Exposure", exp); _sky.SetFloat("_AtmosphereThickness", atmo); }
            _rain = -1; Tick(0, false, false);   // apply now
        }

        float change;
        Color oldSun,oldSky,oldFog,oldAmb,oldEqu,oldGnd;
        float oldIntensity,oldExposure;
        Quaternion oldRot;
        public void Blend(int t){
            Init();
            oldSun=Sun?Sun.color:Color.white;oldRot=Sun?Sun.transform.rotation:Quaternion.identity;
            oldIntensity=_sun0;oldFog=_fog0;oldAmb=_amb0;oldEqu=_equ0;oldGnd=_gnd0;
            if(_sky){oldSky=_sky.GetColor("_SkyTint");oldExposure=_sky.GetFloat("_Exposure");}
            change=0;SetTimeOfDay(t);change=7;
            if(Sun){desiredSun=Sun.color;desiredRot=Sun.transform.rotation;}
            if(_sky){desiredSky=_sky.GetColor("_SkyTint");desiredExposure=_sky.GetFloat("_Exposure");}
        }
        Color desiredSun,desiredSky;
        Quaternion desiredRot;
        float desiredExposure;
        public void Tick(float dt, bool rain, bool blackout)
        {
            Init();
            _rain = _rain < 0 ? 0 : Mathf.MoveTowards(_rain, rain ? 1 : 0, dt * 1.5f);
            _dark = Mathf.MoveTowards(_dark, blackout ? 1 : 0, dt * 2.5f);

            if (Sun) Sun.intensity = _sun0 * Mathf.Lerp(1f, .45f, _rain) * Mathf.Lerp(1f, .06f, _dark);
            float amb = Mathf.Lerp(1f, .75f, _rain) * Mathf.Lerp(1f, .18f, _dark);
            RenderSettings.ambientSkyColor = _amb0 * amb; RenderSettings.ambientEquatorColor = _equ0 * amb; RenderSettings.ambientGroundColor = _gnd0 * amb;
            RenderSettings.fogColor = Color.Lerp(Color.Lerp(_fog0, new Color(.55f, .58f, .62f), _rain), new Color(.05f, .06f, .09f), _dark);

            if(change>0){
                change=Mathf.Max(0,change-dt);float f=Mathf.SmoothStep(0,1,1-change/7);
                if(Sun){
                    Sun.color=Color.Lerp(oldSun,desiredSun,f);Sun.transform.rotation=Quaternion.Slerp(oldRot,desiredRot,f);
                    Sun.intensity=Mathf.Lerp(oldIntensity,Sun.intensity,f);
                }
                if(_sky){_sky.SetColor("_SkyTint",Color.Lerp(oldSky,desiredSky,f));_sky.SetFloat("_Exposure",Mathf.Lerp(oldExposure,desiredExposure,f));}
                RenderSettings.fogColor=Color.Lerp(oldFog,RenderSettings.fogColor,f);
                RenderSettings.ambientSkyColor=Color.Lerp(oldAmb,RenderSettings.ambientSkyColor,f);
                RenderSettings.ambientEquatorColor=Color.Lerp(oldEqu,RenderSettings.ambientEquatorColor,f);
                RenderSettings.ambientGroundColor=Color.Lerp(oldGnd,RenderSettings.ambientGroundColor,f);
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
            int live = Mathf.RoundToInt(_drops.Length * _rain);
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

        void OnDisable()
        {
            if (!_init) return;
            if (Sun) { Sun.intensity = _daySun; Sun.color = _daySunCol; Sun.transform.rotation = _daySunRot; }
            _amb0 = _dayAmb; _equ0 = _dayEqu; _gnd0 = _dayGnd; _fog0 = _dayFog;
            RenderSettings.ambientSkyColor = _amb0; RenderSettings.ambientEquatorColor = _equ0; RenderSettings.ambientGroundColor = _gnd0; RenderSettings.fogColor = _fog0;
        }
    }
}
