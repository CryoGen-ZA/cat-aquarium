using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace CatQuarium.Environment.Audio
{
    /// <summary>
    /// Plays the game's music from anywhere. One track at a time, heard only on this machine.
    /// </summary>
    public static partial class Music
    {
        [AutoStaticsCleanup]
        private static MusicPlayer _player;

        /// The track playing or fading in, or null when there is none.
        public static MusicSO Current => _player != null ? _player.Current : null;

        /// <summary>
        /// Fades the track in, crossfading from any other. Does nothing if it is already playing.
        /// </summary>
        public static void Play(MusicSO track)
        {
            if (track == null || track.Clip == null)
            {
                Debug.LogError("[Music] No track or clip to play.", track);
                return;
            }

            if (_player == null)
            {
                GameObject host = new GameObject("Music");
                Object.DontDestroyOnLoad(host);
                _player = host.AddComponent<MusicPlayer>();
            }

            _player.Play(track);
        }

        /// Fades out whatever is playing.
        public static void Stop()
        {
            // The player is already gone when Play mode is ending.
            if (_player != null)
            {
                _player.Stop();
            }
        }
    }
}
