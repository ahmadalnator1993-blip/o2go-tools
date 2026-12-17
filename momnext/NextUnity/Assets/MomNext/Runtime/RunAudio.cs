using UnityEngine;

namespace MomNext
{
    /// Sound of the run itself, made at start-up so no audio file has to be licensed: footsteps in step with the speed (two
    /// alternating soft thuds, silent in the air and replaced by a scrape while sliding), wind that rises with speed, and the
    /// music lifting its pitch a little as the street speeds up. Presentation only.
    public sealed class RunAudio : MonoBehaviour
    {
        public AudioSource Music;
        AudioSource _steps, _wind, _scrape;
        AudioClip[] _step; float _phase; int _foot; bool _wasAir; int _lastFrame;

        void LateUpdate() { if (Time.frameCount != _lastFrame) Tick(Time.deltaTime, 0, false, false); }   // menus and cinematics: let the run sound die away
        const int Rate = 22050;

        void Awake()
        {
            _step = new[] { Thud(0, .085f, 95f), Thud(1, .08f, 110f) };
            _steps = Src(null, false, .0f); _steps.spatialBlend = 0;
            _wind = Src(Noise("wind", 2f, .12f, true), true, 0);
            _scrape = Src(Noise("scrape", 1f, .35f, false), true, 0);
        }

        AudioSource Src(AudioClip c, bool loop, float vol)
        {
            var s = gameObject.AddComponent<AudioSource>(); s.clip = c; s.loop = loop; s.volume = vol; s.playOnAwake = false;
            if (loop && c) s.Play();
            return s;
        }

        /// speed in m/s; 0 when not running (menu, result, cinematics).
        public void Tick(float dt, float speed, bool airborne, bool sliding)
        {
            _lastFrame = Time.frameCount;
            bool run = speed > .5f && !airborne && !sliding;
            if (run)
            {
                _phase += dt * Mathf.Lerp(2.6f, 4.4f, Mathf.InverseLerp(6, 16, speed));   // steps per second
                if (_phase >= 1) { _phase -= 1; _foot ^= 1; _steps.pitch = Random.Range(.92f, 1.08f); _steps.PlayOneShot(_step[_foot], .55f); }
            }
            if (_wasAir && !airborne && speed > .5f) _steps.PlayOneShot(_step[0], .9f);   // landing
            _wasAir = airborne;
            _wind.volume = Mathf.MoveTowards(_wind.volume, speed > .5f ? Mathf.Lerp(.05f, .22f, Mathf.InverseLerp(6, 18, speed)) : 0, dt * .5f);
            _wind.pitch = Mathf.Lerp(.8f, 1.3f, Mathf.InverseLerp(6, 18, speed));
            _scrape.volume = Mathf.MoveTowards(_scrape.volume, sliding && speed > .5f ? .3f : 0, dt * 4f);
            if (Music) Music.pitch = Mathf.MoveTowards(Music.pitch, speed > .5f ? Mathf.Lerp(1f, 1.06f, Mathf.InverseLerp(8, 18, speed)) : 1f, dt * .05f);
        }

        // ---- tiny synthesisers ----
        static AudioClip Thud(int seed, float len, float hz)
        {
            int n = (int)(Rate * len); var d = new float[n]; var rng = new System.Random(seed + 7);
            float lp = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate, env = Mathf.Exp(-t * 55f);
                lp += ((float)rng.NextDouble() * 2 - 1 - lp) * .18f;                  // low-passed grit of the shoe on stone
                d[i] = (Mathf.Sin(2 * Mathf.PI * hz * t * (1 - t * 3)) * .8f + lp * .9f) * env;
            }
            var c = AudioClip.Create("step" + seed, n, 1, Rate, false); c.SetData(d, 0); return c;
        }

        static AudioClip Noise(string name, float len, float cut, bool slow)
        {
            int n = (int)(Rate * len); var d = new float[n]; var rng = new System.Random(name.Length * 31);
            float lp = 0, lp2 = 0;
            for (int i = 0; i < n; i++)
            {
                lp += ((float)rng.NextDouble() * 2 - 1 - lp) * cut; lp2 += (lp - lp2) * cut;
                float gust = slow ? .6f + .4f * Mathf.Sin(2 * Mathf.PI * i / n) : 1f;   // one swell per loop, seamless
                d[i] = lp2 * 2.2f * gust;
            }
            int f = Rate / 20; for (int i = 0; i < f; i++) { float k = i / (float)f; d[i] = d[i] * k + d[n - f + i] * (1 - k); }   // crossfade the seam
            var c = AudioClip.Create(name, n - f, 1, Rate, false); var o = new float[n - f]; System.Array.Copy(d, o, n - f); c.SetData(o, 0); return c;
        }
    }
}
