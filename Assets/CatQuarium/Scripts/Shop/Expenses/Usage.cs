using CatQuarium.Shop.Economy;

namespace CatQuarium.Shop.Expenses
{
    /// Electricity and water used so far in a day, in cents. Fractions are kept until the bill is paid.
    public struct Usage
    {
        public double Electricity { get; private set; }
        public double Water { get; private set; }

        public Usage(double electricity, double water)
        {
            Electricity = electricity;
            Water = water;
        }

        /// Adds what running at a rate for some hours uses.
        public void Add(Charges rate, double hours)
        {
            Electricity += rate.Electricity * hours;
            Water += rate.Water * hours;
        }

        /// The cents due for this usage and a day's rent.
        public int Bill(int rent)
        {
            return rent + Money.Round(Electricity + Water);
        }
    }
}
