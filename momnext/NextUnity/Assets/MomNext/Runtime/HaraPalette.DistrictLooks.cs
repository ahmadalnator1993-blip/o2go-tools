using System.Collections.Generic;
using MomNext.Core;
using UnityEngine;

namespace MomNext
{
    /// Round v5 (rush6), Ahmad 19 Dec: «كل مرحلة وكل مدينة إلها... حواجزها، سياراتها». Each quarter's own obstacles (the names in
    /// Core/DistrictLooks.cs) and its vehicles' own paint and props. The rule never changes with the look: like every look in
    /// HaraPalette.Variety.cs, a jump one stays low under the box with the amber step line at its foot, a duck-under one hangs
    /// in the rug's band between two posts with the cyan chevrons, a lane-change one stands tall across the lane. A vehicle
    /// keeps its body, its size and the surfaces the kid runs on; its quarter only repaints it and puts small things on its sides
    /// or, for the cars that only cross, on its roof.
    public sealed partial class HaraPalette
    {
        // ---------------------------------------------------------------- the quarters' own obstacles

        /// Builds one of the quarters' own looks into r (BuildLook adds the move's cue, shadow and glow after). False: unknown.
        bool OwnLook(string look, Transform r, Color[] c, int coat)
        {
            GameObject P(PrimitiveType p, float x, float y, float z, float sx, float sy, float sz, Color col, float ex = 0, float ey = 0, float ez = 0)
            { var g = Prim(p, r, new Vector3(x, y, z), new Vector3(sx, sy, sz), Paint, new Vector3(ex, ey, ez)); Coat(g, col); return g; }
            Color dark = new Color(.18f, .18f, .2f), wood = new Color(.6f, .4f, .22f), metal = new Color(.66f, .68f, .7f), white = new Color(.94f, .94f, .9f);
            Color jute = new Color(.78f, .66f, .45f), clay = new Color(.78f, .5f, .32f), copper = new Color(.8f, .42f, .2f), brass = new Color(.85f, .68f, .28f);
            Color leaf = new Color(.3f, .58f, .25f), olive = new Color(.55f, .6f, .4f), net = new Color(.3f, .55f, .48f), sea = new Color(.2f, .55f, .8f);
            Color melon = new Color(.2f, .5f, .2f), lamp = new Color(1f, .85f, .45f);
            switch (look)
            {
                // ---------------- jump: low, under the box ----------------
                case "cooler":   // the seaside: two ice boxes with their lids and handles
                    for (int i = -1; i <= 1; i += 2)
                    {
                        var body = i < 0 ? Color.Lerp(sea, c[1], .35f) : Color.Lerp(white, c[2], .25f);
                        P(PrimitiveType.Cube, i * .4f, .25f, 0, .7f, .5f, .55f, body);
                        P(PrimitiveType.Cube, i * .4f, .53f, 0, .72f, .06f, .57f, white);
                        P(PrimitiveType.Cube, i * .4f, .59f, 0, .3f, .03f, .05f, dark);
                        P(PrimitiveType.Cube, i * .4f, .28f, -.28f, .5f, .08f, .01f, white);
                    }
                    break;
                case "fishcrates":   // the seaside: crates of fish on ice
                    for (int i = -1; i <= 1; i += 2)
                    {
                        P(PrimitiveType.Cube, i * .4f, .16f, 0, .7f, .32f, .62f, Color.Lerp(c[1], sea, .4f));
                        P(PrimitiveType.Cube, i * .4f, .33f, 0, .62f, .03f, .54f, white);
                        for (int f = 0; f < 3; f++) P(PrimitiveType.Sphere, i * .4f - .15f + f * .15f, .38f, -.12f + (f % 2) * .2f, .12f, .07f, .34f, metal, 0, 25 * f, 0);
                    }
                    P(PrimitiveType.Cube, .4f, .46f, 0, .7f, .2f, .62f, Color.Lerp(c[0], sea, .3f));
                    break;
                case "nets":     // the seaside: a rolled fishing net with its floats and a coil of rope
                    P(PrimitiveType.Cylinder, -.1f, .26f, 0, .52f, .62f, .52f, Color.Lerp(net, c[3], .25f), 0, 0, 90);
                    for (int i = 0; i < 5; i++) P(PrimitiveType.Sphere, -.62f + i * .26f, .5f, -.05f + (i % 2) * .1f, .14f, .14f, .14f, i % 2 == 0 ? new Color(1f, .5f, .1f) : new Color(1f, .85f, .2f));
                    P(PrimitiveType.Cylinder, .6f, .06f, .2f, .5f, .05f, .5f, jute);
                    P(PrimitiveType.Cylinder, .6f, .12f, .2f, .3f, .03f, .3f, Color.Lerp(jute, dark, .3f));
                    break;
                case "vegcrates":    // the market: three crates of tomatoes, cucumbers and oranges
                    for (int i = -1; i <= 1; i++)
                    {
                        P(PrimitiveType.Cube, i * .5f, .2f, 0, .46f, .4f, .56f, Color.Lerp(wood, c[0], .2f));
                        var veg = i < 0 ? new Color(.85f, .18f, .15f) : i == 0 ? new Color(.25f, .55f, .2f) : new Color(.98f, .55f, .1f);
                        for (int k = 0; k < 4; k++) P(PrimitiveType.Sphere, i * .5f - .1f + (k % 2) * .2f, .45f, -.12f + (k / 2) * .24f, .18f, .16f, i == 0 ? .3f : .18f, veg);
                    }
                    break;
                case "sacks":    // the market: open jute sacks of beans, lentils, rice and chickpeas
                    for (int i = 0; i < 4; i++)
                    {
                        float x = -.54f + i * .36f;
                        P(PrimitiveType.Sphere, x, .24f, 0, .34f, .48f, .36f, jute);
                        P(PrimitiveType.Cylinder, x, .46f, 0, .27f, .02f, .27f, Color.Lerp(jute, dark, .25f));
                        P(PrimitiveType.Sphere, x, .47f, 0, .25f, .08f, .25f, Color.Lerp(c[i], new Color(.85f, .75f, .5f), .45f));
                    }
                    break;
                case "melonpile":    // the market: a heap of watermelons
                    for (int i = -1; i <= 1; i++) P(PrimitiveType.Sphere, i * .46f, .18f, 0, .44f, .36f, .56f, Color.Lerp(melon, c[3], .2f));
                    foreach (var x in new[] { -.23f, .23f }) P(PrimitiveType.Sphere, x, .46f, .02f, .42f, .34f, .52f, Color.Lerp(melon, c[3], .35f));
                    P(PrimitiveType.Sphere, .62f, .1f, -.3f, .2f, .2f, .2f, new Color(.9f, .2f, .25f));
                    break;
                case "carpetrolls":  // the bazaar: rolled carpets lying across
                    foreach (var z in new[] { -.18f, .18f }) P(PrimitiveType.Cylinder, 0, .15f, z, .3f, .72f, .3f, z < 0 ? c[1] : new Color(.62f, .16f, .17f), 0, 0, 90);
                    P(PrimitiveType.Cylinder, 0, .42f, 0, .28f, .7f, .28f, Color.Lerp(c[0], new Color(.17f, .25f, .48f), .5f), 0, 0, 90);
                    foreach (var x in new[] { -.72f, .72f }) foreach (var z in new[] { -.18f, .18f }) P(PrimitiveType.Cylinder, x, .15f, z, .31f, .01f, .31f, brass, 0, 0, 90);
                    break;
                case "copperpots":   // the bazaar: a tray of copper pots and a coffee pot
                    P(PrimitiveType.Cube, 0, .05f, 0, 1.45f, .1f, .8f, wood);
                    for (int i = -1; i <= 1; i++)
                    {
                        P(PrimitiveType.Cylinder, i * .46f, .26f, 0, .4f, .16f, .4f, Color.Lerp(copper, c[0], .15f));
                        P(PrimitiveType.Sphere, i * .46f, .43f, 0, .38f, .1f, .38f, copper);
                        P(PrimitiveType.Sphere, i * .46f, .5f, 0, .07f, .06f, .07f, brass);
                    }
                    P(PrimitiveType.Sphere, .3f, .22f, .3f, .2f, .26f, .2f, brass);
                    break;
                case "spicesacks":   // the bazaar: open sacks with cones of saffron, paprika and za'atar
                    {
                        Color[] spice = { new Color(.92f, .64f, .1f), new Color(.72f, .2f, .12f), new Color(.45f, .5f, .25f) };
                        for (int i = -1; i <= 1; i++)
                        {
                            P(PrimitiveType.Cylinder, i * .48f, .18f, 0, .42f, .18f, .42f, jute);
                            P(PrimitiveType.Sphere, i * .48f, .4f, 0, .38f, .3f, .38f, Color.Lerp(spice[i + 1], c[i + 1], .15f));
                        }
                        break;
                    }
                case "planters":     // the jasmine quarter: three square planters with shrubs in flower
                    for (int i = -1; i <= 1; i++)
                    {
                        P(PrimitiveType.Cube, i * .5f, .19f, 0, .42f, .38f, .42f, Color.Lerp(white, c[i + 1], .3f));
                        P(PrimitiveType.Sphere, i * .5f, .46f, 0, .4f, .24f, .4f, leaf);
                        for (int k = 0; k < 3; k++) P(PrimitiveType.Sphere, i * .5f - .1f + k * .1f, .56f, -.08f + (k % 2) * .16f, .09f, .09f, .09f, k % 2 == 0 ? white : new Color(.95f, .45f, .7f));
                    }
                    break;
                case "barrow":       // the jasmine quarter: a garden barrow of soil with a rake across it
                    P(PrimitiveType.Cube, 0, .32f, 0, 1.0f, .26f, .6f, Color.Lerp(c[1], new Color(.2f, .5f, .35f), .4f));
                    P(PrimitiveType.Sphere, 0, .44f, 0, .85f, .12f, .48f, new Color(.4f, .28f, .18f));
                    P(PrimitiveType.Cylinder, .62f, .2f, 0, .36f, .04f, .36f, dark, 90, 0, 0);
                    foreach (var z in new[] { -.2f, .2f }) P(PrimitiveType.Cube, -.66f, .36f, z, .55f, .04f, .04f, wood);
                    P(PrimitiveType.Cube, -.05f, .52f, .05f, 1.35f, .03f, .03f, wood, 0, 8, 0);
                    P(PrimitiveType.Cube, .66f, .52f, .12f, .05f, .03f, .3f, metal);
                    break;
                case "flowerbox":    // the jasmine quarter: a long box of flowers
                    P(PrimitiveType.Cube, 0, .2f, 0, 1.4f, .4f, .45f, Color.Lerp(new Color(.72f, .38f, .22f), c[0], .2f));
                    for (int i = 0; i < 6; i++)
                    {
                        float x = -.58f + i * .23f;
                        P(PrimitiveType.Sphere, x, .44f, 0, .24f, .16f, .3f, leaf);
                        P(PrimitiveType.Sphere, x, .53f, -.04f, .15f, .12f, .15f, i % 3 == 0 ? white : c[(i + 1) % 4]);
                    }
                    break;
                case "jars":         // the stone steps: three water jars
                    for (int i = -1; i <= 1; i++)
                    {
                        P(PrimitiveType.Sphere, i * .48f, .27f, 0, .42f, .5f, .42f, Color.Lerp(clay, c[0], .15f));
                        P(PrimitiveType.Cylinder, i * .48f, .55f, 0, .16f, .05f, .16f, clay);
                        P(PrimitiveType.Cylinder, i * .48f, .6f, 0, .2f, .01f, .2f, Color.Lerp(clay, dark, .2f));
                    }
                    break;
                case "oiltins":      // the stone steps: olive-oil tins stacked two high
                    for (int i = 0; i < 4; i++)
                    {
                        float x = -.54f + i * .36f;
                        P(PrimitiveType.Cube, x, .15f, 0, .33f, .3f, .33f, metal);
                        P(PrimitiveType.Cube, x, .16f, -.17f, .24f, .14f, .01f, i % 2 == 0 ? olive : new Color(.95f, .8f, .25f));
                        if (i < 3) P(PrimitiveType.Cube, x + .18f, .45f, 0, .33f, .3f, .33f, Color.Lerp(metal, c[2], .15f));
                    }
                    break;
                case "stonepile":    // the stone steps: a heap of building stones
                    {
                        float[] xs = { -.55f, -.2f, .2f, .55f, -.38f, 0f, .38f, -.15f, .18f };
                        float[] ys = { .15f, .16f, .15f, .14f, .4f, .42f, .38f, .58f, .58f };
                        for (int i = 0; i < xs.Length; i++)
                            P(PrimitiveType.Cube, xs[i], ys[i], (i % 3 - 1) * .12f, .36f, .26f, .32f, Color.Lerp(new Color(.86f, .8f, .68f), c[0], .1f * (i % 3)), 0, i * 17f, 0);
                        break;
                    }

                // ---------------- duck under: hangs in the rug's band, two posts ----------------
                case "beachshade":   // the seaside: a striped beach shade with a fringe
                    Posts(r);
                    P(PrimitiveType.Cube, 0, 1.75f, 0, 2.0f, .04f, 1.2f, c[0]);
                    for (int i = 0; i < 5; i++) P(PrimitiveType.Cube, -.8f + i * .4f, 1.77f, 0, .2f, .045f, 1.21f, white);
                    P(PrimitiveType.Cube, 0, 1.55f, -.6f, 2.0f, .32f, .02f, c[2]);
                    for (int i = 0; i < 8; i++) P(PrimitiveType.Cube, -.9f + i * .26f, 1.35f, -.6f, .08f, .1f, .02f, white);
                    break;
                case "fishline":     // the seaside: fish drying on a line under a strip of net
                    Line(r, 1.92f);
                    P(PrimitiveType.Cube, 0, 1.78f, 0, 1.85f, .22f, .02f, net);
                    for (int i = 0; i < 7; i++)
                    {
                        float x = -.84f + i * .28f;
                        P(PrimitiveType.Sphere, x, 1.5f, 0, .12f, .34f, .06f, Color.Lerp(metal, c[1], .25f));
                        P(PrimitiveType.Cube, x, 1.3f, 0, .12f, .08f, .02f, metal, 0, 0, 45);
                    }
                    break;
                case "garlic":       // the market: strings of garlic and dried red peppers
                    Line(r, 1.92f);
                    for (int i = 0; i < 6; i++)
                    {
                        float x = -.75f + i * .3f;
                        P(PrimitiveType.Cylinder, x, 1.74f, 0, .02f, .16f, .02f, jute);
                        if (i % 2 == 0) for (int k = 0; k < 3; k++) P(PrimitiveType.Sphere, x, 1.5f - k * .12f, 0, .15f, .13f, .15f, white);
                        else for (int k = 0; k < 4; k++) P(PrimitiveType.Cylinder, x + (k % 2) * .05f, 1.52f - k * .09f, 0, .05f, .07f, .05f, new Color(.8f, .15f, .1f), 0, 0, 20);
                    }
                    break;
                case "marketshade":  // the market: a green shade cloth with a scalloped edge
                    Posts(r);
                    P(PrimitiveType.Cube, 0, 1.78f, 0, 2.0f, .03f, 1.3f, Color.Lerp(c[3], new Color(.2f, .55f, .3f), .5f));
                    for (int i = 0; i < 7; i++) P(PrimitiveType.Sphere, -.9f + i * .3f, 1.64f, -.65f, .3f, .2f, .03f, i % 2 == 0 ? Color.Lerp(c[3], new Color(.2f, .55f, .3f), .5f) : white);
                    break;
                case "fabric":       // the bazaar: bolts of cloth hanging from a pole
                    Line(r, 1.92f);
                    for (int i = 0; i < 4; i++)
                    {
                        float x = -.66f + i * .44f; var col = c[i % 4];
                        P(PrimitiveType.Cube, x, 1.52f, 0, .42f, .78f, .03f, col);
                        P(PrimitiveType.Cube, x, 1.4f, -.02f, .42f, .06f, .01f, Color.Lerp(col, white, .5f));
                        P(PrimitiveType.Cube, x, 1.62f, -.02f, .42f, .03f, .01f, brass);
                    }
                    break;
                case "brasslamps":   // the bazaar: brass lanterns that glow
                    Line(r, 1.92f);
                    for (int i = 0; i < 5; i++)
                    {
                        float x = -.72f + i * .36f;
                        P(PrimitiveType.Cylinder, x, 1.78f, 0, .02f, .12f, .02f, dark);
                        P(PrimitiveType.Sphere, x, 1.64f, 0, .22f, .1f, .22f, brass);
                        Glowing(Prim(PrimitiveType.Cylinder, r, new Vector3(x, 1.48f, 0), new Vector3(.2f, .12f, .2f), Paint), Color.Lerp(lamp, c[i % 4], .25f));
                        P(PrimitiveType.Cylinder, x, 1.34f, 0, .24f, .02f, .24f, brass);
                        P(PrimitiveType.Sphere, x, 1.28f, 0, .07f, .07f, .07f, brass);
                    }
                    break;
                case "pergola":      // the jasmine quarter: a wooden pergola dripping with jasmine
                    Posts(r);
                    foreach (var z in new[] { -.4f, 0f, .4f }) P(PrimitiveType.Cube, 0, 1.86f, z, 2.1f, .06f, .06f, wood);
                    for (int i = 0; i < 5; i++) P(PrimitiveType.Cube, -.8f + i * .4f, 1.92f, 0, .05f, .05f, 1.0f, wood);
                    for (int i = 0; i < 9; i++) P(PrimitiveType.Sphere, -.88f + i * .22f, 1.66f + (i % 3) * .05f, (i % 2) * .2f - .1f, .2f, .22f, .2f, i % 3 == 0 ? leaf : i % 3 == 1 ? white : Color.Lerp(white, c[1], .2f));
                    break;
                case "garland":      // the jasmine quarter: garlands of flowers sagging between the posts
                    Line(r, 1.92f);
                    for (int row = 0; row < 2; row++)
                        for (int i = 0; i < 11; i++)
                        {
                            float x = -.9f + i * .18f, u = x / .95f, y = 1.86f - row * .18f - .28f * (1 - u * u);
                            P(PrimitiveType.Sphere, x, y, row * .06f, .14f, .14f, .14f, i % 3 == 0 ? white : c[(i + row) % 4]);
                        }
                    break;
                case "olivebranch":  // the stone steps: an old olive tree's branch over the lane
                    P(PrimitiveType.Cylinder, 1.1f, 1f, 0, .24f, 1f, .24f, new Color(.45f, .4f, .32f));
                    P(PrimitiveType.Cylinder, .1f, 1.72f, 0, .11f, 1.05f, .11f, new Color(.45f, .4f, .32f), 0, 0, 82);
                    for (int i = 0; i < 7; i++) P(PrimitiveType.Sphere, -.82f + i * .3f, 1.46f + (i % 2) * .14f, (i % 3) * .1f - .1f, .48f, .26f, .4f, Color.Lerp(olive, c[3], .15f));
                    for (int i = 0; i < 6; i++) P(PrimitiveType.Sphere, -.7f + i * .28f, 1.36f, -.1f, .07f, .09f, .07f, new Color(.22f, .2f, .18f));
                    break;
                case "vine":         // the stone steps: a vine trellis hung with grapes
                    Posts(r);
                    foreach (var z in new[] { -.35f, .35f }) P(PrimitiveType.Cube, 0, 1.86f, z, 2.1f, .05f, .05f, wood);
                    for (int i = 0; i < 6; i++) P(PrimitiveType.Cube, -.85f + i * .34f, 1.9f, 0, .04f, .04f, .9f, wood);
                    for (int i = 0; i < 8; i++) P(PrimitiveType.Sphere, -.85f + i * .24f, 1.76f, (i % 2) * .3f - .15f, .36f, .14f, .32f, leaf);
                    for (int k = 0; k < 4; k++)
                        for (int b = 0; b < 3; b++) P(PrimitiveType.Sphere, -.6f + k * .4f + (b - 1) * .05f, 1.5f - b * .07f, 0, .1f, .1f, .1f, Color.Lerp(new Color(.4f, .18f, .4f), c[1], .15f));
                    break;

                // ---------------- change lane: tall, across the lane ----------------
                case "umbrellas":    // the seaside: a rack of folded beach umbrellas and rolled mats
                    P(PrimitiveType.Cube, 0, .1f, 0, 1.5f, .2f, .8f, wood);
                    for (int i = 0; i < 6; i++)
                    {
                        float x = -.62f + i * .25f;
                        P(PrimitiveType.Cylinder, x, 1.0f, 0, .16f, .82f, .16f, c[i % 4]);
                        P(PrimitiveType.Sphere, x, 1.85f, 0, .1f, .12f, .1f, white);
                    }
                    P(PrimitiveType.Cube, 0, 1.2f, -.1f, 1.55f, .06f, .06f, wood);
                    foreach (var x in new[] { -.4f, .4f }) P(PrimitiveType.Cylinder, x, .45f, .32f, .3f, .3f, .3f, Color.Lerp(c[2], white, .3f));
                    break;
                case "fishstack":    // the seaside: fishing crates stacked high
                    for (int k = 0; k < 4; k++)
                        for (int s = -1; s <= 1; s += 2)
                        {
                            var col = (k + (s > 0 ? 1 : 0)) % 2 == 0 ? Color.Lerp(sea, c[1], .3f) : Color.Lerp(new Color(.95f, .55f, .15f), c[0], .2f);
                            P(PrimitiveType.Cube, s * .38f, .22f + k * .44f, 0, .72f, .4f, .9f, col);
                            P(PrimitiveType.Cube, s * .38f, .22f + k * .44f, -.46f, .5f, .1f, .01f, dark);
                        }
                    P(PrimitiveType.Cube, 0, 1.79f, 0, 1.5f, .04f, .8f, white);
                    break;
                case "dinghy":       // the seaside: a little fishing boat with its wheelhouse, on a trailer
                    P(PrimitiveType.Cube, 0, .42f, 0, 1.5f, .08f, .9f, metal);
                    foreach (var x in new[] { -.5f, .5f }) P(PrimitiveType.Cylinder, x, .25f, .5f, .5f, .05f, .5f, dark, 90, 0, 0);
                    P(PrimitiveType.Cube, -.1f, .78f, 0, 1.3f, .6f, 1.0f, c[1]);
                    P(PrimitiveType.Cube, .5f, .78f, 0, .62f, .6f, .62f, c[1], 0, 45, 0);
                    P(PrimitiveType.Cube, 0, 1.1f, 0, 1.55f, .06f, 1.02f, white);
                    P(PrimitiveType.Cube, -.2f, 1.45f, 0, .7f, .62f, .7f, white);
                    P(PrimitiveType.Cube, -.2f, 1.79f, 0, .8f, .06f, .8f, c[0]);
                    P(PrimitiveType.Cube, .1f, 1.5f, -.36f, .3f, .2f, .01f, new Color(.5f, .7f, .85f));
                    P(PrimitiveType.Cube, -.75f, 1.0f, 0, .2f, .5f, .25f, dark);
                    break;
                case "meloncart":    // the market: a cart heaped with watermelons under its awning
                    P(PrimitiveType.Cube, 0, .8f, 0, 1.5f, .5f, 1.1f, Color.Lerp(wood, c[0], .3f));
                    foreach (var x in new[] { -.75f, .75f }) P(PrimitiveType.Cylinder, x, .35f, 0, .7f, .05f, .7f, dark, 0, 0, 90);
                    for (int i = 0; i < 6; i++) P(PrimitiveType.Sphere, -.5f + (i % 3) * .5f, 1.22f, -.25f + (i / 3) * .5f, .48f, .4f, .56f, Color.Lerp(melon, c[3], .2f));
                    for (int i = 0; i < 2; i++) P(PrimitiveType.Sphere, -.25f + i * .5f, 1.55f, 0, .46f, .38f, .54f, Color.Lerp(melon, c[3], .35f));
                    P(PrimitiveType.Sphere, 0, 1.3f, -.55f, .3f, .3f, .05f, new Color(.92f, .25f, .3f));
                    P(PrimitiveType.Cube, 0, 1.95f, 0, 1.6f, .06f, 1.2f, c[2]);
                    foreach (var x in new[] { -.7f, .7f }) P(PrimitiveType.Cube, x, 1.5f, -.5f, .05f, .8f, .05f, wood);
                    break;
                case "cratetower":   // the market: crates of fruit stacked four high
                    for (int k = 0; k < 4; k++)
                        for (int s = -1; s <= 1; s += 2)
                        {
                            float y = .21f + k * .43f, x = s * .4f;
                            P(PrimitiveType.Cube, x, y, 0, .74f, .4f, .74f, Color.Lerp(wood, c[0], .2f));
                            var fruit = (k + s) % 3 == 0 ? new Color(.98f, .55f, .1f) : (k + s) % 3 == 1 || (k + s) % 3 == -1 ? new Color(.85f, .2f, .15f) : new Color(.55f, .75f, .2f);
                            for (int f = 0; f < 3; f++) P(PrimitiveType.Sphere, x - .2f + f * .2f, y + .1f, -.3f, .17f, .17f, .17f, fruit);
                        }
                    break;
                case "producecart":  // the market: a stall table with bananas hanging from its roof
                    P(PrimitiveType.Cube, 0, .78f, 0, 1.5f, .08f, 1.0f, wood);
                    foreach (var x in new[] { -.7f, .7f }) foreach (var z in new[] { -.42f, .42f }) P(PrimitiveType.Cube, x, .38f, z, .06f, .76f, .06f, wood);
                    foreach (var x in new[] { -.75f, .75f }) P(PrimitiveType.Cube, x, 1.4f, .45f, .06f, 1.25f, .06f, wood);
                    P(PrimitiveType.Cube, 0, 1.98f, .1f, 1.65f, .06f, 1.2f, c[3]);
                    for (int i = 0; i < 3; i++)
                    {
                        P(PrimitiveType.Cube, -.5f + i * .5f, .98f, 0, .44f, .32f, .6f, Color.Lerp(wood, c[1], .25f));
                        P(PrimitiveType.Sphere, -.5f + i * .5f, 1.18f, 0, .38f, .14f, .5f, i == 1 ? new Color(.25f, .55f, .2f) : new Color(.98f, .55f, .1f));
                    }
                    for (int i = 0; i < 4; i++) P(PrimitiveType.Cube, -.6f + i * .4f, 1.62f, .3f, .3f, .36f, .12f, new Color(.98f, .85f, .2f), 0, 0, (i % 2) * 20 - 10);
                    break;
                case "carpetrack":   // the bazaar: a wooden rack hung with carpets
                    foreach (var x in new[] { -.75f, .75f }) P(PrimitiveType.Cube, x, .95f, 0, .08f, 1.9f, .08f, wood);
                    P(PrimitiveType.Cube, 0, 1.88f, 0, 1.6f, .08f, .08f, wood);
                    foreach (var x in new[] { -.75f, .75f }) P(PrimitiveType.Cube, x, .05f, 0, .12f, .1f, .8f, wood);
                    P(PrimitiveType.Cube, 0, 1.06f, -.05f, 1.4f, 1.5f, .04f, Color.Lerp(new Color(.62f, .16f, .17f), c[1], .25f));
                    P(PrimitiveType.Cube, 0, 1.06f, -.075f, 1.2f, 1.3f, .01f, Color.Lerp(new Color(.17f, .25f, .48f), c[0], .2f));
                    P(PrimitiveType.Cube, 0, 1.06f, -.085f, .5f, .5f, .01f, brass, 0, 0, 45);
                    P(PrimitiveType.Cube, 0, 1.06f, .06f, 1.4f, 1.5f, .04f, c[2]);
                    break;
                case "potshelf":     // the bazaar: shelves of copper pots
                    foreach (var x in new[] { -.75f, .75f }) P(PrimitiveType.Cube, x, .95f, 0, .07f, 1.9f, .5f, wood);
                    foreach (var y in new[] { .45f, 1.0f, 1.55f })
                    {
                        P(PrimitiveType.Cube, 0, y, 0, 1.5f, .05f, .55f, wood);
                        for (int i = 0; i < 3; i++)
                        {
                            float x = -.48f + i * .48f, s = .3f + ((int)(y * 10) + i) % 2 * .08f;
                            P(PrimitiveType.Cylinder, x, y + s * .5f + .03f, 0, s + .06f, s * .5f, s + .06f, Color.Lerp(copper, c[i], .12f));
                            P(PrimitiveType.Sphere, x, y + s + .05f, 0, s * .9f, .08f, s * .9f, copper);
                        }
                    }
                    break;
                case "spicecart":    // the bazaar: a cart of spice pyramids under its awning
                    {
                        Color[] spice = { new Color(.92f, .64f, .1f), new Color(.72f, .2f, .12f), new Color(.45f, .5f, .25f), new Color(.55f, .3f, .15f), new Color(.95f, .85f, .55f), new Color(.85f, .45f, .15f) };
                        P(PrimitiveType.Cube, 0, .8f, 0, 1.5f, .5f, 1.0f, Color.Lerp(c[1], new Color(.5f, .2f, .15f), .4f));
                        foreach (var x in new[] { -.75f, .75f }) P(PrimitiveType.Cylinder, x, .35f, 0, .7f, .05f, .7f, dark, 0, 0, 90);
                        for (int i = 0; i < 6; i++)
                        {
                            float x = -.5f + (i % 3) * .5f, z = -.22f + (i / 3) * .44f;
                            P(PrimitiveType.Cylinder, x, 1.1f, z, .36f, .05f, .36f, brass);
                            P(PrimitiveType.Sphere, x, 1.3f, z, .32f, .42f, .32f, spice[i]);
                        }
                        P(PrimitiveType.Cube, 0, 1.95f, 0, 1.6f, .06f, 1.1f, c[0]);
                        foreach (var x in new[] { -.7f, .7f }) P(PrimitiveType.Cube, x, 1.5f, -.45f, .05f, .8f, .05f, wood);
                        break;
                    }
                case "flowercart":   // the jasmine quarter: a cart of flower buckets
                    P(PrimitiveType.Cube, 0, .78f, 0, 1.5f, .45f, 1.05f, Color.Lerp(new Color(.35f, .55f, .45f), c[1], .3f));
                    foreach (var x in new[] { -.75f, .75f }) P(PrimitiveType.Cylinder, x, .35f, 0, .7f, .05f, .7f, dark, 0, 0, 90);
                    for (int i = 0; i < 6; i++)
                    {
                        float x = -.5f + (i % 3) * .5f, z = -.22f + (i / 3) * .44f;
                        P(PrimitiveType.Cylinder, x, 1.15f, z, .3f, .16f, .3f, metal);
                        for (int f = 0; f < 4; f++) P(PrimitiveType.Sphere, x + (f % 2) * .12f - .06f, 1.42f + (f / 2) * .16f, z + (f % 2) * .08f - .04f, .2f, .2f, .2f, f == 0 ? white : c[(i + f) % 4]);
                    }
                    P(PrimitiveType.Cube, 0, 1.95f, 0, 1.6f, .06f, 1.15f, Color.Lerp(white, c[2], .35f));
                    foreach (var x in new[] { -.7f, .7f }) P(PrimitiveType.Cube, x, 1.6f, -.48f, .05f, .7f, .05f, wood);
                    break;
                case "toolrack":     // the jasmine quarter: a rack of garden tools, a hose and watering cans
                    foreach (var x in new[] { -.75f, .75f }) P(PrimitiveType.Cube, x, .95f, 0, .08f, 1.9f, .4f, wood);
                    P(PrimitiveType.Cube, 0, 1.8f, 0, 1.6f, .08f, .1f, wood);
                    P(PrimitiveType.Cube, 0, .2f, 0, 1.6f, .06f, .5f, wood);
                    for (int i = 0; i < 6; i++)
                    {
                        float x = -.6f + i * .24f;
                        P(PrimitiveType.Cube, x, 1.0f, -.1f, .05f, 1.55f, .05f, wood);
                        P(PrimitiveType.Cube, x, .32f, -.1f, i % 2 == 0 ? .22f : .3f, .22f, .03f, metal);
                    }
                    P(PrimitiveType.Cylinder, .3f, 1.3f, -.2f, .55f, .05f, .55f, new Color(.25f, .6f, .3f), 90, 0, 0);
                    foreach (var x in new[] { -.4f, .2f }) P(PrimitiveType.Cube, x, .42f, .1f, .3f, .32f, .2f, c[(int)(x * 10 + 10) % 4]);
                    break;
                case "hedgebox":     // the jasmine quarter: a trimmed hedge in a wooden box, jasmine on top
                    P(PrimitiveType.Cube, 0, .35f, 0, 1.6f, .7f, 1.0f, Color.Lerp(wood, c[0], .2f));
                    P(PrimitiveType.Cube, 0, .72f, 0, 1.64f, .05f, 1.04f, Color.Lerp(wood, white, .3f));
                    P(PrimitiveType.Cube, 0, 1.25f, 0, 1.5f, 1.05f, .9f, new Color(.24f, .48f, .22f));
                    for (int i = 0; i < 7; i++) P(PrimitiveType.Sphere, -.62f + i * .21f, 1.8f, (i % 2) * .3f - .15f, .14f, .1f, .14f, white);
                    break;
                case "oldcart":      // the stone steps: a big two-wheeled handcart loaded with sacks and jars (no donkey)
                    P(PrimitiveType.Cube, 0, .9f, 0, 1.5f, .12f, 1.2f, wood);
                    foreach (var x in new[] { -.72f, .72f }) P(PrimitiveType.Cube, x, 1.12f, 0, .06f, .35f, 1.2f, Color.Lerp(wood, dark, .2f));
                    foreach (var x in new[] { -.82f, .82f })
                    {
                        P(PrimitiveType.Cylinder, x, .55f, 0, 1.0f, .05f, 1.0f, Color.Lerp(wood, dark, .35f), 0, 0, 90);
                        P(PrimitiveType.Cube, x, .55f, 0, .06f, .9f, .08f, wood); P(PrimitiveType.Cube, x, .55f, 0, .06f, .08f, .9f, wood);
                    }
                    foreach (var x in new[] { -.3f, .3f }) P(PrimitiveType.Cube, x, .88f, -.85f, .07f, .07f, .55f, wood, 8, 0, 0);
                    for (int i = 0; i < 3; i++) P(PrimitiveType.Sphere, -.45f + i * .45f, 1.32f, .2f, .42f, .55f, .4f, jute);
                    for (int i = 0; i < 2; i++) { P(PrimitiveType.Sphere, -.25f + i * .5f, 1.4f, -.3f, .36f, .5f, .36f, clay); P(PrimitiveType.Cylinder, -.25f + i * .5f, 1.7f, -.3f, .14f, .06f, .14f, clay); }
                    P(PrimitiveType.Sphere, 0, 1.72f, .2f, .4f, .32f, .38f, Color.Lerp(jute, c[0], .3f));
                    break;
                case "jarrack":      // the stone steps: a rack of water jars on two shelves
                    foreach (var x in new[] { -.75f, .75f }) P(PrimitiveType.Cube, x, .95f, 0, .08f, 1.9f, .6f, wood);
                    foreach (var y in new[] { .1f, 1.0f }) P(PrimitiveType.Cube, 0, y, 0, 1.5f, .08f, .62f, wood);
                    for (int row = 0; row < 2; row++)
                        for (int i = 0; i < 3; i++)
                        {
                            float x = -.46f + i * .46f, y = .14f + row * .9f;
                            P(PrimitiveType.Sphere, x, y + .34f, 0, .42f, .62f, .42f, Color.Lerp(clay, c[(i + row) % 4], .12f));
                            P(PrimitiveType.Cylinder, x, y + .7f, 0, .16f, .06f, .16f, clay);
                        }
                    break;
                case "tinwall":      // the stone steps: a wall of olive-oil tins
                    for (int row = 0; row < 5; row++)
                        for (int i = 0; i < 4; i++)
                        {
                            float x = -.57f + i * .38f + (row % 2) * .03f, y = .18f + row * .36f;
                            P(PrimitiveType.Cube, x, y, 0, .36f, .34f, .36f, Color.Lerp(metal, c[(i + row) % 4], .1f));
                            P(PrimitiveType.Cube, x, y, -.185f, .26f, .16f, .01f, (i + row) % 2 == 0 ? olive : new Color(.95f, .8f, .25f));
                        }
                    break;
                default: return false;
            }
            return true;
        }

