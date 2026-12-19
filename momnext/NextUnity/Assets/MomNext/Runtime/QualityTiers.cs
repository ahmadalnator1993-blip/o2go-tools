using MomNext.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MomNext
{
    /// Three quality tiers (Design/04-Roadmap step 6), picked once from the phone's memory and GPU, and changeable by the player.
    /// Low: 0.75 render scale, no shadows, no post, no debris. Mid: 0.9, short soft shadows, light post. High: full.
    /// Only the picture changes; lanes, timing and rules are the same on every tier.
    /// Performance mode (fifty-list 45, Core/Feel.cs PerfRules): a weak phone (little memory, few cores, an old Android) starts
    /// in it; the settings switch it on and off. It is the low tier at a lower render scale with fewer extras (rain drops).
    /// A run that stays slow for a few seconds drops one tier by itself, once, unless the player chose the mode himself.
    public sealed class QualityTiers : MonoBehaviour
    {
        public const string Key = "momnext_quality";
        public Camera Cam; public Light Sun; public Fx Fx; public Volume Post;
        public static int Tier { get; private set; } = 2;
        public static bool PerfMode { get; private set; }
        /// Share of the optional extras (rain drops) to keep on this phone now.
        public static float Extras => PerfRules.Extras(PerfMode, Tier);
        readonly FrameWatch _watch = new FrameWatch();

        void Awake()
        {
            int detected = Detect();
            PerfMode = PerfRules.ModeOn(PlayerPrefs.GetInt(PerfRules.ModeKey, -1), detected);
            Apply(PerfMode ? 0 : PlayerPrefs.GetInt(Key, detected));
        }

        public static int Detect()
        {
            bool desktop = Application.isEditor || SystemInfo.deviceType == DeviceType.Desktop;
            return PerfRules.Detect(SystemInfo.systemMemorySize, SystemInfo.processorCount, SystemInfo.graphicsMemorySize, desktop, AndroidSdk());
        }

        /// The Android API level from the system string ("Android OS 13 / API-33 (...)"), 0 when it can't be read.
        static int AndroidSdk()
        {
            var os = SystemInfo.operatingSystem ?? "";
            int i = os.IndexOf("API-", System.StringComparison.Ordinal);
            if (i < 0) return 0;
            int n = 0, j = i + 4;
            while (j < os.Length && char.IsDigit(os[j])) { n = n * 10 + (os[j] - '0'); j++; }
            return n;
        }

        public void Cycle()
        {
            if (PerfMode) { PerfMode = false; PlayerPrefs.SetInt(PerfRules.ModeKey, 0); }   // picking a tier by hand leaves performance mode
            Apply((Tier + 1) % 3); PlayerPrefs.SetInt(Key, Tier); PlayerPrefs.Save();
        }

        /// The settings' performance-mode switch.
        public void SetPerfMode(bool on)
        {
            PerfMode = on; PlayerPrefs.SetInt(PerfRules.ModeKey, on ? 1 : 0); PlayerPrefs.Save();
            Apply(on ? 0 : PlayerPrefs.GetInt(Key, Mathf.Max(1, Detect())));
        }

        /// Fed every running frame. True on the frame it lowered the picture because the phone stayed slow.
        public bool Watch(float realDt)
        {
            if (!_watch.Feed(realDt)) return false;
            if (PerfMode || Tier == 0 || PlayerPrefs.GetInt(PerfRules.ModeKey, -1) >= 0) return false;   // nothing lower, or the player chose
            if (Tier == 1) { PerfMode = true; Apply(0); } else Apply(Tier - 1);   // not saved: the next start detects again
            return true;
        }

        public void Apply(int tier)
        {
            Tier = Mathf.Clamp(tier, 0, 2);
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                urp.renderScale = PerfMode ? .68f : Tier == 0 ? .75f : Tier == 1 ? .9f : 1f;
                urp.shadowDistance = Tier == 0 ? 0 : Tier == 1 ? 35 : 60;
                urp.msaaSampleCount = 1;
            }
            if (Sun) Sun.shadows = Tier == 0 ? LightShadows.None : Tier == 1 ? LightShadows.Hard : LightShadows.Soft;
            if (Cam) { var d = Cam.GetUniversalAdditionalCameraData(); d.renderPostProcessing = Tier > 0; d.antialiasing = Tier == 2 ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.None; }
            if (Post) Post.weight = Tier == 0 ? 0 : Tier == 1 ? .7f : 1;
            if (Fx) Fx.Quality = Tier;
            StreetDecorDetail.SetTier(Tier);   // the street's flowers, pots and string lights: off on the lowest tier
            Application.targetFrameRate = 60;
        }
    }
}
