using CatQuarium.Core.DevConsole;
using CatQuarium.Environment.Npc;
using UnityEngine;

namespace CatQuarium.Core.DevCommands
{
    /// Developer console commands for the fish collector.
    internal static class CollectorCommands
    {
        [ConsoleCommand("Call Collector", "Sends the fish collector to the shop now. Host only.")]
        private static string CallCollector()
        {
            HostOnly.Require();
            CollectorSpawner spawner = Object.FindAnyObjectByType<CollectorSpawner>();
            if (spawner == null || !spawner.IsSpawned)
            {
                throw new CommandException("The business is not open yet.");
            }

            return spawner.Spawn() ? "The collector is on their way." : "The collector is already here.";
        }
    }
}
