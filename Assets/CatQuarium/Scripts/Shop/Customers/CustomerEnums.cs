namespace CatQuarium.Shop.Customers
{
    /// What a customer is doing, as far as other players need to know.
    public enum CustomerStep : byte
    {
        Walking,
        WaitingForFish,
        Queuing,
        Unloading,
        Scanning,
        Paying,
        Leaving
    }

    /// Something a customer has to say.
    public enum Remark : byte
    {
        None,
        TooPricey,
        SoldOut,
        NothingForMe,
        NotEnoughChange,
        WaitedTooLong,
        Thanks,
        Reserved
    }

    /// How a step of a visit is going.
    public enum Progress
    {
        Running,
        Done,
        Failed
    }
}
