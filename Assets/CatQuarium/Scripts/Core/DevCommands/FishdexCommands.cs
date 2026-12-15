using System;
using System.Linq;
using CatQuarium.Aquatics.Fishing;
using CatQuarium.Core.DevConsole;
using Object = UnityEngine.Object;

namespace CatQuarium.Core.DevCommands
{
    /// Developer console commands for the Fishdex.
    internal static class FishdexCommands
    {
        [ConsoleCommand("Set Fishdex",
            "Unlocks or locks a fish, or all of them, in the host's own Fishdex. Host only.")]
        private static string SetFishdex(string fish, bool unlocked = true)
        {
            HostOnly.Require();
            PlayerFishBucket bucket = Object.FindObjectsByType<PlayerFishBucket>().FirstOrDefault(each => each.IsOwner);
            if (bucket == null)
            {
                throw new CommandException("You have no player yet.");
            }

            FishSO[] chosen = bucket.Config.Fish
                .Where(species => IsNamed(fish, "all") || IsNamed(fish, species.name))
                .ToArray();
            if (chosen.Length == 0)
            {
                string names = string.Join(", ", bucket.Config.Fish.Select(species => species.name));
                throw new CommandException($"No fish is called '{fish}'. Use all, or one of: {names}.");
            }

            foreach (FishSO species in chosen)
            {
                bucket.SetDiscovered(species, unlocked);
            }

            string what = chosen.Length == 1 ? chosen[0].DisplayName : $"{chosen.Length} fish";
            return $"{(unlocked ? "Unlocked" : "Locked")} {what} in your Fishdex.";
        }

        private static bool IsNamed(string typed, string name)
        {
            return string.Equals(typed, name, StringComparison.OrdinalIgnoreCase);
        }
    }
}
