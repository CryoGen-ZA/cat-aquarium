using UnityEngine;

namespace CatQuarium.Economy
{
    /// The business's money: Fins.
    [CreateAssetMenu(menuName = "Cat-Quarium/Economy", fileName = "Economy")]
    public class EconomySO : ScriptableObject
    {
        [Tooltip("Fins a new business starts with.")]
        [SerializeField] private int startingFins = 500;
        [Tooltip("The most an item can be priced at.")]
        [SerializeField] private int maxPrice = 9999;
        [Tooltip("Shown beside the balance. Filled in if empty.")]
        [SerializeField] private Sprite finIcon;

        public int StartingFins => startingFins;
        public int MaxPrice => maxPrice;
        public Sprite FinIcon => finIcon;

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
        }
    }
}
