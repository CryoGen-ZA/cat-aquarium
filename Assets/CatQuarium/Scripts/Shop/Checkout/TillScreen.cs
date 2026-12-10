using CatQuarium.Shop.Customers;
using CatQuarium.Shop.Economy;
using UnityEngine;
using UnityEngine.UIElements;

namespace CatQuarium.Shop.Checkout
{
    /// The register's screen: what is being rung up, what has been paid and what change is due.
    public class TillScreen : MonoBehaviour
    {
        private const string HiddenClass = "hidden";

        [SerializeField] private UIDocument document;

        private (Customer, CustomerStep, int, int, int, int, bool, bool) _shown;
        private VisualElement _root;
        private bool _hovered;

        /// Lights up the Done button while the cashier points at it.
        public bool Hovered
        {
            set => _hovered = value;
        }

        /// Matches the screen to the till. Cheap to call every frame.
        public void Show(Customer customer, TillSale sale, bool refused)
        {
            VisualElement root = document.rootVisualElement;
            if (root == null) return;

            CustomerStep step = customer != null ? customer.Step : default;
            var state = (customer, step, customer != null ? customer.Total : 0,
                customer != null ? customer.GoodsCount : 0, sale?.Collected ?? -1, sale?.ChangeOut ?? -1, refused,
                _hovered);
            // A document builds fresh elements each time it is enabled.
            if (root == _root && state.Equals(_shown)) return;

            _root = root;
            _shown = state;
            bool busy = customer != null && (step == CustomerStep.Scanning || sale != null);
            root.Q("idle").EnableInClassList(HiddenClass, busy);
            root.Q("sale").EnableInClassList(HiddenClass, !busy);
            if (!busy) return;

            ShowItems(root.Q("items"), customer);
            root.Q<Label>("total").text = Money.Number(customer.Total);
            root.Q<Label>("received").text = sale != null ? Money.Number(sale.Received) : "-";
            root.Q<Label>("changeOut").text = sale != null ? Money.Number(sale.ChangeOut) : "-";
            root.Q<Label>("due").text = sale != null ? Money.Number(sale.ChangeDue) : "-";

            Label status = root.Q<Label>("status");
            status.text = sale == null ? "Scan and bag each item"
                : refused ? "Not enough change!"
                : !sale.AllCollected ? "Collect the cash"
                : sale.ChangeDue == 0 ? "Exact money"
                : sale.ChangeOut < sale.ChangeDue ? $"{Money.Number(sale.ChangeDue - sale.ChangeOut)} still to give"
                : sale.ChangeOut > sale.ChangeDue ? $"{Money.Number(sale.ChangeOut - sale.ChangeDue)} too much"
                : "Change is right";
            status.EnableInClassList("till__status--bad",
                sale != null && (refused || sale.AllCollected && sale.ChangeOut > sale.ChangeDue));
            status.EnableInClassList("till__status--good", sale != null && !refused && sale.AllCollected
                && sale.ChangeOut == sale.ChangeDue);

            VisualElement done = root.Q("done");
            done.EnableInClassList(HiddenClass, sale == null);
            done.EnableInClassList("till__done--ready", sale != null && sale.AllCollected);
            done.EnableInClassList("till__done--hovered", _hovered);
        }

        private static void ShowItems(VisualElement list, Customer customer)
        {
            list.Clear();
            for (int i = 0; i < customer.GoodsCount; i++)
            {
                Goods goods = customer.GetGoods(i);
                if (goods.Stage < GoodsStage.Scanned) continue;

                VisualElement row = new VisualElement();
                row.AddToClassList("till__item");
                row.Add(new Label(customer.NameOf(goods.IsFish, goods.Item)));
                row.Add(new Label(Money.Number(goods.Price)));
                list.Add(row);
            }
        }
    }
}
