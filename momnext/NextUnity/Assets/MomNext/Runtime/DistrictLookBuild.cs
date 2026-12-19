using System.Collections.Generic;
using UnityEngine;
using static MomNext.StreetDecor;

namespace MomNext
{
    /// Round v5 (rush6), Ahmad 19 Dec: «اعمل كل طور وكل مرحلة وكل مدينة إلها عماراتها... خلي الأضواء والزينة والشوارع بكل مرحلة
    /// تميز المرحلة عن الأخرى». The street dressing of the five quarters after the old lane, each its own way of building (not
    /// only its colours), all made up, no real place:
    ///   1 the seaside: low whitewashed houses with blue shutters on one side, the low sea wall, the beach, palms, the sea and its
    ///     boats on the other; coolers, fish crates and an ice-cream cart on the pavement.
    ///   2 the green market: two-storey arcades on stone columns with deep shops behind them, produce everywhere, green shades.
    ///   3 the lantern bazaar: a covered walk over the pavement on pointed arches, brass lanterns hanging under it, carpets on the
    ///     piers, copper and spices at the shops, delivery scooters, cloth shades high over the street.
    ///   4 the jasmine quarter: villas behind garden walls with iron gates, lawns and trees, jasmine and bougainvillea over the
    ///     walls, tiled eaves, street trees in round planters.
    ///   5 the stone steps: old stone houses at the street, stairs climbing between them, two more rows of houses on the slope
    ///     behind, olive trees, water jars and oil tins.
    /// Built when the scene is generated (Editor/HaraSceneBuilder.cs), with StreetDecor's shapes, its palette material and the
    /// district wall and shutter materials, merged into a few meshes per chunk; flowers and small things go under a
    /// StreetDecorDetail root (off on the lowest tier), and what hangs over the street fades like the other overhead decor.
    /// Gameplay space is untouched: everything stands beside the road (|x| above 3.6 m) or high over it (from 6.3 m up).
    public static class DistrictLookBuild
    {
        public delegate void SignAt(Transform parent, Vector3 localPos, int side, string name);

        /// Shop names on each quarter's signs (the old lane has the scene builder's own).
        public static readonly string[][] ShopNames =
        {
            new string[0],
            new[] { "سمك طازج", "بوظة", "عدة صيد", "مرطبات", "قهوة", "ذرة مشوية" },
            new[] { "خضار وفواكه", "تمور", "ألبان وأجبان", "مخللات", "فواكه طازجة", "حبوب" },
            new[] { "عطارة", "سجاد", "نحاسيات", "قماش", "فوانيس", "بهارات", "قهوة", "عطور" },
            new[] { "ورد وزهور", "مشتل", "حلويات", "مخبز", "صيدلية" },
            new[] { "زيت زيتون", "فخار", "زعتر", "خبز طابون", "دكانة", "حلّاق" },
        };

        /// Each quarter's bunting colours.
        static readonly int[][] Flags =
        {
            null,
            new[] { Whitewash, Sea, ClothBlue, Whitewash, Sky, AwnTeal },
            new[] { Apple, AwnYellow, Leaf, Cream, Orange, Lemon },
            new[] { CarpetRed, Gold, CarpetBlue, Saffron, Paprika, Brass },
            new[] { BougainPink, Jasmine, Lilac, ClothPink, Cream, Mint },
            new[] { Terracotta, Olive, Cream, Saffron, StoneWarm, Clay },
        };

        /// Whether a quarter's layouts may be turned round for variety (the seaside keeps its sea on one side).
        public static bool CanTurn(int quarter) => quarter != 1;

        /// Fills one quarter's dressing of a 30 m chunk into set (local z 0..30), merged and ready.
        public static void Fill(Transform set, System.Random rnd, int quarter, int layout, Material fade, SignAt sign)
        {
            var detail = Group(set, "Detail"); detail.gameObject.AddComponent<StreetDecorDetail>();
            var over = new List<GameObject>();
            var names = ShopNames[Mathf.Clamp(quarter, 0, ShopNames.Length - 1)];
            SignAt named = (p, at, side, n) => { if (sign != null) sign(p, at, side, n ?? names[rnd.Next(names.Length)]); };
            switch (quarter)
            {
                case 1: Seaside(set, detail, rnd, layout, named); break;
                case 2: Market(set, detail, rnd, layout, named, over); break;
                case 3: Bazaar(set, detail, rnd, layout, named, over); break;
                case 4: JasmineQuarter(set, detail, rnd, layout, named); break;
                case 5: Steps(set, detail, rnd, layout, named); break;
            }
            // the quarter's own string lights and bunting across the street
            var lights = StringLights(set, 6f + layout * 9f, 7.7f, .7f);
            over.Add(lights);
            over.Add(Bunting(set, 20f + layout * 3f, 7.3f, .55f, Flags[Mathf.Clamp(quarter, 1, Flags.Length - 1)]));
            foreach (var o in over) { Merge(o.transform); StreetDecor.NoShadows(o.transform); o.AddComponent<DecorFade>().Faded = fade; }
            lights.AddComponent<StreetDecorDetail>();
            Merge(detail);
            Merge(set);
        }

        // ---------------------------------------------------------------- helpers

        static Transform Group(Transform p, string name) { var t = new GameObject(name).transform; t.SetParent(p, false); return t; }
        static Material WallOf(System.Random r) => Use.Plaster[r.Next(Use.Plaster.Length)];
        static Material ShutterOf(System.Random r) => Use.Shutter[r.Next(Use.Shutter.Length)];
        /// A point at |x| metres from the street's middle on this side.
        static Vector3 X(int side, float x, float y, float z) => new Vector3(side * x, y, z);
        static void Bx(Transform p, int cell, Vector3 at, Vector3 size, Vector3 euler = default) => Piece(p, Shape.Box, cell, at, size, euler);
        static void Bl(Transform p, int cell, Vector3 at, Vector3 size, Vector3 euler = default) => Piece(p, Shape.Ball, cell, at, size, euler);
        static void Tu(Transform p, int cell, Vector3 at, Vector3 size, Vector3 euler = default) => Piece(p, Shape.Tube, cell, at, size, euler);

        /// Lots along one side, z 0..30, each between min and min+spread wide, the last one closing the chunk.
        static List<Vector2> Lots(System.Random rnd, float min, float spread)
        {
            var lots = new List<Vector2>(); float z = 0;
            while (30f - z > 3.4f)
            {
                float rest = 30f - z, w = Mathf.Min(rest, min + R(rnd) * spread);
                if (rest - w < 3.4f) w = rest <= min + spread + 1.2f ? rest : rest - 3.6f;
                lots.Add(new Vector2(z, w)); z += w;
            }
            if (30f - z > .05f) lots.Add(new Vector2(z, 30f - z));
            return lots;
        }

