using UnityEngine;

namespace CatQuarium.Environment.World
{
    /// Measures how deep the water is at a point.
    public static class WaterProbe
    {
        private const float Height = 100f;

        /// Depth of water above the ground below a point; zero or less where it is dry.
        public static float Depth(Vector3 position, int groundMask, int waterMask)
        {
            Vector3 origin = new Vector3(position.x, position.y + Height, position.z);
            if (!Physics.Raycast(origin, Vector3.down, out RaycastHit water, Height * 2f, waterMask)) return 0f;
            if (!Physics.Raycast(origin, Vector3.down, out RaycastHit ground, Height * 2f, groundMask)) return 0f;
            return water.point.y - ground.point.y;
        }
    }
}
