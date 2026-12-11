using UnityEngine;

namespace CatQuarium.Aquatics.Tanks
{
    /// A tank fixed in the breeding room. Its fish are kept to breed, not sold.
    [CreateAssetMenu(menuName = "Cat-Quarium/Breeding Tank", fileName = "BreedingTank")]
    public class BreedingTankSO : TankSO
    {
        public override bool GoesInShelfSlot => false;
        public override bool ForSale => false;
    }
}
