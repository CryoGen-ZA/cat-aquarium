using System.Collections.Generic;
using CatQuarium.Aquatics.Fishing;
using UnityEngine;

namespace CatQuarium.Environment.Npc
{
    /// <summary>
    /// The rules for a fish request: which fish may be asked for, how long a request lasts and what it pays. Pure, so
    /// that it can be tested.
    /// </summary>
    public static class FishRequestRules
    {
        /// <summary>
        /// Picks a fish to ask for. Only a fish with a rod limit is asked for, and only one the weakest rod among the
        /// players can still catch, so the request can always be filled.
        /// </summary>
        /// <param name="fish">Every species.</param>
        /// <param name="weakestRod">The lowest rod upgrade level any player has.</param>
        /// <param name="roll">Random value from 0 to 1.</param>
        /// <returns>A species, or null if there is none.</returns>
        public static FishSO Pick(IReadOnlyList<FishSO> fish, int weakestRod, float roll)
        {
            int count = 0;
            foreach (FishSO species in fish)
            {
                if (Qualifies(species, weakestRod))
                {
                    count++;
                }
            }

            if (count == 0) return null;

            int choice = Mathf.Min(count - 1, Mathf.FloorToInt(Mathf.Clamp01(roll) * count));
            foreach (FishSO species in fish)
            {
                if (Qualifies(species, weakestRod) && choice-- == 0) return species;
            }

            return null;
        }

        private static bool Qualifies(FishSO species, int weakestRod)
        {
            return species != null && species.HasRodLimit && weakestRod <= species.MaxRodLevel;
        }

        /// <summary>
        /// Whether the collector drops by with a new request at a check: only when one is due (none is open), the shop is
        /// open and they are not already about.
        /// </summary>
        public static bool ShouldVisit(float chance, float roll, bool alreadyHere, bool shopOpen, bool offerDue)
        {
            return !alreadyHere && shopOpen && offerDue && roll < chance;
        }

        /// Whether the collector comes back for an accepted request: on the day it is due, if not already about.
        public static bool ShouldReturn(bool accepted, int today, int dueDay, bool alreadyHere)
        {
            return accepted && !alreadyHere && today == dueDay;
        }

        /// What a request pays, in cents, for a fish worth this much.
        public static int Reward(int saleValue, float multiplier)
        {
            return Mathf.RoundToInt(saleValue * multiplier);
        }

        /// The last day a request given on a day can be filled.
        public static int DueDay(int offeredOn, int deadlineDays)
        {
            return offeredOn + deadlineDays;
        }

        /// Whether a request due on a day can still be filled on another. The due day itself counts.
        public static bool IsOpen(int today, int dueDay)
        {
            return today <= dueDay;
        }

        /// Days left after today: 0 means today is the last.
        public static int DaysLeft(int today, int dueDay)
        {
            return Mathf.Max(0, dueDay - today);
        }

        /// The first day a new request may be asked, after one ended on a day.
        public static int NextOffer(int endedOn, int cooldownDays)
        {
            return endedOn + 1 + cooldownDays;
        }
    }
}
