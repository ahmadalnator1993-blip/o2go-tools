using System.Collections.Generic;
using System.IO;
using System.Linq;
using MomNext.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MomNext.EditorTools
{
    /// The Blender street kit (momnext/Blender/out/env, copied to Assets/MomNext/Environment by Tools/sync_characters.sh):
    /// loads a model, turns it so its "front" marker faces the wanted way, swaps its materials for shared URP materials
    /// (procedural detail textures on stone, plaster, wood, cardboard and fabric) and saves reusable prefabs.
    public static class KitBuilder
    {
        public const string EnvDir = HaraSceneBuilder.Root + "/Environment";
        const string KitMats = HaraSceneBuilder.Root + "/Materials/Kit", KitTex = HaraSceneBuilder.Root + "/Generated/Kit", KitPrefabs = HaraSceneBuilder.Root + "/Prefabs/Kit";
        static readonly Dictionary<string, Material> _mats = new Dictionary<string, Material>();
        static readonly Dictionary<string, Texture2D> _tex = new Dictionary<string, Texture2D>();

        public static bool Available => File.Exists(EnvDir + "/house_a.fbx");

        public static void Reset() { _mats.Clear(); _tex.Clear(); foreach (var d in new[] { KitMats, KitTex, KitPrefabs }) Directory.CreateDirectory(d); }

        /// A fresh instance of a kit model (not a prefab link), front turned toward `front`, materials swapped. Null if the model is missing.
        public static GameObject Spawn(string model, Vector3 front, Transform parent = null)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnvDir}/{model}.fbx");
            if (src == null) return null;
            var g = (GameObject)Object.Instantiate(src);
            g.name = model;
            Orient(g, front);
            Remap(g);
            if (parent != null) g.transform.SetParent(parent, true);
            return g;
        }

        /// Same, wrapped in an upright pivot and saved as a prefab under Prefabs/Kit, for runtime pools.
        public static GameObject Prefab(string model, Vector3 front, float scale = 1f)
        {
            var g = Spawn(model, front);
            if (g == null) return null;
            var root = new GameObject(model + "_kit");
            g.transform.SetParent(root.transform, false);
            g.transform.localScale *= scale;
            foreach (var c in root.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            var path = $"{KitPrefabs}/{model}.prefab";
            var p = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return p;
        }

        public static Transform Find(Transform t, string name)
        {
            foreach (var c in t.GetComponentsInChildren<Transform>(true)) if (c.name == name) return c;
            return null;
        }

        static void Orient(GameObject g, Vector3 want)
        {
            var f = Find(g.transform, "front");
            if (f == null) return;
            var d = f.position - g.transform.position; d.y = 0;
            want.y = 0;
            if (d.sqrMagnitude < 1e-4f || want.sqrMagnitude < 1e-4f) return;
            float ang = Vector3.SignedAngle(d.normalized, want.normalized, Vector3.up);
            g.transform.rotation = Quaternion.AngleAxis(ang, Vector3.up) * g.transform.rotation;
        }

        public static Bounds BoundsOf(GameObject g)
        {
            var rs = g.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(g.transform.position, Vector3.zero);
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b;
        }

        // ---------- materials ----------
        static void Remap(GameObject g)
        {
            foreach (var r in g.GetComponentsInChildren<Renderer>(true))
            {
                var ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++) if (ms[i] != null) ms[i] = Mat(ms[i]);
                r.sharedMaterials = ms;
                r.shadowCastingMode = ShadowCastingMode.On;
            }
        }

        static string Key(string n)
        {
            n = n.Replace(" (Instance)", "");
            int dot = n.IndexOf('.'); if (dot > 0) n = n.Substring(0, dot);
            return n.Trim().ToLowerInvariant();
        }

        static Material Mat(Material src)
        {
            var k = Key(src.name);
            if (_mats.TryGetValue(k, out var m)) return m;
            Color c = src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : src.HasProperty("_Color") ? src.GetColor("_Color") : Color.white;
            c.a = 1;
            var path = $"{KitMats}/{k}.mat";
            m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            float smooth = .25f, metal = 0f; Texture2D tex = null, nrm = null; float tile = 1f;
            if (k == "stone") { tex = T("stone_blocks", StoneBlocks, false); nrm = T("stone_blocks_n", () => Normal(StoneHeight(), 4f), true); smooth = .18f; }
            else if (k == "stone_dark" || k == "terracotta") { tex = T("grain", Grain, false); nrm = T("grain_n", () => Normal(GrainHeight(), 1.5f), true); smooth = .2f; }
            else if (k.StartsWith("plaster") || k == "white" || k == "sign_board") { tex = T("plaster", Plaster, false); nrm = T("plaster_n", () => Normal(PlasterHeight(), 1.2f), true); smooth = .15f; }
            else if (k.StartsWith("wood") || k.StartsWith("shutter")) { tex = T("wood", Wood, false); nrm = T("wood_n", () => Normal(WoodHeight(), 1.4f), true); smooth = .3f; tile = 1.5f; }
            else if (k == "cardboard") { tex = T("grain", Grain, false); smooth = .1f; }
            else if (k.StartsWith("fabric") || k.StartsWith("awning") || k.StartsWith("rug")) { tex = T("weave", Weave, false); smooth = .08f; tile = 2f; }
            else if (k == "glass") { smooth = .92f; metal = .4f; }
            else if (k == "chrome") { smooth = .85f; metal = 1f; }
            else if (k.StartsWith("carpaint")) { smooth = .78f; metal = .2f; }
            else if (k == "metal_dark" || k == "metal_light") { smooth = .45f; metal = .6f; }
            else if (k.StartsWith("tank")) smooth = .5f;
            else if (k.StartsWith("plant")) smooth = .2f;
            else if (k.StartsWith("fruit") || k.StartsWith("melon")) smooth = .55f;
            else if (k == "rubber") smooth = .1f;
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
            m.SetTexture("_BaseMap", tex); m.SetTextureScale("_BaseMap", Vector2.one * tile);
            if (nrm != null) { m.SetTexture("_BumpMap", nrm); m.EnableKeyword("_NORMALMAP"); m.SetFloat("_BumpScale", 1f); }
            else { m.SetTexture("_BumpMap", null); m.DisableKeyword("_NORMALMAP"); }
            if (k == "light_bulb") { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(2.4f, 1.9f, 1.1f)); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; }
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return _mats[k] = m;
        }

        // ---------- procedural detail textures (grey, about 1.0 bright, so they multiply the kit colour) ----------
        const int N = 256;

        static Texture2D T(string name, System.Func<Color32[]> make, bool normal)
        {
            if (_tex.TryGetValue(name, out var t)) return t;
            var px = make();
            var tmp = new Texture2D(N, N, TextureFormat.RGBA32, true, normal); tmp.SetPixels32(px); tmp.Apply();
            var path = $"{KitTex}/{name}.png"; File.WriteAllBytes(path, tmp.EncodeToPNG()); Object.DestroyImmediate(tmp);
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.wrapMode = TextureWrapMode.Repeat; imp.anisoLevel = 4; imp.mipmapEnabled = true;
            imp.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            imp.sRGBTexture = !normal;
            imp.SaveAndReimport();
            return _tex[name] = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // tileable value noise
        static float Hash(int x, int y, int seed) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041); h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xFFFF) / 65535f; } }
        static float Noise(float x, float y, int period, int seed)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y); float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            int Wx(int v) => ((v % period) + period) % period;
            float a = Hash(Wx(x0), Wx(y0), seed), b = Hash(Wx(x0 + 1), Wx(y0), seed), c = Hash(Wx(x0), Wx(y0 + 1), seed), d = Hash(Wx(x0 + 1), Wx(y0 + 1), seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }
        static float Fbm(int px, int py, int baseCells, int octaves, int seed)
        {
            float s = 0, amp = .5f, tot = 0; int cells = baseCells;
            for (int o = 0; o < octaves; o++) { s += amp * Noise(px * cells / (float)N, py * cells / (float)N, cells, seed + o * 17); tot += amp; amp *= .5f; cells *= 2; }
            return s / tot;
        }
        static Color32 G(float v) { byte b = (byte)Mathf.Clamp(v * 255f, 0, 255); return new Color32(b, b, b, 255); }

        // stone: three courses a metre, staggered blocks, mortar joints, per-block tint
        static void StoneCell(int x, int y, out float mortar, out int id)
        {
            const int rowH = 85; int row = y / rowH; int ry = y % rowH;
            int off = (row % 2) * 64; int xx = (x + off) % N; int col = xx / 128; int rx = xx % 128;
            if (row % 3 == 2) { col = xx / 96; rx = xx % 96; if (col > 1) { col = 2; rx = xx - 192; } }
            float dx = Mathf.Min(rx, (row % 3 == 2 ? (col == 2 ? 64 : 96) : 128) - rx), dy = Mathf.Min(ry, rowH - ry);
            mortar = Mathf.Clamp01(Mathf.Min(dx, dy) / 5f);
            id = row * 7 + col;
        }
        static Color32[] StoneBlocks()
        {
            var p = new Color32[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                StoneCell(x, y, out float m, out int id);
                float tint = .9f + Hash(id, 3, 5) * .14f;
                float n = Fbm(x, y, 8, 4, 11) * .18f + Hash(x, y, 2) * .05f;
                float v = Mathf.Lerp(.62f, tint, m) - n + .08f;
                p[y * N + x] = G(v);
            }
            return p;
        }
        static float[] StoneHeight()
        {
            var h = new float[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { StoneCell(x, y, out float m, out _); h[y * N + x] = Mathf.SmoothStep(0, 1, m) * .8f + Fbm(x, y, 16, 3, 7) * .25f; }
            return h;
        }
        static Color32[] Grain() { var p = new Color32[N * N]; for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) p[y * N + x] = G(.88f + Fbm(x, y, 8, 5, 21) * .2f - Hash(x, y, 9) * .06f); return p; }
        static float[] GrainHeight() { var h = new float[N * N]; for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) h[y * N + x] = Fbm(x, y, 16, 4, 21); return h; }
        static Color32[] Plaster() { var p = new Color32[N * N]; for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) p[y * N + x] = G(.9f + Fbm(x, y, 4, 5, 31) * .14f - Hash(x, y, 4) * .03f); return p; }
        static float[] PlasterHeight() { var h = new float[N * N]; for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) h[y * N + x] = Fbm(x, y, 16, 4, 33) * .8f + Hash(x, y, 5) * .2f; return h; }
        static Color32[] Wood()
        {
            var p = new Color32[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                float g = Mathf.Sin((x + Fbm(x, y, 4, 3, 41) * 60f) * .35f) * .5f + .5f;
                bool gap = x % 64 < 2;
                p[y * N + x] = G(gap ? .55f : .82f + g * .14f + Fbm(x, y, 16, 2, 43) * .06f);
            }
            return p;
        }
        static float[] WoodHeight() { var h = new float[N * N]; for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) h[y * N + x] = x % 64 < 2 ? 0 : .6f + Mathf.Sin((x + Fbm(x, y, 4, 3, 41) * 60f) * .35f) * .08f; return h; }
        static Color32[] Weave() { var p = new Color32[N * N]; for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) p[y * N + x] = G(.9f + ((x / 2 + y / 2) % 2 == 0 ? .05f : -.02f) + Fbm(x, y, 8, 3, 51) * .07f); return p; }

        static Color32[] Normal(float[] h, float strength)
        {
            var p = new Color32[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                float l = h[y * N + (x + N - 1) % N], r = h[y * N + (x + 1) % N], d = h[((y + N - 1) % N) * N + x], u = h[((y + 1) % N) * N + x];
                var n = new Vector3((l - r) * strength, (d - u) * strength, 1f).normalized;
                p[y * N + x] = new Color32((byte)((n.x * .5f + .5f) * 255), (byte)((n.y * .5f + .5f) * 255), (byte)((n.z * .5f + .5f) * 255), 255);
            }
            return p;
        }

        // ---------- shared pieces ----------
        /// Paving for the lane: pale limestone slabs in a running bond, quiet in the centre (Design/03-Art-Audio.md), with a normal map.
        public static Material RoadMaterial()
        {
            var path = $"{KitMats}/road.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", new Color(.64f, .62f, .60f));   // darker than the stone so the sunlit road no longer burns to white
            m.SetTexture("_BaseMap", T("road", Road, false)); m.SetTextureScale("_BaseMap", Vector2.one * .5f);
            m.SetTexture("_BumpMap", T("road_n", () => Normal(RoadHeight(), 3f), true)); m.SetTextureScale("_BumpMap", Vector2.one * .5f); m.EnableKeyword("_NORMALMAP");
            m.SetFloat("_Smoothness", .22f); m.SetFloat("_Metallic", 0);
            m.enableInstancing = true; EditorUtility.SetDirty(m); return m;
        }
        static void RoadCell(int x, int y, out float edge, out int id)
        {
            const int h = 64; int row = y / h; int off = (row % 2) * 48; int xx = (x + off) % N; int w = 96 + (row % 3 == 1 ? 32 : 0);
            int col = xx / w; int rx = xx % w; int ry = y % h;
            edge = Mathf.Clamp01(Mathf.Min(Mathf.Min(rx, w - rx), Mathf.Min(ry, h - ry)) / 4f); id = row * 11 + col;
        }
        static Color32[] Road()
        {
            var p = new Color32[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                RoadCell(x, y, out float e, out int id);
                float v = Mathf.Lerp(.58f, .86f + Hash(id, 1, 77) * .12f, e) - Fbm(x, y, 8, 4, 61) * .14f + .06f;
                p[y * N + x] = G(v);
            }
            return p;
        }
        static float[] RoadHeight() { var h = new float[N * N]; for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { RoadCell(x, y, out float e, out _); h[y * N + x] = Mathf.SmoothStep(0, 1, e) * .7f + Fbm(x, y, 16, 3, 63) * .3f; } return h; }

        /// A soft round shadow for characters and props (an unlit transparent quad on the ground).
        /// White soft dot for every particle effect (Runtime/Fx.cs); colour comes from the particles.
        public static Material SoftParticle()
        {
            var path = $"{KitMats}/fx_soft.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            var tex = T("softdot", () =>
            {
                var p = new Color32[N * N];
                for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    float d = new Vector2(x - N / 2f + .5f, y - N / 2f + .5f).magnitude / (N / 2f);
                    float a = Mathf.Clamp01(1 - d); a = a * a;
                    p[y * N + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
                return p;
            }, false);
            var imp = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(tex)); imp.alphaIsTransparency = true; imp.wrapMode = TextureWrapMode.Clamp; imp.SaveAndReimport();
            m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetFloat("_ZWrite", 0);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m); return m;
        }

        /// Shared material for a kit material name (cardboard, wood...), for code outside the kit (debris).
        public static Material Named(string key, Color fallback)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>($"{KitMats}/{key}.mat");
            if (m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Lit")); m.SetColor("_BaseColor", fallback);
            AssetDatabase.CreateAsset(m, $"{KitMats}/{key}_fallback.mat"); return m;
        }

        public static Material BlobShadow()
        {
            var path = $"{KitMats}/blob_shadow.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(m, path); }
            var tex = T("blob", () =>
            {
                var p = new Color32[N * N];
                for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    float d = new Vector2(x - N / 2f + .5f, y - N / 2f + .5f).magnitude / (N / 2f);
                    float a = Mathf.Clamp01(1 - d); a = a * a * (3 - 2 * a);
                    p[y * N + x] = new Color32(0, 0, 0, (byte)(a * 255));
                }
                return p;
            }, false);
            var imp = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(tex)); imp.alphaIsTransparency = true; imp.wrapMode = TextureWrapMode.Clamp; imp.SaveAndReimport();
            m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", new Color(0, 0, 0, .5f));
            m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetFloat("_ZWrite", 0);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = (int)RenderQueue.Transparent - 10;
            EditorUtility.SetDirty(m); return m;
        }

        /// A flat box mesh whose UVs are world metres on every face, so tiled textures keep their scale on any size.
        public static Mesh WorldBox(string name, Vector3 size)
        {
            var path = $"{KitTex}/{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool fresh = mesh == null; if (fresh) mesh = new Mesh();
            mesh.Clear(); mesh.name = name;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var n = new List<Vector3>(); var tr = new List<int>();
            Vector3 h = size * .5f;
            void Face(Vector3 c, Vector3 a, Vector3 b, Vector3 normal, float la, float lb)
            {
                int i = v.Count;
                v.Add(c - a - b); v.Add(c + a - b); v.Add(c + a + b); v.Add(c - a + b);
                uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(la, 0)); uv.Add(new Vector2(la, lb)); uv.Add(new Vector2(0, lb));
                for (int k = 0; k < 4; k++) n.Add(normal);
                tr.AddRange(new[] { i, i + 2, i + 1, i, i + 3, i + 2 });
            }
            Face(new Vector3(0, h.y, 0), new Vector3(h.x, 0, 0), new Vector3(0, 0, h.z), Vector3.up, size.x, size.z);
            Face(new Vector3(0, -h.y, 0), new Vector3(0, 0, h.z), new Vector3(h.x, 0, 0), Vector3.down, size.z, size.x);
            Face(new Vector3(h.x, 0, 0), new Vector3(0, 0, h.z), new Vector3(0, h.y, 0), Vector3.right, size.z, size.y);
            Face(new Vector3(-h.x, 0, 0), new Vector3(0, h.y, 0), new Vector3(0, 0, h.z), Vector3.left, size.y, size.z);
            Face(new Vector3(0, 0, h.z), new Vector3(0, h.y, 0), new Vector3(h.x, 0, 0), Vector3.forward, size.y, size.x);
            Face(new Vector3(0, 0, -h.z), new Vector3(h.x, 0, 0), new Vector3(0, h.y, 0), Vector3.back, size.x, size.y);
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetNormals(n); mesh.SetTriangles(tr, 0); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            if (fresh) AssetDatabase.CreateAsset(mesh, path); else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        public static GameObject Slab(Transform parent, string name, Vector3 pos, Vector3 size, Material m)
        {
            var g = new GameObject(name); g.transform.SetParent(parent, false); g.transform.localPosition = pos;
            g.AddComponent<MeshFilter>().sharedMesh = WorldBox($"box_{size.x:0.##}x{size.y:0.##}x{size.z:0.##}", size);
            var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; return g;   // not static: street chunks leapfrog, and static batches can't move
        }

        // ---------- the street ----------
        static readonly string[] Houses = { "house_a", "house_b", "house_c", "house_d", "house_e", "house_f" };
        static readonly string[] FacadeProps = { "plant_pot_big", "gas_cylinders", "crate_stack", "bike", "cat_sitting", "bench", "dumpster", "crate_stack", "plant_pot_big" };

        /// One 30 m chunk of houses, shops and props on both sides; facades at x = ±5.45 facing the lane.
        public static void FillChunk(Transform chunk, System.Random rnd, int index, Font font, string[] shopNames, Material fade, Material stoneDark)
        {
            foreach (int side in new[] { -1, 1 })
            {
                var face = new Vector3(-side, 0, 0);
                float z = 0;
                while (30f - z > 5.5f)
                {
                    var h = Spawn(Houses[rnd.Next(Houses.Length)], face, chunk);
                    if (h == null) return;
                    var b = BoundsOf(h); float w = b.size.z;
                    if (z + w > 30.01f) { Object.DestroyImmediate(h); break; }
                    h.transform.localPosition = new Vector3(side * 5.45f, 0, 0);
                    var b2 = BoundsOf(h);
                    h.transform.localPosition += new Vector3(0, 0, z - (b2.min.z - chunk.position.z));
                    Signs(h.transform, side, rnd, font, shopNames);
                    z += w;
                }
                // fill the rest with a garden wall and a palm or a pot, so chunks join without overlap
                float rest = 30f - z;
                if (rest > .2f)
                {
                    var wallMat = _mats.TryGetValue("stone", out var sm) ? sm : stoneDark;
                    Slab(chunk, "GardenWall", new Vector3(side * 6.0f, 1.1f, z + rest / 2f), new Vector3(1.1f, 2.2f, rest - .05f), wallMat);
                    var tree = Spawn(rest > 3f ? "palm_tree" : "plant_pot_big", face, chunk);
                    if (tree != null) { tree.transform.localPosition = new Vector3(side * 6.6f, rest > 3f ? 0 : 2.2f, z + rest / 2f); }
                }
                // props against the facades and lamp posts at the kerb
                for (float pz = 3f + (float)rnd.NextDouble() * 4f; pz < 28f; pz += 5f + (float)rnd.NextDouble() * 6f)
                {
                    if((pz>4f&&pz<11f)||(pz>19f&&pz<26f))continue;
                    var p = Spawn(FacadeProps[rnd.Next(FacadeProps.Length)], face, chunk);
                    if (p != null) p.transform.localPosition = new Vector3(side * 4.85f, .16f, pz);
                }
                if ((index + (side > 0 ? 1 : 0)) % 2 == 0)
                {
                    var lamp = Spawn("lamp_post", face, chunk);
                    if (lamp != null) lamp.transform.localPosition = new Vector3(side * 3.65f, .16f, 15f);
                }
            }
            // something across the street overhead: bunting or a washing line (decorative, fades when in the way)
            var over = Spawn(index % 2 == 0 ? "bunting" : "laundry_line", Vector3.back, chunk);
            if (over != null)
            {
                var ob = BoundsOf(over);
                over.transform.localScale = new Vector3(10.9f / Mathf.Max(1f, ob.size.x), 1, 1);
                over.transform.localPosition = new Vector3(0, index % 2 == 0 ? 7.6f : 8.25f, 12f + (index % 3) * 4f);
                over.AddComponent<DecorFade>().Faded = fade;
            }
            Combine(chunk);
        }

        /// Houses across the far end of the first chunk, so the menu (camera in front of the kid, looking back) shows a
        /// closed street behind the kid and Mom instead of open ground. They sit outside the street loop, so they never leapfrog.
        public static void StreetEnd(float z)
        {
            var root = new GameObject("StreetEnd").transform;
            float x = -11f;
            for (int i = 0; x < 11f && i < 6; i++)
            {
                var h = Spawn(Houses[(i * 2 + 1) % Houses.Length], Vector3.forward, root);
                if (h == null) return;
                float w = BoundsOf(h).size.x;
                h.transform.localPosition = Vector3.zero;
                var b = BoundsOf(h);
                h.transform.position += new Vector3(x - b.min.x, 0, z - .4f - b.max.z);
                x += w;
            }
            Combine(root);
        }

        /// Merges every opaque mesh of a chunk into one mesh per material, parented to the chunk (so it still leapfrogs):
        /// about 30 draw calls a chunk instead of hundreds. Decorations that fade and the sign texts stay separate.
        public static void Combine(Transform chunk)
        {
            var groups = new Dictionary<Material, List<CombineInstance>>();
            var done = new List<GameObject>();
            foreach (var mf in chunk.GetComponentsInChildren<MeshFilter>(true))
            {
                var mr = mf.GetComponent<MeshRenderer>();
                if (mr == null || mf.sharedMesh == null || mf.GetComponentInParent<DecorFade>() != null || mf.GetComponent<TextMesh>() != null) continue;
                var mesh = mf.sharedMesh; var mats = mr.sharedMaterials;
                for (int sub = 0; sub < mesh.subMeshCount && sub < mats.Length; sub++)
                {
                    if (mats[sub] == null) continue;
                    if (!groups.TryGetValue(mats[sub], out var list)) groups[mats[sub]] = list = new List<CombineInstance>();
                    list.Add(new CombineInstance { mesh = mesh, subMeshIndex = sub, transform = chunk.worldToLocalMatrix * mf.transform.localToWorldMatrix });
                }
                done.Add(mf.gameObject);
            }
            foreach (var kv in groups)
            {
                var m = new Mesh { name = chunk.name + "_" + kv.Key.name, indexFormat = IndexFormat.UInt32 };
                m.CombineMeshes(kv.Value.ToArray(), true, true);
                m.RecalculateBounds();
                var g = new GameObject("Merged_" + kv.Key.name); g.transform.SetParent(chunk, false);
                g.AddComponent<MeshFilter>().sharedMesh = m;
                var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = kv.Key;
                r.shadowCastingMode = kv.Key.name == "light_bulb" ? ShadowCastingMode.Off : ShadowCastingMode.On;
            }
            foreach (var g in done) { var mr = g.GetComponent<MeshRenderer>(); var mf = g.GetComponent<MeshFilter>(); if (mr) Object.DestroyImmediate(mr); if (mf) Object.DestroyImmediate(mf); }
        }

        static void Signs(Transform house, int side, System.Random rnd, Font font, string[] names)
        {
            if (font == null) return;
            foreach (var t in house.GetComponentsInChildren<Transform>(true))
            {
                if (t.name != "sign_face") continue;
                var r = t.GetComponent<Renderer>(); if (r == null) continue;
                var b = r.bounds;
                var tg = new GameObject("SignText"); tg.transform.SetParent(house, true);
                tg.transform.position = new Vector3(b.center.x - side * (b.extents.x + .03f), b.center.y, b.center.z);
                tg.transform.rotation = Quaternion.Euler(0, side > 0 ? 90 : -90, 0);   // TextMesh reads from its -Z side, which must face the lane
                var tm = tg.AddComponent<TextMesh>(); tm.font = font; tm.text = ArabicText.Visual(names[rnd.Next(names.Length)]);
                tm.fontSize = 64; tm.characterSize = Mathf.Clamp(b.size.y * .14f, .05f, .12f); tm.anchor = TextAnchor.MiddleCenter;
                tm.color = new Color(.1f, .13f, .2f);
                tg.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            }
        }
    }
}
