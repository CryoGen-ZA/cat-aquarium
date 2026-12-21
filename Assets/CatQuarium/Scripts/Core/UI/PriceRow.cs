using System;
using System.Globalization;
using UnityEngine.UIElements;

namespace CatQuarium.Core.UI
{
    /// A name, an amount and buttons that step it up and down.
    public class PriceRow
    {
        // In cents.
        private static readonly int[] Steps = { -1000, -100, -5, 5, 100, 1000 };

        private readonly Label _name = new Label();
        private readonly Label _amount = new Label();
        private Button _raise;

        /// Raised with the size of the step wanted, negative to lower.
        public event Action<int> Stepped;

        public VisualElement Element { get; } = new VisualElement();

        public PriceRow()
        {
            Element.AddToClassList("row");
            _name.AddToClassList("row__label");
            _amount.AddToClassList("price__amount");
            Element.Add(_name);
            Element.Add(_amount);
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
        }

        public void Show(string name, string amount)
        {
            _name.text = name;
            _amount.text = amount;
            Element.RemoveFromClassList("hidden");
        }

        /// Puts a gamepad or keyboard on the row.
        public void Focus()
        {
            // Next update: a row or screen shown this frame cannot take focus yet.
            _raise.schedule.Execute(_raise.Focus);
        }
    }
}
