using System;
using System.Collections.Generic;
using CatQuarium.Shop.Economy;
using CatQuarium.Player;
using CatQuarium.Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace CatQuarium.Shop.Building
{
    /// Screen showing everything that can be built, a tab for each category. Choosing one starts placing it.
    public class BuildMenuPanel : TabbedMenu
    {
        [SerializeField] private BuildCatalogSO catalog;
        [SerializeField] private PlayerBuilder builder;

        private readonly List<RowList> _lists = new List<RowList>();
        private readonly List<List<int>> _items = new List<List<int>>();
        private int _shownBalance;

        protected override string PanelName => "buildMenu";
        protected override string TabViewName => "buildTabs";
        protected override int TabCount => _lists.Count;
        protected override bool CanOpen => builder.CanOpenMenu;

        private void Update()
        {
            if (IsOpen && builder.Balance != _shownBalance)
            {
                Refresh();
            }
        }

        protected override void SetUpTabs(TabView tabs)
        {
            _lists.Clear();
            _items.Clear();
            tabs.Clear();
            foreach (PlaceableCategory category in Enum.GetValues(typeof(PlaceableCategory)))
            {
                int column = _lists.Count;
                Tab tab = new Tab(category.ToString());
                tabs.Add(tab);
                RowList list = new RowList(tab, "Place", "Nothing here yet.");
                list.Clicked += row => Choose(_items[column][row]);
                _lists.Add(list);
                _items.Add(new List<int>());
            }
        }

        protected override void OnOpened()
        {
            builder.StopPlacing();
            Refresh();
        }

        protected override void OnTabShown(int tab)
        {
            _lists[tab].Select(0);
        }

        private void Refresh()
        {
            _shownBalance = builder.Balance;
            for (int column = 0; column < _lists.Count; column++)
            {
                RowList list = _lists[column];
                _items[column].Clear();
                list.Begin();
                for (int i = 0; i < catalog.Items.Count; i++)
                {
                    if (catalog.Items[i].Category != (PlaceableCategory)column) continue;

                    _items[column].Add(i);
                    PlaceableSO item = catalog.Items[i];
                    string running = item.RunningCosts.Describe(builder.BilledHoursPerDay);
                    list.Add($"{item.DisplayName}   {Money.Format(item.Price)}   {running}",
                        builder.CanAfford(item) ? null : "not enough Fins", item.Icon);
                }

                list.End();
            }
        }

        private void Choose(int item)
        {
            Close();
            builder.StartPlacing(item);
        }
    }
}
