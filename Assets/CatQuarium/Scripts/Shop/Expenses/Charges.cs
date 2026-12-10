using CatQuarium.Shop.Economy;
using CatQuarium.Shop.Upgrades;

namespace CatQuarium.Shop.Expenses
{
    /// The running costs of several things added together, in cents.
    public struct Charges
    {
        /// Each day.
        public int Rent { get; private set; }

        /// Each hour.
        public int Electricity { get; private set; }

        /// Each hour.
        public int Water { get; private set; }

        /// Electricity and water each hour.
        public int PerHour => Electricity + Water;

        /// Cents over a whole day of <paramref name="hours"/> billed hours.
        public int PerDay(int hours)
        {
            return Rent + PerHour * hours;
        }

        public void Add(RunningCosts costs)
        {
            Rent += costs.Rent;
            Electricity += costs.Electricity;
            Water += costs.Water;
        }

        /// Adds every tier owned of a track.
        public void Add(UpgradeTrack track, int level)
        {
            for (int i = 0; i < level && i < track.Tiers.Count; i++)
            {
                Add(track.Tiers[i].RunningCosts);
            }
        }
    }
}
