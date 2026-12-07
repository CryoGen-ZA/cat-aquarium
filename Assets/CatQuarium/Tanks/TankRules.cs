using System.Collections.Generic;
using CatQuarium.Fishing;

namespace CatQuarium.Tanks
{
    /// Why a fish cannot go into a tank.
    public enum TankRefusal
    {
        None,
        TooLong,
        NoSpace,
        WrongWater
    }

    /// What may live in a tank.
    public static class TankRules
    {
        public static int UsedSpace(IReadOnlyList<FishCatch> contents)
        {
            int used = 0;
            for (int i = 0; i < contents.Count; i++)
            {
                used += contents[i].Species.TankSpace;
            }

            return used;
        }

        /// Checks a fish against a tank holding <paramref name="contents"/>. An empty tank takes either water.
        public static TankRefusal Check(TankSO tank, IReadOnlyList<FishCatch> contents, FishCatch fishCatch)
        {
            if (fishCatch.LengthCm > tank.MaxFishLengthCm) return TankRefusal.TooLong;

            FishSO species = fishCatch.Species;
            if (contents.Count > 0 && contents[0].Species.IsSaltwater != species.IsSaltwater)
            {
                return TankRefusal.WrongWater;
            }

            return UsedSpace(contents) + species.TankSpace > tank.Space ? TankRefusal.NoSpace : TankRefusal.None;
        }
    }
}
