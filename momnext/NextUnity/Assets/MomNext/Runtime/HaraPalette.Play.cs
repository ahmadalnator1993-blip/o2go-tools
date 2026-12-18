using System.Collections.Generic;
using MomNext.Core;
using UnityEngine;

namespace MomNext
{
    /// The play brief's pictures: the golden letter, the auntie at her window, the gas lorry's cylinders, the spring shoes,
    /// the spring icon on the power box, and the dark rim that keeps the street's obstacles readable (research §4: #21, #27,
    /// #26, #14, #33). All palette primitives, so nothing here needs a model in the build.
    public sealed partial class HaraPalette
    {
        static readonly Color Gold = new Color(1f, .78f, .18f), SpringGreen = new Color(.4f, 1f, .45f);
        MaterialPropertyBlock _glowBlock;

        /// A renderer that glows in its own colour (the power box's trick: base and emission through a property block).
        void Glowing(GameObject g, Color c, float glow)
        {
            if (g == null) return;
            _glowBlock ??= new MaterialPropertyBlock();
            var r = g.GetComponent<Renderer>(); if (r == null) return;
            r.GetPropertyBlock(_glowBlock); _glowBlock.SetColor("_BaseColor", c); _glowBlock.SetColor("_EmissionColor", c * glow); r.SetPropertyBlock(_glowBlock);
        }

        bool BuildPlay(HazType t, Transform r)
        {
            switch (t)
            {
                case HazType.Letter:
                    {   // a golden tile with a star on both faces and a soft halo; it turns and bobs over the lane (HaraGame.Play.cs)
                        var spin = new GameObject("spin").transform; spin.SetParent(r, false); spin.localPosition = new Vector3(0, 1f, 0);
                        var tile = Prim(PrimitiveType.Cube, spin, Vector3.zero, new Vector3(.62f, .62f, .1f), Or(PowerBox, Pickup)); tile.name = "tile";
                        Glowing(tile, Gold, .9f);
                        foreach (var z in new[] { -.06f, .06f })
                            foreach (var a in new[] { 0f, 45f })
                                Glowing(Prim(PrimitiveType.Cube, spin, new Vector3(0, 0, z), new Vector3(.32f, .32f, .02f), Or(PowerBox, Limestone), new Vector3(0, 0, a)), new Color(1f, .95f, .7f), .6f);
                        var halo = Prim(PrimitiveType.Cylinder, spin, new Vector3(0, 0, .07f), new Vector3(.95f, .005f, .95f), Or(PowerBox, Pickup), new Vector3(90, 0, 0));
                        halo.name = "halo"; halo.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        Glowing(halo, new Color(1f, .85f, .35f), .5f);
                        if (Shadow != null) Ground(r, .8f);
                        return true;
                    }
                case HazType.Auntie:
                    {   // a little balcony on the house front, built for the right-hand houses (HaraGame mirrors it for the left):
                        // a window behind, a solid parapet in front, and the neighbour leaning over it
                        var win = new GameObject("window").transform; win.SetParent(r, false); win.localPosition = new Vector3(-.03f, 3.1f, 0);
                        Tint(Prim(PrimitiveType.Cube, win, Vector3.zero, new Vector3(.06f, 1.4f, 1.2f), Or(Door, Wall)), new Color(.38f, .24f, .16f));
                        Prim(PrimitiveType.Cube, win, new Vector3(-.02f, 0, 0), new Vector3(.04f, 1.15f, .95f), Or(Glass, Wall)).name = "pane";
                        foreach (var z in new[] { -.85f, .85f }) Tint(Prim(PrimitiveType.Cube, win, new Vector3(-.05f, 0, z), new Vector3(.05f, 1.3f, .5f), Or(Door, Wall)), new Color(.2f, .55f, .55f));
                        var ledge = new GameObject("balcony").transform; ledge.SetParent(r, false);
                        Prim(PrimitiveType.Cube, ledge, new Vector3(-.42f, 2.0f, 0), new Vector3(.85f, .12f, 1.6f), Or(Limestone, Wall));
                        Tint(Prim(PrimitiveType.Cube, ledge, new Vector3(-.82f, 2.5f, 0), new Vector3(.08f, .9f, 1.6f), Or(Limestone, Wall)), new Color(.93f, .88f, .78f));
                        for (int i = -2; i <= 2; i++) Prim(PrimitiveType.Sphere, ledge, new Vector3(-.84f, 2.98f, i * .32f), Vector3.one * .16f, Or(Festive, Pickup));   // pots of basil on the rail
                        var who = new GameObject("auntie").transform; who.SetParent(r, false); who.localPosition = new Vector3(-.42f, 2.06f, 0);
                        Person("neighbor", who, Vector3.zero, new Color(.7f, .45f, .6f), "Role");
                        return true;
                    }
            }
            return false;
        }

        /// The gas lorry (a parked "truck" lorry on the bus rules): blue cylinders racked along its street side, one every
        /// 1.2 m for `length` metres. Built once per pooled view, then only shown or hidden.
        public void GasLoad(GameObject view, bool on, float length, float side)
        {
            var gas = view.transform.Find("gas");
            if (gas == null)
            {
                if (!on) return;
                gas = new GameObject("gas").transform; gas.SetParent(view.transform, false);
                for (int i = 0; i < 24; i++)
                {
                    var c = Prim(PrimitiveType.Cylinder, gas, new Vector3(0, .95f, .9f + i * 1.2f), new Vector3(.34f, .38f, .34f), Or(Pickup, Wall));
                    Tint(c, i % 2 == 0 ? new Color(.2f, .45f, .85f) : new Color(.25f, .55f, .95f)); c.name = "can" + i;
                }
                var rail = Prim(PrimitiveType.Cube, gas, new Vector3(0, 1.4f, 14.7f), new Vector3(.05f, .05f, 29f), Or(Wall, Asphalt)); rail.name = "rail";
            }
            if (gas.gameObject.activeSelf != on) gas.gameObject.SetActive(on);
            if (!on) return;
            gas.localPosition = new Vector3(side * 1.12f, 0, 0);
            for (int i = 0; i < 24; i++)
            {
                var c = gas.Find("can" + i); if (c == null) continue;
                bool want = .9f + i * 1.2f < length - .5f;
                if (c.gameObject.activeSelf != want) c.gameObject.SetActive(want);
            }
            var rl = gas.Find("rail");
            if (rl) { rl.localScale = new Vector3(.05f, .05f, Mathf.Max(.5f, length - 1f)); rl.localPosition = new Vector3(0, 1.4f, Mathf.Max(.5f, length - 1f) / 2f + .4f); }
        }

