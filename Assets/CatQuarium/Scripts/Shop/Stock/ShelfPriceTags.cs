using CatQuarium.Shop.Economy;
using UnityEngine;

namespace CatQuarium.Shop.Stock
{
    /// A price tag under each stocked spot of a product shelf.
    public class ShelfPriceTags : PriceTagGroup
    {
        [SerializeField] private ProductShelf shelf;
        [SerializeField] private ProductCatalogSO catalog;

        protected override void Start()
        {
            shelf.Changed += Refresh;
            base.Start();
        }

        protected override void OnDestroy()
        {
            shelf.Changed -= Refresh;
            base.OnDestroy();
        }

        protected override void Refresh()
        {
            for (int spot = 0; spot < LineCount; spot++)
            {
                SpotStock stock = shelf.GetStock(spot);
                if (stock.IsEmpty)
                {
                    SetLine(spot, null);
                    continue;
                }

                ProductSO product = catalog.Products[stock.Product];
                SetLine(spot, Format(product.DisplayName, PriceOf(product)));
            }
        }
    }
}
