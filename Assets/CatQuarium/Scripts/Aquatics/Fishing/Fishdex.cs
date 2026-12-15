using System;
using System.Collections.Generic;
using CatQuarium.Shop.Upgrades;
using UnityEngine;

namespace CatQuarium.Aquatics.Fishing
{
    /// What one player knows of a species they have caught.
    public readonly struct FishdexEntry
    {
        public readonly int Caught;
        /// The highest quality any of them was worth when caught.
        public readonly float Best;
        /// Whether one of them had the rare colour.
        public readonly bool Rare;

        public FishdexEntry(int caught, float best, bool rare)
        {
            Caught = caught;
            Best = best;
            Rare = rare;
        }
    }

    /// A Fishdex entry as sent over the network, with the species by its position in the fish list.
    public struct FishdexRecord
    {
        public int Species;
        public int Caught;
        public float Best;
        public bool Rare;

        public FishdexEntry ToEntry()
        {
            return new FishdexEntry(Caught, Best, Rare);
        }
    }

    /// Every species one player has caught on the line. The host keeps it.
    public class Fishdex
    {
        private readonly Dictionary<FishSO, FishdexEntry> _entries = new Dictionary<FishSO, FishdexEntry>();

        /// Raised after an entry changes.
        public event Action Changed;

        public IReadOnlyDictionary<FishSO, FishdexEntry> Entries => _entries;

        public void Record(FishCatch fishCatch)
        {
            Add(fishCatch.Species, new FishdexEntry(1, fishCatch.Multiplier, fishCatch.Mutated));
        }

        /// Counts a species as caught once, unless it already is.
        public void Unlock(FishSO species)
        {
            if (!_entries.ContainsKey(species))
            {
                Add(species, new FishdexEntry(1, 1f, false));
            }
        }

        /// Forgets a species.
        public void Remove(FishSO species)
        {
            if (_entries.Remove(species))
            {
                Changed?.Invoke();
            }
        }

        /// Adds what is known from elsewhere to what is already here.
        public void Add(FishSO species, FishdexEntry entry)
        {
            if (species == null || entry.Caught <= 0) return;

            _entries.TryGetValue(species, out FishdexEntry known);
            _entries[species] = new FishdexEntry(known.Caught + entry.Caught, Mathf.Max(known.Best, entry.Best),
                known.Rare || entry.Rare);
            Changed?.Invoke();
        }

        /// <summary>
        /// Which rod takes a species, in the names of the rod upgrades.
        /// </summary>
        /// <param name="maxRodLevel">The best rod upgrade level that can catch it, or -1 for no limit.</param>
        public static string RodNeeded(FishRarity rarity, int maxRodLevel, IReadOnlyList<UpgradeTier> rodTiers)
        {
            if (maxRodLevel >= 0)
            {
                return maxRodLevel == 0 ? "The basic rod only" : $"No better than {rodTiers[maxRodLevel - 1].Name}";
            }

            return rarity == FishRarity.Common ? "Any rod" : $"{rodTiers[(int)rarity - 1].Name} or better";
        }
    }
}
