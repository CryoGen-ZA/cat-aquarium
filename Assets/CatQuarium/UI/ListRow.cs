using System;
using UnityEngine.UIElements;

namespace CatQuarium.UI
{
    /// One line in a list, usually with a button that acts on it.
    public class ListRow
    {
        private const string RefusedClass = "button--refused";

        private readonly Label _label = new Label();
        private readonly Action<int> _clicked;
        private int _index;
        private bool _refused;

        public VisualElement Element { get; } = new VisualElement();
        public Button Button { get; } = new Button();

        /// <summary>
        /// Creates an empty line.
        /// </summary>
        /// <param name="buttonCaption">Text on the button, or null for a line without one.</param>
        /// <param name="clicked">Called with the line's index when the button is used.</param>
        public ListRow(string buttonCaption, Action<int> clicked)
        {
            _clicked = clicked;
            Element.AddToClassList("row");
            _label.AddToClassList("row__label");
            Button.AddToClassList("button");
            Button.AddToClassList("row__button");
            Button.text = buttonCaption;
            Button.clicked += OnClicked;
            Button.EnableInClassList("hidden", buttonCaption == null);
            Element.Add(_label);
            Element.Add(Button);
        }

        /// <summary>
        /// Displays a line.
        /// </summary>
        /// <param name="text">What the line is about.</param>
        /// <param name="index">Passed back when the button is clicked.</param>
        /// <param name="refusal">Why the button cannot be used, or null if it can.</param>
        public void Show(string text, int index, string refusal)
        {
            _index = index;
            _refused = refusal != null;
            _label.text = _refused ? $"{text}   ({refusal})" : text;
            // Not disabled, which would stop a gamepad resting on it.
            Button.EnableInClassList(RefusedClass, _refused);
            Element.RemoveFromClassList("hidden");
        }

        private void OnClicked()
        {
            if (_refused) return;

            _clicked(_index);
        }
    }
}
