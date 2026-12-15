namespace CatQuarium.Shop.Upgrades
{
    /// What an upgrade track improves. Saves refer to these by number, so only ever add to the end.
    public enum UpgradeKind
    {
        StoreExpansion,
        BreedingRoom,
        FishingRod,
        MovementSpeed,
        BikeSpeed,
        Bucket,
        StockRange
    }

    /// Who an upgrade belongs to.
    public enum UpgradeScope
    {
        /// Bought once and shared by every player.
        Business,
        /// Bought by, and for, one player.
        Personal
    }
}
