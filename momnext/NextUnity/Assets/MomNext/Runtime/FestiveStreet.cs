using System.Collections.Generic;
using MomNext.Core;
using UnityEngine;

namespace MomNext
{
    /// «شارع رمضان/العيد» (rush5): in Ramadan and the Eids (Core Seasons.Festive) the endless street dresses up: strings of
    /// crescents and stars across the street, fanous lanterns hung on the house fronts, coloured bulbs, and now and then a
    /// stall of dates and qatayef on the pavement. The cart ride becomes «عربية الفوانيس», the lantern cart. Decor only, on top
    /// of the street (StreetLife strings its own season lanterns; these sit between them), recycled ahead of the kid. Made from
    /// primitives, so it needs no art and changes nothing in the rules.
    public sealed class FestiveStreet : MonoBehaviour
    {
        /// The CI showcase dresses the street out of season.
        public static bool Force;
        public const float Every = 26f; public const int Pieces = 7;

        sealed class Piece { public Transform T; public double At; public readonly List<Transform> Bulbs = new List<Transform>(); }
        readonly List<Piece> _pieces = new List<Piece>();
        float _zBase; System.Func<double, float> _height; bool _on;
        public bool On => _on;
        public Season Season { get; private set; }

        public static FestiveStreet Make()
        {
            var go = new GameObject("FestiveStreet");
            return go.AddComponent<FestiveStreet>();
        }

        /// A new run: dressed for a festive season (or Force), bare otherwise.
        public void Begin(float zBase, double startMetres, Season season, System.Func<double, float> heightAt)
        {
            _zBase = zBase; _height = heightAt; Season = season;
            _on = Force || Seasons.Festive(season);
            if (_on && _pieces.Count == 0) for (int i = 0; i < Pieces; i++) _pieces.Add(Build(i));
            for (int i = 0; i < _pieces.Count; i++)
            {
                _pieces[i].At = startMetres + 14 + i * Every;
                _pieces[i].T.gameObject.SetActive(_on);
            }
        }

        public void End() { _on = false; foreach (var p in _pieces) p.T.gameObject.SetActive(false); }

        /// Per frame: pieces fall in again ahead once the kid is past them; the bulbs twinkle.
        public void Tick(double metres, float t)
        {
            if (!_on) return;
            foreach (var p in _pieces)
            {
                if (metres - p.At > 16) p.At += Pieces * Every;
                float y = _height != null ? _height(p.At) : 0;
                p.T.position = new Vector3(0, y, _zBase + (float)p.At);
                for (int i = 0; i < p.Bulbs.Count; i++)
                {
                    float k = .75f + .35f * Mathf.Sin(t * 5f + i * 1.7f);
                    p.Bulbs[i].localScale = Vector3.one * (.14f * k);
                }
            }
        }

        // ---------- the pieces ----------
        static readonly Color Gold = new Color(1f, .82f, .3f), Lamp = new Color(1f, .9f, .55f), Brass = new Color(.72f, .52f, .2f);
        static readonly Color[] BulbColours = { new Color(1f, .3f, .35f), new Color(.3f, 1f, .5f), new Color(.35f, .65f, 1f), new Color(1f, .85f, .25f), new Color(.95f, .45f, 1f) };

        Piece Build(int index)
        {
            var p = new Piece { T = new GameObject("Festive_" + index).transform };
            p.T.SetParent(transform, false);
            // a string across the street, sagging a little, with crescents, stars and bulbs on it
            const float half = 5.3f, top = 5.4f, sag = .55f;
            int seg = 10;
            for (int i = 0; i < seg; i++)
            {
                float x0 = -half + 2 * half * i / seg, x1 = -half + 2 * half * (i + 1) / seg;
                float y0 = top - sag * (1 - Sq(x0 / half)), y1 = top - sag * (1 - Sq(x1 / half));
                var a = new Vector3(x0, y0, 0); var b = new Vector3(x1, y1, 0);
                var w = RushArt.Prim(PrimitiveType.Cylinder, p.T, (a + b) / 2, new Vector3(.025f, (b - a).magnitude / 2, .025f), RushArt.Mat(new Color(.15f, .12f, .1f), false));
                w.transform.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
                var mid = (a + b) / 2;
                if (i % 3 == 1) Crescent(p.T, mid + Vector3.down * .42f, .32f);
                else if (i % 3 == 2) Star(p.T, mid + Vector3.down * .38f, .2f);
                else p.Bulbs.Add(RushArt.Prim(PrimitiveType.Sphere, p.T, mid + Vector3.down * .12f, Vector3.one * .14f, RushArt.Mat(BulbColours[(i + index) % BulbColours.Length], true)).transform);
            }
            // a fanous on each house front, and a row of coloured bulbs along it
            foreach (float side in new[] { -1f, 1f })
            {
                Fanous(p.T, new Vector3(side * 5.05f, 3.1f, index % 2 == 0 ? 0 : 4f), .5f, BulbColours[(index + (side > 0 ? 2 : 0)) % BulbColours.Length]);
                for (int j = 0; j < 6; j++)
                    p.Bulbs.Add(RushArt.Prim(PrimitiveType.Sphere, p.T, new Vector3(side * 5.2f, 4.2f + .12f * Mathf.Sin(j), -6f + j * 2.2f), Vector3.one * .14f, RushArt.Mat(BulbColours[(j + index) % BulbColours.Length], true)).transform);
            }
            if (index % 3 == 1) Stall(p.T, new Vector3(index % 2 == 0 ? -3.95f : 3.95f, 0, 9f), index % 2 == 0 ? 1 : -1);
            return p;
        }

