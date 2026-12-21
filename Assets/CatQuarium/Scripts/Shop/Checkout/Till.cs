using System.Collections.Generic;
using CatQuarium.Shop.Building;
using CatQuarium.Shop.Customers;
using CatQuarium.Shop.Economy;
using CatQuarium.Player.Interaction;
using FishNet.Connection;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using FishNet.Transporting;
using UnityEngine;
using UnityEngine.AI;

namespace CatQuarium.Shop.Checkout
{
    /// <summary>
    /// A placed cash register, where customers queue and pay. Customers stand on its forward side and the cashier
    /// behind it. The host owns the queue and takes the money. Anyone may serve, one at a time.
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
        [SerializeField] private TillCounter counter;
        [SerializeField] private TillScreen screen;
        [Tooltip("Where the cashier's camera goes.")]
        [SerializeField] private Transform viewPoint;
        [Tooltip("The drawer compartments and the Done button, clickable only for the cashier.")]
        [SerializeField] private Collider[] controls = new Collider[0];

        private readonly SyncVar<Customer> _serving = new SyncVar<Customer>();
        private readonly SyncVar<int> _queued = new SyncVar<int>();
        private readonly SyncVar<NetworkObject> _cashier = new SyncVar<NetworkObject>();
        // Which of the customer's pieces are in the drawer.
        private readonly SyncList<int> _collected = new SyncList<int>();
        private readonly SyncVar<bool> _refused = new SyncVar<bool>();
        private readonly List<Customer> _queue = new List<Customer>();
        private readonly List<int> _pieces = new List<int>();

        private BusinessAccount _account;
        private TillPanel _panel;
        // Host only.
        private NetworkConnection _connection;

        /// The customer at the counter, or null.
        public Customer Serving => _serving.Value;
        /// How many customers are waiting or being served.
        public int QueueLength => _queued.Value;
        public bool CanPickUp => _queued.Value == 0;
        /// Not while anyone is queuing or serving at it.
        public bool CanMove => _queued.Value == 0 && _cashier.Value == null;

        public bool HasCashier => _cashier.Value != null;
        /// Whether the last change offered was too little.
        public bool Refused => _refused.Value;
        public TillCounter Counter => counter;
        public TillScreen Screen => screen;
        public Transform ViewPoint => viewPoint;

        private void Awake()
        {
            _cashier.OnChange += (previous, next, asServer) => ShowCashier();
            SetClickable(false);
        }

        public override void OnStartServer()
        {
            _account = FindAnyObjectByType<BusinessAccount>();
            ServerManager.OnRemoteConnectionState += OnRemoteConnectionState;
        }

        public override void OnStopServer()
        {
            ServerManager.OnRemoteConnectionState -= OnRemoteConnectionState;
            _queue.Clear();
            _queued.Value = 0;
            _serving.Value = null;
            ResetSale();
        }

        public override void OnStartClient()
        {
            ShowCashier();
        }

        public override void OnStopClient()
        {
            LeavePanel();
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
            if (_serving.Value != customer)
            {
                ResetSale();
            }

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
                ResetSale();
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
            if (Serving == null || Serving.Step != CustomerStep.Paying) return null;

            return HasCashier ? "The till is in use" : "{Interact}: take payment";
        }

        public void Interact(PlayerInteractor who)
        {
            if (!HasCashier)
            {
                RequestUse(who.Player.GetComponent<NetworkObject>());
            }
        }

        public bool IsCollected(int index)
        {
            return _collected.Contains(index);
        }

        /// Turns the drawer compartments and Done button on for the local cashier.
        public void SetClickable(bool clickable)
        {
            foreach (Collider control in controls)
            {
                control.enabled = clickable;
            }
        }

        /// Called by the panel when its player steps away.
        internal void Left()
        {
            if (_panel == null) return;

            _panel = null;
            if (IsSpawned)
            {
                RequestRelease();
            }
        }

        /// Hands over the change laid out.
        public void Pay(TillSale sale)
        {
            RequestPay(Serving, sale.ChangeOut);
        }

        [ServerRpc(RequireOwnership = false)]
        public void RequestCollect(int index, NetworkConnection sender = null)
        {
            if (sender != _connection || Serving == null || Serving.Step != CustomerStep.Paying) return;

            Money.Split(Serving.Cash, _pieces);
            if (index >= 0 && index < _pieces.Count && !_collected.Contains(index))
            {
                _collected.Add(index);
            }
        }

        [ServerRpc(RequireOwnership = false)]
        public void ClearRefusal(NetworkConnection sender = null)
        {
            if (sender == _connection)
            {
                _refused.Value = false;
            }
        }

        [ServerRpc(RequireOwnership = false)]
        private void RequestUse(NetworkObject player, NetworkConnection sender = null)
        {
            if (_cashier.Value != null || player == null || player.Owner != sender) return;
            if (!building.IsWithinReach(player.transform.position, transform.position)) return;

            _connection = sender;
            _cashier.Value = player;
        }

        [ServerRpc(RequireOwnership = false)]
        private void RequestRelease(NetworkConnection sender = null)
        {
            if (sender == _connection)
            {
                Free();
            }
        }

        // Gives a paying customer this much change, in cents.
        [ServerRpc(RequireOwnership = false)]
        private void RequestPay(Customer customer, int change, NetworkConnection sender = null)
        {
            if (sender != _connection) return;
            if (customer == null || customer != Serving || customer.Step != CustomerStep.Paying) return;
            if (change < 0 || change % Money.Smallest != 0) return;
            // Already settled, and about to leave the counter.
            if (customer.IsSettled) return;
            // All their money has to be in the drawer first.
            Money.Split(customer.Cash, _pieces);
            if (_collected.Count != _pieces.Count) return;

            if (change < customer.Cash - customer.Total)
            {
                _refused.Value = true;
                customer.Complain();
                return;
            }

            // Extra change comes out of the shop's pocket.
            _account.Add(customer.Cash - change + customer.Tips);
            customer.Settle();
        }

        private void ResetSale()
        {
            _collected.Clear();
            _refused.Value = false;
        }

        private void Free()
        {
            _connection = null;
            _cashier.Value = null;
        }

        private void OnRemoteConnectionState(NetworkConnection connection, RemoteConnectionStateArgs args)
        {
            if (args.ConnectionState == RemoteConnectionState.Stopped && connection == _connection)
            {
                Free();
            }
        }

        // Reads the current value: a host is told of a change twice, the second time with stale arguments.
        private void ShowCashier()
        {
            NetworkObject cashier = _cashier.Value;
            if (cashier == null || !cashier.IsOwner)
            {
                LeavePanel();
                return;
            }

            if (_panel != null) return;

            TillPanel panel = cashier.GetComponentInChildren<TillPanel>(true);
            if (panel.TryUse(this))
            {
                _panel = panel;
            }
            else
            {
                RequestRelease();
            }
        }

        private void LeavePanel()
        {
            if (_panel == null) return;

            TillPanel panel = _panel;
            _panel = null;
            panel.Leave();
        }
    }
}
