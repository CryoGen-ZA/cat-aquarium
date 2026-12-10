using CatQuarium.Core.DevConsole;
using CatQuarium.Shop.Reputation;
using UnityEngine;

namespace CatQuarium.Core.DevCommands
{
    /// Developer console commands for the shop's reputation.
    internal static class ReputationCommands
    {
        [ConsoleCommand("Set Reputation", "Sets the shop's reputation, from 0 to 100. Host only.")]
        private static string SetReputation(int value)
        {
            HostOnly.Require();
            ShopReputation reputation = Object.FindAnyObjectByType<ShopReputation>();
            if (reputation == null || !reputation.IsSpawned)
            {
                throw new CommandException("The shop is not open yet.");
            }

            reputation.Restore(value);
            return $"Reputation is {reputation.Value:0}, {reputation.Stars:0.0} stars.";
        }
    }
}
