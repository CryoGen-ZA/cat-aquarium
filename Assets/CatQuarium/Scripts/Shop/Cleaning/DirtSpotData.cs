using UnityEngine;

namespace CatQuarium.Shop.Cleaning
{
    /// One patch of dirt on the shop floor, as every machine knows it.
    public struct DirtSpotData
    {
        /// Names the patch in requests, since positions in the list move as others are mopped.
        public int Id;
        public Vector3 Position;
        public float Yaw;
        /// How much has built up here, from 1.
        public int Amount;
    }

    /// How dirty the floor is overall.
    public enum DirtLevel
    {
        Clean,
        Dirty,
        Filthy
    }
}
