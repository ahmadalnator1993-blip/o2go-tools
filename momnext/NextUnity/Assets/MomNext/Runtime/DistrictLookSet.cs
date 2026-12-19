using UnityEngine;

namespace MomNext
{
    /// One quarter's dressing of a street chunk (houses, shops, pavement things, what hangs over the street), built and merged
    /// by the scene builder (Editor/HaraSceneBuilder.cs, Runtime/DistrictLookBuild.cs). Each chunk carries one per quarter and
    /// Districts.cs switches on the one of the quarter the chunk is in; the road, the pavement and the kerb stay outside, so
    /// the player's street floor (FloorPaint) is never touched.
    public sealed class DistrictLookSet : MonoBehaviour
    {
        public int Quarter;
    }
}
