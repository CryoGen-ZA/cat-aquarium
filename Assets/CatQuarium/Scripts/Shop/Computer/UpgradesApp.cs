using System.Collections.Generic;
using CatQuarium.Shop.Economy;
using CatQuarium.Shop.Upgrades;
using UnityEngine.UIElements;

namespace CatQuarium.Shop.Computer
{
    /// The skill tree app: the upgrades the business owns, each track a row of tiers.
    internal class UpgradesApp
    {
        private class Node
        {
            public UpgradeTrack Track;
            public int Tier;
            public Button Button;
        }

        private static readonly string[] States = { "node--owned", "node--available", "node--poor", "node--locked" };

        private readonly VisualElement _root;
        private readonly VisualElement _tracks = new VisualElement();
        private readonly Label _name = new Label();
        private readonly Label _cost = new Label();
        private readonly Label _description = new Label();
        private readonly Button _buy = new Button();
        private readonly List<Node> _nodes = new List<Node>();

        private BusinessUpgrades _business;
        private BusinessAccount _account;
        private Node _selected;

        internal UpgradesApp(VisualElement root)
        {
            _root = root;
            root.Clear();
            root.AddToClassList("upgrades");
            _tracks.AddToClassList("tree");
            root.Add(_tracks);

            VisualElement detail = new VisualElement();
            detail.AddToClassList("tree-detail");
            VisualElement text = new VisualElement();
            text.AddToClassList("tree-detail__text");
            _name.AddToClassList("tree-detail__name");
            _description.AddToClassList("tree-detail__description");
            text.Add(_name);
            _cost.AddToClassList("tree-detail__cost");
            text.Add(_cost);
            text.Add(_description);
            detail.Add(text);
            _buy.AddToClassList("os-button");
            _buy.AddToClassList("tree-detail__buy");
            _buy.AddToClassList("primary");
            _buy.clicked += Buy;
            detail.Add(_buy);
            root.Add(detail);
        }

        internal void Bind(BusinessUpgrades business, BusinessAccount account)
        {
            Unbind();
            _business = business;
            _account = account;
            _business.Changed += Refresh;

            _tracks.Clear();
            _nodes.Clear();
            AddTracks();
            Select(_nodes.Count > 0 ? _nodes[0] : null);
        }

        internal void Unbind()
        {
            if (_business != null)
            {
                _business.Changed -= Refresh;
            }

            _business = null;
        }

        internal void Refresh()
        {
            if (_business == null || _account == null) return;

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

        private void AddTracks()
        {
            foreach (UpgradeTrack track in _business.Catalog.Tracks)
            {
                if (track.Scope != _business.Scope) continue;

                VisualElement row = new VisualElement();
                row.AddToClassList("tree-track");
                Label heading = new Label(track.Title);
                heading.AddToClassList("tree-track__title");
                row.Add(heading);
                for (int i = 0; i < track.Tiers.Count; i++)
                {
                    if (i > 0)
                    {
                        VisualElement link = new VisualElement();
                        link.AddToClassList("tree-link");
                        row.Add(link);
                    }

                    Node node = new Node
                    {
                        Track = track, Tier = i + 1,
                        Button = new Button { text = (i + 1).ToString(), tooltip = track.Tiers[i].Name }
                    };
                    node.Button.AddToClassList("node");
                    node.Button.clicked += () => Select(node);
                    row.Add(node.Button);
                    _nodes.Add(node);
                }

                _tracks.Add(row);
            }
        }

        private string Refusal(Node node)
        {
            return UpgradeCatalogSO.Refusal(_business.Level(node.Track.Kind), node.Tier,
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
            _name.text = tier.Name;
            _cost.text = tier.RunningCosts.Describe(_account.Config.BilledHoursPerDay);
            _cost.EnableInClassList("hidden", string.IsNullOrEmpty(_cost.text));
            _description.text = refusal == "Locked"
                ? $"{tier.Description}\nBuy {_selected.Track.Tiers[_selected.Tier - 2].Name} first."
                : tier.Description;
            _buy.text = refusal == "Owned" ? "Owned" : $"Buy  {Money.Format(tier.Price)}";
            _buy.SetEnabled(refusal == null);
        }

        private void Buy()
        {
            if (_selected == null || Refusal(_selected) != null) return;

            _business.RequestBuy(_selected.Track.Kind, _selected.Tier);
        }
    }
}
