using System;
using CatQuarium.Shop.Economy;
using CatQuarium.Environment.World;
using UnityEngine;

namespace CatQuarium.Aquatics.Fishing
{
    /// Which fishing rod a species needs: each step up takes one more rod upgrade.
    public enum FishRarity
    {
        Common,
        Rare,
        Epic,
        Legendary
    }

    /// A catchable fish species.
    [CreateAssetMenu(menuName = "Cat-Quarium/Fish", fileName = "Fish")]
    public class FishSO : ScriptableObject, ISellable
    {
        [SerializeField] private string displayName;
        [SerializeField] private WaterType water = WaterType.Lake;
        [SerializeField] private FishRarity rarity;
        [Tooltip("Relative chance of biting compared with other fish in the same water.")]
        [SerializeField] private float rarityWeight = 1f;
        [Tooltip("Higher values pull harder and reel in slower.")]
        [SerializeField] private float strength = 1f;
        [Tooltip("Fins one sells for at 1x quality, until the players set their own price.")]
        [SerializeField] private int defaultPrice = 10;
        [Tooltip("How much of a tank's space one of these takes.")]
        [SerializeField] private int tankSpace = 1;
        [SerializeField] private Color colour = Color.white;
        [Tooltip("The colour of a mutated one.")]
        [SerializeField] private Color mutantColour = new Color(1f, 0.3f, 0.85f);

        public string DisplayName => displayName;
        public WaterType Water => water;
        public FishRarity Rarity => rarity;
        public float RarityWeight => rarityWeight;
        public float Strength => strength;
        public int DefaultPrice => Money.FromFins(defaultPrice);
        public string PriceKey => name;
        public Color MutantColour => mutantColour;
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

            if (rarityWeight <= 0f || strength <= 0f || defaultPrice < 0)
            {
                Debug.LogError($"{name}: rarity and strength must be positive, and the price not negative.", this);
            }
        }
    }
}
