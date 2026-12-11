namespace CatQuarium.Aquatics.Fishing
{
    /// Stage of a fishing attempt.
    public enum FishingState
    {
        Idle,
        Charging,
        Casting,
        Waiting,
        Bite,
        Reeling
    }

    /// Why a fishing attempt ended without a catch.
    public enum LossReason
    {
        HitGround,
        MissedBite,
        LineSnapped,
        TooFar,
        TooClose
    }
}
