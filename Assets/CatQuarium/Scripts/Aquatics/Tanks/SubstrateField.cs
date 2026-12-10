using System.Collections.Generic;
using UnityEngine;

namespace CatQuarium.Aquatics.Tanks
{
    /// <summary>
    /// The ground of a display tank: a grid of heights that brushes reshape. Points are in metres from the middle of
    /// the tank's floor. Heights are held as bytes, which is what is sent and saved.
    /// </summary>
    public class SubstrateField
    {
        private const float RayStep = 0.008f;
        private const int RayRefinements = 8;

        private readonly byte[] _levels;
        private readonly float _minHeight;
        private readonly float _maxHeight;
        private readonly byte _startLevel;
        // Smoothing reads the ground as it was before the stroke, so the result does not depend on the order.
        private readonly byte[] _before;

        public SubstrateField(Vector2 size, int columns, int rows, float minHeight, float maxHeight, float startHeight)
        {
            Size = size;
            Columns = Mathf.Max(2, columns);
            Rows = Mathf.Max(2, rows);
            _minHeight = minHeight;
            _maxHeight = maxHeight;
            _startLevel = ToLevel(startHeight);
            _levels = new byte[Columns * Rows];
            _before = new byte[_levels.Length];
            Reset();
        }

        /// Width and depth of the floor.
        public Vector2 Size { get; }
        /// Grid points across.
        public int Columns { get; }
        /// Grid points front to back.
        public int Rows { get; }
        public int Count => _levels.Length;
        public float MaxHeight => _maxHeight;

        public byte this[int index]
        {
            get => _levels[index];
            set => _levels[index] = value;
        }

        public byte[] ToArray()
        {
            return (byte[])_levels.Clone();
        }

        /// Takes on saved heights. Ignored if they are for a grid of another size.
        public bool TryLoad(IReadOnlyList<byte> levels)
        {
            if (levels == null || levels.Count != _levels.Length) return false;

            for (int i = 0; i < _levels.Length; i++)
            {
                _levels[i] = levels[i];
            }

            return true;
        }

        /// Flattens the ground to how a new tank has it.
        public void Reset()
        {
            for (int i = 0; i < _levels.Length; i++)
            {
                _levels[i] = _startLevel;
            }
        }

        /// Where a grid point is, as (x, z).
        public Vector2 PointOf(int column, int row)
        {
            return new Vector2((column / (Columns - 1f) - 0.5f) * Size.x, (row / (Rows - 1f) - 0.5f) * Size.y);
        }

        public float HeightOf(int column, int row)
        {
            return ToHeight(_levels[row * Columns + column]);
        }

        /// The height of the ground at any point; outside the floor, that of the nearest edge.
        public float HeightAt(Vector2 point)
        {
            float x = Mathf.Clamp01(point.x / Size.x + 0.5f) * (Columns - 1);
            float z = Mathf.Clamp01(point.y / Size.y + 0.5f) * (Rows - 1);
            int column = Mathf.Min((int)x, Columns - 2);
            int row = Mathf.Min((int)z, Rows - 2);
            float near = Mathf.Lerp(HeightOf(column, row), HeightOf(column + 1, row), x - column);
            float far = Mathf.Lerp(HeightOf(column, row + 1), HeightOf(column + 1, row + 1), x - column);
            return Mathf.Lerp(near, far, z - row);
        }

        /// <summary>
        /// One touch of a brush, strongest in its middle and fading to nothing at its rim.
        /// </summary>
        /// <param name="tool">What the brush does.</param>
        /// <param name="centre">The middle of the brush.</param>
        /// <param name="radius">How far it reaches.</param>
        /// <param name="lift">Metres that raising or lowering moves the middle.</param>
        /// <param name="blend">Share of the way smoothing or levelling takes the middle, from 0 to 1.</param>
        /// <param name="target">The height levelling pulls towards.</param>
        /// <param name="changed">If given, filled with the grid points that moved.</param>
        public void Apply(SubstrateTool tool, Vector2 centre, float radius, float lift, float blend, float target,
            List<int> changed = null)
        {
            changed?.Clear();
            if (radius <= 0f) return;

            _levels.CopyTo(_before, 0);
            for (int row = 0; row < Rows; row++)
            {
                for (int column = 0; column < Columns; column++)
                {
                    float distance = Vector2.Distance(PointOf(column, row), centre);
                    if (distance >= radius) continue;

                    int index = row * Columns + column;
                    float weight = Mathf.SmoothStep(1f, 0f, distance / radius);
                    float height = ToHeight(_before[index]);
                    switch (tool)
                    {
                        case SubstrateTool.Raise:
                            height += lift * weight;
                            break;
                        case SubstrateTool.Lower:
                            height -= lift * weight;
                            break;
                        case SubstrateTool.Smooth:
                            height = Mathf.Lerp(height, AverageAround(column, row), blend * weight);
                            break;
                        case SubstrateTool.Level:
                            // A flat middle with a soft rim, which is what makes a terrace.
                            height = Mathf.Lerp(height, target, blend * Mathf.Clamp01(weight * 2f));
                            break;
                    }

                    byte level = ToLevel(height);
                    if (level == _levels[index]) continue;

                    _levels[index] = level;
                    changed?.Add(index);
                }
            }
        }

        /// <summary>
        /// Where a ray first meets the ground, including its sides as seen through the glass.
        /// </summary>
        /// <param name="ray">In the floor's space: y up from the floor.</param>
        /// <param name="hit">The point met.</param>
        public bool Raycast(Ray ray, out Vector3 hit)
        {
            Bounds box = new Bounds(new Vector3(0f, _maxHeight * 0.5f, 0f), new Vector3(Size.x, _maxHeight, Size.y));
            hit = default;
            float enter = 0f;
            if (!box.Contains(ray.origin) && !box.IntersectRay(ray, out enter)) return false;

            float length = box.size.magnitude;
            float above = enter;
            for (float along = enter + 0.0001f; along <= enter + length; along += RayStep)
            {
                Vector3 point = ray.GetPoint(along);
                if (!IsUnder(point))
                {
                    above = along;
                    continue;
                }

                float below = along;
                for (int i = 0; i < RayRefinements; i++)
                {
                    float middle = (above + below) * 0.5f;
                    if (IsUnder(ray.GetPoint(middle)))
                    {
                        below = middle;
                    }
                    else
                    {
                        above = middle;
                    }
                }

                hit = ray.GetPoint(below);
                return true;
            }

            return false;
        }

        private bool IsUnder(Vector3 point)
        {
            // A little slack, so that a ray entering exactly on a side counts.
            return Mathf.Abs(point.x) <= Size.x * 0.5f + 0.001f && Mathf.Abs(point.z) <= Size.y * 0.5f + 0.001f
                && point.y <= HeightAt(new Vector2(point.x, point.z));
        }

        private float AverageAround(int column, int row)
        {
            float total = 0f;
            int count = 0;
            for (int z = Mathf.Max(0, row - 1); z <= Mathf.Min(Rows - 1, row + 1); z++)
            {
                for (int x = Mathf.Max(0, column - 1); x <= Mathf.Min(Columns - 1, column + 1); x++)
                {
                    total += ToHeight(_before[z * Columns + x]);
                    count++;
                }
            }

            return total / count;
        }

        private float ToHeight(byte level)
        {
            return Mathf.Lerp(_minHeight, _maxHeight, level / 255f);
        }

        private byte ToLevel(float height)
        {
            return (byte)Mathf.RoundToInt(Mathf.InverseLerp(_minHeight, _maxHeight, height) * 255f);
        }
    }
}
