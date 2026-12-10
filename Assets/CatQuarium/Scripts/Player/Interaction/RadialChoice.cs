using UnityEngine;

namespace CatQuarium.Player.Interaction
{
    /// Which of the equal slices of a wheel a direction points at.
    public static class RadialChoice
    {
        public const int None = -1;

        /// <param name="direction">From the middle of the wheel, with up positive.</param>
        /// <param name="firstAngle">Where the middle of slice 0 is, in degrees clockwise from up. The rest follow
        /// clockwise.</param>
        /// <param name="deadZone">Shorter directions point at nothing.</param>
        public static int Pick(Vector2 direction, int count, float firstAngle, float deadZone)
        {
            if (direction.sqrMagnitude < deadZone * deadZone) return None;

            float slice = 360f / count;
            float angle = Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg;
            return (int)(Mathf.Repeat(angle - firstAngle + slice * 0.5f, 360f) / slice) % count;
        }
    }
}
