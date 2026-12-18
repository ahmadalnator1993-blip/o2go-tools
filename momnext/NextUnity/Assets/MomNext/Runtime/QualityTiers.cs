using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MomNext
{
    /// Three quality tiers (Design/04-Roadmap step 6), picked once from the phone's memory and GPU, and changeable by the player.
    /// Low: 0.75 render scale, no shadows, no post, no debris. Mid: 0.9, short soft shadows, light post. High: full.
    /// Only the picture changes; lanes, timing and rules are the same on every tier.
    public sealed class QualityTiers : MonoBehaviour
    {
        public const string Key = "momnext_quality";
        public Camera Cam; public Light Sun; public Fx Fx; public Volume Post;
        public static int Tier { get; private set; } = 2;

        void Awake() { Apply(PlayerPrefs.GetInt(Key, Detect())); }

        public static int Detect()
        {
            if (Application.isEditor || SystemInfo.deviceType == DeviceType.Desktop) return 2;
            int ram = SystemInfo.systemMemorySize, vram = SystemInfo.graphicsMemorySize;
            if (ram < 3000 || SystemInfo.processorCount < 6) return 0;
            if (ram < 6000 || vram < 1500) return 1;
            return 2;
        }

        public void Cycle() { Apply((Tier + 1) % 4); PlayerPrefs.SetInt(Key, Tier); PlayerPrefs.Save(); }

        public void Apply(int tier)
        {
            Tier = Mathf.Clamp(tier, 0, 3);
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                urp.renderScale = Tier == 0 ? .75f : Tier == 1 ? .9f : Tier==3?1.08f:1f;
                urp.shadowDistance = Tier == 0 ? 0 : Tier == 1 ? 35 : Tier==3?72:60;
                urp.msaaSampleCount = Tier==3?4:1;
            }
            if (Sun) Sun.shadows = Tier == 0 ? LightShadows.None : Tier == 1 ? LightShadows.Hard : LightShadows.Soft;
            if (Cam) { var d = Cam.GetUniversalAdditionalCameraData(); d.renderPostProcessing = Tier > 0; d.antialiasing = Tier >= 2 ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.None; }
            if (Post) Post.weight = Tier == 0 ? 0 : Tier == 1 ? .7f : 1;
            if (Fx) Fx.Quality = Mathf.Min(2,Tier);
            Application.targetFrameRate = Tier==0?30:60;
        }
    }
}
