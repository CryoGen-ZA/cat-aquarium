using CatQuarium.Aquatics.Fishing;
using CatQuarium.Core.Items;

namespace CatQuarium.Aquatics.Tanks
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

        /// Raises or lowers every fish's condition, announcing it once and only if any fish changed.
        public void ChangeCondition(float change)
        {
            bool changed = false;
            for (int i = 0; i < Count; i++)
            {
                FishCatch next = Items[i].WithConditionChange(change);
                if (next.Condition == Items[i].Condition) continue;

                Replace(i, next);
                changed = true;
            }

            if (changed)
            {
                NotifyChanged();
            }
        }
    }
}
