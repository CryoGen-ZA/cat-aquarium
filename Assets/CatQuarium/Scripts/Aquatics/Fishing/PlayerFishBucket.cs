using System;
using System.Collections.Generic;
using CatQuarium.Core.Items;
using CatQuarium.Core.Net;
using CatQuarium.Shop.Upgrades;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;

namespace CatQuarium.Aquatics.Fishing
{
    /// One player's fish and Fishdex. The host owns both and sends them only to that player.
    public class PlayerFishBucket : NetworkBehaviour
    {
        private const int MaxPlayerIdLength = 64;

        [SerializeField] private FishingSO config;
        [SerializeField] private PlayerUpgrades upgrades;

        private readonly SyncList<FishRecord> _records =
            new SyncList<FishRecord>(new SyncTypeSettings(ReadPermission.OwnerOnly));

        private readonly SyncList<FishdexRecord> _dexRecords =
            new SyncList<FishdexRecord>(new SyncTypeSettings(ReadPermission.OwnerOnly));

        private Inventory<FishCatch> _store;
        private Fishdex _dex;
        // Set when the transport named the player, whose own claim is then ignored.
        private bool _verified;

        /// Raised on the owner and the host after the contents change.
        public event Action Changed;

        public int Count => _records.Count;
        public int Capacity => Mathf.RoundToInt(upgrades.Value(UpgradeKind.Bucket, config.BucketCapacity));
        public bool IsFull => Count >= Capacity;
        public FishingSO Config => config;
        public UpgradeCatalogSO UpgradeCatalog => upgrades.Catalog;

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
            _dex = store.DexFor(Owner.ClientId);
            _dex.Changed += MirrorDex;
            MirrorDex();
            string verified = PlayerIdentity.Verified(Owner);
            _verified = verified != null;
            if (_verified)
            {
                Name(verified);
            }
        }

        public override void OnStopServer()
        {
            _store.Changed -= Mirror;
            _store = null;
            _dex.Changed -= MirrorDex;
            _dex = null;
        }

        public override void OnStartClient()
        {
            if (IsOwner)
            {
                Identify(PlayerIdentity.Local);
            }
        }

        /// What this player knows of a species, if they have caught it. Valid on the owner and the host.
        public bool TryGetDexEntry(FishSO species, out FishdexEntry entry)
        {
            int index = config.IndexOf(species);
            foreach (FishdexRecord record in _dexRecords)
            {
                if (record.Species != index) continue;

                entry = record.ToEntry();
                return true;
            }

            entry = default;
            return false;
        }

        /// Notes a catch in the Fishdex. Host only.
        [Server]
        public void Record(FishCatch fishCatch)
        {
            _dex.Record(fishCatch);
        }

        /// Adds or forgets a species in the Fishdex without a catch, for cheats. Host only.
        [Server]
        public void SetDiscovered(FishSO species, bool discovered)
        {
            if (discovered)
            {
                _dex.Unlock(species);
            }
            else
            {
                _dex.Remove(species);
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
            return expected.TryTake(_store, index, config, out fishCatch);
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
            if (!_verified && !string.IsNullOrEmpty(player) && player.Length <= MaxPlayerIdLength)
            {
                Name(player);
            }
        }

        private void Name(string player)
        {
            NetworkManager.GetComponent<FishBucketStore>().Identify(Owner.ClientId, player);
            upgrades.Refresh();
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

        private void MirrorDex()
        {
            _dexRecords.Clear();
            foreach (KeyValuePair<FishSO, FishdexEntry> entry in _dex.Entries)
            {
                _dexRecords.Add(new FishdexRecord
                {
                    Species = config.IndexOf(entry.Key),
                    Caught = entry.Value.Caught,
                    Best = entry.Value.Best,
                    Rare = entry.Value.Rare
                });
            }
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
