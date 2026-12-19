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
            if (BuildPlay(t, r)) return root;   // the golden letter and the auntie: harmless, so no blackout outline (HaraPalette.Play.cs)
            if (BuildCast(t, r) || BuildUpper(t, r) || BuildModel(t, r)) { AddGlow(t, r); return root; }   // the cast's views: HaraPalette.Cast.cs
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
                case HazType.Throw:     // slipper with a red landing target on the lane (the ring closes in as it flies)
                    LandingTarget(r);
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
                case HazType.Puddle:    // rain puddle: a flat glossy pool with ripple rings (jump over it, or wear Dana's rain boots)
                    {
                        var pool = Prim(PrimitiveType.Cylinder, r, new Vector3(0, .012f, 0), new Vector3(1.5f, .006f, 1.1f), Or(Glass, Pickup)); pool.name = "pool";
                        pool.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        for (int i = 0; i < 3; i++)
                        {
                            var ring = Prim(PrimitiveType.Cylinder, r, new Vector3(-.35f + i * .35f, .02f, -.15f + (i % 2) * .3f), new Vector3(.25f, .002f, .25f), Or(Pickup, Glass));
                            ring.name = "ripple" + i; ring.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        }
                    }
                    break;
                case HazType.Ride:      // a ride waiting on the lane; HaraGame shows the one named by the hazard's tag
                    foreach (RideKind k in System.Enum.GetValues(typeof(RideKind)))
                    {
                        if (k == RideKind.None) continue;
                        var holder = new GameObject(k.ToString()).transform; holder.SetParent(r, false);
                        var m = HeroModels.Spawn(RideModel(k), holder, Vector3.zero);
                        if (m == null) RidePrimitive(k, holder);
                        Prim(PrimitiveType.Cylinder, holder, new Vector3(0, .015f, 0), new Vector3(1.4f, .005f, 1.4f), Or(PowerBox, Pickup)).name = "ring";
                        holder.gameObject.SetActive(false);
                    }
                    if (Shadow != null) Ground(r, 1.6f);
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
                        LandingTarget(r);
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
                        var castCat = HeroModels.Prefab("street_cat");
                        if (MCat == null && castCat == null) return false;
                        var cat = new GameObject("cat").transform; cat.SetParent(r, false);
                        if (castCat != null)
                        {   // the animated street cat from the cast, running across (its model faces +z, the dash is sideways)
                            var c = Model(castCat, cat, Vector3.zero); c.transform.localRotation = Quaternion.Euler(0, 90, 0);
                            var a = c.GetComponent<Animator>(); if (a && a.HasState(0, Animator.StringToHash("Run"))) a.Play("Run");
                        }
                        else Model(MCat, cat, Vector3.zero);
                        Prim(PrimitiveType.Cube, r, new Vector3(0, .02f, 0), new Vector3(1.5f, .02f, .5f), Warning);
                        return true;
                    }
            }
            return false;
        }

        public static string RideModel(RideKind k) => "ride_" + k.ToString().ToLowerInvariant();

        /// The look of a ride when its Blender model is not in the build: wheels, deck and bars in the palette's colours.
        public void RidePrimitive(RideKind k, Transform h)
        {
            var frame = Or(Festive, AmberBox); var tyre = Or(Asphalt, Wall);
            switch (k)
            {
                case RideKind.Bike:
                    foreach (var z in new[] { -.5f, .5f }) Prim(PrimitiveType.Cylinder, h, new Vector3(0, .33f, z), new Vector3(.62f, .03f, .62f), tyre, new Vector3(0, 0, 90));
                    Prim(PrimitiveType.Cube, h, new Vector3(0, .6f, 0), new Vector3(.06f, .06f, 1f), frame, new Vector3(-12, 0, 0));
                    Prim(PrimitiveType.Cube, h, new Vector3(0, .95f, .45f), new Vector3(.6f, .05f, .05f), frame);
                    Prim(PrimitiveType.Cube, h, new Vector3(0, .82f, -.3f), new Vector3(.18f, .05f, .26f), tyre);
                    break;
                case RideKind.Scooter: case RideKind.EScooter:
                    foreach (var z in new[] { -.35f, .35f }) Prim(PrimitiveType.Cylinder, h, new Vector3(0, .1f, z), new Vector3(.2f, .03f, .2f), tyre, new Vector3(0, 0, 90));
                    Prim(PrimitiveType.Cube, h, new Vector3(0, .14f, 0), new Vector3(.18f, .04f, .8f), k == RideKind.EScooter ? Or(Pickup, frame) : frame);
                    Prim(PrimitiveType.Cylinder, h, new Vector3(0, .6f, .38f), new Vector3(.04f, .45f, .04f), frame);
                    Prim(PrimitiveType.Cube, h, new Vector3(0, 1.05f, .38f), new Vector3(.5f, .04f, .04f), tyre);
                    break;
                case RideKind.Skate:
                    Prim(PrimitiveType.Cube, h, new Vector3(0, .1f, 0), new Vector3(.24f, .03f, .8f), frame);
                    foreach (var z in new[] { -.28f, .28f }) foreach (var x in new[] { -.1f, .1f }) Prim(PrimitiveType.Sphere, h, new Vector3(x, .04f, z), Vector3.one * .07f, tyre);
                    break;
                case RideKind.Roller:
                    foreach (var x in new[] { -.15f, .15f })
                    {
                        Prim(PrimitiveType.Cube, h, new Vector3(x, .15f, 0), new Vector3(.13f, .18f, .3f), frame);
                        for (int i = 0; i < 4; i++) Prim(PrimitiveType.Sphere, h, new Vector3(x, .04f, -.12f + i * .08f), Vector3.one * .06f, tyre);
                    }
                    break;
                case RideKind.Cart:
                    Prim(PrimitiveType.Cube, h, new Vector3(0, .6f, 0), new Vector3(.6f, .45f, .85f), Or(Glass, Limestone));
                    foreach (var z in new[] { -.35f, .35f }) foreach (var x in new[] { -.25f, .25f }) Prim(PrimitiveType.Sphere, h, new Vector3(x, .07f, z), Vector3.one * .12f, tyre);
                    Prim(PrimitiveType.Cube, h, new Vector3(0, .95f, -.48f), new Vector3(.62f, .05f, .05f), frame);
                    break;
            }
        }

        /// Where a slipper will land: a small red disc with a little cross of four bars, and a thin ring of short segments
        /// round it that HaraGame.Rush.cs closes from 2.2x onto the disc while it flies. All under "shadow" (the old disc's
        /// name), so whatever looks for it, and the rim outline that skips it, still find it.
        void LandingTarget(Transform r)
        {
            var root = new GameObject("shadow").transform; root.SetParent(r, false); root.localPosition = new Vector3(0, .02f, 0);
            Prim(PrimitiveType.Cylinder, root, Vector3.zero, new Vector3(.46f, .01f, .46f), Warning).name = "dot";
            var cross = new GameObject("cross").transform; cross.SetParent(root, false);
            for (int i = 0; i < 4; i++)
            {
                var dir = Quaternion.Euler(0, i * 90, 0) * Vector3.forward;
                Prim(PrimitiveType.Cube, cross, dir * .4f + Vector3.up * .006f, new Vector3(.07f, .014f, .24f), Warning, new Vector3(0, i * 90, 0)).name = "bar" + i;
            }
            var ring = new GameObject("ring").transform; ring.SetParent(root, false);
            const int n = 12; const float rad = .65f;
            for (int i = 0; i < n; i++)
            {
                float a = i * 360f / n;
                var dir = Quaternion.Euler(0, a, 0) * Vector3.forward;
                Prim(PrimitiveType.Cube, ring, dir * rad + Vector3.up * .008f, new Vector3(.3f, .016f, .07f), Warning, new Vector3(0, a, 0)).name = "seg" + i;   // its long side along the circle
            }
            foreach (var rr in root.GetComponentsInChildren<Renderer>(true)) { rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; rr.receiveShadows = false; }
        }

        void SchoolBarrier(Transform r)
        {
            Prim(PrimitiveType.Cube, r, new Vector3(0, 1.0f, 0), new Vector3(1.6f, .55f, .1f), AmberBox).name = "barrier";
            Prim(PrimitiveType.Cube, r, new Vector3(0, .45f, 0), new Vector3(1.6f, .12f, .08f), Or(Warning, AmberBox));
            foreach (var x in new[] { -.75f, .75f }) Prim(PrimitiveType.Cylinder, r, new Vector3(x, .7f, 0), new Vector3(.07f, .7f, .07f), Or(Wall, Limestone));
        }

        // ---------- round v5 (rush2): the golden ka'ek ring for Mom (EndlessDirector.Bribe.cs) ----------
        /// The view name of a golden ka'ek ring (HaraPalette.Get(HazType.Pickup, KaakProp)).
        public const string KaakProp = EndlessDirector.KaakTag;
        public static readonly Color KaakDough = new Color(.86f, .55f, .2f), KaakSesame = new Color(1f, .93f, .72f);

        /// A golden ka'ek ring standing on the lane where a coin would be: it turns on its "spin" child like a coin.
        GameObject BuildKaak()
        {
            var root = new GameObject(); var r = root.transform;
            var spin = new GameObject("spin").transform; spin.SetParent(r, false); spin.localPosition = new Vector3(0, .95f, 0);
            KaakRing(spin, .3f);
            Ground(r, .9f);
            return root;
        }

        /// The ring itself, upright in its parent's XY plane: a loop of warm-brown dough balls (a sesame bread ring from the corner
        /// cart, our own simple shape) with cream sesame dots on its face. radius in metres. Also the ring flying back to Mom and
        /// the one in her hands (HaraGame.Bribe.cs).
        public Transform KaakRing(Transform parent, float radius)
        {
            var k = new GameObject("kaak").transform; k.SetParent(parent, false);
            var dough = Or(AmberBox, Or(Limestone, Wall)); var seed = Or(Limestone, Or(Glass, dough));
            const int balls = 14, dots = 10;
            for (int i = 0; i < balls; i++)
            {
                float a = i * Mathf.PI * 2 / balls;
                var b = Prim(PrimitiveType.Sphere, k, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * radius, new Vector3(.62f, .62f, .5f) * radius * 1.05f, dough, new Vector3(0, 0, a * Mathf.Rad2Deg));
                b.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Tint(b, Color.Lerp(KaakDough, new Color(.72f, .42f, .14f), (i % 3) * .3f));   // baked unevenly, darker here and there
            }
            for (int i = 0; i < dots; i++)
            {
                float a = (i + .5f) * Mathf.PI * 2 / dots, rr = radius * (i % 2 == 0 ? 1.12f : .9f);
                var d = Prim(PrimitiveType.Sphere, k, new Vector3(Mathf.Cos(a) * rr, Mathf.Sin(a) * rr, -radius * .24f), new Vector3(.11f, .07f, .05f) * radius, seed, new Vector3(0, 0, a * Mathf.Rad2Deg + 90));
                d.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Tint(d, KaakSesame);
            }
            return k;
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
