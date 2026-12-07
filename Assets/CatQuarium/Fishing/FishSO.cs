using System;
using CatQuarium.World;
using UnityEngine;

namespace CatQuarium.Fishing
{
    /// A catchable fish species.
    [CreateAssetMenu(menuName = "Cat-Quarium/Fish", fileName = "Fish")]
    public class FishSO : ScriptableObject
    {
        [SerializeField] private string displayName;
        [SerializeField] private WaterType water = WaterType.Lake;
        [Tooltip("Relative chance of biting compared with other fish in the same water.")]
        [SerializeField] private float rarityWeight = 1f;
        [Tooltip("Higher values pull harder and reel in slower.")]
        [SerializeField] private float strength = 1f;
        [SerializeField] private Vector2 lengthRangeCm = new Vector2(3f, 6f);
        [Tooltip("How much of a tank's space one of these takes.")]
        [SerializeField] private int tankSpace = 1;
        [SerializeField] private Color colour = Color.white;

        public string DisplayName => displayName;
        public WaterType Water => water;
        public float RarityWeight => rarityWeight;
        public float Strength => strength;
        public Vector2 LengthRangeCm => lengthRangeCm;
        public int TankSpace => tankSpace;
        public Color Colour => colour;
        public bool IsSaltwater => water == WaterType.Ocean;

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(displayName) || !Enum.IsDefined(typeof(WaterType), water))
            {
                Debug.LogError($"{name}: a fish needs a display name and exactly one water type.", this);
            }

            if (tankSpace <= 0)
            {
                Debug.LogError($"{name}: a fish must take up some tank space.", this);
            }

            if (rarityWeight <= 0f || strength <= 0f || lengthRangeCm.x <= 0f || lengthRangeCm.y < lengthRangeCm.x)
            {
                Debug.LogError($"{name}: rarity, strength and length range must be positive and ordered.", this);
            }
        }
    }
}
