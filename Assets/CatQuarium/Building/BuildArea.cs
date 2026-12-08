using UnityEngine;

namespace CatQuarium.Building
{
    /// An indoor floor where players can place things. The transform sits at the middle of the floor.
    public class BuildArea : MonoBehaviour
    {
        [SerializeField] private Vector2 floorSize = new Vector2(11.5f, 9.5f);
        [Tooltip("Doorways, in floor coordinates.")]
        [SerializeField] private Rect[] keepClear = { new Rect(-1.5f, 2.75f, 3f, 2f) };
        [SerializeField] private float gridSize = 0.5f;

        /// Whether a position is inside the room.
        public bool Contains(Vector3 position)
        {
            Vector3 local = transform.InverseTransformPoint(position);
            return Mathf.Abs(local.x) <= floorSize.x * 0.5f && Mathf.Abs(local.z) <= floorSize.y * 0.5f;
        }

        /// The world position on the floor at a fraction, 0 to 1, of its width and depth.
        public Vector3 PointAt(Vector2 fraction)
        {
            Vector2 local = Vector2.Scale(fraction - Vector2.one * 0.5f, floorSize);
            return transform.TransformPoint(new Vector3(local.x, 0f, local.y));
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
            bool allowed = BuildGrid.TrySnap(new Vector2(local.x, local.z), footprint, floorSize, keepClear, gridSize,
                out Vector2 snapped);

            position = transform.TransformPoint(new Vector3(snapped.x, 0f, snapped.y));
            rotation = transform.rotation * Quaternion.Euler(0f, quarterTurns * 90f, 0f);
            return allowed;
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
