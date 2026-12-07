using System.Collections.Generic;
using FishNet.Object.Synchronizing;

namespace CatQuarium.Fishing
{
    /// A caught fish as sent over the network: assets are referred to by their position in the fish list.
    public struct FishRecord
    {
        public int Species;
        public float LengthCm;

        public static FishRecord From(FishCatch fishCatch, FishingSO config)
        {
            return new FishRecord { Species = config.IndexOf(fishCatch.Species), LengthCm = fishCatch.LengthCm };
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
            return new FishCatch(config.Fish[Species], LengthCm);
        }

        /// Guards requests by position: the list may have changed since the player saw it.
        public bool Matches(FishRecord other)
        {
            return Species == other.Species && LengthCm == other.LengthCm;
        }
    }
}
