using System.Collections.Generic;
using MomNext.Core;
using UnityEngine;

namespace MomNext
{
    /// Materials from Design/03-Art-Audio.md, made by the editor builder so they are referenced (and included) in the build.
    /// limestone streets, petrol-blue awnings, cyan pickups, amber striped low boxes, plum overhead rugs with chevrons.
    public sealed partial class HaraPalette : MonoBehaviour
    {
        public Material Limestone, Asphalt, Awning, Pickup, AmberBox, PlumRug, Wall, Melon, Slipper, Warning, Door, Glass, Fade;
        // endless: void between roofs, cat fur, wedding stall cloth, school uniform, and the blackout glow that keeps obstacles readable
        public Material Void, CatFur, Festive, Uniform, Glow;
        // Blender street kit models (Prefabs/Kit); when one is missing the primitive shape below is used instead
        public GameObject MBox, MRug, MWall, MMelon, MSlipper, MCoin, MStall, MCat, MFruitStand, MBike;
        public Material Shadow;
        // powers: the gift box (its colour is set per power at runtime) and the see-through shield bubble round the runner
        public Material PowerBox, Bubble;

        readonly Dictionary<HazType, Stack<GameObject>> _pool = new Dictionary<HazType, Stack<GameObject>>();
        Transform _root;

        public GameObject Get(HazType t,int skin=0)
        {
            if (_root == null) { _root = new GameObject("Hazards").transform; }
            if(skin!=0)return MarketObstacle(t,skin);
            if (_pool.TryGetValue(t, out var s) && s.Count > 0) { var g = s.Pop(); g.SetActive(true); return g; }
            var go = Build(t); go.transform.SetParent(_root, false); go.name = t.ToString(); return go;
        }

        public void Release(HazType t, GameObject g)
        {
            g.SetActive(false);
            if(variants.TryGetValue(g,out var pile)){pile.Push(g);return;}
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

        static GameObject Model(GameObject prefab, Transform parent, Vector3 pos, string name = null)
        {
            var g = Instantiate(prefab, parent, false); g.transform.localPosition = pos;
            if (name != null) g.name = name;
            return g;
        }

        void Ground(Transform r, float size)
        {
            if (Shadow == null) return;
            var q = Prim(PrimitiveType.Quad, r, new Vector3(0, .03f, 0), new Vector3(size, size * .7f, 1), Shadow, new Vector3(90, 0, 0));
            q.name = "contact"; var rr = q.GetComponent<Renderer>(); rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; rr.receiveShadows = false;
        }

        GameObject Build(HazType t)
        {
            var root = new GameObject(); var r = root.transform;
            if (BuildModel(t, r)) { AddGlow(t, r); return root; }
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
                case HazType.Bell:      // optional mischief: a neighbour's doorbell, a football, a bucket of water (HaraGame shows one by tag)
                    {
                        var door = new GameObject("door").transform; door.SetParent(r, false);
                        Prim(PrimitiveType.Cube, door, new Vector3(1.4f, 1.2f, 0), new Vector3(.2f, 2.4f, 1.3f), Door);
                        Prim(PrimitiveType.Sphere, door, new Vector3(1.25f, 1.35f, -.4f), Vector3.one * .16f, AmberBox).name = "bell";
                        var ball = new GameObject("football").transform; ball.SetParent(r, false);
                        Prim(PrimitiveType.Sphere, ball, new Vector3(0, .22f, 0), Vector3.one * .44f, Limestone).name = "ball";
                        for (int i = 0; i < 3; i++) Prim(PrimitiveType.Sphere, ball, new Vector3(0, .22f, 0) + Quaternion.Euler(i * 60, i * 120, 0) * new Vector3(0, 0, .19f), Vector3.one * .12f, Asphalt);
                        var bucket = new GameObject("splash").transform; bucket.SetParent(r, false);
                        Prim(PrimitiveType.Cylinder, bucket, new Vector3(0, .3f, 0), new Vector3(.5f, .3f, .5f), Or(Uniform, Awning));
                        Prim(PrimitiveType.Cylinder, bucket, new Vector3(0, .58f, 0), new Vector3(.44f, .02f, .44f), Glass);
                        ball.gameObject.SetActive(false); bucket.gameObject.SetActive(false);
                    }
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
                case HazType.Power:     // a glowing gift box that spins over the lane; HaraGame tints it per power
                    {
                        var spin = new GameObject("spin").transform; spin.SetParent(r, false); spin.localPosition = new Vector3(0, 1.1f, 0);
                        Prim(PrimitiveType.Cube, spin, Vector3.zero, Vector3.one * .62f, Or(PowerBox, Pickup)).name = "box";
                        Prim(PrimitiveType.Cube, spin, Vector3.zero, new Vector3(.66f, .66f, .12f), Or(Festive, Limestone));
                        Prim(PrimitiveType.Cube, spin, Vector3.zero, new Vector3(.12f, .66f, .66f), Or(Festive, Limestone));
                        Prim(PrimitiveType.Sphere, spin, new Vector3(0, .38f, 0), new Vector3(.3f, .16f, .3f), Or(Festive, Limestone));
                        if (Shadow != null) Ground(r, 1.2f);
                    }
                    break;
                case HazType.Crowd:     // the school gate's yellow barrier with the pupils' bags and bikes left at it (change lane); no people as obstacles
                    SchoolBarrier(r);
                    for (int i = -1; i <= 1; i++) Prim(PrimitiveType.Cube, r, new Vector3(i * .48f, .2f, -.42f), new Vector3(.32f, .4f, .2f), i == 0 ? Or(Uniform, AmberBox) : Or(Slipper, AmberBox));
                    break;
            }
            AddGlow(t, r);
            return root;
        }

