using UnityEngine;

namespace CatQuarium.World
{
    /// <summary>
    /// The rooms that can be added to the shop, as floor rectangles relative to its middle: x to its right and y towards
    /// its front, seen from above with the front towards +Z. One wing stands to the left of the shop floor, two to the
    /// right, and the breeding rooms are behind those two, beside the backroom.
    /// </summary>
    public readonly struct ShopPlan
    {
        public Rect LeftWing { get; }
        public Rect RightWing { get; }
        public Rect FarWing { get; }
        public Rect Breeding { get; }
        public Rect BreedingExtension { get; }

        /// <param name="size">The shop's own width, height and depth.</param>
        /// <param name="backroomDepth">How deep its backroom is.</param>
        /// <param name="leftWidth">Width of the left wing.</param>
        /// <param name="rightWidth">Width of each right wing.</param>
        public ShopPlan(Vector3 size, float backroomDepth, float leftWidth, float rightWidth)
        {
            float side = size.x * 0.5f;
            float end = size.z * 0.5f;
            float partition = backroomDepth - end;
            float floorDepth = size.z - backroomDepth;
            LeftWing = new Rect(-side - leftWidth, partition, leftWidth, floorDepth);
            RightWing = new Rect(side, partition, rightWidth, floorDepth);
            FarWing = new Rect(side + rightWidth, partition, rightWidth, floorDepth);
            Breeding = new Rect(side, -end, rightWidth, backroomDepth);
            BreedingExtension = new Rect(side + rightWidth, -end, rightWidth, backroomDepth);
        }
    }
}
