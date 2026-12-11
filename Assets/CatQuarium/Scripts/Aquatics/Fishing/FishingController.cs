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
        private const float SwimFadeDistance = 6f;
        private const float MinAxisLength = 0.01f;
        private const float MaxCastOriginDistance = 4f;
        private const float SwimProbeHeight = 5f;
        private const float FightResendDistance = 0.05f;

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

        // A send rate of zero means every network tick, which the bars and bobber need to look smooth.
        private readonly SyncVar<FishingState> _state = new SyncVar<FishingState>(new SyncTypeSettings(0f));
        private readonly SyncVar<bool> _pulling = new SyncVar<bool>(new SyncTypeSettings(0f));
        private readonly SyncVar<float> _charge = new SyncVar<float>(new SyncTypeSettings(0f));
        private readonly SyncVar<float> _tension = new SyncVar<float>(new SyncTypeSettings(0f));
        private readonly SyncVar<float> _pullAngle = new SyncVar<float>(new SyncTypeSettings(0f));
        private readonly SyncVar<bool> _tired = new SyncVar<bool>(new SyncTypeSettings(0f));
        private readonly SyncVar<Vector2> _fightSynced = new SyncVar<Vector2>(new SyncTypeSettings(0f));
        private readonly SyncVar<Vector3> _bobberPosition = new SyncVar<Vector3>(new SyncTypeSettings(0f));

        // Host only.
        private FishingSession _session;
        private Vector3 _bobberVelocity;
        private Vector3 _flightPosition;
        private Vector3 _landingPoint;
        private bool _reeling;
        private Vector2 _fight;
        private float _swimSideways;

        // Owner only.
        private bool _chargeRequested;
        private bool _sentReeling;
        private Vector2 _sentFight;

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
        /// Direction the hooked fish pulls, in radians: 0 is right and a quarter turn is up.
        public float PullAngle => _pullAngle.Value;
        public bool IsFishTired => _tired.Value;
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
            // The owner reads its own input at once; everyone else sees it as the host received it.
            Vector2 fight = Vector2.zero;
            if (State == FishingState.Reeling)
            {
                fight = IsOwner ? _sentFight : _fightSynced.Value;
            }

            rodBender.Hold(aim, fight, config.HandReach, config.HandTurnDegrees, config.HandSmoothTime,
                Time.deltaTime);
            if (!line.enabled)
            {
                rodBender.Relax(Time.deltaTime);
                return;
            }

            Vector3 position = _bobberPosition.Value;
            if (State == FishingState.Bite || IsFishPulling)
            {
                position.y -= Mathf.PingPong(Time.time * DipSpeed * DipDepth, DipDepth);
            }

            // After the camera has moved, so the line stays attached to the rod. The rod bends to point at the bobber
            // while a fish is on and is straight while the line is slack.
            bobber.position = position;
            if (State == FishingState.Reeling)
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

        private void OnDisable()
        {
            hotbar.Changed -= OnEquipmentChanged;
            if (IsOwner)
            {
                player.MoveLocked = false;
                player.LookLocked = false;
            }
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
                SendFight(Vector2.zero);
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
                    RequestCast(rodBender.Tip.position, aim.forward);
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
            SendFight(State == FishingState.Reeling ? ReadFight() : Vector2.zero);
        }

        // Whichever of the two sticks (or keys) is pushed further leans the rod.
        private Vector2 ReadFight()
        {
            Vector2 moved = move.action.ReadValue<Vector2>();
            Vector2 looked = look.action.ReadValue<Vector2>();
            Vector2 chosen = looked.sqrMagnitude > moved.sqrMagnitude ? looked : moved;
            return Vector2.ClampMagnitude(chosen, 1f);
        }

        private void SendFight(Vector2 fight)
        {
            bool released = fight == Vector2.zero && _sentFight != Vector2.zero;
            if (!released && (fight - _sentFight).sqrMagnitude < FightResendDistance * FightResendDistance) return;

            _sentFight = fight;
            RequestFight(fight);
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
            _session.Hook(PlanarDistance(_landingPoint));
            Publish();
        }

        [ServerRpc]
        private void RequestReeling(bool reeling)
        {
            _reeling = reeling;
        }

        [ServerRpc]
        private void RequestFight(Vector2 fight)
        {
            // The vector comes from the client, so it cannot lean harder than a full stick.
            _fight = Vector2.ClampMagnitude(fight, 1f);
            _fightSynced.Value = _fight;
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

            Publish();
        }

        private void Publish()
        {
            _state.Value = _session.State;
            _pulling.Value = _session.IsFishPulling;
            _charge.Value = _session.CastCharge;
            _tension.Value = _session.Tension;
            _pullAngle.Value = _session.PullAngle;
            _tired.Value = _session.IsTired;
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

            _bobberPosition.Value = position;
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
            float next = Mathf.Clamp(_swimSideways + Vector3.Dot(pull, across) * speed * Time.deltaTime,
                -config.SwimRadius, config.SwimRadius);
            if (IsOverWater(position + across * (next * fade)))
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
                _bobberPosition.Value = hit.point;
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
            if (IsOwner)
            {
                // The sticks aim the rod while a fish fights, so they must not also walk or turn the cat.
                bool fighting = current == FishingState.Reeling;
                player.MoveLocked = fighting;
                player.LookLocked = fighting;
            }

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
