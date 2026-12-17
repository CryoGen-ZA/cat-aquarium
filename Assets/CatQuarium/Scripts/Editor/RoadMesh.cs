using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CatQuarium.Editor
{
    /// The shapes making up one road: flat strips along its line, cut away where other roads cross it.
    public class RoadMesh
    {
        public const float CrossingLength = 3f;
        public const float DefaultPavementHeight = 0.12f;
        // Surfaces that overlap sit at slightly different heights, so they do not flicker.
        private const float PathTop = 0.012f;
        private const float SurfaceTop = 0.02f;
        private const float PaintTop = 0.027f;
        private const float LineWidth = 0.15f;
        private const float DashLength = 1.5f;
        private const float DashSpacing = 3f;
        private const float KerbWidth = 0.18f;
        private const float KerbBevel = 0.012f;
        private const float KerbJoint = 0.014f;
        // Short and narrow enough for the strips to follow uneven ground.
        private const float CellSize = 1f;
        private const float ScanStep = 0.1f;
        private const float AreaLength = 2f;

        private readonly RoadLine _line;
        private readonly IReadOnlyList<RoadLine> _others;
        private readonly Func<Vector3, float> _ground;

        /// <param name="others">The other roads, whose carriageways cut this one's pavements and centre line.</param>
        /// <param name="ground">The height to lie on at a point of the line or beside it.</param>
        public RoadMesh(RoadLine line, IReadOnlyList<RoadLine> others, Func<Vector3, float> ground)
        {
            _line = line;
            _others = others;
            _ground = ground;
        }

        public Strips Surface { get; } = new Strips();
        public Strips Pavements { get; } = new Strips();
        /// The sides of the pavements, down to the ground. Each face is flat, so the edges stay crisp.
        public Strips Kerbs { get; } = new Strips(false);
        /// Segmented caps along the carriageway, separate from the walkable pavement and its collider.
        public Strips KerbTrim { get; } = new Strips(false);
        public Strips Markings { get; } = new Strips();
        /// The stretches people should keep off: where each starts and ends.
        public List<(Vector3 From, Vector3 To)> RoadAreas { get; } = new List<(Vector3, Vector3)>();

        /// <param name="path">Paths lie just under roads, so that a road runs over a path that meets it.</param>
        public void AddSurface(bool path = false)
        {
            Add(Surface, new Vector2(0f, _line.Length), 0f, _line.Width, path ? PathTop : SurfaceTop);
        }

        /// <param name="height">How far the pavement stands above the ground. Its sides are added as kerbs.</param>
        public void AddPavements(float width, float height = DefaultPavementHeight)
        {
            if (width <= 0f) return;

            height = Mathf.Max(height, SurfaceTop + 0.005f);

            for (int side = -1; side <= 1; side += 2)
            {
                float across = side * (_line.Width + width) * 0.5f;
                Vector3[,] grid = Add(Pavements, new Vector2(0f, _line.Length), across, width, height, true);
                AddKerbTrim(grid, side, height);
            }

            AddKerbs(height);
        }

        // Use the pavement's own samples so the cap follows both the bend and the slope of each metre of kerb.
        private void AddKerbTrim(Vector3[,] grid, int side, float height)
        {
            int edge = side > 0 ? 0 : grid.GetUpperBound(1);
            Vector3[] Profile(int row)
            {
                Vector3 lip = grid[row, edge];
                Vector3 across = grid[row, edge + side] - lip;
                float width = Mathf.Min(KerbWidth, across.magnitude);
                float bevel = Mathf.Min(KerbBevel, width * 0.25f);
                Vector3 inward = across.normalized;
                Vector3 face = lip - inward * bevel;
                return new[]
                {
                    face - Vector3.up * height,
                    face - Vector3.up * (bevel * 0.5f),
                    lip + Vector3.up * bevel,
                    lip + inward * (width - bevel) + Vector3.up * (bevel * 0.75f),
                    lip + inward * width
                };
            }

            Vector3[] previous = Profile(0);
            for (int row = 1; row < grid.GetLength(0); row++)
            {
                Vector3[] next = Profile(row);
                // Reverse the left strip so its top faces up and its front faces the asphalt.
                Vector3[] a = side > 0 ? previous : next;
                Vector3[] b = side > 0 ? next : previous;
                Vector3 inset = (b[2] - a[2]).normalized * (KerbJoint * 0.5f);
                for (int i = 1; i < a.Length; i++)
                {
                    AddFace(KerbTrim, true, a[i - 1] + inset, b[i - 1] - inset, b[i] - inset, a[i] + inset);
                }

                previous = next;
            }
        }

        // A wall down from every edge that has no pavement beyond it: both sides, and wherever another road cuts it.
        private void AddKerbs(float height)
        {
            List<Vector3> vertices = Pavements.Vertices;
            List<int> triangles = Pavements.Triangles;
            Dictionary<(int, int), (int From, int To, int Other, int Count)> edges =
                new Dictionary<(int, int), (int, int, int, int)>();
            for (int i = 0; i + 2 < triangles.Count; i += 3)
            {
                for (int corner = 0; corner < 3; corner++)
                {
                    int from = triangles[i + corner];
                    int to = triangles[i + (corner + 1) % 3];
                    int other = triangles[i + (corner + 2) % 3];
                    (int, int) key = from < to ? (from, to) : (to, from);
                    edges[key] = edges.TryGetValue(key, out var seen)
                        ? (seen.From, seen.To, seen.Other, seen.Count + 1)
                        : (from, to, other, 1);
                }
            }

            foreach (var edge in edges.Values)
            {
                if (edge.Count != 1) continue;

                Vector3 from = vertices[edge.From];
                Vector3 to = vertices[edge.To];
                Vector3 along = to - from;
                along.y = 0f;
                if (along.sqrMagnitude < 0.0001f * 0.0001f) continue;

                // Faces away from the pavement.
                Vector3 outward = Vector3.Cross(Vector3.up, along).normalized;
                Vector3 inside = vertices[edge.Other] - from;
                inside.y = 0f;
                if (Vector3.Dot(outward, inside) > 0f)
                {
                    outward = -outward;
                }

                Kerbs.AddWall(from, to, height, outward);
            }
        }

        /// Crossings and the line between them.
        /// <param name="crossings">How far along each crossing's middle is.</param>
        public void AddMarkings(bool centreLine, IReadOnlyList<float> crossings)
        {
            List<Vector2> crossed = Crossings(crossings);
            if (centreLine)
            {
                foreach (Vector2 piece in Without(Blocked(0f).Concat(crossed)))
                {
                    for (float at = piece.x + 0.75f; at + DashLength <= piece.y; at += DashSpacing)
                    {
                        Add(Markings, new Vector2(at, at + DashLength), 0f, LineWidth, PaintTop);
                    }
                }
            }

            float half = _line.Width * 0.5f;
            foreach (Vector2 crossing in crossed)
            {
                for (float across = -half + 0.5f; across <= half - 0.4f; across += 1f)
                {
                    Add(Markings, new Vector2(crossing.x + 0.3f, crossing.y - 0.3f), across, 0.5f, PaintTop);
                }
            }
        }

        /// The whole carriageway apart from the crossings.
        public void AddRoadAreas(IReadOnlyList<float> crossings)
        {
            foreach (Vector2 piece in Without(Crossings(crossings)))
            {
                int count = Mathf.CeilToInt((piece.y - piece.x) / AreaLength);
                float length = (piece.y - piece.x) / count;
                for (int i = 0; i < count; i++)
                {
                    float from = piece.x + length * i;
                    RoadAreas.Add((OnGround(_line.At(from), 0f), OnGround(_line.At(from + length), 0f)));
                }
            }
        }

        private List<Vector2> Crossings(IReadOnlyList<float> middles)
        {
            return middles
                .Select(middle => new Vector2(Mathf.Max(middle - CrossingLength * 0.5f, 0f),
                    Mathf.Min(middle + CrossingLength * 0.5f, _line.Length)))
                .Where(crossing => crossing.y > crossing.x)
                .ToList();
        }

        // The stretches where a strip this far from the middle would lie on another road.
        private List<Vector2> Blocked(float across)
        {
            List<Vector2> blocked = new List<Vector2>();
            float start = -1f;
            int steps = Mathf.CeilToInt(_line.Length / ScanStep);
            for (int i = 0; i <= steps; i++)
            {
                float distance = _line.Length * i / steps;
                Vector3 point = _line.At(distance, across);
                bool covered = Clearance(point) < 0f;
                if (covered && start < 0f)
                {
                    start = distance;
                }
                else if (!covered && start >= 0f)
                {
                    blocked.Add(new Vector2(start, distance));
                    start = -1f;
                }
            }

            if (start >= 0f)
            {
                blocked.Add(new Vector2(start, _line.Length));
            }

            return blocked;
        }

        // What is left of the road once the gaps are taken out.
        private IEnumerable<Vector2> Without(IEnumerable<Vector2> gaps)
        {
            float at = 0f;
            foreach (Vector2 gap in gaps.OrderBy(gap => gap.x))
            {
                if (gap.x > at)
                {
                    yield return new Vector2(at, gap.x);
                }

                at = Mathf.Max(at, gap.y);
            }

            if (at < _line.Length)
            {
                yield return new Vector2(at, _line.Length);
            }
        }

        /// <param name="cut">Trim away whatever lies on another road.</param>
        private Vector3[,] Add(Strips strips, Vector2 range, float across, float width, float top, bool cut = false)
        {
            int rows = Mathf.Max(1, Mathf.CeilToInt((range.y - range.x) / CellSize));
            int columns = Mathf.Max(1, Mathf.CeilToInt(width / CellSize));
            Vector3[,] grid = new Vector3[rows + 1, columns + 1];
            for (int row = 0; row <= rows; row++)
            {
                float distance = Mathf.Lerp(range.x, range.y, row / (float)rows);
                for (int column = 0; column <= columns; column++)
                {
                    float offset = across + width * (column / (float)columns - 0.5f);
                    grid[row, column] = OnGround(_line.At(distance, offset), top);
                }
            }

            for (int row = 0; row < rows; row++)
            {
                for (int column = 0; column < columns; column++)
                {
                    AddFace(strips, cut, grid[row, column], grid[row + 1, column], grid[row, column + 1]);
                    AddFace(strips, cut, grid[row, column + 1], grid[row + 1, column], grid[row + 1, column + 1]);
                }
            }

            return grid;
        }

        private void AddFace(Strips strips, bool cut, params Vector3[] corners)
        {
            List<Vector3> kept = cut ? Clip(corners) : corners.ToList();
            for (int i = 2; i < kept.Count; i++)
            {
                strips.Add(kept[0], kept[i - 1], kept[i]);
            }
        }

        // The part of a shape that is off every other road. Each edge that leaves one is cut where it crosses.
        private List<Vector3> Clip(Vector3[] corners)
        {
            List<Vector3> kept = new List<Vector3>();
            for (int i = 0; i < corners.Length; i++)
            {
                Vector3 from = corners[i];
                Vector3 to = corners[(i + 1) % corners.Length];
                float here = Clearance(from);
                float there = Clearance(to);
                if (here >= 0f)
                {
                    kept.Add(from);
                }

                if (here >= 0f != there >= 0f)
                {
                    kept.Add(Cut(from, to, here, there));
                }
            }

            return kept;
        }

        // Worked out from the same end whichever way the edge is met, so the shapes either side get the same point.
        private static Vector3 Cut(Vector3 from, Vector3 to, float here, float there)
        {
            if (Before(to, from))
            {
                (from, to) = (to, from);
                (here, there) = (there, here);
            }

            return Vector3.Lerp(from, to, here / (here - there));
        }

        private static bool Before(Vector3 a, Vector3 b)
        {
            return a.x != b.x ? a.x < b.x : a.z != b.z ? a.z < b.z : a.y < b.y;
        }

        private float Clearance(Vector3 point)
        {
            float nearest = float.MaxValue;
            foreach (RoadLine other in _others)
            {
                nearest = Mathf.Min(nearest, other.Clearance(point));
            }

            return nearest;
        }

        private Vector3 OnGround(Vector3 point, float lift)
        {
            point.y = _ground(point) + lift;
            return point;
        }

        public class Strips
        {
            public List<Vector3> Vertices { get; } = new List<Vector3>();
            public List<int> Triangles { get; } = new List<int>();
            /// Texture coordinates, only when the shapes bring their own. Otherwise the plan position is used.
            public List<Vector2> Uvs { get; } = new List<Vector2>();

            // Corners are shared, so that slopes are lit smoothly.
            private readonly bool _share;
            private readonly Dictionary<Vector3, int> _indices = new Dictionary<Vector3, int>();

            public Strips(bool share = true)
            {
                _share = share;
            }

            /// A vertical face hanging from a top edge. Texture runs along the edge and up the face.
            internal void AddWall(Vector3 from, Vector3 to, float height, Vector3 outward)
            {
                Vector3 fromDown = from + Vector3.down * height;
                Vector3 toDown = to + Vector3.down * height;
                Vector3 along = (to - from).normalized;
                Vector2 Uv(Vector3 point) => new Vector2(Vector3.Dot(point, along), point.y);

                Vector3[] corners = Vector3.Dot(Vector3.Cross(to - from, fromDown - from), outward) > 0f
                    ? new[] { from, to, fromDown, to, toDown, fromDown }
                    : new[] { from, fromDown, to, to, fromDown, toDown };
                foreach (Vector3 corner in corners)
                {
                    Triangles.Add(Vertices.Count);
                    Vertices.Add(corner);
                    Uvs.Add(Uv(corner));
                }
            }

            internal void Add(params Vector3[] corners)
            {
                foreach (Vector3 corner in corners)
                {
                    if (!_share || !_indices.TryGetValue(corner, out int index))
                    {
                        index = Vertices.Count;
                        if (_share)
                        {
                            _indices.Add(corner, index);
                        }

                        Vertices.Add(corner);
                    }

                    Triangles.Add(index);
                }
            }
        }
    }
}
