using CatQuarium.Player.Interaction;
using CatQuarium.Environment.World;
using FishNet.Connection;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using FishNet.Transporting;
using UnityEngine;

namespace CatQuarium.Environment.Vehicles
{
    /// <summary>
    /// A networked bicycle with two seats, after Delivery Mayhem's NetworkMotorbike. Whoever drives owns it and
    /// simulates it; the host does when nobody drives. Others see a kinematic body moved by its NetworkTransform.
    /// The host decides who sits where.
    /// </summary>
    [RequireComponent(typeof(BicycleMotor))]
    public class Bicycle : NetworkBehaviour, IInteractable
    {
        private const int GroundMask = 1 << 0;
        private const int WaterMask = 1 << 4;
        // Past the nose of the bicycle, so the probe's own ground ray misses its body.
        private const float WaterProbeDistance = 1f;
        private const float ZoneProbeDistance = 0.4f;
        private const float ReportInterval = 0.05f;

        [Tooltip("The cat shown on each seat while it is taken.")]
        [SerializeField] private GameObject driverFigure;
        [SerializeField] private GameObject passengerFigure;

        private readonly SyncVar<NetworkObject> _driver = new SyncVar<NetworkObject>();
        private readonly SyncVar<NetworkObject> _passenger = new SyncVar<NetworkObject>();
        private readonly SyncVar<bool> _loaded = new SyncVar<bool>();

        private BicycleMotor _motor;
        private NoRidingZone[] _zones;
        private PlayerRider _driving;
        private PlayerRider _riding;
        private float _nextReport;
        // The driver's last reported motion, carried on when the host takes the bicycle back.
        private Vector3 _linear;
        private Vector3 _angular;
        private bool _handOver;

        public BicycleSO Config => _motor.Config;
        public bool HasDriver => _driver.Value != null;
        public bool IsFull => HasDriver && (_passenger.Value != null || _loaded.Value);
        /// A parcel sits on the passenger seat.
        public bool HasParcel => _loaded.Value;
        /// Where a loaded parcel sits: on the passenger seat.
        public Transform ParcelSeat => passengerFigure.transform;
        public bool IsEmpty => !HasDriver && _passenger.Value == null;
        private bool IsSimulator => IsOwner || (IsServerInitialized && !Owner.IsValid);

        private void Awake()
        {
            _motor = GetComponent<BicycleMotor>();
            _zones = FindObjectsByType<NoRidingZone>();
            _driver.OnChange += (previous, next, asServer) => ShowSeats();
            _passenger.OnChange += (previous, next, asServer) => ShowSeats();
            driverFigure.SetActive(false);
            passengerFigure.SetActive(false);
        }

        private void FixedUpdate()
        {
            if (!IsSpawned) return;

            bool simulate = IsSimulator;
            Rigidbody body = _motor.Body;
            body.isKinematic = !simulate;
            // Interpolation would fight the NetworkTransform on a machine that is only watching.
            body.interpolation = simulate ? RigidbodyInterpolation.Interpolate : RigidbodyInterpolation.None;
            _motor.IsSimulatedLocally = simulate;
            if (!simulate) return;

            if (_handOver)
            {
                _handOver = false;
                body.linearVelocity = _linear;
                body.angularVelocity = _angular;
            }

            float throttle = 0f;
            float steer = 0f;
            float brake = _motor.Config.ParkingBrake;
            bool sprint = false;
            float boost = 1f;
            if (IsOwner && _driving != null)
            {
                _driving.ReadControls(out throttle, out steer, out brake, out sprint);
                boost = _driving.BikeBoost;
            }

            StayAllowed(ref throttle);
            _motor.Simulate(throttle, steer, brake, sprint, Time.fixedDeltaTime, boost);
            Report();
        }

        public override void OnStartServer()
        {
            _linear = Vector3.zero;
            _angular = Vector3.zero;
        }

        public override void OnStartClient()
        {
            ShowSeats();
        }

        public override void OnStopNetwork()
        {
            Seat(ref _driving, null, driverFigure, BikeSeat.Driver);
            Seat(ref _riding, null, passengerFigure, BikeSeat.Passenger);
        }

        public string GetPrompt(PlayerInteractor who)
        {
            if (IsFull || !who.Hands.IsFree) return null;
            return HasDriver ? "{Interact}: ride on the back" : "{Interact}: ride bicycle";
        }

        public void Interact(PlayerInteractor who)
        {
            who.Player.GetComponent<PlayerRider>().RequestMount(this);
        }

