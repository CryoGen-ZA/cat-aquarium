using System.Collections.Generic;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;

namespace CatQuarium.Shop.Stock
{
    /// <summary>
    /// A delivery truck. The host drives it in, reverses it into the yard, puts the ordered crates on its bed, and
    /// lets it go only once every crate has been taken off. Clients only see it move (a NetworkTransform).
    /// </summary>
    public class DeliveryTruck : NetworkBehaviour
    {
        [SerializeField] private TruckSO config;
        [Tooltip("Where the crates go: one spot each, on the bed, resting on it.")]
        [SerializeField] private Transform[] spots;
        [Tooltip("The part of the bed that counts as 'on the truck', centred here.")]
        [SerializeField] private Transform bed;
        [SerializeField] private Vector3 bedSize = new Vector3(2f, 1.6f, 3.4f);
        [Header("Rear door")]
        [Tooltip("The rear door. It swings open once the truck has parked and shuts again after it is unloaded.")]
        [SerializeField] private Transform door;
        [Tooltip("The hinge, in the truck's local space. The door swings about the vertical line through it.")]
        [SerializeField] private Vector3 doorHinge;
        [SerializeField] private float doorOpenDegrees = 110f;
        [SerializeField, Min(0.1f)] private float doorSeconds = 1.2f;

        private readonly SyncVar<DeliveryStatus> _state = new SyncVar<DeliveryStatus>(DeliveryStatus.Arriving);
        private readonly SyncVar<bool> _doorOpen = new SyncVar<bool>(false);

        private float _doorAngle;
        private Vector3 _doorClosedPosition;
        private Quaternion _doorClosedRotation;
        private bool _doorCaptured;

        private StockDelivery _owner;
        private ProductCatalogSO _products;
        private List<int> _orders;
        private List<TruckRoute.Step> _steps;
        private int _step;
        private bool _crated;
        private float _nextCheck;
        private Vector3 _turn;
        private Vector3 _park;
        private Vector3 _exit;
        private Quaternion _parkFacing;

        public DeliveryStatus State => _state.Value;
        /// The products still to put on the truck (before it has parked).
        public IReadOnlyList<int> Orders => _orders;
        public int SpotCount => spots.Length;

        /// Sets up a truck, before it is spawned. Host only.
        public void Prepare(StockDelivery owner, ProductCatalogSO products, IEnumerable<int> orders,
            Vector3 start, Vector3 turn, Vector3 park, Quaternion parkFacing, Vector3 exit)
        {
            _owner = owner;
            _products = products;
            _orders = new List<int>(orders);
            _turn = turn;
            _park = park;
            _exit = exit;
            _parkFacing = parkFacing;
            _steps = TruckRoute.Arrive(start, turn, park, parkFacing, config.DriveSpeed, config.CreepSpeed);
            transform.SetPositionAndRotation(start, Quaternion.LookRotation(FlatTowards(start, turn)));
        }

        /// Sets up a truck that is already parked, after loading a save: its crates are restored separately.
        public void PrepareParked(StockDelivery owner, ProductCatalogSO products, Vector3 turn, Vector3 park,
            Quaternion parkFacing, Vector3 exit)
        {
            _owner = owner;
            _products = products;
            _orders = new List<int>();
            _turn = turn;
            _park = park;
            _exit = exit;
            _parkFacing = parkFacing;
            _steps = new List<TruckRoute.Step>();
            _crated = true;
            _doorOpen.Value = true;
            _doorAngle = doorOpenDegrees;
            transform.SetPositionAndRotation(park, parkFacing);
        }

        public override void OnStartServer()
        {
            if (_steps == null)
            {
                Debug.LogError($"{name} was spawned without being prepared.", this);
                return;
            }

            SetState(_steps.Count == 0 ? DeliveryStatus.Parked : DeliveryStatus.Arriving);
        }

        private void Awake()
        {
            CaptureDoor();
        }

        private void CaptureDoor()
        {
            if (_doorCaptured || door == null) return;

            _doorClosedPosition = transform.InverseTransformPoint(door.position);
            _doorClosedRotation = Quaternion.Inverse(transform.rotation) * door.rotation;
            _doorCaptured = true;
        }

        // Runs on every machine: the door follows the synced flag, so clients see it swing too.
        private void AnimateDoor()
        {
            if (door == null) return;

            CaptureDoor();
            float target = _doorOpen.Value ? doorOpenDegrees : 0f;
            _doorAngle = Mathf.MoveTowards(_doorAngle, target, doorOpenDegrees / doorSeconds * Time.deltaTime);

            Quaternion swing = Quaternion.AngleAxis(_doorAngle, Vector3.up);
            Vector3 position = doorHinge + swing * (_doorClosedPosition - doorHinge);
            door.SetPositionAndRotation(transform.TransformPoint(position),
                transform.rotation * (swing * _doorClosedRotation));
        }

