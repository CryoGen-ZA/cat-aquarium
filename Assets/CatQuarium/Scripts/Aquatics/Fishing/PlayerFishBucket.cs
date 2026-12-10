using System;
using CatQuarium.Core.Items;
using CatQuarium.Core.Net;
using CatQuarium.Shop.Upgrades;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;

namespace CatQuarium.Aquatics.Fishing
{
    /// One player's fish. The host owns the contents and sends them only to that player.
    public class PlayerFishBucket : NetworkBehaviour
    {
        private const int MaxPlayerIdLength = 64;

        [SerializeField] private FishingSO config;
        [SerializeField] private PlayerUpgrades upgrades;

        private readonly SyncList<FishRecord> _records =
            new SyncList<FishRecord>(new SyncTypeSettings(ReadPermission.OwnerOnly));

        private Inventory<FishCatch> _store;

        /// Raised on the owner and the host after the contents change.
        public event Action Changed;

        public int Count => _records.Count;
        public int Capacity => Mathf.RoundToInt(upgrades.Value(UpgradeKind.Bucket, config.BucketCapacity));
        public bool IsFull => Count >= Capacity;

        private void Awake()
        {
            _records.OnChange += OnRecordsChanged;
            upgrades.Changed += OnUpgraded;
        }

        private void OnDestroy()
        {
            upgrades.Changed -= OnUpgraded;
        }

        public override void OnStartServer()
        {
            FishBucketStore store = NetworkManager.GetComponent<FishBucketStore>();
            _store = store.For(Owner.ClientId, Capacity);
            _store.Changed += Mirror;
            Mirror();
        }

        public override void OnStopServer()
        {
            _store.Changed -= Mirror;
            _store = null;
        }

        public override void OnStartClient()
        {
            if (IsOwner)
            {
                Identify(PlayerIdentity.Local);
            }
        }

        /// The fish at a position in the bucket. Valid on the owner and the host.
        public FishCatch Get(int index)
        {
            return _records[index].ToCatch(config);
        }

        /// The network form of the fish at a position, to name it in a request.
        public FishRecord GetRecord(int index)
        {
            return _records[index];
        }

        /// Adds a catch unless the bucket is full. Host only.
        [Server]
        public bool TryAdd(FishCatch fishCatch)
        {
            return _store.TryAdd(fishCatch);
        }

        /// Takes out the fish at a position, if it is still the expected one. Host only.
        [Server]
        public bool TryRemove(int index, FishRecord expected, out FishCatch fishCatch)
        {
            fishCatch = default;
            if (index < 0 || index >= _store.Count) return false;
            if (!FishRecord.From(_store.Items[index], config).Matches(expected)) return false;

            fishCatch = _store.Items[index];
            _store.RemoveAt(index);
            return true;
        }

        /// Asks the host to release the fish at a position.
        [ServerRpc]
        public void Release(int index)
        {
            if (index >= 0 && index < _store.Count)
            {
                _store.RemoveAt(index);
            }
        }

        [ServerRpc]
        private void Identify(string player)
        {
            if (!string.IsNullOrEmpty(player) && player.Length <= MaxPlayerIdLength)
            {
                NetworkManager.GetComponent<FishBucketStore>().Identify(Owner.ClientId, player);
                upgrades.Refresh();
            }
        }

        // A bigger bucket changes what the owner is shown even though the fish are the same.
        private void OnUpgraded()
        {
            if (_store != null)
            {
                _store.Capacity = Capacity;
            }

            Changed?.Invoke();
        }

        private void Mirror()
        {
            FishRecord.Mirror(_store.Items, _records, config);
        }

        private void OnRecordsChanged(SyncListOperation operation, int index, FishRecord previous, FishRecord next,
            bool asServer)
        {
            // Complete marks the end of a batch of edits, so listeners never see a half-rebuilt list.
            if (operation == SyncListOperation.Complete)
            {
                Changed?.Invoke();
            }
        }
    }
}
