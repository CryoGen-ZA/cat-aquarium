using System;
using System.Collections.Generic;
using System.Globalization;

namespace CatQuarium.Shop.Economy
{
    /// <summary>
    /// Sums of money. Every amount is a whole number of cents, so totals and change come out exact.
    /// </summary>
    public static class Money
    {
        public const int PerFin = 100;
        /// The smallest coin, so every price and sum is a multiple of it.
        public const int Smallest = 5;

        private static readonly int[] Faces =
            { 50000, 20000, 10000, 5000, 2000, 1000, 500, 200, 100, 50, 20, 10, 5 };

        /// The notes and coins, in cents, largest first.
        public static IReadOnlyList<int> Denominations => Faces;

        /// Where a note or coin comes in <see cref="Denominations"/>, or -1 if there is no such one.
        public static int IndexOf(int face)
        {
            return Array.IndexOf(Faces, face);
        }

        /// Cents in a whole number of Fins, as written in the config assets.
        public static int FromFins(int fins)
        {
            return (int)Math.Clamp((long)fins * PerFin, int.MinValue, int.MaxValue);
        }

        /// The nearest sum that can be paid in coins.
        public static int Round(double cents)
        {
            return (int)Math.Round(cents / Smallest, MidpointRounding.AwayFromZero) * Smallest;
        }

        /// An amount with its currency, such as "12.35 Fins".
        public static string Format(int cents)
        {
            return $"{Number(cents)} Fins";
        }

        /// An amount alone, such as "12.35".
        public static string Number(int cents)
        {
            return (cents / (decimal)PerFin).ToString("N2", CultureInfo.InvariantCulture);
        }

        /// What is written on a note or coin, such as "500" or "0.50".
        public static string Face(int cents)
        {
            return cents >= PerFin ? (cents / PerFin).ToString(CultureInfo.InvariantCulture) : Number(cents);
        }

        /// Fills <paramref name="into"/> with the fewest notes and coins that make an amount, largest first.
        public static void Split(int cents, List<int> into)
        {
            into.Clear();
            foreach (int face in Faces)
            {
                while (cents >= face)
                {
                    into.Add(face);
                    cents -= face;
                }
            }
        }
    }
}
