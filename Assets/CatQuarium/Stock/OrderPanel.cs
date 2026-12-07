using CatQuarium.Day;
using CatQuarium.Interaction;
using CatQuarium.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace CatQuarium.Stock
{
    /// Screen for ordering crates of stock.
    public class OrderPanel : InteractionPanel
    {
        [SerializeField] private ProductCatalogSO catalog;
        [SerializeField] private PlayerCarrier carrier;
        [SerializeField] private EndDayButton endDay;

        private RowList _list;
        private DeliveryArea _delivery;
        private int _selected;

        protected override string PanelName => "orderPanel";

        private void OnEnable()
        {
            VisualElement host = Panel.Q("orderList");
            host.Clear();
            _list = new RowList(host, "Order", "Nothing to order.");
            _list.Clicked += Order;
            DeliveryArea.Changed += Refresh;
            Hide();
        }

        private void OnDisable()
        {
            _list.Clicked -= Order;
            DeliveryArea.Changed -= Refresh;
        }

        /// Shows the order list, unless another screen is open.
        public void Open()
        {
            if (!TryOpenPanel()) return;

            if (_delivery == null)
            {
                _delivery = FindAnyObjectByType<DeliveryArea>();
            }

            _selected = 0;
            endDay.Refresh();
            Refresh();
        }

        private void Refresh()
        {
            if (!IsOpen) return;

            string refusal = _delivery.TryFindFreeSpot(catalog.CrateSize, out _) ? null : "no room";
            _list.Begin();
            foreach (ProductSO product in catalog.Products)
            {
                _list.Add($"{product.DisplayName}   crate of {product.PerCrate}", refusal);
            }

            _list.End();
            _list.Select(_selected);
        }

        private void Order(int index)
        {
            _selected = index;
            carrier.RequestOrder(index);
        }
    }
}
