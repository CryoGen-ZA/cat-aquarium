using System.Collections.Generic;
using FishNet.Object.Synchronizing;
using CatQuarium.Core.Items;

namespace CatQuarium.Aquatics.Fishing
{
    /// A caught fish as sent over the network: assets are referred to by their position in the fish list.
    public struct FishRecord
    {
        public int Species;
        public float BaseQuality;
        public float Condition;
        public float ConditionLost;
        public bool Mutated;

        public static FishRecord From(FishCatch fishCatch, FishingSO config)
        {
            return new FishRecord
            {
                Species = config.IndexOf(fishCatch.Species),
                BaseQuality = fishCatch.BaseQuality,
                Condition = fishCatch.Condition,
                ConditionLost = fishCatch.ConditionLost,
                Mutated = fishCatch.Mutated
            };
        }

        internal bool IsAt(Inventory<FishCatch> store, int index, FishingSO config)
        {
            return index >= 0 && index < store.Count && From(store.Items[index], config).Matches(this);
        }

        internal bool TryTake(Inventory<FishCatch> store, int index, FishingSO config, out FishCatch fish)
        {
            fish = default;
            if (!IsAt(store, index, config)) return false;

            fish = store.Items[index];
            store.RemoveAt(index);
            return true;
        }

        /// Replaces a synced list with the contents of a host-side one.
        public static void Mirror(IReadOnlyList<FishCatch> source, SyncList<FishRecord> target, FishingSO config)
        {
            target.Clear();
            for (int i = 0; i < source.Count; i++)
            {
                target.Add(From(source[i], config));
            }
        }

        public FishCatch ToCatch(FishingSO config)
        {
            return new FishCatch(config.Fish[Species], BaseQuality, Mutated, Condition, ConditionLost);
        }

        /// <summary>
        /// Guards requests by position: the list may have changed since the player saw it.
        /// Condition is left out, as it drifts while a request is on its way.
        /// </summary>
        public bool Matches(FishRecord other)
        {
            return Species == other.Species && BaseQuality == other.BaseQuality && Mutated == other.Mutated;
        }
    }
}
