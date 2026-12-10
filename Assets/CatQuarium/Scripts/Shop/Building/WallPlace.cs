using FishNet.Object;
using UnityEngine;

namespace CatQuarium.Shop.Building
{
    /// Where things may be hung.
    public static class WallPlace
    {
        private const int SolidMask = 1 << 0;
        // The most a wall's normal may point up or down.
        private const float MaxLean = 0.1f;
        private const float Probe = 0.1f;
        private const float Flush = 0.02f;
        private const float Gap = 0.01f;
        private const float IntoRoom = 0.3f;
        // How far a window's frame reaches past its glass.
        private const float WindowFrame = 0.12f;
        // The glass sits part way through the wall.
        private const float WallDepth = 0.3f;

        /// <summary>
        /// Checks whether something can hang flat at a point on a wall inside the room.
        /// </summary>
        /// <param name="area">The room.</param>
        /// <param name="size">Width, height and depth of the thing.</param>
        /// <param name="point">Where the middle of its back would be.</param>
        /// <param name="normal">Which way the surface there faces.</param>
        /// <param name="position">Where it would hang.</param>
        /// <param name="rotation">How it would be turned: facing out of the wall.</param>
        /// <returns>
        /// True if there is bare wall behind all of it, nothing in front of it and no window under it.
        /// </returns>
        public static bool TryPlace(BuildArea area, Vector3 size, Vector3 point, Vector3 normal, out Vector3 position,
            out Quaternion rotation)
        {
            position = point;
            rotation = Quaternion.identity;
            Vector3 outward = new Vector3(normal.x, 0f, normal.z);
            // Written so that a client's NaN is refused too.
            if (!(Mathf.Abs(normal.y) <= MaxLean) || !(outward.sqrMagnitude > 0.5f)) return false;

            outward.Normalize();
            rotation = Quaternion.LookRotation(outward);
            if (!area.Contains(point + outward * IntoRoom)) return false;

            Vector3 across = rotation * Vector3.right * (size.x * 0.5f);
            Vector3 up = Vector3.up * (size.y * 0.5f);
            if (!IsWall(area, point, outward) || !IsWall(area, point + across + up, outward)
                || !IsWall(area, point + across - up, outward) || !IsWall(area, point - across + up, outward)
                || !IsWall(area, point - across - up, outward)) return false;

            Vector3 centre = point + outward * (size.z * 0.5f + Gap);
            Vector3 halfExtents = new Vector3(size.x * 0.5f - Gap, size.y * 0.5f - Gap, size.z * 0.5f);
            if (Physics.CheckBox(centre, halfExtents, rotation, SolidMask, QueryTriggerInteraction.Ignore))
            {
                return false;
            }

            Bounds behind = new Bounds(point, Vector3.zero);
            Vector3 side = rotation * Vector3.right * (size.x * 0.5f + WindowFrame);
            Vector3 rise = Vector3.up * (size.y * 0.5f + WindowFrame);
            behind.Encapsulate(point + side + rise);
            behind.Encapsulate(point - side - rise);
            behind.Encapsulate(point - outward * WallDepth);
            return !area.CoversWindow(behind);
        }

        private static bool IsWall(BuildArea area, Vector3 point, Vector3 outward)
        {
            return Physics.Raycast(point + outward * Probe, -outward, out RaycastHit hit, Probe + Flush, SolidMask,
                    QueryTriggerInteraction.Ignore)
                && hit.distance >= Probe - Flush
                && hit.collider.GetComponentInParent<NetworkObject>() == null
                && area.CanHangOn(hit.collider);
        }
    }
}
