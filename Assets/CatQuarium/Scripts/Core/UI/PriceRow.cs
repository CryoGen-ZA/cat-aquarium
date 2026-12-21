using System;
using System.Globalization;
using UnityEngine.UIElements;

namespace CatQuarium.Core.UI
{
    /// A name, an amount with the recommended one under it, and buttons that step it up and down or reset it.
    public class PriceRow
    {
        // In cents.
        private static readonly int[] Steps = { -1000, -100, -5, 5, 100, 1000 };

        private readonly Label _name = new Label();
        private readonly Label _amount = new Label();
        private readonly Label _recommended = new Label();
        private readonly Button _reset;
        private Button _raise;
        private bool _canReset;

        /// Raised with the size of the step wanted, negative to lower.
        public event Action<int> Stepped;

        /// Raised when the recommended amount is wanted back.
        public event Action Reset;

        public VisualElement Element { get; } = new VisualElement();

        public PriceRow()
        {
            Element.AddToClassList("row");
            _name.AddToClassList("row__label");
            _amount.AddToClassList("price__amount");
            Element.Add(_name);
            _recommended.AddToClassList("price__recommended");
            VisualElement amounts = new VisualElement();
            amounts.AddToClassList("price__amounts");
            amounts.Add(_amount);
            amounts.Add(_recommended);
            Element.Add(amounts);
            foreach (int step in Steps)
            {
                Button button = new Button(() => Stepped?.Invoke(step)) { text = (step / 100m).ToString("+0.##;-0.##", CultureInfo.InvariantCulture) };
                button.AddToClassList("button");
                button.AddToClassList("price__button");
                if (step < 0) button.AddToClassList("decrease");
                Element.Add(button);
                if (step == 5)
                {
                    _raise = button;
                }
            }

            _reset = new Button(OnReset) { text = "Reset" };
            _reset.AddToClassList("button");
            _reset.AddToClassList("secondary");
            _reset.AddToClassList("price__button");
            _reset.AddToClassList("price__reset");
            Element.Add(_reset);
        }

        public void Show(string name, string amount, string recommended, bool canReset)
        {
            _name.text = name;
            _amount.text = amount;
            _recommended.text = $"Recommended {recommended}";
            _canReset = canReset;
            // Not disabled, which would take a gamepad's focus away as soon as it is pressed.
            _reset.EnableInClassList(ListRow.RefusedClass, !canReset);
            Element.RemoveFromClassList("hidden");
        }

        /// Puts a gamepad or keyboard on the row.
        public void Focus()
        {
            // Next update: a row or screen shown this frame cannot take focus yet.
            _raise.schedule.Execute(_raise.Focus);
        }

        private void OnReset()
        {
            if (!_canReset) return;

            Reset?.Invoke();
        }
    }
}
