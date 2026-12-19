using MomNext.Core;
using UnityEngine;

namespace MomNext
{
    /// The live street's views (Core/EndlessDirector.Live.cs, round v4): a house door that creaks open with a neighbour stepping
    /// out, the vegetable seller with his cart and his arrow, a boy's ball, a neighbour washing her doorstep, the two-way stall,
    /// a shop shutter, a parking barrier, a car crossing two lanes, the narrow alley's walls, the rolling gas cylinder, the taxi
    /// with its door and the slowing handcart, and the secret alley's glowing gap. Each is built to the box its answer needs
    /// (a wall to change lane round, something low to jump, something at head height to duck), so the look never changes the
    /// rule. Built for the right-hand side of the street; HaraGame.Live.cs mirrors the "side" part for the left.
    public sealed partial class HaraPalette
    {
        static readonly Color[] LiveCarPaint = { new Color(.85f, .12f, .12f), new Color(.92f, .92f, .9f), new Color(.15f, .3f, .6f), new Color(.3f, .32f, .35f) };

        GameObject BuildLive(HazType t, string prop)
        {
            var root = new GameObject(); var r = root.transform;
            switch (prop)
            {
                case "live_none": return root;   // the second lane of a crossing car: the first one draws the car across both
                case "live_door": LiveDoor(r); break;
                case "live_seller": LiveSeller(r); break;
                case "live_ball": LiveBall(r); break;
                case "live_wash": LiveWash(r); break;
                case "live_twoway": LiveStall(r); break;
                case "live_shutter": LiveShutter(r); break;
                case "live_barrier": LiveBarrier(r); break;
                case "live_car": LiveCar(r); break;
                case "live_carin": LiveCarIn(r); break;
                case "live_alley": LiveAlley(r); return root;   // a house wall: no outline, no shadow
                case "live_roll": LiveCylinder(r); break;
                case "live_taxi": LiveTaxi(r); break;
                case "live_slowcart": LiveHandcart(r); break;
                default: Destroy(root); return null;
            }
            AddGlow(t, r);
            return root;
        }

        Transform Part(string name, Transform parent, Vector3 pos = default)
        {
            var g = new GameObject(name).transform; g.SetParent(parent, false); g.localPosition = pos; return g;
        }

        /// A house door at the lane's outside edge, hinged on the house wall: closed it lies along the wall; open it swings out
        /// across the lane, and a neighbour steps out of it.
        void LiveDoor(Transform r)
        {
            var side = Part("side", r);
            Prim(PrimitiveType.Cube, side, new Vector3(1.25f, 1.6f, 0), new Vector3(.3f, 3.2f, 2.6f), Or(Limestone, Wall));        // the house wall
            Prim(PrimitiveType.Cube, side, new Vector3(1.09f, 1.15f, 0), new Vector3(.04f, 2.3f, 1.45f), Or(Void, Asphalt));       // the dark doorway
            Prim(PrimitiveType.Cube, side, new Vector3(1.1f, 2.38f, 0), new Vector3(.1f, .16f, 1.7f), Or(Awning, Wall));            // its lintel
            var hinge = Part("hinge", side, new Vector3(1.05f, 0, -.7f));
            var panel = Prim(PrimitiveType.Cube, hinge, new Vector3(0, 1.12f, .68f), new Vector3(.08f, 2.2f, 1.36f), Or(Door, Wall));
            Tint(panel, new Color(.2f, .45f, .55f));
            Prim(PrimitiveType.Sphere, hinge, new Vector3(-.07f, 1.1f, 1.18f), Vector3.one * .1f, Or(AmberBox, Pickup));       // the knob
            var who = Part("person", side);
            Person("guest_woman1", who, Vector3.zero, new Color(.85f, .3f, .45f), "Idle");
            Ground(r, 2.4f);
        }

