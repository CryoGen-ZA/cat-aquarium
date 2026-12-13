using CatQuarium.Player;
using CatQuarium.Player.Equipment;
using CatQuarium.Player.Interaction;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace CatQuarium.Aquatics.Tanks
{
    /// <summary>
    /// The local player feeding a tank: the camera moves to the glass and they shake the bottle of flakes above the
    /// water, with the mouse or the left stick. Enough shakes and the fish are fed. E or Escape stops.
    /// </summary>
    public class FeedingPanel : InteractionPanel
    {
        // How much of the screen the glass fills, leaving room above it for the bottle.
        private const float ViewFill = 0.6f;
        // Pixels a second for a stick pushed all the way.
        private const float StickSpeed = 2400f;
        // How far the bottle tilts, in degrees, and how far it follows the shaking, in pixels.
        private const float Tilt = 35f;
        private const float Swing = 90f;

        [SerializeField] private Camera view;
        [SerializeField] private PlayerHotbar hotbar;
        [SerializeField] private float glideSeconds = 0.35f;

        private FishTank _tank;
        private ViewGlide _glide;
        private ShakeMeter _meter;
        private VisualElement _bottle;
        private VisualElement _fill;
        private Label _status;
        private float _swing;

        protected override string PanelName => "feedingPanel";

        private void OnEnable()
        {
            _glide ??= new ViewGlide(view);
            _bottle = Panel.Q("feedingBottle");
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

            // Not once the flakes are put away, or the window shuts.
            if (!_tank.IsHungry || hotbar.Equipped != _tank.Care.Flakes)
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

        /// Starts feeding a tank, if it is waiting for food, the flakes are in hand and no other screen is open.
        public bool TryUse(FishTank tank)
        {
            if (!isActiveAndEnabled || !tank.IsHungry || hotbar.Equipped != tank.Care.Flakes) return false;

            TankAlgaeView algae = tank.GetComponentInChildren<TankAlgaeView>();
            if (algae == null || !TryOpenPanel()) return false;

            _tank = tank;
            _tank.Removed += Close;
            _tank.Changed += OnTankChanged;
            _pane = algae.Facing(Player.transform.position);
            _meter = new ShakeMeter(tank.Care.ShakeDistance, tank.Care.ShakesToFeed);
            _swing = 0f;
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
            _glide.Begin();
            CoverHud(false);
        }

        private TankAlgaeView.Pane _pane;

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
            return _pane.ViewFrom(view, ViewFill);
        }

        private void Shake()
        {
            float movement = Mouse.current != null ? Mouse.current.delta.ReadValue().x : 0f;
            if (Gamepad.current != null)
            {
                movement += Gamepad.current.leftStick.ReadValue().x * StickSpeed * Time.deltaTime;
            }

            _meter.Add(movement);
            // The bottle follows the hand, a little behind it.
            _swing = Mathf.Lerp(_swing, Mathf.Clamp(movement / Swing, -1f, 1f), 12f * Time.deltaTime);
            _bottle.style.rotate = new Rotate(new Angle(_swing * Tilt, AngleUnit.Degree));
            _bottle.style.translate = new Translate(_swing * Swing, 0f);
            Show();

            if (_meter.Done)
            {
                _tank.RequestFeed();
                Close();
            }
        }

        private void Show()
        {
            _fill.style.width = Length.Percent(_meter.Progress * 100f);
            _status.text = $"Shake the bottle   {_meter.Progress * 100f:0}%";
        }
    }
}
