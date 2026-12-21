using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CatQuarium.Core.Controls
{
    /// Whether the player last used a gamepad or the keyboard and mouse.
    [AutoStaticsCleanup]
    public static partial class ActiveDevice
    {
        /// Raised when the player picks up a different device.
        public static event Action Changed;

        /// The gamepad in use, or null while the keyboard and mouse are.
        public static Gamepad Pad { get; private set; }

        public static bool IsGamepad => Pad != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Hook()
        {
            InputSystem.onActionChange -= OnActionChange;
            InputSystem.onActionChange += OnActionChange;
            InputSystem.onDeviceChange -= OnDeviceChange;
            InputSystem.onDeviceChange += OnDeviceChange;
        }

        private static void OnActionChange(object changed, InputActionChange change)
        {
            if (change != InputActionChange.ActionPerformed) return;

            InputControl control = ((InputAction)changed).activeControl;
            InputDevice device = control?.device;
            if (device is Gamepad pad)
            {
                // Actions are also performed by a stick drifting inside its dead zone, which reads as zero.
                if (control.EvaluateMagnitude() > 0f)
                {
                    Use(pad);
                }
            }
            else if (device is Keyboard || device is Pointer)
            {
                Use(null);
            }
        }

        private static void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (device == Pad && (change == InputDeviceChange.Removed || change == InputDeviceChange.Disconnected))
            {
                Use(null);
            }
        }

        /// Switches to a gamepad, or with null to the keyboard and mouse.
        internal static void Use(Gamepad pad)
        {
            if (pad == Pad) return;

            Pad = pad;
            Changed?.Invoke();
        }
    }
}
