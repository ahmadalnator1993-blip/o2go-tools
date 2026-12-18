using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace MomNext.EditorTools
{
    /// Blender characters (Assets/MomNext/Characters/*.fbx): generic rig, Run and Idle loop.
    public sealed class CharacterImport : AssetPostprocessor
    {
        bool Ours => assetPath.Replace('\\', '/').Contains("/MomNext/Characters/") || Cast;

        /// The V3 cast (Assets/MomNext/Cast/*.fbx, from Blender/build_cast.py): heroes, family, street people, pets, rides.
        bool Cast => assetPath.Replace('\\', '/').Contains("/MomNext/Cast/");

        bool Env => assetPath.Replace('\\', '/').Contains("/MomNext/Environment/");

        void OnPreprocessModel()
        {
            if (Env)
            {   // street kit: static meshes, no rig or clips; KitBuilder swaps the materials by name
                var em = (ModelImporter)assetImporter;
                em.animationType = ModelImporterAnimationType.None; em.importAnimation = false;
                em.importCameras = false; em.importLights = false; em.globalScale = 1f;
                em.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                em.meshCompression = ModelImporterMeshCompression.Low; em.isReadable = false;
                em.importNormals = ModelImporterNormals.Import;
                return;
            }
            if (!Ours) return;
            var mi = (ModelImporter)assetImporter;
            mi.animationType = ModelImporterAnimationType.Generic;
            mi.importAnimation = true;
            mi.globalScale = 1f;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            // Fahd's thobe is gathered up at run time (ThobeLift bakes a blend shape), which needs the mesh readable
            var stem = System.IO.Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant();
            mi.isReadable = true;   // Fahd and Mom gather their thobe and prayer gown at run time (ThobeLift), and every hero's scared face is baked from its mesh (KidLookBack)
        }

        /// The Blender preview floor ("Plane", material "floor") was exported with older builds and rode along with the
        /// character as a slab; never keep it in the game model.
        void OnPostprocessModel(GameObject g)
        {
            if (!Ours) return;
            foreach (var t in g.GetComponentsInChildren<Transform>(true))
                if (t != g.transform && t.name.StartsWith("Plane")) Object.DestroyImmediate(t.gameObject);
        }

        void OnPreprocessAnimation()
        {
            if (!Ours) return;
            var mi = (ModelImporter)assetImporter;
            var clips = mi.defaultClipAnimations;
            foreach (var c in clips)
            {
                var n = Short(c.name);
                c.name = n;
                c.loopTime = Loops(n) && !(n == "Roll" && !assetPath.Contains("/ride_"));
            }
            mi.clipAnimations = clips;
        }

        /// Cycles that repeat; one-shots (Jump, Slide, Land, Victory once through ...) play and hold.
        public static bool Loops(string n) => n == "Run" || n == "Idle" || n == "Walk" || n == "Sprint" || n == "Select" || n == "Victory" || n == "Role" || n == "Roll" || n == "Spin" || n == "Meow" || n == "Pant" || n.StartsWith("Ride_") && n != "Ride_Crash";

        /// Runs after the built-in material importers, so the colours set here are the ones that stay.
        public override int GetPostprocessOrder() => 100;

        /// Blender writes its (linear) base colours into the FBX and Unity reads FBX colours as sRGB, linearizing them a
        /// second time: every Blender character came out dark and muddy. Hand Unity the sRGB value so one conversion
        /// lands on the colour Blender had. Textured models (Meshy) keep their texture with a white tint.
        void OnPreprocessMaterialDescription(MaterialDescription d, Material m, AnimationClip[] clips)
        {
            if (!Ours || m == null) return;
            bool textured = d.TryGetProperty("DiffuseColor", out TexturePropertyDescription tex) && tex.texture != null;
            var own = OwnTexture();   // the Meshy base colour written by sync_characters.sh wins over the embedded copy
            if (own != null || textured)
            {
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", own != null ? own : tex.texture);
                if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", own != null ? own : tex.texture);
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            }
            else if (d.TryGetProperty("DiffuseColor", out Vector4 c))
            {
                float f = d.TryGetProperty("DiffuseFactor", out float df) && df > 0 ? df : 1f;
                var lin = new Color(c.x * f, c.y * f, c.z * f, 1f);
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", lin.gamma);
            }
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", .22f);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
        }

        /// Assets/MomNext/Cast/Tex/<model id>.jpg or .png, imported before the model (declared as a dependency, so a model
        /// imported first is imported again once its picture is in).
        Texture2D OwnTexture()
        {
            var id = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            foreach (var ext in new[] { ".jpg", ".png" })
            {
                var p = TexFolder + id + ext;
                if (!System.IO.File.Exists(p)) continue;
                context.DependsOnArtifact(p);
                return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
            }
            return null;
        }

        const string TexFolder = "Assets/MomNext/Cast/Tex/";

        /// The Meshy pictures are 2048 px; 1024 with the platform's compression keeps 50 of them light enough for phones.
        void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').StartsWith(TexFolder)) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Default; ti.sRGBTexture = true; ti.mipmapEnabled = true;
            ti.alphaSource = TextureImporterAlphaSource.None; ti.wrapMode = TextureWrapMode.Clamp;
            ti.maxTextureSize = 1024; ti.textureCompression = TextureImporterCompression.Compressed;
        }

        public static string Short(string clip) { int i = clip.LastIndexOf('|'); return i >= 0 ? clip.Substring(i + 1) : clip; }
    }
}
