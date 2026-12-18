using MomNext.Core;
using UnityEngine;

namespace MomNext
{
    /// Views for the chase cast's lane spots (EndlessDirector.Cast.cs): the wedding dabke line, the hiding places, Dad waiting
    /// in his lane, the street kids' football, food, and the kitchen things Mom throws. The cast models come from
    /// Resources/Cast when they are in the build; otherwise palette shapes stand in, so the game always runs.
    public sealed partial class HaraPalette
    {
        static MaterialPropertyBlock _tint;

        public static void Tint(GameObject g, Color c)
        {
            if (g == null) return;
            _tint ??= new MaterialPropertyBlock();
            foreach (var r in g.GetComponentsInChildren<Renderer>(true))
            {
                r.GetPropertyBlock(_tint); _tint.SetColor("_BaseColor", c); r.SetPropertyBlock(_tint);
            }
        }

        static void PlayState(GameObject model, string state)
        {
            if (model == null) return;
            var a = model.GetComponentInChildren<Animator>();
            if (a == null || a.runtimeAnimatorController == null) return;
            var s = a.HasState(0, Animator.StringToHash(state)) ? state : "Idle";
            if (a.HasState(0, Animator.StringToHash(s))) a.Play(s, 0, Random.value);
        }

        /// A cast member standing in a lane view, or a palette figure when the model is not in the build.
        GameObject Person(string id, Transform parent, Vector3 pos, Color fallback, string state)
        {
            var m = HeroModels.Spawn(id, parent, pos, 180);   // facing the runner
            if (m != null) { PlayState(m, state); return m; }
            var h = new GameObject(id).transform; h.SetParent(parent, false); h.localPosition = pos;
            var body = Prim(PrimitiveType.Capsule, h, new Vector3(0, .85f, 0), new Vector3(.55f, .85f, .45f), Or(Festive, Awning));
            Tint(body, fallback);
            Prim(PrimitiveType.Sphere, h, new Vector3(0, 1.85f, 0), Vector3.one * .38f, Or(Limestone, Wall));
            return h.gameObject;
        }

        GameObject GreenSpot(Transform r, float size)
        {
            var spot = Prim(PrimitiveType.Cylinder, r, new Vector3(0, .015f, 0), new Vector3(size, .005f, size), Or(Pickup, Glass));
            spot.name = "spot"; spot.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Tint(spot, new Color(.35f, .9f, .45f));
            return spot;
        }

