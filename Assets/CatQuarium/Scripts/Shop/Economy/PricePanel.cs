using CatQuarium.Player.Interaction;
using CatQuarium.Core.UI;
using UnityEngine.UIElements;

namespace CatQuarium.Shop.Economy
{
    /// Screen for setting the price of one kind of item.
    public class PricePanel : InteractionPanel
    {
        private PriceRow _row;
        private PriceList _prices;
        private ISellable _item;

        protected override string PanelName => "pricePanel";

        private void OnEnable()
        {
            VisualElement host = Panel.Q("priceList");
            host.Clear();
            _row = new PriceRow();
            host.Add(_row.Element);
            _row.Stepped += Step;
            _row.Reset += ResetPrice;
            Hide();
        }

        private void OnDisable()
        {
            _row.Stepped -= Step;
            _row.Reset -= ResetPrice;
            Forget();
        }

        /// Shows an item's price, unless another screen is open.
        public void Open(ISellable item)
        {
            if (_prices == null)
            {
                _prices = FindAnyObjectByType<PriceList>();
            }

            if (_prices == null || !TryOpenPanel()) return;

            _item = item;
            _prices.Changed += Refresh;
            Refresh();
            _row.Focus();
        }

        protected override void OnClosed()
        {
            base.OnClosed();
            Forget();
        }

        private void Forget()
        {
            if (_item == null) return;

            _prices.Changed -= Refresh;
            _item = null;
        }

        private void Refresh()
        {
            int price = _prices.Get(_item);
            _row.Show(_item.DisplayName, Money.Format(price), Money.Format(_item.DefaultPrice),
                price != _item.DefaultPrice);
        }

        private void Step(int step)
        {
            _prices.RequestStep(_item.PriceKey, _item.DefaultPrice, step);
        }

        private void ResetPrice()
        {
            _prices.RequestReset(_item.PriceKey);
        }
    }
}
