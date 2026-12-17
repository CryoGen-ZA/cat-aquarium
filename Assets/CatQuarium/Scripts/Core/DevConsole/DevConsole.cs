using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Assemblies;

namespace CatQuarium.Core.DevConsole
{
    /// <summary>
    /// The developer console: runs commands and tracks whether its window is open. Only exists in the editor and
    /// development builds.
    /// </summary>
    /// <remarks>Static state per client process, reset on every play session. Nothing is networked.</remarks>
    [AutoStaticsCleanup]
    public static partial class DevConsole
    {
        private static CommandRegistry _registry;

        /// Raised when the window opens (true) or closes (false). Subscribe from BeforeSceneLoad or later.
        public static event Action<bool> OpenChanged;

        internal static event Action ClearRequested;

        /// Raised when the frame rate counter is shown (true) or hidden (false).
        internal static event Action<bool> FpsVisibleChanged;

        /// False in release builds, where the window is never created and nothing runs.
        public static bool IsAvailable => Debug.isDebugBuild;

        public static bool IsOpen { get; private set; }

        internal static bool FpsVisible { get; private set; }

        /// The commands, discovered on first use.
        public static CommandRegistry Registry
        {
            get
            {
                if (_registry == null)
                {
                    _registry = new CommandRegistry();
                    _registry.DiscoverIn(CurrentAssemblies.GetLoadedAssemblies());
                }
                return _registry;
            }
        }

        public static void SetOpen(bool open)
        {
            if (!IsAvailable || open == IsOpen) return;
            IsOpen = open;
            OpenChanged?.Invoke(open);
        }

        internal static void SetFpsVisible(bool visible)
        {
            if (!IsAvailable || visible == FpsVisible) return;
            FpsVisible = visible;
            FpsVisibleChanged?.Invoke(visible);
        }

        public static CommandResult Execute(string line)
            => IsAvailable ? Registry.Execute(line) : CommandResult.Failure("The developer console is not available.");

        internal static void Clear() => ClearRequested?.Invoke();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateWindow()
        {
            if (IsAvailable)
            {
                DevConsoleView.Create();
            }
        }
    }
}
