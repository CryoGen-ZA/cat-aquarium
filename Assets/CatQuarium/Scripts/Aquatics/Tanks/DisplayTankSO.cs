using UnityEngine;

namespace CatQuarium.Aquatics.Tanks
{
    /// A tank on its own stand that players aquascape. Its fish are theirs to keep.
    [CreateAssetMenu(menuName = "Cat-Quarium/Display Tank", fileName = "DisplayTank")]
    public class DisplayTankSO : TankSO
    {
        public override bool GoesInShelfSlot => false;
        public override bool ForSale => false;
    }
}
