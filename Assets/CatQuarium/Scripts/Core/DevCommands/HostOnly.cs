using CatQuarium.Core.DevConsole;
using FishNet;

namespace CatQuarium.Core.DevCommands
{
    /// For commands that change the shared game, which only the host may.
    internal static class HostOnly
    {
        internal static void Require()
        {
            if (InstanceFinder.IsServerStarted) return;

            throw new CommandException(InstanceFinder.IsClientStarted
                ? "Only the host can run this command."
                : "Start a host first.");
        }
    }
}
