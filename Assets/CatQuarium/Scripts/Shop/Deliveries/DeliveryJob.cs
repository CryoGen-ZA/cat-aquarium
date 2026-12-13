using System;

namespace CatQuarium.Shop.Deliveries
{
    /// A job on a board.
    [Serializable]
    public struct DeliveryJob
    {
        public int Id;
        /// Position in <see cref="DeliveryStop.All"/>.
        public int Stop;
        public int Pay;
        public float Limit;
    }
}