        /// A square window with its frame, glass, mullion, shutters and sill, on a wall whose face is at |x| = face.
        static void SquareWindow(Transform root, int side, float face, float z, float yb, float w, float h, Material shut, bool closed, int frame)
        {
            Vector3 W(float o, float y, float zz) => new Vector3(side * (face - o), y, zz);
            Bx(root, frame, W(.03f, yb + h * .5f, z), new Vector3(.06f, h + .16f, w + .16f));
            Lit(root, Use.Glass, Shape.Box, W(.05f, yb + h * .5f, z), new Vector3(.04f, h, w));
            Bx(root, frame, W(.075f, yb + h * .5f, z), new Vector3(.03f, h, .05f));
            if (closed)
            {
                Block(root, shut, W(.09f, yb + h * .5f, z - w * .25f), new Vector3(.05f, h, w * .5f - .02f));
                Block(root, shut, W(.09f, yb + h * .5f, z + w * .25f), new Vector3(.05f, h, w * .5f - .02f));
            }
            else
            {
                Block(root, shut, W(.06f, yb + h * .5f, z - w * .75f - .06f), new Vector3(.05f, h, w * .5f));
                Block(root, shut, W(.06f, yb + h * .5f, z + w * .75f + .06f), new Vector3(.05f, h, w * .5f));
            }
            Bx(root, frame, W(.1f, yb - .07f, z), new Vector3(.2f, .1f, w + .3f));
        }

        /// An arch of stone blocks in the plane facing the street, at |x| = x, its middle at z; pointed for the bazaar.
        static void Arch(Transform p, int side, float x, float z, float spring, float r, int cell, float depth, float thick, bool pointed)
        {
            const int n = 7;
            float rise = pointed ? 1.25f : 1f;
            for (int k = 0; k <= n; k++)
            {
                float a = Mathf.PI * k / n;
                float seg = Mathf.PI * r / n * 1.1f;
                Bx(p, cell, X(side, x, spring + Mathf.Sin(a) * r * rise, z + Mathf.Cos(a) * r), new Vector3(depth, thick, seg), new Vector3(90f - a * Mathf.Rad2Deg, 0, 0));
            }
        }

        static void Palm(Transform p, Vector3 foot, float h, System.Random rnd)
        {
            var tilt = Quaternion.Euler((R(rnd) - .5f) * 14f, 0, (R(rnd) - .5f) * 14f);
            var up = tilt * Vector3.up; var top = foot + up * h;
            Tu(p, PalmTrunk, foot + up * h * .5f, new Vector3(.34f, h * .5f, .34f), tilt.eulerAngles);
            for (int i = 1; i < 5; i++) Tu(p, Wood, foot + up * h * i / 5f, new Vector3(.38f, .04f, .38f), tilt.eulerAngles);
            for (int k = 0; k < 8; k++)
            {
                var rot = Quaternion.Euler(0, k * 45f + R(rnd) * 20f, 0) * Quaternion.Euler(0, 0, -(18f + R(rnd) * 22f));
                Bx(p, k % 2 == 0 ? PalmLeaf : Leaf, top + rot * Vector3.right * 1.05f, new Vector3(2.2f, .05f, .42f), rot.eulerAngles);
            }
            for (int c = 0; c < 3; c++) Bl(p, Wood, top + Quaternion.Euler(0, c * 120f, 0) * new Vector3(.18f, -.2f, 0), Vector3.one * .2f);
        }

        static void Tree(Transform p, Vector3 foot, float h, float crown, int c1, int c2, System.Random rnd)
        {
            Tu(p, WoodDark, foot + Vector3.up * h * .5f, new Vector3(.22f, h * .5f, .22f));
            Bl(p, c1, foot + Vector3.up * (h + crown * .25f), new Vector3(crown, crown * .8f, crown));
            for (int i = 0; i < 3; i++)
                Bl(p, c2, foot + Vector3.up * (h + crown * .1f) + Quaternion.Euler(0, i * 120f + R(rnd) * 40f, 0) * new Vector3(crown * .38f, 0, 0), Vector3.one * crown * .6f);
        }

        /// An old olive tree, its crown sized to its height (a small one in a planter keeps its crown off the lanes).
        static void OliveTree(Transform p, Vector3 foot, float h, System.Random rnd)
        {
            float k = Mathf.Clamp(h / 2.8f, .5f, 1.2f);
            var lean = Quaternion.Euler((R(rnd) - .5f) * 24f * k, 0, (R(rnd) - .5f) * 24f * k);
            var mid = foot + lean * Vector3.up * h * .55f;
            Tu(p, Earth, foot + lean * Vector3.up * h * .275f, new Vector3(.36f, h * .275f, .36f), lean.eulerAngles);
            var bend = lean * Quaternion.Euler(0, 0, (R(rnd) - .5f) * 40f);
            Tu(p, Earth, mid + bend * Vector3.up * h * .2f, new Vector3(.24f, h * .2f, .24f), bend.eulerAngles);
            var top = mid + bend * Vector3.up * h * .4f;
            for (int i = 0; i < 5; i++)
                Bl(p, i % 2 == 0 ? OliveLeaf : Olive, top + Quaternion.Euler(0, i * 72f, 0) * new Vector3((.7f + R(rnd) * .3f) * k, (R(rnd) - .3f) * .5f * k, 0), new Vector3(1.4f, .7f, 1.2f) * k);
            Bl(p, OliveLeaf, top + Vector3.up * .3f * k, new Vector3(1.6f, .8f, 1.6f) * k);
        }

        static void Jar(Transform p, Vector3 at, float s)
        {
            Bl(p, Clay, at + Vector3.up * s * .5f, new Vector3(s * .8f, s, s * .8f));
            Tu(p, Clay, at + Vector3.up * s * 1.02f, new Vector3(s * .3f, s * .08f, s * .3f));
            Tu(p, Terracotta, at + Vector3.up * s * 1.1f, new Vector3(s * .4f, s * .02f, s * .4f));
        }

        /// A brass lantern hanging on a chain from `chain` metres above its glass; the glass glows (LampGlow).
        static void Pendant(Transform p, Vector3 at, float chain)
        {
            Bx(p, Iron, at + Vector3.up * (.1f + chain * .5f), new Vector3(.02f, chain, .02f));
            Bl(p, Brass, at, new Vector3(.26f, .12f, .26f));
            Lit(p, Use.Glow, Shape.Tube, at + Vector3.down * .2f, new Vector3(.2f, .14f, .2f));
            Tu(p, Brass, at + Vector3.down * .36f, new Vector3(.24f, .02f, .24f));
            Bl(p, Brass, at + Vector3.down * .43f, new Vector3(.08f, .1f, .08f));
        }

        /// A cloth shade high across the street, sagging a little, in panels of the given colours.
        static GameObject Shade(Transform set, float z, float y, float sag, float width, int[] cells)
        {
            var root = Group(set, "Shade"); root.localPosition = new Vector3(0, 0, z);
            const float x0 = -5.35f, x1 = 5.35f; const int n = 10;
            float Y(float x) { float t = x / x1; return y - sag * (1f - t * t); }
            for (int j = 0; j < n; j++)
            {
                float a = x0 + (x1 - x0) * j / n, b = x0 + (x1 - x0) * (j + 1) / n, ya = Y(a), yb = Y(b);
                float len = Mathf.Sqrt((b - a) * (b - a) + (yb - ya) * (yb - ya));
                Bx(root, cells[j % cells.Length], new Vector3((a + b) * .5f, (ya + yb) * .5f, 0), new Vector3(len + .02f, .03f, width), new Vector3(0, 0, Mathf.Atan2(yb - ya, b - a) * Mathf.Rad2Deg));
            }
            Catenary(root, y + .02f, sag, n, (j, x, yy) => { });   // the rope it hangs from
            return root.gameObject;
        }

