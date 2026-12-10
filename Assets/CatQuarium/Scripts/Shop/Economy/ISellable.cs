namespace CatQuarium.Shop.Economy
{
    /// Something the players can put a price on. One price covers every item of its kind.
    public interface ISellable
    {
        /// Identifies the kind, over the network and in saves.
        string PriceKey { get; }
        string DisplayName { get; }
        /// The price until the players set one, in cents.
        int DefaultPrice { get; }
    }
}
