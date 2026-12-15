using System;
using CatQuarium.Player.Equipment;
using CatQuarium.Player;
using CatQuarium.Shop.Upgrades;
using CatQuarium.Environment.World;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using FishNet.Transporting;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

namespace CatQuarium.Aquatics.Fishing
{
    /// <summary>
    /// One player's fishing. The owner runs the rules and the bobber, so it answers input at once. The host is told of
    /// catches, and passes on what other players need to draw the line.
    /// </summary>
    public class FishingController : NetworkBehaviour
    {
        private const float LowestBobberHeight = -20f;
        private const float DipDepth = 0.15f;
        private const float DipSpeed = 14f;
        private const float MinSwimFade = 0.05f;
        private const float SwimFadeDistance = 6f;
        private const float MinAxisLength = 0.01f;
        private const float SwimProbeHeight = 5f;
        private const float RemoteSmoothTime = 0.1f;

        [SerializeField] private FishingSO config;
        [SerializeField] private FirstPersonController player;
        [SerializeField] private PlayerFishBucket bucket;
        [SerializeField] private PlayerHotbar hotbar;
        [SerializeField] private PlayerUpgrades upgrades;
        [SerializeField] private EquipmentSO rod;
        [SerializeField] private Transform aim;
        [SerializeField] private Transform bobber;
        [SerializeField] private LineRenderer line;
        [SerializeField] private RodBender rodBender;
        [SerializeField] private InputActionReference cast;
        [Tooltip("Leaning the rod while a fish fights: either of these counts.")]
        [SerializeField] private InputActionReference move;
        [SerializeField] private InputActionReference look;
        [Tooltip("Layers the bobber can hit: ground and water.")]
        [SerializeField] private LayerMask castMask;

        // What other players see. A send rate of zero means every network tick.
        private readonly SyncVar<FishingState> _remoteState = new SyncVar<FishingState>(ViewSettings());
        private readonly SyncVar<bool> _remotePulling = new SyncVar<bool>(ViewSettings());
        private readonly SyncVar<Vector2> _remoteFight = new SyncVar<Vector2>(ViewSettings());
        private readonly SyncVar<Vector3> _remoteBobber = new SyncVar<Vector3>(ViewSettings());

        // Owner only.
        private FishingSession _session;
        private Vector3 _bobberPosition;
        private Vector3 _bobberVelocity;
        private Vector3 _flightPosition;
        private Vector3 _landingPoint;
        private bool _reeling;
        private Vector2 _fight;
        private float _swimSideways;
        private (FishingState state, bool pulling, Vector3 bobber, Vector2 fight) _sentView;

        // Other players only: the bobber eases between the positions that arrive.
        private Vector3 _smoothedBobber;
        private Vector3 _smoothedVelocity;

        /// Raised on the owner only.
        public event Action<FishingState> StateChanged;
        /// Raised on the owner only.
        public event Action<bool> PullChanged;
        /// Raised on the owner only.
        public event Action<FishCatch> Caught;
        /// Raised on the owner only.
        public event Action<LossReason> Lost;

        public FishingState State => IsOwner ? _session.State : _remoteState.Value;
        public bool IsFishPulling => IsOwner ? _session.IsFishPulling : _remotePulling.Value;
        /// Known to the owner only.
        public float CastCharge => _session.CastCharge;
        /// Known to the owner only.
        public float Tension => _session.Tension;
        /// Direction the hooked fish pulls, in radians: 0 is right and a quarter turn is up. Known to the owner only.
        public float PullAngle => _session.PullAngle;
        /// Known to the owner only.
        public bool IsFishTired => _session.IsTired;
        /// Whether the rod is in the player's paws.
        public bool CanFish => hotbar.Equipped == rod;

        /// Raised when <see cref="CanFish"/> may have changed.
        public event Action CanFishChanged;

        private void Awake()
        {
            _session = new FishingSession(config, () => Random.value);
            _session.StateChanged += OnStateChanged;
            _session.PullChanged += OnPullChanged;
            _session.Caught += OnCaught;
            _session.Lost += OnLost;
            ShowLine(false);
        }

        private void OnEnable()
        {
            hotbar.Changed += OnEquipmentChanged;
        }

        private void Update()
        {
            if (!IsOwner) return;

            ReadInput();
            Simulate(Time.deltaTime);
        }