        // ---------------------------------------------------------------- the quarters' vehicles

        /// What each quarter's vehicles are, by quarter: 0 the old lane's minibus and buses as they were, 1 the seaside's
        /// ice-cream van and beach jeeps, 2 the market's pickups full of produce, 3 the bazaar's delivery vans with carpets
        /// on the roof, 4 the jasmine quarter's small family cars, 5 the stone steps' old taxis.
        static readonly Color[][] QuarterCarPaint =
        {
            null,   // the old lane keeps CarPaint
            new[] { new Color(.92f, .84f, .62f), new Color(.15f, .68f, .7f), new Color(.96f, .96f, .94f), new Color(.95f, .48f, .4f), new Color(.45f, .7f, .92f), new Color(.6f, .8f, .3f) },
            new[] { new Color(.3f, .5f, .28f), new Color(.6f, .38f, .22f), new Color(.92f, .88f, .76f), new Color(.66f, .3f, .16f), new Color(.45f, .48f, .26f), new Color(.25f, .42f, .62f) },
            new[] { new Color(.5f, .13f, .17f), new Color(.82f, .62f, .2f), new Color(.16f, .22f, .45f), new Color(.12f, .45f, .45f), new Color(.66f, .34f, .18f), new Color(.3f, .15f, .3f) },
            new[] { new Color(.95f, .7f, .78f), new Color(.75f, .66f, .9f), new Color(.66f, .88f, .76f), new Color(.97f, .92f, .8f), new Color(.66f, .82f, .95f), new Color(.97f, .97f, .97f) },
            new[] { new Color(.95f, .84f, .45f), new Color(.45f, .55f, .4f), new Color(.86f, .78f, .62f), new Color(.92f, .9f, .82f), new Color(.98f, .78f, .2f), new Color(.6f, .3f, .2f) },
        };
        static readonly Color[] QuarterBus = { default, new Color(.95f, .97f, .97f), new Color(.3f, .55f, .3f), new Color(.5f, .13f, .17f), new Color(.8f, .72f, .92f), new Color(.38f, .5f, .38f) };
        static readonly Color[] QuarterBand = { default, new Color(.1f, .65f, .72f), new Color(.95f, .85f, .5f), new Color(.85f, .65f, .2f), new Color(.98f, .98f, .95f), new Color(.92f, .86f, .7f) };
        static readonly Color[] QuarterMinibus = { new Color(.95f, .95f, .93f), new Color(.96f, .97f, .97f), new Color(.92f, .88f, .76f), new Color(.93f, .88f, .78f), new Color(.98f, .96f, .97f), new Color(.88f, .8f, .64f) };
        static readonly Color[] QuarterMinibusBand = { new Color(.96f, .5f, .1f), new Color(.1f, .65f, .72f), new Color(.3f, .55f, .28f), new Color(.5f, .13f, .17f), new Color(.92f, .5f, .7f), new Color(.55f, .32f, .18f) };
        static readonly Color[] QuarterTaxi = { new Color(.98f, .8f, .12f), new Color(.96f, .97f, .97f), new Color(.3f, .55f, .32f), new Color(.5f, .13f, .17f), new Color(.95f, .72f, .8f), new Color(.94f, .84f, .5f) };