        /// A tall iron pole on the pavement (the seaside has no house to hang the lights from).
        static void Pole(Transform p, int side, float z) => Bx(p, Iron, X(side, 5.4f, 4f, z), new Vector3(.1f, 8f, .1f));

        // ---------------------------------------------------------------- 1 the seaside

        static void Seaside(Transform set, Transform detail, System.Random rnd, int layout, SignAt sign)
        {
            const int land = -1, sea = 1;
            foreach (var lot in Lots(rnd, 4.6f, 2.6f))
            {
                if (lot.y < 3.4f) { GardenWall(set, detail, rnd, land, lot.x, lot.y); continue; }
                float w = lot.y, h = rnd.NextDouble() < .45 ? 3.9f + R(rnd) * .6f : 6.2f + R(rnd) * 1.2f;
                SeaHouse(set, detail, rnd, land, lot.x, w, h, w >= 3.8f && rnd.NextDouble() < .5, sign);
            }
            // the land side's pavement: coolers, crates of fish, the ice-cream cart, potted palms
            for (float pz = 2f + R(rnd) * 3f; pz < 28.5f; pz += 5f + R(rnd) * 5f)
            {
                double r = rnd.NextDouble();
                if (r < .3) FishCrates(set, land, pz, rnd);
                else if (r < .55) Cooler(set, land, pz);
                else if (r < .72) IceCart(set, land, pz);
                else { Pot(detail, rnd, land, .45f, .16f, pz, .3f); Bl(detail, PalmLeaf, At(land, .45f, 1.2f, pz), new Vector3(.9f, .5f, .9f)); }
            }
            // the sea side: the low wall, lamps and benches, the beach, the sea and its boats
            Bx(set, Whitewash, X(sea, 5.82f, .6f, 15f), new Vector3(.45f, 1.2f, 30.02f));
            Bx(set, ClothBlue, X(sea, 5.82f, 1.24f, 15f), new Vector3(.56f, .08f, 30.04f));
            for (float z = 5f; z < 30f; z += 10f)
            {
                Bx(set, Iron, X(sea, 5.6f, 2f, z), new Vector3(.09f, 4f, .09f));
                Bx(set, Iron, X(sea, 5.35f, 3.95f, z), new Vector3(.55f, .05f, .05f));
                Lit(set, Use.Glow, Shape.Ball, X(sea, 5.1f, 3.78f, z), new Vector3(.3f, .3f, .3f));
                Bl(set, Brass, X(sea, 5.1f, 3.95f, z), new Vector3(.32f, .1f, .32f));
                Bench(set, sea, z + 2.6f);
            }
            Pole(set, sea, 6f + layout * 9f); Pole(set, sea, 20f + layout * 3f);
            Bx(set, Sand, X(sea, 10.5f, -.25f, 15f), new Vector3(9f, .5f, 30.02f));
            Bx(set, Whitewash, X(sea, 15f, -.52f, 15f), new Vector3(.4f, .06f, 30.02f));                       // the foam line
            Bx(set, Sea, X(sea, 50f, -.7f, 15f), new Vector3(71f, .2f, 30.02f));
            Bx(set, SeaDeep, X(sea, 72f, -.69f, 15f), new Vector3(27f, .2f, 30.04f));
            for (int i = 0; i < 3; i++) Palm(set, X(sea, 7.4f + R(rnd) * 2.2f, 0, 3f + i * 9f + R(rnd) * 4f), 5.5f + R(rnd) * 2.5f, rnd);
            int[] canopy = { AwnRed, Sea, Saffron, AwnTeal };
            for (int i = 0; i < 3; i++)
            {   // beach umbrellas and towels
                float z = 5f + i * 9f + R(rnd) * 3f, x = 10.5f + R(rnd) * 2.5f;
                Bx(detail, Iron, X(sea, x, 1.1f, z), new Vector3(.05f, 2.2f, .05f));
                Bl(detail, canopy[(i + layout) % canopy.Length], X(sea, x, 2.25f, z), new Vector3(2f, .45f, 2f));
                Bx(detail, i % 2 == 0 ? ClothPink : ClothYellow, X(sea, x + .2f, .02f, z + 1.1f), new Vector3(.8f, .02f, 1.7f));
            }
            int boats = 2 + layout;
            for (int b = 0; b < boats; b++)
                Boat(set, X(sea, 20f + R(rnd) * 26f, -.62f, 3f + b * 24f / boats + R(rnd) * 4f), R(rnd) * 360f, b % 2 == 0 ? BoatRed : CartBlue);
            if (layout == 0)
            {   // a wooden jetty out into the sea
                Bx(set, Wood, X(sea, 21f, -.32f, 12f), new Vector3(16f, .12f, 1.6f));
                for (float x = 14f; x <= 29f; x += 3f) foreach (var dz in new[] { -.7f, .7f }) Tu(set, WoodDark, X(sea, x, -.55f, 12f + dz), new Vector3(.18f, .3f, .18f));
            }
            else
            {   // a beach kiosk with a striped roof
                float kz = 17f, kx = 9.6f;
                Bx(set, Whitewash, X(sea, kx, 1.2f, kz), new Vector3(2.2f, 2.4f, 2.4f));
                Bx(set, Interior, X(sea, kx - 1.11f, 1.5f, kz), new Vector3(.02f, .9f, 1.6f));
                Bx(set, Wood, X(sea, kx - 1.3f, 1.05f, kz), new Vector3(.4f, .06f, 2.0f));
                for (int i = 0; i < 6; i++) Bx(set, i % 2 == 0 ? AwnTeal : Whitewash, X(sea, kx, 2.55f, kz - 1.25f + i * .5f), new Vector3(2.8f, .1f, .5f), new Vector3(0, 0, sea * 10f));
                sign(set, X(sea, kx - 1.12f, 2.1f, kz), sea, null);
            }
        }

