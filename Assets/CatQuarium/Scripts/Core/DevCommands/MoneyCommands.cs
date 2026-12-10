using CatQuarium.Core.DevConsole;
using CatQuarium.Shop.Economy;
using UnityEngine;

namespace CatQuarium.Core.DevCommands
{
    /// Developer console commands for the business's money.
    internal static class MoneyCommands
    {
        [ConsoleCommand("Add Fins", "Adds Fins to the business, or takes them with a negative number. Host only.")]
        private static string AddFins(int amount)
        {
            HostOnly.Require();
            BusinessAccount account = Object.FindAnyObjectByType<BusinessAccount>();
            if (account == null || !account.IsSpawned)
            {
                throw new CommandException("The business is not open yet.");
            }

            account.Add(Money.FromFins(amount));
            return $"The business has {Money.Format(account.Balance)}.";
        }
    }
}
