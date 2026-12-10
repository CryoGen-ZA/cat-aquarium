using CatQuarium.Shop.Customers;
using CatQuarium.Core.DevConsole;
using UnityEngine;

namespace CatQuarium.Core.DevCommands
{
    internal static class CustomerCommands
    {
        [ConsoleCommand("Spawn Customer", "Sends a customer to the shop now. Host only.")]
        private static string SpawnCustomer()
        {
            HostOnly.Require();
            CustomerSpawner spawner = Object.FindAnyObjectByType<CustomerSpawner>();
            if (spawner == null || spawner.Spawn() == null)
            {
                throw new CommandException("There is nowhere to send a customer from.");
            }

            return "A customer is on the way. It will only come in if the shop is open.";
        }
    }
}