        bool BuildCast(HazType t, Transform r)
        {
            switch (t)
            {
                case HazType.Dabke:
                    {   // a dabke pair holding hands across the lane on a festive rug, lights strung overhead (change lane)
                        var d = new GameObject("dancers").transform; d.SetParent(r, false);
                        Person("guest_man1", d, new Vector3(-.42f, 0, 0), new Color(.25f, .35f, .75f), "Role");
                        Person("guest_woman1", d, new Vector3(.42f, 0, 0), new Color(.85f, .3f, .45f), "Role");
                        Prim(PrimitiveType.Cube, r, new Vector3(0, .02f, 0), new Vector3(1.7f, .02f, 1.3f), Or(Festive, PlumRug));
                        Prim(PrimitiveType.Cube, r, new Vector3(0, .03f, -.68f), new Vector3(1.7f, .02f, .1f), Or(Warning, AmberBox));
                        Prim(PrimitiveType.Cylinder, r, new Vector3(0, 2.45f, 0), new Vector3(.02f, .9f, .02f), Wall, new Vector3(0, 0, 90));
                        for (int i = -3; i <= 3; i++) Prim(PrimitiveType.Sphere, r, new Vector3(i * .26f, 2.38f - Mathf.Abs(i) * .03f, 0), Vector3.one * .1f, Pickup);
                        return true;
                    }
                case HazType.Hide:
                    {   // a rooftop water tank or a big cardboard box beside a green circle: run into it to hide
                        GreenSpot(r, 1.5f);
                        var tank = new GameObject("tank").transform; tank.SetParent(r, false); tank.localPosition = new Vector3(0, 0, .55f);
                        var body = Prim(PrimitiveType.Cylinder, tank, new Vector3(0, .8f, 0), new Vector3(1.35f, .8f, 1.35f), Or(Glass, Limestone));
                        Tint(body, new Color(.92f, .95f, 1f));
                        foreach (var y in new[] { .35f, 1.25f }) Tint(Prim(PrimitiveType.Cylinder, tank, new Vector3(0, y, 0), new Vector3(1.38f, .03f, 1.38f), Or(Pickup, Wall)), new Color(.2f, .45f, .85f));
                        Prim(PrimitiveType.Cylinder, tank, new Vector3(0, 1.62f, 0), new Vector3(.3f, .04f, .3f), Wall);
                        var box = new GameObject("box").transform; box.SetParent(r, false); box.localPosition = new Vector3(0, 0, .55f);
                        Tint(Prim(PrimitiveType.Cube, box, new Vector3(0, .55f, 0), new Vector3(1.2f, 1.1f, 1f), Or(AmberBox, Wall)), new Color(.72f, .52f, .3f));
                        Tint(Prim(PrimitiveType.Cube, box, new Vector3(-.45f, 1.12f, -.3f), new Vector3(.4f, .03f, .5f), Or(AmberBox, Wall), new Vector3(0, 0, 35)), new Color(.66f, .47f, .27f));
                        Tint(Prim(PrimitiveType.Cube, box, new Vector3(0, .6f, -.505f), new Vector3(1.0f, .06f, .01f), Or(Warning, Wall)), new Color(.5f, .35f, .2f));
                        box.gameObject.SetActive(false);
                        return true;
                    }
                case HazType.Dad:
                    {   // Dad waiting in his lane, arms out; a green circle says "run to him"
                        GreenSpot(r, 1.4f);
                        var d = new GameObject("dad").transform; d.SetParent(r, false);
                        Person("dad", d, Vector3.zero, new Color(.3f, .45f, .7f), "Role");
                        return true;
                    }
                case HazType.Ball:
                    {   // the street kids' football rolling down the lane; meet it and it flies back over your head
                        GreenSpot(r, 1.2f);
                        var ball = new GameObject("ball").transform; ball.SetParent(r, false); ball.localPosition = new Vector3(0, .22f, 0);
                        Prim(PrimitiveType.Sphere, ball, Vector3.zero, Vector3.one * .44f, Limestone);
                        for (int i = 0; i < 4; i++) Prim(PrimitiveType.Sphere, ball, Quaternion.Euler(i * 50, i * 95, 0) * new Vector3(0, 0, .19f), Vector3.one * .12f, Or(Asphalt, Wall));
                        return true;
                    }
                case HazType.Food:
                    {   // one small snack per food id, shown by tag (HaraGame.Cast.cs)
                        var spin = new GameObject("spin").transform; spin.SetParent(r, false); spin.localPosition = new Vector3(0, .85f, 0);
                        foreach (var f in Cast.Foods) FoodShape(f, spin).SetActive(false);
                        if (Shadow != null) Ground(r, .9f);
                        return true;
                    }
            }
            return false;
        }

        GameObject FoodShape(string id, Transform parent)
        {
            var h = new GameObject(id).transform; h.SetParent(parent, false);
            var m = Or(Limestone, Wall);
            switch (id)
            {
                case "kaak": Tint(Prim(PrimitiveType.Cylinder, h, Vector3.zero, new Vector3(.55f, .05f, .55f), m, new Vector3(90, 0, 0)), new Color(.85f, .6f, .3f)); break;
                case "shawarma": Tint(Prim(PrimitiveType.Capsule, h, Vector3.zero, new Vector3(.22f, .3f, .22f), m, new Vector3(0, 0, 70)), new Color(.93f, .85f, .68f)); break;
                case "chips": Tint(Prim(PrimitiveType.Cube, h, Vector3.zero, new Vector3(.38f, .5f, .14f), m), new Color(.95f, .78f, .15f)); Tint(Prim(PrimitiveType.Cube, h, new Vector3(0, .05f, -.075f), new Vector3(.3f, .16f, .01f), m), new Color(.85f, .2f, .2f)); break;
                case "sandwich": Tint(Prim(PrimitiveType.Cube, h, Vector3.zero, new Vector3(.45f, .14f, .3f), m, new Vector3(0, 0, 25)), new Color(.9f, .78f, .55f)); break;
                case "juice": Tint(Prim(PrimitiveType.Cylinder, h, Vector3.zero, new Vector3(.2f, .2f, .2f), m), new Color(1f, .6f, .15f)); break;
                case "bottle": Tint(Prim(PrimitiveType.Cylinder, h, Vector3.zero, new Vector3(.16f, .3f, .16f), m), new Color(.45f, .8f, .4f)); break;
                case "falafel": for (int i = 0; i < 3; i++) Tint(Prim(PrimitiveType.Sphere, h, new Vector3(-.13f + i * .13f, 0, 0), Vector3.one * .15f, m), new Color(.5f, .33f, .15f)); break;
                default: Tint(Prim(PrimitiveType.Cylinder, h, Vector3.zero, new Vector3(.5f, .06f, .5f), m), new Color(.95f, .5f, .15f)); break;   // knafeh
            }
            return h.gameObject;
        }

