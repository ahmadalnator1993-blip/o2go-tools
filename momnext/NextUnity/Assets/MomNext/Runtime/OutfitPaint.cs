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
            var gear=kid.GetComponent<ClubGear>();if(!gear)gear=kid.gameObject.AddComponent<ClubGear>();gear.Change(o);
            _mpb ??= new MaterialPropertyBlock();
            foreach (var r in kid.GetComponentsInChildren<Renderer>(true))
            {
                if(r.GetComponentInParent<BagAnchor>()||r.GetComponentInParent<CapeFollow>())continue;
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
    }
}
