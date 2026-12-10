using System.Collections.Generic;
using UnityEngine;

namespace CatQuarium.Shop.Building
{
    /// Footprint maths for placing things anywhere on a floor, at any angle.
    public static class FreePlace
    {
        /// <summary>
        /// The corners of a footprint on the floor plane.
        /// </summary>
        /// <param name="centre">Middle of the footprint, in floor coordinates.</param>
        /// <param name="footprint">Width and depth before turning.</param>
        /// <param name="yaw">Turn in degrees, the way a Unity Y rotation goes.</param>
        public static Vector2[] Corners(Vector2 centre, Vector2 footprint, float yaw)
        {
            float radians = yaw * Mathf.Deg2Rad;
            float cos = Mathf.Cos(radians);
            float sin = Mathf.Sin(radians);
            Vector2 half = footprint * 0.5f;
            Vector2[] corners = new Vector2[4];
            for (int i = 0; i < 4; i++)
            {
                float x = (i == 0 || i == 3 ? -half.x : half.x);
                float z = (i < 2 ? -half.y : half.y);
                corners[i] = centre + new Vector2(x * cos + z * sin, -x * sin + z * cos);
            }

            return corners;
        }

        /// Whether a turned footprint and an upright rectangle share any area (edges only touching does not count).
        public static bool Overlaps(IReadOnlyList<Vector2> corners, Rect area)
        {
            // Separating axis test: the rectangle's own axes, then the footprint's.
            if (Separated(corners, new Vector2(1f, 0f), area) || Separated(corners, new Vector2(0f, 1f), area))
            {
                return false;
            }

            for (int i = 0; i < 2; i++)
            {
                Vector2 edge = corners[i + 1] - corners[i];
                if (Separated(corners, new Vector2(-edge.y, edge.x).normalized, area)) return false;
            }

            return true;
        }

        private static bool Separated(IReadOnlyList<Vector2> corners, Vector2 axis, Rect area)
        {
            float low = float.MaxValue, high = float.MinValue;
            foreach (Vector2 corner in corners)
            {
                float along = Vector2.Dot(corner, axis);
                low = Mathf.Min(low, along);
                high = Mathf.Max(high, along);
            }

            float areaLow = float.MaxValue, areaHigh = float.MinValue;
            foreach (Vector2 corner in new[]
                { area.min, new Vector2(area.xMax, area.yMin), area.max, new Vector2(area.xMin, area.yMax) })
            {
                float along = Vector2.Dot(corner, axis);
                areaLow = Mathf.Min(areaLow, along);
                areaHigh = Mathf.Max(areaHigh, along);
            }

            const float tolerance = 0.001f;
            return high <= areaLow + tolerance || areaHigh <= low + tolerance;
        }
    }
}
