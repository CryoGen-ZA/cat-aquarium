using UnityEngine;

namespace CatQuarium.Environment.Audio
{
    /// <summary>
    /// A piece of music and how to play it, passed to <see cref="Music.Play"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Cat-Quarium/Music", fileName = "Music")]
    public class MusicSO : ScriptableObject
    {
        [SerializeField] private AudioClip clip;
        [SerializeField, Range(0f, 1f)] private float volume = 0.5f;
        [Tooltip("1 is as recorded. Higher is faster and higher pitched.")]
        [SerializeField, Range(0.1f, 3f)] private float pitch = 1f;
        [SerializeField] private bool loop = true;
        [Tooltip("Seconds to fade in, and to crossfade from or fade out of this track.")]
        [SerializeField, Min(0f)] private float fadeSeconds = 2f;

        /// The audio to play.
        public AudioClip Clip => clip;

        /// Loudness once faded in, from 0 to 1.
        public float Volume => volume;

        /// Playback speed and pitch, where 1 is as recorded.
        public float Pitch => pitch;

        /// Whether it starts again when it ends.
        public bool Loop => loop;

        /// How long fades take, in seconds.
        public float FadeSeconds => fadeSeconds;

        private void OnValidate()
        {
            if (clip == null)
            {
                Debug.LogError($"{name}: music needs a clip.", this);
            }
        }
    }
}
