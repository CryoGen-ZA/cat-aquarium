using System;
using UnityEngine;

namespace CatQuarium.Building
{
    /// <summary>
    /// An indoor floor where players can place things. The transform sits at the middle of the main floor. Further
    /// sections of floor open as <see cref="OpenLevel"/> rises.
    /// </summary>
    public class BuildArea : MonoBehaviour
    {
        /// More floor, in the same coordinates as the main floor, usable from a level up.
        [Serializable]
        public struct Section
        {
            public Rect Area;
            public int Level;
        }

        [SerializeField] private Vector2 floorSize = new Vector2(11.5f, 9.5f);
        [Tooltip("Doorways, in floor coordinates.")]
        [SerializeField] private Rect[] keepClear = { new Rect(-1.5f, 2.75f, 3f, 2f) };
        [SerializeField] private float gridSize = 0.5f;
        [SerializeField] private Section[] sections = Array.Empty<Section>();

        /// Which sections are open.
        public int OpenLevel { get; set; }

        private Rect Main => new Rect(floorSize * -0.5f, floorSize);

        /// Whether a position is inside the room.
        public bool Contains(Vector3 position)
        {
            Vector3 local = transform.InverseTransformPoint(position);
            Vector2 point = new Vector2(local.x, local.z);
            return Inside(Main, point) || TryFindSection(point, out _);
        }

        /// <summary>
        /// A world position on the open floor. The first fraction, 0 to 1, runs across the width of one open part after
        /// another, by their sizes; the second across the depth.
        /// </summary>
        public Vector3 PointAt(Vector2 fraction)
        {
            float total = Size(Main);
            foreach (Section section in sections)
            {
                total += section.Level <= OpenLevel ? Size(section.Area) : 0f;
            }

            float wanted = fraction.x * total;
            Rect chosen = Main;
            foreach (Section section in sections)
            {
                if (wanted <= Size(chosen)) break;
                if (section.Level > OpenLevel) continue;

                wanted -= Size(chosen);
                chosen = section.Area;
            }

            return transform.TransformPoint(new Vector3(chosen.xMin + chosen.width * (wanted / Size(chosen)), 0f,
                chosen.yMin + chosen.height * fraction.y));
        }

        /// <summary>
        /// Snaps a wanted position to the floor grid.
        /// </summary>
        /// <param name="wanted">World position.</param>
        /// <param name="size">Size of the thing being placed.</param>
        /// <param name="quarterTurns">Rotation relative to the room, in steps of 90 degrees.</param>
        /// <param name="position">Snapped world position on the floor.</param>
        /// <param name="rotation">World rotation.</param>
        /// <returns>True if the thing fits on the floor there without covering a doorway.</returns>
        public bool TrySnap(Vector3 wanted, Vector3 size, int quarterTurns, out Vector3 position,
            out Quaternion rotation)
        {
            Vector3 local = transform.InverseTransformPoint(wanted);
            bool sideways = (quarterTurns & 1) != 0;
            Vector2 footprint = sideways ? new Vector2(size.z, size.x) : new Vector2(size.x, size.z);
            Vector2 point = new Vector2(local.x, local.z);
            bool allowed;
            Vector2 snapped;
            if (TryFindSection(point, out Rect section))
            {
                // No doorways to keep clear out there.
                allowed = BuildGrid.TrySnap(point - section.center, footprint, section.size, Array.Empty<Rect>(),
                    gridSize, out snapped);
                snapped += section.center;
            }
            else
            {
                allowed = BuildGrid.TrySnap(point, footprint, floorSize, keepClear, gridSize, out snapped);
            }

            position = transform.TransformPoint(new Vector3(snapped.x, 0f, snapped.y));
            rotation = transform.rotation * Quaternion.Euler(0f, quarterTurns * 90f, 0f);
            return allowed;
        }

        private bool TryFindSection(Vector2 point, out Rect area)
        {
            foreach (Section section in sections)
            {
                if (section.Level <= OpenLevel && Inside(section.Area, point))
                {
                    area = section.Area;
                    return true;
                }
            }

            area = default;
            return false;
        }

        // Unlike Rect.Contains, counts all four edges.
        private static bool Inside(Rect area, Vector2 point)
        {
            return point.x >= area.xMin && point.x <= area.xMax && point.y >= area.yMin && point.y <= area.yMax;
        }

        private static float Size(Rect area)
        {
            return area.width * area.height;
        }

        private void OnValidate()
        {
            if (floorSize.x <= 0f || floorSize.y <= 0f || gridSize <= 0f)
            {
                Debug.LogError($"{name}: the floor and grid sizes must be positive.", this);
            }
        }
    }
}
