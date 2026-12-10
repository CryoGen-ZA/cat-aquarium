using System;
using System.Collections.Generic;
using CatQuarium.Shop.Building;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;

namespace CatQuarium.Shop.Stock
{
    /// A placed shelf of products. Each spot holds one product.
    public class ProductShelf : NetworkBehaviour, IPickUpRule
    {
        private const int Columns = ProductSO.MaxPerSpot / 2;
        private const float ItemSpacing = 0.21f;

        [SerializeField] private ProductCatalogSO catalog;
        [SerializeField] private ShelfSlot[] spots;

        private readonly SyncList<SpotStock> _stock = new SyncList<SpotStock>();

        private List<GameObject>[] _items;
        private int[] _shownProduct;

        /// Raised after what the shelf holds changes.
        public event Action Changed;

        public int SpotCount => spots.Length;

        public bool CanPickUp
        {
            get
            {
                for (int i = 0; i < _stock.Count; i++)
                {
                    if (!_stock[i].IsEmpty) return false;
                }

                return true;
            }
        }

        private void Awake()
        {
            _items = new List<GameObject>[spots.Length];
            _shownProduct = new int[spots.Length];
            for (int i = 0; i < spots.Length; i++)
            {
                _items[i] = new List<GameObject>();
            }

            _stock.OnChange += OnStockChanged;
        }

        public override void OnStartServer()
        {
            for (int i = 0; i < spots.Length; i++)
            {
                _stock.Add(default);
            }
        }

        public SpotStock GetStock(int spot)
        {
            return spot < _stock.Count ? _stock[spot] : default;
        }

        /// Replaces what a spot holds. Host only.
        [Server]
        public void SetStock(int spot, SpotStock stock)
        {
            _stock[spot] = stock;
        }

        private void OnStockChanged(SyncListOperation operation, int index, SpotStock previous, SpotStock next,
            bool asServer)
        {
            if (operation != SyncListOperation.Complete) return;

            for (int i = 0; i < _stock.Count; i++)
            {
                Show(i, _stock[i]);
            }

            Changed?.Invoke();
            DeliveryArea.NotifyChanged();
        }

        public override void OnStopNetwork()
        {
            DeliveryArea.NotifyChanged();
        }

        private void Show(int spot, SpotStock stock)
        {
            List<GameObject> items = _items[spot];
            if (!stock.IsEmpty && _shownProduct[spot] != stock.Product)
            {
                foreach (GameObject item in items)
                {
                    Destroy(item);
                }

                items.Clear();
                _shownProduct[spot] = stock.Product;
            }

            while (items.Count < stock.Count)
            {
                items.Add(CreateItem(spot, items.Count, stock.Product));
            }

            for (int i = 0; i < items.Count; i++)
            {
                items[i].SetActive(i < stock.Count);
            }
        }

        // Fills the back row first, left to right.
        private GameObject CreateItem(int spot, int position, int product)
        {
            GameObject item = Instantiate(catalog.Products[product].Visual, spots[spot].transform);
            float x = (position % Columns - (Columns - 1) * 0.5f) * ItemSpacing;
            float z = (position / Columns - 0.5f) * ItemSpacing;
            item.transform.localPosition = new Vector3(x, 0f, z);
            return item;
        }
    }
}
