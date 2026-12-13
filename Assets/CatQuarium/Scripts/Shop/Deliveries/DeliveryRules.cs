using CatQuarium.Shop.Economy;
using UnityEngine;

namespace CatQuarium.Shop.Deliveries
{
    /// The sums behind a delivery job. Pure, so that they can be tested.
    public static class DeliveryRules
    {
        /// What a job pays before any tip, in cents, for a door this far away.
        public static int Pay(DeliverySO config, float distance)
        {
            return Money.FromFins(config.BasePay) + Mathf.RoundToInt(Money.FromFins(1) * config.PayPerMetre * distance);
        }

        /// Seconds allowed for a door this far away.
        public static float TimeLimit(DeliverySO config, float distance)
        {
            return config.MinSeconds + config.SecondsPerMetre * distance;
        }

        /// The tip, in cents: all of its maximum for an instant delivery, none once the time is up.
        public static int Tip(int pay, float elapsed, float limit, float maxTip)
        {
            if (limit <= 0f) return 0;

            float left = Mathf.Clamp01(1f - elapsed / limit);
            return Mathf.RoundToInt(pay * maxTip * left);
        }

        /// Whether a bicycle at a position is at a door, ignoring height.
        public static bool IsAtDoor(Vector3 position, Vector3 door, float radius)
        {
            Vector3 gap = position - door;
            gap.y = 0f;
            return gap.sqrMagnitude <= radius * radius;
        }

        /// Metres between two places, ignoring height.
        public static float FlatDistance(Vector3 from, Vector3 to)
        {
            Vector3 gap = from - to;
            gap.y = 0f;
            return gap.magnitude;
        }

        /// <summary>
        /// Where on the screen to draw the marker for a place, both in viewport terms (0 to 1, y up). A place out of
        /// view, or behind the camera (negative z), is held at the margin in its direction.
        /// </summary>
        public static Vector2 MarkerPosition(Vector3 viewport, float margin, out bool offScreen)
        {
            bool behind = viewport.z < 0f;
            var at = new Vector2(viewport.x, viewport.y);
            var centre = new Vector2(0.5f, 0.5f);
            // A projection from behind comes out mirrored.
            if (behind) at = Vector2.one - at;

            offScreen = behind || at.x < margin || at.x > 1f - margin || at.y < margin || at.y > 1f - margin;
            if (!offScreen) return at;

            Vector2 way = at - centre;
            float reach = Mathf.Max(Mathf.Abs(way.x), Mathf.Abs(way.y));
            // Dead behind: point down, the way to turn being either.
            if (reach < 0.0001f) return new Vector2(0.5f, margin);

            return centre + way * ((0.5f - margin) / reach);
        }

        /// <summary>
        /// Whether a parcel counts as delivered: at the door, and either carried by the courier or loaded on the bicycle
        /// the courier is riding.
        /// </summary>
        public static bool IsDelivered(Vector3 parcel, Vector3 door, float radius, bool carriedByCourier,
            bool onCouriersBicycle)
        {
            return (carriedByCourier || onCouriersBicycle) && IsAtDoor(parcel, door, radius);
        }

        /// Whole seconds left, never negative.
        public static int SecondsLeft(float elapsed, float limit)
        {
            return Mathf.Max(0, Mathf.CeilToInt(limit - elapsed));
        }

        /// How a time reads on the screen: 1:05.
        public static string Clock(int seconds)
        {
            return $"{seconds / 60}:{seconds % 60:00}";
        }
    }
}
