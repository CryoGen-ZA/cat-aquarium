using System.Collections.Generic;
using UnityEngine;

namespace CatQuarium.Aquatics.Tanks
{
    /// Something that can be painted onto the substrate.
    public enum CoverKind
    {
        Moss,
        Grass
    }

    /// <summary>
    /// What is painted on a display tank's substrate, on the same grid as its heights. Each point has one kind of cover
    /// or none, held as a byte, which is what is sent and saved: 0 for bare, 1 to 127 for ever thicker moss, and 128 to
    /// 255 for ever thicker grass.
    /// </summary>
    public class SubstrateCover
    {
        private const int Steps = 127;

        private readonly SubstrateField _field;
        private readonly byte[] _cells;

        public SubstrateCover(SubstrateField field)
        {
            _field = field;
            _cells = new byte[field.Count];
        }

        public int Count => _cells.Length;

        public byte this[int index]
        {
            get => _cells[index];
            set => _cells[index] = value;
        }

        /// Whether nothing is painted anywhere.
        public bool IsBare
        {
            get
            {
                foreach (byte cell in _cells)
                {
                    if (cell != 0) return false;
                }

                return true;
            }
        }

        public byte[] ToArray()
        {
            return (byte[])_cells.Clone();
        }

        /// Takes on saved paint. Ignored if it is for a grid of another size.
        public bool TryLoad(IReadOnlyList<byte> cells)
        {
            if (cells == null || cells.Count != _cells.Length) return false;

            for (int i = 0; i < _cells.Length; i++)
            {
                _cells[i] = cells[i];
            }

            return true;
        }

        /// How thickly a kind covers any point of the floor, from 0 to 1.
        public float AmountAt(Vector2 point, CoverKind kind)
        {
            float x = Mathf.Clamp01(point.x / _field.Size.x + 0.5f) * (_field.Columns - 1);
            float z = Mathf.Clamp01(point.y / _field.Size.y + 0.5f) * (_field.Rows - 1);
            int column = Mathf.Min((int)x, _field.Columns - 2);
            int row = Mathf.Min((int)z, _field.Rows - 2);
            int near = row * _field.Columns + column;
            int far = near + _field.Columns;
            return Mathf.Lerp(
                Mathf.Lerp(Amount(_cells[near], kind), Amount(_cells[near + 1], kind), x - column),
                Mathf.Lerp(Amount(_cells[far], kind), Amount(_cells[far + 1], kind), x - column),
                z - row);
        }

        /// <summary>
        /// One touch of a painting brush. Painting over the other kind wears it away first.
        /// </summary>
        /// <param name="tool">One of the painting tools; others do nothing.</param>
        /// <param name="centre">The middle of the brush.</param>
        /// <param name="radius">How far it reaches.</param>
        /// <param name="strength">How much one touch adds or takes in the middle, from 0 to 1.</param>
        /// <param name="changed">If given, filled with the grid points that changed.</param>
        public void Paint(SubstrateTool tool, Vector2 centre, float radius, float strength, List<int> changed = null)
        {
            changed?.Clear();
            if (radius <= 0f || !IsPaint(tool)) return;

            for (int row = 0; row < _field.Rows; row++)
            {
                for (int column = 0; column < _field.Columns; column++)
                {
                    float distance = Vector2.Distance(_field.PointOf(column, row), centre);
                    if (distance >= radius) continue;

                    int index = row * _field.Columns + column;
                    // Full strength over most of the brush, softening at the rim.
                    float touch = strength * Mathf.Clamp01(Mathf.SmoothStep(1f, 0f, distance / radius) * 2f);
                    byte cell = Painted(_cells[index], tool, touch);
                    if (cell == _cells[index]) continue;

                    _cells[index] = cell;
                    changed?.Add(index);
                }
            }
        }

        /// Whether a tool paints rather than shapes.
        public static bool IsPaint(SubstrateTool tool)
        {
            return tool == SubstrateTool.PaintMoss || tool == SubstrateTool.PaintGrass
                || tool == SubstrateTool.ErasePaint;
        }

        private static byte Painted(byte cell, SubstrateTool tool, float touch)
        {
            if (tool == SubstrateTool.ErasePaint)
            {
                CoverKind there = cell > Steps ? CoverKind.Grass : CoverKind.Moss;
                return Encode(there, Amount(cell, there) - touch);
            }

            CoverKind kind = tool == SubstrateTool.PaintGrass ? CoverKind.Grass : CoverKind.Moss;
            CoverKind other = kind == CoverKind.Grass ? CoverKind.Moss : CoverKind.Grass;
            float under = Amount(cell, other);
            return under > touch ? Encode(other, under - touch) : Encode(kind, Amount(cell, kind) + touch - under);
        }

        private static float Amount(byte cell, CoverKind kind)
        {
            if (kind == CoverKind.Moss)
            {
                return cell <= Steps ? cell / (float)Steps : 0f;
            }

            return cell > Steps ? (cell - Steps) / (Steps + 1f) : 0f;
        }

        private static byte Encode(CoverKind kind, float amount)
        {
            amount = Mathf.Clamp01(amount);
            if (kind == CoverKind.Moss)
            {
                return (byte)Mathf.RoundToInt(amount * Steps);
            }

            int steps = Mathf.RoundToInt(amount * (Steps + 1));
            return steps == 0 ? (byte)0 : (byte)(Steps + steps);
        }
    }
}