        readonly Dictionary<int, int> _skinned = new Dictionary<int, int>();

        /// Gives a vehicle view its quarter's paint and props (HaraGame calls it when a hazard first gets its view). Other views
        /// are left as they are. Pooled views are repainted only when their quarter changes.
        public void Skin(GameObject g, int quarter, int id)
        {
            if (g == null) return;
            string n = g.name;
            int kind = n == "Car" || n == "Ramp" ? 1 : n.EndsWith("#bus") ? 2 : n == "Minibus" ? 3 : n.EndsWith("#live_car") ? 4 : n.EndsWith("#live_carin") ? 5
                : n.EndsWith("#live_taxi") ? 6 : n.EndsWith("#live_slowcart") ? 7 : 0;
            if (kind == 0) return;
            int q = ((quarter % DistrictLooks.Quarters) + DistrictLooks.Quarters) % DistrictLooks.Quarters;
            int key = g.GetInstanceID();
            if (kind != 4 && kind != 5 && _skinned.TryGetValue(key, out var had) && had == q) return;   // a crossing car also takes its own colour per id
            _skinned[key] = q;
            var t = g.transform;
            switch (kind)
            {
                case 1:
                    for (int i = 0; i < MaxCars; i++) { var car = t.Find("car" + i); if (car) SkinParked(car, i, q); }
                    break;
                case 2:
                    for (int i = 0; i < MaxBuses; i++) { var bus = t.Find("bus" + i); if (bus) SkinBus(bus, i, q); }
                    break;
                case 3: SkinMinibus(t, q); break;
                case 4: case 5: { var car = t.Find("car"); if (car) SkinCrossing(car, q, id, kind == 5); break; }
                case 6: { var side = t.Find("side"); if (side) SkinTaxi(side, q); break; }
                case 7: SkinHandcart(t, q); break;
            }
        }

