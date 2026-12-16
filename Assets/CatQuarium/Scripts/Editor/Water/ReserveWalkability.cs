using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CatQuarium.Editor.Water
{
    /// <summary>
    /// A coarse grid model of where a player on foot can go in the nature reserve, built from the saved terrain and
    /// water meshes: the walking rules (slope, wading depth, tree and rock colliders) are the character's, so a search
    /// over it says whether a place can be reached without relying on any painted trail.
    /// </summary>
    public sealed class ReserveWalkability
    {
        /// <summary>Steepest slope the character walks (degrees).</summary>
        public const float MaxSlopeDegrees = 45f;

        /// <summary>Deepest water the character wades (m).</summary>
        public const float MaxWade = 0.8f;

        /// <summary>Wading depth kept in hand (m): the grid is coarse, so a cell's depth can read a little low.</summary>
        public const float WadeMargin = 0.1f;

        /// <summary>Clearance kept from a collider's edge (m), about the character's radius.</summary>
        public const float PlayerRadius = 0.4f;

        private const string TerrainPath = "Assets/CatQuarium/Content/Environment/World/Terrain/ReserveTerrain.asset";
        private const string MeshDir = "Assets/CatQuarium/Content/Environment/World/Meshes/";
        private const int Stride = 2;

        private static readonly Vector2Int[] Steps =
        {
            new(1, 0), new(-1, 0), new(0, 1), new(0, -1), new(1, 1), new(1, -1), new(-1, 1), new(-1, -1),
        };

        private readonly float[,] _ground;
        private readonly float[,] _lake;
        private readonly float[,] _river;
        private readonly float[,] _ocean;
        private readonly bool[,] _blocked;

        private ReserveWalkability(float[,] ground, float[,] lake, float[,] river, float[,] ocean, bool[,] blocked, float cell)
        {
            _ground = ground;
            _lake = lake;
            _river = river;
            _ocean = ocean;
            _blocked = blocked;
            Cell = cell;
            Size = ground.GetLength(0);
        }

        /// <summary>Cells along each side.</summary>
        public int Size { get; }

        /// <summary>Cell size (m).</summary>
        public float Cell { get; }

        /// <summary>The water bodies of the reserve.</summary>
        public enum Body
        {
            Reservoir,
            River,
            Ocean,
        }

        /// <summary>Builds the model from the project's saved terrain, tree instances and water meshes.</summary>
        public static ReserveWalkability Load()
        {
            var terrain = AssetDatabase.LoadAssetAtPath<TerrainData>(TerrainPath);
            if (terrain == null)
            {
                throw new InvalidOperationException("Reserve terrain not found at " + TerrainPath);
            }

            int res = terrain.heightmapResolution;
            int n = (res - 1) / Stride + 1;
            float world = terrain.size.x;
            float cell = world / (n - 1);
            float[,] raw = terrain.GetHeights(0, 0, res, res);
            var ground = new float[n, n];
            for (int j = 0; j < n; j++)
            {
                for (int i = 0; i < n; i++)
                {
                    ground[i, j] = raw[j * Stride, i * Stride] * terrain.size.y;
                }
            }

            float[,] lake = Raster(MeshDir + "LakeMesh.asset", n, cell);
            float[,] river = Raster(MeshDir + "RiverMesh.asset", n, cell);
            float[,] ocean = Raster(MeshDir + "OceanMesh.asset", n, cell);
            bool[,] blocked = Obstacles(terrain, n, cell);
            return new ReserveWalkability(ground, lake, river, ocean, blocked, cell);
        }

        /// <summary>The cell holding a world position (x, z).</summary>
        public Vector2Int CellOf(float x, float z)
        {
            return new Vector2Int(Mathf.Clamp(Mathf.RoundToInt(x / Cell), 0, Size - 1), Mathf.Clamp(Mathf.RoundToInt(z / Cell), 0, Size - 1));
        }

        /// <summary>The world position (x, z) of a cell's centre.</summary>
        public Vector2 WorldOf(Vector2Int c)
        {
            return new Vector2(c.x * Cell, c.y * Cell);
        }

        /// <summary>Ground height of a cell (m).</summary>
        public float Ground(Vector2Int c)
        {
            return _ground[c.x, c.y];
        }

        /// <summary>How deep the water is over a cell (m), zero when dry.</summary>
        public float Depth(Vector2Int c)
        {
            return Mathf.Max(0f, Level(c) - _ground[c.x, c.y]);
        }

        // the highest water surface over a cell, or negative infinity when no water covers it
        private float Level(Vector2Int c)
        {
            float top = float.NegativeInfinity;
            foreach (float[,] level in new[] { _lake, _river, _ocean })
            {
                float y = level[c.x, c.y];
                if (!float.IsNaN(y) && y > top)
                {
                    top = y;
                }
            }

            return top;
        }

        /// <summary>Height of one body's water surface over a cell (m), NaN where the body has none.</summary>
        public float Surface(Vector2Int c, Body body)
        {
            return (body == Body.Reservoir ? _lake : body == Body.River ? _river : _ocean)[c.x, c.y];
        }

        /// <summary>How deep one body's water is over a cell (m), zero when dry.</summary>
        public float Depth(Vector2Int c, Body body)
        {
            float[,] level = body == Body.Reservoir ? _lake : body == Body.River ? _river : _ocean;
            return float.IsNaN(level[c.x, c.y]) ? 0f : Mathf.Max(0f, level[c.x, c.y] - _ground[c.x, c.y]);
        }

        /// <summary>True when something solid (tree trunk, rock) stands on the cell.</summary>
        public bool IsBlocked(Vector2Int c)
        {
            return _blocked[c.x, c.y];
        }

        /// <summary>True when the character can stand on the cell: no collider and water no deeper than it wades (less the margin).</summary>
        public bool IsWalkable(Vector2Int c)
        {
            return !_blocked[c.x, c.y] && Depth(c) <= MaxWade - WadeMargin;
        }

        /// <summary>Slope between two neighbouring cells (degrees).</summary>
        public float SlopeBetween(Vector2Int a, Vector2Int b)
        {
            float run = Cell * Mathf.Sqrt((a.x - b.x) * (a.x - b.x) + (a.y - b.y) * (a.y - b.y));
            return Mathf.Atan2(Mathf.Abs(_ground[a.x, a.y] - _ground[b.x, b.y]), run) * Mathf.Rad2Deg;
        }

        /// <summary>
        /// Cells reachable from the start cells by walking. <paramref name="allow"/> narrows where the walk may go.
        /// </summary>
        public bool[,] Flood(IEnumerable<Vector2Int> starts, Func<Vector2Int, bool> allow = null)
        {
            var seen = new bool[Size, Size];
            Search(starts, allow, seen, null, null);
            return seen;
        }

        /// <summary>
        /// A walk from one cell to another as the cells passed through (fewest steps), or null when there is none.
        /// </summary>
        public List<Vector2Int> FindPath(Vector2Int from, Vector2Int to, Func<Vector2Int, bool> allow = null)
        {
            var seen = new bool[Size, Size];
            var parent = new Vector2Int[Size, Size];
            if (!Search(new[] { from }, allow, seen, parent, to))
            {
                return null;
            }

            var path = new List<Vector2Int>();
            for (Vector2Int c = to; c != from; c = parent[c.x, c.y])
            {
                path.Add(c);
            }

            path.Add(from);
            path.Reverse();
            return path;
        }

        // breadth-first walk; stops early when it reaches the goal. Returns true when the goal was reached
        private bool Search(IEnumerable<Vector2Int> starts, Func<Vector2Int, bool> allow, bool[,] seen, Vector2Int[,] parent, Vector2Int? goal)
        {
            var queue = new Queue<Vector2Int>();
            foreach (Vector2Int s in starts)
            {
                if (IsWalkable(s) && (allow == null || allow(s)) && !seen[s.x, s.y])
                {
                    seen[s.x, s.y] = true;
                    queue.Enqueue(s);
                    if (goal.HasValue && s == goal.Value)
                    {
                        return true;
                    }
                }
            }

            while (queue.Count > 0)
            {
                Vector2Int a = queue.Dequeue();
                foreach (Vector2Int d in Steps)
                {
                    var b = new Vector2Int(a.x + d.x, a.y + d.y);
                    if (b.x < 0 || b.y < 0 || b.x >= Size || b.y >= Size || seen[b.x, b.y])
                    {
                        continue;
                    }

                    if (!IsWalkable(b) || (allow != null && !allow(b)) || SlopeBetween(a, b) > MaxSlopeDegrees)
                    {
                        continue;
                    }

                    // a diagonal step must not squeeze between two blocked neighbours
                    if (d.x != 0 && d.y != 0 && (!IsWalkable(new Vector2Int(a.x + d.x, a.y)) || !IsWalkable(new Vector2Int(a.x, a.y + d.y))))
                    {
                        continue;
                    }

                    seen[b.x, b.y] = true;
                    if (parent != null)
                    {
                        parent[b.x, b.y] = a;
                    }

                    if (goal.HasValue && b == goal.Value)
                    {
                        return true;
                    }

                    queue.Enqueue(b);
                }
            }

            return false;
        }

        /// <summary>The walkable cell nearest a world position within a radius (m), optionally one the filter accepts.</summary>
        public bool TryNearestWalkable(float x, float z, float radius, out Vector2Int found, Func<Vector2Int, bool> allow = null)
        {
            Vector2Int c = CellOf(x, z);
            int r = Mathf.CeilToInt(radius / Cell);
            float best = float.MaxValue;
            found = c;
            for (int dj = -r; dj <= r; dj++)
            {
                for (int di = -r; di <= r; di++)
                {
                    var p = new Vector2Int(c.x + di, c.y + dj);
                    if (p.x < 0 || p.y < 0 || p.x >= Size || p.y >= Size || !IsWalkable(p) || (allow != null && !allow(p)))
                    {
                        continue;
                    }

                    float d = di * di + dj * dj;
                    if (d < best)
                    {
                        best = d;
                        found = p;
                    }
                }
            }

            return best < float.MaxValue;
        }

        /// <summary>Dry, walkable cells within a distance of a body's water (m), plus the shallows themselves.</summary>
        public bool[,] Shore(Body body, float distance)
        {
            var wet = new bool[Size, Size];
            for (int j = 0; j < Size; j++)
            {
                for (int i = 0; i < Size; i++)
                {
                    wet[i, j] = Depth(new Vector2Int(i, j), body) > 0.02f;
                }
            }

            var strip = new bool[Size, Size];
            int r = Mathf.CeilToInt(distance / Cell);
            for (int j = 0; j < Size; j++)
            {
                for (int i = 0; i < Size; i++)
                {
                    if (!wet[i, j])
                    {
                        continue;
                    }

                    for (int dj = -r; dj <= r; dj++)
                    {
                        for (int di = -r; di <= r; di++)
                        {
                            int x = i + di, z = j + dj;
                            if (x >= 0 && z >= 0 && x < Size && z < Size && di * di + dj * dj <= r * r)
                            {
                                strip[x, z] = true;
                            }
                        }
                    }
                }
            }

            return strip;
        }

        // top-down raster of a water mesh: the surface height over every cell it covers, NaN elsewhere
        private static float[,] Raster(string path, int n, float cell)
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            var level = new float[n, n];
            for (int j = 0; j < n; j++)
            {
                for (int i = 0; i < n; i++)
                {
                    level[i, j] = float.NaN;
                }
            }

            if (mesh == null)
            {
                return level;
            }

            Vector3[] v = mesh.vertices;
            int[] t = mesh.triangles;
            for (int k = 0; k < t.Length; k += 3)
            {
                Vector3 a = v[t[k]], b = v[t[k + 1]], c = v[t[k + 2]];
                int i0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, b.x, c.x) / cell));
                int i1 = Mathf.Min(n - 1, Mathf.CeilToInt(Mathf.Max(a.x, b.x, c.x) / cell));
                int j0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.z, b.z, c.z) / cell));
                int j1 = Mathf.Min(n - 1, Mathf.CeilToInt(Mathf.Max(a.z, b.z, c.z) / cell));
                float den = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
                if (Mathf.Abs(den) < 1e-9f)
                {
                    continue;
                }

                for (int j = j0; j <= j1; j++)
                {
                    for (int i = i0; i <= i1; i++)
                    {
                        float px = i * cell, pz = j * cell;
                        float w0 = ((b.z - c.z) * (px - c.x) + (c.x - b.x) * (pz - c.z)) / den;
                        float w1 = ((c.z - a.z) * (px - c.x) + (a.x - c.x) * (pz - c.z)) / den;
                        float w2 = 1f - w0 - w1;
                        if (w0 < -0.001f || w1 < -0.001f || w2 < -0.001f)
                        {
                            continue;
                        }

                        float y = w0 * a.y + w1 * b.y + w2 * c.y;
                        level[i, j] = float.IsNaN(level[i, j]) ? y : Mathf.Max(level[i, j], y);
                    }
                }
            }

            return level;
        }

        // cells covered by a tree or rock with a trunk collider, grown by the character's radius
        private static bool[,] Obstacles(TerrainData terrain, int n, float cell)
        {
            var blocked = new bool[n, n];
            var radius = new Dictionary<int, float>();
            TreePrototype[] protos = terrain.treePrototypes;
            for (int p = 0; p < protos.Length; p++)
            {
                var col = protos[p].prefab != null ? protos[p].prefab.GetComponent<CapsuleCollider>() : null;
                radius[p] = col != null ? col.radius : 0f;
            }

            foreach (TreeInstance t in terrain.treeInstances)
            {
                float r = radius[t.prototypeIndex];
                if (r <= 0f)
                {
                    continue;
                }

                r = r * Mathf.Max(t.widthScale, t.heightScale) + PlayerRadius;
                float x = t.position.x * terrain.size.x, z = t.position.z * terrain.size.z;
                int reach = Mathf.CeilToInt(r / cell);
                int ci = Mathf.RoundToInt(x / cell), cj = Mathf.RoundToInt(z / cell);
                for (int dj = -reach; dj <= reach; dj++)
                {
                    for (int di = -reach; di <= reach; di++)
                    {
                        int i = ci + di, j = cj + dj;
                        if (i < 0 || j < 0 || i >= n || j >= n)
                        {
                            continue;
                        }

                        float dx = i * cell - x, dz = j * cell - z;
                        if (dx * dx + dz * dz <= r * r)
                        {
                            blocked[i, j] = true;
                        }
                    }
                }
            }

            return blocked;
        }
    }
}
