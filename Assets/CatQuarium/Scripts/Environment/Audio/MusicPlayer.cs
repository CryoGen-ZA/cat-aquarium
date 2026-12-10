using UnityEngine;

namespace CatQuarium.Environment.Audio
{
    /// <summary>
    /// The audio sources behind <see cref="Music"/>: two, so that one track can fade out while the next fades in.
    /// </summary>
    internal class MusicPlayer : MonoBehaviour
    {
        private readonly Channel[] _channels = new Channel[2];
        private int _active;

        internal MusicSO Current { get; private set; }

        private void Awake()
        {
            for (int i = 0; i < _channels.Length; i++)
            {
                AudioSource source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                _channels[i] = new Channel { Source = source };
            }
        }

        private void Update()
        {
            foreach (Channel channel in _channels)
            {
                Fade(channel);
            }
        }

        internal void Play(MusicSO track)
        {
            if (track == Current) return;

            // A track still fading out is picked up where it is, rather than started over.
            if (_channels[_active].Track != track && _channels[_active].Track != null)
            {
                FadeOut(_channels[_active], track.FadeSeconds);
                _active = 1 - _active;
            }

            Channel next = _channels[_active];
            if (next.Track != track)
            {
                next.Track = track;
                next.Level = 0f;
                next.Source.clip = track.Clip;
                next.Source.volume = 0f;
                next.Source.Play();
            }

            next.Target = 1f;
            next.FadeSeconds = track.FadeSeconds;
            Current = track;
        }

        internal void Stop()
        {
            if (Current == null) return;

            FadeOut(_channels[_active], Current.FadeSeconds);
            Current = null;
        }

        private static void FadeOut(Channel channel, float seconds)
        {
            channel.Target = 0f;
            channel.FadeSeconds = seconds;
        }

        // Unscaled, so that speeding up or pausing the game leaves the fades alone.
        private static void Fade(Channel channel)
        {
            if (channel.Track == null) return;

            float step = channel.FadeSeconds > 0f ? Time.unscaledDeltaTime / channel.FadeSeconds : 1f;
            channel.Level = Mathf.MoveTowards(channel.Level, channel.Target, step);
            // Read every frame, so that edits to the asset are heard at once.
            channel.Source.volume = channel.Track.Volume * channel.Level;
            channel.Source.pitch = channel.Track.Pitch;
            channel.Source.loop = channel.Track.Loop;

            if (channel.Target <= 0f && channel.Level <= 0f)
            {
                channel.Source.Stop();
                channel.Source.clip = null;
                channel.Track = null;
            }
        }

        private class Channel
        {
            public AudioSource Source;
            public MusicSO Track;
            public float Level;
            public float Target;
            public float FadeSeconds;
        }
    }
}
