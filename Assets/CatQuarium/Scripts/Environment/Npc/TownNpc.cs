using System.Collections.Generic;
using CatQuarium.Shop.Building;
using FishNet.Connection;
using FishNet.Object;
using UnityEngine;
using UnityEngine.AI;

namespace CatQuarium.Environment.Npc
{
    /// <summary>
    /// A cat that walks to a spot in the town, pauses, and picks another. It never goes into the shop.
    /// If it can be talked to, it stops and faces whoever is talking until they are done.
    /// The host moves it; its agent stays off on other machines, which receive its position.
    /// </summary>
    public class TownNpc : NetworkBehaviour
    {
        private const float SampleDistance = 1f;
        private const float ArrivalMargin = 0.1f;
        private const float StuckSpeed = 0.1f;
        private const float StuckSeconds = 3f;
        private const float RetrySeconds = 0.25f;

        [SerializeField] private TownNpcSO config;
        [Tooltip("The middle of where it wanders. Empty for where it was placed.")]
        [SerializeField] private Transform wanderCentre;
        [SerializeField] private NavMeshAgent agent;
        [Tooltip("Set on a cat that can be talked to. Empty on the others.")]
        [SerializeField] private TalkingNpc talker;
        [Tooltip("How far away a player can talk from. Only needed with a talker.")]
        [SerializeField] private BuildCatalogSO catalog;

        private readonly List<NetworkConnection> _talking = new List<NetworkConnection>();

        private NavMeshPath _path;
        private bool _walking;
        private float _pause;
        private float _stuckTime;
        private int _footAreas;
        private Vector3 _centre;

        private void Awake()
        {
            _path = new NavMeshPath();
        }

        private void Update()
        {
            if (!IsServerInitialized || !agent.isOnNavMesh) return;

            if (_talking.Count > 0)
            {
                Attend();
                return;
            }

            if (_walking)
            {
                Walk();
                return;
            }

            _pause -= Time.deltaTime;
            if (_pause > 0f) return;

            _walking = TrySetOff();
            _pause = RetrySeconds;
        }

        public override void OnStartServer()
        {
            agent.enabled = true;
            agent.speed = config.WalkSpeed;
            // The shop is for customers, and its back room for staff.
            agent.areaMask &= ~((1 << NavMesh.GetAreaFromName("Shop")) | (1 << NavMesh.GetAreaFromName("Staff")));
            // They cross roads, but never set out to stand in one.
            _footAreas = agent.areaMask & ~(1 << NavMesh.GetAreaFromName("Road"));
            // Unequal priorities, so two meeting head on do not both give way.
            agent.avoidancePriority = Random.Range(30, 70);
            _centre = wanderCentre != null ? wanderCentre.position : transform.position;
            _walking = false;
            // So they do not all set off together.
            _pause = Random.Range(0f, config.PauseSeconds.y);
        }

        public override void OnStopServer()
        {
            _talking.Clear();
            agent.updateRotation = true;
            agent.enabled = false;
        }

        public override void OnStartClient()
        {
            if (talker == null) return;

            talker.TalkStarted += OnTalkStarted;
            talker.TalkEnded += OnTalkEnded;
        }

        public override void OnStopClient()
        {
            if (talker == null) return;

            talker.TalkStarted -= OnTalkStarted;
            talker.TalkEnded -= OnTalkEnded;
        }

        /// Asks the host to keep the cat standing and facing the sender while they talk.
        [ServerRpc(RequireOwnership = false)]
        public void RequestStop(NetworkConnection sender = null)
        {
            NetworkObject player = sender?.FirstObject;
            if (player == null || talker == null || _talking.Contains(sender)) return;
            if (!catalog.IsWithinReach(player.transform.position, transform.position)) return;

            _talking.Add(sender);
            _walking = false;
            // Attend turns it instead.
            agent.updateRotation = false;
            if (agent.isOnNavMesh)
            {
                agent.ResetPath();
                agent.velocity = Vector3.zero;
            }
        }

        /// Tells the host that the sender is done talking.
        [ServerRpc(RequireOwnership = false)]
        public void RequestCarryOn(NetworkConnection sender = null)
        {
            _talking.Remove(sender);
            CarryOnIfDone();
        }

        /// <summary>
        /// A point on a flat circle, spread evenly over its area.
        /// </summary>
        /// <param name="angle">Fraction of a full turn, from 0 to 1.</param>
        /// <param name="reach">From 0 to 1.</param>
        public static Vector3 PointInCircle(Vector3 centre, float radius, float angle, float reach)
        {
            float radians = angle * Mathf.PI * 2f;
            float distance = radius * Mathf.Sqrt(reach);
            return centre + new Vector3(Mathf.Cos(radians) * distance, 0f, Mathf.Sin(radians) * distance);
        }

        private void OnTalkStarted()
        {
            RequestStop();
        }

        private void OnTalkEnded()
        {
            RequestCarryOn();
        }

        // Turns to whoever has talked longest. Players who left the game never say they are done, so they are dropped.
        private void Attend()
        {
            NetworkObject player = _talking[0].IsActive ? _talking[0].FirstObject : null;
            if (player == null)
            {
                _talking.RemoveAt(0);
                CarryOnIfDone();
                return;
            }

            Vector3 towards = player.transform.position - transform.position;
            towards.y = 0f;
            if (towards.sqrMagnitude < 0.0001f) return;

            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(towards),
                agent.angularSpeed * Time.deltaTime);
        }

        private void CarryOnIfDone()
        {
            if (_talking.Count > 0) return;

            agent.updateRotation = true;
            _pause = config.PauseSeconds.x;
        }

        private void Walk()
        {
            _stuckTime = agent.velocity.sqrMagnitude < StuckSpeed * StuckSpeed ? _stuckTime + Time.deltaTime : 0f;
            bool arrived = !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + ArrivalMargin;
            if (!arrived && _stuckTime < StuckSeconds) return;

            agent.ResetPath();
            _walking = false;
            _pause = Random.Range(config.PauseSeconds.x, config.PauseSeconds.y);
        }

        // Only spots with a whole path count, which rules out roofs and the insides of closed buildings.
        private bool TrySetOff()
        {
            Vector3 wanted = PointInCircle(_centre, config.WanderRadius, Random.value, Random.value);
            if (!NavMesh.SamplePosition(wanted, out NavMeshHit hit, SampleDistance, _footAreas)) return false;
            if (!agent.CalculatePath(hit.position, _path) || _path.status != NavMeshPathStatus.PathComplete) return false;

            _stuckTime = 0f;
            return agent.SetPath(_path);
        }

        protected override void OnValidate()
        {
            base.OnValidate();
            if (config == null || agent == null)
            {
                Debug.LogError($"{name}: needs its config and its agent.", this);
            }

            if (talker != null && catalog == null)
            {
                Debug.LogError($"{name}: a cat that can be talked to needs the build catalog.", this);
            }
        }
    }
}
