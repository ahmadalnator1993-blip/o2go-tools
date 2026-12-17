using System.Collections.Generic;
using UnityEngine;

namespace MomNext
{
    /// Juice, all built at runtime from two materials the scene builder makes (no particle assets to import):
    /// running dust, landing puffs, coin sparkles, hit bursts, speed lines, and real rigid-body debris that tumbles
    /// when the runner smashes into a box or a stall. Purely visual: the directors never read any of it.
    public sealed class Fx : MonoBehaviour
    {
        public Material Soft;      // additive/alpha soft dot
        public Material Debris;    // cardboard/wood for knocked-over bits
        public Transform Runner;
        public int Quality = 2;    // 0 low, 1 mid, 2 high (QualityTiers sets it)

        ParticleSystem _dust, _puff, _spark, _burst, _lines;
        readonly List<Rigidbody> _bits = new List<Rigidbody>();
        readonly List<float> _bitTime = new List<float>();
        int _nextBit;
        bool _wasAir;

        void Awake()
        {
            _dust = Make("Dust", new Color(.86f, .78f, .64f, .55f), .25f, .55f, .5f, 0, 1.2f, false);
            var dm = _dust.emission; dm.rateOverDistance = 0; dm.rateOverTime = 0;
            _puff = Make("Puff", new Color(.9f, .84f, .72f, .7f), .4f, .9f, .6f, 0, 2.6f, false);
            _spark = Make("Spark", new Color(1f, .86f, .3f, 1f), .08f, .2f, .45f, -1.5f, 5f, true);
            _burst = Make("Burst", new Color(1f, .95f, .85f, .9f), .2f, .5f, .35f, 0, 6f, true);
            _lines = Make("SpeedLines", new Color(1, 1, 1, .35f), .03f, .05f, .3f, 0, 0, false);
            var lr = _lines.GetComponent<ParticleSystemRenderer>(); lr.renderMode = ParticleSystemRenderMode.Stretch; lr.lengthScale = 14; lr.velocityScale = .05f;
            var ls = _lines.shape; ls.shapeType = ParticleSystemShapeType.Cone; ls.angle = 0; ls.radius = 4.5f; ls.radiusThickness = .15f;
            var lm = _lines.main; lm.startSpeed = -32; lm.startLifetime = .3f;
            BuildBits();
        }

