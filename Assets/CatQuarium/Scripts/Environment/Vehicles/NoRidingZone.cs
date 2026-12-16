using System;
using UnityEngine;

namespace CatQuarium.Environment.Vehicles
{
    /// A rectangle of ground that bicycles cannot be ridden into.
    public class NoRidingZone : MonoBehaviour
    {
        [Tooltip("Width and depth, centred on this object.")]
        [SerializeField] private Vector2 size = new Vector2(1f, 1f);

        /// Whether moving between two points goes further into the zone. Moving out of it is always allowed.
        public bool Blocks(Vector3 from, Vector3 to)
        {
            float depth = Depth(to);
            return depth > 0f && depth > Depth(from);
        }

        // How far inside the edge a point is; negative outside.
        private float Depth(Vector3 position)
        {
            Vector3 local = transform.InverseTransformPoint(position);
            return Mathf.Min(size.x * 0.5f - Mathf.Abs(local.x), size.y * 0.5f - Mathf.Abs(local.z));
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.DrawCube(transform.position, new Vector3(size.x, 1 , size.y));
        }
    }
}