        /// Names a part, so a quarter's skin can find it again ("paint", "stripe", "band", "cargo").
        static GameObject Named(GameObject g, string name) { g.name = name; return g; }

        /// A fresh "skin" child under a vehicle part, the old one (another quarter's) taken away.
        Transform NewSkin(Transform unit)
        {
            var old = unit.Find("skin");
            if (old) { old.name = "skin_old"; Destroy(old.gameObject); }
            var s = new GameObject("skin").transform; s.SetParent(unit, false);
            return s;
        }

        GameObject Deco(Transform s, PrimitiveType p, float x, float y, float z, float sx, float sy, float sz, Color c, float ex = 0, float ey = 0, float ez = 0)
        {
            var g = Prim(p, s, new Vector3(x, y, z), new Vector3(sx, sy, sz), Paint, new Vector3(ex, ey, ez));
            Coat(g, c); g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return g;
        }

        /// Repaints every part named "paint" under a vehicle part.
        void Repaint(Transform unit, string part, Color c)
        {
            foreach (var r in unit.GetComponentsInChildren<Renderer>(true))
                if (r.name == part) Coat(r.gameObject, c);
        }

        /// A parked car you can run on (Upper.CarProfile): only its paint and things flat on its sides change, never the
        /// bonnet, roof or boot it is run on (the old taxis' roof sign is the same as the old lane's taxi's).
        void SkinParked(Transform car, int i, int q)
        {
            var pal = QuarterCarPaint[q] ?? CarPaint;
            var paint = pal[(i * 7 + 3) % pal.Length];
            Repaint(car, "paint", paint);
            var s = NewSkin(car);
            float L = Upper.CarLength, B = Upper.Bonnet;
            Color white = new Color(.95f, .95f, .92f), dark = new Color(.15f, .15f, .17f);
            switch (q)
            {
                case 1:   // beach jeeps: a white wave band and a spare wheel on the back
                    foreach (var x in new[] { -.86f, .86f }) Deco(s, PrimitiveType.Cube, x, B - .15f, L / 2, .02f, .1f, L - .6f, white);
                    Deco(s, PrimitiveType.Cylinder, 0, .62f, L + .08f, .5f, .07f, .5f, dark, 90, 0, 0);
                    break;
                case 2:   // market pickups: painted fruit on the doors
                    foreach (var x in new[] { -.86f, .86f })
                        for (int k = 0; k < 3; k++) Deco(s, PrimitiveType.Sphere, x, B - .2f, 1.9f + k * .32f, .03f, .24f, .24f, k == 0 ? new Color(.95f, .55f, .1f) : k == 1 ? new Color(.85f, .2f, .15f) : new Color(.5f, .75f, .2f));
                    break;
                case 3:   // bazaar vans: gold pin stripes
                    foreach (var x in new[] { -.86f, .86f }) foreach (var y in new[] { B - .1f, B - .3f }) Deco(s, PrimitiveType.Cube, x, y, L / 2, .02f, .025f, L - .4f, new Color(.88f, .7f, .25f));
                    break;
                case 4:   // family cars: a flower sticker on each door
                    foreach (var x in new[] { -.86f, .86f })
                    {
                        Deco(s, PrimitiveType.Sphere, x, B - .2f, 2.3f, .03f, .3f, .3f, white);
                        Deco(s, PrimitiveType.Sphere, x * 1.01f, B - .2f, 2.3f, .03f, .12f, .12f, new Color(.98f, .8f, .2f));
                    }
                    break;
                case 5:   // old taxis: a chequered band, chrome bumpers, the roof sign
                    foreach (var x in new[] { -.86f, .86f })
                        for (int k = 0; k < 10; k++) Deco(s, PrimitiveType.Cube, x, B - .16f, .5f + k * (L - 1f) / 10f, .02f, .1f, (L - 1f) / 20f, k % 2 == 0 ? dark : white);
                    Deco(s, PrimitiveType.Cube, 0, .34f, -.07f, 1.74f, .1f, .04f, new Color(.8f, .82f, .85f));
                    if (i % 2 == 0) Deco(s, PrimitiveType.Cube, 0, Upper.CarTop + .08f, 2.4f, .5f, .16f, .22f, new Color(.98f, .9f, .55f));
                    break;
            }
        }

