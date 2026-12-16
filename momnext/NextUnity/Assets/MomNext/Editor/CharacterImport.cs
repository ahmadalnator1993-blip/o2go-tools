using UnityEditor;

namespace MomNext.EditorTools
{
    /// Blender characters (Assets/MomNext/Characters/*.fbx): generic rig, Run and Idle loop.
    public sealed class CharacterImport : AssetPostprocessor
    {
        bool Ours => assetPath.Replace('\\', '/').Contains("/MomNext/Characters/");

        void OnPreprocessModel()
        {
            if (!Ours) return;
            var mi = (ModelImporter)assetImporter;
            mi.animationType = ModelImporterAnimationType.Generic;
            mi.importAnimation = true;
            mi.globalScale = 1f;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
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