        /// The kit version of an obstacle, with the same child names HaraGame animates ("melon", "slipper", "shadow", "spin", "cat").
        bool BuildModel(HazType t, Transform r)
        {
            switch (t)
            {
                case HazType.Box: if (MBox == null) return false; Model(MBox, r, Vector3.zero); Ground(r, 2.2f); return true;
                case HazType.Rug: if (MRug == null) return false; Model(MRug, r, Vector3.zero); return true;
                case HazType.Wall: if (MWall == null) return false; Model(MWall, r, Vector3.zero); Ground(r, 2.6f); return true;
                case HazType.Melon:
                    {
                        if (MMelon == null) return false;
                        var spin = new GameObject("melon").transform; spin.SetParent(r, false); spin.localPosition = new Vector3(0, .45f, 0);
                        Model(MMelon, spin, new Vector3(0, -.45f, 0)); Ground(r, 1.3f); return true;
                    }
                case HazType.Throw:
                    {
                        if (MSlipper == null) return false;
                        Prim(PrimitiveType.Cylinder, r, new Vector3(0, .02f, 0), new Vector3(1.3f, .01f, 1.3f), Warning).name = "shadow";
                        var s = new GameObject("slipper").transform; s.SetParent(r, false); s.localPosition = new Vector3(0, 1.2f, 0);
                        Model(MSlipper, s, Vector3.zero); return true;
                    }
                case HazType.Pickup:
                    {
                        if (MCoin == null) return false;
                        var s = new GameObject("spin").transform; s.SetParent(r, false); s.localPosition = new Vector3(0, .9f, 0);
                        Model(MCoin, s, Vector3.zero); return true;
                    }
                case HazType.Stall:
                    if (MStall == null) return false;
                    Model(MStall, r, Vector3.zero);
                    if (Festive != null) Prim(PrimitiveType.Cube, r, new Vector3(0, 2.1f, 0), new Vector3(1.8f, .1f, 1.3f), Festive);   // canopy keeps it tall enough to read as a lane blocker
                    foreach (var x in new[] { -.85f, .85f }) Prim(PrimitiveType.Cylinder, r, new Vector3(x, 1.05f, .55f), new Vector3(.05f, 1.05f, .05f), Wall);
                    Ground(r, 2.4f); return true;
                case HazType.Crowd:
                    if (MBike == null) return false;
                    SchoolBarrier(r);
                    Model(MBike, r, new Vector3(-.25f, 0, -.55f));
                    for (int i = 0; i < 3; i++) Prim(PrimitiveType.Cube, r, new Vector3(.25f + i * .2f, .18f + (i == 1 ? .3f : 0), -.45f), new Vector3(.3f, .36f, .18f), i == 1 ? Or(Uniform, AmberBox) : Or(Slipper, AmberBox));
                    Ground(r, 1.9f); return true;
                case HazType.Cat:
                    {
                        if (MCat == null) return false;
                        var cat = new GameObject("cat").transform; cat.SetParent(r, false);
                        Model(MCat, cat, Vector3.zero);
                        Prim(PrimitiveType.Cube, r, new Vector3(0, .02f, 0), new Vector3(1.5f, .02f, .5f), Warning);
                        return true;
                    }
            }
            return false;
        }

        void SchoolBarrier(Transform r)
        {
            Prim(PrimitiveType.Cube, r, new Vector3(0, 1.0f, 0), new Vector3(1.6f, .55f, .1f), AmberBox).name = "barrier";
            Prim(PrimitiveType.Cube, r, new Vector3(0, .45f, 0), new Vector3(1.6f, .12f, .08f), Or(Warning, AmberBox));
            foreach (var x in new[] { -.75f, .75f }) Prim(PrimitiveType.Cylinder, r, new Vector3(x, .7f, 0), new Vector3(.07f, .7f, .07f), Or(Wall, Limestone));
        }

        void AddGlow(HazType t, Transform r)
        {
            // blackout: an emissive outline on the ground and at head height so every obstacle reads in the headlight cone
            if (t != HazType.Pickup && t != HazType.Power && Glow != null)
            {
                var glow = new GameObject("glow").transform; glow.SetParent(r, false);
                bool wide = t == HazType.RoofGap;
                Prim(PrimitiveType.Cube, glow, new Vector3(0, .05f, -.6f), new Vector3(wide ? 6.4f : 1.6f, .05f, .08f), Glow);
                Prim(PrimitiveType.Cube, glow, new Vector3(0, Moves.Slide(t) ? 1.0f : 1.15f, -.62f), new Vector3(wide ? 6.4f : 1.6f, .05f, .05f), Glow);
                glow.gameObject.SetActive(false);
            }
        }
    }
}
