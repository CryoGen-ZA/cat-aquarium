using CatQuarium.Player;
using CatQuarium.Player.Interaction;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace CatQuarium.Aquatics.Tanks
{
    /// <summary>
    /// The local player cleaning a tank: the camera moves up to the glass on their side and they drag a scraper across
    /// it, taking off the film of algae. Once nearly all of it is off, the tank is clean. E or Escape stops.
    /// </summary>
    public class GlassCleaningPanel : InteractionPanel
    {
        // Below this share of the algae, the last specks are not worth hunting for.
        private const float DoneBelow = 0.03f;
        // Screen heights a second.
        private const float StickSpeed = 0.5f;
        // How much of the screen the glass fills.
        private const float ViewFill = 0.7f;
        // The blade, as shares of the glass, and its least width and height in metres.
        private const float BladeWidth = 0.16f;
        private const float BladeHeight = 0.16f;
        private const float MinBladeWidth = 0.09f;
        private const float MinBladeHeight = 0.05f;
        private const string PressedClass = "scraper--pressed";

        [SerializeField] private Camera view;
        [SerializeField] private float glideSeconds = 0.35f;

        private FishTank _tank;
        private ViewGlide _glide;
        private VisualElement _scraper;
        private Label _status;
        private TankAlgaeView _algae;
        private TankAlgaeView.Pane _pane;
        private AlgaeSheet _sheet;
        private Vector2 _blade;
        private Vector2 _pointer;
        private bool _stick;
        private int _openedFrame;
        private bool _scraping;
        private Vector2 _last;

        protected override string PanelName => "cleaningPanel";

        private void OnEnable()
        {
            _glide ??= new ViewGlide(view);
            _scraper = Panel.Q("cleaningScraper");
            _status = Panel.Q<Label>("cleaningStatus");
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

            _glide.Update(ViewPose(), glideSeconds);
            Point();
            Scrape();
        }

        private void OnDisable()
        {
            if (_tank != null)
            {
                Close();
            }
        }

        /// Starts cleaning a tank, unless it is already clean or another screen is open.
        public bool TryUse(FishTank tank)
        {
            if (!isActiveAndEnabled || tank.Dirt <= 0f) return false;

            TankAlgaeView algae = tank.GetComponentInChildren<TankAlgaeView>();
            if (algae == null || !TryOpenPanel()) return false;

            _tank = tank;
            _tank.Removed += Close;
            _tank.Changed += OnTankChanged;
            // The front is whichever long side the player is standing at.
            _algae = algae;
            _pane = algae.Facing(Player.transform.position);
            _blade = new Vector2(Mathf.Max(MinBladeWidth, _pane.Size.x * BladeWidth),
                Mathf.Max(MinBladeHeight, _pane.Size.y * BladeHeight));
            _sheet = new AlgaeSheet(_pane.Size);
            algae.Scrape(_pane, _sheet);
            _openedFrame = Time.frameCount;
            _pointer = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            _stick = false;
            _scraping = false;
            _glide.Begin();
            CoverHud(true);
            ShowProgress();
            return true;
        }

        protected override void OnClosed()
        {
            base.OnClosed();
            FishTank tank = _tank;
            _tank = null;
            if (ReferenceEquals(tank, null)) return;

            // Not for a tank that is on its way out.
            if (_algae != null)
            {
                _algae.StopScraping();
            }

            tank.Removed -= Close;
            tank.Changed -= OnTankChanged;
            _glide.Begin();
            CoverHud(false);
        }

        // Someone else may finish the job first.
        private void OnTankChanged()
        {
            if (_tank.Dirt <= 0f)
            {
                Close();
            }
        }

        private Pose ViewPose()
        {
            float halfHeight = Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float halfWidth = halfHeight * view.aspect;
            Vector2 size = _pane.Size;
            float distance = Mathf.Max(size.x * 0.5f / halfWidth, size.y * 0.5f / halfHeight) / ViewFill;
            Vector3 focus = _pane.Corner + (_pane.Right * size.x + _pane.Up * size.y) * 0.5f;
            return new Pose(focus + _pane.Out * distance, Quaternion.LookRotation(-_pane.Out, _pane.Up));
        }

        private void Point()
        {
            Vector2 move = Gamepad.current != null ? Gamepad.current.leftStick.ReadValue() : Vector2.zero;
            if (move != Vector2.zero)
            {
                _stick = true;
                _pointer += move * (StickSpeed * Screen.height * Time.deltaTime);
                _pointer = Vector2.Max(Vector2.zero, Vector2.Min(_pointer, new Vector2(Screen.width, Screen.height)));
            }
            else if (Mouse.current != null && (!_stick || Mouse.current.delta.ReadValue() != Vector2.zero))
            {
                _stick = false;
                _pointer = Mouse.current.position.ReadValue();
            }
        }

        private void Scrape()
        {
            Plane glass = new Plane(_pane.Out, _pane.Corner);
            Ray ray = view.ScreenPointToRay(_pointer);
            if (!glass.Raycast(ray, out float along)) return;

            Vector3 from = ray.GetPoint(along) - _pane.Corner;
            Vector2 size = _pane.Size;
            // Kept on the glass, so the edges are easy to reach.
            Vector2 spot = new Vector2(
                Mathf.Clamp(Vector3.Dot(from, _pane.Right), 0f, size.x),
                Mathf.Clamp(Vector3.Dot(from, _pane.Up), 0f, size.y));

            bool held = Time.frameCount != _openedFrame
                && (Mouse.current != null && Mouse.current.leftButton.isPressed
                    || Gamepad.current != null && Gamepad.current.buttonSouth.isPressed);
            ShowScraper(spot, held);
            if (!held)
            {
                _scraping = false;
                return;
            }

            bool cleared = _sheet.Scrape(_scraping ? _last : spot, spot, _blade);
            _scraping = true;
            _last = spot;
            if (!cleared) return;

            _algae.Repaint();
            ShowProgress();
            if (_sheet.Left <= DoneBelow)
            {
                _tank.RequestClean();
                Close();
            }
        }

        // The scraper is drawn on the screen, over the part of the glass it clears.
        private void ShowScraper(Vector2 spot, bool pressed)
        {
            VisualElement panel = Panel;
            if (panel.panel == null) return;

            Vector2 low = OnPanel(spot - _blade * 0.5f);
            Vector2 high = OnPanel(spot + _blade * 0.5f);
            _scraper.style.left = Mathf.Min(low.x, high.x);
            _scraper.style.top = Mathf.Min(low.y, high.y);
            _scraper.style.width = Mathf.Abs(high.x - low.x);
            _scraper.style.height = Mathf.Abs(high.y - low.y);
            _scraper.EnableInClassList(PressedClass, pressed);
        }

        private Vector2 OnPanel(Vector2 spot)
        {
            Vector3 world = _pane.Corner + _pane.Right * spot.x + _pane.Up * spot.y;
            Vector3 screen = view.WorldToScreenPoint(world);
            return RuntimePanelUtils.ScreenToPanel(Panel.panel, new Vector2(screen.x, Screen.height - screen.y));
        }

        private void ShowProgress()
        {
            float done = Mathf.InverseLerp(1f, DoneBelow, _sheet.Left);
            _status.text = $"Scrape off the algae   {done * 100f:0}%";
        }
    }
}