        /// The vegetable seller pushing his cart up the street, with the arrow that shows which way he will steer.
        void LiveSeller(Transform r)
        {
            var body = Part("body", r);
            if (HeroModels.Has("prop_veg_cart")) { var c = BuildProp(HazType.Wall, "prop_veg_cart"); if (c) { c.transform.SetParent(body, false); c.name = "cart"; } }
            else
            {
                Prim(PrimitiveType.Cube, body, new Vector3(0, .85f, 0), new Vector3(1.5f, .55f, 1.3f), Or(Wall, Awning));
                for (int i = 0; i < 6; i++)
                    Tint(Prim(PrimitiveType.Sphere, body, new Vector3(-.5f + .2f * i, 1.2f, -.3f + .12f * (i % 3)), Vector3.one * .26f, Or(Melon, Pickup)),
                         i % 2 == 0 ? new Color(.9f, .25f, .2f) : new Color(.35f, .7f, .25f));
                foreach (var x in new[] { -.7f, .7f }) Prim(PrimitiveType.Cylinder, body, new Vector3(x, .3f, 0), new Vector3(.6f, .06f, .6f), Or(Asphalt, Wall), new Vector3(0, 0, 90));
                Prim(PrimitiveType.Cube, body, new Vector3(0, 1.75f, 0), new Vector3(1.7f, .08f, 1.5f), Or(Awning, Festive));
            }
            Person("guest_man1", body, new Vector3(0, 0, .95f), new Color(.25f, .45f, .8f), "Walk");
            var arrow = Part("arrow", r, new Vector3(0, .05f, -2.6f));
            for (int k = 0; k < 3; k++)
            {   // chevrons pointing right (scaled -1 for left)
                Prim(PrimitiveType.Cube, arrow, new Vector3(-.5f + k * .45f, 0, .16f), new Vector3(.5f, .04f, .12f), Or(Warning, AmberBox), new Vector3(0, 40, 0));
                Prim(PrimitiveType.Cube, arrow, new Vector3(-.5f + k * .45f, 0, -.16f), new Vector3(.5f, .04f, .12f), Or(Warning, AmberBox), new Vector3(0, -40, 0));
            }
            arrow.gameObject.SetActive(false);
            Ground(body, 2.6f);
        }

        /// A big street football (jump it) and the boy who kicked it, on the pavement.
        void LiveBall(Transform r)
        {
            var ball = Part("ball", r, new Vector3(0, .32f, 0));
            Prim(PrimitiveType.Sphere, ball, Vector3.zero, Vector3.one * .64f, Or(Limestone, Glass));
            for (int i = 0; i < 4; i++)
                Prim(PrimitiveType.Sphere, ball, Quaternion.Euler(i * 50, i * 90, 0) * new Vector3(0, 0, .28f), Vector3.one * .18f, Or(Asphalt, Wall));
            var boy = Part("boy", r);
            var kid = Person("street_kid", boy, Vector3.zero, new Color(.95f, .65f, .15f), "Idle");
            if (kid) kid.transform.localScale = Vector3.one * .72f;
            Ground(ball, 1.0f);
        }

        /// A neighbour washing her doorstep: the soapy water spreads into the lane (jump it, or slip).
        void LiveWash(Transform r)
        {
            var water = Part("water", r, new Vector3(0, .02f, 0));
            var w = Prim(PrimitiveType.Cylinder, water, Vector3.zero, new Vector3(1.7f, .01f, 2.4f), Or(Glass, Pickup));
            Tint(w, new Color(.7f, .88f, 1f));
            for (int i = 0; i < 7; i++)   // the suds
                Prim(PrimitiveType.Sphere, water, new Vector3(-.6f + .2f * i, .05f, -.8f + .27f * ((i * 5) % 7)), Vector3.one * .16f, Or(Limestone, Glass));
            var side = Part("side", r);
            Prim(PrimitiveType.Cube, side, new Vector3(1.35f, .12f, 0), new Vector3(.6f, .24f, 1.8f), Or(Limestone, Wall));        // her step
            var who = Part("person", side, new Vector3(1.4f, .24f, .3f));
            Person("guest_woman1", who, Vector3.zero, new Color(.6f, .35f, .75f), "Idle");
            var bucket = Prim(PrimitiveType.Cylinder, side, new Vector3(1.05f, .44f, -.4f), new Vector3(.34f, .2f, .34f), Or(Uniform, Awning));
            Tint(bucket, new Color(.25f, .6f, .9f));
        }

