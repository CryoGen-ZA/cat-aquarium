using CatQuarium.Player.Interaction;
using CatQuarium.Player;
using CatQuarium.Shop.Stock;
using CatQuarium.Shop.Upgrades;
using UnityEngine;
using UnityEngine.UIElements;

namespace CatQuarium.Shop.Computer
{
    /// <summary>
    /// The local player sitting at the computer: the camera moves up to the monitor and the cursor works its desktop.
    /// A gamepad moves a pointer with the left stick and clicks with the south button.
    /// </summary>
    public class ComputerPanel : InteractionPanel
    {
        // Screen heights a second.
        private const float StickSpeed = 0.6f;

        [SerializeField] private Camera view;
        [SerializeField] private PlayerCarrier carrier;
        [SerializeField] private PlayerUpgrades upgrades;
        [SerializeField] private float glideSeconds = 0.35f;
        [Tooltip("Share of the view's height the monitor fills.")]
        [SerializeField, Range(0.3f, 1f)] private float fill = 0.88f;

        private ComputerTerminal _terminal;
        private ViewGlide _glide;
        private readonly StickPointer _pointer = new StickPointer();
        private VisualElement _reticle;

        protected override string PanelName => "computerPanel";

        private void OnEnable()
        {
            _glide ??= new ViewGlide(view);
            _reticle = Panel.Q("computerPointer");
            Hide();
        }

        private void LateUpdate()
        {
            _glide.Update(_terminal != null ? MonitorPose() : (Pose?)null, glideSeconds);
            if (_terminal == null) return;

            _pointer.Move(StickSpeed);
            _pointer.Draw(_reticle);
            _terminal.Desktop.Work(_pointer);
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
            _pointer.Reset(0.5f, 0.5f);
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

        protected override VisualElement Scrolled => _terminal != null ? _terminal.Desktop.Root : null;

        protected override void OnClosed()
        {
            base.OnClosed();
            ComputerTerminal terminal = _terminal;
            _terminal = null;
            if (terminal == null) return;

            _pointer.Leave();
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
