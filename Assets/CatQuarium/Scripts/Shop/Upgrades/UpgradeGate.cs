using System;
using System.Collections.Generic;
using CatQuarium.Shop.Building;
using UnityEngine;

namespace CatQuarium.Shop.Upgrades
{
    /// Shapes the shop to what the business owns: takes walls down, lights new rooms and opens floor to build on.
    public class UpgradeGate : MonoBehaviour
    {
        [Serializable]
        public struct Part
        {
            public GameObject Target;
            public UpgradeKind Kind;
            public int Level;
            [Tooltip("Present once owned, rather than until then.")]
            public bool WhenOwned;
        }

        [SerializeField] private Part[] parts = Array.Empty<Part>();
        [SerializeField] private BuildArea floor;

        private void OnEnable()
        {
            // Or what hangs on one would be left in mid air once it is bought away.
            foreach (Part part in parts)
            {
                if (!part.WhenOwned)
                {
                    floor.KeepBare(part.Target.transform);
                }
            }

            BusinessUpgrades.AnyChanged += Apply;
            BusinessUpgrades current = BusinessUpgrades.Instance;
            Apply(current != null && current.IsSpawned ? current : null);
        }

        private void OnDisable()
        {
            BusinessUpgrades.AnyChanged -= Apply;
        }

        /// Adds what stands in the way until bought, so that paths can be worked out as if it all were.
        public void GetBarriers(List<GameObject> into)
        {
            foreach (Part part in parts)
            {
                if (!part.WhenOwned)
                {
                    into.Add(part.Target);
                }
            }
        }

        private void Apply(BusinessUpgrades owned)
        {
            foreach (Part part in parts)
            {
                bool has = owned != null && owned.Level(part.Kind) >= part.Level;
                part.Target.SetActive(has == part.WhenOwned);
            }

            floor.OpenLevel = owned != null ? owned.Level(UpgradeKind.StoreExpansion) : 0;
        }
    }
}
