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
        [Tooltip("A line or two about it, shown in the Fishdex.")]
        [SerializeField, TextArea] private string description;
        [SerializeField] private WaterType water = WaterType.Lake;
        [SerializeField] private FishRarity rarity;
        [Tooltip("Relative chance of biting compared with other fish in the same water.")]
        [SerializeField] private float rarityWeight = 1f;
        [Tooltip("The best rod upgrade level that can still catch it, or -1 for any rod. A fish with a limit bites for "
            + "rods up to that level whatever its rarity, and no better rod can hook it.")]
        [SerializeField, Min(-1)] private int maxRodLevel = -1;
        [Tooltip("Higher values pull harder and reel in slower.")]
        [SerializeField] private float strength = 1f;
        [Tooltip("Fins one sells for at 1x quality, until the players set their own price.")]
        [SerializeField] private int defaultPrice = 10;
        [Tooltip("How much of a tank's space one of these takes.")]
        [SerializeField] private int tankSpace = 1;
        [Tooltip("How big it looks: 1 is normal, 0.5 half as long. Tank space is set separately.")]
        [SerializeField, Range(0.25f, 2f)] private float size = 1f;
        [SerializeField] private Color colour = Color.white;
        [Tooltip("The colour of a mutated one.")]
        [SerializeField] private Color mutantColour = new Color(1f, 0.3f, 0.85f);

        // Edited in the item editor, which makes the model from the picture.
        [HideInInspector, SerializeField] private Texture2D sideImage;
        [HideInInspector, SerializeField] private float thickness = 0.18f;
        [HideInInspector, SerializeField] private bool facesLeft;
        [HideInInspector, SerializeField] private Mesh model;
        [HideInInspector, SerializeField] private Material modelMaterial;

        public string DisplayName => displayName;
        public string Description => description;
        /// A side view with a transparent background that the model is made from, or null.
        public Texture2D SideImage => sideImage;
        /// How wide the model is at its widest, as a share of its length.
        public float Thickness => thickness;
        /// Whether the fish in the picture has its nose to the left.
        public bool FacesLeft => facesLeft;
        public Mesh Model => model;
        public Material ModelMaterial => modelMaterial;
        public bool HasModel => model != null && modelMaterial != null;
        public WaterType Water => water;
        public FishRarity Rarity => rarity;
        public float RarityWeight => rarityWeight;
        public int MaxRodLevel => maxRodLevel;
        /// Whether only the weaker rods can catch it.
        public bool HasRodLimit => maxRodLevel >= 0;
        public float Strength => strength;
        public int DefaultPrice => Money.FromFins(defaultPrice);
        public string PriceKey => name;
        public Color MutantColour => mutantColour;
        public int TankSpace => tankSpace;
        public float Size => size;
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
