using System;
using UnityEngine;

namespace CatQuarium.Shop.Economy
{
    /// What something adds to the shop's bills while the shop has it.
    [Serializable]
    public struct RunningCosts
    {
        [Tooltip("Fins of rent each day.")]
        [SerializeField] private int rentPerDay;
        [Tooltip("Fins of electricity each hour. Leave at 0 for anything unpowered.")]
        [SerializeField] private float electricityPerHour;
        [Tooltip("Fins of water each hour. Leave at 0 for anything that holds no water.")]
        [SerializeField] private float waterPerHour;

        public RunningCosts(int rentPerDay, float electricityPerHour, float waterPerHour)
        {
            this.rentPerDay = rentPerDay;
            this.electricityPerHour = electricityPerHour;
            this.waterPerHour = waterPerHour;
        }

        /// Cents of rent each day.
        public int Rent => Money.FromFins(rentPerDay);

        /// Cents of electricity each hour.
        public int Electricity => Money.Round(electricityPerHour * (double)Money.PerFin);

        /// Cents of water each hour.
        public int Water => Money.Round(waterPerHour * (double)Money.PerFin);

        /// Cents of electricity and water each hour.
        public int PerHour => Electricity + Water;

        public bool IsFree => rentPerDay == 0 && PerHour == 0;
        public bool IsNegative => rentPerDay < 0 || electricityPerHour < 0f || waterPerHour < 0f;

        /// Cents over a whole day of <paramref name="hours"/> billed hours.
        public int PerDay(int hours)
        {
            return Rent + PerHour * hours;
        }

        /// Such as "+0.40/h, 4.80 Fins/day", or an empty string for something free to run.
        public string Describe(int hours)
        {
            if (IsFree) return string.Empty;

            string day = $"{Money.Format(PerDay(hours))}/day";
            return PerHour == 0 ? $"+{day}" : $"+{Money.Number(PerHour)}/h, {day}";
        }
    }
}
