using System;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;

namespace CatQuarium.Environment.Day
{
    /// <summary>
    /// The shared clock. The host runs it; every machine announces what it reaches on its own event bus.
    /// </summary>
    public class DayCycle : NetworkBehaviour
    {
        [SerializeField] private DaySO config;
        [SerializeField] private DayLighting lighting;

        private readonly SyncVar<int> _day = new SyncVar<int>();
        private readonly SyncVar<float> _elapsed = new SyncVar<float>();

        private DayTimeline _timeline;

        /// Raised on the host as a day is ended, while the clock still shows it.
        public event Action Ending;

        /// The day number, starting at 1, or 0 until the time is known.
        public int Day => _timeline.Day;

        public DayPhase Phase => _timeline.Phase;
        public DaySO Config => config;

        /// Seconds from the start of morning until the clock stops.
        public float Length => _timeline.Length;

        /// Whether the clock has reached night. Right as soon as the clock is set, unlike <see cref="Phase"/>.
        public bool IsNight => _timeline.PhaseAt(_elapsed.Value) == DayPhase.Night;

        /// Where the time now falls along the day, from 0 to 1.
        public float Position => _timeline.PositionAt(_elapsed.Value);

        /// The day number and seconds into it that every machine is shown.
        public (int day, float elapsed) Clock => (_day.Value, _elapsed.Value);

        private void Awake()
        {
            _timeline = config.CreateTimeline();
        }

        private void Update()
        {
            if (!IsSpawned || _day.Value == 0) return;

            float elapsed = _elapsed.Value;
            _timeline.Observe(_day.Value, elapsed);
            lighting.Apply(_timeline.ProgressAt(elapsed));

            // Advanced after observing, so the first moment of a day is announced too.
            if (IsServerStarted && elapsed < _timeline.Length)
            {
                _elapsed.Value = Mathf.Min(elapsed + Time.deltaTime, _timeline.Length);
            }
        }

        public override void OnStartServer()
        {
            _day.Value = 1;
            _elapsed.Value = 0f;
        }

        public override void OnStopNetwork()
        {
            _timeline.Reset();
            lighting.Apply(0f);
        }

        /// Sets the clock to a saved time. Host only.
        [Server]
        public void Restore(int day, float elapsed)
        {
            _day.Value = Mathf.Max(1, day);
            _elapsed.Value = Mathf.Clamp(elapsed, 0f, _timeline.Length);
        }

        /// Where a point in a part of the day falls along it, from 0 to 1.
        public float PositionOf(DayPhase phase, float at)
        {
            return _timeline.PositionOf(phase, at);
        }

        /// Asks the host to start the next day. Refused unless it is night.
        [ServerRpc(RequireOwnership = false)]
        public void RequestEndDay()
        {
            if (!IsNight) return;

            Ending?.Invoke();
            _elapsed.Value = 0f;
            _day.Value++;
        }
    }
}
