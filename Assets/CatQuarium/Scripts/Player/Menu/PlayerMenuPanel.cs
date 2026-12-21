using CatQuarium.Shop.Computer;
using CatQuarium.Shop.Economy;
using CatQuarium.Player.Equipment;
using CatQuarium.Shop.Expenses;
using CatQuarium.Aquatics.Fishing;
using CatQuarium.Player;
using CatQuarium.Shop.Reputation;
using CatQuarium.Core.UI;
using CatQuarium.Shop.Upgrades;
using UnityEngine;
using UnityEngine.UIElements;

namespace CatQuarium.Player.Menu
{
    /// The player's own screen: what they are carrying, how the shop is doing, and their Fishdex.
    public class PlayerMenuPanel : TabbedMenu
    {
        private const int InventoryTab = 0;
        private const int StoreTab = 1;
        private const int DexTab = 2;

        [SerializeField] private PlayerFishBucket bucket;
        [SerializeField] private PlayerHotbar hotbar;

        private Label _bucketTitle;
        private FishdexView _dex;
        private RowList _fish;
        private RowList _keyItems;
        private VisualElement _billsRoot;
        private VisualElement _noShop;
        private BillsApp _bills;
        private VisualElement _reputationRoot;
        private ReputationSummary _reputationSummary;
        private ShopReputation _reputation;
        private bool _hasShop;
        // Positions shift when a release arrives, so only one request is in flight at a time.
        private int _releasing = -1;

        protected override string PanelName => "inventoryPanel";
        protected override string TabViewName => "menuTabs";
        protected override int TabCount => 3;
        // A full bucket sends the player here to release a fish.
        protected override int OpeningTab => InventoryTab;

        protected override void OnEnable()
        {
            base.OnEnable();
            bucket.Changed += OnBucketChanged;
            hotbar.Changed += OnHotbarChanged;
            _fish.Clicked += Release;
        }

        private void Update()
        {
            if (CurrentTab == DexTab && IsOpen)
            {
                _dex.Tick();
            }

            if (_hasShop && CurrentTab == StoreTab && IsOpen)
            {
                _bills.Tick();
                ShowReputation();
            }
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            bucket.Changed -= OnBucketChanged;
            hotbar.Changed -= OnHotbarChanged;
            _fish.Clicked -= Release;
            _dex.Dispose();
        }

        protected override void OnClosed()
        {
            _dex.Hide();
        }

        protected override void SetUpTabs(TabView tabs)
        {
            _bucketTitle = tabs.Q<Label>("inventoryTitle");
            VisualElement fishHost = tabs.Q("inventoryList");
            fishHost.Clear();
            _fish = new RowList(fishHost, "Release", "No fish yet.");
            VisualElement keyItemHost = tabs.Q("keyItemList");
            keyItemHost.Clear();
            _keyItems = new RowList(keyItemHost, null, "Nothing picked up.");
            _billsRoot = tabs.Q("storeBills");
            _noShop = tabs.Q("storeMissing");
            _bills = new BillsApp(_billsRoot);
            _reputationRoot = tabs.Q("storeReputation");
            _reputationSummary = new ReputationSummary(_reputationRoot);
            _dex = new FishdexView(tabs.Q("fishdex"), bucket);
        }

        protected override void OnOpened()
        {
            ShowFish();
            ShowKeyItems();
            BindShop();
        }

        protected override void OnTabShown(int tab)
        {
            if (tab == DexTab)
            {
                _dex.Show();
                return;
            }

            _dex.Hide();
            if (tab == InventoryTab)
            {
                _fish.Select(0);
            }
            else
            {
                _bills.Refresh();
                ShowReputation();
            }
        }

        // Looked up on each opening, as the shop is not in every scene.
        private void BindShop()
        {
            BusinessAccount account = FindAnyObjectByType<BusinessAccount>();
            _hasShop = account != null;
            _billsRoot.EnableInClassList("hidden", !_hasShop);
            _noShop.EnableInClassList("hidden", _hasShop);
            _reputation = _hasShop ? account.GetComponent<ShopReputation>() : null;
            _reputationRoot.EnableInClassList("hidden", _reputation == null);
            if (_hasShop)
            {
                _bills.Bind(account.GetComponent<ShopBills>(), BusinessUpgrades.Instance);
            }
        }

        private void ShowReputation()
        {
            if (_reputation != null && _reputation.IsSpawned)
            {
                _reputationSummary.Show(_reputation);
            }
        }

        private void OnBucketChanged()
        {
            int released = _releasing;
            _releasing = -1;
            if (!IsOpen) return;

            ShowFish();
            if (released >= 0 && CurrentTab == InventoryTab)
            {
                _fish.Select(released);
            }
        }

        private void OnHotbarChanged()
        {
            if (IsOpen)
            {
                ShowKeyItems();
            }
        }

        private void ShowFish()
        {
            _bucketTitle.text = $"Bucket {bucket.Count}/{bucket.Capacity}";
            _fish.Begin();
            for (int i = 0; i < bucket.Count; i++)
            {
                FishCatch fishCatch = bucket.Get(i);
                _fish.Add($"{fishCatch.Describe()}   {fishCatch.Species.Water}");
            }

            _fish.End();
        }

        private void ShowKeyItems()
        {
            _keyItems.Begin();
            for (int slot = 0; slot < hotbar.SlotCount; slot++)
            {
                EquipmentSO item = hotbar.GetItem(slot);
                if (item != null)
                {
                    _keyItems.Add(item.DisplayName, icon: item.Icon);
                }
            }

            _keyItems.End();
        }

        private void Release(int index)
        {
            if (_releasing >= 0) return;

            _releasing = index;
            bucket.Release(index);
        }
    }
}
