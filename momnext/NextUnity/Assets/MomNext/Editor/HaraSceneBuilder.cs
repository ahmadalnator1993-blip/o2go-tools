using System.IO;
using System.Linq;
using MomNext.Core;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace MomNext.EditorTools
{
    /// Builds Assets/MomNext/Scenes/Hara.unity from code, so the scene can be rebuilt the same way on any machine.
    /// Menu: MomNext > Build Hara Scene.   Batch: -executeMethod MomNext.EditorTools.HaraSceneBuilder.Build
    public static class HaraSceneBuilder
    {
        public const string Root = "Assets/MomNext";
        public const string ScenePath = Root + "/Scenes/Hara.unity";
        const string Mats = Root + "/Materials", Chars = Root + "/Characters", Gen = Root + "/Generated", Prefabs = Root + "/Prefabs/Sections";

        [MenuItem("MomNext/Build Hara Scene")]
        public static void Build()
        {
            foreach (var d in new[] { Mats, Chars, Gen, Root + "/Scenes", Prefabs }) Directory.CreateDirectory(d);
            AssetDatabase.Refresh();
            EnsureUrp();
            SetInputBoth();
            KitBuilder.Reset();
            CastPrefabs.Build();
            bool kit = KitBuilder.Available;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---- materials (Design/03-Art-Audio.md) ----
            var pal = new GameObject("Palette").AddComponent<HaraPalette>();
            pal.Limestone = Mat("Limestone", new Color32(0xE6, 0xDA, 0xC2, 255), .85f, Tex("limestone", Pavers));
            pal.Asphalt = Mat("Asphalt", new Color32(0x6B, 0x66, 0x60, 255), .9f);
            pal.Awning = Mat("PetrolAwning", new Color32(0x1F, 0x5C, 0x6E, 255), .6f, Tex("awning", Stripes(new Color32(0x1F, 0x5C, 0x6E, 255), new Color32(0xF4, 0xF1, 0xE8, 255), 8, false)));
            pal.Pickup = Mat("CyanPickup", new Color32(0x22, 0xD3, 0xEE, 255), .25f, null, new Color(.1f, .7f, .8f));
            pal.AmberBox = Mat("AmberBox", new Color32(0xF5, 0xA6, 0x23, 255), .5f, Tex("amber", Stripes(new Color32(0xF5, 0xA6, 0x23, 255), new Color32(0x3A, 0x2A, 0x14, 255), 6, true)));
            pal.PlumRug = Mat("PlumRug", new Color32(0x7B, 0x2D, 0x6B, 255), .8f, Tex("plum", Chevrons(new Color32(0x7B, 0x2D, 0x6B, 255), new Color32(0xF2, 0xC1, 0x4E, 255))));
            pal.Wall = Mat("Wood", new Color32(0x8A, 0x5A, 0x34, 255), .7f);
            pal.Melon = Mat("Melon", new Color32(0x2E, 0x8B, 0x3A, 255), .4f, Tex("melon", Stripes(new Color32(0x2E, 0x8B, 0x3A, 255), new Color32(0x1B, 0x5E, 0x20, 255), 5, false)));
            pal.Slipper = Mat("Slipper", new Color32(0x1E, 0x40, 0xAF, 255), .5f);
            pal.Warning = Mat("ShadowWarn", new Color(.85f, .1f, .1f, .55f), .5f, null, default, true);
            pal.Door = Mat("Door", new Color32(0x2F, 0x6B, 0x4F, 255), .6f);
            pal.Glass = Mat("Glass", new Color32(0x7F, 0xA6, 0xB8, 255), .15f);
            pal.Fade = Mat("DecorFaded", new Color(1, 1, 1, .22f), .8f, null, default, true);
            // endless hazards (Design/03-Art-Audio.md: danger is never told by colour alone; shapes and chevrons carry it too)
            pal.Void = Mat("RoofVoid", new Color32(0x1A, 0x16, 0x14, 255), .95f);
            pal.CatFur = Mat("CatFur", new Color32(0xE0, 0x8A, 0x3C, 255), .8f, Tex("catfur", Stripes(new Color32(0xE0, 0x8A, 0x3C, 255), new Color32(0xB5, 0x62, 0x22, 255), 7, true)));
            pal.Festive = Mat("Festive", new Color32(0xD8, 0x3A, 0x6E, 255), .6f, Tex("festive", Stripes(new Color32(0xD8, 0x3A, 0x6E, 255), new Color32(0xF2, 0xC1, 0x4E, 255), 8, false)));
            pal.Uniform = Mat("Uniform", new Color32(0x3B, 0x5B, 0x9A, 255), .7f);
            pal.Glow = Mat("BlackoutGlow", new Color32(0xFF, 0xF3, 0xB0, 255), .3f, null, new Color(2.2f, 1.9f, .9f));
            var white = Mat("White", new Color32(0xF8, 0xF6, 0xF0, 255), .7f);

            // ---- light and sky: a bright, warm afternoon (round v5, the street's new look) ----
            // The sun sits a little lower than before, so houses, awnings and balconies throw long soft shadows down the street;
            // the ambient is warm from the walls and blue from the sky, and a light warm haze gives the street depth.
            // Weather.cs scales every time of day (morning, sunset, night, rain, blackout) from these values.
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional; sun.color = new Color(1f, .9f, .76f); sun.intensity = 1.05f; sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(45, -22, 0);   // from behind the runner, a little to the right: shadows run long down the street and only the kerb side of the lane is in shade
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.78f, .85f, .98f); RenderSettings.ambientEquatorColor = new Color(.96f, .87f, .74f); RenderSettings.ambientGroundColor = new Color(.64f, .54f, .43f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = new Color(.9f, .89f, .87f); RenderSettings.fogStartDistance = 55; RenderSettings.fogEndDistance = 175;
            var sky = Mat("SkyProcedural", Color.white, 0); sky.shader = Shader.Find("Skybox/Procedural");
            sky.SetFloat("_SunSize", .04f); sky.SetFloat("_SunSizeConvergence", 6f); sky.SetFloat("_AtmosphereThickness", .9f);
            sky.SetColor("_SkyTint", new Color(.42f, .62f, .95f)); sky.SetColor("_GroundColor", new Color(.74f, .66f, .56f)); sky.SetFloat("_Exposure", 1.3f);
            RenderSettings.skybox = sky; RenderSettings.sun = sun;
            sun.shadowStrength = .72f; sun.shadowBias = .04f; sun.shadowNormalBias = .3f;
            var fill = new GameObject("Fill").AddComponent<Light>(); fill.type = LightType.Directional; fill.color = new Color(.66f, .77f, 1f); fill.intensity = .22f; fill.shadows = LightShadows.None;
            fill.transform.rotation = Quaternion.Euler(25, 150, 0);
            var post = PostFx();

            // ---- camera ----
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.Skybox; cam.backgroundColor = new Color(.62f, .8f, .93f); cam.fieldOfView = 60; cam.farClipPlane = 180;
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true; camData.antialiasing = AntialiasingMode.FastApproximateAntialiasing; camData.renderShadows = true;
            camGo.AddComponent<AudioListener>();
            var rig = camGo.AddComponent<CameraRig>();
            camGo.transform.position = new Vector3(0, 6.2f, -9.5f);

            // ---- street: 8 chunks of 30 m that leapfrog ----
            // Round v5 (Ahmad 19 Dec, "their street is much nicer"): the kit's houses repainted in district pastels, mixed with
            // our own Levantine houses (Runtime/StreetDecor.cs), shops with awnings and fruit, carts, flowers, lanterns, lane
            // paint, bunting and string lights. Everything beside the road or high over it: the lanes are untouched.
            var street = new GameObject("Street").AddComponent<StreetLoop>();
            var rnd = new System.Random(7);
            var font = Resources.Load<Font>("MomNextArabic");
            string[] shopNames = { "مخبز", "فلافل", "خضار وفواكه", "بقالة", "حلويات", "عصير طازج", "حلّاق", "صيدلية", "كعك", "عطارة" };
            StreetStyle(pal);
            var roadMat = kit ? Variant("RoadWarm", KitBuilder.RoadMaterial(), new Color(.84f, .75f, .62f)) : pal.Limestone;
            var walkMat = Mat("Pavement", new Color32(0xF1, 0xE4, 0xCE, 255), .8f, Tex("pavement", PavementTiles)); walkMat.SetTextureScale("_BaseMap", Vector2.one * .5f);
            var kerbMat = Mat("Kerb", new Color32(0xE2, 0xD2, 0xB4, 255), .75f);
            for (int i = 0; i < 8; i++)
            {
                var chunk = new GameObject("Chunk" + i).transform; chunk.SetParent(street.transform); chunk.position = new Vector3(0, 0, i * 30f - 30f);   // one chunk behind the start, so the menu camera sees street behind the kid
                KitBuilder.Slab(chunk, "Road", new Vector3(0, -.05f, 15), new Vector3(6.4f, .1f, 30), roadMat);
                foreach (int side in new[] { -1, 1 })
                {
                    KitBuilder.Slab(chunk, "Walk", new Vector3(side * 4.5f, .08f, 15), new Vector3(2.22f, .16f, 30), walkMat);
                    KitBuilder.Slab(chunk, "Kerb", new Vector3(side * 3.28f, .09f, 15), new Vector3(.22f, .18f, 30), kerbMat);
                }
                if (kit && i == 0) KitBuilder.StreetEnd(chunk.position.z);
                // round v5 (rush6): the old lane's dressing is the chunk's first quarter set; the road, pavement, kerb and
                // lane paint stay on the chunk itself, shared by every quarter (and by the player's street floor)
                var oldLane = QuarterSet(chunk, 0);
                FillStyledChunk(oldLane, rnd, i, font, shopNames, pal.Fade, kit);
                StreetDecor.LaneMarks(chunk);
                StreetDecor.Merge(chunk);
            }
            QuarterSets(street.transform, font, pal.Fade);
            var kitGlass = AssetDatabase.LoadAssetAtPath<Material>(Mats + "/Kit/glass.mat");
            if (kitGlass != null) { kitGlass.SetColor("_BaseColor", new Color(.33f, .45f, .55f)); EditorUtility.SetDirty(kitGlass); }   // the kit's windows were near black: now they catch the sky

            // ---- characters ----
            var kid = Character("Kid", "boy", new Color(.9f, .22f, .21f));
            var mom = Character("Mom", "mom", new Color(.97f, .97f, .95f)); mom.position = new Vector3(0, 0, -12);
            var grandma = Character("Grandma", "mom", new Color(.35f, .3f, .45f)); grandma.position = new Vector3(0, 0, 999);
            rig.Target = kid; street.Runner = kid;
            var blob = KitBuilder.BlobShadow();
            foreach (var c in new[] { kid, mom, grandma }) Blob(c, blob, 1.1f);
            if (kit) KitHazards(pal);

            // ---- game + UI ----
            var game = new GameObject("HaraGame").AddComponent<HaraGame>();
            game.HaraJson = AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "/Data/Hara.json");
            game.VoicesCsv = AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "/Data/Voices.csv");
            game.Kid = kid; game.Mom = mom; game.Grandma = grandma;
            game.KidRig = kid.GetComponent<CharacterRig>(); game.MomRig = mom.GetComponent<CharacterRig>();
            game.CamRig = rig; game.Art = pal; game.Hud = BuildUi();
            var districts = street.gameObject.AddComponent<Districts>(); districts.Runner = kid; districts.Hud = game.Hud;

            // ---- endless: section set pieces (prefabs from primitives), rain and blackout ----
            var endless = new GameObject("EndlessStreet").AddComponent<EndlessStreet>();
            BuildSectionPrefabs(endless, pal, white, font);
            var weather = new GameObject("Weather").AddComponent<Weather>();
            weather.Sun = sun;
            var head = new GameObject("Headlight").AddComponent<Light>();
            head.type = LightType.Spot; head.range = 45; head.spotAngle = 58; head.color = new Color(1f, .92f, .75f); head.shadows = LightShadows.None; head.enabled = false;
            weather.Headlight = head;
            weather.RainMat = Mat("RainStreak", new Color(.8f, .88f, 1f, .45f), .1f, null, default, true);
            var wet = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(wet.GetComponent<Collider>());
            wet.name = "WetSheen"; wet.transform.SetParent(weather.transform, false); wet.transform.localScale = new Vector3(6.4f, .01f, 60f);
            wet.GetComponent<Renderer>().sharedMaterial = Mat("WetSheen", new Color(.55f, .62f, .72f, .25f), .02f, null, default, true);
            weather.WetSheen = wet; weather.Runner = kid;
            game.Street = endless; game.Weather = weather;

            // ---- particles and tumbling debris (Runtime/Fx.cs) ----
            var fx = new GameObject("Fx").AddComponent<Fx>();
            fx.Soft = KitBuilder.SoftParticle(); fx.Debris = KitBuilder.Named("cardboard", new Color(.72f, .56f, .38f)); fx.Runner = kid;
            game.Fx = fx;
            pal.PowerBox = Mat("PowerBox", Color.white, .25f, null, new Color(.6f, .6f, .6f));
            pal.Bubble = Mat("ShieldBubble", new Color(.55f, .85f, 1f, .22f), .05f, null, new Color(.15f, .3f, .45f), true);
            EditorUtility.SetDirty(pal);
            game.Shield = Bubble(kid, pal.Bubble);
            game.Carpet = CarpetUnder(kid);
            game.Bedroom = BuildRoom(game.Hud);
            var tiers = new GameObject("QualityTiers").AddComponent<QualityTiers>();
            tiers.Cam = cam; tiers.Sun = sun; tiers.Fx = fx; tiers.Post = post; game.Tiers = tiers;

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            AssetDatabase.SaveAssets();
            Debug.Log("[MomNext] Hara scene built at " + ScenePath + (font == null ? " (no Arabic font asset: signs skipped, UI uses the phone's Arabic font)" : ""));
        }

        // ---------- the street's look (round v5): materials, one chunk, signs ----------
        static readonly string[] KitHouses = { "house_a", "house_b", "house_c", "house_d", "house_e", "house_f" };
        /// Where each kit house's wall ends (floors plus parapet, from Blender/build_environment.py), for vines over the top.
        static readonly System.Collections.Generic.Dictionary<string, float> KitTop = new System.Collections.Generic.Dictionary<string, float>
            { { "house_a", 10.2f }, { "house_b", 12.8f }, { "house_c", 7.5f }, { "house_d", 10.5f }, { "house_e", 10.5f }, { "house_f", 13.5f } };
        static readonly string[] KitProps = { "plant_pot_big", "crate_stack", "bike", "cat_sitting", "bench", "plant_pot_big" };

        /// The shared materials of the street's decor: the palette, lamp glass, window glass, district walls and shutters.
        static StreetDecor.Kit StreetStyle(HaraPalette pal)
        {
            StreetDecor.Reset();
            var plaster = Tex("plaster_fine", PlasterNoise); var slats = Tex("shutter_slats", Slats);
            var k = new StreetDecor.Kit
            {
                Atlas = Mat("StreetAtlas", Color.white, .78f, AtlasTex()),
                Glow = Mat("LampGlow", new Color32(0xFF, 0xE0, 0x9A, 255), .3f, null, new Color(1.6f, 1.2f, .5f)),
                Glass = pal.Glass,
                Plaster = new Material[Districts.WallVariants],
                Shutter = new Material[Districts.ShutterVariants],
            };
            for (int i = 0; i < k.Plaster.Length; i++) { k.Plaster[i] = Mat("plaster_v" + i, Districts.WallColor(0, i), .88f, plaster); k.Plaster[i].SetTextureScale("_BaseMap", Vector2.one * .3f); }
            for (int i = 0; i < k.Shutter.Length; i++) { k.Shutter[i] = Mat("shutter_v" + i, Districts.ShutterColor(0, i), .55f, slats); k.Shutter[i].SetTextureScale("_BaseMap", Vector2.one * 2f); }
            StreetDecor.Use = k;
            return k;
        }

        /// A copy of a material under its own name with another colour (textures and settings kept).
        static Material Variant(string name, Material src, Color c)
        {
            var path = $"{Mats}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(src) { name = name }; AssetDatabase.CreateAsset(m, path); }
            else m.CopyPropertiesFromMaterial(src);
            m.SetColor("_BaseColor", c); m.enableInstancing = true;
            EditorUtility.SetDirty(m); return m;
        }

        /// One 30 m chunk: houses on both sides (kit houses repainted, and our own), what stands on the pavement, what hangs
        /// over the street, the lane paint; then merged into a few meshes. Facades at x = +-5.45 facing the lane.
        static void FillStyledChunk(Transform chunk, System.Random rnd, int index, Font font, string[] shopNames, Material fade, bool kit)
        {
            var detail = new GameObject("Detail").transform; detail.SetParent(chunk, false); detail.gameObject.AddComponent<StreetDecorDetail>();
            foreach (int side in new[] { -1, 1 })
            {
                var face = new Vector3(-side, 0, 0);
                var seams = new System.Collections.Generic.List<Vector2>();   // (z, wall top) where two houses meet
                var busy = new System.Collections.Generic.List<float>();      // pavement already used by a shop's crates
                float z = 0, lastTop = 0;
                while (30f - z > 3.4f)
                {
                    float top;
                    if (kit && rnd.NextDouble() < .66)
                    {
                        var name = KitHouses[rnd.Next(KitHouses.Length)];
                        var h = KitBuilder.Spawn(name, face, chunk);
                        if (h != null)
                        {
                            float w = KitBuilder.BoundsOf(h).size.z;
                            if (z + w <= 30.01f)
                            {
                                h.transform.localPosition = new Vector3(side * StreetDecor.Facade, 0, 0);
                                var b2 = KitBuilder.BoundsOf(h);
                                h.transform.localPosition += new Vector3(0, 0, z - (b2.min.z - chunk.position.z));
                                Repaint(h, rnd);
                                KitSigns(h.transform, side, rnd, font, shopNames);
                                top = KitTop.TryGetValue(name, out var t) ? t : b2.size.y - 1.5f;
                                if (z > 0) seams.Add(new Vector2(z, Mathf.Min(top, lastTop)));
                                z += w; lastTop = top;
                                continue;
                            }
                            Object.DestroyImmediate(h);
                        }
                    }
                    // one of our own houses
                    float rest = 30f - z, wt = Mathf.Min(rest, 4.4f + (float)rnd.NextDouble() * 3.2f);
                    if (rest - wt < 3.4f) wt = rest <= 9.5f ? rest : rest - 3.6f;
                    top = 7.2f + (float)rnd.NextDouble() * 4.6f;
                    bool shop = wt >= 3.8f && rnd.NextDouble() < .55;
                    var sign = StreetDecor.Townhouse(chunk, detail, rnd, side, z, wt, top, shop, busy);
                    if (sign.HasValue) SignText(chunk, sign.Value, side, font, shopNames[rnd.Next(shopNames.Length)]);
                    if (z > 0) seams.Add(new Vector2(z, Mathf.Min(top + .8f, lastTop)));
                    z += wt; lastTop = top + .8f;
                }
                float gap = 30f - z;
                if (gap > .05f)
                {   // a garden wall and a palm fill the end, so chunks join without overlap
                    StreetDecor.GardenWall(chunk, detail, rnd, side, z, gap);
                    var tree = kit ? KitBuilder.Spawn(gap > 3f ? "palm_tree" : "plant_pot_big", face, chunk) : null;
                    if (tree != null) tree.transform.localPosition = new Vector3(side * 6.6f, gap > 3f ? 0 : 2.4f, z + gap / 2f);
                }
                foreach (var sm in seams)
                {   // where two houses meet: bougainvillea down from the roof, a lantern on an arm
                    if (rnd.NextDouble() < .5) StreetDecor.Spill(detail, rnd, side, sm.x, sm.y + .3f, 2.5f + (float)rnd.NextDouble() * 3f);
                    if (rnd.NextDouble() < .6) StreetDecor.Lantern(rnd.NextDouble() < .5 ? chunk : detail, side, sm.x, 3.2f);
                }
                // the pavement: crates of fruit, pots of flowers, now and then a ka'ek or a sweets cart, and the kit's benches and bikes
                for (float pz = 2f + (float)rnd.NextDouble() * 3f; pz < 28.5f; pz += 4.5f + (float)rnd.NextDouble() * 5f)
                {
                    bool near = false; foreach (var bz in busy) if (Mathf.Abs(bz - pz) < 2.4f) near = true;
                    if (near) continue;
                    double r = rnd.NextDouble();
                    if (r < .26) StreetDecor.Stall(chunk, rnd, side, pz, .62f);
                    else if (r < .5) StreetDecor.PotGroup(detail, rnd, side, pz);
                    else if (r < .58) StreetDecor.KaekCart(chunk, rnd, side, pz);
                    else if (r < .65) StreetDecor.SweetsCart(chunk, rnd, side, pz);
                    else if (kit)
                    {
                        var p = KitBuilder.Spawn(KitProps[rnd.Next(KitProps.Length)], face, chunk);
                        if (p != null) p.transform.localPosition = new Vector3(side * 4.85f, .16f, pz);
                    }
                    else StreetDecor.PotGroup(detail, rnd, side, pz);
                }
                if (kit && (index + (side > 0 ? 1 : 0)) % 2 == 0)
                {
                    var lamp = KitBuilder.Spawn("lamp_post", face, chunk);
                    if (lamp != null) lamp.transform.localPosition = new Vector3(side * 3.65f, .16f, 15f);
                }
            }
            // over the street (decorative only, they fade when they come between the camera and the runner): string lights,
            // and bunting or a washing line
            var lights = StreetDecor.StringLights(chunk, 6f + (index % 3) * 3f, 7.7f, .7f);
            StreetDecor.Merge(lights.transform);
            lights.AddComponent<DecorFade>().Faded = fade; lights.AddComponent<StreetDecorDetail>();
            GameObject over = null;
            if (kit && index % 2 == 1)
            {
                over = KitBuilder.Spawn("laundry_line", Vector3.back, chunk);
                if (over != null)
                {
                    var ob = KitBuilder.BoundsOf(over);
                    over.transform.localScale = new Vector3(10.9f / Mathf.Max(1f, ob.size.x), 1, 1);
                    over.transform.localPosition = new Vector3(0, 7.2f, 20f + (index % 3) * 2.5f);
                }
            }
            if (over == null) over = StreetDecor.Bunting(chunk, 20f + (index % 3) * 2.5f, 7.3f, .55f);
            StreetDecor.Merge(over.transform); StreetDecor.NoShadows(over.transform);
            over.AddComponent<DecorFade>().Faded = fade;
            StreetDecor.Merge(detail);
            StreetDecor.Merge(chunk);   // here the old lane's quarter set (the lane paint is the chunk's own)
        }

        /// One quarter's dressing root under a chunk (Runtime/DistrictLookSet.cs): Districts.cs shows the one of the chunk's quarter.
        static Transform QuarterSet(Transform chunk, int quarter)
        {
            var t = new GameObject("Q" + quarter).transform; t.SetParent(chunk, false);
            t.gameObject.AddComponent<DistrictLookSet>().Quarter = quarter;
            return t;
        }

        /// Round v5 (rush6), Ahmad 19 Dec: every quarter its own buildings, shops, pavement things and decor. Each of the five
        /// quarters after the old lane is built twice (Runtime/DistrictLookBuild.cs) and the two layouts are shared by the eight
        /// chunks in turn, every other pair turned round where the quarter allows it, so neighbours never repeat. The copies share
        /// the merged meshes, so a quarter costs its two layouts' meshes once; the sets of other quarters are switched off.
        static void QuarterSets(Transform street, Font font, Material fade)
        {
            var tmp = new GameObject("QuarterTemplates").transform;
            int chunks = street.childCount;
            for (int q = 1; q < Districts.Count; q++)
                for (int layout = 0; layout < 2; layout++)
                {
                    var set = QuarterSet(tmp, q); set.name = "Q" + q + "_" + layout;
                    DistrictLookBuild.Fill(set, new System.Random(1000 + q * 10 + layout), q, layout, fade, (p, at, side, name) => SignText(p, at, side, font, name));
                    int verts = 0, parts = 0;
                    foreach (var mf in set.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh != null) { verts += mf.sharedMesh.vertexCount; parts++; }
                    Debug.Log("[MomNext] quarter " + q + " layout " + layout + ": " + verts + " vertices in " + parts + " meshes, " + set.GetComponentsInChildren<Transform>(true).Length + " objects");
                    for (int i = 0; i < chunks; i++)
                    {
                        if (i % 2 != layout) continue;
                        var chunk = street.GetChild(i);
                        var copy = Object.Instantiate(set.gameObject, chunk, false);
                        copy.name = "Q" + q;
                        bool turn = DistrictLookBuild.CanTurn(q) && (i / 2) % 2 == 1;
                        copy.transform.localPosition = turn ? new Vector3(0, 0, 30f) : Vector3.zero;
                        copy.transform.localRotation = turn ? Quaternion.Euler(0, 180, 0) : Quaternion.identity;
                        copy.SetActive(false);
                    }
                }
            Object.DestroyImmediate(tmp.gameObject);
            int oldVerts = 0;
            var q0 = chunks > 0 ? street.GetChild(0).Find("Q0") : null;
            if (q0 != null) foreach (var mf in q0.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh != null) oldVerts += mf.sharedMesh.vertexCount;
            Debug.Log("[MomNext] the old lane's set in chunk 0: " + oldVerts + " vertices");
        }

        /// Gives a kit house one of the district wall colours and one of the shutter colours.
        static void Repaint(GameObject house, System.Random rnd)
        {
            var k = StreetDecor.Use; if (k == null) return;
            var wall = k.Plaster[rnd.Next(k.Plaster.Length)]; var shut = k.Shutter[rnd.Next(k.Shutter.Length)];
            foreach (var r in house.GetComponentsInChildren<Renderer>(true))
            {
                var ms = r.sharedMaterials; bool changed = false;
                for (int i = 0; i < ms.Length; i++)
                {
                    if (ms[i] == null) continue;
                    var n = ms[i].name;
                    if (n.StartsWith("plaster")) { ms[i] = wall; changed = true; }
                    else if (n.StartsWith("shutter")) { ms[i] = shut; changed = true; }
                }
                if (changed) r.sharedMaterials = ms;
            }
        }

        /// Shop names on a kit house's sign boards (as KitBuilder.FillChunk does).
        static void KitSigns(Transform house, int side, System.Random rnd, Font font, string[] names)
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

        /// A shop name on one of our own houses' sign boards (StreetDecor.Townhouse gives the place).
        static void SignText(Transform parent, Vector3 localPos, int side, Font font, string name)
        {
            if (font == null) return;
            var tg = new GameObject("SignText"); tg.transform.SetParent(parent, false);
            tg.transform.localPosition = localPos; tg.transform.localRotation = Quaternion.Euler(0, side > 0 ? 90 : -90, 0);
            var tm = tg.AddComponent<TextMesh>(); tm.font = font; tm.text = ArabicText.Visual(name);
            tm.fontSize = 64; tm.characterSize = .075f; tm.anchor = TextAnchor.MiddleCenter; tm.color = new Color(.12f, .14f, .2f);
            tg.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        }

        /// The palette texture: no mipmaps and no compression, so every piece keeps its exact colour at any distance.
        static Texture2D AtlasTex()
        {
            var px = StreetDecor.AtlasPixels();
            int n = StreetDecor.AtlasSize;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false); t.SetPixels32(px); t.Apply();
            var path = $"{Gen}/street_atlas.png"; File.WriteAllBytes(path, t.EncodeToPNG()); Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.mipmapEnabled = false; imp.filterMode = FilterMode.Point; imp.wrapMode = TextureWrapMode.Clamp;
            imp.textureCompression = TextureImporterCompression.Uncompressed; imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // procedural detail textures for the street (grey-ish, about 1.0 bright, so they multiply the material colour)
        static float Hash2(int x, int y, int seed) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041); h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xFFFF) / 65535f; } }
        static float Smooth(float x, float y, int cells, int size, int seed)
        {   // tileable value noise
            float fx = x * cells / size, fy = y * cells / size; int x0 = Mathf.FloorToInt(fx), y0 = Mathf.FloorToInt(fy);
            float tx = fx - x0, ty = fy - y0; tx = tx * tx * (3 - 2 * tx); ty = ty * ty * (3 - 2 * ty);
            float V(int a, int b) => Hash2(((a % cells) + cells) % cells, ((b % cells) + cells) % cells, seed);
            return Mathf.Lerp(Mathf.Lerp(V(x0, y0), V(x0 + 1, y0), tx), Mathf.Lerp(V(x0, y0 + 1), V(x0 + 1, y0 + 1), tx), ty);
        }
        /// Hand-trowelled plaster: soft blotches and a fine grain.
        static Color32[] PlasterNoise
        {
            get
            {
                const int N = 128; var p = new Color32[N * N];
                for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    float v = .9f + Smooth(x, y, 4, N, 11) * .07f + Smooth(x, y, 16, N, 12) * .04f - Hash2(x, y, 13) * .035f;
                    byte b = (byte)Mathf.Clamp(v * 255f, 0, 255); p[y * N + x] = new Color32(b, b, b, 255);
                }
                return p;
            }
        }
        /// Louvred shutter slats: lighter boards with a thin shadow under each.
        static Color32[] Slats
        {
            get
            {
                const int N = 64; var p = new Color32[N * N];
                for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    int s = y % 8; float v = s == 0 ? .62f : s == 1 ? .8f : .95f + (s - 4) * .01f;
                    v -= Hash2(x / 4, y, 21) * .04f;
                    byte b = (byte)Mathf.Clamp(v * 255f, 0, 255); p[y * N + x] = new Color32(b, b, b, 255);
                }
                return p;
            }
        }
        /// Pavement: 50 cm square slabs, every few a warmer one, with mortar joints.
        static Color32[] PavementTiles
        {
            get
            {
                const int N = 128, T = 32; var p = new Color32[N * N];
                for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    int tx = x / T, ty = y / T; bool joint = x % T < 2 || y % T < 2;
                    float tone = Hash2(tx, ty, 31), v = joint ? .62f : .9f + tone * .1f - Smooth(x, y, 8, N, 32) * .06f;
                    bool warm = tone > .72f;
                    p[y * N + x] = new Color32((byte)Mathf.Clamp(v * 255f, 0, 255), (byte)Mathf.Clamp(v * (warm ? 232f : 250f), 0, 255), (byte)Mathf.Clamp(v * (warm ? 205f : 240f), 0, 255), 255);
                }
                return p;
            }
        }

        // ---------- endless section set pieces ----------
        static void BuildSectionPrefabs(EndlessStreet st, HaraPalette pal, Material white, Font font)
        {
            var leaves = Mat("Leaves", new Color32(0x4E, 0x7D, 0x3A, 255), .85f);
            var lamp = Mat("LampGlow", new Color32(0xFF, 0xE0, 0x9A, 255), .3f, null, new Color(1.6f, 1.2f, .5f));
            var tiles = Mat("CourtyardTiles", new Color32(0xE8, 0xDE, 0xC8, 255), .7f, Tex("tiles", Tiles));
            float H = Section.RoofHeight;

            // bend (built turning right; EndlessStreet mirrors it): corner houses across the far end, turn chevrons on the outside
            var bend = new GameObject("SecBend").transform;
            bool kit = KitBuilder.Available;
            var turned = Quaternion.Euler(0, -35, 0) * Vector3.back;   // the corner houses face the runner across the turn
            if (kit && K(bend, "house_e", new Vector3(8.2f, 0, 3.6f), turned) && K(bend, "house_d", new Vector3(-9f, 0, 7.5f), turned))
                K(bend, "power_pole", new Vector3(4.6f, 0, -2f), Vector3.left);
            else
            {
                P(bend, "Corner", PrimitiveType.Cube, new Vector3(9f, 6f, 8f), new Vector3(10f, 12f, 9f), pal.Limestone, new Vector3(0, -35, 0));
                P(bend, "CornerAwning", PrimitiveType.Cube, new Vector3(5.2f, 2.9f, 4.6f), new Vector3(1.2f, .08f, 6f), pal.Awning, new Vector3(0, -35, 14));
                P(bend, "FarSide", PrimitiveType.Cube, new Vector3(-9.5f, 7f, 12f), new Vector3(8f, 14f, 10f), pal.Limestone, new Vector3(0, -35, 0));
            }
            for (int i = 0; i < 4; i++)
            {
                float z = -12f + i * 4f;
                P(bend, "ChevronPole", PrimitiveType.Cylinder, new Vector3(-4.4f, .9f, z), new Vector3(.08f, .9f, .08f), pal.Asphalt);
                P(bend, "Chevron", PrimitiveType.Cube, new Vector3(-4.4f, 2.0f, z), new Vector3(1.1f, .7f, .06f), pal.AmberBox, new Vector3(0, 20, 0));
            }
            st.Bend = SavePrefab(bend.gameObject);

            // courtyard module, 30 m: tiled square, arch over the entrance (decorative, fades), trees, benches, lanterns
            var yard = new GameObject("SecCourtyard").transform;
            P(yard, "Tiles", PrimitiveType.Cube, new Vector3(0, .006f, 15f), new Vector3(6.4f, .012f, 30f), tiles);
            var arch = new GameObject("Arch").transform; arch.SetParent(yard, false);
            P(arch, "PillarL", PrimitiveType.Cube, new Vector3(-3.7f, 3f, 0), new Vector3(.6f, 6f, .6f), pal.Limestone);
            P(arch, "PillarR", PrimitiveType.Cube, new Vector3(3.7f, 3f, 0), new Vector3(.6f, 6f, .6f), pal.Limestone);
            P(arch, "Lintel", PrimitiveType.Cube, new Vector3(0, 6.3f, 0), new Vector3(8.2f, .7f, .6f), pal.Limestone);
            arch.gameObject.AddComponent<DecorFade>().Faded = pal.Fade;
            foreach (int side in new[] { -1, 1 })
            {
                var inward = new Vector3(-side, 0, 0);
                foreach (float z in new[] { 8f, 22f })
                    if (!(kit && K(yard, side < 0 ? "palm_tree" : "plant_pot_big", new Vector3(side * 5.2f, 0, z), inward, side < 0 ? .7f : 1.3f)))
                    {
                        P(yard, "Trunk", PrimitiveType.Cylinder, new Vector3(side * 4.7f, 1.1f, z), new Vector3(.25f, 1.1f, .25f), pal.Wall);
                        P(yard, "Canopy", PrimitiveType.Sphere, new Vector3(side * 4.7f, 2.9f, z), new Vector3(2.2f, 1.6f, 2.2f), leaves);
                    }
                if (!(kit && K(yard, "bench", new Vector3(side * 4.9f, 0, 15f), inward)))
                    P(yard, "Bench", PrimitiveType.Cube, new Vector3(side * 4.9f, .45f, 15f), new Vector3(.5f, .12f, 2f), pal.Wall);
                foreach (float z in new[] { 4f, 26f })
                    if (!(kit && K(yard, "lamp_post", new Vector3(side * 3.7f, 0, z), inward)))
                    {
                        P(yard, "LampPost", PrimitiveType.Cylinder, new Vector3(side * 3.6f, 1.6f, z), new Vector3(.08f, 1.6f, .08f), pal.Asphalt);
                        P(yard, "Lamp", PrimitiveType.Sphere, new Vector3(side * 3.6f, 3.3f, z), Vector3.one * .35f, lamp);
                    }
            }
            P(yard, "WallFountain", PrimitiveType.Cube, new Vector3(-5.3f, 1f, 15f), new Vector3(.3f, 2f, 1.6f), white);
            P(yard, "Basin", PrimitiveType.Cylinder, new Vector3(-4.9f, .25f, 15f), new Vector3(1.1f, .25f, 1.1f), pal.Glass);
            // round v5: pots of flowers round the square, merged into one mesh saved with the prefab
            if (StreetDecor.Use != null)
            {
                var flowers = new GameObject("Flowers").transform; flowers.SetParent(yard, false);
                var frnd = new System.Random(19);
                foreach (int side in new[] { -1, 1 }) foreach (float z in new[] { 11f, 19f }) StreetDecor.PotGroup(flowers, frnd, side, z);
                StreetDecor.Merge(flowers);
                int fm = 0;
                foreach (var mf in flowers.GetComponentsInChildren<MeshFilter>(true)) AssetDatabase.CreateAsset(mf.sharedMesh, $"{Gen}/courtyard_flowers_{fm++}.asset");
            }
            st.Courtyard = SavePrefab(yard.gameObject);

            // rooftops: stairs up (1 m long, scaled to the ramp), a 1 m roof deck with parapets and the house wall under it
            var ramp = new GameObject("SecRoofRamp").transform;
            for (int i = 0; i < 10; i++)
            {
                float top = H * (i + 1) / 10f;
                P(ramp, "Step", PrimitiveType.Cube, new Vector3(0, top / 2f, (i + .5f) / 10f), new Vector3(6.4f, top, .1f), pal.Limestone);
            }
            P(ramp, "RailL", PrimitiveType.Cube, new Vector3(-3.35f, H / 2f + .4f, .5f), new Vector3(.12f, .12f, 1f), pal.Asphalt);
            P(ramp, "RailR", PrimitiveType.Cube, new Vector3(3.35f, H / 2f + .4f, .5f), new Vector3(.12f, .12f, 1f), pal.Asphalt);
            st.RoofRamp = SavePrefab(ramp.gameObject);

            var deck = new GameObject("SecRoofDeck").transform;
            P(deck, "Slab", PrimitiveType.Cube, new Vector3(0, H - .15f, .5f), new Vector3(6.6f, .3f, 1f), pal.Limestone);
            P(deck, "House", PrimitiveType.Cube, new Vector3(0, (H - .3f) / 2f, .5f), new Vector3(6.6f, H - .3f, 1f), white);
            P(deck, "ParapetL", PrimitiveType.Cube, new Vector3(-3.4f, H + .3f, .5f), new Vector3(.2f, .6f, 1f), pal.Limestone);
            P(deck, "ParapetR", PrimitiveType.Cube, new Vector3(3.4f, H + .3f, .5f), new Vector3(.2f, .6f, 1f), pal.Limestone);
            st.RoofDeck = SavePrefab(deck.gameObject);

            // restaurant (built for the right-hand lane; mirrored for the left): lit sign seen from the bend, open terrace front
            float lane = RunRules.LaneX(2);
            var front = new GameObject("SecRestaurantFront").transform;
            P(front, "Sign", PrimitiveType.Cube, new Vector3(lane, 3.7f, 0), new Vector3(2.6f, 1.1f, .15f), pal.Awning);
            P(front, "SignFrame", PrimitiveType.Cube, new Vector3(lane, 3.7f, .02f), new Vector3(2.8f, 1.3f, .1f), lamp);
            P(front, "Post", PrimitiveType.Cylinder, new Vector3(lane + 1.25f, 2.1f, 0), new Vector3(.12f, 2.1f, .12f), pal.Asphalt);
            if (font != null)
            {
                var tg = new GameObject("SignText"); tg.transform.SetParent(front, false);
                tg.transform.localPosition = new Vector3(lane, 3.7f, -.1f);
                var tm = tg.AddComponent<TextMesh>(); tm.font = font; tm.text = ArabicText.Visual("مطعم");
                tm.characterSize = .12f; tm.fontSize = 64; tm.anchor = TextAnchor.MiddleCenter; tm.color = Color.white;
                tg.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            }
            st.RestaurantFront = SavePrefab(front.gameObject);

            var canopy = new GameObject("SecRestaurantCanopy").transform;
            P(canopy, "Awning", PrimitiveType.Cube, new Vector3(lane, 3.0f, .5f), new Vector3(2.4f, .08f, 1f), pal.Awning);
            P(canopy, "Floor", PrimitiveType.Cube, new Vector3(lane, .006f, .5f), new Vector3(2.2f, .012f, 1f), tiles);
            P(canopy, "Glass", PrimitiveType.Cube, new Vector3(3.5f, 1.3f, .5f), new Vector3(.08f, 2.6f, 1f), pal.Glass);
            P(canopy, "Counter", PrimitiveType.Cube, new Vector3(4.4f, .5f, .5f), new Vector3(.8f, 1f, 1f), pal.Wall);
            if (kit) K(canopy, "crate_stack", new Vector3(4.9f, 0, .5f), Vector3.left, .6f);
            st.RestaurantCanopy = SavePrefab(canopy.gameObject);

            // washing-line poles; the high line and its cloths are decorative and fade, the low line is the hazard
            var poles = new GameObject("SecClothesPoles").transform;
            foreach (int side in new[] { -1, 1 }) P(poles, "Pole", PrimitiveType.Cylinder, new Vector3(side * 3.5f, 1.85f, 0), new Vector3(.09f, 1.85f, .09f), pal.Wall);
            var high = new GameObject("HighLine").transform; high.SetParent(poles, false);
            P(high, "Rope", PrimitiveType.Cylinder, new Vector3(0, 3.6f, 0), new Vector3(.025f, 3.5f, .025f), pal.Asphalt, new Vector3(0, 0, 90));
            for (int k = -2; k <= 2; k++) P(high, "Cloth", PrimitiveType.Cube, new Vector3(k * 1.3f, 3.3f, 0), new Vector3(.8f, .55f, .03f), k % 2 == 0 ? white : pal.Awning);
            high.gameObject.AddComponent<DecorFade>().Faded = pal.Fade;
            st.ClothesPoles = SavePrefab(poles.gameObject);
        }

        /// A kit model placed in a set piece; null (and nothing placed) when the kit is missing, so the caller falls back.
        static GameObject K(Transform parent, string model, Vector3 pos, Vector3 front, float scale = 1f)
        {
            var g = KitBuilder.Spawn(model, front, parent);
            if (g == null) return null;
            g.transform.localPosition = pos; g.transform.localScale *= scale;
            return g;
        }

        static GameObject P(Transform parent, string name, PrimitiveType t, Vector3 pos, Vector3 scale, Material m, Vector3 euler = default)
        {
            var g = GameObject.CreatePrimitive(t); Object.DestroyImmediate(g.GetComponent<Collider>());
            g.name = name; g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localScale = scale; g.transform.localEulerAngles = euler;
            g.GetComponent<Renderer>().sharedMaterial = m;   // not static: these pieces are pooled and moved at runtime
            return g;
        }

        static GameObject SavePrefab(GameObject go)
        {
            var path = $"{Prefabs}/{go.name}.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        static Color32[] Tiles
        {
            get
            {
                const int N = 64; var p = new Color32[N * N];
                for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    int cx = x % 16 - 8, cy = y % 16 - 8;
                    bool star = System.Math.Abs(cx) + System.Math.Abs(cy) < 5;
                    bool joint = x % 16 == 0 || y % 16 == 0;
                    p[y * N + x] = joint ? new Color32(150, 140, 120, 255) : star ? new Color32(0x1F, 0x5C, 0x6E, 255) : new Color32(232, 222, 200, 255);
                }
                return p;
            }
        }

        // ---------- the bedroom (Runtime/BedroomView.cs), far off the street at x = 300 ----------
        static BedroomView BuildRoom(HaraHud hud)
        {
            var root = new GameObject("Bedroom").transform; root.position = new Vector3(300, 0, 0);
            var view = root.gameObject.AddComponent<BedroomView>();
            var wood = Mat("RoomFloor", new Color32(0xB7, 0x86, 0x55, 255), .55f, Tex("roomfloor", Stripes(new Color32(0xB7, 0x86, 0x55, 255), new Color32(0xA3, 0x74, 0x46, 255), 8, false)));
            var wall = Mat("RoomWall", new Color32(0xF2, 0xE3, 0xC6, 255), .85f);
            var wall2 = Mat("RoomWallAccent", new Color32(0x9C, 0xC9, 0xD8, 255), .85f);
            var frame = Mat("RoomWood", new Color32(0x6B, 0x45, 0x2A, 255), .5f);
            var sheet = Mat("RoomSheet", new Color32(0xF7, 0xF4, 0xEE, 255), .9f);
            var plain = Mat("RoomBlanketPlain", new Color32(0x8E, 0x93, 0x9A, 255), .9f);
            var fancy = Mat("RoomBlanket", new Color32(0xD9, 0x4F, 0x3D, 255), .85f, Tex("blanket", Stripes(new Color32(0xD9, 0x4F, 0x3D, 255), new Color32(0xF5, 0xC5, 0x3A, 255), 6, true)));
            var sky = Mat("RoomWindow", new Color32(0x9F, 0xD3, 0xF0, 255), .1f, null, new Color(.55f, .8f, 1f));
            var gold = Mat("TrophyGold", new Color32(0xE8, 0xB9, 0x30, 255), .15f); gold.SetFloat("_Metallic", .9f);
            var silver = Mat("TrophySilver", new Color32(0xC8, 0xCC, 0xD2, 255), .15f); silver.SetFloat("_Metallic", .9f);
            var bronze = Mat("TrophyBronze", new Color32(0xB0, 0x6A, 0x35, 255), .2f); bronze.SetFloat("_Metallic", .9f);
            var star = Mat("StarLampGlow", new Color32(0xFF, 0xE6, 0x9A, 255), .2f, null, new Color(2.2f, 1.7f, .7f));
            var poster = Mat("Poster", Color.white, .9f, Tex("poster", Chevrons(new Color32(0x1F, 0x5C, 0x6E, 255), new Color32(0xF5, 0xA6, 0x23, 255))));

            Box(root, "Floor", new Vector3(0, -.05f, 0), new Vector3(6, .1f, 5), wood);
            Box(root, "BackWall", new Vector3(0, 1.6f, -2.5f), new Vector3(6, 3.2f, .12f), wall);
            Box(root, "LeftWall", new Vector3(-3, 1.6f, 0), new Vector3(.12f, 3.2f, 5), wall2);
            Box(root, "RightWall", new Vector3(3, 1.6f, 0), new Vector3(.12f, 3.2f, 5), wall2);
            Box(root, "Window", new Vector3(1.2f, 1.9f, -2.43f), new Vector3(1.4f, 1.1f, .02f), sky);
            Box(root, "WindowFrame", new Vector3(1.2f, 1.9f, -2.42f), new Vector3(1.55f, .08f, .04f), frame);
            Box(root, "WindowFrameV", new Vector3(1.2f, 1.9f, -2.42f), new Vector3(.08f, 1.2f, .04f), frame);
            // bed against the left wall
            Box(root, "BedFrame", new Vector3(-2.0f, .22f, -.9f), new Vector3(1.3f, .44f, 2.2f), frame);
            Box(root, "Mattress", new Vector3(-2.0f, .52f, -.9f), new Vector3(1.2f, .18f, 2.1f), sheet);
            Box(root, "Pillow", new Vector3(-2.0f, .68f, -1.8f), new Vector3(.8f, .14f, .4f), sheet);
            view.BlanketPlain = Box(root, "BlanketPlain", new Vector3(-2.0f, .64f, -.55f), new Vector3(1.24f, .06f, 1.4f), plain);
            view.Blanket = Box(root, "Blanket", new Vector3(-2.0f, .64f, -.55f), new Vector3(1.26f, .07f, 1.45f), fancy);
            // desk and the trophy shelf on the right
            Box(root, "Desk", new Vector3(2.1f, .75f, -1.6f), new Vector3(1.4f, .06f, .7f), frame);
            foreach (var x in new[] { 1.5f, 2.7f }) Box(root, "DeskLeg", new Vector3(x, .37f, -1.6f), new Vector3(.06f, .74f, .6f), frame);
            Box(root, "Shelf", new Vector3(2.1f, 2.05f, -2.3f), new Vector3(1.6f, .06f, .3f), frame);
            var cups = new[] { bronze, silver, gold }; view.Trophies = new GameObject[3];
            for (int i = 0; i < 3; i++)
            {
                var cup = new GameObject("Trophy" + i).transform; cup.SetParent(root, false); cup.localPosition = new Vector3(1.6f + i * .5f, 2.08f, -2.3f);
                P(cup, "Base", PrimitiveType.Cube, new Vector3(0, .04f, 0), new Vector3(.16f, .08f, .16f), frame);
                P(cup, "Stem", PrimitiveType.Cylinder, new Vector3(0, .14f, 0), new Vector3(.04f, .06f, .04f), cups[i]);
                P(cup, "Cup", PrimitiveType.Sphere, new Vector3(0, .28f, 0), new Vector3(.2f, .2f + i * .03f, .2f), cups[i]);
                view.Trophies[i] = cup.gameObject;
            }
            view.Poster = Box(root, "Poster", new Vector3(-.6f, 2.0f, -2.42f), new Vector3(.9f, 1.2f, .02f), poster);
            var lamp = new GameObject("StarLamp").transform; lamp.SetParent(root, false); lamp.localPosition = new Vector3(2.5f, .78f, -1.5f);
            P(lamp, "Stand", PrimitiveType.Cylinder, new Vector3(0, .12f, 0), new Vector3(.05f, .12f, .05f), frame);
            P(lamp, "Glow", PrimitiveType.Sphere, new Vector3(0, .34f, 0), Vector3.one * .26f, star);
            var pl = new GameObject("StarLight").AddComponent<Light>(); pl.transform.SetParent(lamp, false); pl.transform.localPosition = new Vector3(0, .4f, .2f);
            pl.type = LightType.Point; pl.range = 4; pl.intensity = 2.5f; pl.color = new Color(1f, .82f, .5f); pl.shadows = LightShadows.None;
            view.StarLamp = lamp.gameObject;
            var cat = KitBuilder.Available ? KitBuilder.Spawn("cat_sitting", Vector3.forward, root) : null;
            if (cat != null) { cat.transform.localPosition = new Vector3(-1.9f, .66f, .2f); cat.transform.localScale *= 1.2f; view.Cat = cat; }
            var roomLight = new GameObject("RoomLight").AddComponent<Light>(); roomLight.transform.SetParent(root, false); roomLight.transform.localPosition = new Vector3(0, 2.8f, .5f);
            roomLight.type = LightType.Point; roomLight.range = 9; roomLight.intensity = 3f; roomLight.color = new Color(1f, .93f, .82f); roomLight.shadows = LightShadows.Soft;
            var pose = new GameObject("RoomCamera").transform; pose.SetParent(root, false); pose.localPosition = new Vector3(.2f, 1.75f, 3.4f);
            pose.localRotation = Quaternion.LookRotation(new Vector3(-.15f, -.32f, -1f)); view.CamPose = pose;

            // its panel: three buy buttons, back, coins and trophies
            var safe = hud.transform.Find("Safe");
            var panel = Rect("RoomPanel", safe, Vector2.zero, Vector2.one).gameObject; view.Panel = panel;
            view.Coins = Txt(panel.transform, "RoomCoins", new Vector2(.05f, .9f), new Vector2(.95f, .96f), 50, TextAnchor.MiddleCenter);
            view.Coins.gameObject.AddComponent<Outline>().effectDistance = new Vector2(3, -3);
            view.Info = Txt(panel.transform, "RoomInfo", new Vector2(.05f, .84f), new Vector2(.95f, .89f), 36, TextAnchor.MiddleCenter);
            view.Info.gameObject.AddComponent<Outline>().effectDistance = new Vector2(3, -3);
            view.Buy = new Button[Room.Shop.Length];
            for (int i = 0; i < view.Buy.Length; i++)
            {
                float y = .25f - i * .075f;
                view.Buy[i] = Btn(panel.transform, "Buy" + i, Room.Shop[i].Id, new Vector2(.12f, y), new Vector2(.88f, y + .062f), new Color(.98f, .8f, .35f));
                view.Buy[i].GetComponentInChildren<Text>().fontSize = 44;
            }
            view.Missions = Txt(panel.transform, "RoomMissions", new Vector2(.05f, .64f), new Vector2(.95f, .82f), 34, TextAnchor.UpperCenter);
            view.Missions.gameObject.AddComponent<Outline>().effectDistance = new Vector2(3, -3);
            view.OutfitNext = Btn(panel.transform, "OutfitNext", "الطقم", new Vector2(.05f, .335f), new Vector2(.55f, .395f), new Color(.55f, .8f, .98f));
            view.OutfitAct = Btn(panel.transform, "OutfitAct", "البسه", new Vector2(.57f, .335f), new Vector2(.95f, .395f), new Color(.6f, .9f, .55f));
            view.OutfitNext.GetComponentInChildren<Text>().fontSize = 38; view.OutfitAct.GetComponentInChildren<Text>().fontSize = 38;
            view.Back = Btn(panel.transform, "RoomBack", "رجوع", new Vector2(.3f, .03f), new Vector2(.7f, .085f), new Color(.92f, .92f, .95f));
            panel.SetActive(false);
            return view;
        }

        static GameObject Bubble(Transform kid, Material m)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.DestroyImmediate(b.GetComponent<Collider>());
            b.name = "ShieldBubble"; b.transform.SetParent(kid, false); b.transform.localPosition = new Vector3(0, .95f, 0); b.transform.localScale = new Vector3(1.5f, 2.1f, 1.5f);
            var r = b.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off;
            b.SetActive(false); return b;
        }

        /// The flying carpet: the kit rug when it is there, a patterned slab otherwise; HaraGame lifts the runner onto it.
        static GameObject CarpetUnder(Transform kid)
        {
            var root = new GameObject("Carpet"); root.transform.SetParent(kid, false); root.transform.localPosition = new Vector3(0, -.05f, 0);
            var rug = KitBuilder.Available ? KitBuilder.Spawn("haz_rug", Vector3.back, root.transform) : null;
            if (rug != null) { rug.transform.localPosition = Vector3.zero; rug.transform.localRotation = Quaternion.Euler(0, 0, 0); var b = KitBuilder.BoundsOf(rug); rug.transform.localScale = new Vector3(1.4f / Mathf.Max(.1f, b.size.x), .08f / Mathf.Max(.01f, b.size.y), 2.2f / Mathf.Max(.1f, b.size.z)); }
            else
            {
                var c = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(c.GetComponent<Collider>());
                c.transform.SetParent(root.transform, false); c.transform.localScale = new Vector3(1.4f, .06f, 2.2f);
                c.GetComponent<Renderer>().sharedMaterial = Mat("CarpetCloth", new Color32(0x7A, 0x2E, 0x5C, 255), .8f, Tex("carpet", Stripes(new Color32(0x7A, 0x2E, 0x5C, 255), new Color32(0xE8, 0xB8, 0x4A, 255), 6, false)));
            }
            root.SetActive(false); return root;
        }

        static void Blob(Transform owner, Material m, float size)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(q.GetComponent<Collider>());
            q.name = "BlobShadow"; q.transform.SetParent(owner, false); q.transform.localPosition = new Vector3(0, .03f, 0);
            q.transform.localRotation = Quaternion.Euler(90, 0, 0); q.transform.localScale = new Vector3(size, size, 1);
            var r = q.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            q.AddComponent<BlobShadow>();
        }

        /// Kit models for the obstacles; HaraPalette falls back to its primitive shapes for anything missing.
        static void KitHazards(HaraPalette pal)
        {
            pal.MBox = KitBuilder.Prefab("haz_box", Vector3.back);
            pal.MRug = KitBuilder.Prefab("haz_rug", Vector3.back);
            pal.MWall = KitBuilder.Prefab("haz_wall", Vector3.back);
            pal.MMelon = KitBuilder.Prefab("haz_melon", Vector3.back);
            pal.MSlipper = KitBuilder.Prefab("haz_slipper", Vector3.back, 2.2f);   // larger than life so it reads in flight
            pal.MCoin = KitBuilder.Prefab("coin", Vector3.back);
            pal.MStall = KitBuilder.Prefab("haz_stall", Vector3.back);
            pal.MCat = KitBuilder.Prefab("cat_sitting", Vector3.right, 1.4f);   // faces +x; HaraGame turns it to face its run
            pal.MFruitStand = KitBuilder.Prefab("fruit_stand", Vector3.back);
            pal.MBike = KitBuilder.Prefab("bike", Vector3.right);   // parked across the lane at the school barrier
            pal.Shadow = KitBuilder.BlobShadow();
            EditorUtility.SetDirty(pal);
        }

        static Volume PostFx()
        {
            var path = Root + "/Settings/MomNextPost.asset";
            AssetDatabase.DeleteAsset(path);
            var prof = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(prof, path);
            T Add<T>() where T : VolumeComponent { var c = prof.Add<T>(true); c.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(c, prof); return c; }
            var tone = Add<Tonemapping>(); tone.mode.Override(TonemappingMode.Neutral);
            var bloom = Add<Bloom>(); bloom.threshold.Override(1.15f); bloom.intensity.Override(.45f); bloom.scatter.Override(.6f); bloom.tint.Override(new Color(1f, .92f, .8f));
            var col = Add<ColorAdjustments>(); col.postExposure.Override(-.12f); col.contrast.Override(10f); col.saturation.Override(20f);   // round v5: a brighter, warmer, more colourful street
            var wb = Add<WhiteBalance>(); wb.temperature.Override(10f); wb.tint.Override(2f);
            var vig = Add<Vignette>(); vig.intensity.Override(.16f); vig.smoothness.Override(.45f);
            var sm = Add<ShadowsMidtonesHighlights>(); sm.shadows.Override(new Vector4(.95f, .97f, 1.08f, 0f)); sm.highlights.Override(new Vector4(1.04f, 1.01f, .95f, 0f));
            EditorUtility.SetDirty(prof); AssetDatabase.SaveAssets();
            var go = new GameObject("PostFx"); var vol = go.AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 0; vol.sharedProfile = prof;
            return vol;
        }

        // ---------- characters ----------
        static Transform Character(string name, string model, Color placeholder)
        {
            var root = new GameObject(name).transform;
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{Chars}/{model}.fbx");
            Animator anim = null;
            if (fbx != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(fbx); inst.transform.SetParent(root, false);
                anim = inst.GetComponent<Animator>(); if (anim == null) anim = inst.AddComponent<Animator>(); // Unity fake-null: no ?? on components
                anim.runtimeAnimatorController = Controller(model, $"{Chars}/{model}.fbx");
                anim.applyRootMotion = false;
            }
            else
            {
                // honest placeholder until Tools/sync_characters.sh copies the Blender exports in
                var body = GameObject.CreatePrimitive(PrimitiveType.Capsule); Object.DestroyImmediate(body.GetComponent<Collider>());
                body.name = "Placeholder"; body.transform.SetParent(root, false); body.transform.localPosition = new Vector3(0, .9f, 0); body.transform.localScale = new Vector3(.6f, .9f, .6f);
                body.GetComponent<Renderer>().sharedMaterial = Mat(name + "Placeholder", placeholder, .6f);
            }
            var cr = root.gameObject.AddComponent<CharacterRig>(); cr.Anim = anim;
            return root;
        }

        // Mom and Grandma are built from the same mom.fbx: making Grandma's controller used to delete Mom's (same path), so
        // Mom's animator lost every clip and she glided along with no run (Ahmad 18 Dec). One controller per model per build.
        static readonly System.Collections.Generic.Dictionary<string, RuntimeAnimatorController> _built = new System.Collections.Generic.Dictionary<string, RuntimeAnimatorController>();
        static RuntimeAnimatorController Controller(string model, string fbxPath)
        {
            var path = $"{Gen}/{model}.controller";
            if (_built.TryGetValue(path, out var made) && made != null) return made;
            AssetDatabase.DeleteAsset(path);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(path);
            var sm = ac.layers[0].stateMachine;
            foreach (var clip in AssetDatabase.LoadAllAssetsAtPath(fbxPath).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")))
            {
                var s = sm.AddState(CharacterImport.Short(clip.name)); s.motion = clip;
                if (s.name == "Idle") sm.defaultState = s;
            }
            _built[path] = ac;
            Debug.Log("[MomNext] scene controller " + model + ": " + string.Join(",", ac.layers[0].stateMachine.states.Select(x => x.state.name)));
            return ac;
        }

        // ---------- UI (inside the safe area; start and retry anchored to the bottom) ----------
        static HaraHud BuildUi()
        {
            var es = new GameObject("EventSystem"); es.AddComponent<EventSystem>(); es.AddComponent<StandaloneInputModule>();
            var cv = new GameObject("Canvas").AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay;
            var sc = cv.gameObject.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1080, 1920); sc.matchWidthOrHeight = .5f;
            cv.gameObject.AddComponent<GraphicRaycaster>();
            var safe = Rect("Safe", cv.transform, Vector2.zero, Vector2.one); safe.gameObject.AddComponent<SafeArea>();
            var hud = cv.gameObject.AddComponent<HaraHud>();
            hud.Score = Txt(safe, "Score", new Vector2(.55f, .93f), new Vector2(.97f, .99f), 46, TextAnchor.MiddleRight);
            hud.Coins = Txt(safe, "Coins", new Vector2(.03f, .93f), new Vector2(.45f, .99f), 46, TextAnchor.MiddleLeft);
            hud.Clock = Txt(safe, "Clock", new Vector2(.4f, .93f), new Vector2(.6f, .99f), 40, TextAnchor.MiddleCenter);
            hud.Band = Txt(safe, "Band", new Vector2(.03f, .86f), new Vector2(.97f, .9f), 36, TextAnchor.MiddleRight);
            hud.GapFill = Bar(safe, "Gap", .842f, new Color(.13f, .83f, .93f));
            hud.AngerFill = Bar(safe, "Anger", .825f, new Color(.9f, .25f, .2f));
            hud.Cue = Txt(safe, "Cue", new Vector2(.05f, .66f), new Vector2(.95f, .76f), 62, TextAnchor.MiddleCenter);
            hud.Cue.gameObject.AddComponent<Outline>().effectDistance = new Vector2(3, -3);
            hud.Bubble = Txt(safe, "Bubble", new Vector2(.14f, .6f), new Vector2(.86f, .655f), 32, TextAnchor.MiddleCenter);   // Ahmad 20 Dec: smaller, so it covers less of the street
            hud.Bubble.color = new Color(.1f, .1f, .12f);
            var bubbleBg = hud.Bubble.gameObject.AddComponent<Outline>(); bubbleBg.effectColor = Color.white; bubbleBg.effectDistance = new Vector2(4, -4);

            hud.StartPanel = Panel(safe, "StartPanel", new Color(0, 0, 0, 0)).gameObject;   // see-through: the street and the kid show behind the menu
            hud.StartPanel.GetComponent<Image>().raycastTarget = false;
            var title = Txt(hud.StartPanel.transform, "Title", new Vector2(.05f, .79f), new Vector2(.95f, .91f), 80, TextAnchor.MiddleCenter);
            hud.Title = title;
            var tOut = title.gameObject.AddComponent<Outline>(); tOut.effectColor = new Color(.25f, .12f, .05f, .9f); tOut.effectDistance = new Vector2(5, -5);
            title.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(0, -9);
            title.color = new Color(1f, .86f, .3f);
            title.gameObject.AddComponent<ArabicStatic>().Logical = "اهرب من أمك\nالحارة";
            hud.Start = Btn(hud.StartPanel.transform, "Start", "يلا اهرب!", new Vector2(.15f, .06f), new Vector2(.85f, .14f), new Color(.98f, .75f, .15f));
            hud.Skip = Btn(hud.StartPanel.transform, "Skip", "ابدأ من الثانية 20", new Vector2(.25f, .305f), new Vector2(.75f, .35f), new Color(.85f, .9f, .95f));
            hud.SkipButton = hud.Skip.gameObject;
            hud.Endless = Btn(hud.StartPanel.transform, "Endless", "جري بلا نهاية", new Vector2(.15f, .155f), new Vector2(.85f, .215f), new Color(.13f, .83f, .93f));
            hud.LangToggle = Btn(hud.StartPanel.transform, "Lang", "English", new Vector2(.68f, .93f), new Vector2(.95f, .975f), new Color(.95f, .95f, .95f));
            hud.Daily = Btn(hud.StartPanel.transform, "Daily", "تحدي اليوم", new Vector2(.15f, .23f), new Vector2(.49f, .29f), new Color(.62f, .45f, .85f));
            hud.AsMom = Btn(hud.StartPanel.transform, "AsMom", "العب دور الأم", new Vector2(.51f, .23f), new Vector2(.85f, .29f), new Color(.95f, .5f, .62f));
            hud.Quality = Btn(hud.StartPanel.transform, "Quality", "الرسم", new Vector2(.05f, .93f), new Vector2(.42f, .975f), new Color(.95f, .95f, .95f));
            hud.Quality.GetComponentInChildren<Text>().fontSize = 40;
            hud.Room = Btn(hud.StartPanel.transform, "Room", "غرفتي", new Vector2(.3f, .425f), new Vector2(.7f, .475f), new Color(.98f, .55f, .45f));
            hud.Room.GetComponentInChildren<Text>().fontSize = 40;
            hud.Code = CodeField(hud.StartPanel.transform, new Vector2(.25f, .365f), new Vector2(.75f, .41f));
            hud.Distance = Txt(safe, "Distance", new Vector2(.25f, .93f), new Vector2(.75f, .99f), 40, TextAnchor.MiddleCenter);
            hud.Best = Txt(safe, "Best", new Vector2(.03f, .78f), new Vector2(.97f, .815f), 30, TextAnchor.MiddleCenter);

            hud.ResultPanel = Panel(safe, "ResultPanel", new Color(0, 0, 0, .55f)).gameObject;
            hud.ResultTitle = Txt(hud.ResultPanel.transform, "ResultTitle", new Vector2(.05f, .62f), new Vector2(.95f, .74f), 80, TextAnchor.MiddleCenter);
            hud.ResultBody = Txt(hud.ResultPanel.transform, "ResultBody", new Vector2(.05f, .36f), new Vector2(.95f, .6f), 50, TextAnchor.UpperCenter);
            hud.Retry = Btn(hud.ResultPanel.transform, "Retry", "مرة كمان", new Vector2(.15f, .1f), new Vector2(.85f, .19f), new Color(.98f, .75f, .15f));
            hud.Replay = Btn(hud.ResultPanel.transform, "Replay", "شوف آخر 10 ثواني", new Vector2(.15f, .21f), new Vector2(.85f, .28f), new Color(.75f, .88f, 1f));
            hud.Replay.GetComponentInChildren<Text>().fontSize = 42;
            return hud;
        }

        static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false); rt.anchorMin = min; rt.anchorMax = max; rt.offsetMin = rt.offsetMax = Vector2.zero; return rt;
        }
        static Text Txt(Transform p, string name, Vector2 min, Vector2 max, int size, TextAnchor a)
        {
            var t = Rect(name, p, min, max).gameObject.AddComponent<Text>();
            t.font = Resources.Load<Font>("MomNextArabic") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = size; t.alignment = a; t.color = Color.white; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false;
            return t;
        }
        static InputField CodeField(Transform p, Vector2 min, Vector2 max)
        {
            var img = Rect("Code", p, min, max).gameObject.AddComponent<Image>(); img.color = new Color(1, 1, 1, .9f);
            var f = img.gameObject.AddComponent<InputField>();
            var txt = Txt(img.transform, "Text", new Vector2(.04f, 0), new Vector2(.96f, 1), 44, TextAnchor.MiddleCenter); txt.color = new Color(.1f, .1f, .12f); txt.raycastTarget = true;
            var ph = Txt(img.transform, "Placeholder", new Vector2(.04f, 0), new Vector2(.96f, 1), 36, TextAnchor.MiddleCenter); ph.color = new Color(.35f, .35f, .4f);
            f.textComponent = txt; f.placeholder = ph; f.characterLimit = 14; f.contentType = InputField.ContentType.Alphanumeric;
            f.characterValidation = InputField.CharacterValidation.None; f.lineType = InputField.LineType.SingleLine;
            return f;
        }

        static Image Panel(Transform p, string name, Color c) { var i = Rect(name, p, Vector2.zero, Vector2.one).gameObject.AddComponent<Image>(); i.color = c; return i; }
        static Image Bar(Transform p, string name, float y, Color c)
        {
            var bg = Rect(name + "Bar", p, new Vector2(.22f, y), new Vector2(.78f, y + .011f)).gameObject.AddComponent<Image>(); bg.color = new Color(0, 0, 0, .35f); bg.raycastTarget = false;
            var f = Rect(name + "Fill", bg.transform, Vector2.zero, new Vector2(.7f, 1)).gameObject.AddComponent<Image>(); f.color = c; f.raycastTarget = false; return f;
        }
        static Button Btn(Transform p, string name, string label, Vector2 min, Vector2 max, Color c)
        {
            var img = Rect(name, p, min, max).gameObject.AddComponent<Image>(); img.color = c;
            var b = img.gameObject.AddComponent<Button>();
            var t = Txt(img.transform, "Label", Vector2.zero, Vector2.one, 60, TextAnchor.MiddleCenter); t.color = new Color(.12f, .1f, .08f);
            t.gameObject.AddComponent<ArabicStatic>().Logical = label;
            return b;
        }

        // ---------- geometry and materials ----------
        static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 scale, Material m)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(g.GetComponent<Collider>());
            g.name = name; g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localScale = scale;
            g.GetComponent<Renderer>().sharedMaterial = m; return g;   // not static: chunks and set pieces move
        }

        static Material Mat(string name, Color c, float rough, Texture2D tex = null, Color emission = default, bool transparent = false)
        {
            var path = $"{Mats}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", 1 - rough);
            if (tex != null) m.SetTexture("_BaseMap", tex);
            if (emission != default) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emission); }
            if (transparent)
            {
                m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetFloat("_ZWrite", 0);
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = (int)RenderQueue.Transparent;
            }
            m.enableInstancing = true;
            EditorUtility.SetDirty(m); return m;
        }

        static Texture2D Tex(string name, Color32[] px)
        {
            int n = (int)Mathf.Sqrt(px.Length);
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true); t.SetPixels32(px); t.Apply();
            var path = $"{Gen}/{name}.png"; File.WriteAllBytes(path, t.EncodeToPNG()); Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path); imp.wrapMode = TextureWrapMode.Repeat; imp.anisoLevel = 4; imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Color32[] Stripes(Color32 a, Color32 b, int bands, bool diagonal)
        {
            const int N = 64; var p = new Color32[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) p[y * N + x] = (((diagonal ? x + y : x) * bands / N) & 1) == 0 ? a : b;
            return p;
        }
        static Color32[] Chevrons(Color32 a, Color32 b)
        {
            const int N = 64; var p = new Color32[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) p[y * N + x] = ((y + Mathf.Abs(x - N / 2)) / 8 % 3 == 0) ? b : a;
            return p;
        }
        static Color32[] Pavers
        {
            get
            {
                const int N = 64; var p = new Color32[N * N]; var r = new System.Random(3);
                for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    bool joint = y % 16 == 0 || (x + (y / 16 % 2) * 16) % 32 == 0;
                    byte v = (byte)(joint ? 170 : 222 + r.Next(-10, 10));
                    p[y * N + x] = new Color32(v, (byte)(v - 10), (byte)(v - 30), 255);
                }
                return p;
            }
        }

        static void EnsureUrp()
        {
            var path = Root + "/Settings/MomNextURP.asset";
            Directory.CreateDirectory(Root + "/Settings");
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if (asset == null)
            {
                var rd = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rd, Root + "/Settings/MomNextRenderer.asset");
                asset = UniversalRenderPipelineAsset.Create(rd);
                asset.shadowDistance = 45; asset.msaaSampleCount = 2; asset.renderScale = 1f;
                AssetDatabase.CreateAsset(asset, path);
            }
            var so = new SerializedObject(asset);
            void SetP(string n, System.Action<SerializedProperty> f) { var p = so.FindProperty(n); if (p != null) f(p); else Debug.Log("[MomNext] URP setting not found: " + n); }
            SetP("m_SupportsHDR", p => p.boolValue = true);
            SetP("m_MainLightShadowmapResolution", p => p.intValue = 2048);
            SetP("m_ShadowCascadeCount", p => p.intValue = 2);
            SetP("m_SoftShadowsSupported", p => p.boolValue = true);
            SetP("m_ShadowDistance", p => p.floatValue = 60f);
            SetP("m_MSAA", p => p.intValue = 1);   // FXAA on the camera instead: cheaper on phones with post-processing on
            so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(asset);
            GraphicsSettings.defaultRenderPipeline = asset;
            for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = asset; }
        }

        static void SetInputBoth()
        {
            var ps = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset").FirstOrDefault();
            if (ps == null) return;
            var so = new SerializedObject(ps); var p = so.FindProperty("activeInputHandler");
            if (p != null && p.intValue == 1) { p.intValue = 2; so.ApplyModifiedProperties(); }
        }
    }
}