        /// Seats a player in front if that is free, otherwise behind. Host only.
        [Server]
        public void Mount(NetworkObject rider)
        {
            if (_driver.Value == rider || _passenger.Value == rider) return;

            if (_driver.Value == null)
            {
                _driver.Value = rider;
                Vector3 linear = _motor.Body.linearVelocity;
                Vector3 angular = _motor.Body.angularVelocity;
                NetworkObject.GiveOwnership(rider.Owner);
                TargetHandOver(rider.Owner, linear, angular);
            }
            else if (_passenger.Value == null && !_loaded.Value)
            {
                _passenger.Value = rider;
            }

            ShowSeats();
        }

        /// Takes the passenger seat for a parcel, if nobody is on it. Host only.
        [Server]
        public bool TryLoad()
        {
            if (_loaded.Value || _passenger.Value != null) return false;

            _loaded.Value = true;
            return true;
        }

        /// Frees the passenger seat of a parcel. Host only.
        [Server]
        public void ClearLoad()
        {
            _loaded.Value = false;
        }

        /// Frees a player's seat. The host takes over a bicycle its driver leaves. Host only.
        [Server]
        public void Dismount(NetworkObject rider)
        {
            if (_driver.Value == rider)
            {
                _driver.Value = null;
                // A host who was driving already has the motion on the body.
                _handOver = !IsOwner;
                NetworkObject.RemoveOwnership();
            }
            else if (_passenger.Value == rider)
            {
                _passenger.Value = null;
            }

            ShowSeats();
        }

        // Reads the current values: a host is told of a change twice, the second time with stale arguments.
        private void ShowSeats()
        {
            Seat(ref _driving, _driver.Value, driverFigure, BikeSeat.Driver);
            Seat(ref _riding, _passenger.Value, passengerFigure, BikeSeat.Passenger);
        }

        private void Seat(ref PlayerRider seated, NetworkObject next, GameObject figure, BikeSeat seat)
        {
            PlayerRider rider = next != null ? next.GetComponent<PlayerRider>() : null;
            if (rider == seated) return;

            if (seated != null)
            {
                seated.Lose(this);
            }

            seated = rider;
            figure.SetActive(rider != null);
            if (rider != null)
            {
                rider.Gain(this, seat);
            }
        }

        // Physics would happily carry a bicycle through an open door or into a lake, so its motion is stopped there.
        private void StayAllowed(ref float throttle)
        {
            Rigidbody body = _motor.Body;
            Vector3 velocity = body.linearVelocity;
            Vector3 flat = new Vector3(velocity.x, 0f, velocity.z);
            if (flat.sqrMagnitude > 0.01f && IsOffLimits(flat))
            {
                body.linearVelocity = new Vector3(0f, velocity.y, 0f);
            }

            if (throttle != 0f && IsOffLimits(transform.forward * Mathf.Sign(throttle)))
            {
                throttle = 0f;
            }
        }

        private bool IsOffLimits(Vector3 direction)
        {
            direction.y = 0f;
            direction.Normalize();
            Vector3 position = transform.position;
            Vector3 near = position + direction * ZoneProbeDistance;
            foreach (NoRidingZone zone in _zones)
            {
                if (zone.Blocks(position, near)) return true;
            }

            float ahead = WaterProbe.Depth(position + direction * WaterProbeDistance, GroundMask, WaterMask);
            return ahead > _motor.Config.MaxWadeDepth
                && ahead > WaterProbe.Depth(position - direction * WaterProbeDistance, GroundMask, WaterMask);
        }

        // A kinematic body has no velocity, so the driver sends its own, and the steering for others to see.
        private void Report()
        {
            if (Time.time < _nextReport) return;

            _nextReport = Time.time + ReportInterval;
            if (IsServerInitialized)
            {
                _linear = _motor.Body.linearVelocity;
                _angular = _motor.Body.angularVelocity;
                ObserversSteer(_motor.SteerAngle);
            }
            else
            {
                ServerReport(_motor.Body.linearVelocity, _motor.Body.angularVelocity, _motor.SteerAngle);
            }
        }

        [ServerRpc]
        private void ServerReport(Vector3 linear, Vector3 angular, float steer, Channel channel = Channel.Unreliable)
        {
            _linear = linear;
            _angular = angular;
            _motor.SetRemoteSteer(steer);
            ObserversSteer(steer);
        }

        [ObserversRpc(ExcludeOwner = true, BufferLast = true)]
        private void ObserversSteer(float steer, Channel channel = Channel.Unreliable)
        {
            if (!IsSimulator)
            {
                _motor.SetRemoteSteer(steer);
            }
        }

        [TargetRpc]
        private void TargetHandOver(NetworkConnection driver, Vector3 linear, Vector3 angular)
        {
            _linear = linear;
            _angular = angular;
            _handOver = true;
        }
    }
}
