using CatQuarium.Aquatics.Fishing;
using CatQuarium.Core.Dialogue;
using CatQuarium.Environment.Day;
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
    /// Accepting their request sends them off; on the day it is due they come back and wait for the fish until the day
    /// ends. The host moves them (the agent is off elsewhere); the request itself lives in <see cref="FishRequestLedger"/>.
    /// </summary>
    public class CollectorVisitor : NetworkBehaviour, IInteractable, IDialogueHost
    {
        private const float SampleDistance = 3f;
        private const float Arrived = 0.6f;
        private const float WaitFrom = 0.6f;
        private const string AcceptEvent = "Accept";
        private const string HandOverEvent = "HandOver";

        [SerializeField] private NavMeshAgent agent;
        [SerializeField] private BuildCatalogSO catalog;

        private FishRequestLedger _ledger;
        private CustomerSpawner _spawner;
        private BuildArea _shop;
        private DayCycle _clock;
        private bool _returning;
        private float _waited;
        private bool _leaving;
        private string _prompt;
        private DialogueSO _talking;

        public FishRequestSO Config => Ledger.Config;
        public FishSO Species => Ledger.Species;
        public int DueDay => Ledger.DueDay;
        public int Today => Ledger.Today;
        public bool CanBeFilled => Ledger.CanBeFilled;
        public bool Accepted => Ledger.Accepted;

        /// Turns false when what they want changes under the conversation, such as another player accepting.
        public bool CanTalk => this != null && IsSpawned && CurrentDialogue == _talking;

        public int RewardFor(FishCatch fishCatch) => Ledger.RewardFor(fishCatch);

        private DialogueSO CurrentDialogue => !CanBeFilled ? Config.NothingNeeded
            : !Accepted ? Config.Offer
            : Today < DueDay ? Config.Waiting : Config.Due;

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
            // Back for an accepted request on its day: they stay until the day ends.
            _returning = Ledger.Accepted && Ledger.Today >= Ledger.DueDay;
            _clock = FindAnyObjectByType<DayCycle>();
            _clock.Ending += OnDayEnding;
            Go(_shop.PointAt(new Vector2(0.5f, WaitFrom)));
        }

        public override void OnStopServer()
        {
            if (_clock != null)
            {
                _clock.Ending -= OnDayEnding;
            }
        }

        public string GetPrompt(PlayerInteractor who)
        {
            if (_prompt == null)
            {
                _prompt = Ledger.HasRequest
                    ? $"{{Interact}}: talk to {Config.NpcName} (wants a {Species.DisplayName})"
                    : $"{{Interact}}: talk to {Config.NpcName}";
            }

            return _prompt;
        }

        public void Interact(PlayerInteractor who)
        {
            _prompt = null;
            _talking = CurrentDialogue;
            who.GetComponent<DialoguePanel>().Open(_talking, this);
        }

        public string Resolve(string token)
        {
            switch (token)
            {
                case "species": return Species != null ? Species.DisplayName : null;
                case "days": return Config.DeadlineDays == 1 ? "1 day" : $"{Config.DeadlineDays} days";
                // An offer's days count from when it is accepted.
                case "dueDay": return (Accepted ? DueDay : Today + Config.DeadlineDays).ToString();
                case "multiplier": return Config.RewardMultiplier.ToString("0.#");
                default: return null;
            }
        }

        public void OnDialogueEvent(string eventName, PlayerInteractor who)
        {
            switch (eventName)
            {
                case AcceptEvent:
                    RequestAccept();
                    break;
                case HandOverEvent:
                    who.GetComponent<RequestPanel>().Open(this);
                    break;
                default:
                    Debug.LogWarning($"{name}: nothing acts on the dialogue event \"{eventName}\".", this);
                    break;
            }
        }

        /// Asks the host to take the request on for the sender; the collector then leaves until it is due.
        [ServerRpc(RequireOwnership = false)]
        public void RequestAccept(NetworkConnection sender = null)
        {
            NetworkObject player = sender?.FirstObject;
            if (player == null || !catalog.IsWithinReach(player.transform.position, transform.position)) return;

            if (!_leaving && Ledger.Accept())
            {
                _prompt = null;
                Leave();
            }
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

            if (_returning || !HasArrived()) return;

            _waited += Time.deltaTime;
            if (_waited >= Config.VisitSeconds || !_spawner.IsOpen)
            {
                Ledger.DropIfNotAccepted();
                Leave();
            }
        }

        // The night is over: nobody waits into the next day.
        private void OnDayEnding()
        {
            Ledger.DropIfNotAccepted();
            ServerManager.Despawn(NetworkObject);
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
