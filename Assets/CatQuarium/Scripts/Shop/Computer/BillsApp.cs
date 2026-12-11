using System.Collections.Generic;
using CatQuarium.Shop.Building;
using CatQuarium.Shop.Economy;
using CatQuarium.Shop.Expenses;
using CatQuarium.Shop.Staff;
using CatQuarium.Shop.Upgrades;
using UnityEngine.UIElements;
using static CatQuarium.Shop.Computer.ComputerTable;

namespace CatQuarium.Shop.Computer
{
    /// The app breaking down what the shop costs to run, by the hour and by the day, and what today has used.
    internal class BillsApp
    {
        private readonly VisualElement _root;
        private readonly ScrollView _list = new ScrollView(ScrollViewMode.Vertical);
        private readonly VisualElement _total = new VisualElement();
        private readonly Label _today = new Label();
        private readonly Dictionary<PlaceableSO, int> _counts = new Dictionary<PlaceableSO, int>();

        private ShopBills _bills;
        private BusinessUpgrades _upgrades;
        private int _shownElectricity;
        private int _shownWater;

        internal BillsApp(VisualElement root)
        {
            _root = root;
            root.Clear();
            VisualElement header = AddLine(root, "stock-header");
            AddCell(header, "Running", "stock-name");
            AddCell(header, "Rent /day", "bill-amount");
            AddCell(header, "Power /h", "bill-amount");
            AddCell(header, "Water /h", "bill-amount");
            AddCell(header, "Total /h", "bill-amount");
            AddCell(header, "Total /day", "bill-amount");

            _list.AddToClassList("stock-list");
            root.Add(_list);
            root.Add(_total);
            _today.AddToClassList("app-status");
            root.Add(_today);
        }

        internal void Bind(ShopBills bills, BusinessUpgrades upgrades)
        {
            _bills = bills;
            _upgrades = upgrades;
        }

        internal void Refresh()
        {
            if (!IsShowing()) return;

            _list.Clear();
            Charges baseCharges = new Charges();
            baseCharges.Add(_bills.GetComponent<BusinessAccount>().Config.BaseRunningCosts);
            AddRow(_list, "Shop", baseCharges, "stock-row");
            AddUpgrades();
            AddItems();

            _total.Clear();
            AddRow(_total, "Total", _bills.Current(), "stock-header");
            ShowToday();
        }

        /// Keeps today's figures current as the meter runs.
        internal void Tick()
        {
            if (IsShowing() && (_bills.UsedElectricity != _shownElectricity || _bills.UsedWater != _shownWater))
            {
                ShowToday();
            }
        }

        private bool IsShowing()
        {
            return !_root.ClassListContains("hidden") && _bills != null && _bills.IsSpawned;
        }

        private void AddUpgrades()
        {
            foreach (UpgradeTrack track in _upgrades.Catalog.Tracks)
            {
                if (track.Scope != UpgradeScope.Business) continue;

                int level = _upgrades.Level(track.Kind);
                for (int i = 0; i < level && i < track.Tiers.Count; i++)
                {
                    if (track.Tiers[i].RunningCosts.IsFree) continue;

                    Charges charges = new Charges();
                    charges.Add(track.Tiers[i].RunningCosts);
                    AddRow(_list, track.Tiers[i].Name, charges, "stock-row");
                }
            }
        }

        // One row for each kind of item that costs something, however many there are.
        private void AddItems()
        {
            _counts.Clear();
            foreach (PlacedItem placed in PlacedItem.All)
            {
                if (!placed.IsInGame || placed.Item.RunningCosts.IsFree) continue;

                _counts.TryGetValue(placed.Item, out int count);
                _counts[placed.Item] = count + 1;
            }

            foreach (KeyValuePair<PlaceableSO, int> item in _counts)
            {
                Charges charges = new Charges();
                for (int i = 0; i < item.Value; i++)
                {
                    charges.Add(item.Key.RunningCosts);
                }

                string name = $"{item.Key.DisplayName} x{item.Value}";
                if (item.Value > 1)
                {
                    RunningCosts each = item.Key.RunningCosts;
                    string day = Money.Number(each.PerDay(_bills.HoursPerDay));
                    name += $"\nEach {Money.Number(each.PerHour)}/h, {day}/day";
                }

                AddRow(_list, name, charges, "stock-row");
            }
        }

        private void AddRow(VisualElement parent, string name, Charges charges, string style)
        {
            VisualElement line = AddLine(parent, style);
            AddCell(line, name, "stock-name");
            AddCell(line, Money.Number(charges.Rent), "bill-amount");
            AddCell(line, Money.Number(charges.Electricity), "bill-amount");
            AddCell(line, Money.Number(charges.Water), "bill-amount");
            AddCell(line, Money.Number(charges.PerHour), "bill-amount");
            AddCell(line, Money.Number(charges.PerDay(_bills.HoursPerDay)), "bill-amount");
        }

        private void ShowToday()
        {
            _shownElectricity = _bills.UsedElectricity;
            _shownWater = _bills.UsedWater;
            int wage = _bills.TryGetComponent(out ShopHiring hiring) ? hiring.WageDueToday : 0;
            string with = wage > 0 ? $"rent and {Money.Format(wage)} wages" : "rent";
            _today.text = $"Used today: power {Money.Format(_shownElectricity)}, water {Money.Format(_shownWater)}.\n"
                + $"Due at End of Day, with {with}: {Money.Format(_bills.ExpectedBill() + wage)}.";
        }
    }
}
