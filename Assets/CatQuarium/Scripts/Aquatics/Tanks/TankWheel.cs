using CatQuarium.Player.Interaction;
using CatQuarium.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace CatQuarium.Aquatics.Tanks
{
    /// <summary>
    /// The circle on the crosshair for the tank you are looking at. Tapping the interact button opens the tank's screen;
    /// holding it brings up choices, picked by moving the mouse or stick towards one and letting go.
    /// </summary>
    public class TankWheel : MonoBehaviour
    {
        private const float HoldSeconds = 0.25f;
        // How far the mouse can pull from the middle, and how far counts as pointing at a slice.
        private const float PointerReach = 80f;
        private const float DeadZone = 30f;
        // Feeding at the top, then clockwise cleaning and information.
        private const int Feed = 0;
        private const int Clean = 1;
        private const int Information = 2;
        private const int Choices = 3;
        private const float FirstChoiceAngle = 0f;
        private const string HiddenClass = "hidden";
        private const string ChosenClass = "wheel__slice--chosen";
        private const string OffClass = "wheel__slice--off";
        private const string IconOffClass = "wheel__icon--off";

        [SerializeField] private FirstPersonController player;
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private UIDocument document;
        [SerializeField] private TankPanel panel;
        [SerializeField] private GlassCleaningPanel cleaning;
        [SerializeField] private FeedingPanel feeding;
        [SerializeField] private InputActionReference interact;
        [SerializeField] private InputActionReference look;

        private VisualElement _wheel;
        private VisualElement _slices;
        private VisualElement[] _choiceSlices;
        private VisualElement _feedIcon;
        private Label _name;
        private Label _water;
        private Label _space;
        private Label _dirt;
        private FishTank _shown;
        private FishTank _pressed;
        private bool _holding;
        private float _held;
        private Vector2 _pointer;
        private bool _usingStick;
        private int _choice;
        private bool _hungry;

        private bool SlicesShown => _holding && _held >= HoldSeconds;

        private void OnEnable()
        {
            VisualElement root = document.rootVisualElement;
            _wheel = root.Q("tankWheel");
            _slices = root.Q("wheelSlices");
            _choiceSlices = new[] { root.Q("wheelFeed"), root.Q("wheelClean"), root.Q("wheelInfo") };
            _feedIcon = root.Q("wheelFeedIcon");
            _name = root.Q<Label>("wheelName");
            _water = root.Q<Label>("wheelWater");
            _space = root.Q<Label>("wheelSpace");
            _dirt = root.Q<Label>("wheelDirt");
            _wheel.AddToClassList(HiddenClass);
        }

        /// The interact button went down on a tank.
        public void Press(FishTank tank)
        {
            _pressed = tank;
            _holding = true;
            _held = 0f;
            _pointer = Vector2.zero;
            _usingStick = false;
            Choose(RadialChoice.None);
        }

        private void Update()
        {
            FishTank aimed = interactor.Target as FishTank;
            Show(aimed);
            // Hunger comes with the time of day, which no tank event announces.
            if (_shown != null && _shown.IsHungry != _hungry)
            {
                Refresh();
            }

            if (!_holding) return;

            // Looked or walked away, freed the cursor, opened a screen, or the tank went.
            if (aimed == null || aimed != _pressed)
            {
                Release();
                return;
            }

            if (!interact.action.IsPressed())
            {
                Finish();
                return;
            }

            _held += Time.deltaTime;
            if (!SlicesShown) return;

            player.LookLocked = true;
            _slices.RemoveFromClassList(HiddenClass);
            Point();
        }

        private void OnDisable()
        {
            Release();
            Show(null);
        }

        private void Show(FishTank tank)
        {
            if (tank == _shown) return;

            // Not a null check: a removed tank still has to be let go of.
            if (!ReferenceEquals(_shown, null))
            {
                _shown.Changed -= Refresh;
            }

            _shown = tank;
            _wheel?.EnableInClassList(HiddenClass, tank == null);
            if (tank == null) return;

            tank.Changed += Refresh;
            Refresh();
        }

        private void Refresh()
        {
            _name.text = _shown.Tank.DisplayName;
            _water.text = _shown.WaterName;
            _space.text = $"Space {TankRules.UsedSpace(_shown.Contents)}/{_shown.Tank.Space}";
            _hungry = _shown.IsHungry;
            _choiceSlices[Feed].EnableInClassList(OffClass, !_hungry);
            _feedIcon.EnableInClassList(IconOffClass, !_hungry);
            _dirt.text = $"Dirt {_shown.Dirt * 100f:0}%" + (_hungry ? "   Hungry" : string.Empty);
        }

        private void Point()
        {
            Vector2 input = look.action.ReadValue<Vector2>();
            if (input != Vector2.zero)
            {
                _usingStick = !(look.action.activeControl?.device is Pointer);
                // The mouse gives movement to add up; a stick gives where it is.
                _pointer = _usingStick
                    ? input * PointerReach
                    : Vector2.ClampMagnitude(_pointer + input, PointerReach);
            }
            else if (_usingStick)
            {
                _pointer = Vector2.zero;
            }

            Choose(RadialChoice.Pick(_pointer, Choices, FirstChoiceAngle, DeadZone));
        }

        private void Choose(int choice)
        {
            _choice = choice;
            for (int i = 0; i < _choiceSlices.Length; i++)
            {
                _choiceSlices[i].EnableInClassList(ChosenClass, i == choice);
            }
        }

        private void Finish()
        {
            bool tapped = !SlicesShown;
            FishTank tank = _pressed;
            int choice = _choice;
            Release();

            if (tapped || choice == Information)
            {
                panel.Open(tank);
            }
            else if (choice == Feed)
            {
                feeding.TryUse(tank);
            }
            else if (choice == Clean)
            {
                cleaning.TryUse(tank);
            }
        }

        private void Release()
        {
            if (!_holding) return;

            _holding = false;
            _pressed = null;
            player.LookLocked = false;
            _slices?.AddToClassList(HiddenClass);
        }
    }
}
