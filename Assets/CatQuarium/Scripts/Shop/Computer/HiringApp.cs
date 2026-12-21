using CatQuarium.Shop.Economy;
using CatQuarium.Shop.Staff;
using UnityEngine.UIElements;

namespace CatQuarium.Shop.Computer
{
    /// The app for putting up a job listing, answering whoever replies, and letting the worker go.
    internal class HiringApp
    {
        private readonly VisualElement _root;
        private readonly Label _title = new Label();
        private readonly Label _text = new Label();
        private readonly Button _main = new Button();
        private readonly Button _other = new Button();

        private ShopHiring _hiring;

        internal HiringApp(VisualElement root)
        {
            _root = root;
            root.Clear();
            VisualElement card = new VisualElement();
            card.AddToClassList("hiring-card");
            _title.AddToClassList("hiring-card__title");
            card.Add(_title);
            _text.AddToClassList("hiring-card__text");
            card.Add(_text);
            VisualElement buttons = new VisualElement();
            buttons.AddToClassList("hiring-card__buttons");
            foreach (Button button in new[] { _main, _other })
            {
                button.AddToClassList("os-button");
                button.AddToClassList("hiring-card__button");
                buttons.Add(button);
            }

            _main.clicked += PressMain;
            _other.clicked += PressOther;
            _main.AddToClassList("primary");
            _other.AddToClassList("danger");
            card.Add(buttons);
            root.Add(card);
        }

        internal void Bind(ShopHiring hiring)
        {
            _hiring = hiring;
        }

        internal void Refresh()
        {
            if (_root.ClassListContains("hidden") || _hiring == null || !_hiring.IsSpawned) return;

            HiringState state = _hiring.State;
            string wage = $"{Money.Format(state.Wage)} a day";
            switch (state.Stage)
            {
                case HiringStage.None:
                    Show("Need a paw?",
                        "Post a job listing for someone to mop the floor and clean the tanks.\n"
                        + "Posting is free. Whoever replies will say what they want to be paid.",
                        "Post job listing", null);
                    break;
                case HiringStage.Listed:
                    Show("Listing posted", "Waiting for someone to reply. Check back in a little while.",
                        null, "Take down listing");
                    break;
                case HiringStage.Applied:
                    Show($"{state.Name} replied", $"\"{state.Message}\"\n\nWants {wage}.", "Hire", "No thanks");
                    break;
                case HiringStage.Hired:
                    string when = !_hiring.HasStarted ? "Starts tomorrow morning."
                        : _hiring.IsWorkingHours ? "At work until night."
                        : "Gone home. Back in the morning.";
                    Show($"{state.Name} works here",
                        $"{when}\nPaid {wage}, taken at End of Day."
                        + (_hiring.HasStarted ? "\nLetting them go still pays for today." : string.Empty),
                        null, "Let go");
                    break;
            }
        }

        private void Show(string title, string text, string main, string other)
        {
            _title.text = title;
            _text.text = text;
            SetButton(_main, main);
            SetButton(_other, other);
        }

        private static void SetButton(Button button, string text)
        {
            button.text = text ?? string.Empty;
            button.EnableInClassList("hidden", text == null);
        }

        private void PressMain()
        {
            if (_hiring == null) return;

            HiringState state = _hiring.State;
            if (state.Stage == HiringStage.None)
            {
                _hiring.RequestPost();
            }
            else if (state.Stage == HiringStage.Applied)
            {
                _hiring.RequestAccept(state.Number);
            }
        }

        private void PressOther()
        {
            if (_hiring == null) return;

            HiringState state = _hiring.State;
            switch (state.Stage)
            {
                case HiringStage.Listed:
                    _hiring.RequestWithdraw();
                    break;
                case HiringStage.Applied:
                    _hiring.RequestDecline(state.Number);
                    break;
                case HiringStage.Hired:
                    _hiring.RequestDismiss();
                    break;
            }
        }
    }
}
