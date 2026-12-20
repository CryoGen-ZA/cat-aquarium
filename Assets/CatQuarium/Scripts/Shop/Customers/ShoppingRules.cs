using CatQuarium.Aquatics.Fishing;
using System;
using System.Collections.Generic;
using CatQuarium.Shop.Economy;

namespace CatQuarium.Shop.Customers
{
    /// What matters to a customer asking for advice.
    public enum FishPreference : byte
    {
        None,
        Small,
        Large,
        Uncommon,
        Common,
        Marine,
        Freshwater
    }

    /// A customer's decisions, apart from the walking about.
    public static class ShoppingRules
    {
        internal const int TraitCount = 3;
        private static readonly int[] RoundUps = { 5, 10, 20, 50, 100, 200, 500 };

        /// Uses a reserved species so the shop always has at least one answer when the request is made.
        public static FishPreference PreferenceFor(FishSO species, int trait)
        {
            switch (trait)
            {
                case 0: return species.TankSpace <= 2 ? FishPreference.Small : FishPreference.Large;
                case 1: return species.Rarity == FishRarity.Common ? FishPreference.Common : FishPreference.Uncommon;
                default: return species.IsSaltwater ? FishPreference.Marine : FishPreference.Freshwater;
            }
        }

        /// A named request expects an exact match. Advice can be satisfied by another suitable species.
        public static bool Accepts(FishPreference preference, FishSO reserved, FishSO suggested)
        {
            if (preference == FishPreference.None) return reserved == suggested;

            for (int trait = 0; trait < TraitCount; trait++)
            {
                if (PreferenceFor(suggested, trait) == preference) return true;
            }

            return false;
        }

        internal static string Request(FishPreference preference, FishSO species)
        {
            switch (preference)
            {
                case FishPreference.Small: return "A little fish (1 or 2 spaces)?";
                case FishPreference.Large: return "A big fish (3+ spaces)?";
                case FishPreference.Common: return "A common fish for a beginner?";
                case FishPreference.Uncommon: return "Something rare or better?";
                case FishPreference.Marine: return "A saltwater fish?";
                case FishPreference.Freshwater: return "A freshwater fish?";
                default: return species.DisplayName;
            }
        }

        /// One tip each for advice, a clean first scoop and releasing inside the fill band.
        public static int Tip(CustomerSO config, bool advice, bool firstScoop, float fill)
        {
            int count = (advice ? 1 : 0) + (firstScoop ? 1 : 0) + (config.IsPerfect(fill) ? 1 : 0);
            return Money.FromFins(config.TipFins * count);
        }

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
