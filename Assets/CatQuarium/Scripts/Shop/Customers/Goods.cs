using CatQuarium.Aquatics.Fishing;

namespace CatQuarium.Shop.Customers
{
    /// Where an item a customer has chosen is on its way through the till.
    public enum GoodsStage : byte
    {
        Carried,
        OnCounter,
        Scanned,
        Bagged
    }

    /// Something a customer has taken but not yet paid for.
    public struct Goods
    {
        public bool IsFish;
        public int Item;
        /// In cents, as it was when taken.
        public int Price;
        public GoodsStage Stage;
        /// Which fish it is. Meaningless for a product.
        public FishRecord Fish;
    }
}
