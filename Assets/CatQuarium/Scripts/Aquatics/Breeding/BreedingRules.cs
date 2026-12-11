using System;
using System.Collections.Generic;
using CatQuarium.Aquatics.Fishing;
using CatQuarium.Aquatics.Tanks;
using UnityEngine;

namespace CatQuarium.Aquatics.Breeding
{
    /// Why a tank's fish will not breed.
    public enum BreedingRefusal
    {
        None,
        NeedsPair,
        DifferentSpecies,
        NoRoom
    }

    /// Which fish breed, and what their young are like.
    public static class BreedingRules
    {
        /// Only a tank holding exactly two fish of one species, with room for another, breeds.
        public static BreedingRefusal Check(TankSO tank, IReadOnlyList<FishCatch> contents)
        {
            if (contents.Count != 2) return BreedingRefusal.NeedsPair;
            if (contents[0].Species != contents[1].Species) return BreedingRefusal.DifferentSpecies;

            return TankRules.Check(tank, contents, contents[0]) == TankRefusal.None
                ? BreedingRefusal.None
                : BreedingRefusal.NoRoom;
        }

        /// <summary>
        /// The young the tank's pair have in a night, no more than the tank has room for.
        /// </summary>
        /// <param name="tank">The tank they are in.</param>
        /// <param name="contents">Its fish.</param>
        /// <param name="config">Breeding tuning.</param>
        /// <param name="caughtMutationChance">Chance of a rare colour when neither parent has one.</param>
        /// <param name="random">Gives values from 0 to 1.</param>
        /// <returns>Empty if the tank's fish will not breed.</returns>
        public static List<FishCatch> Offspring(TankSO tank, IReadOnlyList<FishCatch> contents, BreedingSO config,
            float caughtMutationChance, Func<float> random)
        {
            List<FishCatch> young = new List<FishCatch>();
            if (Check(tank, contents) != BreedingRefusal.None) return young;

            FishCatch first = contents[0];
            FishCatch second = contents[1];
            int sizes = config.MaxBrood - config.MinBrood + 1;
            int brood = Mathf.Min(config.MaxBrood, config.MinBrood + (int)(random() * sizes));
            int room = (tank.Space - TankRules.UsedSpace(contents)) / first.Species.TankSpace;
            float quality = (first.BaseQuality + second.BaseQuality) * 0.5f;
            float rare = MutationChance(first, second, config, caughtMutationChance);

            for (int i = 0; i < brood && i < room; i++)
            {
                float swing = (random() * 2f - 1f) * config.QualitySwing;
                young.Add(new FishCatch(first.Species, quality + swing, random() < rare));
            }

            return young;
        }

        private static float MutationChance(FishCatch first, FishCatch second, BreedingSO config, float caught)
        {
            if (first.Mutated && second.Mutated) return config.TwoRareParentsChance;

            return first.Mutated || second.Mutated ? config.OneRareParentChance : caught;
        }
    }
}
