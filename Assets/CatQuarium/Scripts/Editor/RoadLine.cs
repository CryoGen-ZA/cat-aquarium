using System.Collections.Generic;
using UnityEngine;

namespace CatQuarium.Editor
{
    /// The middle of a road as a run of points, measured along from its start.
    public class RoadLine
    {
        private const float FarAway = 2f;

        private readonly Vector3[] _points;
        private readonly float[] _distances;
        private readonly Rect _bounds;

        public RoadLine(IReadOnlyList<Vector3> points, float width)
        {
            _points = new Vector3[points.Count];
            _distances = new float[points.Count];
            Width = width;
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 max = -min;
            for (int i = 0; i < points.Count; i++)
            {
                _points[i] = points[i];
                _distances[i] = i == 0 ? 0f : _distances[i - 1] + Vector3.Distance(points[i - 1], points[i]);
                min = Vector2.Min(min, Flat(points[i]));
                max = Vector2.Max(max, Flat(points[i]));
            }

            Vector2 margin = Vector2.one * (width * 0.5f + FarAway);
            _bounds = Rect.MinMaxRect(min.x - margin.x, min.y - margin.y, max.x + margin.x, max.y + margin.y);
        }

        public float Width { get; }
        public float Length => _distances[_distances.Length - 1];

        /// The point a distance along, moved sideways. Positive is to the right.
        public Vector3 At(float distance, float across = 0f)
        {
            Vector3 point = Position(distance);
            return point + Vector3.Cross(Vector3.up, DirectionAt(distance)) * across;
        }

        /// Level, and of length one.
        public Vector3 DirectionAt(float distance)
        {
            // Taken over a short stretch, so that it turns gradually from one segment to the next.
            const float reach = 0.5f;
            Vector3 step = Position(distance + reach) - Position(distance - reach);
            step.y = 0f;
            return step.normalized;
        }

        /// How far a point is outside the road's edges and ends, seen from above. Negative on the road. Points well
        /// away from it all give the same large value.
        public float Clearance(Vector3 position)
        {
            Vector2 point = Flat(position);
            float nearest = FarAway;
            if (!_bounds.Contains(point)) return nearest;

            float half = Width * 0.5f;
            int last = _points.Length - 1;
            // How far along each piece the point falls: below 0 is before it, above 1 is past it.
            float[] along = new float[_points.Length];
            for (int i = 1; i <= last; i++)
            {
                Vector2 from = Flat(_points[i - 1]);
                Vector2 piece = Flat(_points[i]) - from;
                float length = Mathf.Max(piece.magnitude, 0.0001f);
                along[i] = Vector2.Dot(point - from, piece) / (length * length);
            }

            for (int i = 1; i <= last; i++)
            {
                Vector2 from = Flat(_points[i - 1]);
                Vector2 piece = Flat(_points[i]) - from;
                float length = Mathf.Max(piece.magnitude, 0.0001f);
                float t = along[i];
                float beyond = i == 1 && t < 0f ? -t * length : i == last && t > 1f ? (t - 1f) * length : 0f;
                // Off the end of a piece, the round of a bend is only there if the next piece does not take the
                // point. Otherwise a road's end would be rounded off, cutting into whatever it meets.
                bool pastJoin = t > 1f && i < last ? along[i + 1] >= 0f : t < 0f && i > 1 && along[i - 1] <= 1f;
                if (pastJoin) continue;

                float side = (from + piece * (beyond > 0f ? t : Mathf.Clamp01(t)) - point).magnitude - half;
                nearest = Mathf.Min(nearest, Mathf.Max(side, beyond > 0f ? beyond : side));
            }

            return nearest;
        }

        private Vector3 Position(float distance)
        {
            distance = Mathf.Clamp(distance, 0f, Length);
            int next = System.Array.BinarySearch(_distances, distance);
            next = Mathf.Clamp(next < 0 ? ~next : next, 1, _points.Length - 1);
            float t = Mathf.InverseLerp(_distances[next - 1], _distances[next], distance);
            return Vector3.Lerp(_points[next - 1], _points[next], t);
        }

        private static Vector2 Flat(Vector3 point) => new Vector2(point.x, point.z);
    }
}
