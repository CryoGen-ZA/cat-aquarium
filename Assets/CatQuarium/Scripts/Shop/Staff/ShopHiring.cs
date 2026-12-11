using System;
using CatQuarium.Environment.Day;
using CatQuarium.Shop.Economy;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace CatQuarium.Shop.Staff
{
    /// <summary>
    /// The shop's job listing and hired worker, shared by everyone. The host brings in applicants, sends the worker in
    /// each morning and pays them as the day ends. A scene object beside the business's money.
    /// </summary>
    [RequireComponent(typeof(BusinessAccount))]
    public class ShopHiring : NetworkBehaviour
    {
        private const float SampleDistance = 2f;

        [SerializeField] private WorkerSO config;
        [SerializeField] private NetworkObject workerPrefab;
        [Tooltip("Where the worker appears, and leaves from.")]
        [SerializeField] private Transform[] points;

        private readonly SyncVar<HiringState> _state = new SyncVar<HiringState>();

        private BusinessAccount _account;
        private DayCycle _cycle;
        // Host only.
        private Worker _worker;
        private float _replyIn;

        /// Raised after the listing, applicant or worker changes.
        public event Action Changed;

        public HiringState State => _state.Value;

        /// Seconds until someone replies to the listing. Host only.
        public float ReplyIn => _replyIn;

        /// The worker, while they are about. Host only.
        public Worker Worker => _worker != null && _worker.IsSpawned ? _worker : null;

        /// Cents of wages that will be due when today ends.
        public int WageDueToday => Connect() ? State.WageDue(_cycle.Day) : 0;

        /// Whether the worker's first day has come.
        public bool HasStarted => Connect() && State.HasStarted(_cycle.Day);

        /// Whether it is the part of the day the worker is in.
        public bool IsWorkingHours => Connect() && !_cycle.IsNight;

        private void Awake()
        {
            _account = GetComponent<BusinessAccount>();
            _state.OnChange += (previous, next, asServer) => Changed?.Invoke();
        }

        public override void OnStartServer()
        {
            _state.Value = default;
            _worker = null;
            _replyIn = 0f;
        }

        public override void OnStopNetwork()
        {
            if (_cycle != null)
            {
                _cycle.Ending -= PayWage;
                _cycle = null;
            }
        }

        private void Update()
        {
            if (!IsServerStarted || !Connect()) return;

            if (State.Stage == HiringStage.Listed)
            {
                // Counted apart from the day's clock, which stops at night until someone ends the day.
                _replyIn -= Time.deltaTime;
                if (_replyIn <= 0f)
                {
                    SendApplicant();
                }
            }
            else if (State.HasStarted(_cycle.Day) && !_cycle.IsNight && Worker == null)
            {
                SpawnWorker();
            }
        }

        /// Asks the host to put up a job listing.
        [ServerRpc(RequireOwnership = false)]
        public void RequestPost()
        {
            HiringState state = State;
            if (!state.Post()) return;

            WaitForReply();
            _state.Value = state;
        }

        /// Asks the host to take the listing down.
        [ServerRpc(RequireOwnership = false)]
        public void RequestWithdraw()
        {
            HiringState state = State;
            if (state.Withdraw())
            {
                _state.Value = state;
            }
        }

        /// Asks the host to hire an applicant.
        [ServerRpc(RequireOwnership = false)]
        public void RequestAccept(int number)
        {
            HiringState state = State;
            if (Connect() && state.Accept(number, _cycle.Day))
            {
                _state.Value = state;
            }
        }

        /// Asks the host to turn an applicant down.
        [ServerRpc(RequireOwnership = false)]
        public void RequestDecline(int number)
        {
            HiringState state = State;
            if (!state.Decline(number)) return;

            WaitForReply();
            _state.Value = state;
        }

        /// Asks the host to let the worker go. A day already started is paid for.
        [ServerRpc(RequireOwnership = false)]
        public void RequestDismiss()
        {
            HiringState state = State;
            int owed = WageDueToday;
            if (!state.Dismiss()) return;

            _state.Value = state;
            if (owed > 0)
            {
                _account.Add(-owed);
            }

            if (Worker != null)
            {
                _worker.Leave();
                _worker = null;
            }
        }

        /// Has someone reply now, putting up a listing first if there is none. Host only.
        [Server]
        public void SendApplicant()
        {
            HiringState state = State;
            state.Post();
            string applicant = config.Names[Random.Range(0, config.Names.Length)];
            string message = config.Messages[Random.Range(0, config.Messages.Length)];
            // In whole Fins.
            int wage = Money.FromFins(Random.Range(config.WageFins.x, config.WageFins.y + 1));
            if (state.Apply(applicant, message, wage))
            {
                _state.Value = state;
            }
        }

        /// Starts the worker today instead of tomorrow, hiring whoever has applied. Host only.
        [Server]
        public bool StartShift()
        {
            if (!Connect()) return false;

            HiringState state = State;
            state.Accept(state.Number, _cycle.Day);
            if (state.Stage != HiringStage.Hired) return false;

            state.StartDay = _cycle.Day;
            _state.Value = state;
            return true;
        }

        /// Puts back a saved search or worker. Call after the clock has been restored. Host only.
        [Server]
        public void Restore(HiringState state, float replyIn)
        {
            _replyIn = replyIn;
            _state.Value = state;
        }

        private void WaitForReply()
        {
            _replyIn = Random.Range(config.ReplySeconds.x, config.ReplySeconds.y);
        }

        private void SpawnWorker()
        {
            Vector3 wanted = points[Random.Range(0, points.Length)].position;
            if (!NavMesh.SamplePosition(wanted, out NavMeshHit hit, SampleDistance, NavMesh.AllAreas)) return;

            NetworkObject spawned = Instantiate(workerPrefab, hit.position, Quaternion.identity);
            ServerManager.Spawn(spawned);
            _worker = spawned.GetComponent<Worker>();
            _worker.Begin(State.Name, hit.position);
        }

        // The clock is another scene object, which may appear after this one.
        private bool Connect()
        {
            if (_cycle != null) return true;

            _cycle = FindAnyObjectByType<DayCycle>();
            if (_cycle == null) return false;

            _cycle.Ending += PayWage;
            return true;
        }

        // Raised by the clock on the host only.
        private void PayWage()
        {
            int owed = State.WageDue(_cycle.Day);
            if (owed > 0)
            {
                _account.Add(-owed);
            }
        }

        private void OnValidate()
        {
            if (workerPrefab != null && workerPrefab.GetComponent<Worker>() == null)
            {
                Debug.LogError($"{name}: the worker prefab needs a Worker.", this);
            }
        }
    }
}
