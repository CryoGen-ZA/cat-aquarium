using UnityEngine;

namespace CatQuarium.Aquatics.Tanks
{
    /// The algae left on a pane of glass being scraped, as a grid of cells. It starts covering all of it evenly.
    /// Positions are in metres from the pane's bottom left corner.
    public class AlgaeSheet
    {
        private const float CellsPerMetre = 200f;
        // How far past the blade its soft edge reaches, in metres.
        private const float Feather = 0.015f;
        private const byte Full = 255;

        private readonly byte[] _cells;
        private long _total;

        public int Columns { get; }
        public int Rows { get; }
        public Vector2 Size { get; }
        /// How much of the algae is still on the glass, from 0 to 1.
        public float Left => (float)_total / (_cells.Length * (long)Full);

        public AlgaeSheet(Vector2 size)
        {
            Size = size;
            Columns = Mathf.Max(8, Mathf.CeilToInt(size.x * CellsPerMetre));
            Rows = Mathf.Max(8, Mathf.CeilToInt(size.y * CellsPerMetre));
            _cells = new byte[Columns * Rows];
            for (int i = 0; i < _cells.Length; i++)
            {
                _cells[i] = Full;
            }

            _total = _cells.Length * (long)Full;
        }

        /// How much is left in a cell, from 0 to 1.
        public float At(int column, int row)
        {
            return _cells[row * Columns + column] / (float)Full;
        }

        /// Drags a blade of this size from one place to another. True if it took anything off.
        public bool Scrape(Vector2 from, Vector2 to, Vector2 blade)
        {
            // Close enough together that a quick drag leaves no ripples along its edges.
            float spacing = Mathf.Max(0.001f, Mathf.Min(blade.x, blade.y) * 0.2f);
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(from, to) / spacing));
            long before = _total;
            for (int i = 0; i <= steps; i++)
            {
                Clear(Vector2.Lerp(from, to, (float)i / steps), blade * 0.5f);
            }

            return _total != before;
        }

        private void Clear(Vector2 middle, Vector2 half)
        {
            Vector2 cell = new Vector2(Size.x / Columns, Size.y / Rows);
            Vector2 reach = half + Vector2.one * Feather;
            int firstColumn = Mathf.Max(0, Mathf.FloorToInt((middle.x - reach.x) / cell.x));
            int endColumn = Mathf.Min(Columns, Mathf.CeilToInt((middle.x + reach.x) / cell.x));
            int firstRow = Mathf.Max(0, Mathf.FloorToInt((middle.y - reach.y) / cell.y));
            int endRow = Mathf.Min(Rows, Mathf.CeilToInt((middle.y + reach.y) / cell.y));
            for (int y = firstRow; y < endRow; y++)
            {
                for (int x = firstColumn; x < endColumn; x++)
                {
                    // How far the middle of the cell is outside the blade: nothing is left under it.
                    Vector2 outside = new Vector2(
                        Mathf.Max(0f, Mathf.Abs((x + 0.5f) * cell.x - middle.x) - half.x),
                        Mathf.Max(0f, Mathf.Abs((y + 0.5f) * cell.y - middle.y) - half.y));
                    byte most = (byte)(Mathf.Clamp01(outside.magnitude / Feather) * Full);
                    int index = y * Columns + x;
                    if (_cells[index] <= most) continue;

                    _total -= _cells[index] - most;
                    _cells[index] = most;
                }
            }
        }
    }
}
