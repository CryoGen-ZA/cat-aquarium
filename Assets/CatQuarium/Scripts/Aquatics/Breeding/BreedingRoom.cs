using System;
using CatQuarium.Environment.Day;
using CatQuarium.Shop.Upgrades;
using FishNet.Object;
using UnityEngine;

namespace CatQuarium.Aquatics.Breeding
{
    /// The breeding room's tanks. The host puts one in each spot the business owns, and breeds them as a day ends.
    public class BreedingRoom : MonoBehaviour
    {
        [Serializable]
        public struct Spot
        {
            public Transform Place;
            [Tooltip("The Breeding Room level that puts a tank here.")]
            [Min(1)] public int Level;
        }

        [SerializeField] private NetworkObject tankPrefab;
        [SerializeField] private DayCycle cycle;
        [Tooltip("Saves refer to these by position in the list, so only add to the end.")]
        [SerializeField] private Spot[] spots = Array.Empty<Spot>();

        private BreedingTank[] _tanks;

        public int SpotCount => spots.Length;

        private void Awake()
        {
            _tanks = new BreedingTank[spots.Length];
        }

        private void OnEnable()
        {
            // A freshly placed aquarium prefab has no reference to the scene's clock.
            if (cycle == null) cycle = FindAnyObjectByType<DayCycle>();
            BusinessUpgrades.AnyChanged += Open;
            if (cycle != null) cycle.Ending += Breed;
        }

        private void OnDisable()
        {
            BusinessUpgrades.AnyChanged -= Open;
            if (cycle != null) cycle.Ending -= Breed;
        }

        /// The tank in a spot, or null if there is none.
        public BreedingTank TankAt(int spot)
        {
            return spot >= 0 && spot < _tanks.Length && _tanks[spot] != null ? _tanks[spot] : null;
        }

        /// Spawns any tank the business owns that is not there yet. Does nothing except on the host.
        public void Open(BusinessUpgrades owned)
        {
            if (owned == null || !owned.IsServerStarted) return;

            int level = owned.Level(UpgradeKind.BreedingRoom);
            for (int i = 0; i < spots.Length; i++)
            {
                if (level < spots[i].Level || _tanks[i] != null) continue;

                Transform place = spots[i].Place;
                NetworkObject spawned = Instantiate(tankPrefab, place.position, place.rotation);
                _tanks[i] = spawned.GetComponent<BreedingTank>();
                owned.ServerManager.Spawn(spawned);
            }
        }

        // Raised by the clock on the host only.
        private void Breed()
        {
            for (int i = 0; i < _tanks.Length; i++)
            {
                if (_tanks[i] != null)
                {
                    _tanks[i].Breed();
                }
            }
        }

        private void OnValidate()
        {
            if (tankPrefab != null && tankPrefab.GetComponent<BreedingTank>() == null)
            {
                Debug.LogError($"{name}: the tank prefab needs a BreedingTank.", this);
            }

            foreach (Spot spot in spots)
            {
                if (spot.Place == null || spot.Level < 1)
                {
                    Debug.LogError($"{name}: every spot needs a place and a level of at least one.", this);
                }
            }
        }
    }
}
