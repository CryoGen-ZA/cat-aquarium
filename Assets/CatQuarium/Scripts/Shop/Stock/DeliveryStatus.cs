namespace CatQuarium.Shop.Stock
{
    /// Where an order of stock has got to.
    public enum DeliveryStatus
    {
        /// Nothing ordered, no truck.
        Idle,
        /// Ordered, and the truck is about to set off.
        Waiting,
        /// The truck is on its way into the yard.
        Arriving,
        /// The truck is in the yard, waiting to be unloaded.
        Parked,
        /// Unloaded, and the truck is driving off.
        Leaving
    }
}
