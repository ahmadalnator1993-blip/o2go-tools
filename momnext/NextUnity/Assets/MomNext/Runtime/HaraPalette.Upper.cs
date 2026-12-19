using MomNext.Core;
using UnityEngine;

namespace MomNext
{
    /// The street's upper level (Core/Upper.cs): runs of parked cars with a plank up onto the first one, washing lines to
    /// hang from, and bunches of balloons. Every shape is built to Upper's numbers, so what the kid stands on is what he sees.
    /// A run of cars is one view with MaxCars cars in it; HaraGame shows as many as the hazard's Length holds.
    public sealed partial class HaraPalette
    {
        public const int MaxCars = 6;

        // the parked cars' paint: white, a deep red, the taxi's yellow, petrol blue, silver, olive
        static readonly Color[] CarPaint =
        {
            new Color(.93f, .93f, .9f), new Color(.68f, .12f, .14f), new Color(.98f, .78f, .12f),
            new Color(.12f, .36f, .5f), new Color(.7f, .72f, .74f), new Color(.42f, .46f, .28f),
        };
        static readonly Color[] BalloonPaint =
        {
            new Color(.95f, .2f, .3f), new Color(.2f, .7f, .95f), new Color(1f, .8f, .15f), new Color(.45f, .85f, .35f), new Color(.85f, .35f, .9f),
        };

        MaterialPropertyBlock _paint;

        void Coat(GameObject g, Color c)
        {
            _paint ??= new MaterialPropertyBlock();
            _paint.SetColor("_BaseColor", c); _paint.SetColor("_EmissionColor", Color.black);
            g.GetComponent<Renderer>().SetPropertyBlock(_paint);
        }

        Material Paint => Or(PowerBox, Or(Wall, Limestone));

        bool BuildUpper(HazType t, Transform r)
        {
            switch (t)
            {
                case HazType.Car:
                case HazType.Ramp:
                    {
                        var plank = new GameObject("plank").transform; plank.SetParent(r, false);
                        float run = Upper.RampLen, rise = Upper.Bonnet, len = Mathf.Sqrt(run * run + rise * rise);
                        Prim(PrimitiveType.Cube, plank, new Vector3(0, rise / 2 - .04f, -run / 2), new Vector3(1.05f, .08f, len), Or(AmberBox, Wall), new Vector3(-Mathf.Atan2(rise, run) * Mathf.Rad2Deg, 0, 0));
                        for (int i = 1; i <= 4; i++)   // battens across the plank: it reads as something to walk up
                        {
                            float u = i / 5f;
                            Prim(PrimitiveType.Cube, plank, new Vector3(0, rise * (1 - u) + .01f, -run * u), new Vector3(1.08f, .04f, .1f), Or(Wall, Asphalt));
                        }
                        Prim(PrimitiveType.Cube, plank, new Vector3(0, .25f, -.25f), new Vector3(.7f, .5f, .5f), Or(Wall, Asphalt));   // the brick that holds it up
                        plank.gameObject.SetActive(t == HazType.Ramp);
                        for (int i = 0; i < MaxCars; i++)
                        {
                            var car = new GameObject("car" + i).transform; car.SetParent(r, false);
                            car.localPosition = new Vector3(0, 0, i * Upper.CarPeriod);
                            Car(car, i);
                        }
                        Ground(r, 2.2f);
                        return true;
                    }
                case HazType.Line:
                    {
                        var pole0 = new GameObject("pole0").transform; pole0.SetParent(r, false);
                        var pole1 = new GameObject("pole1").transform; pole1.SetParent(r, false);
                        foreach (var p in new[] { pole0, pole1 })
                        {   // a post on the pavement side with an arm out over the lane
                            Prim(PrimitiveType.Cylinder, p, new Vector3(1.05f, (Upper.LineHeight + .25f) / 2, 0), new Vector3(.09f, (Upper.LineHeight + .25f) / 2, .09f), Or(Wall, Limestone));
                            Prim(PrimitiveType.Cube, p, new Vector3(.55f, Upper.LineHeight + .2f, 0), new Vector3(1.1f, .07f, .07f), Or(Wall, Limestone));
                        }
                        var rope = new GameObject("rope").transform; rope.SetParent(r, false);
                        Prim(PrimitiveType.Cylinder, rope, new Vector3(0, 0, .5f), new Vector3(.035f, .5f, .035f), Or(Limestone, Wall), new Vector3(90, 0, 0));
                        rope.localPosition = new Vector3(0, Upper.LineHeight + .05f, 0);
                        // small things pegged on the line, high enough that the hanging kid's hands go between them
                        var pegs = new GameObject("pegs").transform; pegs.SetParent(r, false);
                        for (int i = 0; i < 8; i++)
                        {
                            var c = Prim(PrimitiveType.Cube, pegs, new Vector3(0, Upper.LineHeight - .12f, 1.2f + i * 1.7f), new Vector3(.04f, .26f, .38f), Paint);
                            Coat(c, BalloonPaint[i % BalloonPaint.Length] * .9f + new Color(.1f, .1f, .1f));
                        }
                        // the cue on the street: two chevrons pointing up (jump to grab it)
                        for (int k = 0; k < 2; k++)
                            Prim(PrimitiveType.Cube, r, new Vector3(k == 0 ? -.22f : .22f, .04f, -1.2f), new Vector3(.55f, .04f, .12f), Pickup, new Vector3(0, k == 0 ? -35 : 35, 0));
                        return true;
                    }
                case HazType.Spring:
                    SpringPad(r);
                    return true;
                case HazType.Minibus:   // runner study v3: the oncoming minibus (HaraPalette.Minibus.cs)
                    Minibus(r);
                    return true;
                case HazType.RoofThing: // a dish, a water tank or a sign on a bus roof (HaraPalette.Minibus.cs)
                    RoofThing(r);
                    return true;
                case HazType.Balloon:
                    Balloons(r, 1f);
                    Ground(r, 1.2f);
                    return true;
            }
            return false;
        }

