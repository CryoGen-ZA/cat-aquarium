using CatQuarium.Player.Equipment;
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

        [Header("Feeding")]
        [Tooltip("Held to feed a tank: the bottle of fish flakes.")]
        [SerializeField] private EquipmentSO flakes;
        [Tooltip("Condition every fish loses for each feeding window that closes with the tank unfed.")]
        [SerializeField, Range(0f, 1f)] private float missedFeedLoss = 0.25f;
        [Tooltip("How many times the bottle is shaken to feed a tank.")]
        [SerializeField] private int shakesToFeed = 8;
        [Tooltip("How far, in screen pixels, a stroke has to go to count as a shake.")]
        [SerializeField] private float shakeDistance = 60f;

        public float TickSeconds => tickSeconds;
        public EquipmentSO Flakes => flakes;
        public float MissedFeedLoss => missedFeedLoss;
        public int ShakesToFeed => shakesToFeed;
        public float ShakeDistance => shakeDistance;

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

            if (flakes == null || shakesToFeed <= 0 || shakeDistance <= 0f)
            {
                Debug.LogError($"{name}: feeding needs the flakes, a number of shakes and a shake distance.", this);
            }
        }
    }
}
