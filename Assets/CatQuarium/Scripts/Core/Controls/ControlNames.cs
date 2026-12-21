using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Unity.Scripting.LifecycleManagement;
using UnityEngine.InputSystem;

namespace CatQuarium.Core.Controls
{
    /// <summary>
    /// Names the keys and buttons in prompts. Write <c>{Interact}: talk</c> and it reads "E: talk" on a keyboard,
    /// "Y: talk" on an Xbox controller and "Triangle: talk" on a PlayStation one. A token in lower case, for the middle
    /// of a sentence, gives "left click" rather than "Left click".
    /// </summary>
    [NoAutoStaticsCleanup]
    public static class ControlNames
    {
        private static readonly Regex Token = new Regex(@"\{(\w+)\}");

        private static readonly Dictionary<string, Control> Controls =
            new Dictionary<string, Control>(StringComparer.OrdinalIgnoreCase)
            {
                { "Interact", new Control("E", "buttonNorth", "Interact") },
                { "Back", new Control("Esc", "buttonEast", "Back") },
                { "Menu", new Control("Tab", "select", "Inventory") },
                // On a gamepad, the button that opens a tabbed menu may be busy on it: the usual one closes it.
                { "CloseMenu", new Control("Tab", "buttonEast", "Back") },
                { "CloseBuild", new Control("B", "buttonEast", "Back") },
                { "Build", new Control("B", "dpad/up", "Build") },
                { "PickUp", new Control("X", "rightStickPress", "PickUp") },
                { "Rotate", new Control("R", "rightShoulder", "Rotate") },
                { "RotateFine", new Control("Shift+R", "leftShoulder", "RotateFine") },
                { "Cast", new Control("Left click", "rightTrigger", "Attack") },
                { "Place", new Control("Left click", "rightTrigger", "Place") },
                { "Cancel", new Control("Right click", "leftTrigger", "Remove") },
                { "Sprint", new Control("Shift", "leftStickPress", "Sprint") },
                { "Pedal", new Control("W/S", "rightTrigger", "Pedal") },
                { "Steer", new Control("A/D", "leftStick", "Move") },
                { "Brake", new Control("Space", "leftTrigger", "Brake") },
                { "Look", new Control("Mouse", "rightStick", "Look") },
                // The rest are read straight from the device by the screens with a pointer.
                { "Press", new Control("Left click", "buttonSouth") },
                { "TakeOut", new Control("Right click", "buttonWest") },
                { "Pointer", new Control("Mouse", "leftStick") },
                { "Size", new Control("Scroll", "dpad/y") },
                { "NextLook", new Control("V", "dpad/x") },
                { "Snap", new Control("Shift", "leftTrigger") }
            };

        // What the Input System calls the controls of a gamepad that has no names of its own for them.
        private static readonly Dictionary<string, string> Generic = new Dictionary<string, string>
        {
            { "buttonSouth", "A" },
            { "buttonEast", "B" },
            { "buttonWest", "X" },
            { "buttonNorth", "Y" },
            { "leftShoulder", "LB" },
            { "rightShoulder", "RB" },
            { "leftTrigger", "LT" },
            { "rightTrigger", "RT" },
            { "leftStickPress", "Left stick press" },
            { "rightStickPress", "Right stick press" },
            { "leftStick", "Left stick" },
            { "rightStick", "Right stick" },
            { "select", "View button" },
            { "dpad/up", "D-pad up" },
            { "dpad/x", "D-pad left/right" },
            { "dpad/y", "D-pad up/down" }
        };

        public static IEnumerable<string> Tokens => Controls.Keys;

        /// Replaces the tokens with names for a gamepad, or for the keyboard and mouse if it is null.
        public static string Fill(string text, Gamepad pad)
        {
            // Most labels change often and name no control.
            if (string.IsNullOrEmpty(text) || text.IndexOf('{') < 0) return text;

            return Token.Replace(text, match =>
            {
                string token = match.Groups[1].Value;
                if (!Controls.TryGetValue(token, out Control control)) return match.Value;

                string name = pad == null ? control.Keyboard : ButtonName(pad, control.Path);
                bool phrase = name.Length > 1 && char.IsLower(name[1]);
                return char.IsLower(token[0]) && phrase ? char.ToLowerInvariant(name[0]) + name.Substring(1) : name;
            });
        }

        /// The action a token stands for and its gamepad control, or a null action if a screen reads the device itself.
        internal static (string action, string path) Describe(string token)
        {
            Control control = Controls[token];
            return (control.Action, control.Path);
        }

        private static string ButtonName(Gamepad pad, string path)
        {
            // PlayStation controllers name their own face buttons, bumpers and triggers.
            bool named = pad is UnityEngine.InputSystem.DualShock.DualShockGamepad
                && (path.StartsWith("button") || path.EndsWith("Shoulder") || path.EndsWith("Trigger")
                    || path == "select");
            return named ? pad[path].displayName : Generic[path];
        }

        private readonly struct Control
        {
            public readonly string Keyboard;
            public readonly string Path;
            public readonly string Action;

            public Control(string keyboard, string path, string action = null)
            {
                Keyboard = keyboard;
                Path = path;
                Action = action;
            }
        }
    }
}
