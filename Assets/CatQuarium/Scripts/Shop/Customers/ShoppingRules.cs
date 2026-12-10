using System;
using System.Collections.Generic;
using CatQuarium.Shop.Economy;

namespace CatQuarium.Shop.Customers
{
    /// A customer's decisions, apart from the walking about.
    public static class ShoppingRules
    {
        private static readonly int[] RoundUps = { 5, 10, 20, 50, 100, 200, 500 };

        /// <summary>
        /// The chance of buying at a price: certain up to the default, falling evenly to none at
        /// <paramref name="refusalFactor"/> times the default.
        /// </summary>
        public static float BuyChance(int price, int defaultPrice, float refusalFactor)
        {
            if (price <= defaultPrice) return 1f;

            float refusal = defaultPrice * refusalFactor;
            return price >= refusal ? 0f : (refusal - price) / (refusal - defaultPrice);
        }

        /// <summary>
        /// Takes off the list the items other customers are still after: one for each of their wants not yet finished
        /// with. A thing in the shop can only be promised to one customer.
        /// </summary>
        public static void RemoveClaimed(List<Want> wares, IReadOnlyList<Want> claimed)
        {
            foreach (Want claim in claimed)
            {
                if (claim.State != WantState.Pending) continue;

                for (int i = 0; i < wares.Count; i++)
                {
                    if (wares[i].IsFish != claim.IsFish || wares[i].Item != claim.Item) continue;

                    wares.RemoveAt(i);
                    break;
                }
            }
        }

        /// <summary>
        /// Picks wants from what the shop holds, one entry of <paramref name="wares"/> per item on hand, so nothing is
        /// wanted more often than it is there. The picked entries are removed.
        /// </summary>
        public static void ChooseWants(List<Want> wares, int count, Random random, List<Want> wants)
        {
            wants.Clear();
            while (wants.Count < count && wares.Count > 0)
            {
                int index = random.Next(wares.Count);
                wants.Add(wares[index]);
                wares.RemoveAt(index);
            }
        }

        /// <summary>
        /// The cash a customer holds out for a total: now and then the exact sum, otherwise rounded up to what someone
        /// might plausibly have in notes.
        /// </summary>
        public static int Tender(int total, float exactChance, Random random)
        {
            if (total <= 0 || random.NextDouble() < exactChance) return Math.Max(0, total);

            // Nobody hands over a 500 for something small.
            int most = Math.Max(total * 2, 20 * Money.PerFin);
            List<int> offers = new List<int>();
            foreach (int fins in RoundUps)
            {
                int step = fins * Money.PerFin;
                int offer = (total + step - 1) / step * step;
                if (offer > total && offer <= most && !offers.Contains(offer))
                {
                    offers.Add(offer);
                }
            }

            return offers.Count > 0 ? offers[random.Next(offers.Count)] : total;
        }
    }
}
