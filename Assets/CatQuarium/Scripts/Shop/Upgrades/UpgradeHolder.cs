using System;
using CatQuarium.Shop.Economy;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;

namespace CatQuarium.Shop.Upgrades
{
    /// The upgrade levels of one owner, a player or the business. The host decides them.
    public abstract class UpgradeHolder : NetworkBehaviour
    {
        [SerializeField] private UpgradeCatalogSO catalog;

        private readonly SyncList<int> _synced = new SyncList<int>();

        private int[] _levels;

        /// Raised on every machine after a level changes.
        public event Action Changed;

        public UpgradeCatalogSO Catalog => catalog;
        public abstract UpgradeScope Scope { get; }

        protected virtual void Awake()
        {
            _synced.OnChange += OnSynced;
        }

        public int Level(UpgradeKind kind)
        {
            int index = (int)kind;
            return index < _synced.Count ? _synced[index] : 0;
        }

        /// The value of the owned tier, or <paramref name="without"/> if none is.
        public float Value(UpgradeKind kind, float without)
        {
            return catalog.Value(kind, Level(kind), without);
        }

        /// Sets a level without charging for it, limited to what the track has. Host only.
        [Server]
        public void SetLevel(UpgradeKind kind, int level)
        {
            UpgradeTrack track = catalog.Find(kind);
            if (track == null || track.Scope != Scope) return;

            _levels[(int)kind] = Mathf.Clamp(level, 0, track.Tiers.Count);
            Publish();
        }

        /// Uses an array as the host's record of the levels, so that it can outlive this object.
        protected void Bind(int[] levels)
        {
            _levels = levels;
            Publish();
        }

        /// Sends the host's record to everyone, once it is bound. Host only.
        protected void Publish()
        {
            if (_levels == null) return;

            for (int i = 0; i < _levels.Length; i++)
            {
                if (i >= _synced.Count)
                {
                    _synced.Add(_levels[i]);
                }
                else if (_synced[i] != _levels[i])
                {
                    _synced[i] = _levels[i];
                }
            }
        }

        /// Pays for the next tier of a track. A stale request for a tier already owned does nothing. Host only.
        protected void Buy(UpgradeKind kind, int tier)
        {
            UpgradeTrack track = catalog.Find(kind);
            if (track == null || track.Scope != Scope || tier < 1 || tier > track.Tiers.Count) return;
            if (tier != Level(kind) + 1) return;

            BusinessAccount account = FindAnyObjectByType<BusinessAccount>();
            if (account == null || !account.TrySpend(track.Tiers[tier - 1].Price)) return;

            SetLevel(kind, tier);
        }

        private void OnSynced(SyncListOperation operation, int index, int previous, int next, bool asServer)
        {
            if (operation == SyncListOperation.Complete)
            {
                Changed?.Invoke();
            }
        }
    }
}
