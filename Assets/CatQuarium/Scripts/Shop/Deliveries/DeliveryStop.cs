using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace CatQuarium.Shop.Deliveries
{
    /// A door in town that parcels go to. Place one on the pavement at the door, named for the building.
    public class DeliveryStop : MonoBehaviour
    {
        // Empties itself, as every entry leaves when disabled.
        [NoAutoStaticsCleanup]
        private static readonly List<DeliveryStop> Enabled = new List<DeliveryStop>();

        [SerializeField] private string stopName;

        /// Every enabled one, in the order they came up: the same on every machine, since they are in the scene.
        public static IReadOnlyList<DeliveryStop> All => Enabled;

        /// The building's name, from the stop's own field or else the building it belongs to.
        public string StopName => string.IsNullOrWhiteSpace(stopName) && transform.parent != null ? transform.parent.name : stopName;

        /// Position in <see cref="All"/>, sorted by name so that every machine agrees on it.
        public static DeliveryStop Get(int index)
        {
            return index >= 0 && index < Enabled.Count ? Enabled[index] : null;
        }

        public static int IndexOf(DeliveryStop stop)
        {
            return Enabled.IndexOf(stop);
        }

        private void OnEnable()
        {
            Enabled.Add(this);
            Enabled.Sort((a, b) => string.CompareOrdinal(a.StopName, b.StopName));
        }

        private void OnDisable()
        {
            Enabled.Remove(this);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, 3f);
        }

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(stopName) && transform.parent == null)
            {
                Debug.LogError($"{name}: a delivery stop needs a building name, or a building to take it from.", this);
            }
        }
    }
}
