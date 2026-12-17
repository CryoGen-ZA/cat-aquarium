using CatQuarium.Core.DevConsole;
using CatQuarium.Environment.Day;
using FishNet;
using FishNet.Managing.Server;
using FishNet.Transporting;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace CatQuarium.Core.DevCommands
{
    /// Developer console commands that change how time passes.
    internal static partial class TimeCommands
    {
        // Past this, Unity's maximum frame step holds the real speed back at ordinary frame rates.
        private const float MaxScale = 20f;

        [AutoStaticsCleanup]
        private static ServerManager _watched;

        [ConsoleCommand("Time Scale", "Speeds up or slows down the game (0 to 20, 1 is normal). Host only.")]
        private static string TimeScale(float? scale = null)
        {
            if (scale == null) return $"Time scale is {Time.timeScale}.";

            HostOnly.Require();

            // Written this way round so that "NaN" is refused too.
            if (!(scale >= 0f && scale <= MaxScale))
            {
                throw new CommandException($"The scale must be from 0 to {MaxScale}.");
            }

            Watch(InstanceFinder.ServerManager);
            Time.timeScale = scale.Value;
            return $"Time scale set to {Time.timeScale}.";
        }

        [ConsoleCommand("Time Of Day", "Jumps to a point in the day, from 0 (sunrise) to 1 (end of night). Host only.")]
        private static string TimeOfDay(float progress)
        {
            HostOnly.Require();

            // Written this way round so that "NaN" is refused too.
            if (!(progress >= 0f && progress <= 1f))
            {
                throw new CommandException("The time of day must be from 0 to 1.");
            }

            DayCycle cycle = Object.FindAnyObjectByType<DayCycle>();
            if (cycle == null)
            {
                throw new CommandException("The day has not started.");
            }

            cycle.Restore(cycle.Clock.day, cycle.Config.CreateTimeline().ElapsedAt(progress));
            return $"It is now {progress} of the way through the day.";
        }

        // The Editor keeps the scale after a Play session ends.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            Time.timeScale = 1f;
        }

        private static void Watch(ServerManager server)
        {
            if (server == _watched) return;

            _watched = server;
            server.OnServerConnectionState += OnServerState;
        }

        private static void OnServerState(ServerConnectionStateArgs args)
        {
            if (args.ConnectionState == LocalConnectionState.Stopped)
            {
                Time.timeScale = 1f;
            }
        }
    }
}
