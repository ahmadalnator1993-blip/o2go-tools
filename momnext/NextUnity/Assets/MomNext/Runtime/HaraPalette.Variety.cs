using MomNext.Core;
using UnityEngine;

namespace MomNext
{
    /// More things in the way (Ahmad, 18 Dec: «فوق ال100 نوع مختلف من الحواجز، كل مرحلة لها حواجز شكل»): 38 street
    /// obstacles built from simple shapes, each in three colourings, so 114 looks. The rule never changes with the look:
    /// every jump obstacle stays under the box height with the amber step line at its foot, every duck-under one hangs in the
    /// rug's band between two posts with the cyan chevrons, and every lane-change one stands tall across the lane.
    /// Each quarter of the run (EndlessDirector.StageMetres) takes its own six looks per move.
    public sealed partial class HaraPalette
    {
        static readonly string[] JumpLooks = { "crates", "sandbags", "melons", "gas_lying", "tyres", "bread", "pots", "bricks", "cones", "jerrycans", "pipes", "bike", "teatray", "bags" };
        static readonly string[] SlideLooks = { "bunting", "banner", "lanterns", "ladder", "awning", "carpet", "branch", "sign", "shade", "scaffold" };
        static readonly string[] BlockLooks = { "vegcart", "falafel", "tank", "bin", "scooters", "sofa", "wardrobe", "freezer", "gascage", "mattress", "barrels", "clothes", "dish", "pallet" };
        public static int LookCount => (JumpLooks.Length + SlideLooks.Length + BlockLooks.Length) * 3;

        static string[] Looks(HazType t) => t == HazType.Box ? JumpLooks : t == HazType.Rug ? SlideLooks : t == HazType.Wall ? BlockLooks : null;

        // three colourings per look: warm, cool, bright
        static readonly Color[][] Coats =
        {
            new[] { new Color(.72f, .45f, .22f), new Color(.85f, .25f, .2f), new Color(.95f, .8f, .55f), new Color(.35f, .55f, .25f) },
            new[] { new Color(.25f, .45f, .65f), new Color(.2f, .6f, .55f), new Color(.85f, .88f, .9f), new Color(.45f, .35f, .6f) },
            new[] { new Color(.98f, .75f, .1f), new Color(.9f, .3f, .55f), new Color(.3f, .75f, .95f), new Color(.5f, .85f, .3f) },
        };

        /// The look for a jump, duck or dodge obstacle at this many metres into the run (empty: the street kit's own).
        static string Look(HazType t, int quarter, uint hash)
        {
            var looks = Looks(t); if (looks == null) return "";
            // every obstacle gets a real look from the first metre, drawn from the whole list (Ahmad 18 Dec: «مش شايف إشي
            // جديد»); the quarter only shifts which looks lead, so a new stretch still feels new
            int idx = (int)(((hash >> 18) + (uint)(quarter * 5)) % (uint)looks.Length);
            int coat = (int)((hash >> 9) % 3);
            return "v_" + looks[idx] + "_" + coat;
        }

