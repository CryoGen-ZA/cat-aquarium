using CatQuarium.Building;
using UnityEngine;

namespace CatQuarium.Tanks
{
    /// A tank size.
    [CreateAssetMenu(menuName = "Cat-Quarium/Tank", fileName = "Tank")]
    public class TankSO : PlaceableSO
    {
        [SerializeField] private int space = 14;

        public int Space => space;
        public override bool GoesInShelfSlot => true;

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
