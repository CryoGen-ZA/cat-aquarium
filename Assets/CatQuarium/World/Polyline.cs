using System.Collections.Generic;
using UnityEngine;

namespace CatQuarium.World
{
    /// Geometry on a chain of line segments.
    public static class Polyline
    {
        /// <summary>
        /// Squared distance from a position to the nearest point of a polyline.
        /// </summary>
        /// <param name="points">At least two points.</param>
        /// <param name="position">Where to measure from.</param>
        /// <param name="segment">Index of the end point of the nearest segment.</param>
        /// <param name="t">How far along that segment the nearest point is, from 0 to 1.</param>
        public static float SqrDistance(IReadOnlyList<Vector2> points, Vector2 position, out int segment, out float t)
        {
            float best = float.MaxValue;
            segment = 1;
            t = 0f;
            for (int i = 1; i < points.Count; i++)
            {
                Vector2 line = points[i] - points[i - 1];
                float along = Mathf.Clamp01(Vector2.Dot(position - points[i - 1], line) / line.sqrMagnitude);
                float sqr = (points[i - 1] + line * along - position).sqrMagnitude;
                if (sqr < best)
                {
                    best = sqr;
                    segment = i;
                    t = along;
                }
            }

            return best;
        }
    }
}
