using System;
using System.Collections.Generic;
using CatQuarium.Fishing;
using CatQuarium.Tanks;
using UnityEngine;

namespace CatQuarium.Building
{
    /// Everything in the build menu, in menu order.
    [CreateAssetMenu(menuName = "Cat-Quarium/Build Catalog", fileName = "BuildCatalog")]
    public class BuildCatalogSO : ScriptableObject
    {
        // Slack for the movement that happens while a request is on its way to the host.
        private const float ReachSlack = 3f;

        [SerializeField] private PlaceableSO[] items = Array.Empty<PlaceableSO>();
        [Tooltip("How far a player can place, pick up or open a tank.")]
        [SerializeField] private float reach = 5f;
        [Tooltip("Fish the tanks are checked against. Assigned by the scene builder.")]
        [SerializeField] private FishingSO fishing;

        public IReadOnlyList<PlaceableSO> Items => items;
        public float Reach => reach;

        /// The host's check on a request: whether a player standing at one point could have reached another.
        public bool IsWithinReach(Vector3 player, Vector3 target)
        {
            float limit = reach + ReachSlack;
            return (target - player).sqrMagnitude <= limit * limit;
        }

        private void OnValidate()
        {
            if (items.Length == 0 || Array.IndexOf(items, null) >= 0 || reach <= 0f)
            {
                Debug.LogError($"{name}: needs a positive reach and a list of items with no empty slots.", this);
                return;
            }

            if (fishing != null)
            {
                CheckTanksAgainstFish();
            }
        }

        private void CheckTanksAgainstFish()
        {
            HashSet<PlaceableSO> used = new HashSet<PlaceableSO>();
            foreach (FishSO species in fishing.Fish)
            {
                bool housed = false;
                foreach (PlaceableSO item in items)
                {
                    if (item is TankSO tank && species.LengthRangeCm.y <= tank.MaxFishLengthCm
                        && species.TankSpace <= tank.Space)
                    {
                        housed = true;
                        used.Add(tank);
                    }
                }

                if (!housed)
                {
                    Debug.LogError($"{name}: no tank can take a full-grown {species.DisplayName}.", this);
                }
            }

            foreach (PlaceableSO item in items)
            {
                if (item is TankSO && !used.Contains(item))
                {
                    Debug.LogError($"{name}: {item.DisplayName} cannot hold any fish.", this);
                }
            }
        }
    }
}
