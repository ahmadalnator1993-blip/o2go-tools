using MomNext.Core;
using UnityEngine;

namespace MomNext
{
    /// Runner study v3 (a): the oncoming minibus (Core HazType.Minibus) and the things standing on the bus roofs (HazType.RoofThing),
    /// built from primitives like the parked city bus (HaraPalette.Bus.cs). The minibus is short, boxy and white with an
    /// orange band and a loaded roof rack, its headlights on and its wheels turning, so it never reads as the tall parked bus
    /// you can climb; HaraGame.Upper.cs drives it at the kid. The roof things are a satellite dish, a black water tank and a
    /// roof sign; HaraGame.Upper.cs lifts the view to the roof and shows the one its tag names.
    public sealed partial class HaraPalette
    {
        static readonly Color MinibusWhite = new Color(.95f, .95f, .93f), MinibusBand = new Color(.96f, .5f, .1f), Lamp = new Color(1f, .93f, .6f);

        MaterialPropertyBlock _glowPaint;

        /// A primitive with its own colour that also glows (the minibus's headlights).
        void Glowing(GameObject g, Color c)
        {
            _glowPaint ??= new MaterialPropertyBlock();
            _glowPaint.SetColor("_BaseColor", c); _glowPaint.SetColor("_EmissionColor", c * 2.2f);
            g.GetComponent<Renderer>().SetPropertyBlock(_glowPaint);
        }

        /// The minibus: front bumper at z = 0 facing the kid, body Core's MinibusLength long.
        void Minibus(Transform r)
        {
            float L = EndlessPlanner.MinibusLength, W = 1.78f, H = 2.25f;
            var body = new GameObject("body").transform; body.SetParent(r, false);
            Coat(Named(Prim(PrimitiveType.Cube, body, new Vector3(0, H / 2 + .2f, L / 2 + .35f), new Vector3(W, H - .4f, L - .7f), Paint), "paint"), MinibusWhite);   // the box
            Coat(Named(Prim(PrimitiveType.Cube, body, new Vector3(0, .95f, .45f), new Vector3(W, 1.1f, .9f), Paint), "paint"), MinibusWhite);                       // the short bonnet
            Coat(Named(Prim(PrimitiveType.Cube, body, new Vector3(0, 1.05f, L / 2), new Vector3(W + .02f, .22f, L), Paint), "band"), MinibusBand);                  // the orange band
            Prim(PrimitiveType.Cube, body, new Vector3(0, 1.75f, .92f), new Vector3(W - .14f, .75f, .04f), Or(Glass, Wall), new Vector3(-18, 0, 0)); // sloped windscreen
            foreach (var x in new[] { -W / 2 - .01f, W / 2 + .01f })
                for (int w = 0; w < 3; w++)   // side windows
                    Prim(PrimitiveType.Cube, body, new Vector3(x, 1.75f, 1.9f + w * 1.4f), new Vector3(.02f, .55f, 1.1f), Or(Glass, Wall));
            Prim(PrimitiveType.Cube, body, new Vector3(W / 2 + .02f, 1.3f, 2.4f), new Vector3(.02f, 1.5f, .04f), Or(Asphalt, Wall));   // the sliding door's line
            // the roof rack with the passengers' bags tied on
            Prim(PrimitiveType.Cube, body, new Vector3(0, H + .08f, L / 2 + .4f), new Vector3(W - .2f, .05f, L - 1.6f), Or(Wall, Asphalt));
            for (int k = 0; k < 3; k++)
                Coat(Prim(PrimitiveType.Cube, body, new Vector3(k % 2 == 0 ? -.35f : .3f, H + .3f, 1.8f + k * 1.2f), new Vector3(.6f, .38f, .8f), Paint),
                     BalloonPaint[(k * 2 + 1) % BalloonPaint.Length] * .7f + new Color(.15f, .12f, .1f));
            Prim(PrimitiveType.Cube, body, new Vector3(0, .42f, -.04f), new Vector3(W + .05f, .2f, .1f), Or(Asphalt, Wall));   // bumper
            // headlights (on, they flash as it comes) and the grille
            var lights = new GameObject("lights").transform; lights.SetParent(r, false);
            foreach (var x in new[] { -.6f, .6f })
            {
                Glowing(Prim(PrimitiveType.Cylinder, lights, new Vector3(x, .78f, -.04f), new Vector3(.32f, .03f, .32f), Paint, new Vector3(90, 0, 0)), Lamp);
                Glowing(Prim(PrimitiveType.Cube, lights, new Vector3(x, .4f, -2.4f), new Vector3(.7f, .01f, 4.6f), Paint), Lamp * .35f);   // the beams on the street ahead of it
            }
            Prim(PrimitiveType.Cube, body, new Vector3(0, .78f, -.03f), new Vector3(.6f, .2f, .03f), Or(Asphalt, Wall));
            var wheels = new GameObject("wheels").transform; wheels.SetParent(r, false);
            foreach (var x in new[] { -.8f, .8f })
                foreach (var z in new[] { 1.0f, L - 1.2f })
                {
                    var w = new GameObject("w").transform; w.SetParent(wheels, false); w.localPosition = new Vector3(x, .38f, z);
                    Prim(PrimitiveType.Cylinder, w, Vector3.zero, new Vector3(.74f, .12f, .74f), Or(Asphalt, Wall), new Vector3(0, 0, 90));
                    Prim(PrimitiveType.Cube, w, Vector3.zero, new Vector3(.14f, .5f, .08f), Or(Limestone, Wall));   // a hub mark, so the turning shows
                }
            Ground(r, 2.6f);
        }

