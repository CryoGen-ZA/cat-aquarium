using CatQuarium.Core.Controls;
using CatQuarium.Environment.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CatQuarium.Player
{
    /// <summary>
    /// First-person movement and look. An open screen frees the cursor; a click or the south button captures it again
    /// after the window lost focus. While seated, looking only records the direction, for whatever is filming the seat.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        private const float ProbeAhead = 0.4f;
        private const float GroundStickSpeed = 2f;

        [SerializeField] private PlayerMovementSO config;
        [SerializeField] private Transform cameraPivot;
        [SerializeField] private InputActionReference move;
        [SerializeField] private InputActionReference look;
        [SerializeField] private InputActionReference jump;
        [SerializeField] private InputActionReference sprint;
        [SerializeField] private InputActionReference back;
        [SerializeField] private LayerMask groundMask;
        [SerializeField] private LayerMask waterMask;

        private readonly SprintInput _sprint = new SprintInput();
        private CharacterController _body;
        private float _pitch;
        private float _verticalSpeed;
        private int _capturedFrame;
        private bool _menuOpen;
        private bool _cursorHidden;
        private bool _seated;
        private float _lookYaw;

        /// True while the cursor is captured, excluding the frame of the click that captured it.
        public bool AcceptsInput => Cursor.lockState == CursorLockMode.Locked && Time.frameCount > _capturedFrame;

        /// While set, the cursor is free and the player cannot move, look or capture the cursor.
        public bool MenuOpen
        {
            get => _menuOpen;
            set
            {
                _menuOpen = value;
                _cursorHidden = false;
                CaptureCursor(!value);
            }
        }

        /// True on the frame a screen opened or closed, so one press does not also open another.
        public bool MenuChangedThisFrame => Time.frameCount == _capturedFrame;

        /// The screen that is open, which the back button and the right stick work. Null for none.
        public PlayerMenu Menu { get; set; }

        /// Hides the mouse cursor on the open screen, until it closes.
        public bool CursorHidden
        {
            set
            {
                _cursorHidden = value;
                ShowCursor();
            }
        }

        /// While set, looking around does nothing: the mouse or stick is being used for something else.
        public bool LookLocked { get; set; }

        /// While set, walking input is ignored: the stick is being used for something else.
        public bool MoveLocked { get; set; }

        /// Where a seated player is looking, in degrees around and down.
        public float LookYaw => _lookYaw;
        public float LookPitch => _pitch;

        /// Scales walking and running.
        public float SpeedMultiplier { get; set; } = 1f;

        private void Awake()
        {
            _body = GetComponent<CharacterController>();
        }

        private void OnEnable()
        {
            move.action.Enable();
            look.action.Enable();
            jump.action.Enable();
            sprint.action.Enable();
            back.action.Enable();
            back.action.started += OnBack;
            ActiveDevice.Changed += ShowCursor;
            CaptureCursor(!_menuOpen);
        }

        private void Update()
        {
            if (_menuOpen)
            {
                if (Menu != null)
                {
                    Menu.ScrollWithStick();
                }
            }
            else
            {
                UpdateCursor();
                if (Cursor.lockState == CursorLockMode.Locked && !LookLocked)
                {
                    Look();
                }
            }

            if (!_seated)
            {
                Move();
            }
        }

        private void OnDisable()
        {
            back.action.started -= OnBack;
            ActiveDevice.Changed -= ShowCursor;
            CaptureCursor(false);
        }

        /// Stops walking and colliding until <see cref="Stand"/>.
        public void Sit(float yaw)
        {
            _seated = true;
            _sprint.Stop();
            _lookYaw = yaw;
            _pitch = 0f;
            _body.enabled = false;
        }

        /// Gets up at the first of two points with room for a cat.
        public void Stand(Vector3 preferred, Vector3 otherwise, float yaw)
        {
            _seated = false;
            _verticalSpeed = 0f;
            _pitch = 0f;
            cameraPivot.localRotation = Quaternion.identity;
            Vector3 position = HasRoom(preferred) ? preferred
                : HasRoom(otherwise) ? otherwise : preferred + Vector3.up * _body.height;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            _body.enabled = true;
        }

        public void ClampPitch(float min, float max)
        {
            _pitch = Mathf.Clamp(_pitch, min, max);
        }

        private bool HasRoom(Vector3 feet)
        {
            float radius = _body.radius;
            return !Physics.CheckCapsule(feet + Vector3.up * (radius + _body.skinWidth),
                feet + Vector3.up * (_body.height - radius), radius, groundMask, QueryTriggerInteraction.Ignore);
        }

        private void OnBack(InputAction.CallbackContext context)
        {
            if (Menu != null)
            {
                Menu.OnBack();
            }
        }

        private void UpdateCursor()
        {
            // The press that closed a screen this frame does nothing more.
            if (Time.frameCount == _capturedFrame) return;

            // Escape opens the pause menu, which frees the cursor. This takes it back after the window lost focus.
            if (Cursor.lockState != CursorLockMode.Locked && StickPointer.Pressed)
            {
                CaptureCursor(true);
            }
        }

        private void CaptureCursor(bool capture)
        {
            Cursor.lockState = capture ? CursorLockMode.Locked : CursorLockMode.None;
            _capturedFrame = Time.frameCount;
            ShowCursor();
        }

        // A gamepad has no use for it, but it stays when freed from play, to show that the game is not listening.
        private void ShowCursor()
        {
            Cursor.visible = Cursor.lockState != CursorLockMode.Locked && !_cursorHidden
                && !(_menuOpen && ActiveDevice.IsGamepad);
        }

        private void Look()
        {
            Vector2 input = look.action.ReadValue<Vector2>();
            if (input == Vector2.zero) return;

            // Mouse input is already a per-frame delta; a stick is a rate.
            bool isPointer = look.action.activeControl?.device is Pointer;
            input *= isPointer ? config.MouseSensitivity : config.StickSensitivity * Time.deltaTime;

            _pitch = Mathf.Clamp(_pitch - input.y, -config.PitchLimit, config.PitchLimit);
            if (_seated)
            {
                _lookYaw += input.x;
                return;
            }

            transform.Rotate(0f, input.x, 0f);
            cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }

        private void Move()
        {
            Vector2 input = _menuOpen || MoveLocked
                ? Vector2.zero
                : Vector2.ClampMagnitude(move.action.ReadValue<Vector2>(), 1f);
            bool sprinting = _sprint.Read(sprint.action, input != Vector2.zero);
            float speed = (sprinting ? config.SprintSpeed : config.WalkSpeed) * SpeedMultiplier;
            Vector3 velocity = (transform.right * input.x + transform.forward * input.y) * speed;
            velocity = LimitToShallows(velocity);

            if (_body.isGrounded)
            {
                _verticalSpeed = !_menuOpen && Time.frameCount > _capturedFrame && jump.action.WasPressedThisFrame()
                    ? Mathf.Sqrt(2f * config.Gravity * config.JumpHeight)
                    : -GroundStickSpeed;
            }

            _verticalSpeed -= config.Gravity * Time.deltaTime;
            velocity.y = _verticalSpeed;
            _body.Move(velocity * Time.deltaTime);
        }

        /// Drops the parts of a horizontal velocity that lead into deeper water than the player can wade.
        private Vector3 LimitToShallows(Vector3 velocity)
        {
            if (velocity == Vector3.zero || CanStep(velocity)) return velocity;

            // Sliding along one axis stops the player sticking to a shoreline they approach at an angle.
            Vector3 alongX = new Vector3(velocity.x, 0f, 0f);
            if (CanStep(alongX)) return alongX;

            Vector3 alongZ = new Vector3(0f, 0f, velocity.z);
            return CanStep(alongZ) ? alongZ : Vector3.zero;
        }

        private bool CanStep(Vector3 direction)
        {
            if (direction == Vector3.zero) return false;

            Vector3 position = transform.position;
            float depth = WaterDepth(position + direction.normalized * ProbeAhead);
            // Moving towards shallower water is always allowed, so the player can never be trapped.
            return depth <= config.MaxWadeDepth || depth < WaterDepth(position);
        }

        private float WaterDepth(Vector3 position)
        {
            return WaterProbe.Depth(position, groundMask, waterMask);
        }
    }
}