        static void SeaHouse(Transform set, Transform detail, System.Random rnd, int side, float z0, float w, float h, bool shop, SignAt sign)
        {
            var wall = WallOf(rnd); var shut = ShutterOf(rnd);
            float zc = z0 + w * .5f; const float D = 6f;
            Block(set, wall, X(side, Facade + D * .5f, h * .5f, zc), new Vector3(D, h, w - .02f));
            Block(set, wall, X(side, Facade + .12f, h + .3f, zc), new Vector3(.24f, .6f, w - .02f));
            Bx(set, Whitewash, At(side, .04f, h + .62f, zc), new Vector3(.34f, .06f, w));
            Bx(set, ClothBlue, At(side, .02f, .4f, zc), new Vector3(.05f, .8f, w));                       // the blue skirting
            Bx(set, ClothBlue, At(side, .02f, h - .1f, zc), new Vector3(.05f, .12f, w));
            if (shop && w >= 3.6f)
            {
                var at = ShopFront(set, rnd, side, zc, Mathf.Min(w - 1f, 3.6f));
                sign(set, at, side, null);
            }
            else
            {
                float dz = w > 4.6f ? zc - .9f : zc;
                Door(set, detail, rnd, side, dz, shut);
                if (w > 4.6f) SquareWindow(set, side, Facade, zc + 1.3f, 1.0f, 1.0f, 1.1f, shut, false, Whitewash);
            }
            if (h > 5f)
            {
                int n = Mathf.Max(1, Mathf.FloorToInt((w - .6f) / 2.1f)); float step = w / n;
                for (int i = 0; i < n; i++) SquareWindow(set, side, Facade, z0 + step * (i + .5f), 3.9f, .95f, 1.15f, shut, rnd.NextDouble() < .25, Whitewash);
            }
            Roof(set, rnd, side, z0, w, h);
            if (rnd.NextDouble() < .5)
            {   // a fishing net hung to dry, with its floats
                float nz = z0 + .9f + R(rnd) * (w - 1.8f);
                Bx(detail, Net, At(side, .07f, h - .6f, nz), new Vector3(.04f, 1.1f, 1.8f));
                for (int f = 0; f < 4; f++) Bl(detail, f % 2 == 0 ? Orange : Lemon, At(side, .1f, h - .08f, nz - .65f + f * .43f), Vector3.one * .14f);
            }
            if (rnd.NextDouble() < .35)
            {   // a life ring on the wall
                Tu(set, Orange, At(side, .06f, 2.3f, z0 + .55f), new Vector3(.55f, .04f, .55f), new Vector3(0, 0, 90));
                foreach (float dy in new[] { -.24f, .24f }) Bx(set, Whitewash, At(side, .09f, 2.3f + dy, z0 + .55f), new Vector3(.02f, .08f, .12f));
            }
            if (rnd.NextDouble() < .4) Spill(detail, rnd, side, rnd.NextDouble() < .5 ? z0 + .5f : z0 + w - .5f, h + .55f, 1.8f + R(rnd) * 2f);
        }

        static void FishCrates(Transform p, int side, float z, System.Random rnd)
        {
            for (int k = 0; k < 2; k++)
                for (int i = 0; i < 2 - k; i++)
                {
                    float cz = z - .35f + i * .7f + k * .35f, y = .16f + .15f + k * .3f;
                    Bx(p, k == 0 ? CartBlue : Wood, At(side, .6f, y, cz), new Vector3(.6f, .3f, .66f));
                    Bx(p, Whitewash, At(side, .6f, y + .16f, cz), new Vector3(.52f, .03f, .58f));
                    for (int f = 0; f < 2; f++) Bl(p, Tin, At(side, .55f + f * .12f, y + .2f, cz), new Vector3(.3f, .07f, .12f), new Vector3(0, 30f * f, 0));
                }
        }

        static void Cooler(Transform p, int side, float z)
        {
            Bx(p, Sea, At(side, .55f, .16f + .25f, z), new Vector3(.5f, .5f, .8f));
            Bx(p, Whitewash, At(side, .55f, .16f + .53f, z), new Vector3(.52f, .06f, .82f));
            Bx(p, Iron, At(side, .55f, .16f + .58f, z), new Vector3(.05f, .03f, .3f));
        }

        static void IceCart(Transform p, int side, float z)
        {
            const float o = .9f;
            Bx(p, Whitewash, At(side, o, .16f + .7f, z), new Vector3(.72f, .7f, 1.25f));
            Bx(p, Sky, At(side, o, .16f + 1.07f, z), new Vector3(.76f, .05f, 1.3f));
            for (int s = -1; s <= 1; s += 2) Tu(p, Iron, At(side, o + s * .38f, .16f + .26f, z - .35f), new Vector3(.5f, .03f, .5f), new Vector3(0, 0, 90));
            Tu(p, Kaek, At(side, o, .16f + 1.25f, z + .3f), new Vector3(.16f, .18f, .16f));                  // the cone
            Bl(p, BougainPink, At(side, o, .16f + 1.5f, z + .3f), new Vector3(.3f, .28f, .3f));             // and its scoop
            Bl(p, Mint, At(side, o, .16f + 1.15f, z - .2f), new Vector3(.24f, .1f, .24f));
            Umbrella(p, side, o, z, Sky);
        }

        static void Bench(Transform p, int side, float z)
        {
            Bx(p, Wood, X(side, 4.95f, .58f, z), new Vector3(.5f, .06f, 1.6f));
            Bx(p, Wood, X(side, 5.18f, .9f, z), new Vector3(.06f, .4f, 1.6f));
            foreach (var dz in new[] { -.7f, .7f }) Bx(p, Iron, X(side, 4.98f, .37f, z + dz), new Vector3(.45f, .42f, .05f));
        }

        static void Boat(Transform set, Vector3 at, float yaw, int hull)
        {
            var b = Group(set, "Boat"); b.localPosition = at; b.localEulerAngles = new Vector3(0, yaw, 0);
            Bx(b, hull, new Vector3(0, .25f, 0), new Vector3(1.5f, .5f, 4f));
            Bx(b, hull, new Vector3(0, .25f, 2f), new Vector3(1.06f, .5f, 1.06f), new Vector3(0, 45, 0));
            Bx(b, Whitewash, new Vector3(0, .52f, 0), new Vector3(1.56f, .07f, 4.06f));
            Bx(b, Wood, new Vector3(0, .42f, -.3f), new Vector3(1.3f, .05f, 2.6f));
            Bx(b, Whitewash, new Vector3(0, .9f, -.9f), new Vector3(1.0f, .8f, 1.1f));
            Bx(b, hull, new Vector3(0, 1.33f, -.9f), new Vector3(1.1f, .06f, 1.2f));
            Bx(b, Wood, new Vector3(0, 2f, .7f), new Vector3(.08f, 3f, .08f));
            Piece(b, Shape.Pennant, AwnRed, new Vector3(.2f, 3.3f, .7f), new Vector3(.4f, .3f, 1f), new Vector3(0, 90, 90));
        }

        // ---------------------------------------------------------------- 2 the green market

        static void Market(Transform set, Transform detail, System.Random rnd, int layout, SignAt sign, List<GameObject> over)
        {
            foreach (int side in new[] { -1, 1 })
            {
                foreach (var lot in Lots(rnd, 6f, 2.4f))
                {
                    if (lot.y < 3.4f) { GardenWall(set, detail, rnd, side, lot.x, lot.y); continue; }
                    Arcade(set, detail, rnd, side, lot.x, lot.y, 7.2f + R(rnd) * 1.4f, sign);
                }
                // the pavement: stalls, sacks and heaps of melons all along
                for (float pz = 1.6f + R(rnd) * 1.5f; pz < 28.6f; pz += 3.6f + R(rnd) * 2.4f)
                {
                    double r = rnd.NextDouble();
                    if (r < .4) Stall(set, rnd, side, pz, .9f);
                    else if (r < .75) Sacks(set, side, pz, rnd);
                    else MelonHeap(set, side, pz, rnd);
                }
            }
            int[] shade = { Hedge, Cream, Apple, Cream };
            over.Add(Shade(set, 11f + layout * 4f, 6.9f, .45f, 2.6f, shade));
            over.Add(Shade(set, 25f - layout * 3f, 7.0f, .4f, 2.2f, shade));
        }

