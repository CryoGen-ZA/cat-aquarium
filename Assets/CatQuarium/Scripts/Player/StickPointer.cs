using CatQuarium.Core.Controls;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace CatQuarium.Player
{
    /// A pointer for the screens worked by pointing at things: the mouse, or the left stick with the south button.
    public class StickPointer
    {
        private const string PointedClass = "pointed";

        private Button _pointed;
        private bool _pressing;

        /// In screen pixels from the bottom left.
        public Vector2 Position { get; private set; }

        /// Whether the stick moved it last, in which case there is no mouse cursor to show where it is.
        public bool UsingStick { get; private set; }

        /// Whether the mouse or gamepad button is down.
        public static bool Held => Mouse.current != null && Mouse.current.leftButton.isPressed
            || Gamepad.current != null && Gamepad.current.buttonSouth.isPressed;

        /// Whether the mouse or gamepad button went down this frame.
        public static bool Pressed => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame
            || PadPressed;

        private static bool PadPressed => Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame;

        /// Puts the pointer somewhere, as a share of the screen. A mouse in use takes it over at once.
        public void Reset(float x, float y)
        {
            Position = new Vector2(Screen.width * x, Screen.height * y);
            UsingStick = ActiveDevice.IsGamepad;
        }

        /// <summary>Follows the stick or mouse. Call once a frame.</summary>
        /// <param name="speed">Screen heights a second for the stick pushed all the way.</param>
        public void Move(float speed)
        {
            Vector2 move = Gamepad.current != null ? Gamepad.current.leftStick.ReadValue() : Vector2.zero;
            if (move != Vector2.zero)
            {
                UsingStick = true;
                Vector2 to = Position + move * (speed * Screen.height * Time.deltaTime);
                Position = Vector2.Max(Vector2.zero, Vector2.Min(to, new Vector2(Screen.width, Screen.height)));
            }
            else if (Mouse.current != null && (!UsingStick || Mouse.current.delta.ReadValue() != Vector2.zero))
            {
                UsingStick = false;
                Position = Mouse.current.position.ReadValue();
            }
        }

        /// Where it is on a panel that covers the screen.
        public Vector2 On(IPanel panel)
        {
            return RuntimePanelUtils.ScreenToPanel(panel, new Vector2(Position.x, Screen.height - Position.y));
        }

        /// Shows an element at the pointer while the stick moves it.
        public void Draw(VisualElement reticle)
        {
            reticle.EnableInClassList("hidden", !UsingStick);
            if (!UsingStick || reticle.panel == null) return;

            Vector2 spot = On(reticle.panel);
            reticle.style.left = spot.x;
            reticle.style.top = spot.y;
        }

        /// Stops the stick and south button also working a screen's buttons by moving the focus. Call once for each
        /// screen whose buttons are used through <see cref="Work"/>.
        public void TakeOver(VisualElement root)
        {
            root.RegisterCallback<NavigationMoveEvent>(Swallow, TrickleDown.TrickleDown);
            root.RegisterCallback<NavigationSubmitEvent>(Swallow, TrickleDown.TrickleDown);
        }

        /// <summary>
        /// Lights up the button at a point of a panel and presses it with the south button. Does nothing for the mouse,
        /// which works buttons by itself.
        /// </summary>
        public void Work(IPanel panel, Vector2 point)
        {
            Button button = UsingStick && !float.IsNaN(point.x) ? ButtonAt(panel, point) : null;
            if (button != _pointed)
            {
                _pointed?.RemoveFromClassList(PointedClass);
                _pointed = button;
                _pointed?.AddToClassList(PointedClass);
            }

            if (!UsingStick) return;

            // Left over from a mouse click, and would look pointed at too.
            (panel.focusController.focusedElement as VisualElement)?.Blur();
            if (button == null || !PadPressed) return;

            _pressing = true;
            using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = button;
                button.SendEvent(submit);
            }

            _pressing = false;
        }

        /// Forgets the button it was over. Call when the screen closes.
        public void Leave()
        {
            _pointed?.RemoveFromClassList(PointedClass);
            _pointed = null;
        }

        private static Button ButtonAt(IPanel panel, Vector2 point)
        {
            VisualElement element = panel.Pick(point);
            while (element != null && !(element is Button))
            {
                element = element.parent;
            }

            return element != null && element.enabledInHierarchy ? (Button)element : null;
        }

        private void Swallow(EventBase e)
        {
            if (!UsingStick || _pressing) return;

            e.StopPropagation();
            ((VisualElement)e.target).focusController?.IgnoreEvent(e);
        }
    }
}
