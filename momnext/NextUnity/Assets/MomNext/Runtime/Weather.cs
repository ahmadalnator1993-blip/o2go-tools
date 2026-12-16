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

        float _rain, _dark, _sun0;
        Color _amb0, _equ0, _gnd0, _fog0;
        Transform[] _drops;
        bool _init;

        void Init()
        {
            if (_init) return;
            _init = true;
            _sun0 = Sun ? Sun.intensity : 1f;
            _amb0 = RenderSettings.ambientSkyColor; _equ0 = RenderSettings.ambientEquatorColor; _gnd0 = RenderSettings.ambientGroundColor; _fog0 = RenderSettings.fogColor;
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

        public void Tick(float dt, bool rain, bool blackout)
        {
            Init();
            _rain = Mathf.MoveTowards(_rain, rain ? 1 : 0, dt * 1.5f);
            _dark = Mathf.MoveTowards(_dark, blackout ? 1 : 0, dt * 2.5f);

            if (Sun) Sun.intensity = _sun0 * Mathf.Lerp(1f, .45f, _rain) * Mathf.Lerp(1f, .06f, _dark);
            float amb = Mathf.Lerp(1f, .75f, _rain) * Mathf.Lerp(1f, .18f, _dark);
            RenderSettings.ambientSkyColor = _amb0 * amb; RenderSettings.ambientEquatorColor = _equ0 * amb; RenderSettings.ambientGroundColor = _gnd0 * amb;
            RenderSettings.fogColor = Color.Lerp(Color.Lerp(_fog0, new Color(.55f, .58f, .62f), _rain), new Color(.05f, .06f, .09f), _dark);

            if (Headlight)
            {
                Headlight.enabled = _dark > 0.01f;
                Headlight.intensity = 6f * _dark;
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
            if (Sun) Sun.intensity = _sun0;
            RenderSettings.ambientSkyColor = _amb0; RenderSettings.ambientEquatorColor = _equ0; RenderSettings.ambientGroundColor = _gnd0; RenderSettings.fogColor = _fog0;
        }
    }
}
