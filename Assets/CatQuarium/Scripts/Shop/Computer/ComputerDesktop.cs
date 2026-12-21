using CatQuarium.Environment.Day;
using CatQuarium.Player;
using CatQuarium.Shop.Economy;
using CatQuarium.Shop.Expenses;
using CatQuarium.Shop.Staff;
using CatQuarium.Shop.Stock;
using CatQuarium.Shop.Upgrades;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace CatQuarium.Shop.Computer
{
    /// <summary>
    /// What the monitor shows: a desktop of apps for the local player using it, and otherwise a screensaver. The panel
    /// is drawn to a texture on the monitor, and the mouse is mapped onto it.
    /// </summary>
    public class ComputerDesktop : MonoBehaviour
    {
        [SerializeField] private UIDocument document;
        [Tooltip("The quad showing the panel's texture.")]
        [SerializeField] private Transform screen;
        [SerializeField] private ProductCatalogSO products;
        [SerializeField] private EndDayButton endDay;

        private StockApp _stock;
        private UpgradesApp _upgrades;
        private BillsApp _bills;
        private HiringApp _hiringApp;
        private ShopHiring _hiring;
        private VisualElement _desktop;
        private VisualElement _screensaver;
        private VisualElement _window;
        private Label _windowTitle;
        private Button _openIcon;
        private Label _screensaverText;
        private Label _balanceLabel;
        private Label _clock;

        // Set only while the local player is at the computer.
        private Camera _viewer;
        private StickPointer _pointer;
        private BusinessAccount _account;
        private DayCycle _cycle;
        private int _shownBalance;
        private int _shownDay;
        private DayPhase _shownPhase;
        private bool _stale;

        public Transform Screen => screen;

        /// Everything drawn on the monitor.
        internal VisualElement Root => document.rootVisualElement;

        private void OnEnable()
        {
            VisualElement root = document.rootVisualElement;
            _desktop = root.Q("desktop");
            _screensaver = root.Q("screensaver");
            _screensaverText = root.Q<Label>("screensaverText");
            _window = root.Q("window");
            _windowTitle = root.Q<Label>("windowTitle");
            _balanceLabel = root.Q<Label>("balance");
            _clock = root.Q<Label>("clock");

            _stock = new StockApp(root.Q("stockApp"), products);
            _upgrades = new UpgradesApp(root.Q("upgradesApp"));
            _bills = new BillsApp(root.Q("billsApp"));
            _hiringApp = new HiringApp(root.Q("hiringApp"));
            root.Q<Button>("stockIcon").clicked += OpenStock;
            root.Q<Button>("upgradesIcon").clicked += OpenUpgrades;
            root.Q<Button>("billsIcon").clicked += OpenBills;
            root.Q<Button>("hiringIcon").clicked += OpenHiring;
            root.Q<Button>("windowClose").clicked += CloseWindow;
            document.panelSettings.SetScreenToPanelSpaceFunction(ToPanel);
            DeliveryArea.Changed += MarkStale;
            ShowIdle(false);
        }

        private void Update()
        {
            if (_viewer == null) return;

            if (_account != null && _account.Balance != _shownBalance)
            {
                _shownBalance = _account.Balance;
                _balanceLabel.text = Money.Format(_shownBalance);
                _stale = true;
            }

            if (_cycle != null && (_cycle.Day != _shownDay || _cycle.Phase != _shownPhase))
            {
                _shownDay = _cycle.Day;
                _shownPhase = _cycle.Phase;
                _clock.text = $"Day {_shownDay}  {_shownPhase}";
                _stale = true;
            }

            // Once a frame at most, and after anything removed this frame has gone.
            if (_stale)
            {
                _stale = false;
                _stock.Refresh();
                _upgrades.Refresh();
                _bills.Refresh();
                _hiringApp.Refresh();
            }

            _bills.Tick();
        }

        private void OnDisable()
        {
            VisualElement root = document.rootVisualElement;
            if (root != null)
            {
                root.Q<Button>("stockIcon").clicked -= OpenStock;
                root.Q<Button>("upgradesIcon").clicked -= OpenUpgrades;
                root.Q<Button>("billsIcon").clicked -= OpenBills;
                root.Q<Button>("hiringIcon").clicked -= OpenHiring;
                root.Q<Button>("windowClose").clicked -= CloseWindow;
            }

            document.panelSettings.SetScreenToPanelSpaceFunction(null);
            DeliveryArea.Changed -= MarkStale;
            ShowIdle(false);
        }

        /// Shows the desktop to the local player, who sees it through <paramref name="viewer"/>.
        public void Open(Camera viewer, PlayerCarrier carrier, PlayerUpgrades upgrades)
        {
            _viewer = viewer;
            _account = FindAnyObjectByType<BusinessAccount>();
            _cycle = FindAnyObjectByType<DayCycle>();
            _shownBalance = -1;
            _shownDay = 0;
            _stock.Bind(carrier, _account);
            _upgrades.Bind(upgrades, BusinessUpgrades.Instance, _account);
            _bills.Bind(_account.GetComponent<ShopBills>(), BusinessUpgrades.Instance);
            StopWatchingHiring();
            _hiring = _account.GetComponent<ShopHiring>();
            _hiringApp.Bind(_hiring);
            if (_hiring != null)
            {
                _hiring.Changed += MarkStale;
            }

            _screensaver.AddToClassList("hidden");
            _desktop.RemoveFromClassList("hidden");
            CloseWindow();
            endDay.Refresh();
            _stale = true;
        }

        /// Works the desktop with a pointer. Call once a frame while the local player is at the computer.
        public void Work(StickPointer pointer)
        {
            if (_pointer != pointer)
            {
                _pointer = pointer;
                pointer.TakeOver(Root);
            }

            pointer.Work(Root.panel, OnMonitor(pointer.Position));
        }

        /// Puts up the screensaver.
        public void ShowIdle(bool inUse)
        {
            _viewer = null;
            _pointer = null;
            _upgrades?.Unbind();
            StopWatchingHiring();
            _desktop?.AddToClassList("hidden");
            _screensaver?.RemoveFromClassList("hidden");
            if (_screensaverText != null)
            {
                _screensaverText.text = inUse ? "In use" : "Cat-OS";
            }
        }

        public void OpenStock()
        {
            Show("Stock", "stock");
        }

        public void OpenUpgrades()
        {
            Show("Upgrades", "upgrades");
        }

        public void OpenBills()
        {
            Show("Bills", "bills");
        }

        public void OpenHiring()
        {
            Show("Hiring", "hiring");
        }

        private void Show(string title, string app)
        {
            _openIcon?.RemoveFromClassList("icon--open");
            _openIcon = _desktop.Q<Button>(app + "Icon");
            _openIcon.AddToClassList("icon--open");
            _windowTitle.text = title;
            _window.RemoveFromClassList("hidden");
            string appName = app + "App";
            foreach (VisualElement each in _window.Q(className: "window__body").Children())
            {
                each.EnableInClassList("hidden", each.name != appName);
            }

            _stale = true;
        }

        private void CloseWindow()
        {
            _openIcon?.RemoveFromClassList("icon--open");
            _openIcon = null;
            _window.AddToClassList("hidden");
        }

        private void StopWatchingHiring()
        {
            if (_hiring != null)
            {
                _hiring.Changed -= MarkStale;
                _hiring = null;
            }
        }

        private void MarkStale()
        {
            _stale = true;
        }

        /// <summary>
        /// Where a ray meets a monitor, in the pixels of the panel drawn on it.
        /// </summary>
        /// <param name="ray">From the viewer through the mouse.</param>
        /// <param name="screen">A unit quad seen from its negative Z side, scaled to the monitor.</param>
        /// <param name="size">The panel's width and height in pixels.</param>
        /// <returns>Not a number if the ray misses.</returns>
        public static Vector2 PanelPoint(Ray ray, Transform screen, Vector2 size)
        {
            Vector2 nowhere = new Vector2(float.NaN, float.NaN);
            if (!new Plane(screen.forward, screen.position).Raycast(ray, out float distance)) return nowhere;

            Vector3 local = screen.InverseTransformPoint(ray.GetPoint(distance));
            if (Mathf.Abs(local.x) > 0.5f || Mathf.Abs(local.y) > 0.5f) return nowhere;

            return new Vector2((local.x + 0.5f) * size.x, (0.5f - local.y) * size.y);
        }

        // Nowhere unless the local player is using the computer.
        private Vector2 ToPanel(Vector2 ignored)
        {
            // The stick's pointer works the desktop itself, so the mouse must not light anything up meanwhile.
            bool mouse = Mouse.current != null && (_pointer == null || !_pointer.UsingStick);
            return _viewer == null || !mouse
                ? new Vector2(float.NaN, float.NaN)
                : OnMonitor(Mouse.current.position.ReadValue());
        }

        private Vector2 OnMonitor(Vector2 point)
        {
            RenderTexture texture = document.panelSettings.targetTexture;
            return PanelPoint(_viewer.ScreenPointToRay(point), screen, new Vector2(texture.width, texture.height));
        }
    }
}
