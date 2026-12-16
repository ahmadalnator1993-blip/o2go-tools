using System.Collections.Generic;
using MomNext.Core;
using UnityEngine;

namespace MomNext
{
    /// Materials from Design/03-Art-Audio.md, made by the editor builder so they are referenced (and included) in the build.
    /// limestone streets, petrol-blue awnings, cyan pickups, amber striped low boxes, plum overhead rugs with chevrons.
    public sealed class HaraPalette : MonoBehaviour
    {
        public Material Limestone, Asphalt, Awning, Pickup, AmberBox, PlumRug, Wall, Melon, Slipper, Warning, Door, Glass, Fade;
        // endless: void between roofs, cat fur, wedding stall cloth, school uniform, and the blackout glow that keeps obstacles readable
        public Material Void, CatFur, Festive, Uniform, Glow;

        readonly Dictionary<HazType, Stack<GameObject>> _pool = new Dictionary<HazType, Stack<GameObject>>();
        Transform _root;

        public GameObject Get(HazType t)
        {
            if (_root == null) { _root = new GameObject("Hazards").transform; }
            if (_pool.TryGetValue(t, out var s) && s.Count > 0) { var g = s.Pop(); g.SetActive(true); return g; }
            var go = Build(t); go.transform.SetParent(_root, false); go.name = t.ToString(); return go;
        }

        public void Release(HazType t, GameObject g)
        {
            g.SetActive(false);
            if (!_pool.TryGetValue(t, out var s)) _pool[t] = s = new Stack<GameObject>();
            s.Push(g);
        }

        static Material Or(Material a, Material b) => a != null ? a : b;   // Unity null check, not the C# one

        static GameObject Prim(PrimitiveType p, Transform parent, Vector3 pos, Vector3 scale, Material m, Vector3 euler = default)
        {
            var g = GameObject.CreatePrimitive(p);
            Object.Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localScale = scale; g.transform.localEulerAngles = euler;
            g.GetComponent<Renderer>().sharedMaterial = m;
            return g;
        }