        /// A market stall: duck under its table, or jump up onto it where its coins are (Core: EndlessDirector.TwoWayTop).
        void LiveStall(Transform r)
        {
            var top = Prim(PrimitiveType.Cube, r, new Vector3(0, EndlessDirector.TwoWayTop - .05f, 0), new Vector3(1.7f, .1f, 1.2f), Or(Wall, Awning));
            Tint(top, new Color(.62f, .42f, .25f));
            foreach (var x in new[] { -.78f, .78f })
                foreach (var z in new[] { -.52f, .52f })
                    Prim(PrimitiveType.Cylinder, r, new Vector3(x, (EndlessDirector.TwoWayTop - .1f) / 2, z), new Vector3(.07f, (EndlessDirector.TwoWayTop - .1f) / 2, .07f), Or(Wall, Asphalt));
            for (int i = 0; i < 5; i++)   // its fruit at the back edge
                Tint(Prim(PrimitiveType.Sphere, r, new Vector3(-.6f + .3f * i, EndlessDirector.TwoWayTop + .1f, .45f), Vector3.one * .22f, Or(Melon, Pickup)),
                     i % 2 == 0 ? new Color(.95f, .6f, .15f) : new Color(.9f, .2f, .25f));
            foreach (var x in new[] { -.9f, .9f }) Prim(PrimitiveType.Cylinder, r, new Vector3(x, 1.25f, .6f), new Vector3(.05f, 1.25f, .05f), Or(Wall, Limestone));
            var aw = Prim(PrimitiveType.Cube, r, new Vector3(0, 2.5f, .2f), new Vector3(1.9f, .08f, 1.5f), Or(Festive, Awning), new Vector3(-8, 0, 0));
            Tint(aw, new Color(.95f, .35f, .3f));
            for (int k = 0; k < 2; k++)   // the cue: an up arrow on the table, a down one under it
                Prim(PrimitiveType.Cube, r, new Vector3(k == 0 ? -.2f : .2f, EndlessDirector.TwoWayTop + .01f, -.35f), new Vector3(.42f, .02f, .1f), Pickup, new Vector3(0, k == 0 ? -40 : 40, 0));
            Ground(r, 2.2f);
        }

        /// A shop's metal shutter in an archway over the lane: it rolls down to head height (duck).
        void LiveShutter(Transform r)
        {
            foreach (var x in new[] { -1.0f, 1.0f }) Prim(PrimitiveType.Cube, r, new Vector3(x, 1.45f, 0), new Vector3(.18f, 2.9f, .3f), Or(Limestone, Wall));
            Prim(PrimitiveType.Cube, r, new Vector3(0, 2.95f, 0), new Vector3(2.2f, .3f, .35f), Or(Limestone, Wall));
            var panel = Part("panel", r, new Vector3(0, 2.6f + .85f, 0));
            Prim(PrimitiveType.Cube, panel, Vector3.zero, new Vector3(1.86f, 1.7f, .05f), Or(Wall, Asphalt));
            for (int i = 0; i < 7; i++) Prim(PrimitiveType.Cube, panel, new Vector3(0, -.75f + .25f * i, -.03f), new Vector3(1.86f, .04f, .02f), Or(Asphalt, Wall));
            Prim(PrimitiveType.Cube, panel, new Vector3(0, -.84f, -.04f), new Vector3(1.86f, .08f, .03f), AmberBox);   // the striped bottom edge
        }

        /// A striped parking barrier on its post: it bobs up and down, then comes down at head height (duck).
        void LiveBarrier(Transform r)
        {
            Prim(PrimitiveType.Cube, r, new Vector3(-1.1f, .6f, 0), new Vector3(.24f, 1.2f, .24f), Or(Wall, Limestone));
            var arm = Part("arm", r, new Vector3(-1.05f, 1.12f, 0));
            for (int i = 0; i < 6; i++)
            {
                var seg = Prim(PrimitiveType.Cube, arm, new Vector3(.2f + .35f * i, 0, 0), new Vector3(.35f, .12f, .12f), i % 2 == 0 ? Or(Warning, AmberBox) : Or(Limestone, Glass));
                if (i % 2 == 0) Tint(seg, new Color(.9f, .15f, .15f));
            }
            Ground(r, 1.6f);
        }

        /// A car nosing out of a side street across two lanes: built with its nose to the left, the "car" part sits between them.
        void LiveCar(Transform r)
        {
            var car = Part("car", r);
            var paint = LiveCarPaint[Random.Range(0, LiveCarPaint.Length)];
            Coat(Named(Prim(PrimitiveType.Cube, car, new Vector3(0, .58f, 0), new Vector3(4.0f, .72f, 1.75f), Paint), "paint"), paint);
            Coat(Named(Prim(PrimitiveType.Cube, car, new Vector3(.2f, 1.2f, 0), new Vector3(2.1f, .58f, 1.6f), Paint), "paint"), paint * .85f);
            foreach (var z in new[] { -.81f, .81f }) Prim(PrimitiveType.Cube, car, new Vector3(.2f, 1.22f, z), new Vector3(1.8f, .42f, .02f), Or(Glass, Wall));
            Prim(PrimitiveType.Cube, car, new Vector3(-.88f, 1.2f, 0), new Vector3(.02f, .45f, 1.45f), Or(Glass, Wall), new Vector3(0, 0, -25));
            foreach (var x in new[] { -1.35f, 1.35f })
                foreach (var z in new[] { -.82f, .82f })
                    Prim(PrimitiveType.Cylinder, car, new Vector3(x, .32f, z), new Vector3(.62f, .12f, .62f), Or(Asphalt, Wall), new Vector3(90, 0, 0));
            var lights = Part("lights", car);
            foreach (var z in new[] { -.6f, .6f }) Prim(PrimitiveType.Cube, lights, new Vector3(-2.01f, .7f, z), new Vector3(.04f, .16f, .3f), Or(Pickup, Glass));
            Ground(car, 4.4f);
        }