        static float Sq(float x) => x * x;

        /// A crescent: a gold arc of balls opening to one side.
        static void Crescent(Transform parent, Vector3 at, float r)
        {
            var c = new GameObject("crescent").transform; c.SetParent(parent, false); c.localPosition = at;
            var m = RushArt.Mat(Gold, true);
            for (int i = 0; i < 9; i++)
            {
                float a = Mathf.Lerp(-140f, 140f, i / 8f) * Mathf.Deg2Rad;
                float s = Mathf.Lerp(.06f, .13f, 1 - Mathf.Abs(i - 4) / 4f);
                RushArt.Prim(PrimitiveType.Sphere, c, new Vector3(-Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0), Vector3.one * s, m);
            }
        }

        /// A star: two flat squares turned against each other.
        static void Star(Transform parent, Vector3 at, float r)
        {
            var m = RushArt.Mat(Gold, true);
            for (int i = 0; i < 2; i++)
            {
                var s = RushArt.Prim(PrimitiveType.Cube, parent, at, new Vector3(r, r, .03f), m);
                s.transform.localRotation = Quaternion.Euler(0, 0, 45 * i);
            }
        }

        /// A fanous: a glowing body, a brass cap and foot, and a ring to hang it by.
        public static Transform Fanous(Transform parent, Vector3 at, float h, Color glass)
        {
            var f = new GameObject("fanous").transform; f.SetParent(parent, false); f.localPosition = at;
            RushArt.Prim(PrimitiveType.Cube, f, Vector3.zero, new Vector3(h * .55f, h * .7f, h * .55f), RushArt.Mat(Color.Lerp(glass, Lamp, .45f), true));
            RushArt.Prim(PrimitiveType.Cube, f, Vector3.zero, new Vector3(h * .6f, h * .08f, h * .6f), RushArt.Mat(Brass, false));
            var cap = RushArt.Prim(PrimitiveType.Cube, f, new Vector3(0, h * .45f, 0), new Vector3(h * .42f, h * .42f, h * .42f), RushArt.Mat(Brass, false));
            cap.transform.localRotation = Quaternion.Euler(45, 45, 0);
            RushArt.Prim(PrimitiveType.Cylinder, f, new Vector3(0, -h * .4f, 0), new Vector3(h * .5f, h * .06f, h * .5f), RushArt.Mat(Brass, false));
            RushArt.Prim(PrimitiveType.Sphere, f, new Vector3(0, h * .72f, 0), Vector3.one * h * .14f, RushArt.Mat(Brass, false));
            return f;
        }