        private void LateUpdate()
        {
            FishingState state = State;
            Vector2 fight = Vector2.zero;
            if (state == FishingState.Reeling)
            {
                fight = IsOwner ? _fight : _remoteFight.Value;
            }

            rodBender.Hold(aim, fight, config.HandReach, config.HandTurnDegrees, config.HandSmoothTime,
                Time.deltaTime);
            bool appeared = false;
            bool show = state != FishingState.Idle && state != FishingState.Charging;
            if (show != line.enabled)
            {
                ShowLine(show);
                appeared = show;
            }

            if (!show)
            {
                rodBender.Relax(Time.deltaTime);
                return;
            }

            Vector3 position = IsOwner ? _bobberPosition : SmoothRemoteBobber(appeared);
            if (state == FishingState.Bite || IsFishPulling)
            {
                position.y -= Mathf.PingPong(Time.time * DipSpeed * DipDepth, DipDepth);
            }

            // After the camera has moved, so the line stays attached to the rod. The rod bends to point at the bobber
            // while a fish is on and is straight while the line is slack.
            bobber.position = position;
            if (state == FishingState.Reeling)
            {
                rodBender.Aim(position, config.MaxBendDegrees, Time.deltaTime);
            }
            else
            {
                rodBender.Relax(Time.deltaTime);
            }

            line.SetPosition(0, rodBender.Tip.position);
            line.SetPosition(1, position);
        }

        // A line that has just appeared starts where it is, not where the last one was.
        private Vector3 SmoothRemoteBobber(bool appeared)
        {
            if (appeared)
            {
                _smoothedBobber = _remoteBobber.Value;
                _smoothedVelocity = Vector3.zero;
            }
            else
            {
                _smoothedBobber = Vector3.SmoothDamp(_smoothedBobber, _remoteBobber.Value, ref _smoothedVelocity,
                    RemoteSmoothTime);
            }

            return _smoothedBobber;
        }

        private void OnDisable()
        {
            hotbar.Changed -= OnEquipmentChanged;
            if (IsOwner)
            {
                player.MoveLocked = false;
                player.LookLocked = false;
            }
        }

        public override void OnStartClient()
        {
            if (!IsOwner) return;

            cast.action.Enable();
            TimeManager.OnTick += SendView;
        }

        public override void OnStopClient()
        {
            TimeManager.OnTick -= SendView;
        }

        // Putting the rod away, whatever the reason, brings the line in.
        private void OnEquipmentChanged()
        {
            if (IsOwner && !CanFish)
            {
                _session.Cancel();
            }

            CanFishChanged?.Invoke();
        }

        private void ReadInput()
        {
            if (!player.AcceptsInput || !CanFish)
            {
                if (State == FishingState.Charging)
                {
                    _session.Cancel();
                }

                _reeling = false;
                _fight = Vector2.zero;
                return;
            }

            bool pressed = cast.action.WasPressedThisFrame();
            bool held = cast.action.IsPressed();
            if (State == FishingState.Charging)
            {
                if (!held)
                {
                    Cast();
                }
            }
            else if (pressed)
            {
                if (State == FishingState.Idle && !bucket.IsFull)
                {
                    _session.BeginCharge();
                }
                else if (State == FishingState.Waiting || State == FishingState.Bite)
                {
                    _session.Hook(PlanarDistance(_landingPoint));
                }
            }

            _reeling = held;
            _fight = State == FishingState.Reeling ? ReadFight() : Vector2.zero;
        }

        private void Cast()
        {
            float speed = _session.ReleaseCast();
            _session.BestRarity = (FishRarity)upgrades.Level(UpgradeKind.FishingRod);
            _session.RodLevel = upgrades.Level(UpgradeKind.FishingRod);
            _session.RodSpeed = upgrades.Value(UpgradeKind.FishingRod, 1f);
            _flightPosition = rodBender.Tip.position;
            _bobberVelocity = aim.forward * speed + Vector3.up * config.CastLift;
            _bobberPosition = _flightPosition;
        }

        // Whichever of the two sticks (or keys) is pushed further leans the rod.
        private Vector2 ReadFight()
        {
            Vector2 moved = move.action.ReadValue<Vector2>();
            Vector2 looked = look.action.ReadValue<Vector2>();
            Vector2 chosen = looked.sqrMagnitude > moved.sqrMagnitude ? looked : moved;
            return Vector2.ClampMagnitude(chosen, 1f);
        }

        private void Simulate(float deltaTime)
        {
            if (_session.State == FishingState.Idle) return;

            _session.Tick(deltaTime, _fight, _reeling);
            if (_session.State == FishingState.Casting)
            {
                Fly(deltaTime);
            }
            else
            {
                UpdateLine();
            }
        }

        private void SendView()
        {
            var view = (State, IsFishPulling, _bobberPosition, _fight);
            if (view == _sentView) return;

            _sentView = view;
            ReportView(view.State, view.IsFishPulling, view._bobberPosition, view._fight);
        }

        [ServerRpc]
        private void ReportView(FishingState state, bool pulling, Vector3 bobberPosition, Vector2 fight)
        {
            _remoteState.Value = state;
            _remotePulling.Value = pulling;
            _remoteBobber.Value = bobberPosition;
            _remoteFight.Value = fight;
        }