        /// A two-storey arcade: stone columns and round arches at the house front, the shops deep behind them, the upper floor
        /// over the arcade.
        static void Arcade(Transform set, Transform detail, System.Random rnd, int side, float z0, float w, float h, SignAt sign)
        {
            var wall = WallOf(rnd); var shut = ShutterOf(rnd);
            float zc = z0 + w * .5f; const float deep = 1.9f, ceil = 4.0f;
            Block(set, wall, X(side, Facade + deep + 3f, h * .5f, zc), new Vector3(6f, h, w - .02f));
            Block(set, wall, X(side, Facade + deep * .5f, (ceil + h) * .5f, zc), new Vector3(deep, h - ceil, w - .02f));
            Bx(set, WoodDark, X(side, Facade + deep * .5f, ceil - .04f, zc), new Vector3(deep, .08f, w - .04f));
            Bx(set, Lime, X(side, Facade + deep * .5f, .08f, zc), new Vector3(deep, .16f, w));
            Bx(set, Lime, At(side, .08f, h - .3f, zc), new Vector3(.16f, .16f, w));
            Block(set, wall, X(side, Facade + .12f, h + .35f, zc), new Vector3(.24f, .7f, w - .02f));
            Bx(set, Lime, At(side, .06f, h + .74f, zc), new Vector3(.42f, .1f, w));
            Bx(set, Lime, At(side, .05f, ceil + .1f, zc), new Vector3(.12f, .14f, w));
            int bays = Mathf.Max(2, Mathf.RoundToInt(w / 3.2f)); float bw = w / bays;
            for (int b = 0; b <= bays; b++)
            {
                float cz = Mathf.Clamp(z0 + b * bw, z0 + .22f, z0 + w - .22f);
                Bx(set, Lime, X(side, Facade + .2f, ceil * .5f, cz), new Vector3(.4f, ceil, .4f));
                Bx(set, Lime, X(side, Facade + .2f, .26f, cz), new Vector3(.52f, .2f, .52f));
            }
            float r = Mathf.Min(bw * .5f - .25f, 1.6f), spring = Mathf.Max(2.2f, ceil - .12f - r);
            for (int b = 0; b < bays; b++)
            {
                float bz = z0 + (b + .5f) * bw;
                Arch(set, side, Facade + .2f, bz, spring, r, Lime, .42f, .22f, false);
                foreach (int s in new[] { -1, 1 }) Bx(set, Lime, X(side, Facade + .2f, spring - .06f, bz + s * r), new Vector3(.46f, .12f, .3f));   // the springers
                Window(set, detail, rnd, side, bz, ceil + .6f, shut, false);
                var at = ShopFront(set, rnd, side, bz, bw - .8f, deep);
                if (b == 0 || rnd.NextDouble() < .4) sign(set, at, side, null);
                if (bw > 2.4f && rnd.NextDouble() < .45) Stall(set, rnd, side, bz, -1.0f);
                else if (rnd.NextDouble() < .6) Sacks(set, side, bz, rnd, -1.0f);   // sacks of beans under the arcade
            }
            Roof(set, rnd, side, z0, w, h);
            if (rnd.NextDouble() < .45) Spill(detail, rnd, side, z0 + .5f, h + .7f, 2f + R(rnd) * 2f);
        }

        /// Three open sacks of beans and grain, `o` metres out from the house front (negative: under an arcade).
        static void Sacks(Transform p, int side, float z, System.Random rnd, float o = .75f)
        {
            int[] beans = { Saffron, Paprika, Olive, Cream, Earth, Orange };
            for (int i = 0; i < 3; i++)
            {
                float sz = z - .5f + i * .5f;
                Bl(p, Rope, At(side, o, .16f + .26f, sz), new Vector3(.4f, .52f, .4f));
                Tu(p, Earth, At(side, o, .16f + .5f, sz), new Vector3(.3f, .02f, .3f));
                Bl(p, beans[rnd.Next(beans.Length)], At(side, o, .16f + .51f, sz), new Vector3(.28f, .09f, .28f));
            }
        }

        static void MelonHeap(Transform p, int side, float z, System.Random rnd)
        {
            for (int i = 0; i < 4; i++) Bl(p, Melon, At(side, .6f + (i % 2) * .4f, .16f + .2f, z - .6f + i * .4f), new Vector3(.44f, .38f, .54f), new Vector3(0, R(rnd) * 90f, 0));
            for (int i = 0; i < 2; i++) Bl(p, Melon, At(side, .8f, .16f + .52f, z - .3f + i * .6f), new Vector3(.42f, .36f, .52f));
            Bl(p, Tomato, At(side, 1.05f, .16f + .12f, z + 1.0f), new Vector3(.3f, .24f, .3f));
        }

        // ---------------------------------------------------------------- 3 the lantern bazaar

        static void Bazaar(Transform set, Transform detail, System.Random rnd, int layout, SignAt sign, List<GameObject> over)
        {
            const float pier = 3.8f, roof = 4.1f;
            foreach (int side in new[] { -1, 1 })
            {
                foreach (var lot in Lots(rnd, 3.6f, 1.6f))
                {
                    if (lot.y < 3.4f) { GardenWall(set, detail, rnd, side, lot.x, lot.y); continue; }
                    BazaarHouse(set, detail, rnd, side, lot.x, lot.y, 8f + R(rnd) * 3f, sign);
                }
                // the covered walk: piers at the kerb side of the pavement, pointed arches between them, a roof of cloth
                for (int k = 0; k < 8; k++)
                {
                    float pz = 1.875f + k * 3.75f;
                    Bx(set, StoneWarm, X(side, pier, 1.85f, pz), new Vector3(.32f, 3.7f, .32f));
                    Bx(set, Lime, X(side, pier, .26f, pz), new Vector3(.42f, .2f, .42f));
                    Bx(set, Lime, X(side, pier, 2.22f, pz), new Vector3(.42f, .14f, .42f));
                    Bx(set, WoodDark, X(side, (pier + Facade) * .5f, roof - .2f, pz), new Vector3(Facade - pier + .1f, .18f, .2f));
                    Pendant(set, X(side, 4.6f, roof - .75f, pz), .4f);
                    if (rnd.NextDouble() < .55)
                    {   // a carpet hung on the pier
                        int c = rnd.NextDouble() < .5 ? CarpetRed : CarpetBlue;
                        Bx(set, c, X(side, pier - .18f, 1.45f, pz), new Vector3(.03f, 1.6f, .95f));
                        Bx(set, Gold, X(side, pier - .2f, 1.45f, pz), new Vector3(.01f, 1.4f, .75f));
                        Bx(set, c == CarpetRed ? CarpetBlue : CarpetRed, X(side, pier - .21f, 1.45f, pz), new Vector3(.01f, 1.2f, .6f));
                        Bx(set, Gold, X(side, pier - .22f, 1.45f, pz), new Vector3(.01f, .3f, .3f), new Vector3(45, 0, 0));
                    }
                    if (k < 7)
                    {
                        float az = pz + 1.875f;
                        Arch(set, side, pier, az, 2.25f, 1.4f, StoneWarm, .3f, .2f, true);
                        Pendant(detail, X(side, 4.95f, roof - .7f, az - .9f), .35f);
                        Pendant(detail, X(side, 4.95f, roof - .7f, az + .9f), .35f);
                        if (rnd.NextDouble() < .35) Scooter(set, side, az, rnd);
                        else if (rnd.NextDouble() < .5) CopperStack(set, side, az, rnd);
                        else SpiceSacks(set, side, az, rnd);
                    }
                }
                Bx(set, WoodDark, X(side, (pier - .15f + Facade - .15f) * .5f, roof, 15f), new Vector3(Facade - pier, .08f, 30f));
                int[] cloth = { CarpetRed, Saffron, CarpetBlue, Gold, ClothPink, AwnTeal };
                for (int i = 0; i < 12; i++) Bx(set, cloth[(i + layout + (side > 0 ? 2 : 0)) % cloth.Length], X(side, (pier - .15f + Facade - .15f) * .5f, roof - .06f, 1.25f + i * 2.5f), new Vector3(Facade - pier - .04f, .02f, 2.46f));
            }
            int[] shades = { CarpetRed, Saffron, CarpetBlue, Gold, ClothPink };
            over.Add(Shade(set, 8f + layout * 3f, 7.4f, .5f, 2.4f, shades));
            over.Add(Shade(set, 21f + layout * 2f, 7.5f, .45f, 2.0f, new[] { Saffron, CarpetBlue, AwnRed, Gold }));
        }

