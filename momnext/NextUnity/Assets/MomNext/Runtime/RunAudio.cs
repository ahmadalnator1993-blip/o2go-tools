using MomNext.Core;
using UnityEngine;

namespace MomNext
{
    /// Sound of the run itself, made at start-up so no audio file has to be licensed: footsteps in step with the speed (two
    /// alternating soft thuds, silent in the air and replaced by a scrape while sliding), wind that rises with speed, and the
    /// music lifting its pitch a little as the street speeds up, and pushing harder as Mom closes in (ChaseLayers). Presentation only.
    public sealed class RunAudio : MonoBehaviour
    {
        public AudioSource Music;
        AudioSource _steps, _wind, _scrape;
        AudioClip[] _step; float _phase; int _foot; bool _wasAir; int _lastFrame;

        void LateUpdate()
        {
            if (Time.frameCount != _lastFrame) Tick(Time.deltaTime, 0, false, false);   // menus and cinematics: let the run sound die away
            ApplyAudioSettings();
        }

        // ---- audio settings (idea 36): the two volumes, the theme, and the music carried over a scene reload ----
        // The game asks for a track by setting Music.clip; the theme may swap it for the other shipped track. The retry after
        // a result (and its forced ad) reloads the scene: the same track then goes on from where it was instead of restarting.
        static readonly System.Collections.Generic.Dictionary<string, Vector2> _carry = new System.Collections.Generic.Dictionary<string, Vector2>();   // track → (time, when)
        AudioClip _asked, _playing;
        readonly System.Collections.Generic.List<AudioSource> _others = new System.Collections.Generic.List<AudioSource>();
        int _othersFrame = -1000;

        void ApplyAudioSettings()
        {
            float sfx = GameSettings.SfxVolume;
            if (Time.frameCount - _othersFrame > 120)
            {   // the game's own effect and voice sources on this object (the music and the run sounds are handled here)
                _othersFrame = Time.frameCount; _others.Clear();
                foreach (var s in GetComponents<AudioSource>()) if (s != Music && s != _steps && s != _wind && s != _scrape) _others.Add(s);
            }
            foreach (var s in _others) if (s) s.volume = sfx;
            if (!Music) return;
            Music.volume = MusicTheme.MusicBase * GameSettings.MusicVolume * (.86f + .14f * _k);   // a touch fuller as Mom closes in
            ChaseLayers(Time.unscaledDeltaTime);
            if (Music.clip != _playing)
            {   // the game asked for another track
                _asked = Music.clip; _playing = Music.clip;
                if (_asked)
                {
                    string want = MusicTheme.Clip(GameSettings.Theme, _asked.name);
                    if (want != _asked.name)
                    {
                        var c = Resources.Load<AudioClip>("Audio/" + want);
                        if (c) { bool was = Music.isPlaying; Music.clip = c; _playing = c; if (was) Music.Play(); }
                    }
                    if (_playing && _playing.length > 1 && _carry.TryGetValue(_playing.name, out var c0) && Time.realtimeSinceStartup - c0.y < 45)
                        Music.time = Mathf.Repeat(c0.x, _playing.length - .1f);   // the same track again within moments: go on, not restart
                }
            }
            if (_playing && Music.isPlaying) _carry[_playing.name] = new Vector2(Music.time, Time.realtimeSinceStartup);
        }

        /// The settings screen changed the theme: play the asked track again through the new theme.
        public void ThemeChanged()
        {
            if (!Music || _asked == null) return;
            float t = Music.time; bool was = Music.isPlaying;
            string want = MusicTheme.Clip(GameSettings.Theme, _asked.name);
            var c = want == _asked.name ? _asked : Resources.Load<AudioClip>("Audio/" + want);
            if (!c || c == Music.clip) return;
            Music.clip = c; _playing = c;
            if (was) { Music.Play(); if (c.length > 1) Music.time = Mathf.Repeat(t, c.length - .1f); }
        }
        const int Rate = 22050;

        // ---- the music follows Mom (fifty-list 42, Core/Feel.cs MusicIntensity) ----
        // The game sets Danger (0 calm .. 1 she is on him) every running frame. The same track plays a second time on its own
        // child object, high-passed and opening up, so the chase sounds brighter and busier without a new file; a soft
        // heartbeat comes in when she is close; the main track gets a little louder and faster. Presentation only.
        public float Danger;
        float _k, _beatT, _dub; int _dangerFrame = -1000;
        AudioSource _layer, _beat; AudioLowPassFilter _layerLow; AudioClip _heart;

