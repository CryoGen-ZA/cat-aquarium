using System.Collections.Generic;
using CatQuarium.Shop.Economy;
using CatQuarium.Aquatics.Fishing;
using CatQuarium.Player.Interaction;
using CatQuarium.Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace CatQuarium.Aquatics.Tanks
{
    /// Screen for the tank you are looking at: moving fish, cleaning it, and pricing what is in it or, for a display
    /// tank, going on to decorate it.
    public class TankPanel : InteractionPanel
    {
        [SerializeField] private PlayerFishBucket bucket;
        [SerializeField] private AquascapePanel decorating;
        [SerializeField] private GlassCleaningPanel cleaning;

        private readonly List<FishSO> _species = new List<FishSO>();
        private readonly List<PriceRow> _priceRows = new List<PriceRow>();

        private Label _title;
        private Label _details;
        private Button _clean;
        private Button _decorate;
        private VisualElement _priceColumn;
        private ScrollView _priceList;
        private RowList _bucketList;
        private RowList _tankList;
        private FishTank _tank;
        private ITankNote _note;
        private PriceList _prices;
        // Where the last button was used, so a gamepad stays there while the rows change under it.
        private RowList _usedList;
        private int _usedIndex;
        // Focus only follows when fish move; the tank also changes on its own as it gets dirty.
        private (int, int) _counts;

        protected override string PanelName => "tankPanel";

        private void OnEnable()
        {
            _title = Panel.Q<Label>("tankTitle");
            _details = Panel.Q<Label>("tankDetails");
            _clean = Panel.Q<Button>("tankClean");
            _decorate = Panel.Q<Button>("tankDecorate");
            _priceColumn = Panel.Q("tankPriceColumn");
            _priceList = Panel.Q<ScrollView>("tankPrices");
            _priceList.Clear();
            _priceRows.Clear();
            _bucketList = CreateList("tankBucketList", "Add", "No fish in your bucket.");
            _tankList = CreateList("tankFishList", "Take", "No fish in this tank.");
            bucket.Changed += Refresh;
            _bucketList.Clicked += Deposit;
            _tankList.Clicked += Withdraw;
            _clean.clicked += Clean;
            _decorate.clicked += Decorate;
            Hide();
        }

        private void OnDisable()
        {
            bucket.Changed -= Refresh;
            _bucketList.Clicked -= Deposit;
            _tankList.Clicked -= Withdraw;
            _clean.clicked -= Clean;
            _decorate.clicked -= Decorate;
            Forget();
        }

        private RowList CreateList(string host, string caption, string emptyText)
        {
            VisualElement element = Panel.Q(host);
            element.Clear();
            return new RowList(element, caption, emptyText);
        }

        /// Shows a tank, unless another screen is open.
        public void Open(FishTank tank)
        {
            if (_prices == null)
            {
                _prices = FindAnyObjectByType<PriceList>();
            }

            if (_prices == null || !TryOpenPanel()) return;

            _tank = tank;
            _note = tank.GetComponent<ITankNote>();
            _tank.Changed += Refresh;
            _tank.Removed += Close;
            _prices.Changed += Refresh;
            _usedList = _bucketList;
            _usedIndex = 0;
            _counts = (-1, -1);
            _decorate.EnableInClassList("hidden", !tank.TryGetComponent(out Aquascape _));
            _priceColumn.EnableInClassList("hidden", !tank.Tank.ForSale);
            Refresh();
        }

        protected override void OnClosed()
        {
            base.OnClosed();
            Forget();
        }

        private void Forget()
        {
            if (_tank == null) return;

            _tank.Changed -= Refresh;
            _tank.Removed -= Close;
            _prices.Changed -= Refresh;
            _tank = null;
            _note = null;
        }

        private void Refresh()
        {
            if (_tank == null) return;

            TankSO size = _tank.Tank;
            _title.text = size.DisplayName;
            _details.text = $"{_tank.WaterName}   Space {TankRules.UsedSpace(_tank.Contents)}/{size.Space}"
                + $"   Dirt {_tank.Dirt * 100f:0}%   Bucket {bucket.Count}/{bucket.Capacity}";
            if (_note != null)
            {
                _details.text += $"   {_note.Note}";
            }

            _clean.SetEnabled(_tank.Dirt > 0f);

            _bucketList.Begin();
            for (int i = 0; i < bucket.Count; i++)
            {
                FishCatch fishCatch = bucket.Get(i);
                _bucketList.Add(fishCatch.Describe(), Describe(TankRules.Check(size, _tank.Contents, fishCatch)));
            }

            _bucketList.End();

            _tankList.Begin();
            for (int i = 0; i < _tank.Contents.Count; i++)
            {
                FishCatch fishCatch = _tank.Contents[i];
                int value = fishCatch.SaleValue(_prices.Get(fishCatch.Species));
                string label = size.ForSale ? $"{fishCatch.Describe()}   {Money.Format(value)}" : fishCatch.Describe();
                _tankList.Add(label, bucket.IsFull ? "bucket full" : null);
            }

            _tankList.End();
            RefreshPrices();

            if (_counts != (bucket.Count, _tank.Contents.Count))
            {
                _counts = (bucket.Count, _tank.Contents.Count);
                Reselect();
            }
        }

        // One row for each species in the tank.
        private void RefreshPrices()
        {
            _species.Clear();
            for (int i = 0; i < _tank.Contents.Count; i++)
            {
                FishSO species = _tank.Contents[i].Species;
                if (!_species.Contains(species))
                {
                    _species.Add(species);
                }
            }

            for (int i = 0; i < _species.Count; i++)
            {
                if (i == _priceRows.Count)
                {
                    AddPriceRow(i);
                }

                FishSO species = _species[i];
                int price = _prices.Get(species);
                _priceRows[i].Show(species.DisplayName, Money.Format(price), Money.Format(species.DefaultPrice),
                    price != species.DefaultPrice);
            }

            for (int i = _species.Count; i < _priceRows.Count; i++)
            {
                _priceRows[i].Element.AddToClassList("hidden");
            }
        }

        private void AddPriceRow(int index)
        {
            PriceRow row = new PriceRow();
            row.Stepped += step => _prices.RequestStep(_species[index].PriceKey, _species[index].DefaultPrice, step);
            row.Reset += () => _prices.RequestReset(_species[index].PriceKey);
            _priceRows.Add(row);
            _priceList.Add(row.Element);
        }

        private void Reselect()
        {
            RowList other = _usedList == _bucketList ? _tankList : _bucketList;
            (_usedList.Count > 0 ? _usedList : other).Select(_usedIndex);
        }

        private static string Describe(TankRefusal refusal)
        {
            switch (refusal)
            {
                case TankRefusal.NoSpace: return "no space";
                case TankRefusal.WrongWater: return "wrong water";
                default: return null;
            }
        }

        private void Deposit(int index)
        {
            _usedList = _bucketList;
            _usedIndex = index;
            _tank.RequestDeposit(index, bucket.GetRecord(index));
        }

        private void Withdraw(int index)
        {
            _usedList = _tankList;
            _usedIndex = index;
            _tank.RequestWithdraw(index, _tank.GetRecord(index));
        }

        private void Decorate()
        {
            if (_tank == null || !_tank.TryGetComponent(out Aquascape aquascape)) return;

            Close();
            decorating.TryUse(aquascape);
        }

        private void Clean()
        {
            if (_tank == null) return;

            FishTank tank = _tank;
            Close();
            cleaning.TryUse(tank);
        }
    }
}