        static void BazaarHouse(Transform set, Transform detail, System.Random rnd, int side, float z0, float w, float h, SignAt sign)
        {
            var wall = WallOf(rnd); var shut = ShutterOf(rnd);
            float zc = z0 + w * .5f; const float D = 6f;
            Block(set, wall, X(side, Facade + D * .5f, h * .5f, zc), new Vector3(D, h, w - .02f));
            Block(set, wall, X(side, Facade + .15f, h + .4f, zc), new Vector3(.3f, .8f, w - .02f));
            Bx(set, Lime, At(side, .06f, h + .84f, zc), new Vector3(.42f, .1f, w));
            Bx(set, Lime, At(side, .08f, h - .3f, zc), new Vector3(.16f, .16f, w));
            for (int s = -1; s <= 1; s += 2) Bx(set, StoneWarm, At(side, .04f, h * .5f, z0 + (s < 0 ? .14f : w - .14f)), new Vector3(.08f, h, .28f));
            var at = ShopFront(set, rnd, side, zc, Mathf.Min(w - .6f, 3.6f));
            sign(set, at, side, null);
            for (float fy = 4.6f; fy + 2.2f < h - .4f; fy += 3f)
            {
                if (w >= 3.9f && rnd.NextDouble() < .4) { Mashrabiya(set, side, zc, fy); continue; }
                int n = w >= 4.4f ? 2 : 1;
                for (int i = 0; i < n; i++) Window(set, detail, rnd, side, z0 + w * (i + .5f) / n, fy, shut, false);
            }
            Roof(set, rnd, side, z0, w, h);
        }

        static void Scooter(Transform p, int side, float z, System.Random rnd)
        {
            const float o = 1.25f;   // parked on the pavement between the piers, along the street
            int[] paint = { Saffron, Tomato, CartBlue, AwnTeal };
            int c = paint[rnd.Next(paint.Length)];
            foreach (var dz in new[] { -.5f, .5f })
            {
                Tu(p, Iron, At(side, o, .16f + .26f, z + dz), new Vector3(.5f, .05f, .5f), new Vector3(0, 0, 90));
                Tu(p, Grey, At(side, o, .16f + .26f, z + dz), new Vector3(.18f, .06f, .18f), new Vector3(0, 0, 90));
            }
            Bx(p, c, At(side, o, .16f + .5f, z), new Vector3(.32f, .25f, 1.0f));
            Bx(p, Iron, At(side, o, .16f + .7f, z + .15f), new Vector3(.3f, .08f, .5f));
            Bx(p, Grey, At(side, o, .16f + .9f, z - .52f), new Vector3(.05f, .7f, .05f), new Vector3(-15, 0, 0));
            Bx(p, Iron, At(side, o, .16f + 1.22f, z - .6f), new Vector3(.6f, .04f, .04f));
            Bx(p, c, At(side, o, .16f + 1.0f, z + .45f), new Vector3(.45f, .4f, .45f));                     // the delivery box
            Bx(p, Gold, At(side, o + .23f, .16f + 1.0f, z + .45f), new Vector3(.01f, .14f, .3f));
        }

        static void CopperStack(Transform p, int side, float z, System.Random rnd)
        {
            for (int i = 0; i < 3; i++)
            {
                float s = .26f + R(rnd) * .12f, y = .16f + i * .22f;
                Tu(p, Copper, At(side, .6f, y + s * .4f, z - .3f + i * .1f), new Vector3(s * 2f, s * .4f, s * 2f));
                Bl(p, Copper, At(side, .6f, y + s * .82f, z - .3f + i * .1f), new Vector3(s * 1.8f, .1f, s * 1.8f));
            }
            Bl(p, Brass, At(side, .65f, .16f + .25f, z + .55f), new Vector3(.3f, .4f, .3f));
            Tu(p, Brass, At(side, .65f, .16f + .5f, z + .55f), new Vector3(.08f, .08f, .08f));
        }

        static void SpiceSacks(Transform p, int side, float z, System.Random rnd)
        {
            int[] spice = { Saffron, Paprika, Olive, Knafeh, Earth, Lemon };
            for (int i = 0; i < 3; i++)
            {
                float sz = z - .5f + i * .5f;
                Tu(p, Rope, At(side, .6f, .16f + .2f, sz), new Vector3(.42f, .2f, .42f));
                Bl(p, spice[rnd.Next(spice.Length)], At(side, .6f, .16f + .42f, sz), new Vector3(.38f, .34f, .38f));
            }
        }

        // ---------------------------------------------------------------- 4 the jasmine quarter

        static void JasmineQuarter(Transform set, Transform detail, System.Random rnd, int layout, SignAt sign)
        {
            foreach (int side in new[] { -1, 1 })
            {
                bool first = true;
                foreach (var lot in Lots(rnd, 7f, 3f))
                {
                    if (first && layout == 1 && side > 0 && lot.y >= 4.4f)
                    {   // a corner shop among the villas
                        var at = Townhouse(set, detail, rnd, side, lot.x, lot.y, 7.4f + R(rnd) * 1.2f, true, null);
                        if (at.HasValue) sign(set, at.Value, side, null);
                    }
                    else if (lot.y < 3.4f) GardenWall(set, detail, rnd, side, lot.x, lot.y);
                    else Villa(set, detail, rnd, side, lot.x, lot.y);
                    first = false;
                }
                // street trees in round planters, benches and pots of flowers
                for (float tz = 3.5f + R(rnd) * 2f; tz < 28f; tz += 7f + R(rnd) * 2f)
                {
                    Tu(set, Lime, X(side, 4.7f, .16f + .25f, tz), new Vector3(.9f, .25f, .9f));
                    Tu(set, Earth, X(side, 4.7f, .16f + .51f, tz), new Vector3(.8f, .01f, .8f));
                    Tree(set, X(side, 4.7f, .16f, tz), 2.7f + R(rnd) * .6f, 1.5f, rnd.NextDouble() < .3 ? Bougain : LeafDark, Leaf, rnd);
                    if (rnd.NextDouble() < .5) PotGroup(detail, rnd, side, tz + 3.2f);
                }
            }
        }

