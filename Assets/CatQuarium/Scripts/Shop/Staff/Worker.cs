using System;
using System.Collections.Generic;
using CatQuarium.Aquatics.Breeding;
using CatQuarium.Aquatics.Tanks;
using CatQuarium.Environment.Day;
using CatQuarium.Shop.Building;
using CatQuarium.Shop.Cleaning;
using CatQuarium.Shop.Customers;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace CatQuarium.Shop.Staff
{
    /// What the worker is doing, as everyone sees it.
    public enum WorkerActivity : byte
    {
        Walking,
        Idle,
        Mopping,
        CleaningTank,
        Leaving
    }

    /// <summary>
    /// The hired cat. It mops the shop floor and cleans tanks, nearest first, and goes home at night. The host moves
    /// it; its agent stays off on other machines, which receive its position.
    /// </summary>
    public class Worker : NetworkBehaviour
    {
        private const float SampleDistance = 1f;
        private const float ArrivalMargin = 0.15f;
        private const float StuckSpeed = 0.1f;
        private const float StuckSeconds = 4f;
        private const float LookSeconds = 1f;
        // How long something that could not be walked to is left alone.
        private const float RetrySeconds = 30f;
        // Short of a patch, so the mop reaches it.
        private const float MopReach = 0.5f;
        private const float ExtraStandOff = 0.4f;
        private const string StaffAreaName = "Staff";

        /// Something to clean: a tank, or else a patch of dirt.
        private struct Job
        {
            public FishTank Tank;
            public int Dirt;
            public Vector3 Position;
        }

        [SerializeField] private WorkerSO config;
        [SerializeField] private NavMeshAgent agent;

        private readonly SyncVar<string> _name = new SyncVar<string>();
        private readonly SyncVar<WorkerActivity> _activity = new SyncVar<WorkerActivity>();

        private readonly List<Job> _jobs = new List<Job>();
        private readonly Dictionary<object, float> _skipUntil = new Dictionary<object, float>();

        private NavMeshPath _path;
        private DayCycle _cycle;
        private ShopDirt _dirt;
        private BuildArea _shop;
        private Vector3 _home;
        private Job _job;
        private bool _hasJob;
        private bool _walking;
        private bool _leaving;
        private bool _gone;
        private float _timer;
        private float _stuckTime;

        /// Raised after the name or activity changes.
        public event Action Changed;

        public string DisplayName => _name.Value;
        public WorkerActivity Activity => _activity.Value;

        private void Awake()
        {
            _path = new NavMeshPath();
            _name.OnChange += (previous, next, asServer) => Changed?.Invoke();
            _activity.OnChange += (previous, next, asServer) => Changed?.Invoke();
        }

        public override void OnStartServer()
        {
            _cycle = FindAnyObjectByType<DayCycle>();
            _dirt = FindAnyObjectByType<ShopDirt>();
            _shop = FindAnyObjectByType<BuildArea>();
            agent.enabled = true;
            agent.speed = config.WalkSpeed;
            // Unequal priorities, so two meeting head on do not both give way.
            agent.avoidancePriority = Random.Range(20, 60);
            _activity.Value = WorkerActivity.Idle;
            _skipUntil.Clear();
            _hasJob = false;
            _walking = false;
            _leaving = false;
            _gone = false;
            _timer = 0f;
        }

        public override void OnStopServer()
        {
            agent.enabled = false;
        }

        /// Names the worker and says where it came in. Host only.
        [Server]
        public void Begin(string workerName, Vector3 home)
        {
            _name.Value = workerName;
            _home = home;
        }

        /// Sends the worker home, never to return. Host only.
        [Server]
        public void Leave()
        {
            if (_leaving) return;

            _leaving = true;
            _hasJob = false;
            _activity.Value = WorkerActivity.Leaving;
            _walking = SetDestination(_home);
            _gone = !_walking;
        }

        private void Update()
        {
            if (!IsServerInitialized) return;

            if (_gone)
            {
                Despawn();
                return;
            }

            if (!agent.isOnNavMesh) return;

            if (!_leaving && _cycle != null && _cycle.IsNight)
            {
                Leave();
            }

            if (_leaving)
            {
                // Gone on arrival, or where it stands if the way is blocked.
                _gone = Walk() != Progress.Running;
            }
            else if (_hasJob)
            {
                DoJob();
            }
            else if (_walking)
            {
                if (Walk() != Progress.Running)
                {
                    _walking = false;
                    _activity.Value = WorkerActivity.Idle;
                }
            }
            else
            {
                _timer -= Time.deltaTime;
                if (_timer > 0f) return;

                _timer = LookSeconds;
                if (!TryTakeJob() && Random.value < 0.15f)
                {
                    Wander();
                }
            }
        }

        /// The place in a list of positions nearest to one, or -1 if the list is empty.
        public static int NearestTo(Vector3 from, IReadOnlyList<Vector3> positions)
        {
            int nearest = -1;
            float best = float.MaxValue;
            for (int i = 0; i < positions.Count; i++)
            {
                float distance = (positions[i] - from).sqrMagnitude;
                if (distance < best)
                {
                    best = distance;
                    nearest = i;
                }
            }

            return nearest;
        }

        private void DoJob()
        {
            // A player may get there first.
            if (!StillNeedsDoing(_job))
            {
                DropJob();
                return;
            }

            if (_walking)
            {
                Progress walk = Walk();
                if (walk == Progress.Running) return;

                _walking = false;
                if (walk == Progress.Failed)
                {
                    Skip(_job);
                    DropJob();
                    return;
                }

                Face(_job.Position);
                bool tank = _job.Tank != null;
                _timer = tank ? config.CleanTankSeconds : config.MopSeconds;
                _activity.Value = tank ? WorkerActivity.CleaningTank : WorkerActivity.Mopping;
                return;
            }

            _timer -= Time.deltaTime;
            if (_timer > 0f) return;

            if (_job.Tank != null)
            {
                _job.Tank.RestoreDirt(0f);
            }
            else
            {
                _dirt.Remove(_job.Dirt);
            }

            DropJob();
        }

        private bool StillNeedsDoing(Job job)
        {
            if (job.Tank != null) return job.Tank.IsSpawned && job.Tank.Dirt >= config.CleanTankAtDirt;

            // The tank was removed while being walked to.
            if (!ReferenceEquals(job.Tank, null)) return false;

            return _dirt != null && _dirt.TryFind(job.Dirt, out _);
        }

        private void DropJob()
        {
            _hasJob = false;
            _walking = false;
            _timer = 0f;
            agent.ResetPath();
            _activity.Value = WorkerActivity.Idle;
        }

        // Nearest first, passing over any that cannot be walked to.
        private bool TryTakeJob()
        {
            ListJobs();
            List<Vector3> positions = new List<Vector3>(_jobs.Count);
            foreach (Job job in _jobs)
            {
                positions.Add(job.Position);
            }

            while (_jobs.Count > 0)
            {
                int nearest = NearestTo(transform.position, positions);
                Job job = _jobs[nearest];
                if (TryFindStand(job, out Vector3 stand) && SetDestination(stand))
                {
                    _job = job;
                    _hasJob = true;
                    _walking = true;
                    _activity.Value = WorkerActivity.Walking;
                    return true;
                }

                Skip(job);
                _jobs.RemoveAt(nearest);
                positions.RemoveAt(nearest);
            }

            return false;
        }

        private void ListJobs()
        {
            _jobs.Clear();
            for (int i = 0; _dirt != null && i < _dirt.SpotCount; i++)
            {
                DirtSpotData spot = _dirt.GetSpot(i);
                if (!IsSkipped(spot.Id))
                {
                    _jobs.Add(new Job { Dirt = spot.Id, Position = spot.Position });
                }
            }

            foreach (FishTank tank in FindObjectsByType<FishTank>())
            {
                if (tank.IsSpawned && tank.Dirt >= config.CleanTankAtDirt && !IsSkipped(tank))
                {
                    _jobs.Add(new Job { Tank = tank, Position = tank.transform.position });
                }
            }
        }

        private bool TryFindStand(Job job, out Vector3 stand)
        {
            if (job.Tank == null)
            {
                Vector3 back = transform.position - job.Position;
                back.y = 0f;
                Vector3 wanted = job.Position + back.normalized * MopReach;
                if (NavMesh.SamplePosition(wanted, out NavMeshHit hit, SampleDistance, agent.areaMask))
                {
                    stand = hit.position;
                    return true;
                }

                stand = default;
                return false;
            }

            // The breeding tanks are in the back room, off the shop floor. Keeping to the staff area there stops the
            // worker trying to reach one from outside, through the wall.
            bool inBack = job.Tank.TryGetComponent(out BreedingTank _);
            BuildArea bounds = inBack ? null : _shop;
            int areas = inBack ? 1 << NavMesh.GetAreaFromName(StaffAreaName) : agent.areaMask;
            // Further out for a wide tank.
            return ShopWares.TryFindApproach(job.Tank.transform, _shop, bounds, areas, 0f, agent, _path, out stand)
                || ShopWares.TryFindApproach(job.Tank.transform, _shop, bounds, areas, ExtraStandOff, agent, _path,
                    out stand);
        }

        private void Wander()
        {
            if (_shop == null || !SetDestination(_shop.PointAt(new Vector2(Random.value, Random.value)))) return;

            _walking = true;
            _activity.Value = WorkerActivity.Walking;
        }

        private void Skip(Job job)
        {
            _skipUntil[Key(job)] = Time.time + RetrySeconds;
        }

        private bool IsSkipped(object key)
        {
            return _skipUntil.TryGetValue(key, out float until) && Time.time < until;
        }

        private static object Key(Job job)
        {
            return job.Tank != null ? (object)job.Tank : job.Dirt;
        }

        private bool SetDestination(Vector3 wanted)
        {
            _stuckTime = 0f;
            if (!agent.isOnNavMesh) return false;
            if (!NavMesh.SamplePosition(wanted, out NavMeshHit hit, SampleDistance, agent.areaMask)) return false;
            if (!agent.CalculatePath(hit.position, _path) || _path.status != NavMeshPathStatus.PathComplete) return false;

            return agent.SetPath(_path);
        }

        private Progress Walk()
        {
            if (agent.pathPending) return Progress.Running;

            if (agent.remainingDistance <= agent.stoppingDistance + ArrivalMargin)
            {
                agent.ResetPath();
                return Progress.Done;
            }

            _stuckTime = agent.velocity.sqrMagnitude < StuckSpeed * StuckSpeed ? _stuckTime + Time.deltaTime : 0f;
            if (_stuckTime < StuckSeconds) return Progress.Running;

            agent.ResetPath();
            return Progress.Failed;
        }

        private void Face(Vector3 point)
        {
            Vector3 towards = point - transform.position;
            towards.y = 0f;
            if (towards.sqrMagnitude > 0f)
            {
                transform.rotation = Quaternion.LookRotation(towards);
            }
        }
    }
}
