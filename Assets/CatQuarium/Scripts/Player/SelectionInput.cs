using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CatQuarium.Player
{
    /// Choosing one of a row of things with number keys, the mouse wheel or previous and next buttons.
    [Serializable]
    public class SelectionInput
    {
        [Tooltip("Pass-through value: the number of the key pressed.")]
        [SerializeField] private InputActionReference number;
        [SerializeField] private InputActionReference wheel;
        [SerializeField] private InputActionReference previous;
        [SerializeField] private InputActionReference next;

        public void Enable()
        {
            number.action.Enable();
            wheel.action.Enable();
            previous.action.Enable();
            next.action.Enable();
        }

        /// <summary>
        /// Reads this frame's choice. Stepping wraps round; a number past the end is ignored.
        /// </summary>
        /// <returns>True if the selection changed.</returns>
        public bool TryRead(int current, int count, out int selected)
        {
            selected = current;
            int key = number.action.WasPerformedThisFrame() ? Mathf.RoundToInt(number.action.ReadValue<float>()) : 0;
            float scroll = wheel.action.WasPerformedThisFrame() ? wheel.action.ReadValue<float>() : 0f;
            if (key > 0 && key <= count)
            {
                selected = key - 1;
            }
            else if (scroll > 0f || previous.action.WasPressedThisFrame())
            {
                selected = Wrap(current - 1, count);
            }
            else if (scroll < 0f || next.action.WasPressedThisFrame())
            {
                selected = Wrap(current + 1, count);
            }

            return selected != current;
        }

        /// Brings a position that has stepped off either end back round.
        public static int Wrap(int position, int count)
        {
            return (position % count + count) % count;
        }
    }
}
