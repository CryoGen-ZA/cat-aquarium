namespace CatQuarium.Shop.Checkout
{
    public enum TillTargetKind
    {
        /// One of the customer's pieces on the counter.
        Cash,
        /// A compartment of the drawer.
        Slot,
        /// A piece of change laid out.
        Change,
        Done
    }
}
