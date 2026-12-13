using System.Collections.Generic;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;

namespace CatQuarium.Shop.Stock
{
    /// <summary>
    /// Ordered stock on its way. Orders wait here; after a short delay the host sends a truck with them, which parks in
    /// the yard behind the shop and does not leave until it has been unloaded.
    /// </summary>
    public class StockDelivery : NetworkBehaviour
    {
        [SerializeField] private TruckSO config;
        [SerializeField] private ProductCatalogSO products;
        [SerializeField] private NetworkObject truckPrefab;
        [Tooltip("Where the truck comes from, on the road.")]
        [SerializeField] private Transform start;
        [Tooltip("Where it stops and turns before reversing in. Must be in line with the parking spot.")]
        [SerializeField] private Transform turn;
        [Tooltip("The truck's middle when parked. Its forward is the way the cab faces, towards the turning point.")]
        [SerializeField] private Transform park;
        [Tooltip("Where it drives off to, and is then removed.")]
        [SerializeField] private Transform exit;

        private readonly SyncList<int> _pending = new SyncList<int>();
        private readonly SyncVar<DeliveryStatus> _status = new SyncVar<DeliveryStatus>();

        private DeliveryTruck _truck;
        private float _timer;

        public DeliveryStatus Status => _status.Value;
        /// Orders waiting for a truck, on any machine.
        public int PendingCount => _pending.Count;
        public int Capacity => config.Capacity;
        /// Whether another crate fits on the next truck.
        public bool CanOrder => _pending.Count < config.Capacity;

        /// What the computer says about the delivery.
        public static string Describe(DeliveryStatus status, int pending, int capacity)
        {
            switch (status)
            {
                case DeliveryStatus.Waiting:
                    return pending >= capacity
                        ? $"The truck is about to set off with {pending} crates, and it is full."
                        : $"The truck is about to set off with {pending} crate(s). Order more to add to it.";
                case DeliveryStatus.Arriving: return "The truck is on its way. Be ready at the back door.";
                case DeliveryStatus.Parked: return "The truck is in the yard. Unload it: it leaves when the bed is empty.";
                case DeliveryStatus.Leaving: return "The truck is leaving.";
                default:
                    return pending >= capacity
                        ? "The next truck is full."
                        : "Crates come on a truck to the yard behind the shop. Order one.";
            }
        }

        /// Adds a crate of a product to the next truck, unless it is full. Host only.
        [Server]
        public bool TryOrder(int product)
        {
            if (!CanOrder || product < 0 || product >= products.Products.Count) return false;

            _pending.Add(product);
            return true;
        }

        /// <summary>
        /// The orders still to come, for saving: waiting for a truck, or on one that has not yet parked, and whether
        /// the truck is parked, which then holds the rest as crates. Host only.
        /// </summary>
        [Server]
        public (List<int> pending, bool parked) Snapshot()
        {
            List<int> pending = new List<int>(_pending);
            if (_truck != null && Status == DeliveryStatus.Arriving)
            {
                pending.AddRange(_truck.Orders);
            }

            return (pending, Status == DeliveryStatus.Parked);
        }

        /// Puts back saved orders and, if it was there, the parked truck. Host only.
        [Server]
        public void Restore(IEnumerable<int> pending, bool parked)
        {
            foreach (int product in pending)
            {
                if (_pending.Count < config.Capacity)
                {
                    _pending.Add(product);
                }
            }

            if (parked && _truck == null)
            {
                DeliveryTruck truck = SpawnTruck();
                truck.PrepareParked(this, products, turn.position, park.position, park.rotation, exit.position);
                Launch(truck);
            }
        }

        /// Sends the waiting orders now. Host only.
        [Server]
        public bool DispatchNow()
        {
            if (_truck != null || _pending.Count == 0) return false;

            Dispatch();
            return true;
        }

        /// Takes the truck away at once, leaving its crates where they are. Host only.
        [Server]
        public void SendAway()
        {
            if (_truck == null) return;

            DeliveryTruck truck = _truck;
            _truck = null;
            _status.Value = DeliveryStatus.Idle;
            if (truck != null && truck.IsSpawned)
            {
                ServerManager.Despawn(truck.NetworkObject);
            }
        }

        /// Called by the truck as it changes what it is doing. Host only.
        [Server]
        public void ReportStatus(DeliveryStatus status)
        {
            _status.Value = status;
        }

        /// Called by the truck as it drives out of the game. Host only.
        [Server]
        public void TruckLeft()
        {
            _truck = null;
            _status.Value = DeliveryStatus.Idle;
        }

        private void Update()
        {
            if (!IsServerStarted || _truck != null) return;

            if (_pending.Count == 0)
            {
                _status.Value = DeliveryStatus.Idle;
                return;
            }

            if (Status != DeliveryStatus.Waiting)
            {
                _status.Value = DeliveryStatus.Waiting;
                _timer = config.DispatchSeconds;
            }

            _timer -= Time.deltaTime;
            if (_timer <= 0f)
            {
                Dispatch();
            }
        }

        [Server]
        private void Dispatch()
        {
            List<int> orders = new List<int>(_pending);
            _pending.Clear();
            DeliveryTruck truck = SpawnTruck();
            Quaternion facing = park.rotation;
            truck.Prepare(this, products, orders, start.position, turn.position, park.position, facing, exit.position);
            Launch(truck);
        }

        private DeliveryTruck SpawnTruck()
        {
            NetworkObject spawned = Instantiate(truckPrefab, start.position, Quaternion.identity);
            return spawned.GetComponent<DeliveryTruck>();
        }

        private void Launch(DeliveryTruck truck)
        {
            _truck = truck;
            ServerManager.Spawn(truck.NetworkObject);
        }

        private void OnValidate()
        {
            if (config == null || products == null || truckPrefab == null || start == null || turn == null
                || park == null || exit == null)
            {
                Debug.LogError($"{name}: needs the truck config, products, truck prefab and four route points.", this);
            }
        }
    }
}
