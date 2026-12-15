using CatQuarium.Player;
using CatQuarium.Player.Interaction;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace CatQuarium.Aquatics.Tanks
{
    /// <summary>
    /// The local player feeding a tank: the camera moves to the glass and a bottle of flakes above the water follows
    /// their hand, on the mouse or the left stick. Jerking it down shakes flakes out; enough jerks and the fish are fed.
    /// E or Escape stops.
    /// </summary>
    public class FeedingPanel : InteractionPanel
    {
        // How much of the screen the glass and bottle fill.
        private const float ViewFill = 0.7f;
        // Pixels a second for a stick pushed all the way.
        private const float StickSpeed = 2400f;
        // How far the bottle leans with the hand, and tips at a jerk, in degrees.
        private const float Lean = 20f;
        private const float Tip = 30f;
        // The sideways movement in a frame, in pixels, that leans the bottle all the way.
        private const float FullLean = 40f;
        private const int FlakesPerJerk = 14;
        // Metres from the water to the lowest the mouth goes, and from the mouth to the far end of the bottle.
        private const float MouthGap = 0.05f;
        private const float BottleLength = 0.18f;
        // Metres the mouth can be raised, less under a shelf.
        private const float MostRise = 0.18f;
        private const float LeastRise = 0.06f;
        // Keeps the mouth this far in from the ends of the tank.
        private const float Margin = 0.06f;

        [SerializeField] private Camera view;
        [SerializeField] private float glideSeconds = 0.35f;
        [Tooltip("Upside down with its mouth at its pivot: a Bottle child, and the particle system of its flakes.")]
        [SerializeField] private GameObject bottlePrefab;

        private FishTank _tank;
        private ViewGlide _glide;
        private JerkMeter _meter;
        private TankAlgaeView.Pane _pane;
        private GameObject _bottle;
        private ParticleSystem _flakes;
        private Vector3 _surface;
        // Where the mouth is: along the glass from the middle, and up from its lowest.
        private Vector2 _hand;
        private float _rise;
        private VisualElement _fill;
        private Label _status;
        private float _lean;
        private float _tip;

        protected override string PanelName => "feedingPanel";

        private void OnEnable()
        {
            _glide ??= new ViewGlide(view);
            _fill = Panel.Q("feedingFill");
            _status = Panel.Q<Label>("feedingStatus");
            Hide();
        }

        private void LateUpdate()
        {
            // Here, after the controller's update, so that the same press does not also free the cursor.
            if (_tank != null && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Close();
            }

            if (_tank == null)
            {
                _glide.Update(null, glideSeconds);
                return;
            }

            // Not once the window shuts.
            if (!_tank.IsHungry)
            {
                Close();
                return;
            }

            _glide.Update(ViewPose(), glideSeconds);
            Shake();
        }

        private void OnDisable()
        {
            if (_tank != null)
            {
                Close();
            }
        }

        /// Starts feeding a tank, if it is waiting for food and no other screen is open.
        public bool TryUse(FishTank tank)
        {
            if (!isActiveAndEnabled || !tank.IsHungry) return false;

            TankAlgaeView algae = tank.GetComponentInChildren<TankAlgaeView>();
            if (algae == null || !TryOpenPanel()) return false;

            _tank = tank;
            _tank.Removed += Close;
            _tank.Changed += OnTankChanged;
            _pane = algae.Facing(Player.transform.position);
            _meter = new JerkMeter(tank.Care.ShakeDistance, tank.Care.JerkSpeed, tank.Care.ShakesToFeed);
            HoldBottle(algae.SurfaceMiddle);
            // The bottle stands in for the cursor. Closing captures it again.
            UnityEngine.Cursor.visible = false;
            _glide.Begin();
            CoverHud(true);
            Show();
            return true;
        }

        protected override void OnClosed()
        {
            base.OnClosed();
            FishTank tank = _tank;
            _tank = null;
            if (ReferenceEquals(tank, null)) return;

            tank.Removed -= Close;
            tank.Changed -= OnTankChanged;
            PutBottleAway();
            _glide.Begin();
            CoverHud(false);
        }

        // Someone else may feed it first.
        private void OnTankChanged()
        {
            if (!_tank.IsHungry)
            {
                Close();
            }
        }

        private Pose ViewPose()
        {
            return _pane.ViewFrom(view, ViewFill, MouthGap + _rise + BottleLength);
        }

        private void HoldBottle(Vector3 surface)
        {
            _surface = surface;
            _rise = MostRise;
            if (Physics.Raycast(surface, Vector3.up, out RaycastHit above, MouthGap + MostRise + BottleLength, 1,
                    QueryTriggerInteraction.Ignore))
            {
                _rise = Mathf.Clamp(above.distance - MouthGap - BottleLength, LeastRise, MostRise);
            }

            _hand = new Vector2(0f, _rise * 0.5f);
            _lean = 0f;
            _tip = 0f;
            _bottle = Instantiate(bottlePrefab, Mouth(), Quaternion.LookRotation(_pane.Out));
            _flakes = _bottle.GetComponentInChildren<ParticleSystem>();
            _flakes.GetComponent<FlakeFloat>().Surface = surface.y;
        }

        private Vector3 Mouth()
        {
            return _surface + _pane.Right * _hand.x + Vector3.up * (MouthGap + _hand.y);
        }

        // The last flakes are left to float a while.
        private void PutBottleAway()
        {
            if (_bottle == null) return;

            _bottle.transform.Find("Bottle").gameObject.SetActive(false);
            Destroy(_bottle, _flakes.main.startLifetime.constant);
            _bottle = null;
        }

        private void Shake()
        {
            Vector2 movement = Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero;
            if (Gamepad.current != null)
            {
                movement += Gamepad.current.leftStick.ReadValue() * (StickSpeed * Time.deltaTime);
            }

            Follow(movement);
            if (_meter.Add(movement.y, Time.deltaTime))
            {
                _tip = 1f;
                _flakes.Emit(FlakesPerJerk);
            }

            Show();
            if (_meter.Done)
            {
                _tank.RequestFeed();
                Close();
            }
        }

        // The bottle goes as far on the screen as the hand goes, within the space above the water.
        private void Follow(Vector2 movement)
        {
            Pose eye = ViewPose();
            float distance = Vector3.Dot(Mouth() - eye.position, eye.rotation * Vector3.forward);
            float metres = 2f * distance * Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad) / Screen.height;
            float reach = Mathf.Max(0f, _pane.Size.x * 0.5f - Margin);
            _hand.x = Mathf.Clamp(_hand.x + movement.x * metres, -reach, reach);
            _hand.y = Mathf.Clamp(_hand.y + movement.y * metres, 0f, _rise);

            _lean = Mathf.Lerp(_lean, Mathf.Clamp(movement.x / FullLean, -1f, 1f), 12f * Time.deltaTime);
            _tip = Mathf.MoveTowards(_tip, 0f, 6f * Time.deltaTime);
            _bottle.transform.SetPositionAndRotation(Mouth(),
                Quaternion.AngleAxis(_lean * Lean, _pane.Out) * Quaternion.AngleAxis(_tip * Tip, _pane.Right)
                * Quaternion.LookRotation(_pane.Out));
        }

        private void Show()
        {
            _fill.style.width = Length.Percent(_meter.Progress * 100f);
            _status.text = $"Shake the bottle   {_meter.Progress * 100f:0}%";
        }
    }
}
