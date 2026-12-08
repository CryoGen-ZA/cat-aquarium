using System;
using System.Collections.Generic;
using CatQuarium.Customers;
using CatQuarium.Economy;
using CatQuarium.Interaction;
using UnityEngine.UIElements;

namespace CatQuarium.Checkout
{
    /// <summary>
    /// The open till drawer: click the customer's cash into it, then click out the change.
    /// </summary>
    public class TillPanel : InteractionPanel
    {
        private const int SmallestNote = 10 * Money.PerFin;
        private const string HiddenClass = "hidden";

        private readonly List<int> _held = new List<int>();
        private readonly List<int> _change = new List<int>();

        private Label _summary;
        private Label _due;
        private Label _message;
        private VisualElement _cash;
        private VisualElement _changeSection;
        private VisualElement _drawerSection;
        private VisualElement _drawer;
        private VisualElement _tray;
        private Button _give;
        private Till _till;
        private Customer _customer;

        protected override string PanelName => "tillPanel";

        private void OnEnable()
        {
            VisualElement panel = Panel;
            _summary = panel.Q<Label>("tillSummary");
            _due = panel.Q<Label>("tillDue");
            _message = panel.Q<Label>("tillMessage");
            _cash = panel.Q("tillCash");
            _changeSection = panel.Q("tillChange");
            _drawerSection = panel.Q("tillDrawerSection");
            _drawer = panel.Q("tillDrawer");
            _tray = panel.Q("tillTray");
            _give = panel.Q<Button>("tillGive");
            _give.clicked += Give;

            _drawer.Clear();
            foreach (int face in Money.Denominations)
            {
                _drawer.Add(CreatePiece(face, () => AddChange(face)));
            }

            Hide();
        }

        private void OnDisable()
        {
            _give.clicked -= Give;
            _customer = null;
        }

        private void Update()
        {
            if (_customer == null) return;

            if (!_customer.IsSpawned || _till.Serving != _customer || _customer.Step != CustomerStep.Paying)
            {
                Close();
            }
        }

        /// Starts taking the payment of the customer at the till, unless another screen is open.
        public void Open(Till till)
        {
            Customer customer = till.Serving;
            if (customer == null || customer.Step != CustomerStep.Paying || !TryOpenPanel()) return;

            _till = till;
            _customer = customer;
            _summary.text = $"Total {Money.Format(customer.Total)}      Paying with {Money.Format(customer.Cash)}";
            Money.Split(customer.Cash, _held);
            _change.Clear();
            _message.AddToClassList(HiddenClass);
            ShowCash();
            ShowChange();
        }

        protected override void OnClosed()
        {
            base.OnClosed();
            _customer = null;
        }

        private void ShowCash()
        {
            _cash.Clear();
            for (int i = 0; i < _held.Count; i++)
            {
                int index = i;
                _cash.Add(CreatePiece(_held[i], () => Bank(index)));
            }

            if (_cash.childCount > 0)
            {
                FocusNext(_cash[0]);
            }
        }

        private void Bank(int index)
        {
            _held.RemoveAt(index);
            ShowCash();
            ShowChange();
        }

        private void ShowChange()
        {
            // Change comes only once the money is in the drawer.
            bool banked = _held.Count == 0;
            _changeSection.EnableInClassList(HiddenClass, !banked);
            _cash.parent.Q("tillCashHeader").EnableInClassList(HiddenClass, banked);
            if (!banked) return;

            // Whatever was said about the last attempt no longer applies.
            _message.AddToClassList(HiddenClass);
            int due = _customer.Cash - _customer.Total;
            int given = 0;
            _tray.Clear();
            for (int i = 0; i < _change.Count; i++)
            {
                int index = i;
                given += _change[i];
                _tray.Add(CreatePiece(_change[i], () => TakeBack(index)));
            }

            _due.text = $"Change due {Money.Format(due)}      In your paw {Money.Format(given)}";
            _drawerSection.EnableInClassList(HiddenClass, due == 0);
            _give.text = due == 0 ? "Finish sale" : "Give change";
            if (due == 0)
            {
                FocusNext(_give);
            }
        }

        private void AddChange(int face)
        {
            _change.Add(face);
            ShowChange();
        }

        private void TakeBack(int index)
        {
            _change.RemoveAt(index);
            ShowChange();
        }

        private void Give()
        {
            if (_customer == null || _held.Count > 0) return;

            int given = 0;
            foreach (int face in _change)
            {
                given += face;
            }

            _message.EnableInClassList(HiddenClass, given >= _customer.Cash - _customer.Total);
            _till.RequestPay(_customer, given);
        }

        private static Button CreatePiece(int face, Action clicked)
        {
            Button piece = new Button(clicked) { text = Money.Face(face) };
            piece.AddToClassList("money");
            piece.AddToClassList(face >= SmallestNote ? "money--note" : "money--coin");
            return piece;
        }

        private static void FocusNext(VisualElement element)
        {
            // Next update: something shown this frame cannot take focus yet.
            element.schedule.Execute(element.Focus);
        }
    }
}