        /// A car turning in from a side street: built along the lane (nose toward the kid), HaraGame.Live.cs turns it in.
        void LiveCarIn(Transform r)
        {
            var car = Part("car", r);
            var paint = LiveCarPaint[Random.Range(0, LiveCarPaint.Length)];
            Coat(Named(Prim(PrimitiveType.Cube, car, new Vector3(0, .58f, 0), new Vector3(1.75f, .72f, 4.0f), Paint), "paint"), paint);
            Coat(Named(Prim(PrimitiveType.Cube, car, new Vector3(0, 1.2f, .2f), new Vector3(1.6f, .58f, 2.1f), Paint), "paint"), paint * .85f);
            Prim(PrimitiveType.Cube, car, new Vector3(0, 1.2f, -.88f), new Vector3(1.45f, .45f, .02f), Or(Glass, Wall), new Vector3(25, 0, 0));
            foreach (var x in new[] { -.82f, .82f })
                foreach (var z in new[] { -1.35f, 1.35f })
                    Prim(PrimitiveType.Cylinder, car, new Vector3(x, .32f, z), new Vector3(.62f, .12f, .62f), Or(Asphalt, Wall), new Vector3(0, 0, 90));
            var lights = Part("lights", car);
            foreach (var x in new[] { -.6f, .6f }) Prim(PrimitiveType.Cube, lights, new Vector3(x, .7f, -2.01f), new Vector3(.3f, .16f, .04f), Or(Pickup, Glass));
            Ground(car, 4.4f);
        }

        /// One stretch of a narrow alley's house wall: HaraGame.Live.cs stretches the "wall" along the street to the next row.
        void LiveAlley(Transform r)
        {
            var wall = Part("wall", r);
            Prim(PrimitiveType.Cube, wall, new Vector3(0, 2.3f, 0), new Vector3(1.9f, 4.6f, 1f), Or(Limestone, Wall));
            Prim(PrimitiveType.Cube, wall, new Vector3(0, 4.65f, 0), new Vector3(2.0f, .12f, 1f), Or(Awning, Wall));
            Prim(PrimitiveType.Cube, wall, new Vector3(0, .25f, 0), new Vector3(1.94f, .5f, 1f), Or(Wall, Asphalt));   // the plinth
        }

        /// A big gas cylinder lying on its side (it rolls across the lanes into this one: change lane).
        void LiveCylinder(Transform r)
        {
            var cyl = Part("cyl", r, new Vector3(0, .5f, 0));
            var body = Prim(PrimitiveType.Cylinder, cyl, Vector3.zero, new Vector3(1.0f, .7f, 1.0f), Or(Uniform, Awning), new Vector3(90, 0, 0));
            Tint(body, new Color(.25f, .45f, .75f));
            foreach (var z in new[] { -.45f, .45f }) Prim(PrimitiveType.Cylinder, cyl, new Vector3(0, 0, z), new Vector3(1.04f, .04f, 1.04f), AmberBox, new Vector3(90, 0, 0));
            Prim(PrimitiveType.Cylinder, cyl, new Vector3(0, 0, -.74f), new Vector3(.22f, .06f, .22f), Or(Wall, Asphalt), new Vector3(90, 0, 0));   // its valve
            Ground(r, 1.6f);
        }

