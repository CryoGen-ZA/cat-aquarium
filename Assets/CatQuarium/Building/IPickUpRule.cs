namespace CatQuarium.Building
{
    /// Lets a placed object say whether it can be picked up at the moment.
    public interface IPickUpRule
    {
        bool CanPickUp { get; }
    }
}
