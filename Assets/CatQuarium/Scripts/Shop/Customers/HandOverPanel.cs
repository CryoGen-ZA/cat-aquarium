using System.Collections.Generic;
using CatQuarium.Shop.Economy;
using CatQuarium.Aquatics.Fishing;
using CatQuarium.Player.Interaction;
using CatQuarium.Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace CatQuarium.Shop.Customers
{
    /// Screen for choosing which fish from the bucket to give a customer.
    public class HandOverPanel : InteractionPanel
    {
        [SerializeField] private PlayerFishBucket bucket;

        private readonly List<int> _indices = new List<int>();

        private RowList _list;
        private Label _title;
        private Customer _customer;
        private FishSO _species;
        private PriceList _prices;

        protected override string PanelName => "handOverPanel";

        private void OnEnable()
        {
            VisualElement host = Panel.Q("handOverList");
            host.Clear();
            _title = Panel.Q<Label>("handOverTitle");
            _list = new RowList(host, "Hand over", "No fish of that kind in your bucket");
            _list.Clicked += HandOver;
            Hide();
        }

        private void OnDisable()
        {
            _list.Clicked -= HandOver;
            Forget();
        }

        private void Update()
        {
            // The customer may give up, or be handed one by someone else.
            if (_customer == null) return;

            if (!_customer.IsSpawned || !_customer.TryGetFishWanted(out FishSO species) || species != _species)
            {
                Close();
            }
        }

        /// Shows the fish that would do, unless another screen is open.
        public void Open(Customer customer)
        {
            if (!customer.TryGetFishWanted(out FishSO species)) return;

            if (_prices == null)
            {
                _prices = FindAnyObjectByType<PriceList>();
            }

            if (_prices == null || !TryOpenPanel()) return;

            _customer = customer;
            _species = species;
            _title.text = $"Hand over a {species.DisplayName}";
            bucket.Changed += Refresh;
            Refresh();
            _list.Select(0);
        }

        protected override void OnClosed()
        {
            base.OnClosed();
            Forget();
        }

        private void Forget()
        {
            if (_customer == null) return;

            bucket.Changed -= Refresh;
            _customer = null;
        }

        private void Refresh()
        {
            _indices.Clear();
            _list.Begin();
            for (int i = 0; i < bucket.Count; i++)
            {
                FishCatch fishCatch = bucket.Get(i);
                if (fishCatch.Species != _species) continue;

                _indices.Add(i);
                int value = fishCatch.SaleValue(_prices.Get(_species));
                _list.Add($"{fishCatch.Describe()}   {Money.Format(value)}");
            }

            _list.End();
        }

        private void HandOver(int row)
        {
            int index = _indices[row];
            _customer.RequestHandOver(index, bucket.GetRecord(index));
            Close();
        }
    }
}
