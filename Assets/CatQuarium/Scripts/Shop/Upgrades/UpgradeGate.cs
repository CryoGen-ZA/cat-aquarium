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
            [Tooltip("Optional object or group name inside the imported model. Follows the same rule as Target.")]
            public string ModelPart;
            public UpgradeKind Kind;
            public int Level;
            [Tooltip("Present once owned, rather than until then.")]
            public bool WhenOwned;
        }

        [SerializeField] private Part[] parts = Array.Empty<Part>();
        [SerializeField] private BuildArea floor;
        [Tooltip("Prefab-owned parent of the linked building model.")]
        [SerializeField] private Transform modelRoot;

        private readonly List<Part> _resolved = new List<Part>();

        // Keep all transforms, including the exporter's axis and unit conversion, inside the FBX.
        // The name survives reordering, regrouping and replacement of imported sub-assets.
        private IEnumerable<Part> ResolveParts()
        {
            Transform[] nodes = modelRoot != null
                ? modelRoot.GetComponentsInChildren<Transform>(true)
                : Array.Empty<Transform>();

            foreach (Part part in parts)
            {
                yield return part;
                if (string.IsNullOrEmpty(part.ModelPart)) continue;

                bool found = false;
                foreach (Transform node in nodes)
                {
                    if (node.name != part.ModelPart) continue;
                    Part visual = part;
                    visual.Target = node.gameObject;
                    found = true;
                    yield return visual;
                }

                if (!found)
                {
                    Debug.LogWarning($"Shop model is missing '{part.ModelPart}' for {part.Kind} {part.Level}.", this);
                }
            }
        }

        private void OnEnable()
        {
            _resolved.Clear();
            _resolved.AddRange(ResolveParts());
            // Only gameplay targets carry wall colliders. The model stays visual-only.
            foreach (Part part in parts)
            {
                if (!part.WhenOwned)
                {
                    floor.KeepBare(part.Target.transform);
                }
            }

            BusinessUpgrades.AnyChanged += Apply;
            BusinessUpgrades current = BusinessUpgrades.Instance;
            // The menu can enable the shop before FishNet has linked the scene object.
            Apply(current != null && current.NetworkObject != null && current.IsSpawned ? current : null);
        }

        private void OnDisable()
        {
            BusinessUpgrades.AnyChanged -= Apply;
        }

        /// Adds what stands in the way until bought, so that paths can be worked out as if it all were.
        public void GetBarriers(List<GameObject> into)
        {
            // Lighting and navigation baking also run in Edit Mode, before OnEnable.
            foreach (Part part in ResolveParts())
            {
                if (!part.WhenOwned)
                {
                    into.Add(part.Target);
                }
            }
        }

        private void Apply(BusinessUpgrades owned)
        {
            foreach (Part part in _resolved)
            {
                bool has = owned != null && owned.Level(part.Kind) >= part.Level;
                part.Target.SetActive(has == part.WhenOwned);
            }

            floor.OpenLevel = owned != null ? owned.Level(UpgradeKind.StoreExpansion) : 0;
        }
    }
}
