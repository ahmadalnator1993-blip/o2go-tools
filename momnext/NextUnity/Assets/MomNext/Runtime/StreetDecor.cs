using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MomNext
{
    /// The street's look, round v5 (Ahmad 19 Dec: "their street and buildings look much nicer than ours"): an old
    /// Levantine neighbourhood of our own. Pastel-plastered and limestone houses of different heights with arched doors
    /// and windows, painted wooden shutters, wooden lattice bay windows, iron-rail balconies with pots of basil and
    /// geraniums, bougainvillea spilling down the walls, brass lanterns, little shops with striped awnings and crates of
    /// fruit, a ka'ek cart and a sweets cart, water tanks and dishes on the roofs, painted lane marks, bunting and string
    /// lights across the street. No real place and no other game's street: only the feeling of an old Arab lane.
    ///
    /// Built from simple shapes when the scene is generated (Editor/HaraSceneBuilder.cs), never at run time. Small pieces
    /// share one palette material (a 32 px texture of colour cells: every piece's UVs point at its cell), walls and
    /// shutters use the district materials Districts.cs repaints, and every chunk is merged into one mesh per material,
    /// so a 30 m chunk stays a few dozen draw calls. Plants and flowers go under a StreetDecorDetail root that the lowest
    /// quality tier switches off.
    ///
    /// Gameplay space is untouched: everything stands beside the road (|x| above 3.6 m) or high over it (string lights and
    /// bunting from 6.3 m up, which fade like the other overhead decor), except the flat lane paint on the road.
    public static class StreetDecor
    {
        /// The house fronts stand on this line (|x|), facing the lane; KitBuilder's houses use the same.
        public const float Facade = 5.45f;

        public sealed class Kit
        {
            public Material Atlas;              // the palette material (AtlasPixels)
            public Material Glow;               // lantern and bulb glass: named LampGlow, so Weather brightens it at dusk
            public Material Glass;              // window glass: named Glass, so Weather lights the windows at night
            public Material[] Plaster, Shutter; // plaster_v0.., shutter_v0..: Districts.cs gives each quarter its own colours
        }
        /// The materials the builders draw with; the scene builder sets it before building the street.
        public static Kit Use;

        // ---------- the palette (8 x 8 cells of 4 px on a 32 px texture) ----------
        public const int Cream = 0, Lime = 1, Iron = 2, WoodDark = 3, Wood = 4, Leaf = 5, LeafDark = 6, Bougain = 7, BougainPink = 8,
            Geranium = 9, Jasmine = 10, Terracotta = 11, Brass = 12, Orange = 13, Tomato = 14, Lemon = 15, Apple = 16, Aubergine = 17,
            AwnRed = 18, AwnCream = 19, AwnTeal = 20, AwnYellow = 21, Kaek = 22, TankBlack = 23, TankWhite = 24, Grey = 25,
            ClothBlue = 26, ClothYellow = 27, ClothPink = 28, Paint = 29, Gutter = 30, Interior = 31, CartBlue = 32, SweetPink = 33,
            Pistachio = 34, Grape = 35, Melon = 36, Mint = 37, Sky = 38, Lilac = 39, Knafeh = 40,
            // round v5 (rush6): the quarters' own colours (DistrictLookBuild.cs)
            Sea = 41, SeaDeep = 42, Sand = 43, Whitewash = 44, PalmTrunk = 45, PalmLeaf = 46, Copper = 47, CarpetRed = 48, CarpetBlue = 49,
            Saffron = 50, Paprika = 51, Olive = 52, OliveLeaf = 53, Tin = 54, Clay = 55, Net = 56, BoatRed = 57, Hedge = 58, Gold = 59,
            StoneWarm = 60, Earth = 61, Rope = 62, TileRoof = 63;
        public const int Grid = 8, Cell = 4, AtlasSize = Grid * Cell;
        static readonly uint[] Hex =
        {
            0xF4EEDF, 0xE3CFA8, 0x2F2B29, 0x6A4226, 0xA86F3D, 0x4F9B3A, 0x2E6A2C, 0xD3237A, 0xEF72AC,
            0xDA3530, 0xFBF8EF, 0xC4623A, 0xCFA444, 0xF28A1C, 0xC9302A, 0xF4C834, 0x8CC43C, 0x5A2C6E,
            0xD9473B, 0xF4EAD3, 0x1FA89B, 0xF2B43A, 0xC88A44, 0x2B2B2F, 0xEAE8E0, 0xC7CACD,
            0x3F80D8, 0xF6D24A, 0xF28EB6, 0xF3F1EA, 0x9C8F7C, 0x3A2A22, 0x2E6EB8, 0xE96C8C,
            0xA9C76A, 0x6E2F5E, 0x3C8F3A, 0x9ED8C2, 0x9CCBEA, 0xC2A7E0, 0xE9822A,
            0x2F8FC4, 0x1F6E9E, 0xEBD7A8, 0xFAFAF5, 0x8A6A45, 0x3E8E3A, 0xC26A33, 0x9E2A2B, 0x2B3F7A,
            0xE8A317, 0xB8361E, 0x6B7A3A, 0x8C9C6A, 0xC9CED2, 0xC98A5A, 0x4E8C7A, 0xC8402E, 0x3B7A34, 0xE3B44A,
            0xD8C29A, 0xA88B66, 0xD9C79E, 0xB24E2E,
        };
        static readonly int[] Fruits = { Orange, Tomato, Lemon, Apple, Aubergine, Grape, Orange, Tomato };
        static readonly int[] Awnings = { AwnRed, AwnTeal, AwnYellow, CartBlue, Bougain };
        static readonly int[] Flags = { AwnRed, AwnYellow, AwnTeal, Cream, ClothBlue, BougainPink, Apple, Orange };
        static readonly int[] Goods = { Orange, Lemon, Apple, Tomato, ClothBlue, ClothPink, Kaek, Pistachio, Cream, AwnTeal };

        public static Color32 Colour(int cell) { uint h = Hex[Mathf.Clamp(cell, 0, Hex.Length - 1)]; return new Color32((byte)(h >> 16), (byte)(h >> 8), (byte)h, 255); }

        /// The palette texture's pixels (bottom row first, as Texture2D.SetPixels32 wants them).
        public static Color32[] AtlasPixels()
        {
            var p = new Color32[AtlasSize * AtlasSize];
            for (int y = 0; y < AtlasSize; y++)
                for (int x = 0; x < AtlasSize; x++)
                {
                    int cell = (y / Cell) * Grid + x / Cell;
                    p[y * AtlasSize + x] = Colour(cell < Hex.Length ? cell : Cream);
                }
            return p;
        }

        static Vector2 CellUV(int cell) => new Vector2((cell % Grid + .5f) / Grid, (cell / Grid + .5f) / Grid);

        // ---------- meshes: low-poly shapes, sized like Unity's primitives (box 1, ball diameter 1, tube 1 wide and 2 tall) ----------
        public enum Shape { Box, Ball, Tube, Pennant }
        static readonly Dictionary<int, Mesh> _meshes = new Dictionary<int, Mesh>();

        /// Forget the cached meshes (each scene build starts clean).
        public static void Reset() { _meshes.Clear(); }

        static Mesh Get(Shape s, int cell)
        {
            int key = (int)s * 1000 + cell;
            if (_meshes.TryGetValue(key, out var m) && m != null) return m;
            m = Build(s, cell >= 0, cell >= 0 ? CellUV(cell) : Vector2.zero);
            m.name = "decor_" + s + "_" + cell;
            return _meshes[key] = m;
        }

        static Mesh Build(Shape s, bool flat, Vector2 uvAll)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var tr = new List<int>();
            switch (s)
            {
                case Shape.Box: BoxFaces(v, n, uv, tr, Vector3.one, false); break;
                case Shape.Ball:
                    {
                        const int rings = 5, segs = 7;   // 48 vertices: plenty for a flower or a fruit
                        for (int r = 0; r <= rings; r++)
                            for (int k = 0; k <= segs; k++)
                            {
                                float th = Mathf.PI * r / rings, ph = 2 * Mathf.PI * k / segs;
                                var d = new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
                                v.Add(d * .5f); n.Add(d); uv.Add(new Vector2((float)k / segs, 1f - (float)r / rings));
                            }
                        for (int r = 0; r < rings; r++)
                            for (int k = 0; k < segs; k++)
                            {
                                int a = r * (segs + 1) + k, b = a + 1, c = a + segs + 1, d = c + 1;
                                tr.Add(a); tr.Add(b); tr.Add(d); tr.Add(a); tr.Add(d); tr.Add(c);
                            }
                        break;
                    }
                case Shape.Tube:
                    {
                        const int segs = 8;
                        for (int k = 0; k <= segs; k++)
                        {
                            float ph = 2 * Mathf.PI * k / segs; var d = new Vector3(Mathf.Cos(ph), 0, Mathf.Sin(ph));
                            v.Add(d * .5f + Vector3.up); n.Add(d); uv.Add(new Vector2((float)k / segs, 1));
                            v.Add(d * .5f + Vector3.down); n.Add(d); uv.Add(new Vector2((float)k / segs, 0));
                        }
                        for (int k = 0; k < segs; k++)
                        {
                            int a = k * 2, c = a + 1, b = a + 2, d = a + 3;   // a top, c bottom; b, d the next column
                            tr.Add(a); tr.Add(b); tr.Add(d); tr.Add(a); tr.Add(d); tr.Add(c);
                        }
                        foreach (int cap in new[] { 1, -1 })
                        {
                            int centre = v.Count; v.Add(new Vector3(0, cap, 0)); n.Add(Vector3.up * cap); uv.Add(new Vector2(.5f, .5f));
                            for (int k = 0; k <= segs; k++)
                            {
                                float ph = 2 * Mathf.PI * k / segs;
                                v.Add(new Vector3(Mathf.Cos(ph) * .5f, cap, Mathf.Sin(ph) * .5f)); n.Add(Vector3.up * cap); uv.Add(new Vector2(.5f + Mathf.Cos(ph) * .5f, .5f + Mathf.Sin(ph) * .5f));
                            }
                            for (int k = 0; k < segs; k++)
                            {
                                int r0 = centre + 1 + k, r1 = r0 + 1;
                                if (cap > 0) { tr.Add(centre); tr.Add(r1); tr.Add(r0); } else { tr.Add(centre); tr.Add(r0); tr.Add(r1); }
                            }
                        }
                        break;
                    }
                case Shape.Pennant:
                    {   // a flat triangle hanging point down, seen from both sides along the street
                        var p0 = new Vector3(-.5f, .5f, 0); var p1 = new Vector3(.5f, .5f, 0); var p2 = new Vector3(0, -.5f, 0);
                        v.Add(p0); v.Add(p1); v.Add(p2); for (int i = 0; i < 3; i++) n.Add(Vector3.back);
                        v.Add(p0); v.Add(p1); v.Add(p2); for (int i = 0; i < 3; i++) n.Add(Vector3.forward);
                        uv.Add(new Vector2(0, 1)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(.5f, 0)); uv.Add(new Vector2(0, 1)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(.5f, 0));
                        tr.Add(0); tr.Add(1); tr.Add(2); tr.Add(3); tr.Add(5); tr.Add(4);
                        break;
                    }
            }
            if (flat) for (int i = 0; i < uv.Count; i++) uv[i] = uvAll;
            var m = new Mesh();
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(tr, 0); m.RecalculateBounds();
            return m;
        }

        /// Six faces of a box of this size, centred; with metres the UVs are in metres (tiled textures keep their scale).
        static void BoxFaces(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> tr, Vector3 size, bool metres)
        {
            Vector3 h = size * .5f;
            void Face(Vector3 c, Vector3 a, Vector3 b, Vector3 normal, float la, float lb)
            {
                if (!metres) { la = 1; lb = 1; }
                int i = v.Count;
                v.Add(c - a - b); v.Add(c + a - b); v.Add(c + a + b); v.Add(c - a + b);
                uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(la, 0)); uv.Add(new Vector2(la, lb)); uv.Add(new Vector2(0, lb));
                for (int k = 0; k < 4; k++) n.Add(normal);
                tr.Add(i); tr.Add(i + 2); tr.Add(i + 1); tr.Add(i); tr.Add(i + 3); tr.Add(i + 2);
            }
            Face(new Vector3(0, h.y, 0), new Vector3(h.x, 0, 0), new Vector3(0, 0, h.z), Vector3.up, size.x, size.z);
            Face(new Vector3(0, -h.y, 0), new Vector3(0, 0, h.z), new Vector3(h.x, 0, 0), Vector3.down, size.z, size.x);
            Face(new Vector3(h.x, 0, 0), new Vector3(0, 0, h.z), new Vector3(0, h.y, 0), Vector3.right, size.z, size.y);
            Face(new Vector3(-h.x, 0, 0), new Vector3(0, h.y, 0), new Vector3(0, 0, h.z), Vector3.left, size.y, size.z);
            Face(new Vector3(0, 0, h.z), new Vector3(0, h.y, 0), new Vector3(h.x, 0, 0), Vector3.forward, size.y, size.x);
            Face(new Vector3(0, 0, -h.z), new Vector3(h.x, 0, 0), new Vector3(0, h.y, 0), Vector3.back, size.x, size.y);
        }

        // ---------- pieces ----------
        static GameObject Node(Transform parent, string name, Mesh mesh, Material m, Vector3 pos, Vector3 scale, Vector3 euler)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localEulerAngles = euler; g.transform.localScale = scale;
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            g.AddComponent<MeshRenderer>().sharedMaterial = m;
            return g;
        }

        /// A small piece in a palette colour.
        public static GameObject Piece(Transform parent, Shape s, int cell, Vector3 pos, Vector3 scale, Vector3 euler = default)
            => Node(parent, s.ToString(), Get(s, cell), Use.Atlas, pos, scale, euler);

        /// A piece in its own material (glass, lamp glow), with ordinary UVs.
        public static GameObject Lit(Transform parent, Material m, Shape s, Vector3 pos, Vector3 scale, Vector3 euler = default)
            => Node(parent, s.ToString(), Get(s, -1), m, pos, scale, euler);

        /// A box whose texture keeps its size in metres (plaster walls, shutters).
        public static GameObject Block(Transform parent, Material m, Vector3 centre, Vector3 size)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var tr = new List<int>();
            BoxFaces(v, n, uv, tr, size, true);
            var mesh = new Mesh { name = "block" };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(tr, 0); mesh.RecalculateBounds();
            return Node(parent, "Block", mesh, m, centre, Vector3.one, Vector3.zero);
        }

        /// A point on the house front of this side: `o` metres out from the wall toward the road.
        public static Vector3 At(int side, float o, float y, float z) => new Vector3(side * (Facade - o), y, z);

        /// A round disc set flat on the wall (the head of an arch, a window's round top).
        internal static void Disc(Transform p, Material m, int cell, Vector3 at, float radius, float depth)
        {
            var scale = new Vector3(radius * 2, depth * .5f, radius * 2); var euler = new Vector3(0, 0, 90);
            if (m != null) Lit(p, m, Shape.Tube, at, scale, euler); else Piece(p, Shape.Tube, cell, at, scale, euler);
        }

        internal static float R(System.Random r) => (float)r.NextDouble();

        // ---------- a house of our own ----------
        /// One Levantine house, z0..z0+w along the street, h metres to the roof. With a shop the ground floor is an open
        /// shop with a striped awning and crates of fruit in front, and the return value is where its sign's text goes.
        public static Vector3? Townhouse(Transform chunk, Transform detail, System.Random rnd, int side, float z0, float w, float h, bool shop, List<float> busy)
        {
            var k = Use;
            var root = new GameObject("Townhouse").transform; root.SetParent(chunk, false);
            var wall = k.Plaster[rnd.Next(k.Plaster.Length)]; var shut = k.Shutter[rnd.Next(k.Shutter.Length)];
            float zc = z0 + w * .5f; const float D = 6f;
            Block(root, wall, new Vector3(side * (Facade + D * .5f), h * .5f, zc), new Vector3(D, h, w - .02f));
            Block(root, wall, new Vector3(side * (Facade + .15f), h + .4f, zc), new Vector3(.3f, .8f, w - .02f));   // parapet
            Piece(root, Shape.Box, Lime, At(side, .06f, h + .84f, zc), new Vector3(.42f, .1f, w));                // its coping
            Piece(root, Shape.Box, Lime, At(side, .08f, h - .3f, zc), new Vector3(.16f, .16f, w));                // cornice
            Piece(root, Shape.Box, Lime, At(side, .03f, .32f, zc), new Vector3(.1f, .64f, w));                    // stone plinth
            Piece(root, Shape.Box, Lime, At(side, .06f, 3.55f, zc), new Vector3(.14f, .14f, w));                  // band over the ground floor
            int row = 0;
            for (float y = .64f; y < h - .6f; y += .56f, row++)
            {   // corner stones, long and short in turn
                float qw = row % 2 == 0 ? .5f : .3f;
                Piece(root, Shape.Box, Lime, At(side, .025f, y + .25f, z0 + qw * .5f), new Vector3(.06f, .5f, qw));
                Piece(root, Shape.Box, Lime, At(side, .025f, y + .25f, z0 + w - qw * .5f), new Vector3(.06f, .5f, qw));
            }

            Vector3? sign = null;
            if (shop && w >= 3.6f)
            {
                float ow = Mathf.Min(w - 1.0f, 3.8f);
                sign = ShopFront(root, rnd, side, zc, ow);
                Stall(root, rnd, side, zc, .62f);
                if (busy != null) busy.Add(zc);
            }
            else
            {
                float dz = w > 4.4f ? zc - .9f : zc;
                Door(root, detail, rnd, side, dz, shut);
                if (w > 4.4f) Window(root, detail, rnd, side, zc + 1.25f, 1.0f, shut, true);
            }

            int n = Mathf.Max(1, Mathf.FloorToInt((w - .6f) / 2.1f)); float step = w / n;
            int floor = 0;
            for (float fy = 3.7f; fy + 2.4f < h - .5f; fy += 3f, floor++)
            {
                bool overShop = shop && floor == 0;   // the shop's sign is just under the first floor: nothing sticks out over it
                int bayAt = floor == (shop ? 1 : 0) && w >= 4.2f && rnd.NextDouble() < .45 ? n / 2 : -1;
                int balAt = !overShop && bayAt < 0 && rnd.NextDouble() < .45 ? rnd.Next(n) : -1;
                for (int i = 0; i < n; i++)
                {
                    float wz = z0 + step * (i + .5f);
                    if (i == bayAt) { Mashrabiya(root, side, wz, fy + .2f); continue; }
                    Window(root, detail, rnd, side, wz, fy + .55f, shut, false);
                    if (i == balAt) Balcony(root, detail, rnd, side, wz, fy, Mathf.Min(step - .15f, 2.6f));
                }
            }
            Roof(root, rnd, side, z0, w, h);
            if (rnd.NextDouble() < .55) Spill(detail, rnd, side, rnd.NextDouble() < .5 ? z0 + .55f : z0 + w - .55f, h + .75f, 2.2f + R(rnd) * 2.8f);
            return sign;
        }

        internal static void Window(Transform root, Transform detail, System.Random rnd, int side, float z, float yb, Material shut, bool ground)
        {
            var k = Use; const float hw = .45f, hr = 1.15f;
            // limestone surround with a round head, the glass, a mullion and a transom, the sill
            Piece(root, Shape.Box, Lime, At(side, .03f, yb + hr * .5f - .05f, z), new Vector3(.06f, hr + .1f, hw * 2 + .3f));
            Disc(root, null, Lime, At(side, .03f, yb + hr, z), hw + .15f, .06f);
            Lit(root, k.Glass, Shape.Box, At(side, .05f, yb + hr * .5f, z), new Vector3(.04f, hr, hw * 2));
            Disc(root, k.Glass, 0, At(side, .05f, yb + hr, z), hw, .04f);
            Piece(root, Shape.Box, Cream, At(side, .075f, yb + hr * .5f, z), new Vector3(.03f, hr, .05f));
            Piece(root, Shape.Box, Cream, At(side, .075f, yb + hr, z), new Vector3(.03f, .05f, hw * 2));
            Piece(root, Shape.Box, Lime, At(side, .1f, yb - .07f, z), new Vector3(.2f, .1f, hw * 2 + .35f));
            if (ground)
            {   // an iron grille on a street-level window
                for (int g = -2; g <= 2; g++) Piece(root, Shape.Box, Iron, At(side, .1f, yb + hr * .5f, z + g * .18f), new Vector3(.03f, hr, .03f));
                foreach (float gy in new[] { .3f, .8f }) Piece(root, Shape.Box, Iron, At(side, .1f, yb + gy, z), new Vector3(.03f, .03f, hw * 2));
                return;
            }
            if (rnd.NextDouble() < .22)
            {   // shutters closed over the glass (the round top still shows)
                Block(root, shut, At(side, .09f, yb + hr * .5f, z - hw * .5f), new Vector3(.05f, hr + .04f, hw - .02f));
                Block(root, shut, At(side, .09f, yb + hr * .5f, z + hw * .5f), new Vector3(.05f, hr + .04f, hw - .02f));
            }
            else
            {   // folded back flat against the wall
                Block(root, shut, At(side, .06f, yb + hr * .5f, z - hw - .26f), new Vector3(.05f, hr + .04f, .46f));
                Block(root, shut, At(side, .06f, yb + hr * .5f, z + hw + .26f), new Vector3(.05f, hr + .04f, .46f));
            }
            if (rnd.NextDouble() < .5) FlowerBox(detail, rnd, side, z, yb - .14f, hw * 2 + .15f);
        }

        internal static void Door(Transform root, Transform detail, System.Random rnd, int side, float z, Material paint)
        {
            const float hw = .6f, hr = 2.1f, y0 = .16f;
            Piece(root, Shape.Box, Lime, At(side, .03f, y0 + hr * .5f, z), new Vector3(.06f, hr, hw * 2 + .36f));
            Disc(root, null, Lime, At(side, .03f, y0 + hr, z), hw + .18f, .06f);
            Block(root, paint, At(side, .06f, y0 + hr * .5f, z), new Vector3(.05f, hr, hw * 2));
            Disc(root, paint, 0, At(side, .06f, y0 + hr, z), hw, .05f);
            Piece(root, Shape.Box, WoodDark, At(side, .09f, y0 + hr * .5f + .1f, z), new Vector3(.02f, hr + .3f, .03f));   // the two leaves
            foreach (float py in new[] { .7f, 1.6f }) Piece(root, Shape.Box, WoodDark, At(side, .09f, y0 + py, z), new Vector3(.02f, .03f, hw * 2 - .1f));
            Piece(root, Shape.Ball, Brass, At(side, .11f, 1.2f, z + .22f), Vector3.one * .08f);                              // knocker
            Piece(root, Shape.Box, Lime, At(side, .25f, .2f, z), new Vector3(.5f, .08f, hw * 2 + .5f));                    // step
            Lantern(root, side, z + hw + .5f, 2.55f);
            if (rnd.NextDouble() < .7) Pot(detail, rnd, side, .32f, y0, z - hw - .45f, .2f);
        }

        /// `back` metres deeper than the house front (an arcade's shop sits behind its columns).
        internal static Vector3 ShopFront(Transform root, System.Random rnd, int side, float zc, float ow, float back = 0)
        {
            const float top = 2.75f, y0 = .16f;
            Piece(root, Shape.Box, Interior, At(side, .03f - back, y0 + (top - y0) * .5f, zc), new Vector3(.04f, top - y0, ow));   // the dark shop inside
            for (int r = 0; r < 3; r++)
            {   // shelves of goods
                float y = .75f + r * .6f;
                Piece(root, Shape.Box, Wood, At(side, .06f - back, y, zc), new Vector3(.05f, .04f, ow - .2f));
                for (int i = 0; i < (int)((ow - .3f) / .3f); i++)
                    Piece(root, Shape.Box, Goods[rnd.Next(Goods.Length)], At(side, .08f - back, y + .13f, zc - ow * .5f + .3f + i * .3f), new Vector3(.07f, .22f, .2f));
            }
            for (int s = -1; s <= 1; s += 2) Piece(root, Shape.Box, Lime, At(side, .06f - back, 1.55f, zc + s * (ow * .5f + .12f)), new Vector3(.12f, 3.0f, .24f));
            Piece(root, Shape.Box, Grey, At(side, .07f - back, top - .22f, zc), new Vector3(.05f, .45f, ow));                       // rolling shutter, half up
            Piece(root, Shape.Tube, Grey, At(side, .14f - back, top + .06f, zc), new Vector3(.22f, ow * .5f, .22f), new Vector3(90, 0, 0));
            int a = Awnings[rnd.Next(Awnings.Length)];
            int stripes = Mathf.Max(6, (int)(ow / .3f)); float aw = ow + .3f, sw = aw / stripes;
            for (int i = 0; i < stripes; i++)
            {   // striped awning, sloping down toward the street, with a valance
                float z = zc - aw * .5f + (i + .5f) * sw; int c = i % 2 == 0 ? a : AwnCream;
                Piece(root, Shape.Box, c, At(side, .7f - back, top + .3f, z), new Vector3(1.4f, .04f, sw), new Vector3(0, 0, side * 18f));
                Piece(root, Shape.Box, c, At(side, 1.37f - back, top + .0f, z), new Vector3(.03f, .26f, sw));
            }
            Piece(root, Shape.Box, a, At(side, .05f - back, top + .85f, zc), new Vector3(.05f, .66f, ow * .8f + .12f));            // the sign board
            Piece(root, Shape.Box, Cream, At(side, .07f - back, top + .85f, zc), new Vector3(.05f, .54f, ow * .8f));
            return At(side, .11f - back, top + .85f, zc);
        }

        internal static void Mashrabiya(Transform root, int side, float z, float yb)
        {   // a wooden lattice bay window
            const float bw = 1.8f, bh = 2.1f, d = .65f;
            Piece(root, Shape.Box, WoodDark, At(side, d * .5f, yb + bh * .5f, z), new Vector3(d, bh, bw));
            Piece(root, Shape.Box, Wood, At(side, d + .02f, yb + .3f, z), new Vector3(.04f, .55f, bw + .02f));
            float lh = bh - .6f, ly = yb + .6f + lh * .5f;
            for (int i = 0; i <= 6; i++) Piece(root, Shape.Box, Wood, At(side, d + .03f, ly, z - bw * .5f + i * bw / 6f), new Vector3(.04f, lh, .045f));
            for (int j = 0; j <= 5; j++) Piece(root, Shape.Box, Wood, At(side, d + .035f, yb + .6f + j * lh / 5f, z), new Vector3(.04f, .045f, bw));
            for (int s = -1; s <= 1; s += 2)
                for (int i = 1; i <= 2; i++) Piece(root, Shape.Box, Wood, At(side, d * i / 3f, ly, z + s * (bw * .5f + .02f)), new Vector3(.045f, lh, .04f));
            Piece(root, Shape.Box, WoodDark, At(side, d * .5f + .05f, yb + bh + .1f, z), new Vector3(d + .25f, .2f, bw + .25f));
            Piece(root, Shape.Box, WoodDark, At(side, d * .5f, yb + bh + .28f, z), new Vector3(d - .05f, .16f, bw - .3f));
            Piece(root, Shape.Ball, Brass, At(side, d * .5f, yb + bh + .42f, z), Vector3.one * .12f);
            for (int s = -1; s <= 1; s += 2) Piece(root, Shape.Box, WoodDark, At(side, d * .35f, yb - .22f, z + s * (bw * .5f - .25f)), new Vector3(d * .7f, .44f, .14f));
        }

        internal static void Balcony(Transform root, Transform detail, System.Random rnd, int side, float z, float fy, float bw)
        {   // a limestone slab on brackets, an iron railing, pots behind it and sometimes a vine over it
            const float d = .85f;
            Piece(root, Shape.Box, Lime, At(side, d * .5f, fy, z), new Vector3(d, .14f, bw));
            Piece(root, Shape.Box, Lime, At(side, d * .45f, fy - .12f, z), new Vector3(d * .9f, .1f, bw - .12f));
            for (int s = -1; s <= 1; s += 2) Piece(root, Shape.Box, Lime, At(side, .22f, fy - .32f, z + s * (bw * .5f - .25f)), new Vector3(.4f, .36f, .14f));
            Piece(root, Shape.Box, Iron, At(side, d - .03f, fy + 1.0f, z), new Vector3(.05f, .05f, bw));
            Piece(root, Shape.Box, Iron, At(side, d - .03f, fy + .2f, z), new Vector3(.04f, .04f, bw));
            int n = Mathf.Max(4, (int)(bw / .2f));
            for (int i = 0; i <= n; i++) Piece(root, Shape.Box, Iron, At(side, d - .03f, fy + .58f, z - bw * .5f + i * bw / n), new Vector3(.025f, .82f, .025f));
            for (int s = -1; s <= 1; s += 2) Piece(root, Shape.Box, Iron, At(side, d * .5f, fy + 1.0f, z + s * bw * .5f), new Vector3(d, .05f, .05f));
            int pots = 2 + rnd.Next(2);
            for (int p = 0; p < pots; p++) Pot(detail, rnd, side, d * .55f, fy + .07f, z - bw * .5f + (p + .5f) * bw / pots, .13f);
            if (rnd.NextDouble() < .5) Spill(detail, rnd, side, z + (rnd.NextDouble() < .5 ? -1 : 1) * bw * .32f, fy + 1.05f, 1.2f + R(rnd), d + .08f);
        }

        internal static void Roof(Transform root, System.Random rnd, int side, float z0, float w, float h)
        {   // water tanks on iron stands, a dish, an aerial: seen from the roof runs and far down the street
            int tanks = 1 + rnd.Next(2);
            for (int t = 0; t < tanks; t++)
            {
                float tz = z0 + w * (t + 1f) / (tanks + 1f), tx = -(1.7f + t * 1.1f);
                for (int s = 0; s < 4; s++) Piece(root, Shape.Box, Iron, At(side, tx + (s % 2 == 0 ? -.35f : .35f), h + .35f, tz + (s < 2 ? -.35f : .35f)), new Vector3(.05f, .7f, .05f));
                Piece(root, Shape.Box, Iron, At(side, tx, h + .72f, tz), new Vector3(.85f, .05f, .85f));
                bool black = rnd.NextDouble() < .55;
                Piece(root, Shape.Tube, black ? TankBlack : TankWhite, At(side, tx, h + 1.28f, tz), new Vector3(1.0f, .55f, 1.0f));
                Piece(root, Shape.Ball, black ? TankBlack : TankWhite, At(side, tx, h + 1.83f, tz), new Vector3(1.0f, .25f, 1.0f));
            }
            if (rnd.NextDouble() < .7)
            {
                float dz = z0 + w * (.2f + R(rnd) * .6f);
                Piece(root, Shape.Box, Iron, At(side, -.7f, h + .55f, dz), new Vector3(.05f, 1.1f, .05f));
                Piece(root, Shape.Ball, Grey, At(side, -.55f, h + 1.1f, dz), new Vector3(.8f, .8f, .16f), new Vector3(-30, side * 70f, 0));
            }
            if (rnd.NextDouble() < .5)
            {
                float az = z0 + w * (.15f + R(rnd) * .7f);
                Piece(root, Shape.Box, Iron, At(side, -.3f, h + 1.3f, az), new Vector3(.04f, 2.6f, .04f));
                foreach (float ay in new[] { 2.1f, 2.4f }) Piece(root, Shape.Box, Iron, At(side, -.3f, h + ay, az), new Vector3(.03f, .03f, .9f));
            }
        }

        // ---------- plants ----------
        /// A window box of geraniums, jasmine or bougainvillea with a few trailing stems.
        public static void FlowerBox(Transform p, System.Random rnd, int side, float z, float y, float len)
        {
            Piece(p, Shape.Box, Terracotta, At(side, .2f, y, z), new Vector3(.26f, .2f, len));
            int[] blooms = { Geranium, BougainPink, Jasmine, Geranium, Lemon };
            int bloom = blooms[rnd.Next(blooms.Length)];
            int n = Mathf.Max(3, (int)(len / .24f));
            for (int i = 0; i < n; i++)
            {
                float zz = z - len * .5f + (i + .5f) * len / n, s = .2f + R(rnd) * .08f;
                int c = i % 2 == 0 || rnd.NextDouble() < .3 ? bloom : (i % 3 == 0 ? LeafDark : Leaf);
                Piece(p, Shape.Ball, c, At(side, .2f + R(rnd) * .06f, y + .15f + R(rnd) * .06f, zz), new Vector3(s, s * .85f, s));
            }
            for (int j = 0; j < 2; j++) Piece(p, Shape.Ball, Leaf, At(side, .33f, y - .1f - j * .12f, z + (j == 0 ? -.2f : .25f)), Vector3.one * .12f);
        }

        /// A clay pot of basil, geraniums or jasmine. `o` metres out from the wall, standing at height y.
        public static void Pot(Transform p, System.Random rnd, int side, float o, float y, float z, float r)
        {
            float hh = r * 1.1f, top = y + hh * 2;
            Piece(p, Shape.Tube, Terracotta, At(side, o, y + hh, z), new Vector3(r * 2, hh, r * 2));
            Piece(p, Shape.Tube, Terracotta, At(side, o, top, z), new Vector3(r * 2.3f, .02f + r * .1f, r * 2.3f));
            int kind = rnd.Next(3);
            Piece(p, Shape.Ball, kind == 2 ? LeafDark : Leaf, At(side, o, top + r * .7f, z), new Vector3(r * 2.4f, r * 1.9f, r * 2.4f));
            if (kind == 0) for (int i = 0; i < 2; i++) Piece(p, Shape.Ball, Leaf, At(side, o + (i - .5f) * r, top + r * 1.3f, z + (i - .5f) * r * .8f), Vector3.one * r * 1.2f);   // basil
            if (kind == 1) for (int i = 0; i < 3; i++) Piece(p, Shape.Ball, Geranium, At(side, o + (R(rnd) - .5f) * r * 1.4f, top + r * 1.35f, z + (R(rnd) - .5f) * r * 1.6f), Vector3.one * r * .75f);
            if (kind == 2) for (int i = 0; i < 4; i++) Piece(p, Shape.Ball, Jasmine, At(side, o + (R(rnd) - .5f) * r * 1.6f, top + r * (.9f + R(rnd) * .7f), z + (R(rnd) - .5f) * r * 2f), Vector3.one * r * .45f);
        }

        /// A bougainvillea spilling down the wall from yTop, magenta and pink with leaves showing through.
        public static void Spill(Transform p, System.Random rnd, int side, float z, float yTop, float len, float o = .15f)
        {
            float y = yTop, zz = z; int i = 0;
            while (y > yTop - len && i < 14)
            {
                float fall = (yTop - y) / Mathf.Max(.1f, len), s = (.5f + R(rnd) * .35f) * (1f - fall * .45f);
                int c = i % 3 == 2 ? Leaf : (rnd.NextDouble() < .55 ? Bougain : BougainPink);
                Piece(p, Shape.Ball, c, At(side, o + R(rnd) * .1f, y, zz), new Vector3(s * .55f, s * .85f, s));
                y -= .26f + R(rnd) * .14f; zz += (R(rnd) - .5f) * .3f; i++;
            }
            for (int j = -1; j <= 1; j++) Piece(p, Shape.Ball, j == 0 ? Leaf : Bougain, At(side, o + .05f, yTop + .15f, z + j * .45f), new Vector3(.4f, .45f, .6f));
        }

        /// A brass lantern on an iron arm; its glass glows in the evening (Weather brightens LampGlow).
        public static void Lantern(Transform p, int side, float z, float y)
        {
            Piece(p, Shape.Box, Iron, At(side, .02f, y + .45f, z), new Vector3(.04f, .22f, .14f));
            Piece(p, Shape.Box, Iron, At(side, .2f, y + .5f, z), new Vector3(.4f, .035f, .035f));
            Piece(p, Shape.Box, Iron, At(side, .38f, y + .37f, z), new Vector3(.02f, .22f, .02f));
            Lit(p, Use.Glow, Shape.Tube, At(side, .38f, y, z), new Vector3(.22f, .16f, .22f));
            Piece(p, Shape.Tube, Brass, At(side, .38f, y + .19f, z), new Vector3(.3f, .03f, .3f));
            Piece(p, Shape.Ball, Brass, At(side, .38f, y + .25f, z), new Vector3(.26f, .14f, .26f));
            Piece(p, Shape.Tube, Brass, At(side, .38f, y - .19f, z), new Vector3(.26f, .03f, .26f));
            Piece(p, Shape.Ball, Brass, At(side, .38f, y - .26f, z), new Vector3(.08f, .1f, .08f));
            for (int s = -1; s <= 1; s += 2) Piece(p, Shape.Box, Brass, At(side, .38f + s * .1f, y, z), new Vector3(.02f, .32f, .02f));
        }

        // ---------- the pavement ----------
        /// A low stand of three tilted crates of fruit and vegetables, `o` metres out from the wall.
        public static void Stall(Transform p, System.Random rnd, int side, float z, float o)
        {
            Piece(p, Shape.Box, Wood, At(side, o, .16f + .25f, z), new Vector3(.75f, .5f, 1.95f));
            for (int s = -1; s <= 1; s += 2) Piece(p, Shape.Box, WoodDark, At(side, o, .16f + .25f, z + s * .95f), new Vector3(.78f, .52f, .06f));
            for (int i = -1; i <= 1; i++)
            {
                float cz = z + i * .62f; int fruit = Fruits[rnd.Next(Fruits.Length)];
                Piece(p, Shape.Box, Wood, At(side, o, .16f + .6f, cz), new Vector3(.7f, .2f, .58f), new Vector3(0, 0, side * 12f));
                int big = fruit == Aubergine ? 1 : 0;
                for (int f = 0; f < 6; f++)
                {
                    float fx = -.22f + (f % 3) * .2f, fz = (f / 3 - .5f) * .24f, sz = .15f + R(rnd) * .04f + big * .03f;
                    Piece(p, Shape.Ball, fruit, At(side, o + fx, .16f + .74f + (.22f - fx) * .2f, cz + fz), new Vector3(sz, sz * (big > 0 ? .8f : 1f), sz * (big > 0 ? 1.6f : 1f)));
                }
            }
            if (rnd.NextDouble() < .5)
            {   // a melon or two on the ground beside it
                Piece(p, Shape.Ball, Melon, At(side, o - .1f, .16f + .2f, z + 1.25f), new Vector3(.42f, .38f, .5f));
                Piece(p, Shape.Ball, Melon, At(side, o + .2f, .16f + .18f, z + 1.55f), new Vector3(.36f, .34f, .42f));
            }
        }

        /// A big pot with a flowering shrub and two small pots beside it.
        public static void PotGroup(Transform p, System.Random rnd, int side, float z)
        {
            Pot(p, rnd, side, .42f, .16f, z, .28f);
            Piece(p, Shape.Ball, rnd.NextDouble() < .5 ? Bougain : BougainPink, At(side, .42f, .16f + .62f + .5f, z), new Vector3(.55f, .5f, .6f));
            Pot(p, rnd, side, .32f, .16f, z - .62f, .15f);
            Pot(p, rnd, side, .3f, .16f, z + .6f, .13f);
        }

        /// The ka'ek seller's cart: a blue cart on two wheels, a glass case, rings of sesame bread on a tray, an umbrella.
        public static void KaekCart(Transform p, System.Random rnd, int side, float z)
        {
            const float o = .95f;
            Piece(p, Shape.Box, CartBlue, At(side, o, .16f + .75f, z), new Vector3(.7f, .45f, 1.3f));
            Piece(p, Shape.Box, Cream, At(side, o, .16f + .98f, z), new Vector3(.74f, .04f, 1.34f));
            for (int s = -1; s <= 1; s += 2)
            {
                Piece(p, Shape.Tube, Iron, At(side, o + s * .38f, .16f + .3f, z - .3f), new Vector3(.56f, .03f, .56f), new Vector3(0, 0, 90));
                Piece(p, Shape.Tube, Grey, At(side, o + s * .4f, .16f + .3f, z - .3f), new Vector3(.14f, .03f, .14f), new Vector3(0, 0, 90));
            }
            Piece(p, Shape.Box, Iron, At(side, o, .16f + .5f, z + .55f), new Vector3(.04f, .7f, .04f));                       // the leg at the front
            Piece(p, Shape.Box, Iron, At(side, o, .16f + 1.0f, z - .85f), new Vector3(.6f, .04f, .04f));                      // the handle
            Lit(p, Use.Glass, Shape.Box, At(side, o, .16f + 1.25f, z + .1f), new Vector3(.55f, .45f, .9f));
            Piece(p, Shape.Box, Wood, At(side, o, .16f + 1.5f, z + .1f), new Vector3(.62f, .04f, 1.0f));
            for (int i = 0; i < 6; i++)
            {   // sesame rings stacked on the tray
                float rz = z + .1f + (i % 3 - 1) * .3f, rx = (i / 3 - .5f) * .26f;
                Piece(p, Shape.Tube, Kaek, At(side, o + rx, .16f + 1.55f + (i % 2) * .02f, rz), new Vector3(.24f, .025f, .24f));
                Piece(p, Shape.Tube, Interior, At(side, o + rx, .16f + 1.56f + (i % 2) * .02f, rz), new Vector3(.08f, .025f, .08f));
            }
            Umbrella(p, side, o, z + .1f, AwnRed);
        }

        /// The sweets cart: pink, with trays of sweets and a round tray of knafeh, under an umbrella.
        public static void SweetsCart(Transform p, System.Random rnd, int side, float z)
        {
            const float o = .92f;
            Piece(p, Shape.Box, SweetPink, At(side, o, .16f + .7f, z), new Vector3(.72f, .7f, 1.25f));
            Piece(p, Shape.Box, Cream, At(side, o, .16f + 1.07f, z), new Vector3(.76f, .04f, 1.3f));
            for (int s = -1; s <= 1; s += 2) Piece(p, Shape.Box, Brass, At(side, o - .37f, .16f + .7f, z + s * .45f), new Vector3(.02f, .6f, .04f));
            Piece(p, Shape.Tube, Brass, At(side, o, .16f + 1.12f, z - .3f), new Vector3(.6f, .03f, .6f));
            Piece(p, Shape.Tube, Knafeh, At(side, o, .16f + 1.15f, z - .3f), new Vector3(.54f, .03f, .54f));
            for (int i = 0; i < 8; i++)
                Piece(p, Shape.Box, Goods[rnd.Next(Goods.Length)], At(side, o - .18f + (i % 2) * .36f, .16f + 1.14f, z + .1f + (i / 2) * .13f), new Vector3(.16f, .06f, .1f));
            Umbrella(p, side, o, z, rnd.NextDouble() < .5 ? ClothPink : AwnTeal);
        }

        internal static void Umbrella(Transform p, int side, float o, float z, int c)
        {
            Piece(p, Shape.Box, Iron, At(side, o, .16f + 1.65f, z), new Vector3(.035f, 1.1f, .035f));
            Piece(p, Shape.Ball, c, At(side, o, .16f + 2.25f, z), new Vector3(1.5f, .36f, 1.5f));
            Piece(p, Shape.Ball, Cream, At(side, o, .16f + 2.2f, z), new Vector3(1.56f, .2f, 1.56f));
        }

        /// A limestone garden wall filling a short gap between houses, with a vine over it.
        public static void GardenWall(Transform root, Transform detail, System.Random rnd, int side, float z0, float len)
        {
            float zc = z0 + len * .5f;
            Piece(root, Shape.Box, Lime, new Vector3(side * (Facade + .4f), 1.15f, zc), new Vector3(.8f, 2.3f, len - .04f));
            Piece(root, Shape.Box, Cream, new Vector3(side * (Facade + .4f), 2.36f, zc), new Vector3(.95f, .12f, len));
            if (len > 1.2f) Spill(detail, rnd, side, zc, 2.55f, 1.4f);
        }

        // ---------- the road and over it ----------
        /// White paint: dashed lines between the lanes and a line along each kerb. Flat, on the road, nothing to touch.
        public static void LaneMarks(Transform chunk, float length = 30f)
        {
            foreach (float x in new[] { -.95f, .95f })
                for (float z = 1f; z + 3f <= length; z += 6f) Piece(chunk, Shape.Box, Paint, new Vector3(x, .004f, z + 1.5f), new Vector3(.12f, .008f, 3f));
            for (int s = -1; s <= 1; s += 2) Piece(chunk, Shape.Box, Paint, new Vector3(s * 2.98f, .004f, length * .5f), new Vector3(.1f, .008f, length));
            for (int s = -1; s <= 1; s += 2) Piece(chunk, Shape.Box, Gutter, new Vector3(s * 3.1f, .003f, length * .5f), new Vector3(.14f, .006f, length));
        }

        /// String lights across the street at z, sagging from y; returns the root (the builder adds its DecorFade).
        public static GameObject StringLights(Transform chunk, float z, float y, float sag)
        {
            var root = new GameObject("StringLights").transform; root.SetParent(chunk, false); root.localPosition = new Vector3(0, 0, z);
            Catenary(root, y, sag, 16, (j, x, yy) =>
            {
                Piece(root, Shape.Box, Iron, new Vector3(x, yy - .06f, 0), new Vector3(.03f, .08f, .03f));
                Lit(root, Use.Glow, Shape.Ball, new Vector3(x, yy - .15f, 0), new Vector3(.13f, .17f, .13f));
            });
            return root.gameObject;
        }

        /// Bunting across the street: little triangular flags in many colours (or in a quarter's own colours).
        public static GameObject Bunting(Transform chunk, float z, float y, float sag, int[] colours = null)
        {
            var flags = colours != null && colours.Length > 0 ? colours : Flags;
            var root = new GameObject("Bunting").transform; root.SetParent(chunk, false); root.localPosition = new Vector3(0, 0, z);
            Catenary(root, y, sag, 18, (j, x, yy) => Piece(root, Shape.Pennant, flags[j % flags.Length], new Vector3(x, yy - .22f, 0), new Vector3(.36f, .44f, 1f)));
            return root.gameObject;
        }

        internal static void Catenary(Transform root, float y, float sag, int n, System.Action<int, float, float> hang)
        {
            const float x0 = -5.35f, x1 = 5.35f;
            float Y(float x) { float t = x / x1; return y - sag * (1f - t * t); }
            for (int j = 0; j < n; j++)
            {
                float a = x0 + (x1 - x0) * j / n, b = x0 + (x1 - x0) * (j + 1) / n, ya = Y(a), yb = Y(b);
                float len = Mathf.Sqrt((b - a) * (b - a) + (yb - ya) * (yb - ya));
                Piece(root, Shape.Box, Iron, new Vector3((a + b) * .5f, (ya + yb) * .5f, 0), new Vector3(len, .022f, .022f), new Vector3(0, 0, Mathf.Atan2(yb - ya, b - a) * Mathf.Rad2Deg));
                if (j > 0) hang(j, a, ya);
            }
        }

        // ---------- merging ----------
        /// Merges every mesh under root into one mesh per material, parented to root, and removes the pieces and the empty
        /// objects they leave. Pieces under another DecorFade or StreetDecorDetail root are left for that root's own merge
        /// (call Merge on those first), and sign texts stay as they are.
        public static void Merge(Transform root)
        {
            var groups = new Dictionary<Material, List<CombineInstance>>();
            var done = new List<GameObject>();
            bool small = root.GetComponent<StreetDecorDetail>() != null;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.transform == root || Owned(mf.transform, root)) continue;
                var mr = mf.GetComponent<MeshRenderer>();
                if (mr == null || mf.sharedMesh == null || mf.GetComponent<TextMesh>() != null) continue;
                var mesh = mf.sharedMesh; var mats = mr.sharedMaterials;
                for (int sub = 0; sub < mesh.subMeshCount && sub < mats.Length; sub++)
                {
                    if (mats[sub] == null) continue;
                    if (!groups.TryGetValue(mats[sub], out var list)) groups[mats[sub]] = list = new List<CombineInstance>();
                    list.Add(new CombineInstance { mesh = mesh, subMeshIndex = sub, transform = root.worldToLocalMatrix * mf.transform.localToWorldMatrix });
                }
                done.Add(mf.gameObject);
            }
            foreach (var kv in groups)
            {
                var m = new Mesh { name = root.name + "_" + kv.Key.name, indexFormat = IndexFormat.UInt32 };
                m.CombineMeshes(kv.Value.ToArray(), true, true);
                m.RecalculateBounds();
                var g = new GameObject("Merged_" + kv.Key.name); g.transform.SetParent(root, false);
                g.AddComponent<MeshFilter>().sharedMesh = m;
                var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = kv.Key;
                bool glow = kv.Key == (Use != null ? Use.Glow : null) || kv.Key.name == "light_bulb";
                r.shadowCastingMode = glow || small ? ShadowCastingMode.Off : ShadowCastingMode.On;   // flowers and bulbs cast none: a cheaper shadow pass
            }
            foreach (var g in done)
            {
                var mr = g.GetComponent<MeshRenderer>(); var mf = g.GetComponent<MeshFilter>();
                if (mr) Object.DestroyImmediate(mr);
                if (mf) Object.DestroyImmediate(mf);
            }
            var all = root.GetComponentsInChildren<Transform>(true);
            for (int i = all.Length - 1; i >= 0; i--)
            {   // children come after their parents in this list, so leaves empty out first
                var t = all[i];
                if (t == null || t == root || t.childCount > 0) continue;
                if (t.GetComponents<Component>().Length == 1) Object.DestroyImmediate(t.gameObject);
            }
        }

        /// Overhead decor (bunting, flags, washing lines, string lights) casts no shadows: under a high sun their little
        /// triangles printed big teal diamonds all over the road (round v5 capture).
        public static void NoShadows(Transform t)
        {
            foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
        }

        static bool Owned(Transform t, Transform root)
        {
            for (var p = t; p != null && p != root; p = p.parent)
                if (p.GetComponent<DecorFade>() != null || p.GetComponent<StreetDecorDetail>() != null || p.GetComponent<DistrictLookSet>() != null) return true;
            return false;
        }
    }
}
