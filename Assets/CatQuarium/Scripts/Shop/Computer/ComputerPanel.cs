using CatQuarium.Player.Interaction;
using CatQuarium.Player;
using CatQuarium.Shop.Stock;
using CatQuarium.Shop.Upgrades;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CatQuarium.Shop.Computer
{
    /// <summary>
    /// The local player sitting at the computer: the camera moves up to the monitor and the cursor works its desktop.
    /// E or Escape leaves.
    /// </summary>
    public class ComputerPanel : InteractionPanel
    {
        [SerializeField] private Camera view;
        [SerializeField] private PlayerCarrier carrier;
        [SerializeField] private PlayerUpgrades upgrades;
        [SerializeField] private float glideSeconds = 0.35f;
        [Tooltip("Share of the view's height the monitor fills.")]
        [SerializeField, Range(0.3f, 1f)] private float fill = 0.88f;

        private ComputerTerminal _terminal;
        private ViewGlide _glide;

        protected override string PanelName => "computerPanel";

        private void OnEnable()
        {
            _glide ??= new ViewGlide(view);
            Hide();
        }

        private void LateUpdate()
        {
            // Here, after the controller's update, so that the same press does not also free the cursor.
            if (_terminal != null && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Close();
            }

            _glide.Update(_terminal != null ? MonitorPose() : (Pose?)null, glideSeconds);
        }

        private void OnDisable()
        {
            if (_terminal != null)
            {
                Close();
            }
        }

        /// Starts using a terminal, unless another screen is open.
        public bool TryUse(ComputerTerminal terminal)
        {
            if (!isActiveAndEnabled || !TryOpenPanel()) return false;

            _terminal = terminal;
            _glide.Begin();
            CoverHud(true);
            terminal.Desktop.Open(view, carrier, upgrades);
            return true;
        }

        /// Stops using the computer.
        public void Leave()
        {
            Close();
        }

        protected override void OnClosed()
        {
            base.OnClosed();
            ComputerTerminal terminal = _terminal;
            _terminal = null;
            if (terminal == null) return;

            _glide.Begin();
            CoverHud(false);
            terminal.Desktop.ShowIdle(false);
            terminal.Left();
        }

        private Pose MonitorPose()
        {
            Transform screen = _terminal.Desktop.Screen;
            float halfHeight = screen.lossyScale.y * 0.5f;
            float distance = halfHeight / (Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad) * fill);
            return new Pose(screen.position - screen.forward * distance, screen.rotation);
        }
    }
}
