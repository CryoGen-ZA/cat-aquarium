using UnityEngine;

namespace CatQuarium.Shop.Economy
{
    /// The business's money: Fins.
    [CreateAssetMenu(menuName = "Cat-Quarium/Economy", fileName = "Economy")]
    public class EconomySO : ScriptableObject
    {
        [Tooltip("Fins a new business starts with.")]
        [SerializeField] private int startingFins = 500;
        [Tooltip("The most an item can be priced at, in Fins.")]
        [SerializeField] private int maxPrice = 9999;
        [Tooltip("Shown beside the balance. Filled in if empty.")]
        [SerializeField] private Sprite finIcon;

        [Header("Running costs")]
        [Tooltip("Fins of rent a shop with no upgrades pays each day.")]
        [SerializeField] private int baseRent = 20;
        [Tooltip("How many hours of electricity and water a day is billed as, spread over the day's clock.")]
        [SerializeField] private int billedHoursPerDay = 12;

        /// In cents.
        public int StartingBalance => Money.FromFins(startingFins);
        /// In cents.
        public int MaxPrice => Money.FromFins(maxPrice);
        public Sprite FinIcon => finIcon;
        public int BilledHoursPerDay => billedHoursPerDay;

        /// What the shop costs before anything is added to it.
        public RunningCosts BaseRunningCosts => new RunningCosts(baseRent, 0f, 0f);

        private void OnValidate()
        {
            if (startingFins < 0)
            {
                Debug.LogError($"{name}: a business cannot start in debt.", this);
            }

            if (maxPrice <= 0)
            {
                Debug.LogError($"{name}: the highest price must be above nothing.", this);
            }

            if (baseRent < 0 || billedHoursPerDay <= 0)
            {
                Debug.LogError($"{name}: rent cannot be negative, and a day needs hours to bill.", this);
            }
        }
    }
}
