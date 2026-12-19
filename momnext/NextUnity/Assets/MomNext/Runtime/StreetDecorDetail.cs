using System.Collections.Generic;
using UnityEngine;

namespace MomNext
{
    /// The street's small extras (flowers, pots, vines, some lanterns, the string lights): one root per chunk, merged into a
    /// couple of meshes by the scene builder (StreetDecor.cs). The lowest quality tier and performance mode hide them
    /// (QualityTiers.Apply), so a weak phone draws the houses, shops and lane marks without the many little shapes.
    public sealed class StreetDecorDetail : MonoBehaviour
    {
        static readonly List<StreetDecorDetail> _all = new List<StreetDecorDetail>();
        /// The lowest tier that shows them.
        public const int MinTier = 1;

        void Awake()
        {
            if (!_all.Contains(this)) _all.Add(this);
            if (QualityTiers.Tier < MinTier) gameObject.SetActive(false);
        }

        void OnDestroy() { _all.Remove(this); }

        public static void SetTier(int tier)
        {
            for (int i = _all.Count - 1; i >= 0; i--)
            {
                var d = _all[i];
                if (d == null) { _all.RemoveAt(i); continue; }
                bool on = tier >= MinTier;
                if (d.gameObject.activeSelf != on) d.gameObject.SetActive(on);
            }
        }
    }
}