        /// The jumping shoes' picture on the power box: a green coil under a little shoe, shown only for the Spring power.
        public void PowerIcon(GameObject view, string kind)
        {
            var spin = view.transform.Find("spin"); if (spin == null) return;
            var icon = spin.Find("icon_spring");
            bool on = kind == "Spring";
            if (icon == null)
            {
                if (!on) return;
                icon = new GameObject("icon_spring").transform; icon.SetParent(spin, false); icon.localPosition = new Vector3(0, .62f, 0);
                for (int i = 0; i < 3; i++) Glowing(Prim(PrimitiveType.Cylinder, icon, new Vector3(0, i * .1f, 0), new Vector3(.26f, .02f, .26f), Or(PowerBox, Pickup)), SpringGreen, .8f);
                Tint(Prim(PrimitiveType.Cube, icon, new Vector3(0, .32f, .04f), new Vector3(.2f, .1f, .34f), Or(Limestone, Wall)), new Color(.95f, .95f, .95f));
            }
            if (icon.gameObject.activeSelf != on) icon.gameObject.SetActive(on);
        }

        /// The jumping shoes on the kid's feet: a green glow ring and two bright soles, parented to the runner.
        public GameObject SpringShoes(Transform kid)
        {
            var root = new GameObject("SpringShoes").transform; root.SetParent(kid, false);
            var ring = Prim(PrimitiveType.Cylinder, root, new Vector3(0, .03f, 0), new Vector3(.8f, .005f, .8f), Or(PowerBox, Pickup)); ring.name = "ring";
            ring.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Glowing(ring, SpringGreen, .9f);
            foreach (var x in new[] { -.12f, .12f })
            {
                Glowing(Prim(PrimitiveType.Cube, root, new Vector3(x, .05f, .03f), new Vector3(.13f, .06f, .28f), Or(PowerBox, Pickup)), SpringGreen, .7f);
                Glowing(Prim(PrimitiveType.Cylinder, root, new Vector3(x, .015f, .03f), new Vector3(.1f, .015f, .1f), Or(PowerBox, Pickup)), new Color(.85f, 1f, .4f), .7f);
            }
            return root.gameObject;
        }

        // ---------- #33: a dark rim round the street's obstacles, so a box, a wall or a parked car reads against the street ----------
        Material _rimMat;
        readonly HashSet<int> _rimmed = new HashSet<int>();
        public const int RimMax = 18;

        public static bool Rimmed(HazType t) => t == HazType.Box || t == HazType.Rug || t == HazType.Wall || t == HazType.Stall
            || t == HazType.Crowd || t == HazType.Car || t == HazType.Ramp || t == HazType.Line;

        /// Adds an inverted hull (front faces culled, a dark colour) behind the biggest meshes of a view. Once per pooled view.
        public void Rim(GameObject view)
        {
            if (view == null || !_rimmed.Add(view.GetInstanceID())) return;
            if (_rimMat == null)
            {
                var src = Or(Wall, Limestone); if (src == null) return;
                _rimMat = new Material(src) { name = "ObstacleRim" };
                if (_rimMat.HasProperty("_Cull")) _rimMat.SetFloat("_Cull", 1f);   // URP Lit's Render Face: back faces only
                if (_rimMat.HasProperty("_BaseColor")) _rimMat.SetColor("_BaseColor", new Color(.07f, .05f, .05f));
                if (_rimMat.HasProperty("_EmissionColor")) _rimMat.SetColor("_EmissionColor", Color.black);
                _rimMat.DisableKeyword("_EMISSION");
            }
            var picks = new List<MeshFilter>();
            foreach (var mf in view.GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh != null && mf.GetComponent<MeshRenderer>() != null && !RimSkip(mf.transform, view.transform)) picks.Add(mf);
            picks.Sort((a, b) => Volume(b).CompareTo(Volume(a)));
            for (int i = 0; i < picks.Count && i < RimMax; i++)
            {
                var mf = picks[i];
                var hull = new GameObject("rim"); hull.transform.SetParent(mf.transform, false);
                hull.transform.localScale = Vector3.one * 1.08f;
                hull.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                var hr = hull.AddComponent<MeshRenderer>(); hr.sharedMaterial = _rimMat;
                hr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; hr.receiveShadows = false;
            }
        }

        static float Volume(MeshFilter mf)
        {
            var s = mf.GetComponent<MeshRenderer>().bounds.size;
            return s.x * s.y * s.z + (s.x * s.y + s.y * s.z + s.x * s.z) * .1f;   // flat panels still count a little
        }

        static bool RimSkip(Transform t, Transform root)
        {
            for (; t != null && t != root; t = t.parent)
            {
                var n = t.name;
                if (n == "glow" || n == "contact" || n == "shadow" || n == "landing" || n == "rim" || n == "spot" || n == "weapon" || n == "gas") return true;
            }
            return false;
        }
    }
}