        static void Villa(Transform set, Transform detail, System.Random rnd, int side, float z0, float w)
        {
            var wall = WallOf(rnd); var shut = ShutterOf(rnd);
            float zc = z0 + w * .5f;
            // the garden wall with its gate
            const float gate = 1.5f;
            float gz = zc + (R(rnd) - .5f) * Mathf.Max(0, w - 4.5f) * .5f;
            float g0 = gz - gate * .5f - .3f, g1 = gz + gate * .5f + .3f;
            foreach (var seg in new[] { new Vector2(z0, g0), new Vector2(g1, z0 + w) })
            {
                float len = seg.y - seg.x; if (len < .1f) continue;
                float c = (seg.x + seg.y) * .5f;
                Block(set, wall, X(side, Facade + .2f, 1.0f, c), new Vector3(.4f, 2.0f, len - .02f));
                Bx(set, Lime, X(side, Facade + .2f, 2.06f, c), new Vector3(.5f, .12f, len));
                int n = Mathf.Max(2, (int)(len / .32f));
                for (int i = 0; i < n; i++)
                {   // jasmine along the top of the wall
                    float zz = seg.x + (i + .5f) * len / n;
                    Bl(detail, i % 3 == 1 ? Leaf : Jasmine, X(side, Facade + .1f + R(rnd) * .2f, 2.2f + R(rnd) * .1f, zz), Vector3.one * (.22f + R(rnd) * .1f));
                }
            }
            foreach (int s in new[] { -1, 1 })
            {
                Bx(set, Lime, X(side, Facade + .2f, 1.25f, gz + s * (gate * .5f + .15f)), new Vector3(.5f, 2.5f, .3f));
                Bl(set, Brass, X(side, Facade + .2f, 2.62f, gz + s * (gate * .5f + .15f)), Vector3.one * .22f);
            }
            for (int i = -3; i <= 3; i++) Bx(set, Iron, X(side, Facade + .2f, 1.0f, gz + i * .2f), new Vector3(.04f, 1.9f, .04f));
            foreach (float gy in new[] { .3f, 1.0f, 1.8f }) Bx(set, Iron, X(side, Facade + .2f, gy, gz), new Vector3(.04f, .04f, gate));
            Arch(set, side, Facade + .2f, gz, 1.95f, gate * .5f, Iron, .04f, .04f, false);
            Spill(detail, rnd, side, gz - gate * .5f - .3f, 2.45f, 1.6f + R(rnd));
            // the garden: a lawn and trees
            Bx(set, Hedge, X(side, Facade + 2.3f, .18f, zc), new Vector3(3.8f, .04f, w - .1f));
            int trees = w > 8f ? 2 : 1;
            for (int t = 0; t < trees; t++)
            {
                var foot = X(side, Facade + 1.5f + R(rnd) * 1.2f, .2f, z0 + w * (t + .5f) / trees + (R(rnd) - .5f));
                if (rnd.NextDouble() < .25) Bl(set, LeafDark, foot + Vector3.up * 2.4f, new Vector3(1f, 4.6f, 1f));   // a cypress
                else
                {
                    Tree(set, foot, 2.8f + R(rnd), 2.4f, LeafDark, Leaf, rnd);
                    if (rnd.NextDouble() < .4) for (int f = 0; f < 6; f++) Bl(detail, Lemon, foot + new Vector3((R(rnd) - .5f) * 1.6f, 3.1f + R(rnd) * 1.2f, (R(rnd) - .5f) * 1.6f), Vector3.one * .16f);
                }
            }
            // the villa behind it
            float vx = Facade + 4.2f, vd = 7f, vh = 6.6f + R(rnd), vw = w - 1.4f;
            Block(set, wall, X(side, vx + vd * .5f, vh * .5f, zc), new Vector3(vd, vh, vw));
            Bx(set, Lime, X(side, vx - .06f, vh - .25f, zc), new Vector3(.14f, .14f, vw));
            Bx(set, TileRoof, X(side, vx - .3f, vh + .06f, zc), new Vector3(1.0f, .1f, vw + .5f), new Vector3(0, 0, side * 22f));
            Bx(set, Lime, X(side, vx - .04f, .3f, zc), new Vector3(.08f, .6f, vw));
            int cols = Mathf.Max(2, Mathf.FloorToInt(vw / 1.9f)); float step = vw / cols;
            for (int floor = 0; floor < 2; floor++)
                for (int i = 0; i < cols; i++)
                {
                    float wz = zc - vw * .5f + step * (i + .5f);
                    if (floor == 0 && Mathf.Abs(wz - zc) < step * .6f) continue;   // the door's place
                    SquareWindow(set, side, vx, wz, floor == 0 ? 1.0f : 3.95f, .9f, 1.25f, shut, rnd.NextDouble() < .3, Lime);
                }
            Block(set, shut, X(side, vx - .05f, 1.25f, zc), new Vector3(.06f, 2.2f, 1.1f));
            Bx(set, Lime, X(side, vx - .03f, 1.3f, zc), new Vector3(.06f, 2.45f, 1.4f));
            Bx(set, Lime, X(side, vx - .3f, .26f, zc), new Vector3(.6f, .12f, 1.6f));
            // the balcony over the door, with pots and jasmine
            Bx(set, Lime, X(side, vx - .45f, 3.6f, zc), new Vector3(.9f, .12f, 2.4f));
            Bx(set, Iron, X(side, vx - .87f, 4.5f, zc), new Vector3(.04f, .04f, 2.4f));
            for (int i = 0; i <= 10; i++) Bx(set, Iron, X(side, vx - .87f, 4.08f, zc - 1.2f + i * .24f), new Vector3(.025f, .82f, .025f));
            for (int p = 0; p < 2; p++) Pot(detail, rnd, side, -(vx - Facade - .5f), 3.66f, zc - .6f + p * 1.2f, .13f);
            for (int i = 0; i < 8; i++) Bl(detail, i % 2 == 0 ? Jasmine : Leaf, X(side, vx - .05f - R(rnd) * .15f, vh - .3f - i * .4f, z0 + .95f + (R(rnd) - .5f) * .3f), Vector3.one * (.32f + R(rnd) * .12f));
        }

        // ---------------------------------------------------------------- 5 the stone steps