        /// A parked bus (Upper.BusProfile): its paint, its band and a painted pattern along its sides; the roof walkway stays.
        void SkinBus(Transform bus, int i, int q)
        {
            var paint = q == 0 ? BusPaint[(i * 3 + 1) % BusPaint.Length] : QuarterBus[q];
            Repaint(bus, "paint", paint);
            Repaint(bus, "stripe", q == 0 ? paint * .7f : QuarterBand[q]);
            var s = NewSkin(bus);
            if (q == 0) return;
            float L = Upper.BusLength, W = 1.9f;
            foreach (var x in new[] { -W / 2 - .015f, W / 2 + .015f })
                for (int k = 0; k < 6; k++)
                {
                    float z = 1.2f + k * (L - 2.4f) / 5f;
                    switch (q)
                    {
                        case 1: Deco(s, PrimitiveType.Sphere, x, .62f, z, .02f, .22f, .5f, new Color(.2f, .6f, .85f)); break;                   // waves
                        case 2: Deco(s, PrimitiveType.Sphere, x, .62f, z, .02f, .26f, .26f, k % 2 == 0 ? new Color(.95f, .55f, .1f) : new Color(.85f, .2f, .15f)); break;   // fruit
                        case 3: Deco(s, PrimitiveType.Cube, x, .62f, z, .02f, .2f, .2f, new Color(.88f, .7f, .25f), 45, 0, 0); break;             // gold diamonds
                        case 4: Deco(s, PrimitiveType.Sphere, x, .62f, z, .02f, .24f, .24f, k % 2 == 0 ? new Color(.98f, .98f, .95f) : new Color(.95f, .55f, .75f)); break;   // flowers
                        case 5: Deco(s, PrimitiveType.Cube, x, .62f, z, .02f, .12f, (L - 2.4f) / 10f, new Color(.92f, .86f, .7f)); break;         // the old cream line
                    }
                }
        }

