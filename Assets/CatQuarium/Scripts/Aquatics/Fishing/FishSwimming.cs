using System;
using UnityEngine;

namespace CatQuarium.Aquatics.Fishing
{
    /// How fish swim in a tank: slowly, with a short sprint now and then.
    [Serializable]
    public class FishSwimming
    {
        [Tooltip("Usual pace, in radians per second around the fish's loop of the tank.")]
        [SerializeField, Min(0f)] private float cruiseSpeed = 0.22f;
        [Tooltip("How many times faster than usual a fish gets at the height of a sprint.")]
        [SerializeField, Min(1f)] private float sprintStrength = 4.5f;
        [SerializeField, Min(0f)] private float sprintSeconds = 1.2f;
        [Tooltip("Roughly how long from one sprint to the next. Each fish differs a little.")]
        [SerializeField, Min(1f)] private float secondsBetweenSprints = 9f;

        public float CruiseSpeed => cruiseSpeed;
        public float SprintStrength => sprintStrength;

        /// <summary>
        /// How hard a fish is sprinting: 0 while cruising, rising to 1 and back over a sprint.
        /// </summary>
        /// <param name="time">Seconds since any fixed moment.</param>
        /// <param name="fish">Which fish, so that they don't all dart together.</param>
        public float Sprint(float time, int fish)
        {
            // Steps that never quite repeat give each fish its own gap between sprints and its own starting point.
            float gap = secondsBetweenSprints * (0.7f + 0.6f * Mathf.Repeat(fish * 0.618f, 1f));
            float since = Mathf.Repeat(time + gap * Mathf.Repeat(0.13f + fish * 0.377f, 1f), gap);
            float length = Mathf.Min(sprintSeconds, gap);
            if (since >= length) return 0f;

            float rise = Mathf.Sin(Mathf.PI * since / length);
            return rise * rise;
        }

        /// The speed of a fish that is sprinting this hard.
        public float Speed(float sprint)
        {
            return cruiseSpeed * Mathf.Lerp(1f, sprintStrength, sprint);
        }
    }
}