        /// The roof things: a dish on a short pole, the black water tank on its stand, a shop's roof sign on two legs.
        void RoofThing(Transform r)
        {
            var dish = new GameObject("dish").transform; dish.SetParent(r, false);
            Prim(PrimitiveType.Cylinder, dish, new Vector3(0, .3f, 0), new Vector3(.06f, .3f, .06f), Or(Wall, Limestone));
            Prim(PrimitiveType.Cylinder, dish, new Vector3(0, .62f, -.05f), new Vector3(.95f, .04f, .95f), Or(Limestone, Wall), new Vector3(-62, 0, 0));
            Prim(PrimitiveType.Cube, dish, new Vector3(0, .2f, 0), new Vector3(.7f, .06f, .7f), Or(Wall, Asphalt));
            var tank = new GameObject("tank").transform; tank.SetParent(r, false);
            foreach (var x in new[] { -.35f, .35f }) Prim(PrimitiveType.Cube, tank, new Vector3(x, .12f, 0), new Vector3(.08f, .24f, .9f), Or(Wall, Asphalt));
            Coat(Prim(PrimitiveType.Cylinder, tank, new Vector3(0, .5f, 0), new Vector3(.8f, .32f, .8f), Paint), new Color(.08f, .08f, .09f));
            Prim(PrimitiveType.Cylinder, tank, new Vector3(0, .84f, 0), new Vector3(.3f, .03f, .3f), Or(Wall, Asphalt));
            var sign = new GameObject("sign").transform; sign.SetParent(r, false);
            foreach (var x in new[] { -.6f, .6f }) Prim(PrimitiveType.Cube, sign, new Vector3(x, .3f, 0), new Vector3(.06f, .6f, .06f), Or(Wall, Limestone));
            Coat(Prim(PrimitiveType.Cube, sign, new Vector3(0, .55f, 0), new Vector3(1.5f, .45f, .06f), Paint), new Color(.85f, .15f, .15f));
            Prim(PrimitiveType.Cube, sign, new Vector3(0, .55f, -.04f), new Vector3(1.1f, .14f, .02f), Or(Pickup, Limestone));
            dish.gameObject.SetActive(false); sign.gameObject.SetActive(false);
            // the cue: chevrons on the roof before it (jump)
            for (int k = 0; k < 2; k++)
                Prim(PrimitiveType.Cube, r, new Vector3(k == 0 ? -.22f : .22f, .03f, -1.1f), new Vector3(.5f, .03f, .12f), Pickup, new Vector3(0, k == 0 ? -35 : 35, 0));
        }

        /// The stairs street up onto a bus (Street.Way.Stairs): steps from the street to the bus roof over the ramp's length.
        void BusStairs(Transform r)
        {
            int n = 8; float run = Upper.BusRampLen, rise = Upper.BusTop;
            for (int i = 0; i < n; i++)
            {
                float top = rise * (i + 1) / n, z0 = -run + run * i / n;
                Prim(PrimitiveType.Cube, r, new Vector3(0, top / 2, z0 + run / n / 2), new Vector3(1.3f, top, run / n), Or(Limestone, Wall));
                Prim(PrimitiveType.Cube, r, new Vector3(0, top + .01f, z0 + .12f), new Vector3(1.32f, .03f, .1f), Or(AmberBox, Pickup));   // the nosing on each step
            }
            foreach (var x in new[] { -.66f, .66f })   // the railing
                Prim(PrimitiveType.Cube, r, new Vector3(x, rise / 2 + .55f, -run / 2), new Vector3(.05f, .05f, Mathf.Sqrt(run * run + rise * rise)), Or(Wall, Asphalt), new Vector3(-Mathf.Atan2(rise, run) * Mathf.Rad2Deg, 0, 0));
        }
    }
}
