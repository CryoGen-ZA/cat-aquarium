using CatQuarium.Shop.Customers;
using CatQuarium.Player.Interaction;
using CatQuarium.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace CatQuarium.Shop.Checkout
{
    /// <summary>
    /// The local player at a till: the camera moves over the counter, and the cursor picks up money and gives change.
    /// A gamepad moves the cursor with the left stick and clicks with the south button. E or Escape leaves.
    /// </summary>
    public class TillPanel : InteractionPanel
    {
        private const float Reach = 4f;
        // Screen heights a second.
        private const float StickSpeed = 0.8f;

        [SerializeField] private Camera view;
        [SerializeField] private float glideSeconds = 0.35f;

        private readonly RaycastHit[] _hits = new RaycastHit[16];

        private Till _till;
        private Customer _customer;
        private ViewGlide _glide;
        private TillTarget _hovered;
        private Vector2 _pointer;
        private bool _stick;
        private VisualElement _reticle;
        private int _openedFrame;

        protected override string PanelName => "tillPanel";

        private void OnEnable()
        {
            _glide = new ViewGlide(view);
            _reticle = Panel.Q("tillPointer");
            Hide();
        }

        private void LateUpdate()
        {
            // Here, after the controller's update, so that the same press does not also free the cursor.
            if (_till != null && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Close();
            }

            // The sale is over, or the customer gave up.
            if (_till != null && (_till.Serving != _customer || _customer == null
                    || _customer.Step != CustomerStep.Paying || _customer.IsSettled))
            {
                Close();
            }

            if (_till == null)
            {
                _glide.Update(null, glideSeconds);
                return;
            }

            Transform eye = _till.ViewPoint;
            _glide.Update(new Pose(eye.position, eye.rotation), glideSeconds);
            Point();
            Click();
        }

        private void OnDisable()
        {
            if (_till != null)
            {
                Close();
            }
        }

        /// Starts serving at a till, unless another screen is open.
        public bool TryUse(Till till)
        {
            if (!isActiveAndEnabled || till.Serving == null || !TryOpenPanel()) return false;

            _till = till;
            _customer = till.Serving;
            _openedFrame = Time.frameCount;
            _pointer = new Vector2(Screen.width, Screen.height) * 0.5f;
            _stick = false;
            _glide.Begin();
            CoverHud(true);
            till.SetClickable(true);
            return true;
        }

        /// Steps away from the till.
        public void Leave()
        {
            Close();
        }

        protected override void OnClosed()
        {
            base.OnClosed();
            Till till = _till;
            _till = null;
            Hover(null);
            if (till == null) return;

            _glide.Begin();
            CoverHud(false);
            till.SetClickable(false);
            till.Counter.TakeBackAll();
            till.Left();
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

            _reticle.EnableInClassList("hidden", !_stick);
            if (_stick && _reticle.panel != null)
            {
                Vector2 spot = RuntimePanelUtils.ScreenToPanel(_reticle.panel,
                    new Vector2(_pointer.x, Screen.height - _pointer.y));
                _reticle.style.left = spot.x;
                _reticle.style.top = spot.y;
            }

            Hover(Find(view.ScreenPointToRay(_pointer)));
        }

        // The nearest clickable thing, looking through everything else, including the cashier's own body.
        private TillTarget Find(Ray ray)
        {
            int count = Physics.RaycastNonAlloc(ray, _hits, Reach, ~0, QueryTriggerInteraction.Collide);
            TillTarget nearest = null;
            float distance = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                if (_hits[i].distance < distance && _hits[i].collider.TryGetComponent(out TillTarget target))
                {
                    nearest = target;
                    distance = _hits[i].distance;
                }
            }

            return nearest;
        }

        private void Hover(TillTarget target)
        {
            if (_hovered == target) return;

            if (_hovered != null)
            {
                _hovered.Hover(false);
            }

            _hovered = target;
            if (_till != null)
            {
                _till.Screen.Hovered = target != null && target.Kind == TillTargetKind.Done;
            }

            if (target != null)
            {
                target.Hover(true);
            }
        }

        private void Click()
        {
            bool pressed = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame
                || Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame;
            if (!pressed || Time.frameCount == _openedFrame || _hovered == null) return;

            TillCounter counter = _till.Counter;
            switch (_hovered.Kind)
            {
                case TillTargetKind.Cash:
                    _till.RequestCollect(_hovered.Value);
                    break;
                case TillTargetKind.Slot:
                    _till.ClearRefusal();
                    counter.AddChange(_hovered.Value);
                    break;
                case TillTargetKind.Change:
                    _till.ClearRefusal();
                    counter.TakeBack(_hovered.Value);
                    break;
                case TillTargetKind.Done when counter.Sale != null && counter.Sale.AllCollected:
                    _till.Pay(counter.Sale);
                    break;
            }
        }
    }
}
