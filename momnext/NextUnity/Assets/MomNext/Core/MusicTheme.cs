// Audio settings (idea 36): the music and the effects each have a volume, and the player picks the music's theme from the
// two tracks the game ships (menu-music, run-music): the original pairing, a calm one (the gentle menu track in runs too,
// a touch slower) and a fast one (the run track everywhere, a touch quicker). RunAudio applies it; this is the rule.
using System;

namespace MomNext.Core
{
    public static class MusicTheme
    {
        public const int Original = 0, Calm = 1, Fast = 2, Count = 3;
        public const string MenuClip = "menu-music", RunClip = "run-music";
        public const float MusicBase = .45f;   // the music source's volume at full slider

        public static string NameKey(int theme) => "theme_" + Clamp(theme);
        public static int Clamp(int theme) => theme < 0 || theme >= Count ? Original : theme;

        /// The clip to play when the game asked for `wanted` (a stage's own track, the run or the menu music).
        public static string Clip(int theme, string wanted)
        {
            switch (Clamp(theme))
            {
                case Calm: return MenuClip;
                case Fast: return wanted == MenuClip ? RunClip : wanted;
                default: return wanted;
            }
        }

        /// The theme's tempo: a factor on the pitch the game already gives the music.
        public static float Pitch(int theme) => Clamp(theme) == Calm ? .95f : Clamp(theme) == Fast ? 1.05f : 1f;

        public static float Volume01(float v) => float.IsNaN(v) ? 1f : Math.Max(0f, Math.Min(1f, v));
    }
}
