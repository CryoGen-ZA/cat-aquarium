using UnityEngine;

namespace CatQuarium.Aquatics.Breeding
{
    /// Tuning for breeding: how many young a pair has and what they take after.
    [CreateAssetMenu(menuName = "Cat-Quarium/Breeding", fileName = "Breeding")]
    public class BreedingSO : ScriptableObject
    {
        [Tooltip("Fewest young a pair has in a night, if the tank has room.")]
        [SerializeField, Min(1)] private int minBrood = 1;
        [Tooltip("Most young a pair has in a night.")]
        [SerializeField, Min(1)] private int maxBrood = 3;
        [Tooltip("How far above or below its parents' average a young fish's base quality can fall.")]
        [SerializeField, Range(0f, 1f)] private float qualitySwing = 0.15f;
        [Tooltip("Chance of a rare colour with one rare parent. With none, the chance is that of a caught fish.")]
        [SerializeField, Range(0f, 1f)] private float oneRareParentChance = 0.25f;
        [Tooltip("Chance of a rare colour with two rare parents.")]
        [SerializeField, Range(0f, 1f)] private float twoRareParentsChance = 0.5f;

        public int MinBrood => minBrood;
        public int MaxBrood => maxBrood;
        public float QualitySwing => qualitySwing;
        public float OneRareParentChance => oneRareParentChance;
        public float TwoRareParentsChance => twoRareParentsChance;

        private void OnValidate()
        {
            if (minBrood < 1 || maxBrood < minBrood)
            {
                Debug.LogError($"{name}: brood sizes must be at least one and ordered.", this);
            }
        }
    }
}