        GameObject Build(HazType t)
        {
            var root = new GameObject(); var r = root.transform;
            switch (t)
            {
                case HazType.Box:       // amber striped low box: jump
                    Prim(PrimitiveType.Cube, r, new Vector3(0, .25f, 0), new Vector3(1.5f, .5f, .9f), AmberBox);
                    for (int i = -1; i <= 1; i++) Prim(PrimitiveType.Cube, r, new Vector3(i * .5f, .26f, -.46f), new Vector3(.18f, .52f, .02f), Wall);
                    break;
                case HazType.Rug:       // plum rug hanging overhead with chevrons: slide
                    Prim(PrimitiveType.Cube, r, new Vector3(0, 1.45f, 0), new Vector3(1.7f, .9f, .06f), PlumRug);
                    for (int i = -2; i <= 2; i++) Prim(PrimitiveType.Cube, r, new Vector3(i * .32f, 1.2f, -.04f), new Vector3(.22f, .06f, .02f), Pickup, new Vector3(0, 0, 45));
                    Prim(PrimitiveType.Cylinder, r, new Vector3(0, 1.92f, 0), new Vector3(.03f, 1.1f, .03f), Wall, new Vector3(0, 0, 90));
                    break;
                case HazType.Wall:      // cart or stacked crates: change lane
                    Prim(PrimitiveType.Cube, r, new Vector3(0, .8f, 0), new Vector3(1.5f, 1.6f, 1.2f), Wall);
                    Prim(PrimitiveType.Cube, r, new Vector3(0, 1.65f, 0), new Vector3(1.6f, .1f, 1.3f), Awning);
                    break;
                case HazType.Throw:     // slipper with a red shadow warning on the lane
                    Prim(PrimitiveType.Cylinder, r, new Vector3(0, .02f, 0), new Vector3(1.3f, .01f, 1.3f), Warning).name = "shadow";
                    Prim(PrimitiveType.Capsule, r, new Vector3(0, 1.2f, 0), new Vector3(.25f, .12f, .55f), Slipper, new Vector3(90, 0, 0)).name = "slipper";
                    break;
                case HazType.Melon:
                    Prim(PrimitiveType.Sphere, r, new Vector3(0, .45f, 0), Vector3.one * .9f, Melon).name = "melon";
                    break;
                case HazType.Pickup:
                    Prim(PrimitiveType.Cylinder, r, new Vector3(0, .9f, 0), new Vector3(.45f, .04f, .45f), Pickup, new Vector3(90, 0, 0)).name = "spin";
                    break;
                case HazType.Bell:      // a neighbour's door with a bell on the outside lane
                    Prim(PrimitiveType.Cube, r, new Vector3(1.4f, 1.2f, 0), new Vector3(.2f, 2.4f, 1.3f), Door);
                    Prim(PrimitiveType.Sphere, r, new Vector3(1.25f, 1.35f, -.4f), Vector3.one * .16f, AmberBox).name = "bell";
                    break;
                case HazType.RoofGap:   // full width: the drop between two roofs, striped edges, and the landing preview on the far roof
                    Prim(PrimitiveType.Cube, r, new Vector3(0, -.6f, 0), new Vector3(6.4f, 1.2f, 2.2f), Or(Void, Wall));
                    Prim(PrimitiveType.Cube, r, new Vector3(0, .03f, -1.15f), new Vector3(6.4f, .06f, .25f), AmberBox);
                    Prim(PrimitiveType.Cube, r, new Vector3(0, .03f, 1.15f), new Vector3(6.4f, .06f, .25f), AmberBox);
                    var land = new GameObject("landing").transform; land.SetParent(r, false); land.localPosition = new Vector3(0, .04f, 2.6f);
                    for (int i = 0; i < 3; i++)       // cyan chevrons pointing where to land, one per lane
                        for (int k = 0; k < 2; k++)
                            Prim(PrimitiveType.Cube, land, new Vector3(RunRules.LaneX(i) + (k == 0 ? -.3f : .3f), 0, k * .02f), new Vector3(.7f, .04f, .14f), Pickup, new Vector3(0, k == 0 ? 35 : -35, 0));
                    for (int i = 1; i <= 5; i++)      // dotted jump arc over the gap
                    {
                        float u = i / 6f;
                        Prim(PrimitiveType.Sphere, r, new Vector3(0, 4 * RunRules.JumpHeight * u * (1 - u), -1.8f + u * 4.4f), Vector3.one * .14f, Pickup);
                    }
                    break;
                case HazType.Laundry:   // low washing line: plum sheets with downward chevrons, like the rugs, on a rope (slide under)
                    Prim(PrimitiveType.Cylinder, r, new Vector3(0, 1.95f, 0), new Vector3(.03f, 1f, .03f), Wall, new Vector3(0, 0, 90));
                    Prim(PrimitiveType.Cube, r, new Vector3(-.45f, 1.45f, 0), new Vector3(.8f, .95f, .04f), PlumRug);
                    Prim(PrimitiveType.Cube, r, new Vector3(.45f, 1.5f, 0), new Vector3(.8f, .85f, .04f), PlumRug);
                    for (int i = -1; i <= 1; i++) Prim(PrimitiveType.Cube, r, new Vector3(i * .5f, 1.12f, -.04f), new Vector3(.22f, .06f, .02f), Pickup, new Vector3(0, 0, 45));
                    break;
                case HazType.Cat:       // a cat dashing in from the pavement (the child moves; see HaraGame.SyncHazards)
                    {
                        var cat = new GameObject("cat").transform; cat.SetParent(r, false);
                        Prim(PrimitiveType.Capsule, cat, new Vector3(0, .32f, 0), new Vector3(.32f, .3f, .32f), Or(CatFur, Melon), new Vector3(0, 0, 90));
                        Prim(PrimitiveType.Sphere, cat, new Vector3(.38f, .48f, 0), Vector3.one * .26f, Or(CatFur, Melon));
                        Prim(PrimitiveType.Cube, cat, new Vector3(.45f, .64f, .07f), new Vector3(.06f, .12f, .06f), Or(CatFur, Melon));
                        Prim(PrimitiveType.Cube, cat, new Vector3(.45f, .64f, -.07f), new Vector3(.06f, .12f, .06f), Or(CatFur, Melon));
                        Prim(PrimitiveType.Cylinder, cat, new Vector3(-.4f, .5f, 0), new Vector3(.05f, .22f, .05f), Or(CatFur, Melon), new Vector3(0, 0, 35));
                        Prim(PrimitiveType.Cube, r, new Vector3(0, .02f, 0), new Vector3(1.5f, .02f, .5f), Warning);   // its path is marked on the lane
                        break;
                    }
                case HazType.Stall:     // wedding dance stall: table, festive canopy, lights (change lane)
                    Prim(PrimitiveType.Cube, r, new Vector3(0, .5f, 0), new Vector3(1.5f, 1f, 1.1f), Or(Festive, Awning));
                    Prim(PrimitiveType.Cube, r, new Vector3(0, 2.1f, 0), new Vector3(1.7f, .12f, 1.3f), Or(Festive, Awning));
                    foreach (var x in new[] { -.75f, .75f }) Prim(PrimitiveType.Cylinder, r, new Vector3(x, 1.05f, .55f), new Vector3(.06f, 1.05f, .06f), Wall);
                    for (int i = -2; i <= 2; i++) Prim(PrimitiveType.Sphere, r, new Vector3(i * .35f, 1.95f, -.65f), Vector3.one * .12f, Pickup);
                    break;
                case HazType.Crowd:     // pupils with backpacks pouring out of school (change lane)
                    for (int i = -1; i <= 1; i++)
                    {
                        Prim(PrimitiveType.Capsule, r, new Vector3(i * .5f, .7f, i * .15f), new Vector3(.36f, .7f, .36f), Or(Uniform, Slipper));
                        Prim(PrimitiveType.Sphere, r, new Vector3(i * .5f, 1.52f, i * .15f), Vector3.one * .3f, Limestone);
                        Prim(PrimitiveType.Cube, r, new Vector3(i * .5f, .95f, i * .15f + .22f), new Vector3(.3f, .38f, .14f), AmberBox);
                    }
                    break;
            }
            // blackout: an emissive outline on the ground and at head height so every obstacle reads in the headlight cone
            if (t != HazType.Pickup && Glow != null)
            {
                var glow = new GameObject("glow").transform; glow.SetParent(r, false);
                bool wide = t == HazType.RoofGap;
                Prim(PrimitiveType.Cube, glow, new Vector3(0, .05f, -.6f), new Vector3(wide ? 6.4f : 1.6f, .05f, .08f), Glow);
                Prim(PrimitiveType.Cube, glow, new Vector3(0, Moves.Slide(t) ? 1.0f : 1.15f, -.62f), new Vector3(wide ? 6.4f : 1.6f, .05f, .05f), Glow);
                glow.gameObject.SetActive(false);
            }
            return root;
        }
    }
}
