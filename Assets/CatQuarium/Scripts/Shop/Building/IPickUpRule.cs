namespace CatQuarium.Shop.Building
{
    /// Lets a placed object say whether it can be sold or moved at the moment.
    public interface IPickUpRule
    {
        /// Whether it can be sold.
        bool CanPickUp { get; }

        /// Whether it can be moved, along with whatever it holds.
        bool CanMove => true;
    }
}
