using System;
using CatQuarium.Shop.Building;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace CatQuarium.Shop.Stock
{
    /// The backroom spots where ordered crates appear.
    public partial class DeliveryArea : MonoBehaviour
    {
        [SerializeField] private Transform[] spots;

        /// Raised when a crate appears, moves or goes, which may free or fill a spot, or when any stock changes.
        [AutoStaticsCleanup]
        public static event Action Changed;

        /// Finds an unobstructed spot for a crate.
        public bool TryFindFreeSpot(Vector3 crateSize, out Transform free)
        {
            // Crates moved this frame are not in the physics scene until it is synced.
            Physics.SyncTransforms();
            foreach (Transform spot in spots)
            {
                if (ClearSpace.IsClear(crateSize, spot.position, spot.rotation))
                {
                    free = spot;
                    return true;
                }
            }

            free = null;
            return false;
        }

        internal static void NotifyChanged()
        {
            Changed?.Invoke();
        }
    }
}
