using UnityEngine;

namespace MomNext
{
    /// Ahmad 19 Dec: «ليش ما في موسيقى اثناء اللعب؟». The run's music must always be there when the music switch is on:
    /// a run that starts unmutes it, and a small guard brings it back if something (a full-screen ad, the phone pausing the
    /// app, an interrupted ending) left it stopped while the kid is running.
    public sealed partial class HaraGame
    {
        internal AudioSource MusicSource => _music;

        /// Called by the guard and when a run starts: the switches as the player left them, the listener not paused.
        internal void MusicMakeSure()
        {
            if (!_music) return;
            _music.mute = !GameSettings.Music;
            if (!GameSettings.Music || !MenuInRun || Paused) return;
            if (AudioListener.pause) AudioListener.pause = false;
            if (AudioListener.volume < .05f) AudioListener.volume = 1f;
            if (_music.clip == null) _music.clip = Resources.Load<AudioClip>("Audio/run-music");
            if (_music.clip != null && !_music.isPlaying) { _music.UnPause(); if (!_music.isPlaying) _music.Play(); }
        }
    }

    /// Looks twice a second; costs nothing when the music is already playing.
    public sealed class MusicGuard : MonoBehaviour
    {
        public HaraGame Game;
        float _next;
        void Update()
        {
            if (!Game || Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + .5f;
            Game.MusicMakeSure();
        }
    }
}