        private void UpdateLine()
        {
            FishingState state = _session.State;
            if (state != FishingState.Waiting && state != FishingState.Bite && state != FishingState.Reeling) return;

            float maxLength = config.MaxLineLength;
            if ((_bobberPosition - transform.position).sqrMagnitude > maxLength * maxLength)
            {
                _session.Fail(LossReason.TooFar);
                return;
            }

            Vector3 position = _landingPoint;
            if (state == FishingState.Reeling)
            {
                // The line runs from the player to where the bobber landed; the session says how far along it is.
                Vector3 axis = _landingPoint - transform.position;
                axis.y = 0f;
                axis = axis.sqrMagnitude > MinAxisLength * MinAxisLength ? axis.normalized : transform.forward;
                position = transform.position + axis * _session.Distance;
                position.y = _landingPoint.y;
                position += SwimSideways(position, axis);
            }
            else
            {
                _swimSideways = 0f;
            }

            _bobberPosition = position;
        }

        // The hooked fish drags the bobber across the line the way it pulls, slower as it tires, and coasts on between
        // pulls. It stays out of the distance, which the session decides, and fades out as the bobber is landed.
        private Vector3 SwimSideways(Vector3 position, Vector3 axis)
        {
            Vector3 across = Vector3.Cross(Vector3.up, axis);
            float angle = _session.PullAngle;
            Vector3 pull = transform.right * Mathf.Cos(angle) + transform.forward * Mathf.Sin(angle);
            float speed = config.SwimSpeed * Mathf.Lerp(config.TiredSwimFactor, 1f, _session.Stamina);
            if (!_session.IsFishPulling)
            {
                speed *= config.RestSwimFactor;
            }

            float fade = Mathf.Clamp01((_session.Distance - config.CatchDistance) / SwimFadeDistance);
            float step = Vector3.Dot(pull, across) * speed * Time.deltaTime;
            float next = Mathf.Clamp(_swimSideways + step, -config.SwimRadius, config.SwimRadius);
            bool blocked = Mathf.Abs(_swimSideways + step) > config.SwimRadius
                           || !IsOverWater(position + across * (next * fade));
            if (blocked)
            {
                // At the edge of its range, or of the water, the fish turns and pulls the other way.
                if (fade > MinSwimFade && _session.IsFishPulling)
                {
                    _session.TurnAround();
                }
            }
            else
            {
                _swimSideways = next;
            }

            return across * (_swimSideways * fade);
        }

        private float PlanarDistance(Vector3 point)
        {
            Vector3 flat = point - transform.position;
            flat.y = 0f;
            return flat.magnitude;
        }

        private bool IsOverWater(Vector3 point)
        {
            Vector3 from = point + Vector3.up * SwimProbeHeight;
            return Physics.Raycast(from, Vector3.down, out RaycastHit hit, SwimProbeHeight * 2f, castMask)
                   && hit.collider.TryGetComponent(out WaterBody _);
        }

        private void Fly(float deltaTime)
        {
            Vector3 from = _flightPosition;
            Vector3 to = from + _bobberVelocity * deltaTime;
            _bobberVelocity.y -= config.CastGravity * deltaTime;

            if (Physics.Linecast(from, to, out RaycastHit hit, castMask))
            {
                _bobberPosition = hit.point;
                if (hit.collider.TryGetComponent(out WaterBody water))
                {
                    _landingPoint = hit.point;
                    _session.Land(water.Type, PlanarDistance(hit.point));
                }
                else
                {
                    _session.Fail(LossReason.HitGround);
                }

                return;
            }

            _flightPosition = to;
            _bobberPosition = to;
            if (to.y < LowestBobberHeight)
            {
                _session.Fail(LossReason.HitGround);
            }
        }

        private void OnStateChanged(FishingState state)
        {
            // The sticks aim the rod while a fish fights, so they must not also walk or turn the cat.
            bool fighting = state == FishingState.Reeling;
            player.MoveLocked = fighting;
            player.LookLocked = fighting;
            StateChanged?.Invoke(state);
        }

        private void OnPullChanged(bool pulling)
        {
            PullChanged?.Invoke(pulling);
        }

        private void OnCaught(FishCatch fishCatch)
        {
            StoreCatch(FishRecord.From(fishCatch, config));
            Caught?.Invoke(fishCatch);
        }

        private void OnLost(LossReason reason)
        {
            Lost?.Invoke(reason);
        }

        // The host owns the bucket, as it keeps the fish for a player who reconnects.
        [ServerRpc]
        private void StoreCatch(FishRecord record)
        {
            FishCatch fishCatch = record.ToCatch(config);
            bucket.Record(fishCatch);
            bucket.TryAdd(fishCatch);
        }

        private static SyncTypeSettings ViewSettings()
        {
            return new SyncTypeSettings(WritePermission.ServerOnly, ReadPermission.ExcludeOwner, 0f, Channel.Reliable);
        }

        private void ShowLine(bool show)
        {
            bobber.gameObject.SetActive(show);
            line.enabled = show;
        }
    }
}
