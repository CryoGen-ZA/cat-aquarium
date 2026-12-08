using System;
using UnityEngine.UIElements;

namespace CatQuarium.UI
{
    /// A name, an amount and buttons that step it up and down.
    public class PriceRow
    {
        private static readonly int[] Steps = { -10, -1, 1, 10 };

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
                Button button = new Button(() => Stepped?.Invoke(step)) { text = step.ToString("+0;-0") };
                button.AddToClassList("button");
                button.AddToClassList("price__button");
                Element.Add(button);
                if (step == 1)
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
