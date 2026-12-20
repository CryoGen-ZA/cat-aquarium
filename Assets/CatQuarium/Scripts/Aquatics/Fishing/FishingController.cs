using System;
using System.Collections.Generic;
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

        // One nearby school per angler. A patch belongs to the water and anybody can fish it.
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly List<FishingController> Anglers = new List<FishingController>();
        private readonly SyncVar<FishingHotspot> _spot = new SyncVar<FishingHotspot>();
        private RippleView _ripples;
        private float _nextSearch;
        private float _expires;
        private int _remaining;
        private FishingController _hitSource;
        private Vector3 _hitPosition;

        internal HotspotHit Hit => _session.Hit;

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
            _spot.OnChange += OnSpotChanged;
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
            if (IsServerInitialized && Time.time >= _nextSearch)
            {
                RefreshSpot();
            }

            if (_spot.Value.Water != 0)
            {
                _ripples?.Animate(config.HotspotRadius);
            }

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

        /// Registers this rod for shared hotspot placement and cast scoring.
        public override void OnStartNetwork()
        {
            Anglers.Add(this);
        }

        /// Stops other rods from considering this player's patch.
        public override void OnStopNetwork()
        {
            Anglers.Remove(this);
        }

        public override void OnStartClient()
        {
            ShowSpot(_spot.Value);
            if (!IsOwner) return;

            cast.action.Enable();
            TimeManager.OnTick += SendView;
        }

        public override void OnStopClient()
        {
            TimeManager.OnTick -= SendView;
            _ripples?.Dispose();
            _ripples = null;
        }

        private void OnSpotChanged(FishingHotspot previous, FishingHotspot next, bool asServer)
        {
            if (!asServer)
            {
                ShowSpot(next);
            }
        }

        private void ShowSpot(FishingHotspot spot)
        {
            if (spot.Water != 0)
            {
                _ripples ??= new RippleView(line.sharedMaterial);
            }

            _ripples?.Show(spot, config.HotspotRadius);
        }

        // Probe in front of the angler occasionally, never scanning the entire reserve.
        private void RefreshSpot()
        {
            _nextSearch = Time.time + config.HotspotSearchSeconds;
            if (_spot.Value.Water != 0)
            {
                float range = config.MaxLineLength;
                if (Time.time < _expires && (_spot.Value.Position - transform.position).sqrMagnitude < range * range)
                {
                    return;
                }

                _spot.Value = default;
                return;
            }

            if (!CanFish) return;

            float radius = config.HotspotRadius;
            float near = config.MinCastDistance + radius;
            float far = Mathf.Min(config.MaxLineLength - radius, near * 1.5f);
            Vector3 direction = Quaternion.AngleAxis(Random.Range(-35f, 35f), Vector3.up) * transform.forward;
            Vector3 centre = transform.position + direction * Random.Range(near, far);
            if (!TryWater(centre, out RaycastHit hit, out WaterBody body)) return;
            foreach (FishingController angler in Anglers)
            {
                FishingHotspot other = angler._spot.Value;
                if (other.Water != 0 && (hit.point - other.Position).sqrMagnitude < 4f * radius * radius) return;
            }

            // Avoid rings straddling the bank, especially on the narrow river.
            for (int i = 0; i < 4; i++)
            {
                Vector3 axis = i < 2 ? Vector3.forward : Vector3.right;
                Vector3 edge = hit.point + axis * (i % 2 == 0 ? radius : -radius);
                if (!TryWater(edge, out _, out WaterBody water) || water.Type != body.Type) return;
            }

            _remaining = config.HotspotCatches;
            _expires = Time.time + config.HotspotSeconds;
            _spot.Value = new FishingHotspot
            {
                Water = body.Type,
                Position = hit.point,
                Golden = Random.value < config.GoldenChance
            };
        }

        private HotspotHit ScoreLanding(WaterType water)
        {
            _hitSource = null;
            foreach (FishingController angler in Anglers)
            {
                FishingHotspot spot = angler._spot.Value;
                HotspotHit hit = spot.Score(_landingPoint, water, config.HotspotRadius);
                if (hit == HotspotHit.None) continue;

                _hitSource = angler;
                _hitPosition = spot.Position;
                return hit;
            }

            return HotspotHit.None;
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
                           || !TryWater(position + across * (next * fade), out _, out _);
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

        private bool TryWater(Vector3 point, out RaycastHit hit, out WaterBody water)
        {
            water = null;
            Vector3 from = point + Vector3.up * SwimProbeHeight;
            return Physics.Raycast(from, Vector3.down, out hit, SwimProbeHeight * 2f, castMask)
                   && hit.collider.TryGetComponent(out water);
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
                    _session.Land(water.Type, PlanarDistance(hit.point), ScoreLanding(water.Type));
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
            StoreCatch(FishRecord.From(fishCatch, config), _hitSource != null ? _hitSource : null, _hitPosition);
            Caught?.Invoke(fishCatch);
        }

        private void OnLost(LossReason reason)
        {
            Lost?.Invoke(reason);
        }

        // The host owns the bucket, as it keeps the fish for a player who reconnects.
        [ServerRpc]
        private void StoreCatch(FishRecord record, FishingController source, Vector3 spotPosition)
        {
            FishCatch fishCatch = record.ToCatch(config);
            bucket.Record(fishCatch);
            if (!bucket.TryAdd(fishCatch) || source == null) return;

            // A long fight can outlast the patch. Never deplete its replacement.
            FishingHotspot spot = source._spot.Value;
            if (spot.Water != fishCatch.Species.Water || spot.Position != spotPosition) return;
            if (--source._remaining <= 0)
            {
                source._spot.Value = default;
                source._nextSearch = Time.time + config.HotspotSearchSeconds;
            }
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
