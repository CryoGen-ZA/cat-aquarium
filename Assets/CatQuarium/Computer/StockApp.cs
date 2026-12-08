using System.Collections.Generic;
using CatQuarium.Economy;
using CatQuarium.Stock;
using UnityEngine;
using UnityEngine.UIElements;

namespace CatQuarium.Computer
{
    /// The app listing each product's stock on shelves and in crates, with a button to order a crate.
    internal class StockApp
    {
        private class Row
        {
            public Label Shelved;
            public Label Crated;
            public Label Total;
            public Button Order;
        }

        private readonly VisualElement _root;
        private readonly ProductCatalogSO _catalog;
        private readonly Row[] _rows;
        private readonly Label _status;
        private readonly int[] _shelved;
        private readonly int[] _crated;

        private PlayerCarrier _carrier;
        private BusinessAccount _account;
        private DeliveryArea _delivery;

        internal StockApp(VisualElement root, ProductCatalogSO catalog)
        {
            _root = root;
            _catalog = catalog;
            int count = catalog.Products.Count;
            _rows = new Row[count];
            _shelved = new int[count];
            _crated = new int[count];

            root.Clear();
            VisualElement header = AddLine(root, "stock-header");
            AddCell(header, "Item", "stock-name");
            AddCell(header, "Shelves", "stock-count");
            AddCell(header, "Crates", "stock-count");
            AddCell(header, "Total", "stock-count");
            AddCell(header, "Order a crate", "stock-order");

            ScrollView list = new ScrollView(ScrollViewMode.Vertical);
            list.AddToClassList("stock-list");
            root.Add(list);
            for (int i = 0; i < count; i++)
            {
                ProductSO product = catalog.Products[i];
                VisualElement line = AddLine(list, "stock-row");
                AddCell(line, product.DisplayName, "stock-name");
                Row row = new Row
                {
                    Shelved = AddCell(line, "0", "stock-count"),
                    Crated = AddCell(line, "0", "stock-count"),
                    Total = AddCell(line, "0", "stock-count"),
                    Order = new Button { text = $"{product.PerCrate} for {Money.Format(product.CratePrice)}" }
                };
                int index = i;
                row.Order.clicked += () => Order(index);
                row.Order.AddToClassList("os-button");
                row.Order.AddToClassList("stock-order");
                line.Add(row.Order);
                _rows[i] = row;
            }

            _status = new Label();
            _status.AddToClassList("app-status");
            root.Add(_status);
        }

        internal void Bind(PlayerCarrier carrier, BusinessAccount account)
        {
            _carrier = carrier;
            _account = account;
            _delivery = Object.FindAnyObjectByType<DeliveryArea>();
        }

        internal void Refresh()
        {
            if (_root.ClassListContains("hidden") || _carrier == null || _account == null) return;

            Count();
            bool room = _delivery != null && _delivery.TryFindFreeSpot(_catalog.CrateSize, out _);
            for (int i = 0; i < _rows.Length; i++)
            {
                Row row = _rows[i];
                row.Shelved.text = _shelved[i].ToString();
                row.Crated.text = _crated[i].ToString();
                row.Total.text = (_shelved[i] + _crated[i]).ToString();
                row.Order.SetEnabled(
                    PlayerCarrier.OrderRefusal(room, _catalog.Products[i].CratePrice, _account.Balance) == null);
            }

            _status.text = room ? "Crates arrive in the backroom." : "No room for a delivery. Clear a spot first.";
        }

        private void Count()
        {
            System.Array.Clear(_shelved, 0, _shelved.Length);
            System.Array.Clear(_crated, 0, _crated.Length);
            foreach (ProductShelf shelf in Object.FindObjectsByType<ProductShelf>())
            {
                // A shelf being previewed for building is not in the game.
                if (!shelf.IsSpawned) continue;

                for (int spot = 0; spot < shelf.SpotCount; spot++)
                {
                    Add(_shelved, shelf.GetStock(spot));
                }
            }

            foreach (StockCrate crate in Object.FindObjectsByType<StockCrate>())
            {
                if (crate.IsSpawned)
                {
                    Add(_crated, crate.Contents);
                }
            }
        }

        private static void Add(IList<int> totals, SpotStock stock)
        {
            if (!stock.IsEmpty)
            {
                totals[stock.Product] += stock.Count;
            }
        }

        private void Order(int product)
        {
            _carrier.RequestOrder(product);
        }

        private static VisualElement AddLine(VisualElement parent, string style)
        {
            VisualElement line = new VisualElement();
            line.AddToClassList("stock-line");
            line.AddToClassList(style);
            parent.Add(line);
            return line;
        }

        private static Label AddCell(VisualElement line, string text, string style)
        {
            Label cell = new Label(text);
            cell.AddToClassList(style);
            line.Add(cell);
            return cell;
        }
    }
}
