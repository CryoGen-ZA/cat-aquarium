using CatQuarium.Core.DevConsole;
using CatQuarium.Shop.Upgrades;
using UnityEngine;

namespace CatQuarium.Core.DevCommands
{
    /// Developer console commands for upgrades.
    internal static class UpgradeCommands
    {
        [ConsoleCommand("Set Upgrade",
            "Sets an upgrade level without paying: the shop's, or the host's own for a personal one. Host only.")]
        private static string SetUpgrade(UpgradeKind kind, int level)
        {
            HostOnly.Require();
            UpgradeHolder holder = BusinessUpgrades.Instance;
            if (holder == null || !holder.IsSpawned)
            {
                throw new CommandException("The business is not open yet.");
            }

            if (holder.Catalog.Find(kind).Scope == UpgradeScope.Personal)
            {
                holder = null;
                foreach (PlayerUpgrades player in Object.FindObjectsByType<PlayerUpgrades>())
                {
                    if (player.IsOwner)
                    {
                        holder = player;
                    }
                }

                if (holder == null)
                {
                    throw new CommandException("You have no player yet.");
                }
            }

            holder.SetLevel(kind, level);
            return $"{kind} is now level {holder.Level(kind)}.";
        }
    }
}
