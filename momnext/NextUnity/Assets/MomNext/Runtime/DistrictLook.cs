using MomNext.Core;
using UnityEngine;

namespace MomNext
{
    /// Round v5 (rush6), Ahmad 19 Dec: «اعمل كل طور وكل مرحلة وكل مدينة إلها عماراتها، حواجزها، قطاراتها، سياراتها... خلي الأضواء
    /// والزينة والشوارع بكل مرحلة تميز المرحلة عن الأخرى» (no trains: cars, vans, carts and scooters). Which quarter's look the
    /// street wears where, shared by the street chunks (Districts.cs), the obstacles (HaraPalette.Variant), the vehicles
    /// (HaraPalette.Skin) and the light (Weather.cs). Presentation only: the rules never read it.
    public static class DistrictLook
    {
        /// A campaign stage's world quarter (0..5) for the whole stage, or -1 for the endless run's quarters every 500 m.
        /// HaraGame sets it when a run starts.
        public static int Fixed = -1;

        /// The quarter at this many metres into the run.
        public static int QuarterAt(double metres) => DistrictLooks.QuarterAt(metres, Fixed);

        /// The light where the runner is (Districts.cs sets it every frame, Weather.cs applies it).
        public static DistrictTone Tone = DistrictTone.Identity;

        public static Color Mul(Color c, float r, float g, float b) => new Color(c.r * r, c.g * g, c.b * b, c.a);
    }
}
