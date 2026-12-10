using System.Collections.Generic;
using CatQuarium.Player;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CatQuarium.Core.DevCommands
{
    /// Keeps gameplay from reacting to keys while they are being typed into the developer console.
    [AutoStaticsCleanup]
    internal static partial class ConsoleInputBridge
    {
        private const string GameplayMap = "Player";

        private static readonly List<InputAction> Blocked = new List<InputAction>();
        private static FirstPersonController _freed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Hook()
        {
            DevConsole.DevConsole.OpenChanged += OnOpenChanged;
        }

        private static void OnOpenChanged(bool open)
        {
            if (open)
            {
                Block();
            }
            else
            {
                Unblock();
            }
        }

        private static void Block()
        {
            foreach (InputAction action in InputSystem.ListEnabledActions())
            {
                if (action.actionMap?.name != GameplayMap) continue;

                action.Disable();
                Blocked.Add(action);
            }

            // A screen that is already open keeps the cursor after the console closes.
            foreach (FirstPersonController player in Object.FindObjectsByType<FirstPersonController>())
            {
                if (!player.enabled || player.MenuOpen) continue;

                player.MenuOpen = true;
                _freed = player;
            }
        }

        private static void Unblock()
        {
            foreach (InputAction action in Blocked)
            {
                action.Enable();
            }

            Blocked.Clear();
            if (_freed != null)
            {
                _freed.MenuOpen = false;
                _freed = null;
            }
        }
    }
}