        /// A little stall on the pavement: a table, a striped awning, trays of dates and qatayef.
        static void Stall(Transform parent, Vector3 at, int facing)
        {
            var s = new GameObject("stall").transform; s.SetParent(parent, false); s.localPosition = at;
            var wood = RushArt.Mat(new Color(.55f, .36f, .2f), false);
            RushArt.Prim(PrimitiveType.Cube, s, new Vector3(0, .8f, 0), new Vector3(1.1f, .08f, 2.2f), wood);
            foreach (var z in new[] { -1f, 1f }) foreach (var x in new[] { -.45f, .45f })
                    RushArt.Prim(PrimitiveType.Cube, s, new Vector3(x, .4f, z), new Vector3(.07f, .8f, .07f), wood);
            for (int i = 0; i < 4; i++)
                RushArt.Prim(PrimitiveType.Cube, s, new Vector3(0, 2.05f, -1.05f + i * .7f), new Vector3(1.4f, .05f, .7f), RushArt.Mat(i % 2 == 0 ? new Color(.85f, .15f, .2f) : Color.white, false));
            foreach (var z in new[] { -1f, 1f }) RushArt.Prim(PrimitiveType.Cube, s, new Vector3(facing * .5f, 1.45f, z), new Vector3(.06f, 1.2f, .06f), wood);
            var tray = RushArt.Mat(new Color(.85f, .75f, .45f), false);
            var dates = RushArt.Mat(new Color(.35f, .17f, .08f), false); var dough = RushArt.Mat(new Color(.95f, .8f, .55f), false);
            RushArt.Prim(PrimitiveType.Cylinder, s, new Vector3(0, .86f, -.5f), new Vector3(.8f, .02f, .8f), tray);
            RushArt.Prim(PrimitiveType.Cylinder, s, new Vector3(0, .86f, .5f), new Vector3(.8f, .02f, .8f), tray);
            for (int i = 0; i < 9; i++) RushArt.Prim(PrimitiveType.Sphere, s, new Vector3(-.22f + (i % 3) * .22f, .92f, -.72f + (i / 3) * .22f), new Vector3(.11f, .09f, .16f), dates);
            for (int i = 0; i < 6; i++)
            {
                var q = RushArt.Prim(PrimitiveType.Sphere, s, new Vector3(-.2f + (i % 3) * .2f, .93f, .38f + (i / 3) * .26f), new Vector3(.2f, .07f, .12f), dough);   // folded qatayef
                q.transform.localRotation = Quaternion.Euler(0, 0, 18);
            }
            Fanous(s, new Vector3(facing * .5f, 1.75f, 0), .32f, new Color(1f, .5f, .3f));
        }

        /// «عربية الفوانيس»: the cart ride dressed for the festive street, with an arch of fanous lanterns and bulbs over it.
        public static void DressCart(Transform ride)
        {
            if (ride == null || ride.Find("LanternCart") != null) return;
            var r = new GameObject("LanternCart").transform; r.SetParent(ride, false);
            var pole = RushArt.Mat(Brass, false);
            foreach (var x in new[] { -.5f, .5f }) RushArt.Prim(PrimitiveType.Cylinder, r, new Vector3(x, 1.0f, -.15f), new Vector3(.04f, .55f, .04f), pole);
            RushArt.Prim(PrimitiveType.Cube, r, new Vector3(0, 1.55f, -.15f), new Vector3(1.04f, .04f, .04f), pole);
            for (int i = 0; i < 3; i++) Fanous(r, new Vector3(-.36f + i * .36f, 1.36f, -.15f), .26f, BulbColours[(i + 1) % BulbColours.Length]);
            Crescent(r, new Vector3(0, 1.85f, -.15f), .16f);
            for (int i = 0; i < 6; i++)
                RushArt.Prim(PrimitiveType.Sphere, r, new Vector3(-.5f + i * .2f, .62f, .45f), Vector3.one * .09f, RushArt.Mat(BulbColours[i % BulbColours.Length], true));
        }
    }

    /// Plain primitives and cached materials for rush5's decor, the sandals' coils and the Eid balloons.
    public static class RushArt
    {
        static readonly Dictionary<int, Material> _mats = new Dictionary<int, Material>();
        static Shader _lit, _unlit;

        /// A cached material of this colour: unlit for the lights and the lanterns' glass (they glow at night), lit otherwise.
        public static Material Mat(Color c, bool unlit)
        {
            int key = (Mathf.RoundToInt(c.r * 255) << 17) ^ (Mathf.RoundToInt(c.g * 255) << 9) ^ (Mathf.RoundToInt(c.b * 255) << 1) ^ (unlit ? 1 : 0);
            if (_mats.TryGetValue(key, out var m) && m) return m;
            if (_lit == null) _lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (_unlit == null) _unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            var sh = unlit ? (_unlit != null ? _unlit : _lit) : (_lit != null ? _lit : _unlit);
            m = new Material(sh) { color = c };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            _mats[key] = m;
            return m;
        }

        /// A primitive with no collider and no shadow.
        public static GameObject Prim(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material m)
        {
            var g = GameObject.CreatePrimitive(type);
            var col = g.GetComponent<Collider>(); if (col) UnityEngine.Object.Destroy(col);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos; g.transform.localScale = scale;
            var r = g.GetComponent<MeshRenderer>();
            if (r) { if (m) r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            return g;
        }
    }
}
