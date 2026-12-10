using CatQuarium.Shop.Economy;
using UnityEngine;

namespace CatQuarium.Shop.Stock
{
    /// Something the shop sells from its shelves.
    [CreateAssetMenu(menuName = "Cat-Quarium/Product", fileName = "Product")]
    public class ProductSO : ScriptableObject, ISellable
    {
        /// The most items one shelf spot has room to show.
        public const int MaxPerSpot = 8;

        [SerializeField] private string displayName;
        [Tooltip("Shown beside it in menus. Optional.")]
        [SerializeField] private Sprite icon;
        [SerializeField] private int perCrate = 8;
        [SerializeField] private int perSpot = 4;
        [Tooltip("Fins one sells for, until the players set their own price.")]
        [SerializeField] private int defaultPrice = 10;
        [Tooltip("Fins a full crate costs to order.")]
        [SerializeField] private int cratePrice = 40;
        [SerializeField] private Color colour = Color.white;
        [Tooltip("One item, standing on its pivot, at most 0.2 m wide and deep. Filled in if empty.")]
        [SerializeField] private GameObject visual;

        public string DisplayName => displayName;
        public Sprite Icon => icon;
        public int PerCrate => perCrate;
        public int PerSpot => perSpot;
        public int DefaultPrice => Money.FromFins(defaultPrice);
        public string PriceKey => name;
        /// Cents a full crate costs.
        public int CratePrice => Money.FromFins(cratePrice);
        public Color Colour => colour;
        public GameObject Visual => visual;

        private void OnValidate()
        {
            if (defaultPrice < 0 || cratePrice < 0)
            {
                Debug.LogError($"{name}: the price cannot be negative.", this);
            }

            if (string.IsNullOrWhiteSpace(displayName) || perCrate <= 0 || perSpot <= 0 || perSpot > MaxPerSpot)
            {
                Debug.LogError($"{name}: needs a name, a positive crate size and 1 to {MaxPerSpot} per spot.", this);
            }
        }
    }
}