        /// The oncoming minibus: its body and band in the quarter's colours.
        void SkinMinibus(Transform r, int q)
        {
            var body = r.Find("body"); if (body == null) return;
            Repaint(body, "paint", QuarterMinibus[q]);
            Repaint(body, "band", QuarterMinibusBand[q]);
        }

        /// A car that only crosses (or turns in): the quarter's own vehicle, painted, with its things on the roof. Built along
        /// x (nose to the left) or, for the one turning in, along z (nose toward the kid).
        void SkinCrossing(Transform car, int q, int id, bool alongZ)
        {
            var pal = QuarterCarPaint[q] ?? LiveCarPaint;
            var paint = pal[((id % pal.Length) + pal.Length) % pal.Length];
            Repaint(car, "paint", paint);
            var s = NewSkin(car);
            Vector3 V(float along, float y, float across) => alongZ ? new Vector3(across, y, along) : new Vector3(along, y, across);
            Vector3 S(float along, float y, float across) => alongZ ? new Vector3(across, y, along) : new Vector3(along, y, across);
            GameObject D(PrimitiveType p, Vector3 at, Vector3 size, Color c, Vector3 e = default)
            { var g = Prim(p, s, at, size, Paint, e); Coat(g, c); g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return g; }
            float roof = 1.5f;   // the cabin's top
            switch (q)
            {
                case 1:   // the ice-cream van: a big cone on the roof and a serving hatch
                    D(PrimitiveType.Cylinder, V(.2f, roof + .2f, 0), new Vector3(.22f, .2f, .22f), new Color(.86f, .66f, .4f));
                    D(PrimitiveType.Sphere, V(.2f, roof + .48f, 0), new Vector3(.4f, .36f, .4f), new Color(.98f, .7f, .8f));
                    D(PrimitiveType.Sphere, V(.2f, roof + .7f, 0), new Vector3(.12f, .12f, .12f), new Color(.85f, .15f, .2f));
                    D(PrimitiveType.Cube, V(1.3f, .95f, .88f), S(1.0f, .45f, .02f), new Color(.98f, .95f, .85f));
                    D(PrimitiveType.Cube, V(1.3f, .95f, -.88f), S(1.0f, .45f, .02f), new Color(.98f, .95f, .85f));
                    break;
                case 2:   // the market pickup: crates of produce on its back
                    for (int k = 0; k < 2; k++)
                    {
                        D(PrimitiveType.Cube, V(1.55f, 1.08f, -.4f + k * .8f), S(.7f, .3f, .7f), new Color(.6f, .4f, .22f));
                        for (int f = 0; f < 4; f++) D(PrimitiveType.Sphere, V(1.4f + (f % 2) * .3f, 1.27f, -.55f + k * .8f + (f / 2) * .3f), Vector3.one * .2f, k == 0 ? new Color(.98f, .55f, .1f) : new Color(.85f, .2f, .15f));
                    }
                    break;
                case 3:   // the bazaar's delivery van: rolled carpets tied on the roof
                    for (int k = 0; k < 3; k++)
                        D(PrimitiveType.Cylinder, V(.2f, roof + .1f + (k == 2 ? .2f : 0), k == 2 ? 0 : -.2f + k * .4f), new Vector3(.22f, 1.0f, .22f), k == 0 ? new Color(.62f, .16f, .17f) : k == 1 ? new Color(.17f, .25f, .48f) : new Color(.82f, .62f, .2f),
                          alongZ ? new Vector3(90, 0, 0) : new Vector3(0, 0, 90));
                    break;
                case 4:   // the family car: a suitcase on the roof rack
                    D(PrimitiveType.Cube, V(.2f, roof + .03f, 0), S(1.4f, .04f, 1.2f), new Color(.3f, .3f, .32f));
                    D(PrimitiveType.Cube, V(.2f, roof + .2f, 0), S(.8f, .3f, .55f), new Color(.85f, .4f, .55f));
                    break;
                case 5:   // the old taxi: a roof sign and chrome bumpers
                    D(PrimitiveType.Cube, V(.2f, roof + .1f, 0), S(.3f, .16f, .6f), new Color(.98f, .9f, .55f));
                    D(PrimitiveType.Cube, V(-2.02f, .4f, 0), S(.06f, .1f, 1.78f), new Color(.8f, .82f, .85f));
                    D(PrimitiveType.Cube, V(2.02f, .4f, 0), S(.06f, .1f, 1.78f), new Color(.8f, .82f, .85f));
                    break;
            }
        }

