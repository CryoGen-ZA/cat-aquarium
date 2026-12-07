using System.Collections.Generic;
using CatQuarium.Items;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Transporting;
using UnityEngine;

namespace CatQuarium.Fishing
{
    /// <summary>
    /// The host's copy of every player's fish. Lives on the NetworkManager, which outlasts scene loads, so buckets
    /// do too. A player who disconnects has their fish kept for when they return, under the id they gave.
    /// </summary>
    public class FishBucketStore : MonoBehaviour
    {
        private readonly Dictionary<int, Inventory<FishCatch>> _buckets = new Dictionary<int, Inventory<FishCatch>>();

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

        /// <summary>
        /// Names a connected player, giving back any fish kept for that name. Ignored if another connected player
        /// already has it.
        /// </summary>
        public void Identify(int clientId, string player)
        {
            if (_players.ContainsValue(player) || !_buckets.TryGetValue(clientId, out Inventory<FishCatch> bucket))
            {
                return;
            }

            _players[clientId] = player;
            if (!_kept.TryGetValue(player, out List<FishCatch> fish)) return;

            _kept.Remove(player);
            foreach (FishCatch fishCatch in fish)
            {
                bucket.TryAdd(fishCatch);
            }
        }

        /// Holds fish for a player who is not here.
        public void Keep(string player, List<FishCatch> fish)
        {
            _kept[player] = fish;
        }

        /// Every named player's fish, whether they are here or not.
        public IEnumerable<(string player, IReadOnlyList<FishCatch> fish)> All()
        {
            foreach (KeyValuePair<string, List<FishCatch>> kept in _kept)
            {
                yield return (kept.Key, kept.Value);
            }

            foreach (KeyValuePair<int, string> player in _players)
            {
                yield return (player.Value, _buckets[player.Key].Items);
            }
        }

        /// Lets a player go, keeping the fish of a named one.
        public void Remove(int clientId)
        {
            if (_players.TryGetValue(clientId, out string player))
            {
                _kept[player] = new List<FishCatch>(_buckets[clientId].Items);
                _players.Remove(clientId);
            }

            _buckets.Remove(clientId);
        }

        /// Forgets everyone's fish.
        public void Clear()
        {
            _buckets.Clear();
            _players.Clear();
            _kept.Clear();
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