        /// Called by the game each running frame.
        public void SetDanger(float target) { Danger = Mathf.Clamp01(target); _dangerFrame = Time.frameCount; }
        public float Intensity => _k;

        void ChaseLayers(float dt)
        {
            if (Time.frameCount - _dangerFrame > 3) Danger = 0;   // menus, cinematics, the result: calm again
            _k = MusicIntensity.Approach(_k, Danger, dt);
            if (_layer == null)
            {
                var go = new GameObject("ChaseLayer"); go.transform.SetParent(transform, false);
                _layer = go.AddComponent<AudioSource>(); _layer.loop = true; _layer.playOnAwake = false; _layer.volume = 0; _layer.spatialBlend = 0;
                var hp = go.AddComponent<AudioHighPassFilter>(); hp.cutoffFrequency = 1400f;
                _layerLow = go.AddComponent<AudioLowPassFilter>(); _layerLow.cutoffFrequency = MusicIntensity.Cutoff(0);
                var hb = new GameObject("Heartbeat"); hb.transform.SetParent(transform, false);
                _beat = hb.AddComponent<AudioSource>(); _beat.playOnAwake = false; _beat.spatialBlend = 0; _beat.loop = false;
                _heart = Thud(5, .14f, 58f);
            }
            float musicVol = MusicTheme.MusicBase * GameSettings.MusicVolume;
            bool on = Music.isPlaying && Music.clip != null && !Music.mute && _k > .02f;
            float want = on ? musicVol * MusicIntensity.Layer(_k) : 0;
            _layer.volume = Mathf.MoveTowards(_layer.volume, want, dt * .8f);
            _layer.mute = Music.mute;
            if (_layerLow) _layerLow.cutoffFrequency = MusicIntensity.Cutoff(_k);
            if (_layer.volume <= .001f) { if (_layer.isPlaying) _layer.Stop(); }
            else
            {
                if (_layer.clip != Music.clip) { _layer.Stop(); _layer.clip = Music.clip; }
                _layer.pitch = Music.pitch;
                if (!_layer.isPlaying && Music.isPlaying) { _layer.Play(); _layer.timeSamples = Music.timeSamples; }
                else if (_layer.clip != null && Mathf.Abs(_layer.timeSamples - Music.timeSamples) > _layer.clip.frequency / 30) _layer.timeSamples = Music.timeSamples;   // stay locked to the track
            }
            float rate = MusicIntensity.BeatRate(_k);
            if (rate > 0 && Music.isPlaying && GameSettings.Sfx)
            {
                _beatT += dt * rate;
                if (_beatT >= 1f) { _beatT -= 1f; _beat.PlayOneShot(_heart, .5f * GameSettings.SfxVolume * _k); _dub = .17f; }   // lub
                if (_dub > 0 && (_dub -= dt) <= 0) _beat.PlayOneShot(_heart, .3f * GameSettings.SfxVolume * _k);            // dub
            }
            else { _beatT = .7f; _dub = 0; }
        }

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
            float fx = GameSettings.SfxVolume;
            _wind.volume = Mathf.MoveTowards(_wind.volume, speed > .5f ? Mathf.Lerp(.05f, .22f, Mathf.InverseLerp(6, 18, speed)) * fx : 0, dt * .5f);
            _wind.pitch = Mathf.Lerp(.8f, 1.3f, Mathf.InverseLerp(6, 18, speed));
            _scrape.volume = Mathf.MoveTowards(_scrape.volume, sliding && speed > .5f ? .3f * fx : 0, dt * 4f);
            float tempo = MusicTheme.Pitch(GameSettings.Theme);   // the theme's calm or fast tempo on top of the run's lift
            if (Music) Music.pitch = Mathf.MoveTowards(Music.pitch, (speed > .5f ? Mathf.Lerp(1f, 1.06f, Mathf.InverseLerp(8, 18, speed)) * MusicIntensity.Pitch(_k) : 1f) * tempo, dt * .05f);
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
