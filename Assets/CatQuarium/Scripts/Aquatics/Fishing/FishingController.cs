using System;
using CatQuarium.Player.Equipment;
using CatQuarium.Player;
using CatQuarium.Shop.Upgrades;
using CatQuarium.Environment.World;
using FishNet.Connection;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

namespace CatQuarium.Aquatics.Fishing
{
    /// <summary>
    /// One player's fishing. The owner sends input, the host runs the rules and the bobber, and every machine draws
    /// the result.
    /// </summary>
    public class FishingController : NetworkBehaviour
    {
        private const float LowestBobberHeight = -20f;
        private const float DipDepth = 0.15f;
        private const float DipSpeed = 14f;
        private const float MaxReelTravel = 0.7f;
        private const float MaxCastOriginDistance = 4f;

        [SerializeField] private FishingSO config;
        [SerializeField] private FirstPersonController player;
        [SerializeField] private PlayerFishBucket bucket;
        [SerializeField] private PlayerHotbar hotbar;
        [SerializeField] private PlayerUpgrades upgrades;
        [SerializeField] private EquipmentSO rod;
        [SerializeField] private Transform aim;
        [SerializeField] private Transform rodTip;
        [SerializeField] private Transform bobber;
        [SerializeField] private LineRenderer line;
        [SerializeField] private InputActionReference cast;
        [Tooltip("Layers the bobber can hit: ground and water.")]
        [SerializeField] private LayerMask castMask;

        // A send rate of zero means every network tick, which the bars and bobber need to look smooth.
        private readonly SyncVar<FishingState> _state = new SyncVar<FishingState>(new SyncTypeSettings(0f));
        private readonly SyncVar<bool> _pulling = new SyncVar<bool>(new SyncTypeSettings(0f));
        private readonly SyncVar<float> _charge = new SyncVar<float>(new SyncTypeSettings(0f));
        private readonly SyncVar<float> _tension = new SyncVar<float>(new SyncTypeSettings(0f));
        private readonly SyncVar<float> _progress = new SyncVar<float>(new SyncTypeSettings(0f));
        private readonly SyncVar<Vector3> _bobberPosition = new SyncVar<Vector3>(new SyncTypeSettings(0f));

        // Host only.
        private FishingSession _session;
        private Vector3 _bobberVelocity;
        private Vector3 _flightPosition;
        private Vector3 _landingPoint;
        private bool _reeling;

        // Owner only.
        private bool _chargeRequested;
        private bool _sentReeling;

        private FishingState _shownState;
        private bool _shownPulling;

        public event Action<FishingState> StateChanged;
        public event Action<bool> PullChanged;
        /// Raised on the owner only.
        public event Action<FishCatch> Caught;
        /// Raised on the owner only.
        public event Action<LossReason> Lost;

        public FishingState State => _state.Value;
        public bool IsFishPulling => _pulling.Value;
        public float CastCharge => _charge.Value;
        public float Tension => _tension.Value;
        public float Progress => _progress.Value;
        /// Whether the rod is in the player's paws.
        public bool CanFish => hotbar.Equipped == rod;

        /// Raised when <see cref="CanFish"/> may have changed.
        public event Action CanFishChanged;

        private void Awake()
        {
            _state.OnChange += OnStateSynced;
            _pulling.OnChange += OnPullingSynced;
            ShowLine(false);
        }

        private void OnEnable()
        {
            hotbar.Changed += OnEquipmentChanged;
        }

        private void Update()
        {
            if (IsOwner)
            {
                SendInput();
            }

            if (IsServerStarted)
            {
                Simulate(Time.deltaTime);
            }
        }

        private void LateUpdate()
        {
            if (!line.enabled) return;

            Vector3 position = _bobberPosition.Value;
            if (State == FishingState.Bite || IsFishPulling)
            {
                position.y -= Mathf.PingPong(Time.time * DipSpeed * DipDepth, DipDepth);
            }

            // After the camera has moved, so the line stays attached to the rod.
            bobber.position = position;
            line.SetPosition(0, rodTip.position);
            line.SetPosition(1, position);
        }

        private void OnDisable()
        {
            hotbar.Changed -= OnEquipmentChanged;
        }

        public override void OnStartServer()
        {
            _session = new FishingSession(config, () => Random.value);
            _session.Caught += OnSessionCaught;
            _session.Lost += OnSessionLost;
        }

        public override void OnStopServer()
        {
            _session.Caught -= OnSessionCaught;
            _session.Lost -= OnSessionLost;
        }

        public override void OnStartClient()
        {
            if (IsOwner)
            {
                cast.action.Enable();
            }
        }

        // Putting the rod away, whatever the reason, brings the line in.
        private void OnEquipmentChanged()
        {
            if (IsOwner && !CanFish && State != FishingState.Idle)
            {
                _chargeRequested = false;
                RequestCancel();
            }

            CanFishChanged?.Invoke();
        }

