using System.Collections.Generic;
using UnityEngine;

namespace MomNext
{
    /// The mess the kid left behind, shown in the intro "Why is Mom chasing you?" (the web game's buildProp ~2561):
    /// 0 the broken vase, 1 the guests' sweets, 2 the sister's hair (the little sister stands there crying),
    /// 3 the drawn-on wall, 4 the washing machine with the remote, 5 the flour on the floor. Built from primitives.
    public static class IntroScene
    {
        public const int Reasons = 6;
        static readonly Dictionary<Color, Material> _mats = new Dictionary<Color, Material>();
        static Material _base;

        /// The prop for a reason, standing on the ground at `at`; the sister (reason 2) is returned separately.
        public static GameObject Build(int reason, Vector3 at, float yaw, Material fallback, out CharacterRig sister)
        {
            sister = null;
            var root = new GameObject("IntroProp" + reason).transform;
            root.position = at; root.rotation = Quaternion.Euler(0, yaw, 0);
            var rng = new System.Random(reason * 7919 + 13);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            switch (reason)
            {
                case 0:   // the vase in pieces
                    P(root, PrimitiveType.Cylinder, new Vector3(0, .25f, 0), new Vector3(.5f, .25f, .5f), C(0x6d4c41), fallback);
                    for (int k = 0; k < 7; k++)
                        P(root, PrimitiveType.Cylinder, new Vector3(R(-.5f, .5f), .07f, R(-.4f, .4f)), new Vector3(.2f, .1f, .2f), C(0x1e88e5), fallback,
                          new Vector3(R(0, 170), R(0, 170), R(0, 170)));
                    break;
                case 1:   // the tray of sweets, half eaten
                    P(root, PrimitiveType.Cylinder, new Vector3(0, .25f, 0), new Vector3(.12f, .25f, .12f), C(0x9e9e9e), fallback);
                    P(root, PrimitiveType.Cylinder, new Vector3(0, .52f, 0), new Vector3(1f, .025f, 1f), C(0xbdbdbd), fallback);
                    for (int k = 0; k < 9; k++) P(root, PrimitiveType.Sphere, new Vector3(R(-.35f, .35f), .56f, R(-.35f, .35f)), Vector3.one * .08f, C(0x8d6e63), fallback);
                    P(root, PrimitiveType.Cube, new Vector3(.15f, .58f, .1f), new Vector3(.14f, .08f, .14f), C(0xffcc80), fallback);
                    break;
                case 2:   // tufts of hair and the scissors
                    for (int k = 0; k < 6; k++) P(root, PrimitiveType.Cube, new Vector3(R(-.4f, .4f), .02f, R(-.3f, .3f)), new Vector3(.12f, .03f, .05f), C(0x4e342e), fallback, new Vector3(0, R(0, 170), 0));
                    P(root, PrimitiveType.Cube, new Vector3(.3f, .03f, 0), new Vector3(.04f, .02f, .32f), C(0x9e9e9e), fallback, new Vector3(0, 23, 0));
                    P(root, PrimitiveType.Cube, new Vector3(.3f, .03f, 0), new Vector3(.04f, .02f, .32f), C(0x9e9e9e), fallback, new Vector3(0, -23, 0));
                    var sis = HeroModels.Spawn("little_sister", null, at + root.rotation * new Vector3(-.05f, 0, -.35f), yaw + 140);
                    if (sis != null)
                    {
                        sister = sis.GetComponent<CharacterRig>(); if (sister == null) sister = sis.AddComponent<CharacterRig>();
                        sis.transform.SetParent(root, true);
                    }
                    break;
                case 3:   // a wall full of crayon
                {
                    var w = P(root, PrimitiveType.Cube, new Vector3(-.6f, 1f, 0), new Vector3(.05f, 1.6f, 2.4f), C(0xf0e6d0), fallback);
                    var cols = new[] { C(0xe53935), C(0x1e88e5), C(0x43a047), C(0xfdd835), C(0x8e24aa) };
                    for (int k = 0; k < 16; k++)   // scribbles: thin bars across the wall
                        P(root, PrimitiveType.Cube, new Vector3(-.57f, R(.4f, 1.6f), R(-1f, 1f)), new Vector3(.01f, .05f, R(.3f, .8f)), cols[k % 5], fallback, new Vector3(R(-50, 50), 0, 0));
                    for (int k = 0; k < 4; k++) P(root, PrimitiveType.Cylinder, new Vector3(R(-.2f, .4f), .03f, R(-.4f, .4f)), new Vector3(.06f, .11f, .06f), cols[k], fallback, new Vector3(0, R(0, 170), 90));
                    w.name = "wall";
                    break;
                }
                case 4:   // the washing machine, the remote in the drum
                    P(root, PrimitiveType.Cube, new Vector3(0, .5f, 0), new Vector3(.9f, 1f, .8f), C(0xfafafa), fallback);
                    P(root, PrimitiveType.Cylinder, new Vector3(.46f, .55f, 0), new Vector3(.6f, .025f, .6f), C(0x263238), fallback, new Vector3(0, 0, 90));
                    P(root, PrimitiveType.Cylinder, new Vector3(.47f, .55f, 0), new Vector3(.44f, .03f, .44f), C(0x4fc3f7), fallback, new Vector3(0, 0, 90));
                    P(root, PrimitiveType.Cube, new Vector3(0, 1.03f, 0), new Vector3(.08f, .04f, .3f), C(0x111111), fallback);
                    break;
                default:  // flour all over the floor
                    P(root, PrimitiveType.Cylinder, new Vector3(0, .015f, 0), new Vector3(1.8f, .015f, 1.8f), C(0xffffff), fallback);
                    P(root, PrimitiveType.Cube, new Vector3(.2f, .2f, 0), new Vector3(.45f, .65f, .25f), C(0xfff3e0), fallback, new Vector3(0, 0, 69));
                    for (int k = 0; k < 6; k++) P(root, PrimitiveType.Sphere, new Vector3(R(-.6f, .6f), .05f, R(-.6f, .6f)), Vector3.one * .16f, C(0xffffff), fallback);
                    break;
            }
            return root.gameObject;
        }

        static Color C(int hex) => new Color(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f);

        static Transform P(Transform parent, PrimitiveType t, Vector3 pos, Vector3 scale, Color c, Material fallback, Vector3? euler = null)
        {
            var g = GameObject.CreatePrimitive(t);
            var col = g.GetComponent<Collider>(); if (col) Object.Destroy(col);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos; g.transform.localScale = scale;
            if (euler.HasValue) g.transform.localRotation = Quaternion.Euler(euler.Value);
            var r = g.GetComponent<Renderer>();
            r.sharedMaterial = Mat(r.sharedMaterial, fallback, c);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g.transform;
        }

        /// One plain coloured material per colour, made from the pipeline's default material (or the fallback).
        static Material Mat(Material primitiveDefault, Material fallback, Color c)
        {
            if (_mats.TryGetValue(c, out var m) && m != null) return m;
            if (_base == null)
            {
                _base = primitiveDefault != null && primitiveDefault.shader != null && primitiveDefault.shader.isSupported && !primitiveDefault.shader.name.Contains("Error")
                      ? primitiveDefault : fallback;
            }
            m = _base != null ? new Material(_base) : primitiveDefault;
            if (m == null) return null;
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", null);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", null);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.black);
            m.name = "Intro_" + ColorUtility.ToHtmlStringRGB(c);
            _mats[c] = m;
            return m;
        }
    }
}
