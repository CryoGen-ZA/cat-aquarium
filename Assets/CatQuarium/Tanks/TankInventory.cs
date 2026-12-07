using CatQuarium.Fishing;
using CatQuarium.Items;

namespace CatQuarium.Tanks
{
    /// A tank's fish, limited by the tank rules rather than by a count.
    public class TankInventory : Inventory<FishCatch>
    {
        private readonly TankSO _tank;

        public TankInventory(TankSO tank) : base(int.MaxValue)
        {
            _tank = tank;
        }

        public override bool CanAdd(FishCatch fishCatch)
        {
            return TankRules.Check(_tank, Items, fishCatch) == TankRefusal.None;
        }
    }
}