        /// The parked taxi whose door opens: the quarter's taxi colour (the stone steps' old cream taxi with its chequered band).
        void SkinTaxi(Transform side, int q)
        {
            Repaint(side, "paint", QuarterTaxi[q]);
            var s = NewSkin(side);
            if (q != 5) return;
            foreach (var x in new[] { -.86f, .86f })
                for (int k = 0; k < 10; k++) Deco(s, PrimitiveType.Cube, x, .78f, -1.8f + k * .4f, .02f, .1f, .2f, k % 2 == 0 ? new Color(.15f, .15f, .17f) : new Color(.95f, .95f, .92f));
        }

        /// The handcart pushed up the lane: the quarter's own load (fish on ice, vegetables, carpets, flowers, water jars).
        void SkinHandcart(Transform r, int q)
        {
            Color crate = q == 1 ? new Color(.25f, .55f, .8f) : q == 3 ? new Color(.5f, .13f, .17f) : q == 4 ? new Color(.45f, .65f, .5f) : q == 5 ? new Color(.78f, .5f, .32f) : new Color(.75f, .55f, .3f);
            Repaint(r, "cargo", crate);
            var s = NewSkin(r);
            switch (q)
            {
                case 1: for (int f = 0; f < 4; f++) Deco(s, PrimitiveType.Sphere, -.4f + f * .27f, 1.48f, -.2f + (f % 2) * .3f, .12f, .07f, .34f, new Color(.7f, .72f, .75f)); break;
                case 2: for (int f = 0; f < 5; f++) Deco(s, PrimitiveType.Sphere, -.4f + f * .2f, 1.47f, -.15f + (f % 2) * .3f, .2f, .18f, .2f, f % 2 == 0 ? new Color(.85f, .2f, .15f) : new Color(.3f, .6f, .2f)); break;
                case 3: for (int k = 0; k < 2; k++) Deco(s, PrimitiveType.Cylinder, 0, 1.5f + k * .2f, -.1f + k * .1f, .22f, .7f, .22f, k == 0 ? new Color(.62f, .16f, .17f) : new Color(.17f, .25f, .48f), 0, 0, 90); break;
                case 4: for (int f = 0; f < 6; f++) Deco(s, PrimitiveType.Sphere, -.45f + (f % 3) * .45f, 1.5f, -.2f + (f / 3) * .4f, .26f, .22f, .26f, f % 2 == 0 ? new Color(.97f, .97f, .95f) : new Color(.95f, .45f, .7f)); break;
                case 5: for (int k = 0; k < 2; k++) { Deco(s, PrimitiveType.Sphere, -.3f + k * .6f, 1.62f, 0, .36f, .48f, .36f, new Color(.78f, .5f, .32f)); Deco(s, PrimitiveType.Cylinder, -.3f + k * .6f, 1.9f, 0, .14f, .06f, .14f, new Color(.72f, .45f, .28f)); } break;
            }
        }
    }
}
