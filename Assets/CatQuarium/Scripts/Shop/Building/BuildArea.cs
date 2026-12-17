using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatQuarium.Shop.Building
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
        [SerializeField] private Section[] sections = Array.Empty<Section>();
        [Tooltip("Windows, which nothing may be hung over.")]
        [SerializeField] private Renderer[] windows = Array.Empty<Renderer>();
        [Tooltip("Also reserve the bounds of all Pane_ renderers in this model.")]
        [SerializeField] private Transform windowSource;

        private readonly HashSet<Transform> _bareWalls = new HashSet<Transform>();
        private Renderer[] _modelWindows;

        private void OnEnable()
        {
            _modelWindows = null;
        }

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

        /// Stops anything being hung on a wall, such as one that may later be taken down.
        public void KeepBare(Transform wall)
        {
            _bareWalls.Add(wall);
        }

        /// Whether things may be hung on a surface.
        public bool CanHangOn(Collider surface)
        {
            for (Transform part = surface.transform; part != null; part = part.parent)
            {
                if (_bareWalls.Contains(part)) return false;
            }

            return true;
        }

        /// Whether any of a box of space takes in a window.
        public bool CoversWindow(Bounds space)
        {
            if (IntersectsWindow(windows, space)) return true;
            if (windowSource == null) return false;

            if (_modelWindows == null || !Application.isPlaying)
            {
                _modelWindows = Array.FindAll(windowSource.GetComponentsInChildren<Renderer>(true),
                    renderer => renderer.name.StartsWith("Pane_", StringComparison.Ordinal));
            }
            return IntersectsWindow(_modelWindows, space);
        }

        private static bool IntersectsWindow(Renderer[] panes, Bounds space)
        {
            foreach (Renderer window in panes)
            {
                if (window != null && window.bounds.Intersects(space)) return true;
            }

            return false;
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
        /// Checks a wanted position and turn on the floor. Nothing snaps: the thing goes exactly where aimed.
        /// </summary>
        /// <param name="wanted">World position.</param>
        /// <param name="size">Size of the thing being placed.</param>
        /// <param name="yaw">Turn relative to the room, in degrees.</param>
        /// <param name="position">World position on the floor.</param>
        /// <param name="rotation">World rotation.</param>
        /// <returns>True if all of it is on the open floor and it covers no doorway.</returns>
        public bool TryPlace(Vector3 wanted, Vector3 size, float yaw, out Vector3 position, out Quaternion rotation)
        {
            Vector3 local = transform.InverseTransformPoint(wanted);
            Vector2 centre = new Vector2(local.x, local.z);
            Vector2[] corners = FreePlace.Corners(centre, new Vector2(size.x, size.z), yaw);
            bool allowed = true;
            foreach (Vector2 corner in corners)
            {
                allowed &= Inside(Main, corner) || TryFindSection(corner, out _);
            }

            foreach (Rect doorway in keepClear)
            {
                allowed &= !FreePlace.Overlaps(corners, doorway);
            }

            position = transform.TransformPoint(new Vector3(centre.x, 0f, centre.y));
            rotation = transform.rotation * Quaternion.Euler(0f, yaw, 0f);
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
            if (floorSize.x <= 0f || floorSize.y <= 0f)
            {
                Debug.LogError($"{name}: the floor size must be positive.", this);
            }
        }
    }
}