        static void Steps(Transform set, Transform detail, System.Random rnd, int layout, SignAt sign)
        {
            const float deep = 5.5f, t1 = 3.2f, t2 = 6.4f;
            foreach (int side in new[] { -1, 1 })
            {
                // the slope behind: two terraces of earth and stone
                Bx(set, Earth, X(side, Facade + deep + 3.5f, t1 * .5f, 15f), new Vector3(7f, t1, 30.02f));
                Bx(set, StoneWarm, X(side, Facade + deep + 7f, t1 + .2f, 15f), new Vector3(.2f, .4f, 30.02f));
                Bx(set, Earth, X(side, Facade + deep + 10.5f, t2 * .5f, 15f), new Vector3(7f, t2, 30.02f));
                // the first row at the street, with stairs climbing between some houses
                float z = 0; bool alley = false;
                while (30f - z > 3.4f)
                {
                    float rest = 30f - z;
                    if (z > 0 && !alley && rest > 6f && rnd.NextDouble() < .45) { StairAlley(set, detail, rnd, side, z, 1.8f, deep, t1); z += 1.8f; alley = true; continue; }
                    alley = false;
                    float w = Mathf.Min(rest, 4f + R(rnd) * 2.5f);
                    if (rest - w < 3.4f) w = rest <= 7.7f ? rest : rest - 3.6f;
                    StoneHouse(set, detail, rnd, side, z, w, 5.2f + R(rnd) * 2.6f, deep, w >= 3.8f && rnd.NextDouble() < .4, sign);
                    z += w;
                }
                if (30f - z > .05f) GardenWall(set, detail, rnd, side, z, 30f - z);
                // the rows up the slope
                SlopeRow(set, rnd, side, Facade + deep + 1f, t1, 4.5f, 3.5f, 2f);
                SlopeRow(set, rnd, side, Facade + deep + 8f, t2, 4.5f, 3f, 1.6f);
                for (int i = 0; i < 3; i++) OliveTree(set, X(side, Facade + deep + .5f + R(rnd) * .4f, t1, 4f + i * 10f + R(rnd) * 3f), 2.6f + R(rnd), rnd);
                // jars and an olive tree in a planter on the pavement
                for (float pz = 3f + R(rnd) * 4f; pz < 28f; pz += 8f + R(rnd) * 5f)
                {
                    if (rnd.NextDouble() < .55)
                        for (int j = 0; j < 3; j++) Jar(detail, At(side, .35f + (j % 2) * .3f, .16f, pz + j * .38f), .45f + R(rnd) * .2f);
                    else
                    {
                        Bx(set, StoneWarm, X(side, 4.95f, .16f + .3f, pz), new Vector3(.9f, .6f, .9f));
                        OliveTree(set, X(side, 4.95f, .76f, pz), 1.6f + R(rnd) * .4f, rnd);
                    }
                }
            }
        }

        static void StoneHouse(Transform set, Transform detail, System.Random rnd, int side, float z0, float w, float h, float deep, bool shop, SignAt sign)
        {
            var wall = WallOf(rnd); var shut = ShutterOf(rnd);
            float zc = z0 + w * .5f;
            Block(set, wall, X(side, Facade + deep * .5f, h * .5f, zc), new Vector3(deep, h, w - .02f));
            Block(set, wall, X(side, Facade + .12f, h + .3f, zc), new Vector3(.24f, .6f, w - .02f));
            Bx(set, StoneWarm, At(side, .05f, h + .62f, zc), new Vector3(.36f, .08f, w));
            for (float y = .55f; y < h - .2f; y += .5f) Bx(set, Lime, At(side, .012f, y, zc), new Vector3(.025f, .035f, w - .04f));   // the stone courses
            for (int s = -1; s <= 1; s += 2) Bx(set, StoneWarm, At(side, .03f, h * .5f, z0 + (s < 0 ? .2f : w - .2f)), new Vector3(.06f, h, .4f));
            if (shop)
            {
                var at = ShopFront(set, rnd, side, zc, Mathf.Min(w - 1f, 3.4f));
                sign(set, at, side, null);
                for (int k = 0; k < 2; k++) for (int i = 0; i < 3 - k; i++)
                        Bx(set, Tin, At(side, .45f, .16f + .17f + k * .34f, zc - w * .5f + .35f + i * .36f + k * .18f), new Vector3(.32f, .32f, .32f));
            }
            else
            {
                Door(set, detail, rnd, side, w > 4.6f ? zc - .9f : zc, shut);
                if (w > 4.6f) Window(set, detail, rnd, side, zc + 1.25f, 1.0f, shut, true);
                if (rnd.NextDouble() < .6) Jar(detail, At(side, .3f, .16f, zc + (w > 4.6f ? -.1f : .9f)), .55f);
            }
            if (h > 6f) Window(set, detail, rnd, side, zc, 3.7f, shut, false);
            Roof(set, rnd, side, z0, w, h);
        }

        /// Stairs climbing from the pavement between two houses up to the first terrace, with a railing, pots and an arch.
        static void StairAlley(Transform set, Transform detail, System.Random rnd, int side, float z0, float wa, float deep, float top)
        {
            float zc = z0 + wa * .5f; const int n = 10; float run = deep / n, rise = (top - .16f) / n;
            for (int k = 0; k < n; k++)
            {
                float h = .16f + (k + 1) * rise;
                Bx(set, StoneWarm, X(side, Facade + run * (k + .5f), h * .5f, zc), new Vector3(run + .01f, h, wa - .02f));
                Bx(set, Lime, X(side, Facade + run * k + .03f, h + .005f, zc), new Vector3(.06f, .01f, wa - .02f));
                if (k % 3 == 1) Pot(detail, rnd, side, -(run * (k + .5f)), h, z0 + .3f, .14f);
            }
            for (int k = 0; k <= n; k += 2) Bx(set, Iron, X(side, Facade + run * k, .16f + k * rise + .45f, z0 + wa - .1f), new Vector3(.03f, .9f, .03f));
            float ang = Mathf.Atan2(top - .16f, deep) * Mathf.Rad2Deg, rail = Mathf.Sqrt(deep * deep + (top - .16f) * (top - .16f));
            Bx(set, Iron, X(side, Facade + deep * .5f, .16f + (top - .16f) * .5f + .9f, z0 + wa - .1f), new Vector3(rail, .04f, .04f), new Vector3(0, 0, side * ang));
            Arch(set, side, Facade + .1f, zc, 2.7f, wa * .5f, Lime, .3f, .2f, false);
            Bx(set, Lime, X(side, Facade + .1f, 3.7f, zc), new Vector3(.3f, .25f, wa + .2f));
            Lantern(set, side, zc, 3.1f);
        }

        /// A row of small houses up the slope, their fronts at |x| = face, standing on the terrace at height y0.
        static void SlopeRow(Transform set, System.Random rnd, int side, float face, float y0, float depth, float hMin, float hSpread)
        {
            float z = R(rnd) * 1.5f;
            while (z < 28.5f)
            {
                float w = Mathf.Min(30f - z, 3.6f + R(rnd) * 2.4f), h = hMin + R(rnd) * hSpread, zc = z + w * .5f;
                var wall = WallOf(rnd); var shut = ShutterOf(rnd);
                Block(set, wall, X(side, face + depth * .5f, y0 + h * .5f, zc), new Vector3(depth, h, w - .1f));
                Bx(set, StoneWarm, X(side, face - .05f, y0 + h + .06f, zc), new Vector3(.3f, .12f, w - .1f));
                SquareWindow(set, side, face, zc + (w > 4.5f ? .9f : 0), y0 + 1.1f, .8f, 1f, shut, rnd.NextDouble() < .3, Lime);
                if (w > 4.5f) Block(set, shut, X(side, face - .03f, y0 + 1.05f, zc - .9f), new Vector3(.05f, 2.1f, 1.0f));
                if (rnd.NextDouble() < .5)
                {   // a black water tank on the roof
                    Tu(set, TankBlack, X(side, face + depth * .5f, y0 + h + .55f, zc), new Vector3(.9f, .45f, .9f));
                    Bl(set, TankBlack, X(side, face + depth * .5f, y0 + h + 1.0f, zc), new Vector3(.9f, .2f, .9f));
                }
                z += w + .3f + R(rnd) * 1.2f;
            }
        }
    }
}
