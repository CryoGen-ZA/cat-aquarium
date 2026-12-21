using UnityEngine;
using UnityEngine.InputSystem;

namespace CatQuarium.Player
{
    /// Whether to sprint: a key is held for it, but a gamepad button turns it on and off, as holding down a stick that
    /// is also steering is awkward.
    public class SprintInput
    {
        /// How long the player may stop, as when turning round, before a gamepad's sprint turns itself off.
        internal const float GraceSeconds = 0.2f;

        private bool _on;
        private float _stillFor;

        /// Call once a frame.
        /// <param name="sprint">The sprint action.</param>
        /// <param name="moving">Whether the player is asking to go anywhere.</param>
        public bool Read(InputAction sprint, bool moving)
        {
            bool gamepad = sprint.activeControl?.device is Gamepad;
            return Step(sprint.WasPressedThisFrame(), sprint.IsPressed(), gamepad, moving, Time.deltaTime);
        }

        /// Turns a gamepad's sprint off.
        public void Stop()
        {
            _on = false;
        }

        internal bool Step(bool pressed, bool held, bool gamepad, bool moving, float deltaTime)
        {
            _stillFor = moving ? 0f : _stillFor + deltaTime;
            if (_stillFor > GraceSeconds)
            {
                _on = false;
            }
            else if (pressed && gamepad)
            {
                _on = !_on;
            }

            return _on || held && !gamepad;
        }
    }
}