        private void Update()
        {
            AnimateDoor();

            if (!IsServerStarted || _steps == null) return;

            if (_step < _steps.Count)
            {
                Drive();
                return;
            }

            switch (State)
            {
                case DeliveryStatus.Arriving:
                    SetState(DeliveryStatus.Parked);
                    break;
                case DeliveryStatus.Parked:
                    Unload();
                    break;
                case DeliveryStatus.Leaving:
                    _owner.TruckLeft();
                    ServerManager.Despawn(NetworkObject);
                    _steps = null;
                    break;
            }
        }

        private void Drive()
        {
            TruckRoute.Step step = _steps[_step];
            Vector3 position = transform.position;
            Vector3 toTarget = step.To - position;
            toTarget.y = 0f;
            if (step.Speed > 0f)
            {
                position = Vector3.MoveTowards(position, step.To, step.Speed * Time.deltaTime);
                toTarget = step.To - position;
                toTarget.y = 0f;
            }

            Quaternion facing = step.FaceMotion && toTarget.sqrMagnitude > 0.0001f
                ? Quaternion.LookRotation(toTarget)
                : step.Facing;
            Quaternion rotation = Quaternion.RotateTowards(transform.rotation, facing,
                config.TurnDegreesPerSecond * Time.deltaTime);
            transform.SetPositionAndRotation(position, rotation);

            bool arrived = (position - step.To).sqrMagnitude < 0.0001f;
            bool turned = step.FaceMotion || Quaternion.Angle(rotation, step.Facing) < 0.5f;
            if (arrived && turned)
            {
                _step++;
            }
        }

        // Crates go on once, when it has parked; after that it waits for the bed to be emptied.
        private void Unload()
        {
            if (!_crated)
            {
                _doorOpen.Value = true;
                if (!Mathf.Approximately(_doorAngle, doorOpenDegrees)) return;

                PutCratesOn();
                _crated = true;
                return;
            }

            if (Time.time < _nextCheck) return;

            _nextCheck = Time.time + config.CheckSeconds;
            if (!AnyCrateOnBed())
            {
                // Shut the door first; it only drives off once the door is closed.
                _doorOpen.Value = false;
                if (!Mathf.Approximately(_doorAngle, 0f)) return;

                _steps = TruckRoute.Leave(_turn, _park, _parkFacing, _exit, config.DriveSpeed, config.CreepSpeed);
                _step = 0;
                SetState(DeliveryStatus.Leaving);
            }
            else
            {
                _doorOpen.Value = true;
            }
        }

        private void PutCratesOn()
        {
            for (int i = 0; i < _orders.Count && i < spots.Length; i++)
            {
                NetworkObject crate = Instantiate(_products.CratePrefab, spots[i].position, spots[i].rotation);
                ServerManager.Spawn(crate);
                crate.GetComponent<StockCrate>()
                    .SetContents(new SpotStock(_orders[i], _products.Products[_orders[i]].PerCrate));
            }

            _orders.Clear();
        }

        // A crate someone is carrying across the bed still counts, so the truck cannot leave with a player on it.
        private bool AnyCrateOnBed()
        {
            foreach (StockCrate crate in FindObjectsByType<StockCrate>())
            {
                if (!crate.IsSpawned) continue;

                if (TruckRoute.IsOnBed(bed.InverseTransformPoint(crate.transform.position), bedSize)) return true;
            }

            return false;
        }

        private void SetState(DeliveryStatus state)
        {
            _state.Value = state;
            _owner.ReportStatus(state);
        }

        private static Vector3 FlatTowards(Vector3 from, Vector3 to)
        {
            Vector3 direction = to - from;
            direction.y = 0f;
            return direction.sqrMagnitude > 0.0001f ? direction : Vector3.forward;
        }

        private void OnValidate()
        {
            if (config != null && spots != null && spots.Length < config.Capacity)
            {
                Debug.LogError($"{name}: the truck carries {config.Capacity} crates but has {spots.Length} spots.", this);
            }

            if (bed == null || bedSize.x <= 0f || bedSize.y <= 0f || bedSize.z <= 0f)
            {
                Debug.LogError($"{name}: needs a bed and a positive bed size.", this);
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (bed == null) return;

            Gizmos.matrix = bed.localToWorldMatrix;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(Vector3.zero, bedSize);
        }
    }
}
