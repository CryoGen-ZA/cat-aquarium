using System;
using System.Collections.Generic;
using CatQuarium.Shop.Building;
using CatQuarium.Aquatics.Fishing;
using CatQuarium.Core.Events;
using CatQuarium.Environment.Day;
using CatQuarium.Player.Equipment;
using CatQuarium.Player.Interaction;
using FishNet.Connection;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;

namespace CatQuarium.Aquatics.Tanks
{
    /// A placed tank. Shared by all players; the host owns its fish.
    public class FishTank : NetworkBehaviour, IPickUpRule, IInteractable
    {
        [SerializeField] private TankSO tank;
        [SerializeField] private FishingSO fishing;
        [SerializeField] private BuildCatalogSO catalog;
        [SerializeField] private TankCareSO care;

        private readonly SyncList<FishRecord> _records = new SyncList<FishRecord>();
        private readonly List<FishCatch> _contents = new List<FishCatch>();

        private readonly SyncVar<float> _dirt = new SyncVar<float>();
        // The key of the last feeding window it was fed in, and of the first window not yet counted as missed.
        private readonly SyncVar<int> _fedKey = new SyncVar<int>(-1);
        private readonly SyncVar<int> _settled = new SyncVar<int>(-1);

        private TankInventory _store;
        private Aquascape _aquascape;
        private DayCycle _clock;

        private DayCycle Clock => _clock != null ? _clock : _clock = FindAnyObjectByType<DayCycle>();

        /// Raised after the fish in the tank, or its dirt, change.
        public event Action Changed;
        /// Raised when the tank is removed from the game.
        public event Action Removed;

        public TankSO Tank => tank;
        public IReadOnlyList<FishCatch> Contents => _contents;
        /// From 0 (clean) to 1.
        public float Dirt => _dirt.Value;
        /// Whether it is dirty enough to harm its fish and put people off.
        public FishingSO Fishing => fishing;
        public bool IsDirty => care.IsDirty(Dirt);
        public TankCareSO Care => care;
        /// The key of the feeding window it was last fed in.
        public int FedKey => _fedKey.Value;
        /// The first feeding window not yet counted as missed.
        public int Settled => _settled.Value;
        /// Whether it holds fish, a feeding window is open and it has not been fed in it.
        public bool IsHungry => Clock != null && FeedingRules.IsHungry(FishCount, Clock.Day, Clock.Phase, _fedKey.Value);
        /// How many fish it holds, on any machine.
        public int FishCount => _records.Count;
        /// Not while it holds fish, or anything a player has arranged in it.
        public bool CanPickUp => _records.Count == 0 && (_aquascape == null || _aquascape.IsEmpty);
        /// What kind of water its fish have made it.
        public string WaterName => _contents.Count == 0 ? "Empty"
            : _contents[0].Species.IsSaltwater ? "Salt water" : "Fresh water";

        private void Awake()
        {
            _aquascape = GetComponent<Aquascape>();
            _records.OnChange += OnRecordsChanged;
            _dirt.OnChange += OnDirtChanged;
            _fedKey.OnChange += OnFedChanged;
        }

        public override void OnStartServer()
        {
            _store = new TankInventory(tank);
            _store.Changed += Mirror;
            _dirt.Value = 0f;
            InvokeRepeating(nameof(Tick), care.TickSeconds, care.TickSeconds);
            // A new tank starts counting from now; a restored one is told where it stood.
            if (Clock != null)
            {
                _settled.Value = FeedingRules.ClosedBefore(Clock.Day, Clock.Phase);
            }

            EventBus<DayPhaseChanged>.Subscribe(OnPhaseChanged);
        }

        public override void OnStopServer()
        {
            EventBus<DayPhaseChanged>.Unsubscribe(OnPhaseChanged);
            _store.Changed -= Mirror;
            CancelInvoke(nameof(Tick));
        }

        public override void OnStopClient()
        {
            Removed?.Invoke();
        }

        public string GetPrompt(PlayerInteractor who)
        {
            // The wheel says what the button does. Not null, so that the press still arrives.
            return string.Empty;
        }

        public void Interact(PlayerInteractor who)
        {
            who.GetComponent<TankWheel>().Press(this);
        }

        public FishRecord GetRecord(int index)
        {
            return _records[index];
        }

        /// Adds a fish that came from nobody's bucket, unless the tank rules refuse it. Host only.
        [Server]
        public bool TryAdd(FishCatch fishCatch)
        {
            return _store.TryAdd(fishCatch);
        }

        /// Sets the dirt to a saved level. Host only.
        [Server]
        public void RestoreDirt(float dirt)
        {
            _dirt.Value = Mathf.Clamp01(dirt);
        }

