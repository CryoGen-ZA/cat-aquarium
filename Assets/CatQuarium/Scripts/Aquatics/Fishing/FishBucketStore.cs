using System.Collections.Generic;
using CatQuarium.Core.Items;
using CatQuarium.Shop.Upgrades;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Transporting;
using UnityEngine;

namespace CatQuarium.Aquatics.Fishing
{
    /// <summary>
    /// The host's copy of every player's fish and personal upgrade levels. Lives on the NetworkManager, which outlasts
    /// scene loads, so they do too. A player who disconnects has both kept for when they return, under the id they
    /// gave.
    /// </summary>
    public class FishBucketStore : MonoBehaviour
    {
        private readonly Dictionary<int, Inventory<FishCatch>> _buckets = new Dictionary<int, Inventory<FishCatch>>();

        private readonly Dictionary<int, int[]> _levels = new Dictionary<int, int[]>();
        private readonly Dictionary<string, int[]> _keptLevels = new Dictionary<string, int[]>();
        private readonly Dictionary<int, string> _players = new Dictionary<int, string>();
        private readonly Dictionary<string, List<FishCatch>> _kept = new Dictionary<string, List<FishCatch>>();

        private NetworkManager _network;

        // Start, because the NetworkManager creates its server manager in Awake.
        private void Start()
        {
            _network = GetComponent<NetworkManager>();
            _network.ServerManager.OnRemoteConnectionState += OnRemoteConnectionState;
            _network.ServerManager.OnServerConnectionState += OnServerConnectionState;
        }

        private void OnDestroy()
        {
            if (_network == null || _network.ServerManager == null) return;

            _network.ServerManager.OnRemoteConnectionState -= OnRemoteConnectionState;
            _network.ServerManager.OnServerConnectionState -= OnServerConnectionState;
        }

        /// Gets a player's bucket, creating an empty one the first time.
        public Inventory<FishCatch> For(int clientId, int capacity)
        {
            if (!_buckets.TryGetValue(clientId, out Inventory<FishCatch> bucket))
            {
                bucket = new Inventory<FishCatch>();
                _buckets.Add(clientId, bucket);
            }

            bucket.Capacity = capacity;
            return bucket;
        }

        /// A player's upgrade levels by kind, all zero the first time. The same array each call.
        public int[] LevelsFor(int clientId)
        {
            if (!_levels.TryGetValue(clientId, out int[] levels))
            {
                levels = new int[UpgradeCatalogSO.KindCount];
                _levels.Add(clientId, levels);
            }

            return levels;
        }

        /// <summary>
        /// Names a connected player, giving back anything kept for that name. Ignored if another connected player
        /// already has it.
        /// </summary>
        public void Identify(int clientId, string player)
        {
            if (_players.ContainsValue(player) || !_buckets.TryGetValue(clientId, out Inventory<FishCatch> bucket))
            {
                return;
            }

            _players[clientId] = player;
            if (_keptLevels.TryGetValue(player, out int[] levels))
            {
                _keptLevels.Remove(player);
                levels.CopyTo(LevelsFor(clientId), 0);
            }

            if (!_kept.TryGetValue(player, out List<FishCatch> fish)) return;

            _kept.Remove(player);
            foreach (FishCatch fishCatch in fish)
            {
                bucket.Restore(fishCatch);
            }
        }

        /// Holds fish and upgrade levels for a player who is not here.
        public void Keep(string player, List<FishCatch> fish, IReadOnlyList<int> levels = null)
        {
            _kept[player] = fish;
            int[] kept = new int[UpgradeCatalogSO.KindCount];
            for (int i = 0; levels != null && i < levels.Count && i < kept.Length; i++)
            {
                kept[i] = levels[i];
            }

            _keptLevels[player] = kept;
        }

        /// Every named player's fish and upgrade levels, whether they are here or not.
        public IEnumerable<(string player, IReadOnlyList<FishCatch> fish, int[] levels)> All()
        {
            foreach (KeyValuePair<string, List<FishCatch>> kept in _kept)
            {
                yield return (kept.Key, kept.Value, _keptLevels[kept.Key]);
            }

            foreach (KeyValuePair<int, string> player in _players)
            {
                yield return (player.Value, _buckets[player.Key].Items, LevelsFor(player.Key));
            }
        }

        /// Lets a player go, keeping the fish and upgrades of a named one.
        public void Remove(int clientId)
        {
            if (_players.TryGetValue(clientId, out string player))
            {
                Keep(player, new List<FishCatch>(_buckets[clientId].Items), LevelsFor(clientId));
                _players.Remove(clientId);
            }

            _buckets.Remove(clientId);
            _levels.Remove(clientId);
        }

        /// Forgets everyone's fish and upgrades.
        public void Clear()
        {
            _buckets.Clear();
            _players.Clear();
            _kept.Clear();
            _levels.Clear();
            _keptLevels.Clear();
        }

        private void OnRemoteConnectionState(NetworkConnection connection, RemoteConnectionStateArgs args)
        {
            if (args.ConnectionState == RemoteConnectionState.Stopped)
            {
                Remove(connection.ClientId);
            }
        }

        private void OnServerConnectionState(ServerConnectionStateArgs args)
        {
            if (args.ConnectionState == LocalConnectionState.Stopped)
            {
                Clear();
            }
        }
    }
}