        ParticleSystem Make(string name, Color c, float min, float max, float life, float gravity, float speed, bool additive)
        {
            var g = new GameObject(name); g.transform.SetParent(transform, false);
            var ps = g.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.playOnAwake = false; m.loop = true; m.duration = 1; m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.startColor = c; m.startSize = new ParticleSystem.MinMaxCurve(min, max); m.startLifetime = new ParticleSystem.MinMaxCurve(life * .7f, life);
            m.gravityModifier = gravity; m.startSpeed = new ParticleSystem.MinMaxCurve(speed * .4f, speed); m.maxParticles = 300;
            var e = ps.emission; e.rateOverTime = 0;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = .25f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
            col.color = gr;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, .6f, 1, 1.4f));
            var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Soft; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (additive) r.sortingFudge = -10;
            ps.Play();
            return ps;
        }

        void BuildBits()
        {
            int n = Quality == 0 ? 0 : Quality == 1 ? 8 : 16;
            for (int i = 0; i < n; i++)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = "Debris";
                g.transform.SetParent(transform, false); g.transform.localScale = new Vector3(.22f, .16f, .28f) * Random.Range(.7f, 1.3f);
                if (Debris) g.GetComponent<Renderer>().sharedMaterial = Debris;
                var rb = g.AddComponent<Rigidbody>(); rb.mass = .3f; rb.interpolation = RigidbodyInterpolation.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                g.SetActive(false); _bits.Add(rb); _bitTime.Add(0);
            }
            // an invisible floor that follows the runner, so the debris bounces on the street and nothing else
            var floor = new GameObject("DebrisFloor"); floor.transform.SetParent(transform, false);
            var bc = floor.AddComponent<BoxCollider>(); bc.size = new Vector3(12, .2f, 60); _floor = floor.transform;
        }
        Transform _floor;

        /// Per frame from HaraGame: where the runner is, on what ground, how fast, and whether it is in the air.
        public void Tick(float dt, float speed, bool airborne, bool sliding, float groundY)
        {
            if (Runner == null) return;
            var p = Runner.position;
            if (_floor) _floor.position = new Vector3(0, groundY - .1f, p.z + 15);
            if (Quality > 0 && !airborne && speed > 1)
            {   // feet dust: denser when sliding
                var ep = new ParticleSystem.EmitParams { position = new Vector3(p.x + Random.Range(-.2f, .2f), groundY + .08f, p.z - .3f), velocity = new Vector3(Random.Range(-.6f, .6f), Random.Range(.3f, .9f), -speed * .25f), applyShapeToPosition = false };
                int n = sliding ? 3 : Random.value < dt * 14 ? 1 : 0;
                for (int i = 0; i < n; i++) _dust.Emit(ep, 1);
            }
            if (_wasAir && !airborne) Land(p, groundY);
            _wasAir = airborne;
            if (Quality > 1 && speed > 17)
            {   // speed lines past the camera once the run gets fast
                _lines.transform.position = p + new Vector3(0, 2.2f, 22); _lines.transform.rotation = Quaternion.identity;
                if (Random.value < dt * (speed - 15) * 1.6f) _lines.Emit(1);
            }
            for (int i = 0; i < _bits.Count; i++)
                if (_bits[i].gameObject.activeSelf && (_bitTime[i] -= dt) <= 0) _bits[i].gameObject.SetActive(false);
        }

        public void Land(Vector3 p, float groundY)
        {
            if (Quality == 0) return;
            _puff.transform.position = new Vector3(p.x, groundY + .1f, p.z);
            var sh = _puff.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = .35f;
            _puff.transform.rotation = Quaternion.Euler(-90, 0, 0);
            _puff.Emit(Quality > 1 ? 14 : 7);
        }

        public void Coin(Vector3 p) { _spark.transform.position = p + Vector3.up * 1.1f; _spark.Emit(Quality > 1 ? 16 : 6); }

        ParticleSystem _confetti;
        static readonly Color[] ConfettiColors = { new Color(1, .82f, .2f), new Color(.98f, .36f, .42f), new Color(.3f, .78f, .98f), new Color(.45f, .9f, .4f), new Color(.8f, .5f, 1f), Color.white };

        /// The finish line: a fountain of paper confetti in the party colours, falling and spinning slowly.
        public void Confetti(Vector3 p, int n = 140)
        {
            if (_confetti == null)
            {
                _confetti = Make("Confetti", Color.white, .07f, .15f, 2.6f, .35f, 9f, false);
                var sh = _confetti.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 38; sh.radius = .8f;
                _confetti.transform.rotation = Quaternion.Euler(-90, 0, 0);
                var rot = _confetti.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-7, 7);
                var drag = _confetti.limitVelocityOverLifetime; drag.enabled = true; drag.drag = 1.4f;
                var sz = _confetti.sizeOverLifetime; sz.enabled = false;
                var m = _confetti.main; m.maxParticles = 600;
            }
            _confetti.transform.position = p;
            int count = Quality == 0 ? n / 3 : Quality == 1 ? n * 2 / 3 : n;
            var ep = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++) { ep.startColor = ConfettiColors[i % ConfettiColors.Length]; _confetti.Emit(ep, 1); }
        }

        /// A crash: a white burst, and on mid/high quality the box or stall breaks into tumbling pieces.
        public void Hit(Vector3 p, float speed)
        {
            _burst.transform.position = p + Vector3.up * .9f + Vector3.forward * .6f; _burst.Emit(Quality > 0 ? 18 : 6);
            int n = Mathf.Min(_bits.Count, Quality > 1 ? 7 : 4);
            for (int k = 0; k < n; k++)
            {
                var rb = _bits[_nextBit]; _bitTime[_nextBit] = 2.2f; _nextBit = (_nextBit + 1) % _bits.Count;
                rb.gameObject.SetActive(true);
                rb.position = p + new Vector3(Random.Range(-.5f, .5f), Random.Range(.4f, 1.2f), Random.Range(.6f, 1.4f));
                rb.rotation = Random.rotation;
                rb.linearVelocity = new Vector3(Random.Range(-3f, 3f), Random.Range(3f, 6f), speed * Random.Range(.6f, 1.1f));
                rb.angularVelocity = Random.insideUnitSphere * 12;
            }
        }
    }
}
