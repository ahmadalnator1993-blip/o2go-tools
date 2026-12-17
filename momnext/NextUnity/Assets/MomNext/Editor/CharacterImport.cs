using UnityEditor;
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

        public static string Short(string clip) { int i = clip.LastIndexOf('|'); return i >= 0 ? clip.Substring(i + 1) : clip; }
    }
}
