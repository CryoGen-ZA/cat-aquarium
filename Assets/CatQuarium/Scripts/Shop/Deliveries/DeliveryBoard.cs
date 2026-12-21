using System.Collections.Generic;
using CatQuarium.Player.Interaction;
using FishNet.Connection;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;
using CatQuarium.Shop.Building;
using CatQuarium.Shop.Stock;

namespace CatQuarium.Shop.Deliveries
{
    /// A board on the wall that posts delivery jobs. Players take one, then ride to the door before the time is up.
    public class DeliveryBoard : NetworkBehaviour, IInteractable
    {
        [SerializeField] private DeliverySO config;
        [SerializeField] private BuildCatalogSO catalog;

        private readonly SyncList<DeliveryJob> _jobs = new SyncList<DeliveryJob>();

        private float _timer;
        private int _nextId = 1;

        public DeliverySO Config => config;
        public IReadOnlyList<DeliveryJob> Jobs => _jobs.Collection;
        public int Count => _jobs.Count;

        public string GetPrompt(PlayerInteractor who)
        {
            return "{Interact}: delivery jobs";
        }

        public void Interact(PlayerInteractor who)
        {
            who.GetComponent<DeliveryPanel>().Open(this);
        }

        public override void OnStartServer()
        {
            _timer = 5f;
        }

        private void Update()
        {
            if (!IsServerStarted || _jobs.Count >= config.BoardCapacity || DeliveryStop.All.Count == 0) return;

            _timer -= Time.deltaTime;
            if (_timer > 0f) return;

            _timer = config.PostSeconds;
            Post();
        }

        /// Asks the host to give a job to the sender.
        [ServerRpc(RequireOwnership = false)]
        public void RequestAccept(int jobId, NetworkConnection sender = null)
        {
            NetworkObject player = sender?.FirstObject;
            if (player == null || !catalog.IsWithinReach(player.transform.position, transform.position)) return;
            if (!player.TryGetComponent(out PlayerDeliveries deliveries) || !deliveries.CanTakeJob) return;
            if (!player.TryGetComponent(out PlayerCarrier carrier)) return;

            for (int i = 0; i < _jobs.Count; i++)
            {
                if (_jobs[i].Id != jobId) continue;

                DeliveryStop stop = DeliveryStop.Get(_jobs[i].Stop);
                NetworkObject made = Instantiate(config.ParcelPrefab, transform.position, Quaternion.identity);
                ServerManager.Spawn(made);
                StockCrate parcel = made.GetComponent<StockCrate>();
                parcel.MakeParcel(stop != null ? stop.StopName : "?");
                parcel.PickUp(player);
                if (deliveries.TryAccept(_jobs[i], parcel))
                {
                    _jobs.RemoveAt(i);
                }
                else
                {
                    ServerManager.Despawn(made);
                }

                return;
            }
        }

        [Server]
        private void Post()
        {
            int stop = Random.Range(0, DeliveryStop.All.Count);
            float distance = Vector3.Distance(transform.position, DeliveryStop.Get(stop).transform.position);
            _jobs.Add(new DeliveryJob
            {
                Id = _nextId++,
                Stop = stop,
                Pay = DeliveryRules.Pay(config, distance),
                Limit = DeliveryRules.TimeLimit(config, distance)
            });
        }

        private void OnValidate()
        {
            if (config == null || catalog == null)
            {
                Debug.LogError($"{name}: needs the delivery config and the build catalog.", this);
            }
        }
    }
}
