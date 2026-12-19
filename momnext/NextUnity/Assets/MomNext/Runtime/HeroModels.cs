using System.Collections.Generic;
using UnityEngine;

namespace MomNext
{
    /// Loads cast models by id (Resources/Cast/<id>.prefab, made by the editor from the Blender exports) and swaps them
    /// into a character root. When a model is missing the root keeps the model it already has, so the game always runs.
    public static class HeroModels
    {
        static readonly Dictionary<string, GameObject> _cache = new Dictionary<string, GameObject>();

        public static GameObject Prefab(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (_cache.TryGetValue(id, out var p)) return p;
            p = Resources.Load<GameObject>("Cast/" + id); _cache[id] = p;
            return p;
        }

        public static bool Has(string id) => Prefab(id) != null;

        /// Spawns a cast member on its own (supporting characters, pets, previews). Null when the model is not in the build.
        public static GameObject Spawn(string id, Transform parent, Vector3 localPos, float yaw = 0)
        {
            var p = Prefab(id); if (p == null) return null;
            var g = Object.Instantiate(p, parent, false); g.name = id;
            if (id == "fahd") ThobeLift.Attach(g);
            if (id == "mom") { ThobeLift.Attach(g, "Left"); MomRunPose.Attach(g); }   // gown hem up in one hand, slipper up in the other
            if (id == "slipper") OutfitPaint.Slipper(g.transform, HeroStore.Looks.Current(MomNext.Core.LookKind.Slipper));   // the skin bought for Mom's slipper (round v4)
            g.transform.localPosition = localPos; g.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            return g;
        }

        /// Puts the cast model `id` under the character root in place of its current model and points the rig at it.
        /// Returns false (and changes nothing) when that model is not available.
        public static bool Swap(Transform root, CharacterRig rig, string id)
        {
            if (root == null) return false;
            var cur = root.Find("Model_" + id);
            if (cur != null) { Activate(root, cur.gameObject, rig); return true; }
            var g = Spawn(id, root, Vector3.zero); if (g == null) return false;
            g.name = "Model_" + id;
            Activate(root, g, rig);
            return true;
        }

        /// Back to the model the scene was built with (the classic boy or girl from build_characters.py).
        public static void Restore(Transform root, CharacterRig rig)
        {
            if (root == null) return;
            for (int i = 0; i < root.childCount; i++)
            {
                var c = root.GetChild(i);
                if (c.name.StartsWith("Model_")) c.gameObject.SetActive(false);
                else if (c.GetComponent<Animator>() || c.name == "Placeholder") { c.gameObject.SetActive(true); if (rig) rig.Rebind(c.GetComponent<Animator>()); }
            }
        }

        static void Activate(Transform root, GameObject model, CharacterRig rig)
        {
            for (int i = 0; i < root.childCount; i++)
            {
                var c = root.GetChild(i).gameObject;
                if (c == model) continue;
                if (c.name.StartsWith("Model_") || c.GetComponent<Animator>() || c.name == "Placeholder") c.SetActive(false);
            }
            model.SetActive(true);
            if (rig) rig.Rebind(model.GetComponent<Animator>());
        }
    }
}
