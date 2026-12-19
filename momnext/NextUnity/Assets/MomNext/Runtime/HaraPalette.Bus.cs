using MomNext.Core;
using UnityEngine;

namespace MomNext
{
    /// The parked city buses of the parking streets (Core/Upper.cs BusProfile): long, tall, flat-roofed, a ladder ramp up the
    /// back of a lorry onto the first, and a painted walkway on the roofs so the player reads them as somewhere to run
    /// (Ahmad 18 Dec: «وين الباصات، وين السيارات اللي بيطلع فوقها»). Built to Upper's numbers, so what he stands on is what he sees.
    public sealed partial class HaraPalette
    {
        public const int MaxBuses = 4;

        static readonly Color[] BusPaint =
        {
            new Color(.93f, .91f, .84f), new Color(.16f, .52f, .36f), new Color(.92f, .55f, .12f), new Color(.2f, .38f, .66f),
        };

        GameObject BuildBus(HazType t)
        {
            var root = new GameObject(t + "#bus"); var r = root.transform;
            var plank = new GameObject("plank").transform; plank.SetParent(r, false);
            float run = Upper.BusRampLen, rise = Upper.BusTop, len = Mathf.Sqrt(run * run + rise * rise);
            float ang = -Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
            Prim(PrimitiveType.Cube, plank, new Vector3(0, rise / 2 - .05f, -run / 2), new Vector3(1.2f, .1f, len), Or(AmberBox, Wall), new Vector3(ang, 0, 0));
            for (int i = 1; i <= 9; i++)
            {   // rungs across the ramp
                float u = i / 10f;
                Prim(PrimitiveType.Cube, plank, new Vector3(0, rise * (1 - u) + .02f, -run * u), new Vector3(1.24f, .05f, .1f), Or(Wall, Asphalt));
            }
            foreach (var x in new[] { -.62f, .62f })   // side rails
                Prim(PrimitiveType.Cube, plank, new Vector3(x, rise / 2 + .1f, -run / 2), new Vector3(.06f, .06f, len), Or(Wall, Limestone), new Vector3(ang, 0, 0));
            for (int k = 0; k < 2; k++)   // the cue: chevrons pointing up the ramp
                Prim(PrimitiveType.Cube, plank, new Vector3(k == 0 ? -.24f : .24f, .06f, -run - .6f), new Vector3(.6f, .04f, .14f), Pickup, new Vector3(0, k == 0 ? -35 : 35, 0));
            plank.gameObject.SetActive(t == HazType.Ramp);
            // runner study v3: a stairs street up onto the bus instead of the ladder (HaraGame.Upper.cs shows one or the other)
            var stairs = new GameObject("stairs").transform; stairs.SetParent(r, false);
            BusStairs(stairs);
            stairs.gameObject.SetActive(false);
            for (int i = 0; i < MaxBuses; i++)
            {
                var bus = new GameObject("bus" + i).transform; bus.SetParent(r, false);
                bus.localPosition = new Vector3(0, 0, i * Upper.BusPeriod);
                Bus(bus, i);
            }
            Ground(r, 2.6f);
            return root;
        }

        /// One bus to BusProfile's shape: a box BusLength long with its roof at BusTop. Front bumper at z = 0.
        void Bus(Transform bus, int i)
        {
            var paint = BusPaint[(i * 3 + 1) % BusPaint.Length];
            float L = Upper.BusLength, T = Upper.BusTop, W = 1.9f;
            Coat(Named(Prim(PrimitiveType.Cube, bus, new Vector3(0, (T + .32f) / 2, L / 2), new Vector3(W, T - .32f, L), Paint), "paint"), paint);           // body
            Coat(Named(Prim(PrimitiveType.Cube, bus, new Vector3(0, .9f, L / 2), new Vector3(W + .02f, .14f, L), Paint), "stripe"), paint * .7f);          // stripe
            Prim(PrimitiveType.Cube, bus, new Vector3(0, T - .01f, L / 2), new Vector3(W - .1f, .04f, L - .2f), Or(Wall, Asphalt));     // roof
            for (int k = 0; k < 7; k++)   // the painted walkway arrows on the roof
                Prim(PrimitiveType.Cube, bus, new Vector3(0, T + .02f, .9f + k * 1.5f), new Vector3(.5f, .02f, .12f), Pickup, new Vector3(0, 0, 0));
            Prim(PrimitiveType.Cube, bus, new Vector3(0, 1.55f, -.02f), new Vector3(W - .2f, .8f, .04f), Or(Glass, Wall));               // windscreen
            Coat(Prim(PrimitiveType.Cube, bus, new Vector3(0, T - .2f, -.03f), new Vector3(1.2f, .22f, .04f), Paint), new Color(.1f, .1f, .1f));   // route sign
            Prim(PrimitiveType.Cube, bus, new Vector3(0, T - .2f, -.05f), new Vector3(.9f, .12f, .02f), Or(Pickup, AmberBox));
            foreach (var x in new[] { -W / 2 - .01f, W / 2 + .01f })
                for (int w = 0; w < 5; w++)   // side windows
                    Prim(PrimitiveType.Cube, bus, new Vector3(x, 1.5f, 1.6f + w * 1.9f), new Vector3(.02f, .6f, 1.5f), Or(Glass, Wall));
            foreach (var x in new[] { -.86f, .86f })
                foreach (var z in new[] { 1.6f, L - 2.2f })
                    Prim(PrimitiveType.Cylinder, bus, new Vector3(x, .42f, z), new Vector3(.84f, .12f, .84f), Or(Asphalt, Wall), new Vector3(0, 0, 90));
            foreach (var x in new[] { -.62f, .62f }) Prim(PrimitiveType.Cube, bus, new Vector3(x, .62f, -.03f), new Vector3(.3f, .14f, .04f), Or(Pickup, Glass));   // headlights
            Prim(PrimitiveType.Cube, bus, new Vector3(0, .38f, -.05f), new Vector3(W + .04f, .16f, .08f), Or(Asphalt, Wall));   // bumper
        }

        /// The old spring mattress left on the pavement: run over it and fly. Bright, with up arrows, so it reads as a launcher.
        void SpringPad(Transform r)
        {
            Coat(Prim(PrimitiveType.Cube, r, new Vector3(0, .26f, 0), new Vector3(1.5f, .22f, 1.7f), Paint), new Color(.95f, .35f, .45f));
            for (int i = -1; i <= 1; i++)   // quilting lines
                Prim(PrimitiveType.Cube, r, new Vector3(i * .45f, .38f, 0), new Vector3(.04f, .02f, 1.6f), Or(Wall, Limestone));
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)   // the springs it sits on
                    Prim(PrimitiveType.Cylinder, r, new Vector3(x * .55f, .08f, z * .62f), new Vector3(.22f, .08f, .22f), Or(Glass, Wall));
            for (int k = 0; k < 3; k++)   // up arrows
            {
                Prim(PrimitiveType.Cube, r, new Vector3(-.16f, .4f, -.5f + k * .45f), new Vector3(.42f, .03f, .1f), Pickup, new Vector3(0, -40, 0));
                Prim(PrimitiveType.Cube, r, new Vector3(.16f, .4f, -.5f + k * .45f), new Vector3(.42f, .03f, .1f), Pickup, new Vector3(0, 40, 0));
            }
            Ground(r, 1.7f);
        }
    }
}
