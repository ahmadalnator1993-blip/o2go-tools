using MomNext.Core;
using UnityEngine;

namespace MomNext
{
    /// Voice hooks (rush5): when a speech bubble shows a line (HaraHud.Say) or the run's start count shows, the line's own
    /// recording plays if Ahmad has dropped it in as Resources/Audio/voice/<key>.ogg (keys: Core/VoiceCatalog.cs, listed with
    /// their Arabic words in momnext/VOICE-LINES.md). No recording, no sound: the game makes no voices of its own. Plays only
    /// while the sound effects are on, at their volume.
    public sealed class VoiceLines : MonoBehaviour
    {
        public const string Folder = "Audio/voice/";
        static VoiceLines _i;
        AudioSource _src;
        readonly System.Collections.Generic.Dictionary<string, AudioClip> _clips = new System.Collections.Generic.Dictionary<string, AudioClip>();
        float _lastAt = -9f; string _last;

        static VoiceLines I
        {
            get
            {
                if (_i) return _i;
                var go = new GameObject("VoiceLines");
                DontDestroyOnLoad(go);
                _i = go.AddComponent<VoiceLines>();
                _i._src = go.AddComponent<AudioSource>();
                _i._src.playOnAwake = false; _i._src.spatialBlend = 0f;
                return _i;
            }
        }

        /// A bubble shows these words in this language: their line's recording, if there is one.
        public static void Say(string text, Lang lang)
        {
            if (string.IsNullOrEmpty(text) || !GameSettings.Sfx) return;
            var key = VoiceCatalog.KeyFor(text, lang);
            if (key != null) Play(key);
        }

        /// The recording for a line key, if it is in the build; nothing otherwise.
        public static void Play(string key)
        {
            if (string.IsNullOrEmpty(key) || !GameSettings.Sfx) return;
            var v = I;
            var clip = v.Clip(key);
            if (clip == null) return;
            if (key == v._last && Time.unscaledTime - v._lastAt < .5f) return;   // the same line twice in a moment: once
            v._last = key; v._lastAt = Time.unscaledTime;
            v._src.Stop();   // one voice at a time: a new line cuts the old one
            v._src.clip = clip; v._src.volume = Mathf.Clamp01(GameSettings.SfxVolume); v._src.Play();
        }

        AudioClip Clip(string key)
        {
            if (_clips.TryGetValue(key, out var c)) return c;
            c = Resources.Load<AudioClip>(Folder + key);   // null until the recording is dropped in
            _clips[key] = c;
            return c;
        }
    }
}
