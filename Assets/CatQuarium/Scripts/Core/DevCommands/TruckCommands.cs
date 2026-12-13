using CatQuarium.Core.DevConsole;
using CatQuarium.Shop.Stock;
using UnityEngine;

namespace CatQuarium.Core.DevCommands
{
    /// Developer console commands for the delivery truck.
    internal static class TruckCommands
    {
        [ConsoleCommand("Call Truck", "Sends the truck now with the orders waiting for it. Host only.")]
        private static string CallTruck()
        {
            StockDelivery delivery = Find();
            return delivery.DispatchNow() ? "The truck is on its way." : "There is nothing ordered, or a truck is already out.";
        }

        [ConsoleCommand("Send Truck", "Takes the truck away at once, leaving its crates where they are. Host only.")]
        private static string SendTruck()
        {
            Find().SendAway();
            return "The truck has gone.";
        }

        private static StockDelivery Find()
        {
            HostOnly.Require();
            StockDelivery delivery = Object.FindAnyObjectByType<StockDelivery>();
            if (delivery == null || !delivery.IsSpawned)
            {
                throw new CommandException("The business is not open yet.");
            }

            return delivery;
        }
    }
}
