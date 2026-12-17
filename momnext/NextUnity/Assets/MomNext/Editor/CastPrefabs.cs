using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace MomNext.EditorTools
{
    /// Turns every cast model (Assets/MomNext/Cast/<id>.fbx) into Resources/Cast/<id>.prefab with an Animator whose states are
    /// the model's own clips, so the game can load any hero, family member, pet or ride by id at runtime (HeroModels.cs).
    public static class CastPrefabs
    {
        public const string Src = HaraSceneBuilder.Root + "/Cast", Out = HaraSceneBuilder.Root + "/Resources/Cast", Gen = HaraSceneBuilder.Root + "/Generated/Cast";

        [MenuItem("MomNext/Build Cast Prefabs")]
        public static int Build()
        {
            if (!Directory.Exists(Src)) { Debug.Log("[MomNext] no cast models yet (run momnext/Tools/sync_characters.sh)"); return 0; }
            Directory.CreateDirectory(Out); Directory.CreateDirectory(Gen);
            AssetDatabase.Refresh();
            int n = 0;
            foreach (var path in Directory.GetFiles(Src, "*.fbx"))
            {
                var p = path.Replace('\\', '/'); var id = Path.GetFileNameWithoutExtension(p);
                var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                if (fbx == null) { Debug.LogWarning("[MomNext] cast model did not import: " + p); continue; }
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
                var anim = inst.GetComponent<Animator>(); if (anim == null) anim = inst.AddComponent<Animator>();
                anim.applyRootMotion = false; anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
                anim.runtimeAnimatorController = Controller(id, p);
                foreach (var r in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { r.updateWhenOffscreen = false; r.quality = SkinQuality.Bone2; }
                // two detail levels from Blender: <id>_LOD0 and <id>_LOD1
                var l0 = inst.GetComponentsInChildren<Renderer>(true).Where(r => r.name.EndsWith("_LOD0")).ToArray();
                var l1 = inst.GetComponentsInChildren<Renderer>(true).Where(r => r.name.EndsWith("_LOD1")).ToArray();
                // the FBX importer already makes a LODGroup from _LOD0/_LOD1 names; reuse it
                if (l0.Length > 0 && l1.Length > 0)
                {
                    var g = inst.GetComponent<LODGroup>(); if (g == null) g = inst.AddComponent<LODGroup>();
                    g.SetLODs(new[] { new LOD(.25f, l0), new LOD(.04f, l1) });
                    g.RecalculateBounds();
                }
                PrefabUtility.SaveAsPrefabAsset(inst, $"{Out}/{id}.prefab");
                Object.DestroyImmediate(inst); n++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[MomNext] cast prefabs: {n}");
            return n;
        }

        static RuntimeAnimatorController Controller(string id, string fbxPath)
        {
            var path = $"{Gen}/{id}.controller";
            AssetDatabase.DeleteAsset(path);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(path);
            var sm = ac.layers[0].stateMachine;
            foreach (var clip in AssetDatabase.LoadAllAssetsAtPath(fbxPath).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")))
            {
                var name = CharacterImport.Short(clip.name);
                if (sm.states.Any(s => s.state.name == name)) continue;
                var st = sm.AddState(name); st.motion = clip;
                if (name == "Idle") sm.defaultState = st;
            }
            return ac;
        }
    }
}