        /// The things that fly instead of the slipper (child "weapon" of a Throw view): spoon, pot, broom, Teta's sandal.
        public Transform WeaponHolder(GameObject throwView)
        {
            var w = throwView.transform.Find("weapon");
            if (w != null) return w;
            w = new GameObject("weapon").transform; w.SetParent(throwView.transform, false);
            var m = Or(Limestone, Wall);
            var spoon = new GameObject("spoon").transform; spoon.SetParent(w, false);
            Tint(Prim(PrimitiveType.Cylinder, spoon, Vector3.zero, new Vector3(.06f, .35f, .06f), m, new Vector3(90, 0, 0)), new Color(.6f, .42f, .25f));
            Tint(Prim(PrimitiveType.Sphere, spoon, new Vector3(0, 0, .38f), new Vector3(.2f, .06f, .26f), m), new Color(.62f, .44f, .26f));
            var pot = new GameObject("pot").transform; pot.SetParent(w, false);
            Tint(Prim(PrimitiveType.Cylinder, pot, Vector3.zero, new Vector3(.45f, .18f, .45f), m), new Color(.7f, .72f, .75f));
            Tint(Prim(PrimitiveType.Cube, pot, new Vector3(.32f, .05f, 0), new Vector3(.22f, .04f, .06f), m), new Color(.15f, .15f, .15f));
            var broom = new GameObject("broom").transform; broom.SetParent(w, false);
            Tint(Prim(PrimitiveType.Cylinder, broom, Vector3.zero, new Vector3(.05f, .55f, .05f), m, new Vector3(90, 0, 0)), new Color(.55f, .4f, .2f));
            Tint(Prim(PrimitiveType.Cube, broom, new Vector3(0, 0, .6f), new Vector3(.32f, .08f, .22f), m), new Color(.9f, .75f, .35f));
            var sandal = new GameObject("sandal").transform; sandal.SetParent(w, false);
            Tint(Prim(PrimitiveType.Cube, sandal, Vector3.zero, new Vector3(.2f, .04f, .5f), m), new Color(.45f, .28f, .18f));
            Tint(Prim(PrimitiveType.Cube, sandal, new Vector3(0, .05f, .08f), new Vector3(.22f, .06f, .06f), m), new Color(.3f, .18f, .12f));
            var pillow = new GameObject("pillow").transform; pillow.SetParent(w, false);   // the sofa cushion: big, soft and slow
            Tint(Prim(PrimitiveType.Cube, pillow, Vector3.zero, new Vector3(.75f, .22f, .55f), m), new Color(.95f, .55f, .65f));
            Tint(Prim(PrimitiveType.Sphere, pillow, new Vector3(0, .1f, 0), new Vector3(.5f, .14f, .38f), m), new Color(1f, .7f, .78f));
            return w;
        }

        /// Sizes a held prop to `length` metres whatever the bone's own scale (Blender bones are 1, Meshy's Mixamo
        /// skeleton can carry centimetre scales), and lays it along the fingers.
        static void FitInHand(Transform prop, Transform hand, float length)
        {
            foreach (var a in prop.GetComponentsInChildren<Animator>(true)) a.enabled = false;
            prop.localScale = Vector3.one; prop.localPosition = Vector3.zero; prop.localRotation = Quaternion.identity;
            var rs = prop.GetComponentsInChildren<Renderer>(true); if (rs.Length == 0) return;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            float longest = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            var ls = hand.lossyScale; float bone = Mathf.Max(1e-4f, (Mathf.Abs(ls.x) + Mathf.Abs(ls.y) + Mathf.Abs(ls.z)) / 3f);
            if (longest > 1e-4f) prop.localScale = Vector3.one * (length / longest);
            prop.localPosition = new Vector3(0, .08f / bone, .02f / bone);
            prop.localRotation = Quaternion.Euler(0, 0, -90);
        }

        /// What Mom holds in her right hand: the turquoise slipper from the cast (or a palette one), a spoon, a pot or a broom.
        public GameObject HandProp(string what, Transform hand)
        {
            if (what == "slipper")
            {
                var m = HeroModels.Spawn("slipper", hand, Vector3.zero);
                if (m != null) { FitInHand(m.transform, hand, .27f); return m; }
                var s = Prim(PrimitiveType.Capsule, hand, Vector3.zero, new Vector3(.12f, .06f, .26f), Or(Slipper, Pickup), new Vector3(90, 0, 0));
                Tint(s, new Color(.2f, .8f, .78f));
                return s;
            }
            var tmp = new GameObject("tmp"); var holder = WeaponHolder(tmp);
            Transform pick = holder.Find(what);
            GameObject g = null;
            if (pick != null) { pick.SetParent(hand, false); pick.localPosition = Vector3.zero; pick.localScale = Vector3.one * .7f; g = pick.gameObject; }
            Destroy(tmp);
            return g;
        }
    }
}
