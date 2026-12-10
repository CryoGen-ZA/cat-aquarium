using System;
using System.Collections.Generic;
using CatQuarium.Economy;
using CatQuarium.Player;
using CatQuarium.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace CatQuarium.Building
{
    /// Screen showing everything that can be built, a tab for each category. Choosing one starts placing it.
    public class BuildMenuPanel : PlayerMenu
    {
        [SerializeField] private BuildCatalogSO catalog;
        [SerializeField] private PlayerBuilder builder;
        [SerializeField] private InputActionReference toggle;
        [SerializeField] private InputActionReference previousTab;
        [SerializeField] private InputActionReference nextTab;

        private readonly List<RowList> _lists = new List<RowList>();
        private readonly List<List<int>> _items = new List<List<int>>();
        private TabView _tabs;
        // Kept while the menu is closed, so it reopens where it was left.
        private int _tab;
        private int _shownBalance;

        protected override string PanelName => "buildMenu";

        private void OnEnable()
        {
            CreateTabs();
            toggle.action.Enable();
            previousTab.action.Enable();
            nextTab.action.Enable();
            toggle.action.performed += OnToggle;
            previousTab.action.performed += OnPreviousTab;
            nextTab.action.performed += OnNextTab;
            Hide();
        }

        private void Update()
        {
            if (IsOpen && builder.Balance != _shownBalance)
            {
                Refresh();
            }
        }

        private void OnDisable()
        {
            toggle.action.performed -= OnToggle;
            previousTab.action.performed -= OnPreviousTab;
            nextTab.action.performed -= OnNextTab;
        }

        private void CreateTabs()
        {
            _lists.Clear();
            _items.Clear();
            _tabs = Panel.Q<TabView>("buildTabs");
            _tabs.Clear();
            foreach (PlaceableCategory category in Enum.GetValues(typeof(PlaceableCategory)))
            {
                int column = _lists.Count;
                Tab tab = new Tab(category.ToString());
                _tabs.Add(tab);
                RowList list = new RowList(tab, "Place", "Nothing here yet.");
                list.Clicked += row => Choose(_items[column][row]);
                _lists.Add(list);
                _items.Add(new List<int>());
            }

            _tabs.activeTabChanged += OnTabChanged;
        }

        private void OnToggle(InputAction.CallbackContext context)
        {
            if (IsOpen)
            {
                Close();
            }
            else if (builder.CanOpenMenu && TryOpen())
            {
                builder.StopPlacing();
                Refresh();
                _tabs.selectedTabIndex = _tab;
                _lists[_tab].Select(0);
            }
        }

        private void OnPreviousTab(InputAction.CallbackContext context)
        {
            StepTab(-1);
        }

        private void OnNextTab(InputAction.CallbackContext context)
        {
            StepTab(1);
        }

        private void StepTab(int step)
        {
            if (!IsOpen) return;

            _tabs.selectedTabIndex = (_tab + step + _lists.Count) % _lists.Count;
        }

        private void OnTabChanged(Tab previous, Tab current)
        {
            _tab = _tabs.selectedTabIndex;
            if (IsOpen)
            {
                _lists[_tab].Select(0);
            }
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
                        builder.CanAfford(item) ? null : "not enough Fins");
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
