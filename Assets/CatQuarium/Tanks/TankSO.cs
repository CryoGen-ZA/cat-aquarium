using CatQuarium.Building;
using UnityEngine;

namespace CatQuarium.Tanks
{
    /// A tank size.
    [CreateAssetMenu(menuName = "Cat-Quarium/Tank", fileName = "Tank")]
    public class TankSO : PlaceableSO
    {
        [SerializeField] private float maxFishLengthCm = 9f;
        [SerializeField] private int space = 14;

        public float MaxFishLengthCm => maxFishLengthCm;
        public int Space => space;
        public override bool GoesInShelfSlot => true;

        protected override void OnValidate()
        {
            base.OnValidate();
            if (maxFishLengthCm <= 0f || space <= 0)
            {
                Debug.LogError($"{name}: a tank needs room for fish.", this);
            }
        }
    }
}
