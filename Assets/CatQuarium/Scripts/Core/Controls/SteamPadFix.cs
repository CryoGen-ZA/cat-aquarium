#if UNITY_STANDALONE_LINUX && !UNITY_EDITOR
using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CatQuarium.Core.Controls
{
    /// <summary>
    /// Restarts the game without the Steam variable that hides the controller from it.
    /// </summary>
    /// <remarks>
    /// The variable makes Unity take Steam's virtual pad for the real controller behind it, such as the Steam Deck's,
    /// which Steam also tells games to ignore. Unity reads it before any script runs, so removing it needs a restart.
    /// </remarks>
    internal static class SteamPadFix
    {
        private const string Variable = "SteamVirtualGamepadInfo";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Restart()
        {
            string value = System.Environment.GetEnvironmentVariable(Variable);
            if (string.IsNullOrEmpty(value)) return;

            string[] arguments = System.Environment.GetCommandLineArgs();
            // execv expects a null after the last argument.
            Array.Resize(ref arguments, arguments.Length + 1);

            // System.Environment.SetEnvironmentVariable does not reach the environment that execv passes on.
            if (unsetenv(Variable) != 0) return;

            // Keeps the process id, by which Steam tracks the game. Returns only if it fails.
            execv("/proc/self/exe", arguments);
            int error = Marshal.GetLastWin32Error();
            setenv(Variable, value, 1);
            Debug.LogWarning($"Could not restart without {Variable} (error {error}). Controllers may not work.");
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void LogDevices()
        {
            Debug.Log($"Input devices: {string.Join(", ", InputSystem.devices)}");
        }

        [DllImport("libc")]
        private static extern int unsetenv(string name);

        [DllImport("libc")]
        private static extern int setenv(string name, string value, int overwrite);

        [DllImport("libc", SetLastError = true)]
        private static extern int execv(string path, string[] arguments);
    }
}
#endif
