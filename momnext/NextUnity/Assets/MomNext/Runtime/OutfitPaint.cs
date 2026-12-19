using MomNext.Core;
using UnityEngine;

namespace MomNext
{
    /// Paints the kid's outfit (Core/Wardrobe.cs) over the Blender model's own materials, slot by slot, with property blocks,
    /// so no material asset is changed and "classic" simply clears them.
    public static class OutfitPaint
    {
        static MaterialPropertyBlock _mpb;

        public static void Apply(Transform kid, Outfit o)
        {
            if (kid == null || o == null) return;
            _mpb ??= new MaterialPropertyBlock();
            foreach (var r in kid.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i]; if (m == null) continue;
                    string n = m.name.ToLowerInvariant();
                    uint c = n.Contains("_top") || n.Contains("_sleeve") ? o.Top : n.Contains("_bottom") || n.Contains("_shin") ? o.Bottom : n.Contains("_shoe") ? o.Shoe : 0;
                    _mpb.Clear();
                    if (c != 0)
                    {
                        var col = new Color(((c >> 16) & 255) / 255f, ((c >> 8) & 255) / 255f, (c & 255) / 255f);
                        _mpb.SetColor("_BaseColor", col); _mpb.SetColor("_Color", col);
                        if (o.Id == "night" && n.Contains("_shoe")) _mpb.SetColor("_EmissionColor", col * .6f);
                    }
                    r.SetPropertyBlock(_mpb, i);
                }
            }
        }

        static Color Hex(uint c, float a = 1f) => new Color(((c >> 16) & 255) / 255f, ((c >> 8) & 255) / 255f, (c & 255) / 255f, a);

        /// Mom's slipper in the skin bought for it (Core/HeroKit.cs HeroLooks): the sole takes the first colour, the strap
        /// (a material named "strap") the second. The classic skin clears the blocks, so the model keeps its own colours.
        public static void Slipper(Transform slipper, LookItem skin)
        {
            if (slipper == null) return;
            _mpb ??= new MaterialPropertyBlock();
            bool classic = skin == null || skin.Id == "classic";
            foreach (var r in slipper.GetComponentsInChildren<Renderer>(true))
            {
                if (r is TrailRenderer || r is ParticleSystemRenderer) continue;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    _mpb.Clear();
                    if (!classic)
                    {
                        bool strap = mats[i] != null && mats[i].name.ToLowerInvariant().Contains("strap");
                        var col = Hex(strap ? skin.B : skin.A);
                        _mpb.SetColor("_BaseColor", col); _mpb.SetColor("_Color", col);
                    }
                    r.SetPropertyBlock(_mpb, i);
                }
            }
        }

        static Material _trailMat;

        /// The trail behind the kid (HeroLooks): a soft streak from his feet in the look's two colours. "none" hides it.
        public static TrailRenderer Trail(Transform kid, LookItem look)
        {
            if (kid == null) return null;
            var t = kid.Find("KidTrail");
            if (look == null || look.Id == "none") { if (t) t.gameObject.SetActive(false); return null; }
            if (t == null)
            {
                t = new GameObject("KidTrail").transform; t.SetParent(kid, false); t.localPosition = new Vector3(0, .35f, -.15f);
                t.gameObject.AddComponent<TrailRenderer>();
            }
            t.gameObject.SetActive(true);
            var tr = t.GetComponent<TrailRenderer>();
            if (_trailMat == null)
            {
                var sh = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Universal Render Pipeline/Unlit");
                if (sh != null) _trailMat = new Material(sh);
            }
            if (_trailMat != null) tr.sharedMaterial = _trailMat;
            tr.time = .45f; tr.startWidth = .34f; tr.endWidth = 0f; tr.minVertexDistance = .15f; tr.numCapVertices = 2;
            tr.startColor = Hex(look.A, .85f); tr.endColor = Hex(look.B, 0f);
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; tr.receiveShadows = false;
            return tr;
        }
    }
}
