using System.Collections.Generic;
using UnityEngine;

namespace CatQuarium.Building
{
    /// Snapping and bounds maths for placing things on a floor centred on the origin.
    public static class BuildGrid
    {
        private const float Tolerance = 0.001f;

        /// <summary>
        /// Snaps a point to the grid and checks that something standing there is allowed.
        /// </summary>
        /// <param name="point">Wanted centre, in floor coordinates.</param>
        /// <param name="footprint">Width and depth along the floor axes.</param>
        /// <param name="floor">Floor width and depth.</param>
        /// <param name="keepClear">Areas nothing may cover, such as doorways.</param>
        /// <param name="cell">Grid spacing.</param>
        /// <param name="snapped">The nearest grid point, whether or not it is allowed.</param>
        public static bool TrySnap(Vector2 point, Vector2 footprint, Vector2 floor, IReadOnlyList<Rect> keepClear,
            float cell, out Vector2 snapped)
        {
            snapped = new Vector2(Mathf.Round(point.x / cell), Mathf.Round(point.y / cell)) * cell;
            Vector2 half = footprint * 0.5f;
            bool onFloor = Mathf.Abs(snapped.x) + half.x <= floor.x * 0.5f + Tolerance
                && Mathf.Abs(snapped.y) + half.y <= floor.y * 0.5f + Tolerance;
            if (!onFloor) return false;

            Rect covered = new Rect(snapped - half, footprint);
            for (int i = 0; i < keepClear.Count; i++)
            {
                if (keepClear[i].Overlaps(covered)) return false;
            }

            return true;
        }
    }
}
