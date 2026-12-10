using FishNet.Object;
using UnityEngine;

namespace CatQuarium.Shop.Building
{
    /// Where things may be set down.
    public static class ClearSpace
    {
        private const int SolidMask = 1 << 0;
        private const float OverlapMargin = 0.02f;
        private const float FloorClearance = 0.05f;
        private const float FlatSurface = 0.9f;
        private const float SurfaceProbe = 0.2f;

        /// <summary>
        /// Whether a surface can be set down on: flat floor, ground or fixed furniture. Not a placed object,
        /// since whatever rested on it would float once that was picked up.
        /// </summary>
        /// <param name="hit">Where the surface was hit.</param>
        /// <param name="allowReserved">Whether a <see cref="ReservedSpot"/> counts.</param>
        public static bool IsRestingSurface(RaycastHit hit, bool allowReserved = false)
        {
            return hit.normal.y >= FlatSurface && hit.collider.GetComponentInParent<NetworkObject>() == null
                && (allowReserved || !hit.collider.TryGetComponent(out ReservedSpot _));
        }

        /// Checks a point sent by a client, returning where on the open surface there it lands.
        public static bool TryFindRestingPlace(Vector3 point, out Vector3 resting)
        {
            bool found = TryProbe(point, out RaycastHit hit) && IsRestingSurface(hit);
            resting = found ? hit.point : point;
            return found;
        }

        /// <summary>
        /// As <see cref="TryFindRestingPlace(Vector3, out Vector3)"/>, for something reserved spots accept.
        /// </summary>
        /// <param name="point">The point sent by the client.</param>
        /// <param name="yaw">How the thing is turned. Replaced by the spot's own on a reserved spot.</param>
        /// <param name="resting">Where it lands: the middle of a reserved spot, otherwise under the point.</param>
        public static bool TryFindRestingPlace(Vector3 point, ref float yaw, out Vector3 resting)
        {
            bool found = TryProbe(point, out RaycastHit hit) && IsRestingSurface(hit, true);
            resting = found ? hit.point : point;
            if (found && hit.collider.TryGetComponent(out ReservedSpot spot))
            {
                Vector3 middle = hit.collider.bounds.center;
                resting = new Vector3(middle.x, hit.point.y, middle.z);
                yaw = spot.transform.eulerAngles.y;
            }

            return found;
        }

        /// <summary>
        /// Whether there is room for something to stand somewhere.
        /// </summary>
        /// <param name="size">Width, height and depth of the thing.</param>
        /// <param name="position">Where the middle of its base would be.</param>
        /// <param name="rotation">How it would be turned.</param>
        public static bool IsClear(Vector3 size, Vector3 position, Quaternion rotation)
        {
            Vector3 centre = position + Vector3.up * (size.y * 0.5f + FloorClearance - OverlapMargin);
            Vector3 halfExtents = size * 0.5f - Vector3.one * OverlapMargin;
            return !Physics.CheckBox(centre, halfExtents, rotation, SolidMask, QueryTriggerInteraction.Ignore);
        }

        private static bool TryProbe(Vector3 point, out RaycastHit hit)
        {
            return Physics.Raycast(point + Vector3.up * SurfaceProbe, Vector3.down, out hit, SurfaceProbe * 2f,
                SolidMask, QueryTriggerInteraction.Ignore);
        }
    }
}