        /// Sets which window it was last fed in and which it has settled up to. Host only.
        [Server]
        public void RestoreFeeding(int fedKey, int settled)
        {
            _fedKey.Value = fedKey;
            if (settled >= 0)
            {
                _settled.Value = settled;
            }
        }

        /// Asks the host to feed the tank, with the flakes the sender is holding.
        [ServerRpc(RequireOwnership = false)]
        public void RequestFeed(NetworkConnection sender = null)
        {
            NetworkObject player = sender?.FirstObject;
            if (player == null || Clock == null || !IsHungry) return;
            if (!catalog.IsWithinReach(player.transform.position, transform.position)) return;
            if (!player.TryGetComponent(out PlayerHotbar hotbar) || hotbar.Equipped != care.Flakes) return;

            _fedKey.Value = FeedingRules.OpenKey(Clock.Day, Clock.Phase);
        }

        /// Asks the host to clean the tank.
        [ServerRpc(RequireOwnership = false)]
        public void RequestClean(NetworkConnection sender = null)
        {
            if (TryGetBucket(sender, out _))
            {
                _dirt.Value = 0f;
            }
        }

        /// Asks the host to move a fish from the sender's bucket into this tank.
        [ServerRpc(RequireOwnership = false)]
        public void RequestDeposit(int bucketIndex, FishRecord expected, NetworkConnection sender = null)
        {
            if (!TryGetBucket(sender, out PlayerFishBucket bucket)) return;
            if (bucketIndex < 0 || bucketIndex >= bucket.Count) return;
            // Checked before taking the fish, so a refusal leaves it in the bucket.
            if (!_store.CanAdd(bucket.Get(bucketIndex))) return;

            if (bucket.TryRemove(bucketIndex, expected, out FishCatch fishCatch))
            {
                _store.TryAdd(fishCatch);
            }
        }

        /// Asks the host to move a fish from this tank into the sender's bucket.
        [ServerRpc(RequireOwnership = false)]
        public void RequestWithdraw(int tankIndex, FishRecord expected, NetworkConnection sender = null)
        {
            if (!TryGetBucket(sender, out PlayerFishBucket bucket)) return;
            if (tankIndex < 0 || tankIndex >= _store.Count) return;
            if (!FishRecord.From(_store.Items[tankIndex], fishing).Matches(expected)) return;

            if (bucket.TryAdd(_store.Items[tankIndex]))
            {
                _store.RemoveAt(tankIndex);
            }
        }

        private bool TryGetBucket(NetworkConnection sender, out PlayerFishBucket bucket)
        {
            bucket = null;
            NetworkObject player = sender?.FirstObject;
            if (player == null) return false;
            if (!catalog.IsWithinReach(player.transform.position, transform.position)) return false;

            return player.TryGetComponent(out bucket);
        }

        // Only fish make a mess.
        private void Tick()
        {
            if (_store.Count == 0) return;

            // Not once the day's clock has stopped, so that a long night does not call for more cleaning.
            if (!DayIsOver())
            {
                _dirt.Value = care.DirtAfter(_dirt.Value, care.TickSeconds);
            }

            _store.ChangeCondition(care.ConditionChange(_dirt.Value, care.TickSeconds));
        }

        private bool DayIsOver()
        {
            if (_clock == null)
            {
                _clock = FindAnyObjectByType<DayCycle>();
            }

            return _clock != null && _clock.Clock.elapsed >= _clock.Length;
        }

        // Windows that closed unfed cost the fish condition.
        [Server]
        private void OnPhaseChanged(DayPhaseChanged phase)
        {
            int closed = FeedingRules.ClosedBefore(phase.Day, phase.Phase);
            if (_settled.Value < 0)
            {
                _settled.Value = closed;
                return;
            }

            int missed = _store.Count > 0 ? FeedingRules.Missed(_settled.Value, closed, _fedKey.Value) : 0;
            if (closed > _settled.Value)
            {
                _settled.Value = closed;
            }

            if (missed > 0)
            {
                _store.ChangeCondition(-care.MissedFeedLoss * missed);
            }
        }

        private void OnFedChanged(int previous, int next, bool asServer)
        {
            Changed?.Invoke();
        }

        private void OnDirtChanged(float previous, float next, bool asServer)
        {
            Changed?.Invoke();
        }

        private void Mirror()
        {
            FishRecord.Mirror(_store.Items, _records, fishing);
        }

        private void OnRecordsChanged(SyncListOperation operation, int index, FishRecord previous, FishRecord next,
            bool asServer)
        {
            if (operation != SyncListOperation.Complete) return;

            _contents.Clear();
            for (int i = 0; i < _records.Count; i++)
            {
                _contents.Add(_records[i].ToCatch(fishing));
            }

            Changed?.Invoke();
        }
    }
}
