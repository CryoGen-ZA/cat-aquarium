using CatQuarium.Shop.Building;
using UnityEngine;

namespace CatQuarium.Aquatics.Tanks
{
    /// A tank size.
    [CreateAssetMenu(menuName = "Cat-Quarium/Tank", fileName = "Tank")]
    public class TankSO : PlaceableSO
    {
        [SerializeField] private int space = 14;

        public int Space => space;
        public override bool GoesInShelfSlot => true;
        /// Whether customers can buy the fish in it.
        public virtual bool ForSale => true;

        protected override void OnValidate()
        {
            base.OnValidate();
            if (space <= 0)
            {
                Debug.LogError($"{name}: a tank needs room for fish.", this);
            }
        }
    }
}