        /// A bunch of five balloons tied to a weight; the kid's own bunch (HaraGame) is the same shape held over his hands.
        public void Balloons(Transform r, float scale)
        {
            var bunch = new GameObject("bunch").transform; bunch.SetParent(r, false);
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 2 / 5;
                var pos = new Vector3(Mathf.Cos(a) * .32f, 2.75f + (i % 2) * .3f, Mathf.Sin(a) * .32f) * 1f;
                var b = Prim(PrimitiveType.Sphere, bunch, pos * scale, new Vector3(.52f, .62f, .52f) * scale, Paint);
                Coat(b, BalloonPaint[i]);
                var mid = (pos + new Vector3(0, 1.35f, 0)) / 2;
                float len = (pos - new Vector3(0, 1.35f, 0)).magnitude;
                var s = Prim(PrimitiveType.Cylinder, bunch, mid * scale, new Vector3(.012f, len / 2, .012f) * scale, Or(Limestone, Wall));
                s.transform.localRotation = Quaternion.FromToRotation(Vector3.up, pos - new Vector3(0, 1.35f, 0));
            }
            if (scale >= 1) Prim(PrimitiveType.Cube, bunch, new Vector3(0, .12f, 0), new Vector3(.3f, .24f, .3f), Or(Wall, Asphalt)).name = "weight";
        }

        /// One parked car to Upper.CarProfile's shape: bonnet, windscreen, roof, rear window, boot. Front bumper at z = 0.
        void Car(Transform car, int i)
        {
            var paint = CarPaint[(i * 7 + 3) % CarPaint.Length];
            float L = Upper.CarLength, B = Upper.Bonnet, T = Upper.CarTop, K = Upper.Boot;
            Coat(Named(Prim(PrimitiveType.Cube, car, new Vector3(0, (B + .18f) / 2, L / 2), new Vector3(1.7f, B - .18f, L), Paint), "paint"), paint);           // body
            Coat(Named(Prim(PrimitiveType.Cube, car, new Vector3(0, (B + K) / 2, (3.6f + L) / 2), new Vector3(1.66f, K - B + .01f, L - 3.6f), Paint), "paint"), paint);   // boot
            Coat(Named(Prim(PrimitiveType.Cube, car, new Vector3(0, (B + T) / 2, 2.4f), new Vector3(1.5f, T - B, 1.7f), Paint), "paint"), paint);             // cabin
            Slope(car, 1.05f, B, 1.55f, T, Or(Glass, Wall));     // windscreen
            Slope(car, 3.25f, T, 3.6f, K, Or(Glass, Wall));      // rear window
            foreach (var x in new[] { -.76f, .76f }) Prim(PrimitiveType.Cube, car, new Vector3(x, (B + T) / 2 + .02f, 2.4f), new Vector3(.02f, (T - B) * .7f, 1.55f), Or(Glass, Wall));
            foreach (var x in new[] { -.82f, .82f })
                foreach (var z in new[] { .85f, 3.55f })
                    Prim(PrimitiveType.Cylinder, car, new Vector3(x, .3f, z), new Vector3(.6f, .1f, .6f), Or(Asphalt, Wall), new Vector3(0, 0, 90));
            foreach (var x in new[] { -.55f, .55f }) Prim(PrimitiveType.Cube, car, new Vector3(x, .62f, -.01f), new Vector3(.32f, .12f, .04f), Or(Pickup, Glass));   // headlights
            Prim(PrimitiveType.Cube, car, new Vector3(0, .32f, -.03f), new Vector3(1.72f, .14f, .06f), Or(Asphalt, Wall));   // bumper
            if (paint == CarPaint[2]) Prim(PrimitiveType.Cube, car, new Vector3(0, T + .08f, 2.4f), new Vector3(.5f, .16f, .22f), Or(AmberBox, Pickup));   // the taxi's roof sign
        }

        static void Slope(Transform car, float z0, float y0, float z1, float y1, Material m)
        {
            float dz = z1 - z0, dy = y1 - y0, len = Mathf.Sqrt(dz * dz + dy * dy);
            Prim(PrimitiveType.Cube, car, new Vector3(0, (y0 + y1) / 2 - .02f, (z0 + z1) / 2), new Vector3(1.46f, .05f, len), m, new Vector3(-Mathf.Atan2(dy, dz) * Mathf.Rad2Deg, 0, 0));
        }
    }
}