        GameObject BuildLook(HazType t, string name)
        {
            // v_<look>_<coat>
            int us = name.LastIndexOf('_');
            string look = name.Substring(2, us - 2); int coat = Mathf.Clamp(name[us + 1] - '0', 0, 2);
            var c = Coats[coat];
            var root = new GameObject(); var r = root.transform;
            GameObject P(PrimitiveType p, float x, float y, float z, float sx, float sy, float sz, Color col, float ex = 0, float ey = 0, float ez = 0)
            { var g = Prim(p, r, new Vector3(x, y, z), new Vector3(sx, sy, sz), Paint, new Vector3(ex, ey, ez)); Coat(g, col); return g; }
            Color dark = new Color(.18f, .18f, .2f), wood = new Color(.6f, .4f, .22f), metal = new Color(.6f, .62f, .65f), white = new Color(.93f, .93f, .9f);
            switch (look)
            {
                // ---------------- jump: low, under the box ----------------
                case "crates": for (int i = -1; i <= 1; i += 2) { P(PrimitiveType.Cube, i * .4f, .25f, 0, .7f, .5f, .7f, Color.Lerp(wood, c[0], .3f)); P(PrimitiveType.Cube, i * .4f, .25f, -.36f, .72f, .06f, .02f, dark); } break;
                case "sandbags": for (int i = 0; i < 5; i++) P(PrimitiveType.Sphere, -.64f + i * .32f, .14f + (i % 2) * .02f, 0, .4f, .26f, .55f, Color.Lerp(new Color(.8f, .72f, .5f), c[2], .2f)); for (int i = 0; i < 4; i++) P(PrimitiveType.Sphere, -.48f + i * .32f, .36f, 0, .38f, .24f, .5f, Color.Lerp(new Color(.78f, .7f, .48f), c[2], .2f)); break;
                case "melons": for (int i = 0; i < 6; i++) P(PrimitiveType.Sphere, -.6f + (i % 3) * .6f, .22f + (i / 3) * .3f, (i / 3) * .05f, .45f, .4f, .55f, Color.Lerp(new Color(.25f, .55f, .2f), c[3], .3f)); break;
                case "gas_lying": for (int i = 0; i < 2; i++) { P(PrimitiveType.Cylinder, 0, .17f + i * .3f, i * .05f, .32f, .68f, .32f, i == 0 ? c[1] : c[0], 0, 0, 90); P(PrimitiveType.Cylinder, .74f, .17f + i * .3f, i * .05f, .1f, .06f, .1f, metal, 0, 0, 90); } break;
                case "tyres": for (int i = 0; i < 3; i++) for (int k = 0; k < 2; k++) P(PrimitiveType.Cylinder, -.5f + i * .5f, .1f + k * .2f, 0, .5f, .09f, .5f, dark); P(PrimitiveType.Cylinder, 0, .5f, 0, .2f, .01f, .2f, c[2]); break;
                case "bread": for (int k = 0; k < 4; k++) { P(PrimitiveType.Cube, 0, .08f + k * .12f, 0, 1.4f, .04f, .8f, Color.Lerp(c[1], wood, .5f)); for (int i = 0; i < 3; i++) P(PrimitiveType.Cylinder, -.45f + i * .45f, .12f + k * .12f, 0, .38f, .02f, .38f, new Color(.86f, .7f, .45f)); } break;
                case "pots": for (int i = -1; i <= 1; i++) { P(PrimitiveType.Cylinder, i * .52f, .2f, 0, .36f, .2f, .36f, Color.Lerp(new Color(.72f, .35f, .2f), c[0], .2f)); P(PrimitiveType.Sphere, i * .52f, .48f, 0, .42f, .3f, .42f, Color.Lerp(new Color(.3f, .6f, .25f), c[3], .3f)); } break;
                case "bricks": for (int k = 0; k < 3; k++) for (int i = 0; i < 4; i++) P(PrimitiveType.Cube, -.6f + i * .4f + (k % 2) * .2f - .1f, .09f + k * .17f, 0, .37f, .15f, .4f, Color.Lerp(new Color(.7f, .3f, .2f), c[0], .25f)); break;
                case "cones": for (int i = -1; i <= 1; i++) { P(PrimitiveType.Cylinder, i * .55f, .06f, 0, .4f, .03f, .4f, dark); P(PrimitiveType.Cylinder, i * .55f, .25f, 0, .22f, .18f, .22f, new Color(1f, .45f, .1f)); P(PrimitiveType.Cylinder, i * .55f, .48f, 0, .1f, .06f, .1f, white); } P(PrimitiveType.Cube, 0, .4f, 0, 1.3f, .06f, .05f, c[2]); break;
                case "jerrycans": for (int i = 0; i < 4; i++) { P(PrimitiveType.Cube, -.54f + i * .36f, .22f, 0, .3f, .44f, .4f, i % 2 == 0 ? c[0] : c[2]); P(PrimitiveType.Cube, -.54f + i * .36f, .48f, 0, .2f, .06f, .06f, dark); } break;
                case "pipes": for (int i = 0; i < 3; i++) P(PrimitiveType.Cylinder, -.2f + i * .2f, .1f, 0, .2f, .8f, .2f, metal, 0, 0, 90); for (int i = 0; i < 2; i++) P(PrimitiveType.Cylinder, -.1f + i * .2f, .27f, 0, .2f, .8f, .2f, Color.Lerp(metal, c[1], .3f), 0, 0, 90); P(PrimitiveType.Cylinder, 0, .44f, 0, .2f, .8f, .2f, c[1], 0, 0, 90); break;
                case "bike": foreach (var x in new[] { -.5f, .5f }) P(PrimitiveType.Cylinder, x, .04f, 0, .62f, .02f, .62f, dark); P(PrimitiveType.Cube, 0, .07f, 0, .95f, .04f, .06f, c[1]); P(PrimitiveType.Cube, .15f, .1f, .12f, .5f, .04f, .05f, c[1], 0, 40, 0); P(PrimitiveType.Cube, -.55f, .3f, 0, .06f, .5f, .06f, metal, 0, 0, 30); break;
                case "teatray": P(PrimitiveType.Cube, 0, .3f, 0, 1.3f, .06f, .7f, wood); foreach (var x in new[] { -.55f, .55f }) foreach (var z in new[] { -.28f, .28f }) P(PrimitiveType.Cube, x, .14f, z, .06f, .28f, .06f, wood); P(PrimitiveType.Cylinder, 0, .35f, 0, .5f, .01f, .5f, metal); for (int i = 0; i < 5; i++) P(PrimitiveType.Cylinder, -.2f + i * .1f, .42f, (i % 2) * .1f - .05f, .06f, .06f, .06f, c[1]); P(PrimitiveType.Sphere, .45f, .45f, .1f, .2f, .2f, .2f, metal); break;
                case "bags": for (int i = 0; i < 4; i++) { P(PrimitiveType.Cube, -.54f + i * .36f, .22f, 0, .3f, .42f, .22f, c[i]); P(PrimitiveType.Cube, -.54f + i * .36f, .2f, -.12f, .22f, .16f, .04f, Color.Lerp(c[i], white, .4f)); } break;

                // ---------------- duck under: hangs in the rug's band, two posts ----------------
                case "bunting": Line(r, 1.9f); for (int i = 0; i < 6; i++) P(PrimitiveType.Cube, -.75f + i * .3f, 1.62f, 0, .26f, .26f, .02f, c[i % 4], 0, 0, 45); for (int i = 0; i < 5; i++) P(PrimitiveType.Cube, -.6f + i * .3f, 1.3f, 0, .2f, .2f, .02f, c[(i + 2) % 4], 0, 0, 45); break;
                case "banner": Line(r, 1.92f); P(PrimitiveType.Cube, 0, 1.5f, 0, 1.8f, .8f, .04f, c[0]); for (int i = 0; i < 3; i++) P(PrimitiveType.Cube, 0, 1.25f + i * .25f, -.03f, 1.8f, .06f, .02f, c[2]); break;
                case "lanterns": Line(r, 1.92f); for (int i = 0; i < 5; i++) { float x = -.72f + i * .36f; P(PrimitiveType.Cylinder, x, 1.75f, 0, .02f, .15f, .02f, dark); P(PrimitiveType.Cylinder, x, 1.45f, 0, .24f, .18f, .24f, c[i % 4]); P(PrimitiveType.Sphere, x, 1.27f, 0, .1f, .1f, .1f, new Color(1f, .9f, .5f)); } break;
                case "ladder": foreach (var x in new[] { -1f, 1f }) { P(PrimitiveType.Cube, x, .7f, -.2f, .08f, 1.4f, .08f, wood, 15); P(PrimitiveType.Cube, x, .7f, .2f, .08f, 1.4f, .08f, wood, -15); } foreach (var y in new[] { 1.2f, 1.6f }) P(PrimitiveType.Cube, 0, y, 0, 2.1f, .07f, .07f, Color.Lerp(wood, c[0], .3f)); for (int i = 0; i < 6; i++) P(PrimitiveType.Cube, -.85f + i * .34f, 1.4f, 0, .05f, .4f, .05f, wood); break;
                case "awning": Posts(r); P(PrimitiveType.Cube, 0, 1.6f, 0, 2.0f, .05f, 1.0f, c[0], -20); for (int i = 0; i < 5; i++) P(PrimitiveType.Cube, -.8f + i * .4f, 1.62f, -.01f, .18f, .055f, 1.01f, white, -20); P(PrimitiveType.Cube, 0, 1.38f, -.47f, 2.0f, .2f, .03f, c[0]); break;
                case "carpet": Line(r, 1.92f); P(PrimitiveType.Cube, 0, 1.5f, -.1f, 1.7f, .84f, .03f, c[1]); P(PrimitiveType.Cube, 0, 1.5f, .1f, 1.7f, .84f, .03f, c[1]); for (int i = 0; i < 2; i++) P(PrimitiveType.Cube, 0, 1.5f, -.12f, 1.2f - i * .5f, .6f - i * .25f, .01f, c[(i + 2) % 4]); break;
                case "branch": P(PrimitiveType.Cylinder, 1.1f, 1f, 0, .2f, 1f, .2f, wood); P(PrimitiveType.Cylinder, .1f, 1.65f, 0, .12f, 1.05f, .12f, wood, 0, 0, 80); for (int i = 0; i < 6; i++) P(PrimitiveType.Sphere, -.8f + i * .32f, 1.4f + (i % 2) * .15f, (i % 3) * .1f - .1f, .45f, .35f, .45f, Color.Lerp(new Color(.25f, .55f, .2f), c[3], .35f)); break;
                case "sign": Line(r, 1.95f); foreach (var x in new[] { -.6f, .6f }) P(PrimitiveType.Cylinder, x, 1.82f, 0, .02f, .1f, .02f, metal); P(PrimitiveType.Cube, 0, 1.45f, 0, 1.6f, .62f, .08f, c[2]); P(PrimitiveType.Cube, 0, 1.45f, -.05f, 1.3f, .14f, .01f, c[1]); P(PrimitiveType.Cube, 0, 1.25f, -.05f, .9f, .08f, .01f, dark); break;
                case "shade": Posts(r); P(PrimitiveType.Cube, 0, 1.7f, 0, 2.0f, .03f, 1.4f, c[0]); P(PrimitiveType.Cube, 0, 1.5f, -.7f, 2.0f, .4f, .02f, c[0]); for (int i = 0; i < 6; i++) P(PrimitiveType.Cube, -.85f + i * .34f, 1.3f, -.7f, .14f, .06f, .02f, c[2], 0, 0, 45); break;
                case "scaffold": Posts(r); P(PrimitiveType.Cube, 0, 1.45f, 0, 2.1f, .3f, .3f, metal); for (int i = 0; i < 7; i++) P(PrimitiveType.Cube, -.9f + i * .3f, 1.45f, -.16f, .14f, .32f, .01f, i % 2 == 0 ? new Color(1f, .8f, .1f) : dark); break;

                // ---------------- change lane: tall, across the lane ----------------
                case "vegcart": P(PrimitiveType.Cube, 0, .9f, 0, 1.5f, .5f, 1.1f, Color.Lerp(wood, c[0], .3f)); foreach (var x in new[] { -.75f, .75f }) P(PrimitiveType.Cylinder, x, .35f, 0, .7f, .05f, .7f, dark, 0, 0, 90); for (int i = 0; i < 8; i++) P(PrimitiveType.Sphere, -.55f + (i % 4) * .36f, 1.25f, -.3f + (i / 4) * .5f, .34f, .3f, .34f, c[(i % 3) + 1]); P(PrimitiveType.Cube, 0, 1.9f, 0, 1.6f, .06f, 1.2f, c[2]); foreach (var x in new[] { -.7f, .7f }) P(PrimitiveType.Cube, x, 1.5f, -.5f, .05f, .8f, .05f, wood); break;
                case "falafel": P(PrimitiveType.Cube, 0, .55f, 0, 1.6f, 1.1f, .9f, c[1]); P(PrimitiveType.Cube, 0, 1.12f, 0, 1.65f, .06f, .95f, metal); P(PrimitiveType.Cylinder, -.4f, 1.25f, 0, .45f, .1f, .45f, dark); P(PrimitiveType.Cube, 0, 1.95f, 0, 1.7f, .08f, 1.1f, c[2]); foreach (var x in new[] { -.8f, .8f }) P(PrimitiveType.Cube, x, 1.55f, -.45f, .05f, .8f, .05f, metal); P(PrimitiveType.Cube, 0, .65f, -.46f, 1.2f, .3f, .02f, white); break;
                case "tank": P(PrimitiveType.Cube, 0, .3f, 0, 1.3f, .6f, 1.3f, metal); P(PrimitiveType.Cylinder, 0, 1.2f, 0, 1.25f, .6f, 1.25f, coat == 0 ? dark : c[1]); P(PrimitiveType.Cylinder, 0, 1.83f, 0, .4f, .04f, .4f, white); break;
                case "bin": P(PrimitiveType.Cube, 0, .7f, 0, 1.6f, 1.3f, 1.2f, Color.Lerp(new Color(.2f, .45f, .25f), c[1], .25f)); P(PrimitiveType.Cube, 0, 1.4f, .05f, 1.65f, .1f, 1.3f, dark, -6); foreach (var x in new[] { -.6f, .6f }) P(PrimitiveType.Cylinder, x, .1f, -.5f, .2f, .05f, .2f, dark, 0, 0, 90); P(PrimitiveType.Cube, 0, .9f, -.61f, 1.0f, .12f, .01f, white); break;
                case "scooters": for (int i = -1; i <= 1; i += 2) { P(PrimitiveType.Cube, i * .4f, .55f, 0, .5f, .35f, 1.1f, c[i < 0 ? 0 : 2]); P(PrimitiveType.Cube, i * .4f, .8f, .2f, .4f, .1f, .5f, dark); P(PrimitiveType.Cylinder, i * .4f, .25f, -.45f, .45f, .05f, .45f, dark, 0, 0, 90); P(PrimitiveType.Cylinder, i * .4f, .25f, .45f, .45f, .05f, .45f, dark, 0, 0, 90); P(PrimitiveType.Cube, i * .4f, 1.15f, -.5f, .06f, .8f, .06f, metal, 15); P(PrimitiveType.Cube, i * .4f, 1.55f, -.6f, .5f, .05f, .05f, metal); } break;
                case "sofa": P(PrimitiveType.Cube, 0, .35f, 0, 1.6f, .5f, .9f, c[0]); P(PrimitiveType.Cube, 0, 1.0f, .35f, 1.6f, .9f, .25f, c[0]); foreach (var x in new[] { -.75f, .75f }) P(PrimitiveType.Cube, x, .7f, 0, .18f, .5f, .9f, Color.Lerp(c[0], dark, .2f)); for (int i = -1; i <= 1; i += 2) P(PrimitiveType.Cube, i * .38f, .66f, -.05f, .72f, .14f, .75f, Color.Lerp(c[0], white, .25f)); P(PrimitiveType.Cube, 0, 1.6f, .3f, 1.5f, .4f, .4f, Color.Lerp(c[1], white, .3f), 10); break;
                case "wardrobe": P(PrimitiveType.Cube, 0, .97f, 0, 1.5f, 1.94f, .7f, Color.Lerp(wood, c[0], .35f)); P(PrimitiveType.Cube, 0, .97f, -.36f, .02f, 1.8f, .01f, dark); foreach (var x in new[] { -.1f, .1f }) P(PrimitiveType.Cube, x, 1f, -.37f, .04f, .2f, .02f, metal); P(PrimitiveType.Cube, -.4f, .97f, -.36f, .5f, 1.4f, .01f, Color.Lerp(new Color(.7f, .85f, .9f), c[2], .2f)); break;
                case "freezer": P(PrimitiveType.Cube, 0, .5f, 0, 1.5f, 1.0f, .9f, white); P(PrimitiveType.Cube, 0, 1.02f, 0, 1.45f, .04f, .85f, new Color(.6f, .8f, .9f)); P(PrimitiveType.Cube, 0, .55f, -.46f, 1.3f, .4f, .02f, c[2]); P(PrimitiveType.Cylinder, 0, 1.6f, .2f, .5f, .5f, .5f, c[1], 0, 0, 0); P(PrimitiveType.Sphere, 0, 1.9f, .2f, .6f, .3f, .6f, white); break;
                case "gascage": P(PrimitiveType.Cube, 0, .05f, 0, 1.6f, .1f, 1.0f, metal); for (int i = 0; i < 6; i++) P(PrimitiveType.Cylinder, -.55f + (i % 3) * .55f, .6f, -.22f + (i / 3) * .44f, .38f, .5f, .38f, i % 2 == 0 ? c[1] : c[0]); foreach (var x in new[] { -.8f, -.27f, .27f, .8f }) P(PrimitiveType.Cube, x, .9f, -.5f, .04f, 1.8f, .04f, metal); P(PrimitiveType.Cube, 0, 1.8f, 0, 1.65f, .05f, 1.05f, metal); break;
                case "mattress": for (int k = 0; k < 4; k++) P(PrimitiveType.Cube, (k % 2) * .06f - .03f, .22f + k * .42f, 0, 1.55f, .38f, 1.0f, k % 2 == 0 ? Color.Lerp(white, c[1], .3f) : Color.Lerp(white, c[2], .35f)); P(PrimitiveType.Cube, 0, 1.0f, -.51f, .04f, 1.9f, .02f, dark); break;
                case "barrels": for (int i = 0; i < 3; i++) { float x = -.5f + i * .5f, z = i == 1 ? .3f : -.1f; P(PrimitiveType.Cylinder, x, .55f, z, .5f, .55f, .5f, i == 1 ? c[0] : c[1]); P(PrimitiveType.Cylinder, x, .8f, z, .52f, .02f, .52f, dark); } P(PrimitiveType.Cylinder, 0, 1.5f, 0, .5f, .4f, .5f, c[2]); break;
                case "clothes": foreach (var x in new[] { -.8f, .8f }) P(PrimitiveType.Cube, x, .9f, 0, .05f, 1.8f, .05f, metal); P(PrimitiveType.Cube, 0, 1.78f, 0, 1.65f, .04f, .04f, metal); for (int i = 0; i < 6; i++) P(PrimitiveType.Cube, -.62f + i * .25f, 1.15f, 0, .22f, 1.1f, .3f, c[i % 4]); P(PrimitiveType.Cube, 0, .05f, 0, 1.7f, .1f, .5f, dark); break;
                case "dish": P(PrimitiveType.Cube, 0, .4f, 0, 1.4f, .8f, .8f, Color.Lerp(wood, c[0], .3f)); P(PrimitiveType.Cylinder, 0, 1.0f, 0, .06f, .4f, .06f, metal); P(PrimitiveType.Sphere, 0, 1.55f, 0, 1.3f, 1.3f, .25f, white, 20); P(PrimitiveType.Cylinder, 0, 1.55f, -.35f, .05f, .3f, .05f, metal, 70); P(PrimitiveType.Cube, .5f, .95f, -.2f, .4f, .3f, .3f, c[2]); break;
                case "pallet": P(PrimitiveType.Cube, 0, .07f, 0, 1.5f, .14f, 1.1f, wood); for (int k = 0; k < 5; k++) for (int i = 0; i < 2; i++) P(PrimitiveType.Cube, -.36f + i * .72f, .3f + k * .32f, 0, .68f, .3f, 1.0f, Color.Lerp(new Color(.85f, .82f, .75f), c[0], .2f)); P(PrimitiveType.Cube, 0, 1.0f, -.51f, 1.5f, .08f, .01f, c[1]); break;
                default: Object.Destroy(root); return null;
            }
            // the same cue for every look of a move, so a new look never hides what to do
            if (t == HazType.Box) P(PrimitiveType.Cube, 0, .02f, -.62f, 1.5f, .04f, .14f, new Color(1f, .75f, .1f));
            if (t == HazType.Rug) for (int i = -2; i <= 2; i++) Prim(PrimitiveType.Cube, r, new Vector3(i * .32f, 1.12f, -.12f), new Vector3(.22f, .06f, .02f), Pickup, new Vector3(0, 0, 45));
            if (t != HazType.Rug) Ground(r, t == HazType.Wall ? 2.6f : 2.2f);
            AddGlow(t, r);
            return root;
        }

        /// Two posts at the lane's edges and a rope between them, the duck-under band's frame.
        void Line(Transform r, float y)
        {
            Posts(r);
            Prim(PrimitiveType.Cylinder, r, new Vector3(0, y, 0), new Vector3(.03f, 1.02f, .03f), Or(Wall, Limestone), new Vector3(0, 0, 90));
        }

        void Posts(Transform r)
        {
            foreach (var px in new[] { -1.0f, 1.0f }) Prim(PrimitiveType.Cylinder, r, new Vector3(px, 1.0f, 0), new Vector3(.06f, 1.0f, .06f), Or(Wall, Limestone));
        }
    }
}
