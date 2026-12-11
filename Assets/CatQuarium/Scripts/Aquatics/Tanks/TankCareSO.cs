using UnityEngine;

namespace CatQuarium.Aquatics.Tanks
{
    /// How fast tanks get dirty and what that does to the fish. Dirt runs from 0 to 1.
    [CreateAssetMenu(menuName = "Cat-Quarium/Tank Care", fileName = "TankCare")]
    public class TankCareSO : ScriptableObject
    {
        [Tooltip("For a tank with fish to go from clean to filthy. At 470, with a threshold of half and a day of 720 "
            + "seconds, a tank needs cleaning three times a day.")]
        [SerializeField] private float secondsToDirty = 470f;
        [Tooltip("Fish gain condition below this much dirt and lose it from here up.")]
        [SerializeField, Range(0f, 1f)] private float dirtyThreshold = 0.5f;
        [Tooltip("For a fish in a clean enough tank to gain 1 condition.")]
        [SerializeField] private float secondsToGain = 600f;
        [Tooltip("For a fish in a dirty tank to lose 1 condition.")]
        [SerializeField] private float secondsToLose = 300f;
        [Tooltip("Seconds between updates.")]
        [SerializeField] private float tickSeconds = 5f;

        public float TickSeconds => tickSeconds;

        /// Whether a tank this dirty needs cleaning.
        public bool IsDirty(float dirt)
        {
            return dirt >= dirtyThreshold;
        }

        public float DirtAfter(float dirt, float seconds)
        {
            return Mathf.Clamp01(dirt + seconds / secondsToDirty);
        }

        /// What a stretch of time at a level of dirt does to a fish's condition.
        public float ConditionChange(float dirt, float seconds)
        {
            return !IsDirty(dirt) ? seconds / secondsToGain : -seconds / secondsToLose;
        }

        private void OnValidate()
        {
            if (secondsToDirty <= 0f || secondsToGain <= 0f || secondsToLose <= 0f || tickSeconds <= 0f)
            {
                Debug.LogError($"{name}: all times must be positive.", this);
            }
        }
    }
}
