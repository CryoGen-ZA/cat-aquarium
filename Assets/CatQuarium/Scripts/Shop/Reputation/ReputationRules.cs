using System;
using System.Collections.Generic;
using CatQuarium.Shop.Cleaning;
using UnityEngine;

namespace CatQuarium.Shop.Reputation
{
    /// The sums behind reputation and decoration, apart from the shop they are about.
    public static class ReputationRules
    {
        /// <summary>
        /// What a customer thought of the service, from 0 to 100.
        /// </summary>
        /// <param name="config">The ratings.</param>
        /// <param name="paid">Whether they bought something.</param>
        /// <param name="got">How many of the things wanted they got.</param>
        /// <param name="wanted">How many things they wanted.</param>
        /// <param name="lostPatience">Whether they were kept waiting too long.</param>
        /// <param name="shortChanged">Whether they were handed too little change.</param>
        public static float Rate(ReputationSO config, bool paid, int got, int wanted, bool lostPatience,
            bool shortChanged)
        {
            float rating;
            if (!paid)
            {
                rating = lostPatience ? config.RanOutOfPatience : config.LeftEmptyHanded;
            }
            else
            {
                float share = wanted > 0 ? Mathf.Clamp01((float)got / wanted) : 1f;
                rating = Mathf.Lerp(config.ServedBarely, config.ServedInFull, share);
            }

            return Mathf.Max(0f, shortChanged ? rating - config.ShortChangePenalty : rating);
        }

        /// <summary>
        /// What is left of a rating given the state the store is in, from 0 to 1.
        /// </summary>
        /// <param name="config">How much dirt matters.</param>
        /// <param name="floor">How dirty the floor is.</param>
        /// <param name="dirtyTankShare">The share of tanks of fish for sale that are dirty.</param>
        public static float Upkeep(ReputationSO config, DirtLevel floor, float dirtyTankShare)
        {
            float left = floor == DirtLevel.Filthy ? config.FilthyFloor
                : floor == DirtLevel.Dirty ? config.DirtyFloor : 1f;
            return left * Mathf.Lerp(1f, config.DirtyTanks, dirtyTankShare);
        }

        /// A reputation after one more visit.
        public static float After(float reputation, float rating, float pull)
        {
            return Mathf.Clamp(Mathf.Lerp(reputation, rating, pull), 0f, 100f);
        }

        /// A multiplier at a reputation, given its values at 0, 50 and 100.
        public static float At(Vector3 values, float reputation)
        {
            return reputation < 50f
                ? Mathf.Lerp(values.x, values.y, reputation / 50f)
                : Mathf.Lerp(values.y, values.z, (reputation - 50f) / 50f);
        }

        /// <summary>
        /// A number of wants scaled by a multiplier. A fraction left over is the chance of one more, so that small
        /// bonuses still tell over many customers.
        /// </summary>
        /// <param name="count">The wants before scaling.</param>
        /// <param name="multiplier">How much to scale by.</param>
        /// <param name="roll">A random number from 0 up to 1.</param>
        /// <param name="most">The most allowed.</param>
        public static int ScaleWants(int count, float multiplier, double roll, int most)
        {
            float scaled = count * multiplier;
            int whole = Mathf.FloorToInt(scaled);
            if (roll < scaled - whole)
            {
                whole++;
            }

            return Mathf.Clamp(whole, 1, most);
        }

        /// The percentage some copies of one decoration add, each worth less than the one before.
        public static float Repeated(float each, int count, float repeatWorth)
        {
            float total = 0f;
            float worth = each;
            for (int i = 0; i < count; i++)
            {
                total += worth;
                worth *= repeatWorth;
            }

            return total;
        }

        /// <summary>
        /// The percentage one display tank adds: some for being there, and more the better it is done up, as long as it
        /// is kept clean.
        /// </summary>
        public static float DisplayTank(ReputationSO config, int plants, int hardscape, bool painted, int fish,
            bool dirty)
        {
            if (dirty) return config.DisplayTank;

            // Four things to do, each worth the same.
            float done = (Share(plants, config.PlantsWanted) + Share(hardscape, config.HardscapeWanted)
                + (painted ? 1f : 0f) + Share(fish, config.FishWanted)) / 4f;
            return config.DisplayTank + config.DisplayTankDoneUp * done;
        }

        /// The percentage several display tanks add together: the best in full, the others in part. Sorts the list.
        public static float DisplayTanks(List<float> each, float furtherWorth)
        {
            each.Sort((a, b) => b.CompareTo(a));
            float total = 0f;
            for (int i = 0; i < each.Count; i++)
            {
                total += i == 0 ? each[i] : each[i] * furtherWorth;
            }

            return total;
        }

        private static float Share(int have, int wanted)
        {
            return Math.Min(1f, (float)have / wanted);
        }
    }
}
