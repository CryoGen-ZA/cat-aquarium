using System.Collections.Generic;
using CatQuarium.Shop.Economy;
using CatQuarium.Shop.Upgrades;
using UnityEngine.UIElements;

namespace CatQuarium.Shop.Computer
{
    /// The skill tree app: a tab of upgrades for the business and one for the player, each track a column of tiers.
    internal class UpgradesApp
    {
        private class Node
        {
            public UpgradeHolder Holder;
            public UpgradeTrack Track;
            public int Tier;
            public Button Button;
        }

        private static readonly string[] States = { "node--owned", "node--available", "node--poor", "node--locked" };

        private readonly VisualElement _root;
        private readonly TabView _tabs = new TabView();
        private readonly Label _name = new Label();
        private readonly Label _description = new Label();
        private readonly Button _buy = new Button();
        private readonly List<Node> _nodes = new List<Node>();

        private PlayerUpgrades _personal;
        private BusinessUpgrades _business;
        private BusinessAccount _account;
        private Node _selected;

        internal UpgradesApp(VisualElement root)
        {
            _root = root;
            root.Clear();
            _tabs.AddToClassList("tree-tabs");
            root.Add(_tabs);

            VisualElement detail = new VisualElement();
            detail.AddToClassList("tree-detail");
            VisualElement text = new VisualElement();
            text.AddToClassList("tree-detail__text");
            _name.AddToClassList("tree-detail__name");
            _description.AddToClassList("tree-detail__description");
            text.Add(_name);
            text.Add(_description);
            detail.Add(text);
            _buy.AddToClassList("os-button");
            _buy.AddToClassList("tree-detail__buy");
            _buy.clicked += Buy;
            detail.Add(_buy);
            root.Add(detail);
        }

        internal void Bind(PlayerUpgrades personal, BusinessUpgrades business, BusinessAccount account)
        {
            Unbind();
            _personal = personal;
            _business = business;
            _account = account;
            _personal.Changed += Refresh;
            _business.Changed += Refresh;

            _tabs.Clear();
            _nodes.Clear();
            AddTab("Business", business);
            AddTab("Personal", personal);
            Select(_nodes.Count > 0 ? _nodes[0] : null);
        }

        internal void Unbind()
        {
            if (_personal != null)
            {
                _personal.Changed -= Refresh;
            }

            if (_business != null)
            {
                _business.Changed -= Refresh;
            }

            _personal = null;
            _business = null;
        }

        internal void Refresh()
        {
            if (_personal == null || _account == null) return;

            foreach (Node node in _nodes)
            {
                string refusal = Refusal(node);
                string state = refusal == null ? States[1]
                    : refusal == "Owned" ? States[0]
                    : refusal == "Locked" ? States[3] : States[2];
                foreach (string each in States)
                {
                    node.Button.EnableInClassList(each, each == state);
                }
            }

            ShowDetail();
        }

        private void AddTab(string title, UpgradeHolder holder)
        {
            Tab tab = new Tab(title);
            VisualElement columns = new VisualElement();
            columns.AddToClassList("tree");
            tab.Add(columns);
            _tabs.Add(tab);

            foreach (UpgradeTrack track in holder.Catalog.Tracks)
            {
                if (track.Scope != holder.Scope) continue;

                VisualElement column = new VisualElement();
                column.AddToClassList("tree-column");
                Label heading = new Label(track.Title);
                heading.AddToClassList("tree-column__title");
                column.Add(heading);
                for (int i = 0; i < track.Tiers.Count; i++)
                {
                    if (i > 0)
                    {
                        VisualElement link = new VisualElement();
                        link.AddToClassList("tree-link");
                        column.Add(link);
                    }

                    Node node = new Node
                    {
                        Holder = holder, Track = track, Tier = i + 1,
                        Button = new Button { text = track.Tiers[i].Name }
                    };
                    node.Button.AddToClassList("node");
                    node.Button.clicked += () => Select(node);
                    column.Add(node.Button);
                    _nodes.Add(node);
                }

                columns.Add(column);
            }
        }

        private string Refusal(Node node)
        {
            return UpgradeCatalogSO.Refusal(node.Holder.Level(node.Track.Kind), node.Tier,
                node.Track.Tiers[node.Tier - 1].Price, _account.Balance);
        }

        private void Select(Node node)
        {
            _selected?.Button.RemoveFromClassList("node--selected");
            _selected = node;
            _selected?.Button.AddToClassList("node--selected");
            Refresh();
        }

        private void ShowDetail()
        {
            if (_selected == null) return;

            UpgradeTier tier = _selected.Track.Tiers[_selected.Tier - 1];
            string refusal = Refusal(_selected);
            _name.text = $"{tier.Name}   {tier.RunningCosts.Describe(_account.Config.BilledHoursPerDay)}";
            _description.text = refusal == "Locked"
                ? $"{tier.Description}\nBuy {_selected.Track.Tiers[_selected.Tier - 2].Name} first."
                : tier.Description;
            _buy.text = refusal == "Owned" ? "Owned" : $"Buy  {Money.Format(tier.Price)}";
            _buy.SetEnabled(refusal == null);
        }

        private void Buy()
        {
            if (_selected == null || Refusal(_selected) != null) return;

            if (_selected.Holder == _business)
            {
                _business.RequestBuy(_selected.Track.Kind, _selected.Tier);
            }
            else
            {
                _personal.RequestBuy(_selected.Track.Kind, _selected.Tier);
            }
        }
    }
}
