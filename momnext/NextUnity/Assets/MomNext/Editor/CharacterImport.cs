using UnityEditor;
using UnityEngine;

namespace MomNext.EditorTools
{
    /// Blender characters (Assets/MomNext/Characters/*.fbx): generic rig, Run and Idle loop.
    public sealed class CharacterImport : AssetPostprocessor
    {
        bool Ours => assetPath.Replace('\\', '/').Contains("/MomNext/Characters/");

        bool Env => assetPath.Replace('\\', '/').Contains("/MomNext/Environment/");

        void OnPreprocessTexture()
        {
            if(!Ours)return;
            var t=(TextureImporter)assetImporter;
            t.maxTextureSize=assetPath.Contains("/Side/")?512:1024;t.mipmapEnabled=true;t.isReadable=false;t.sRGBTexture=true;
        }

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
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            mi.importCameras=false;mi.importLights=false;mi.isReadable=assetPath.EndsWith("/fahd.fbx");
        }

        /// The Blender preview floor ("Plane", material "floor") was exported with older builds and rode along with the
        /// character as a slab; never keep it in the game model.
        void OnPostprocessModel(GameObject g)
        {
            if (!Ours) return;
            foreach (var t in g.GetComponentsInChildren<Transform>(true))
                if (!assetPath.Contains("/Side/") && t != g.transform && t.name.StartsWith("Plane")) Object.DestroyImmediate(t.gameObject);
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
                c.loopTime = n == "Run" || n == "Idle";
            }
            mi.clipAnimations = clips;
        }

        public static string Short(string clip) { int i = clip.LastIndexOf('|'); return i >= 0 ? clip.Substring(i + 1) : clip; }
    }
}
