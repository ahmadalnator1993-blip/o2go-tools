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
    public static partial class HaraSceneBuilder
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
            var shopCols = new[] { new Color32(0xC6, 0x28, 0x28, 255), new Color32(0x2E, 0x7D, 0x32, 255), new Color32(0x1F, 0x5C, 0x6E, 255), new Color32(0xEF, 0x6C, 0x00, 255) }
                .Select((c, i) => Mat("Shop" + i, c, .6f)).ToArray();
            var laundry = new[] { new Color32(0xE5, 0x39, 0x35, 255), new Color32(0x1E, 0x88, 0xE5, 255), new Color32(0xFD, 0xD8, 0x35, 255), new Color32(0xF8, 0xF6, 0xF0, 255) }
                .Select((c, i) => Mat("Laundry" + i, c, .9f)).ToArray();

            // ---- light and sky ----
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional; sun.color = new Color(1f, .93f, .82f); sun.intensity = .91f; sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(48, -32, 0);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.64f, .74f, .87f); RenderSettings.ambientEquatorColor = new Color(.75f, .72f, .68f); RenderSettings.ambientGroundColor = new Color(.45f, .4f, .34f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = new Color(.86f, .87f, .86f); RenderSettings.fogStartDistance = 29; RenderSettings.fogEndDistance = 124;
            var sky = Mat("SkyProcedural", Color.white, 0); sky.shader = Shader.Find("Skybox/Procedural");
            sky.SetFloat("_SunSize", .045f); sky.SetFloat("_SunSizeConvergence", 6f); sky.SetFloat("_AtmosphereThickness", .75f);
            sky.SetColor("_SkyTint", new Color(.48f, .62f, .86f)); sky.SetColor("_GroundColor", new Color(.66f, .6f, .53f)); sky.SetFloat("_Exposure", 1.25f);
            RenderSettings.skybox = sky; RenderSettings.sun = sun;
            sun.shadowStrength = .78f; sun.shadowBias = .04f; sun.shadowNormalBias = .3f;
            var fill = new GameObject("Fill").AddComponent<Light>(); fill.type = LightType.Directional; fill.color = new Color(.62f, .74f, 1f); fill.intensity = .18f; fill.shadows = LightShadows.None;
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
            var street = new GameObject("Street").AddComponent<StreetLoop>();
            var rnd = new System.Random(7);
            var font = Resources.Load<Font>("MomNextArabic");
            string[] shopNames = { "مخبز", "فلافل", "خضار وفواكه", "بقالة", "حلويات", "عصير طازج", "حلّاق", "صيدلية", "شاورما", "قهوة", "دكان الكورة" };
            var roadMat = kit ? KitBuilder.RoadMaterial() : null;
            var kerbMat = Mat("Kerb", new Color32(0xC9, 0xB5, 0x93, 255), .8f);
            for (int i = 0; i < 8; i++)
            {
                var chunk = new GameObject("Chunk" + i).transform; chunk.SetParent(street.transform); chunk.position = new Vector3(0, 0, i * 30f - 30f);   // one chunk behind the start, so the menu camera sees street behind the kid
                if (kit)
                {
                    KitBuilder.Slab(chunk, "Road", new Vector3(0, -.05f, 15), new Vector3(6.4f, .1f, 30), roadMat);
                    foreach (int side in new[] { -1, 1 })
                    {
                        KitBuilder.Slab(chunk, "Walk", new Vector3(side * 4.35f, .08f, 15), new Vector3(2.3f, .16f, 30), roadMat);
                        KitBuilder.Slab(chunk, "Kerb", new Vector3(side * 3.28f, .09f, 15), new Vector3(.22f, .18f, 30), kerbMat);
                    }
                    if (i == 0) KitBuilder.StreetEnd(chunk.position.z);
                    KitBuilder.FillChunk(chunk, rnd, i, font, shopNames, pal.Fade, pal.Limestone);
                    continue;
                }
                Box(chunk, "Road", new Vector3(0, -.05f, 15), new Vector3(6.4f, .1f, 30), pal.Limestone);
                Box(chunk, "Gutter", new Vector3(0, -.04f, 15), new Vector3(.25f, .1f, 30), pal.Asphalt);
                foreach (int side in new[] { -1, 1 })
                {
                    Box(chunk, "Walk", new Vector3(side * 4.3f, .08f, 15), new Vector3(2.2f, .16f, 30), pal.Limestone);
                    float z = 0;
                    while (z < 30)
                    {
                        float w = 6 + (float)rnd.NextDouble() * 5, h = 7 + (float)rnd.NextDouble() * 9;
                        var b = Box(chunk, "Block", new Vector3(side * 8.6f, h / 2, z + w / 2), new Vector3(6, h, w - .3f), pal.Limestone).transform;
                        for (float fy = 3.4f; fy < h - 1; fy += 3)
                            for (float fz = -w / 2 + 1.2f; fz < w / 2 - .8f; fz += 2.2f)
                            {
                                Box(b, "Window", new Vector3(-side * .5f + 0, 0, 0), Vector3.one, pal.Glass).transform.localPosition = new Vector3(-side * .505f, (fy - h / 2) / h, fz / w);
                                var win = b.GetChild(b.childCount - 1); win.localScale = new Vector3(.02f, 1.3f / h, 1f / w);
                            }
                        // ground floor shop with petrol awning and Arabic sign
                        var shop = new GameObject("Shop").transform; shop.SetParent(chunk); shop.localPosition = new Vector3(side * 5.55f, 0, z + w / 2);
                        Box(shop, "Shutter", new Vector3(0, 1.4f, 0), new Vector3(.08f, 2.4f, w * .7f), shopCols[rnd.Next(shopCols.Length)]);
                        var aw = Box(shop, "Awning", new Vector3(-side * .55f, 2.9f, 0), new Vector3(1.2f, .08f, w * .75f), pal.Awning); aw.transform.localRotation = Quaternion.Euler(0, 0, side * 14);
                        var sign = Box(shop, "SignBoard", new Vector3(0, 3.45f, 0), new Vector3(.1f, .6f, w * .6f), white);
                        if (font != null)
                        {
                            var tg = new GameObject("SignText"); tg.transform.SetParent(shop, false);
                            tg.transform.localPosition = new Vector3(-side * .07f, 3.45f, 0); tg.transform.localRotation = Quaternion.Euler(0, side > 0 ? -90 : 90, 0);
                            var tm = tg.AddComponent<TextMesh>(); tm.font = font; tm.text = ArabicText.Visual(shopNames[rnd.Next(shopNames.Length)]);
                            tm.characterSize = .09f; tm.fontSize = 64; tm.anchor = TextAnchor.MiddleCenter; tm.color = new Color(.12f, .15f, .2f);
                            tg.GetComponent<MeshRenderer>().sharedMaterial = font.material;
                        }
                        // balcony with rail, decorative: fades when it blocks the view
                        if (h > 9 && rnd.NextDouble() < .6)
                        {
                            var bal = new GameObject("Balcony").transform; bal.SetParent(chunk); bal.localPosition = new Vector3(side * 5.35f, 6.4f, z + w / 2);
                            Box(bal, "Slab", Vector3.zero, new Vector3(1.1f, .14f, 2.6f), pal.Limestone);
                            Box(bal, "Rail", new Vector3(-side * .5f, .45f, 0), new Vector3(.05f, .8f, 2.6f), pal.Asphalt);
                            bal.gameObject.AddComponent<DecorFade>().Faded = pal.Fade;
                        }
                        z += w;
                    }
                }
                // laundry line across the street, decorative only (interactive rugs are separate hazards)
                if (i % 2 == 1)
                {
                    var line = new GameObject("Laundry").transform; line.SetParent(chunk); line.localPosition = new Vector3(0, 7.2f, 12);
                    Box(line, "Rope", Vector3.zero, new Vector3(11, .03f, .03f), pal.Asphalt);
                    for (int k = -4; k <= 4; k++) Box(line, "Cloth", new Vector3(k * 1.15f, -.45f, 0), new Vector3(.8f, .8f, .03f), laundry[(k + 8 + i) % laundry.Length]);
                    line.gameObject.AddComponent<DecorFade>().Faded = pal.Fade;
                }
            }

            // ---- characters ----
            var kid = Character("Kid", "boy", new Color(.9f, .22f, .21f));
            var mom = Character("Mom", "mom", new Color(.97f, .97f, .95f)); mom.position = new Vector3(0, 0, -12);
            var grandma = Character("Grandma", "grandma", new Color(.35f, .3f, .45f)); grandma.position = new Vector3(0, 0, 999);
            rig.Target = kid; street.Runner = kid;
            var blob = KitBuilder.BlobShadow();
            PopulateWalks(street,blob);
            foreach (var c in new[] { kid, mom, grandma }) Blob(c, blob, 1.1f);
            if (kit) KitHazards(pal);

            // ---- game + UI ----
            var game = new GameObject("HaraGame").AddComponent<HaraGame>();
            game.HaraJson = AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "/Data/Hara.json");
            game.VoicesCsv = AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "/Data/Voices.csv");
            game.Kid = kid; game.Mom = mom; game.Grandma = grandma;
            game.KidRig = kid.GetComponent<CharacterRig>(); game.MomRig = mom.GetComponent<CharacterRig>();
            game.CamRig = rig; game.Art = pal; game.Hud = BuildUi();
                        game.HeroModels = new GameObject[16];
            game.HeroModels[0] = game.KidRig.Anim.gameObject;
            for(int i=1;i<16;i++){
                string model=(Hero)i==Hero.Omar?"fahd":((Hero)i).ToString().ToLowerInvariant();
                string path=Chars+"/"+model+".fbx";
                var asset=AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if(!asset) throw new System.IO.FileNotFoundException(path);
                var visual=(GameObject)PrefabUtility.InstantiatePrefab(asset);
                visual.transform.SetParent(kid,false);FitCast(visual,model);
                var animator=visual.GetComponent<Animator>(); if(animator==null) animator=visual.AddComponent<Animator>();
                animator.runtimeAnimatorController=Controller(model,path);
                animator.applyRootMotion=false; visual.SetActive(false); game.HeroModels[i]=visual;
            }
            var h3=game.Hud;
            var gold3=new Color(1,.76f,.23f);
            var mint3=new Color(.23f,.89f,.79f);
            game.OpenPicker=Btn(h3.StartPanel.transform,"Roster","Heroes",new Vector2(.43f,.93f),new Vector2(.67f,.975f),gold3);
            game.BackToMenu=Btn(h3.ResultPanel.transform,"Menu","Menu",new Vector2(.3f,.025f),new Vector2(.7f,.084f),mint3);
            var picker=Panel(h3.StartPanel.transform.parent,"CastPanel",new Color(.02f,.035f,.15f,.12f));
            game.Picker=picker.gameObject;
            var panel3=Panel(game.Picker.transform,"Details",new Color(.045f,.04f,.16f,.96f));
            var rt=panel3.GetComponent<RectTransform>(); rt.anchorMax=new Vector2(1,.405f);
            game.HeroInfo=Txt(rt,"Perks",new Vector2(.02f,.52f),new Vector2(.98f,.99f),45,TextAnchor.MiddleCenter);
            game.HeroInfo.resizeTextForBestFit=true;game.HeroInfo.resizeTextMinSize=18;game.HeroInfo.resizeTextMaxSize=47;
            game.PreviousHero=Btn(picker.transform,"Prev","<",new Vector2(.025f,.54f),new Vector2(.16f,.62f),mint3);
            game.NextHero=Btn(picker.transform,"Next",">",new Vector2(.84f,.54f),new Vector2(.975f,.62f),mint3);
            game.ClosePicker=Btn(rt,"Cancel","Back",new Vector2(.05f,.045f),new Vector2(.29f,.244f),Color.white);
            game.WatchHero=Btn(rt,"Demo","Test",new Vector2(.31f,.045f),new Vector2(.95f,.244f),mint3);
            game.EquipHero=Btn(rt,"Select","Select",new Vector2(.05f,.28f),new Vector2(.95f,.49f),gold3);
            foreach(var b in new[]{game.OpenPicker,game.BackToMenu,game.ClosePicker,game.EquipHero,game.WatchHero}){
                var txt=b.GetComponentInChildren<Text>(true);
                Object.DestroyImmediate(txt.GetComponent<ArabicStatic>());
                txt.resizeTextForBestFit=true; txt.resizeTextMinSize=18;txt.resizeTextMaxSize=43;
            }
            game.Picker.SetActive(false);
            BuildWelcome(game);ImproveHud(game);ArcadeMenus(game);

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

        // ---------- endless section set pieces ----------
        static void BuildSectionPrefabs(EndlessStreet st, HaraPalette pal, Material white, Font font)
        {
            var leaves = Mat("Leaves", new Color32(0x4E, 0x7D, 0x3A, 255), .85f);
            var lamp = Mat("LampGlow", new Color32(0xFF, 0xE0, 0x9A, 255), .3f, null, new Color(1.6f, 1.2f, .5f));
            var tiles = Mat("CourtyardTiles", new Color32(0xC2, 0xBF, 0xB8, 255), .87f, Tex("tiles", Tiles));
            tiles.SetTextureScale("_BaseMap",new Vector2(1,5));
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
                    p[y * N + x] = joint ? new Color32(163, 164, 165, 255) : star ? new Color32(179, 187, 187, 255) : new Color32(192, 190, 183, 255);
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
            var console=new GameObject("Console750").transform;console.SetParent(root,false);view.ConsolePrize=console.gameObject;
            Box(console,"Screen",new Vector3(1.89f,1.14f,-1.74f),new Vector3(.78f,.46f,.091f),frame);
            Box(console,"Game",new Vector3(1.89f,1.14f,-1.683f),new Vector3(.71f,.385f,.018f),poster);
            Box(console,"Stem",new Vector3(1.89f,.875f,-1.74f),new Vector3(.11f,.19f,.09f),frame);
            Box(console,"Controller",new Vector3(1.89f,.824f,-1.38f),new Vector3(.32f,.07f,.14f),fancy);
            var toy=new GameObject("Toy3").transform;toy.SetParent(root,false);view.ToyPrize=toy.gameObject;
            P(toy,"Bear",PrimitiveType.Sphere,new Vector3(-1.84f,.85f,-1.14f),new Vector3(.32f,.38f,.27f),bronze);
            P(toy,"Face",PrimitiveType.Sphere,new Vector3(-1.84f,1.12f,-1.14f),Vector3.one*.32f,bronze);
            foreach(int side in new[]{-1,1}){
                P(toy,"Ear",PrimitiveType.Sphere,new Vector3(-1.84f+side*.132f,1.247f,-1.14f),Vector3.one*.11f,bronze);
                P(toy,"Eye",PrimitiveType.Sphere,new Vector3(-1.84f+side*.055f,1.138f,-.994f),Vector3.one*.043f,frame);
            }
            view.PetBed=Box(root,"PetBed",new Vector3(-.87f,.07f,-1.7f),new Vector3(.65f,.139f,.58f),fancy);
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
            var bloom = Add<Bloom>(); bloom.threshold.Override(1.15f); bloom.intensity.Override(.19f); bloom.scatter.Override(.6f); bloom.tint.Override(new Color(1f, .92f, .8f));
            var col = Add<ColorAdjustments>(); col.postExposure.Override(-.05f); col.contrast.Override(6f); col.saturation.Override(5f);
            var wb = Add<WhiteBalance>(); wb.temperature.Override(8f); wb.tint.Override(2f);
            var vig = Add<Vignette>(); vig.intensity.Override(.2f); vig.smoothness.Override(.45f);
            var sm = Add<ShadowsMidtonesHighlights>(); sm.shadows.Override(new Vector4(.95f, .97f, 1.08f, 0f)); sm.highlights.Override(new Vector4(1.04f, 1.01f, .95f, 0f));
            EditorUtility.SetDirty(prof); AssetDatabase.SaveAssets();
            var go = new GameObject("PostFx"); var vol = go.AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 0; vol.sharedProfile = prof;
            return vol;
        }

        // ---------- characters ----------
        static void FitCast(GameObject inst,string id)
        {
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>($"{Chars}/{id}.jpg");
            if(!texture)throw new FileNotFoundException("Missing Meshy texture "+id);
            var skin=Mat("Cast_"+id,Color.white,.84f,texture);
            var root=inst.transform;
            var bones=inst.GetComponentsInChildren<Transform>(true);
            Transform Bone(string key)=>bones.FirstOrDefault(b=>b.name.EndsWith(key,System.StringComparison.OrdinalIgnoreCase));
            var foot=Bone("LeftFoot");var toe=Bone("LeftToeBase");
            if(foot&&toe && (toe.position-foot.position).z<0)
                root.localRotation=Quaternion.Euler(0,180,0)*root.localRotation;
            var renderers=inst.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if(renderers.Length==0)throw new InvalidDataException("Missing rig "+id);
            var min=new Vector3(float.PositiveInfinity,float.PositiveInfinity,float.PositiveInfinity);
            var max=-min;
            foreach(var r in renderers){
                r.sharedMaterials=Enumerable.Repeat(skin,Mathf.Max(1,r.sharedMaterials.Length)).ToArray();
                r.quality=SkinQuality.Bone4;
                var mesh=new Mesh();
                r.BakeMesh(mesh,false);
                foreach(var v in mesh.vertices){
                    var point=root.parent.InverseTransformPoint(r.transform.TransformPoint(v));
                    min=Vector3.Min(min,point);max=Vector3.Max(max,point);
                }
                Object.DestroyImmediate(mesh);
            }
            float height=max.y-min.y;
            if(!(height>.0001f))throw new InvalidDataException("Invalid height "+id);
            float factor=(id=="mom"?1.84f:id=="grandma"?1.64f:1.48f)/height;
            var center=new Vector3((min.x+max.x)*.5f,min.y,(min.z+max.z)*.5f);
            root.localPosition=(root.localPosition-center)*factor;
            root.localScale*=factor;
            var mainSkin=renderers.OrderByDescending(r=>r.sharedMesh.vertexCount).First();
            if(id=="fahd"||id=="mom")BakeLift(inst,mainSkin,id=="mom");
            if(id!="mom"&&id!="grandma")FearPose(inst,mainSkin,id,Bone("Head"));
            var hip=Bone("Hips");
            if(hip){
                var lockPose=inst.AddComponent<RunAnchor>();
                lockPose.Hip=hip;
                lockPose.Head=Bone("Head");
                if(lockPose.Head)lockPose.Forward=lockPose.Head.InverseTransformDirection(root.parent.forward);
                lockPose.Rest=root.parent.InverseTransformPoint(hip.position);
            }
            Debug.Log($"[Cast] {id} bind={height:F3} multiplier={factor:F3}");
        }

        static Transform Character(string name, string model, Color placeholder)
        {
            var root = new GameObject(name).transform;
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{Chars}/{model}.fbx");
            Animator anim = null;
            if (fbx != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(fbx); inst.transform.SetParent(root, false);FitCast(inst,model);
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

        static RuntimeAnimatorController Controller(string model, string fbxPath)
        {
            var path = $"{Gen}/{model}.controller";
            AssetDatabase.DeleteAsset(path);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(path);
            var sm = ac.layers[0].stateMachine;
            foreach (var clip in AssetDatabase.LoadAllAssetsAtPath(fbxPath).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")))
            {
                var s = sm.AddState(CharacterImport.Short(clip.name)); s.motion = clip;
                if (s.name == "Idle") sm.defaultState = s;
            }
            return ac;
        }

        // ---------- UI (inside the safe area; start and retry anchored to the bottom) ----------
        // Bake the menu artwork once in the editor. No per-frame texture generation on mobile.
        static Sprite MenuSprite(string id,int n,System.Func<float,float,Color> pixel,int border=0){
            string path=Root+"/Menu"+id+".asset";
            var previous=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if(previous)AssetDatabase.DeleteAsset(path);
            var tex=new Texture2D(n,n,TextureFormat.RGBA32,false){name=id,wrapMode=TextureWrapMode.Clamp};
            var colors=new Color32[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
                colors[y*n+x]=pixel((2*x+1f)/n-1,(2*y+1f)/n-1);
            tex.SetPixels32(colors);tex.Apply();
            AssetDatabase.CreateAsset(tex,path);
            var sp=Sprite.Create(tex,new UnityEngine.Rect(0,0,n,n),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,Vector4.one*border);
            sp.name=id;AssetDatabase.AddObjectToAsset(sp,tex);
            return sp;
        }

        static void ArcadeMenus(HaraGame g){
            var h=g.Hud;
            var menu=h.StartPanel.transform;
            var welcome=g.Welcome.transform;
            var details=g.HeroInfo.transform.parent;
            Color navy=new Color(.045f,.073f,.21f),ice=new Color(.91f,.97f,1),gold=new Color(1,.79f,.13f),mint=new Color(.18f,.97f,.82f);
            Color blue=new Color(.12f,.23f,.49f);
            var surface=MenuSprite("Tile",96,(x,y)=>{
                float a=Mathf.Abs(x)-.41f,b=Mathf.Abs(y)-.41f;
                float edge=.59f-new Vector2(Mathf.Max(a,0),Mathf.Max(b,0)).magnitude;
                float v=edge<.066f?.36f:y<0 && edge<.20f?.72f:y>0 && edge<.15f?1:.955f+.045f*y;
                return new Color(v,v,v,Mathf.Clamp01(edge*48));
            },34);
            var sun=MenuSprite("Sun",512,(x,y)=>{
                float r=Mathf.Sqrt(x*x+y*y);
                var c=Color.Lerp(new Color(.08f,.72f,.95f),new Color(.13f,.13f,.47f),r*.91f);
                return Color.Lerp(c,Color.white,.11f*Mathf.Clamp01(30*Mathf.Sin(16*Mathf.Atan2(y,x)))*(1-Mathf.Clamp01(r*.85f)));
            });
            var token=MenuSprite("Token",128,(x,y)=>{
                float r=Mathf.Sqrt(x*x+y*y);
                float star=.44f+.122f*Mathf.Cos(5*Mathf.Atan2(x,y));
                return r>.98f?Color.clear:r>.88f?new Color(.77f,.33f,.01f):r>.73f?new Color(1,.94f,.37f):r<star?new Color(1,1,.71f):new Color(1,.63f,.04f);
            });
            var arrow=MenuSprite("Dash",96,(x,y)=>Mathf.Abs(y)<.79f && Mathf.Abs(x+.85f*Mathf.Abs(y)-.44f)<.27f?Color.white:Color.clear);
            void Bounds(Component c,float x,float y,float w,float d){
                var r=c.GetComponent<RectTransform>();r.anchorMin=new Vector2(x,y);r.anchorMax=new Vector2(x+w,y+d);
                r.offsetMin=r.offsetMax=Vector2.zero;
            }
            Image Tile(Transform p,string name,float x,float y,float w,float d,Color color){
                var bg=Panel(p,name,color);bg.raycastTarget=false;Bounds(bg,x,y,w,d);
                bg.sprite=surface;bg.type=Image.Type.Sliced;bg.pixelsPerUnitMultiplier=1.15f;return bg;
            }
            Text Caption(Transform p,string name,float x,float y,float w,float d,int size,Color c){
                var t=Txt(p,name,Vector2.zero,Vector2.one,size,TextAnchor.MiddleCenter);
                Bounds(t,x,y,w,d);t.resizeTextForBestFit=true;t.resizeTextMinSize=14;t.resizeTextMaxSize=size;
                t.fontStyle=FontStyle.Bold;t.color=c;t.verticalOverflow=VerticalWrapMode.Truncate;
                return t;
            }
            void Icon(Transform p,Sprite s,float x,float y,float w,float d,Color c){
                var im=Panel(p,"Mark",c);Bounds(im,x,y,w,d);im.sprite=s;im.preserveAspect=true;im.raycastTarget=false;
            }
            void Skin(Image im){
                im.sprite=surface;im.type=Image.Type.Sliced;im.pixelsPerUnitMultiplier=1.25f;
            }
            var rays=Panel(welcome,"Burst",Color.white);rays.sprite=sun;rays.raycastTarget=false;
            rays.transform.SetAsFirstSibling();
            var board=Tile(welcome,"LanguageCard",.075f,.124f,.85f,.506f,navy);board.transform.SetSiblingIndex(1);
            var logo=welcome.Find("MomAndKid");
            Bounds(logo,.22f,.727f,.56f,.24f);
            var frame=Tile(logo,"Frame",-.025f,-.025f,1.05f,1.05f,gold);
            frame.transform.SetParent(welcome,false);
            frame.transform.SetSiblingIndex(2);
            var fr=frame.gameObject.AddComponent<AspectRatioFitter>();fr.aspectMode=AspectRatioFitter.AspectMode.HeightControlsWidth;fr.aspectRatio=1;
            Bounds(frame,.21f,.72f,.58f,.254f);
            Bounds(g.Wordmark,.03f,.636f,.94f,.08f);
            g.Wordmark.fontStyle=FontStyle.BoldAndItalic;
            var stroke=g.Wordmark.gameObject.AddComponent<Outline>();stroke.effectColor=navy;stroke.effectDistance=new Vector2(4,-4);
            string[] tags={"AR","EN","FR","TR","ES"};
            for(int i=0;i<5;i++){
                var row=g.Languages[i].transform;
                var tag=Tile(row,"Locale",.038f,.18f,.153f,.67f,blue);
                Caption(tag.transform,"Code",.03f,.05f,.94f,.9f,28,Color.white).text=tags[i];
                Icon(row,arrow,.85f,.30f,.095f,.46f,blue);
            }
            Bounds(g.ChooseLabel,.1f,.562f,.8f,.065f);
            Bounds(g.AudioToggle,.026f,.05f,.28f,.061f);Bounds(g.GraphicsToggle,.312f,.05f,.37f,.061f);
            Bounds(g.MotionMode,.688f,.05f,.286f,.061f);Bounds(g.DoneSettings,.30f,.003f,.4f,.044f);
            h.Quality.gameObject.SetActive(false);
            var wallet=Tile(menu,"Wallet",.028f,.921f,.36f,.06f,navy);
            Icon(wallet.transform,token,.043f,.21f,.23f,.64f,Color.white);
            g.WalletText=Caption(wallet.transform,"Bank",.275f,.06f,.67f,.89f,42,gold);
            Bounds(g.OpenPicker,.40f,.921f,.269f,.06f);Bounds(h.LangToggle,.682f,.921f,.29f,.06f);
            var sign=menu.Find("TitleBase");Bounds(sign,.09f,.79f,.82f,.12f);
            Skin(sign.GetComponent<Image>());sign.GetComponent<Image>().color=navy;
            sign.localRotation=Quaternion.Euler(0,0,2);
            h.Title.transform.localRotation=sign.localRotation;
            Bounds(h.Title,.12f,.799f,.76f,.104f);
            var tray=menu.Find("MenuBase").GetComponent<Image>();Skin(tray);tray.color=navy;
            Bounds(tray,.026f,.018f,.948f,.451f);
            Bounds(h.Room,.058f,.39f,.33f,.062f);h.Room.image.color=ice;
            g.MenuBest=Caption(menu,"PersonalBest",.399f,.39f,.533f,.065f,38,gold);
            Bounds(h.Skip,.066f,.31f,.42f,.061f);
            g.CodeSwitch=Btn(menu,"Duel","",new Vector2(.51f,.31f),new Vector2(.934f,.371f),ice);
            var duel=g.CodeSwitch.GetComponentInChildren<Text>(true);Object.DestroyImmediate(duel.GetComponent<ArabicStatic>());duel.resizeTextMinSize=16;duel.resizeTextMaxSize=39;duel.verticalOverflow=VerticalWrapMode.Truncate;
            Bounds(h.Code,.06f,.307f,.71f,.066f);Skin(h.Code.GetComponent<Image>());
            h.Code.gameObject.SetActive(false);
            Bounds(h.Start,.064f,.041f,.872f,.089f);Bounds(h.Endless,.064f,.144f,.872f,.069f);
            Bounds(h.Daily,.064f,.229f,.421f,.065f);Bounds(h.AsMom,.511f,.229f,.425f,.065f);
            Icon(h.Start.transform,arrow,.788f,.25f,.084f,.56f,navy);
            Icon(h.Start.transform,arrow,.849f,.25f,.084f,.56f,navy);
            var startLabel=h.Start.GetComponentInChildren<Text>(true);startLabel.resizeTextMaxSize=72;startLabel.fontSize=72;
            Bounds(startLabel,.14f,.07f,.62f,.88f);
            h.Endless.image.color=mint;h.Start.image.color=gold;
            var head=Tile(g.Picker.transform,"HeroBanner",.075f,.863f,.85f,.091f,navy);
            g.HeroName=Caption(head.transform,"Name",.045f,.04f,.615f,.94f,62,gold);
            g.HeroIndex=Caption(head.transform,"Index",.65f,.04f,.31f,.94f,38,ice);
            var card=details.GetComponent<Image>();Skin(card);card.color=navy;
            Bounds(details,.026f,.009f,.948f,.39f);
            g.HeroAbility=Caption(details,"Ability",.04f,.84f,.92f,.14f,46,mint);
            Bounds(g.HeroInfo,.04f,.545f,.92f,.285f);g.HeroInfo.resizeTextMaxSize=36;
            var track=Tile(details,"UnlockTrack",.065f,.512f,.87f,.024f,blue);
            g.UnlockMeter=Panel(track.transform,"Progress",gold);g.UnlockMeter.raycastTarget=false;
            g.UnlockMeter.sprite=surface;g.UnlockMeter.type=Image.Type.Filled;g.UnlockMeter.fillMethod=Image.FillMethod.Horizontal;
            Bounds(g.EquipHero,.052f,.275f,.896f,.208f);
            var summary=h.ResultPanel.transform.Find("Summary").GetComponent<Image>();Skin(summary);summary.color=navy;
            Icon(summary.transform,token,.41f,.924f,.18f,.158f,Color.white);
            Bounds(h.ResultTitle,.08f,.696f,.84f,.089f);
            h.ResultBody.alignment=TextAnchor.MiddleCenter;
            h.Retry.image.color=gold;
            foreach(var b in h.GetComponentsInChildren<Button>(true)){
                if(!b.image)continue;
                Skin(b.image);
                var colors=b.colors;colors.pressedColor=new Color(.78f,.83f,.94f);colors.disabledColor=new Color(.68f,.72f,.79f,1);colors.fadeDuration=.065f;b.colors=colors;
                var label=b.GetComponentInChildren<Text>(true);
                if(label){label.color=navy;label.fontStyle=FontStyle.Bold;label.resizeTextForBestFit=true;}
            }
            AssetDatabase.SaveAssets();
        }
        static void ImproveHud(HaraGame game){
            var h=game.Hud;
            var safe=h.StartPanel.transform.parent;
            Color ink=new Color(.033f,.055f,.145f,.92f),gold=new Color(1,.77f,.12f),mint=new Color(.17f,.9f,.81f);
            var shape=AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            void Round(Image i){
                if(shape){i.sprite=shape;i.type=Image.Type.Sliced;i.pixelsPerUnitMultiplier=.24f;}
            }
            void Fit(Text t,int max){
                t.resizeTextForBestFit=true;t.resizeTextMinSize=16;t.resizeTextMaxSize=max;
                t.verticalOverflow=VerticalWrapMode.Truncate;
            }
            void Place(Component t,float x,float y,float w,float height){
                var r=t.GetComponent<RectTransform>();r.anchorMin=new Vector2(x,y);r.anchorMax=new Vector2(x+w,y+height);
                r.offsetMin=r.offsetMax=Vector2.zero;
            }
            Image Plate(Transform p,string name,float x,float y,float w,float height,Color c){
                var i=Panel(p,name,c);Place(i,x,y,w,height);i.raycastTarget=false;Round(i);i.transform.SetAsFirstSibling();return i;
            }
            Button Key(Transform p,string name,string label,float x,float y,float w,float height,Color c){
                var b=Btn(p,name,label,new Vector2(x,y),new Vector2(x+w,y+height),c);
                var t=b.GetComponentInChildren<Text>(true);
                Object.DestroyImmediate(t.GetComponent<ArabicStatic>());t.text=label;Fit(t,48);return b;
            }
            var menu=h.StartPanel.transform;
            Plate(menu,"MenuBase",.035f,.024f,.93f,.46f,ink);
            Plate(menu,"TitleBase",.085f,.786f,.83f,.13f,new Color(.025f,.04f,.12f,.83f));
            h.Title.color=gold;h.Title.fontStyle=FontStyle.Bold;Fit(h.Title,64);
            Place(h.Room,.24f,.418f,.52f,.052f);Place(h.Code,.13f,.356f,.74f,.048f);
            Place(h.Skip,.22f,.301f,.56f,.044f);
            Place(h.Start,.09f,.048f,.82f,.081f);Place(h.Endless,.09f,.145f,.82f,.066f);
            Place(h.Daily,.09f,.225f,.398f,.062f);Place(h.AsMom,.512f,.225f,.398f,.062f);
            h.Endless.image.color=mint;h.Start.image.color=gold;h.Daily.image.color=new Color(.79f,.7f,1);
            Round(h.Code.GetComponent<Image>());
            Place(game.AudioToggle,.04f,.036f,.27f,.069f);
            Place(game.GraphicsToggle,.33f,.036f,.34f,.069f);
            Place(game.DoneSettings,.69f,.036f,.27f,.069f);
            game.MotionMode=Key(game.Welcome.transform,"Motion","",.69f,.036f,.27f,.069f,mint);
            Place(game.DoneSettings,.32f,.001f,.36f,.032f);
            Fit(game.DoneSettings.GetComponentInChildren<Text>(true),28);
            // Leave the street visible below the two permanent rows.
            game.RunStrip=Plate(safe,"RunStrip",.018f,.871f,.964f,.121f,ink).gameObject;
            game.RunStrip.SetActive(false);
            Place(h.Coins,.039f,.953f,.246f,.034f);h.Coins.color=gold;
            Place(h.Score,.586f,.953f,.25f,.034f);
            Place(h.Distance,.288f,.953f,.294f,.034f);Place(h.Clock,.288f,.953f,.294f,.034f);
            Place(h.Best,.039f,.913f,.325f,.032f);h.Best.alignment=TextAnchor.MiddleLeft;
            Place(h.Band,.366f,.913f,.47f,.032f);
            Place(h.GapFill.transform.parent,.045f,.896f,.91f,.008f);
            Place(h.AngerFill.transform.parent,.045f,.881f,.91f,.007f);
            game.RouteFill=Bar(safe,"Route",.948f,gold);
            Place(game.RouteFill.transform.parent,.293f,.946f,.284f,.005f);
            game.RouteFill.transform.parent.gameObject.SetActive(false);
            game.ComboCard=Plate(safe,"ComboCard",.02f,.823f,.365f,.044f,ink).gameObject;
            game.PowerCard=Plate(safe,"PowerCard",.39f,.823f,.59f,.044f,ink).gameObject;
            game.ComboCard.SetActive(false);game.PowerCard.SetActive(false);
            game.LiveCombo=Txt(safe,"Combo",new Vector2(.035f,.825f),new Vector2(.372f,.865f),33,TextAnchor.MiddleCenter);
            game.LiveCombo.color=gold;Fit(game.LiveCombo,33);
            game.TimedPower=Txt(safe,"PowerTimer",new Vector2(.403f,.831f),new Vector2(.966f,.866f),32,TextAnchor.MiddleCenter);
            Fit(game.TimedPower,32);game.TimedPower.color=mint;
            game.PowerMeter=Bar(safe,"Power",.825f,mint);
            Place(game.PowerMeter.transform.parent,.422f,.828f,.526f,.004f);
            game.PauseRun=Key(safe,"Pause","II",.854f,.914f,.112f,.067f,gold);
            game.PauseRun.gameObject.SetActive(false);
            game.BreakPanel=Panel(safe,"Break",new Color(.017f,.032f,.11f,.79f)).gameObject;
            var panel=game.BreakPanel.transform;
            game.PauseCard=Plate(panel,"Popup",.08f,.33f,.84f,.36f,ink);
            game.CountCard=Plate(panel,"Countdown",.418f,.701f,.164f,.078f,ink);
            game.CountCard.gameObject.SetActive(false);
            game.CountBar=Bar(panel,"Ready",.695f,mint);
            Place(game.CountBar.transform.parent,.416f,.691f,.168f,.006f);
            game.CountBar.transform.parent.gameObject.SetActive(false);
            game.PauseHeading=Txt(panel,"PauseTitle",new Vector2(.12f,.554f),new Vector2(.88f,.67f),82,TextAnchor.MiddleCenter);
            game.PauseHeading.color=gold;Fit(game.PauseHeading,82);
            game.ResumeRun=Key(panel,"Resume","",.17f,.458f,.66f,.082f,mint);
            game.LeaveRun=Key(panel,"Leave","",.17f,.362f,.66f,.065f,Color.white);
            game.BreakPanel.SetActive(false);
            Plate(h.ResultPanel.transform,"Summary",.045f,.304f,.91f,.527f,ink);
            Place(h.ResultTitle,.08f,.704f,.84f,.11f);h.ResultTitle.color=gold;
            Place(h.ResultBody,.075f,.327f,.85f,.36f);Fit(h.ResultBody,46);
            foreach(var b in safe.GetComponentsInChildren<Button>(true)){
                if(!b.image)continue;
                Round(b.image);
                if(!b.GetComponent<Shadow>()){
                    var sh=b.gameObject.AddComponent<Shadow>();sh.effectColor=new Color(.012f,.023f,.09f,.64f);sh.effectDistance=new Vector2(0,-7);
                }
                var t=b.GetComponentInChildren<Text>(true);
                if(t){t.fontStyle=FontStyle.Bold;Place(t,.04f,.03f,.92f,.94f);}
            }
        }

        static void BuildWelcome(HaraGame g)
        {
            var hud=g.Hud;
            var parent=hud.StartPanel.transform.parent;
            var bg=Panel(parent,"Welcome",new Color(.036f,.067f,.17f,.975f));
            g.Welcome=bg.gameObject;
            var card=bg.transform;
            var gold=new Color(1f,.77f,.15f);
            var teal=new Color(.21f,.90f,.83f);
            var ink=new Color(.035f,.08f,.19f);
            var white=new Color(.96f,.98f,1);
            var shape=AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            Button Control(string key,string caption,float x,float y,float w,float h,Color color){
                var btn=Btn(card,key,caption,new Vector2(x,y),new Vector2(x+w,y+h),color);
                var label=btn.GetComponentInChildren<Text>();
                Object.DestroyImmediate(label.GetComponent<ArabicStatic>());
                label.color=ink;label.resizeTextForBestFit=true;label.resizeTextMinSize=18;label.resizeTextMaxSize=42;
                label.verticalOverflow=VerticalWrapMode.Truncate;
                if(shape){btn.image.sprite=shape;btn.image.type=Image.Type.Sliced;btn.image.pixelsPerUnitMultiplier=.22f;}
                var sh=btn.gameObject.AddComponent<Shadow>();sh.effectColor=new Color(0,0,0,.45f);sh.effectDistance=new Vector2(0,-6);
                return btn;
            }
            var logo=Rect("MomAndKid",card,new Vector2(.12f,.705f),new Vector2(.88f,.964f));
            var art=logo.gameObject.AddComponent<RawImage>();
            art.texture=Resources.Load<Texture2D>("MomLogo");
            if(!art.texture) throw new FileNotFoundException("Missing Resources/MomLogo.png");
            var fit=logo.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode=AspectRatioFitter.AspectMode.HeightControlsWidth;fit.aspectRatio=1;
            g.Wordmark=Txt(card,"Brand",new Vector2(.04f,.634f),new Vector2(.96f,.705f),76,TextAnchor.MiddleCenter);
            g.Wordmark.text="RUN FROM MOM";g.Wordmark.color=gold;g.Wordmark.fontStyle=FontStyle.Bold;
            g.Wordmark.resizeTextForBestFit=true;g.Wordmark.resizeTextMinSize=28;g.Wordmark.resizeTextMaxSize=76;
            g.Wordmark.gameObject.AddComponent<Shadow>().effectDistance=new Vector2(0,-5);
            g.ChooseLabel=Txt(card,"SelectLanguage",new Vector2(.03f,.575f),new Vector2(.97f,.632f),42,TextAnchor.MiddleCenter);
            g.Languages=new Button[5];
            for(int i=0;i<5;i++)g.Languages[i]=Control("Lang"+i,"",.14f,.49f-i*.086f,.72f,.069f,white);
            g.AudioToggle=Control("Sound","",.035f,.044f,.27f,.071f,teal);
            g.GraphicsToggle=Control("Graphics","",.32f,.044f,.37f,.071f,teal);
            g.DoneSettings=Control("Done","",.705f,.044f,.26f,.071f,gold);
            foreach(var t in hud.GetComponentsInChildren<Text>(true)){
                if(t.transform.IsChildOf(card))continue;
                t.resizeTextForBestFit=true;t.resizeTextMinSize=18;t.resizeTextMaxSize=Mathf.Max(24,t.fontSize);
                t.verticalOverflow=VerticalWrapMode.Truncate;
            }
            g.Welcome.SetActive(false);
        }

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
            hud.Cue = Txt(safe, "Cue", new Vector2(.06f, .698f), new Vector2(.94f, .77f), 49, TextAnchor.MiddleCenter);
            var cueEdge=hud.Cue.gameObject.AddComponent<Outline>();
            cueEdge.effectDistance=new Vector2(3,-3);
            cueEdge.effectColor=new Color(.02f,.035f,.115f,1);
            hud.Cue.fontStyle=FontStyle.Bold;
            hud.Bubble = Txt(safe, "Bubble", new Vector2(.08f, .55f), new Vector2(.92f, .64f), 48, TextAnchor.MiddleCenter);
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
