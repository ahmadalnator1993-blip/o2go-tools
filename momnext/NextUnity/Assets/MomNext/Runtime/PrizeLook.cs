using MomNext.Core;
using UnityEngine;

namespace MomNext
{
    /// The world prizes (CampaignBook.WorldPrize) on the rides they belong to, once claimed: the gold bike (world 2), the star
    /// skateboard (world 3) and the golden scooter with its sparkle trail (world 5). Tinted over the ride's own texture, so
    /// the same model serves both looks.
    public static class PrizeLook
    {
        static readonly Color Gold = new Color(1f, .8f, .28f), Star = new Color(.72f, .55f, 1f);
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), ColorId = Shader.PropertyToID("_Color");

        public static string PrizeFor(RideKind k)
        {
            switch (k)
            {
                case RideKind.Bike: return "ride_gold_bike";
                case RideKind.Skate: return "ride_star_skate";
                case RideKind.Scooter: case RideKind.EScooter: return "ride_gold_scooter";
            }
            return null;
        }

        public static bool Owned(RideKind k) { var id = PrizeFor(k); return id != null && CampaignStore.Garage.Skins.Contains(id); }

        public static void Apply(Transform ride, RideKind k)
        {
            if (ride == null || !Owned(k)) return;
            var tint = k == RideKind.Skate ? Star : Gold;
            var mpb = new MaterialPropertyBlock();
            foreach (var r in ride.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer || r is TrailRenderer) continue;
                r.GetPropertyBlock(mpb);
                mpb.SetColor(BaseColor, tint); mpb.SetColor(ColorId, tint);
                r.SetPropertyBlock(mpb);
            }
            var sh = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (PrizeFor(k) == "ride_gold_scooter" && sh != null)
            {
                var tr = new GameObject("GoldTrail").AddComponent<TrailRenderer>();
                tr.transform.SetParent(ride, false); tr.transform.localPosition = new Vector3(0, .25f, -.5f);
                tr.time = .35f; tr.startWidth = .35f; tr.endWidth = 0; tr.minVertexDistance = .1f;
                tr.material = new Material(sh);
                tr.startColor = new Color(1f, .85f, .3f, .9f); tr.endColor = new Color(1f, .6f, .1f, 0);
                tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; tr.receiveShadows = false;
            }
        }
    }
}
