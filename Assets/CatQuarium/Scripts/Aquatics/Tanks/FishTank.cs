using System;
using System.Collections.Generic;
using CatQuarium.Shop.Building;
using CatQuarium.Aquatics.Fishing;
using CatQuarium.Environment.Day;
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

        private TankInventory _store;
        private Aquascape _aquascape;
        private DayCycle _clock;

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
        }

        public override void OnStartServer()
        {
            _store = new TankInventory(tank);
            _store.Changed += Mirror;
            _dirt.Value = 0f;
            InvokeRepeating(nameof(Tick), care.TickSeconds, care.TickSeconds);
        }

        public override void OnStopServer()
        {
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
