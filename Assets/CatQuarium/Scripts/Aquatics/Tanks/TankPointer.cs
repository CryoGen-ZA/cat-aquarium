using UnityEngine;
using UnityEngine.InputSystem;

namespace CatQuarium.Aquatics.Tanks
{
    internal static class TankPointer
    {
        internal static void Move(ref Vector2 pointer, ref bool stick, float speed)
        {
            Vector2 move = Gamepad.current != null ? Gamepad.current.leftStick.ReadValue() : Vector2.zero;
            if (move != Vector2.zero)
            {
                stick = true;
                pointer += move * (speed * Screen.height * Time.deltaTime);
                pointer = Vector2.Max(Vector2.zero, Vector2.Min(pointer, new Vector2(Screen.width, Screen.height)));
            }
            else if (Mouse.current != null && (!stick || Mouse.current.delta.ReadValue() != Vector2.zero))
            {
                stick = false;
                pointer = Mouse.current.position.ReadValue();
            }
        }

        internal static bool Held => Mouse.current != null && Mouse.current.leftButton.isPressed
            || Gamepad.current != null && Gamepad.current.buttonSouth.isPressed;
    }
}
