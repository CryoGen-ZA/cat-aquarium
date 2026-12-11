using FishNet.Object;
using UnityEngine;
using UnityEngine.AI;

namespace CatQuarium.Environment.Npc
{
    /// <summary>
    /// A cat that walks to a spot in the town, pauses, and picks another. It never goes into the shop.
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
        [Tooltip("The middle of where it wanders.")]
        [SerializeField] private Transform wanderCentre;
        [SerializeField] private NavMeshAgent agent;

        private NavMeshPath _path;
        private bool _walking;
        private float _pause;
        private float _stuckTime;
        private int _footAreas;

        private void Awake()
        {
            _path = new NavMeshPath();
        }

        private void Update()
        {
            if (!IsServerInitialized || !agent.isOnNavMesh) return;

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
            _walking = false;
            // So they do not all set off together.
            _pause = Random.Range(0f, config.PauseSeconds.y);
        }

        public override void OnStopServer()
        {
            agent.enabled = false;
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
            Vector3 wanted = PointInCircle(wanderCentre.position,
                config.WanderRadius, Random.value, Random.value);
            if (!NavMesh.SamplePosition(wanted, out NavMeshHit hit, SampleDistance, _footAreas)) return false;
            if (!agent.CalculatePath(hit.position, _path) || _path.status != NavMeshPathStatus.PathComplete) return false;

            _stuckTime = 0f;
            return agent.SetPath(_path);
        }
    }
}