        private void SendInput()
        {
            if (!player.AcceptsInput || !CanFish)
            {
                if (_chargeRequested)
                {
                    _chargeRequested = false;
                    RequestCancel();
                }

                SendReeling(false);
                return;
            }

            bool pressed = cast.action.WasPressedThisFrame();
            bool held = cast.action.IsPressed();

            // Charging is tracked locally: a quick click can end before the host's state arrives.
            if (_chargeRequested)
            {
                if (!held)
                {
                    _chargeRequested = false;
                    RequestCast(rodTip.position, aim.forward);
                }
            }
            else if (pressed)
            {
                if (State == FishingState.Idle && !bucket.IsFull)
                {
                    _chargeRequested = true;
                    RequestCharge();
                }
                else if (State == FishingState.Waiting || State == FishingState.Bite)
                {
                    RequestStrike();
                }
            }

            SendReeling(held);
        }

        private void SendReeling(bool reeling)
        {
            if (reeling == _sentReeling) return;

            _sentReeling = reeling;
            RequestReeling(reeling);
        }

        [ServerRpc]
        private void RequestCharge()
        {
            if (bucket.IsFull || !CanFish) return;

            _session.BeginCharge();
            Publish();
        }

        [ServerRpc]
        private void RequestCancel()
        {
            _session.Cancel();
            Publish();
        }

        [ServerRpc]
        private void RequestCast(Vector3 origin, Vector3 direction)
        {
            if (_session.State != FishingState.Charging) return;

            // The origin comes from the client, so keep it near that client's cat.
            origin = transform.position + Vector3.ClampMagnitude(origin - transform.position, MaxCastOriginDistance);
            float speed = _session.ReleaseCast();
            _session.BestRarity = (FishRarity)upgrades.Level(UpgradeKind.FishingRod);
            _session.RodSpeed = upgrades.Value(UpgradeKind.FishingRod, 1f);
            _flightPosition = origin;
            _bobberVelocity = direction.normalized * speed + Vector3.up * config.CastLift;
            _bobberPosition.Value = origin;
            Publish();
        }

        [ServerRpc]
        private void RequestStrike()
        {
            _session.Hook();
            Publish();
        }

        [ServerRpc]
        private void RequestReeling(bool reeling)
        {
            _reeling = reeling;
        }

        private void Simulate(float deltaTime)
        {
            if (_session.State == FishingState.Idle) return;

            _session.Tick(deltaTime, _reeling);
            if (_session.State == FishingState.Casting)
            {
                Fly(deltaTime);
            }
            else
            {
                UpdateLine();
            }

            Publish();
        }

        private void Publish()
        {
            _state.Value = _session.State;
            _pulling.Value = _session.IsFishPulling;
            _charge.Value = _session.CastCharge;
            _tension.Value = _session.Tension;
            _progress.Value = _session.Progress;
        }

        private void UpdateLine()
        {
            FishingState state = _session.State;
            if (state != FishingState.Waiting && state != FishingState.Bite && state != FishingState.Reeling) return;

            float maxLength = config.MaxLineLength;
            if ((_bobberPosition.Value - transform.position).sqrMagnitude > maxLength * maxLength)
            {
                _session.Fail(LossReason.TooFar);
                return;
            }

            Vector3 position = _landingPoint;
            if (state == FishingState.Reeling)
            {
                Vector3 toPlayer = transform.position - _landingPoint;
                toPlayer.y = 0f;
                position += toPlayer * (_session.Progress * MaxReelTravel);
            }

            _bobberPosition.Value = position;
        }

        private void Fly(float deltaTime)
        {
            Vector3 from = _flightPosition;
            Vector3 to = from + _bobberVelocity * deltaTime;
            _bobberVelocity.y -= config.CastGravity * deltaTime;

            if (Physics.Linecast(from, to, out RaycastHit hit, castMask))
            {
                _bobberPosition.Value = hit.point;
                if (hit.collider.TryGetComponent(out WaterBody water))
                {
                    _landingPoint = hit.point;
                    _session.Land(water.Type);
                }
                else
                {
                    _session.Fail(LossReason.HitGround);
                }

                return;
            }

            _flightPosition = to;
            _bobberPosition.Value = to;
            if (to.y < LowestBobberHeight)
            {
                _session.Fail(LossReason.HitGround);
            }
        }

        private void OnSessionCaught(FishCatch fishCatch)
        {
            if (bucket.TryAdd(fishCatch))
            {
                ReportCatch(Owner, FishRecord.From(fishCatch, config));
            }
        }

        private void OnSessionLost(LossReason reason)
        {
            ReportLoss(Owner, reason);
        }

        [TargetRpc]
        private void ReportCatch(NetworkConnection owner, FishRecord record)
        {
            Caught?.Invoke(record.ToCatch(config));
        }

        [TargetRpc]
        private void ReportLoss(NetworkConnection owner, LossReason reason)
        {
            Lost?.Invoke(reason);
        }

        // The host is told of each change twice, the second time possibly with an outdated value, so these read the
        // current value rather than the one passed in.
        private void OnStateSynced(FishingState previous, FishingState next, bool asServer)
        {
            FishingState current = _state.Value;
            if (current == _shownState) return;

            _shownState = current;
            ShowLine(current != FishingState.Idle && current != FishingState.Charging);
            StateChanged?.Invoke(current);
        }

        private void OnPullingSynced(bool previous, bool next, bool asServer)
        {
            bool current = _pulling.Value;
            if (current == _shownPulling) return;

            _shownPulling = current;
            PullChanged?.Invoke(current);
        }

        private void ShowLine(bool show)
        {
            bobber.gameObject.SetActive(show);
            line.enabled = show;
        }
    }
}
