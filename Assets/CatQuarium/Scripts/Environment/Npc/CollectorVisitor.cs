using CatQuarium.Aquatics.Fishing;
using CatQuarium.Player.Interaction;
using CatQuarium.Shop.Building;
using CatQuarium.Shop.Customers;
using FishNet.Connection;
using FishNet.Object;
using UnityEngine;
using UnityEngine.AI;

namespace CatQuarium.Environment.Npc
{
    /// <summary>
    /// The fish collector, arriving like a customer: they walk into the shop, wait for someone to talk to them, then go.
    /// The host moves them (the agent is off elsewhere); the request itself lives in <see cref="FishRequestLedger"/>.
    /// </summary>
    public class CollectorVisitor : NetworkBehaviour, IInteractable
    {
        private const float SampleDistance = 3f;
        private const float Arrived = 0.6f;
        private const float WaitFrom = 0.6f;

        [SerializeField] private NavMeshAgent agent;
        [SerializeField] private BuildCatalogSO catalog;

        private FishRequestLedger _ledger;
        private CustomerSpawner _spawner;
        private BuildArea _shop;
        private float _waited;
        private bool _leaving;
        private string _prompt;

        public FishRequestSO Config => Ledger.Config;
        public FishSO Species => Ledger.Species;
        public int DueDay => Ledger.DueDay;
        public int Today => Ledger.Today;
        public bool CanBeFilled => Ledger.CanBeFilled;
        public int RewardFor(FishCatch fishCatch) => Ledger.RewardFor(fishCatch);

        private FishRequestLedger Ledger => _ledger != null ? _ledger : _ledger = FindAnyObjectByType<FishRequestLedger>();

        public override void OnStartServer()
        {
            _spawner = FindAnyObjectByType<CustomerSpawner>();
            _shop = FindAnyObjectByType<BuildArea>();
            agent.enabled = true;
            agent.speed = 1.8f;
            // The back room is for staff.
            agent.areaMask &= ~(1 << NavMesh.GetAreaFromName("Staff"));
            Ledger.OfferIfDue();
            Go(_shop.PointAt(new Vector2(0.5f, WaitFrom)));
        }

        public string GetPrompt(PlayerInteractor who)
        {
            if (_prompt == null)
            {
                _prompt = Ledger.HasRequest
                    ? $"E: talk to {Config.NpcName} (wants a {Species.DisplayName})"
                    : $"E: talk to {Config.NpcName}";
            }

            return _prompt;
        }

        public void Interact(PlayerInteractor who)
        {
            _prompt = null;
            who.GetComponent<RequestPanel>().Open(this);
        }

        /// Asks the host to give the fish at a position in the sender's bucket to the collector.
        [ServerRpc(RequireOwnership = false)]
        public void RequestHandOver(int bucketIndex, FishRecord expected, NetworkConnection sender = null)
        {
            NetworkObject player = sender?.FirstObject;
            if (player == null || !catalog.IsWithinReach(player.transform.position, transform.position)) return;
            if (!player.TryGetComponent(out PlayerFishBucket bucket)) return;

            if (Ledger.TryFill(bucket, bucketIndex, expected))
            {
                _prompt = null;
                Leave();
            }
        }

        private void Update()
        {
            if (!IsServerInitialized) return;

            if (_leaving)
            {
                if (HasArrived())
                {
                    ServerManager.Despawn(NetworkObject);
                }

                return;
            }

            if (!HasArrived()) return;

            _waited += Time.deltaTime;
            if (_waited >= Config.VisitSeconds || !_spawner.IsOpen)
            {
                Leave();
            }
        }

        private void Leave()
        {
            if (_leaving) return;

            _leaving = true;
            if (!Go(_spawner.RandomPoint()))
            {
                ServerManager.Despawn(NetworkObject);
            }
        }

        private bool Go(Vector3 wanted)
        {
            return NavMesh.SamplePosition(wanted, out NavMeshHit hit, SampleDistance, agent.areaMask)
                && agent.SetDestination(hit.position);
        }

        private bool HasArrived()
        {
            return agent.isOnNavMesh && !agent.pathPending && agent.remainingDistance <= Arrived;
        }

        private void OnValidate()
        {
            if (agent == null || catalog == null)
            {
                Debug.LogError($"{name}: needs its agent and the build catalog.", this);
            }
        }
    }
}
