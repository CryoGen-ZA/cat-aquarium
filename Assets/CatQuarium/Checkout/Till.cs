using System.Collections.Generic;
using CatQuarium.Building;
using CatQuarium.Customers;
using CatQuarium.Economy;
using CatQuarium.Interaction;
using CatQuarium.UI;
using FishNet.Connection;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;
using UnityEngine.AI;

namespace CatQuarium.Checkout
{
    /// <summary>
    /// A placed cash register, where customers queue and pay. Customers stand on its forward side and the cashier
    /// behind it. The host owns the queue and takes the money. Anyone may serve; the first to hand over enough change
    /// completes the sale.
    /// </summary>
    public class Till : NetworkBehaviour, IInteractable, IPickUpRule
    {
        private const float QueueFront = 0.8f;
        private const float QueueAcross = -0.35f;
        private const float QueueSpacing = 0.85f;
        private const int QueueTries = 8;
        private const float SampleDistance = 0.3f;
        private const float CounterTop = 0.92f;
        private const float FirstItem = -0.75f;
        private const float ItemSpacing = 0.24f;
        private const float RowOffset = 0.17f;

        [SerializeField] private BuildCatalogSO building;
        [SerializeField] private DocumentLabel display;

        private readonly SyncVar<Customer> _serving = new SyncVar<Customer>();
        private readonly SyncVar<int> _queued = new SyncVar<int>();
        private readonly List<Customer> _queue = new List<Customer>();

        private BusinessAccount _account;
        private int _shown = -2;

        /// The customer at the counter, or null.
        public Customer Serving => _serving.Value;
        /// How many customers are waiting or being served.
        public int QueueLength => _queued.Value;
        public bool CanPickUp => _queued.Value == 0;

        private void Update()
        {
            if (!IsSpawned) return;

            int total = Serving != null ? Serving.Total : -1;
            if (total == _shown) return;

            _shown = total;
            display.Text = total < 0 ? "Fish Shop" : $"Total\n{Money.Number(total)}";
        }

        public override void OnStartServer()
        {
            _account = FindAnyObjectByType<BusinessAccount>();
        }

        public override void OnStopServer()
        {
            _queue.Clear();
            _queued.Value = 0;
            _serving.Value = null;
        }

        /// Adds a customer to the back of the queue. Host only.
        [Server]
        public void Join(Customer customer)
        {
            if (_queue.Contains(customer)) return;

            _queue.Add(customer);
            _queued.Value = _queue.Count;
        }

        /// How many are ahead of a customer in the queue, or -1 if it is not in it. Host only.
        public int PlaceOf(Customer customer)
        {
            return _queue.IndexOf(customer);
        }

        /// <summary>
        /// Where to stand with this many ahead: straight back from the counter, then along it where there is no room.
        /// </summary>
        /// <returns>False if there is nowhere to stand at the counter at all.</returns>
        public bool TryGetQueueSpot(int place, BuildArea shop, out Vector3 spot)
        {
            spot = default;
            int found = 0;
            for (int i = 0; i < QueueTries; i++)
            {
                bool back = i < QueueTries / 2;
                Vector3 local = back
                    ? new Vector3(QueueAcross, 0f, QueueFront + i * QueueSpacing)
                    : new Vector3(QueueAcross - (i - QueueTries / 2 + 1) * QueueSpacing, 0f, QueueFront);
                Vector3 wanted = transform.TransformPoint(local);
                if (!shop.Contains(wanted)) continue;
                if (!NavMesh.SamplePosition(wanted, out NavMeshHit hit, SampleDistance, NavMesh.AllAreas)) continue;

                spot = hit.position;
                if (found++ == place) return true;
            }

            // More in the queue than there is room for: the last ones bunch up at the end.
            return found > 0;
        }

        /// Marks the customer that has reached the counter. Host only.
        [Server]
        public void Serve(Customer customer)
        {
            _serving.Value = customer;
        }

        /// Takes a customer out of the queue, if it is in it.
        public void Leave(Customer customer)
        {
            if (!IsServerStarted || !_queue.Remove(customer)) return;

            _queued.Value = _queue.Count;
            if (_serving.Value == customer)
            {
                _serving.Value = null;
            }
        }

        /// <summary>
        /// Where an item lies on the counter. Scanned ones are moved across to the cashier's side.
        /// </summary>
        public void CounterSlot(int index, bool scanned, out Vector3 position, out Quaternion rotation)
        {
            Vector3 local = new Vector3(FirstItem + index * ItemSpacing, CounterTop, scanned ? -RowOffset : RowOffset);
            position = transform.TransformPoint(local);
            rotation = transform.rotation;
        }

        public string GetPrompt(PlayerInteractor who)
        {
            return Serving != null && Serving.Step == CustomerStep.Paying ? "E: take payment" : null;
        }

        public void Interact(PlayerInteractor who)
        {
            who.GetComponent<TillPanel>().Open(this);
        }

        /// Asks the host to give a paying customer this much change, in cents.
        [ServerRpc(RequireOwnership = false)]
        public void RequestPay(Customer customer, int change, NetworkConnection sender = null)
        {
            if (customer == null || customer != Serving || customer.Step != CustomerStep.Paying) return;
            if (change < 0 || change % Money.Smallest != 0) return;
            NetworkObject player = sender?.FirstObject;
            if (player == null || !building.IsWithinReach(player.transform.position, transform.position)) return;
            // Already settled, and about to leave the counter.
            if (customer.Cash <= 0 && customer.Total > 0) return;

            if (change < customer.Cash - customer.Total)
            {
                customer.Complain();
                return;
            }

            // Extra change comes out of the shop's pocket.
            _account.Add(customer.Cash - change);
            customer.Settle();
        }
    }
}
