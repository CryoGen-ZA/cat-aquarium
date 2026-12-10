namespace CatQuarium.Shop.Stock
{
    /// <summary>
    /// Items of one product held together, in a crate or a shelf spot.
    /// <see cref="Product"/> means nothing while the count is zero.
    /// </summary>
    public struct SpotStock
    {
        public int Product;
        public int Count;

        public SpotStock(int product, int count)
        {
            Product = product;
            Count = count;
        }

        public bool IsEmpty => Count <= 0;

        /// Moves one item, if there is one and the destination is for the same product and below its limit.
        public static bool TryMove(ref SpotStock from, ref SpotStock to, int toLimit)
        {
            if (from.IsEmpty || to.Count >= toLimit) return false;
            if (!to.IsEmpty && to.Product != from.Product) return false;

            to.Product = from.Product;
            to.Count++;
            from.Count--;
            return true;
        }
    }
}
