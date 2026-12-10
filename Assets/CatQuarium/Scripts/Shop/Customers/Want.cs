namespace CatQuarium.Shop.Customers
{
    /// Where a customer has got to with one thing it wants.
    public enum WantState : byte
    {
        Pending,
        Got,
        GivenUp
    }

    /// <summary>
    /// One thing a customer wants. <see cref="Item"/> is a position in the fish list for a fish, and in the product
    /// catalog otherwise.
    /// </summary>
    public struct Want
    {
        public bool IsFish;
        public int Item;
        public WantState State;

        public Want(bool isFish, int item)
        {
            IsFish = isFish;
            Item = item;
            State = WantState.Pending;
        }
    }
}