        /// A parked taxi in the lane whose door swings out (its hazard lights blink first).
        void LiveTaxi(Transform r)
        {
            var side = Part("side", r);
            Coat(Named(Prim(PrimitiveType.Cube, side, new Vector3(0, .58f, 0), new Vector3(1.7f, .72f, 4.2f), Paint), "paint"), new Color(.98f, .8f, .12f));
            Coat(Named(Prim(PrimitiveType.Cube, side, new Vector3(0, 1.2f, .1f), new Vector3(1.55f, .55f, 2.1f), Paint), "paint"), new Color(.95f, .76f, .1f));
            Prim(PrimitiveType.Cube, side, new Vector3(0, 1.22f, -.97f), new Vector3(1.4f, .42f, .02f), Or(Glass, Wall), new Vector3(25, 0, 0));
            Prim(PrimitiveType.Cube, side, new Vector3(0, 1.56f, .1f), new Vector3(.6f, .16f, .3f), Or(Limestone, Glass));   // the roof sign
            foreach (var x in new[] { -.82f, .82f })
                foreach (var z in new[] { -1.35f, 1.35f })
                    Prim(PrimitiveType.Cylinder, side, new Vector3(x, .32f, z), new Vector3(.62f, .12f, .62f), Or(Asphalt, Wall), new Vector3(0, 0, 90));
            var hinge = Part("door", side, new Vector3(.86f, 0, -.35f));
            Coat(Named(Prim(PrimitiveType.Cube, hinge, new Vector3(0, .85f, .55f), new Vector3(.06f, .9f, 1.1f), Paint), "paint"), new Color(.98f, .8f, .12f));
            var blink = Part("blink", side);
            foreach (var x in new[] { -.75f, .75f })
                foreach (var z in new[] { -2.11f, 2.11f }) Prim(PrimitiveType.Cube, blink, new Vector3(x, .72f, z), new Vector3(.22f, .12f, .04f), AmberBox);
            Ground(side, 4.6f);
        }

        /// A handcart of crates pushed up the lane ahead of the kid; it slows down and stops (change lane).
        void LiveHandcart(Transform r)
        {
            Prim(PrimitiveType.Cube, r, new Vector3(0, .6f, 0), new Vector3(1.4f, .12f, 1.7f), Or(Wall, Awning));
            for (int i = 0; i < 2; i++)
                Tint(Named(Prim(PrimitiveType.Cube, r, new Vector3(i == 0 ? -.3f : .32f, 1.0f + .1f * i, -.2f + .4f * i), new Vector3(.6f, .7f + .2f * i, .6f), Or(AmberBox, Wall)), "cargo"), new Color(.75f, .55f, .3f));
            foreach (var x in new[] { -.72f, .72f })
            {
                var wheel = Prim(PrimitiveType.Cylinder, r, new Vector3(x, .35f, .2f), new Vector3(.7f, .05f, .7f), Or(Asphalt, Wall), new Vector3(0, 0, 90));
                wheel.name = "wheel";
            }
            foreach (var x in new[] { -.5f, .5f }) Prim(PrimitiveType.Cube, r, new Vector3(x, .85f, 1.15f), new Vector3(.06f, .06f, .9f), Or(Wall, Limestone), new Vector3(-20, 0, 0));
            var who = Person("guest_man1", r, new Vector3(0, 0, 1.7f), new Color(.45f, .35f, .25f), "Walk");
            if (who) who.transform.localRotation = Quaternion.identity;   // pushing it away from the kid
            Ground(r, 2.4f);
        }

        /// The secret side alley's gap between two houses: a dark way through, a glowing frame and arrows on the street toward
        /// it. Built for the right-hand side; HaraGame.Live.cs flips it for the left. One view, reused for each secret alley.
        public GameObject LiveSecret()
        {
            var root = new GameObject("liveSecret"); var r = root.transform;
            var side = Part("side", r);
            Prim(PrimitiveType.Cube, side, new Vector3(1.3f, 1.5f, 0), new Vector3(.2f, 3.0f, 1.6f), Or(Void, Asphalt));
            var frame = Part("frame", side);
            var glow = Or(Glow, Pickup);
            Prim(PrimitiveType.Cube, frame, new Vector3(1.2f, 3.05f, 0), new Vector3(.12f, .12f, 1.8f), glow);
            foreach (var z in new[] { -.88f, .88f }) Prim(PrimitiveType.Cube, frame, new Vector3(1.2f, 1.5f, z), new Vector3(.12f, 3.0f, .12f), glow);
            var arrows = Part("arrows", side, new Vector3(0, .05f, -2.5f));
            for (int k = 0; k < 3; k++)
            {
                Prim(PrimitiveType.Cube, arrows, new Vector3(-.4f + k * .45f, 0, .16f), new Vector3(.5f, .04f, .12f), Pickup, new Vector3(0, 40, 0));
                Prim(PrimitiveType.Cube, arrows, new Vector3(-.4f + k * .45f, 0, -.16f), new Vector3(.5f, .04f, .12f), Pickup, new Vector3(0, -40, 0));
            }
            foreach (var rr in root.GetComponentsInChildren<Renderer>(true)) rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            root.SetActive(false);
            return root;
        }
    }
}
