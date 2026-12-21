using CatQuarium.Core.Net;
using FishNet.Managing;
using FishNet.Transporting.FishyEOSPlugin;
using FishNet.Transporting.Multipass;
using FishNet.Transporting.Tugboat;
using UnityEngine;

namespace CatQuarium.Core.Online
{
    /// <summary>
    /// Picks the transport co-op runs on: EOS P2P online, or Tugboat for local play in the Editor. Expects a
    /// Multipass holding both as the NetworkManager's transport, and starts only the chosen one.
    /// </summary>
    public class CoopTransport : System.IDisposable
    {
        private readonly NetworkManager _network;
        private readonly CoopSO _config;
        private readonly Multipass _multipass;
        private readonly Tugboat _tugboat;
        private readonly FishyEOS _eos;

        public CoopTransport(NetworkManager network, CoopSO config)
        {
            _network = network;
            _config = config;
            _multipass = network.TransportManager.Transport as Multipass;
            _tugboat = network.TransportManager.GetTransport<Tugboat>();
            _eos = network.TransportManager.GetTransport<FishyEOS>();
            if (_multipass == null || _tugboat == null || _eos == null)
            {
                Debug.LogError("The NetworkManager needs a Multipass holding a Tugboat and a FishyEOS.", network);
                return;
            }

            // The host's own client takes a Tugboat slot over localhost, but talks to EOS's server in memory.
            _multipass.SetMaximumClients(config.MaxPlayers, _tugboat.Index);
            _multipass.SetMaximumClients(Mathf.Max(1, config.MaxPlayers - 1), _eos.Index);
            _eos.AcceptPeer = CoopLobby.IsMember;
            // Lobby members may arrive before EOS has told the host they joined.
            CoopLobby.MemberJoined += OnMemberJoined;
        }

        /// Whether co-op goes over EOS, which needs a sign-in and a lobby first.
        public bool UsesEos => _config.UsesEos;

        /// Starts the server on the chosen transport, then this machine's own client.
        public bool StartHost(out string error)
        {
            error = null;
            if (!Choose()) return Fail(out error, "Online play is not set up.");

            int index = UsesEos ? _eos.Index : _tugboat.Index;
            if (!UsesEos)
            {
                _multipass.SetPort(_config.Port, index);
            }

            if (!_multipass.StartConnection(true, index))
            {
                return Fail(out error, UsesEos
                    ? "Could not open the game."
                    : $"Could not host. Is port {_config.Port} already in use?");
            }

            if (_network.ClientManager.StartConnection(UsesEos ? string.Empty : "localhost")) return true;

            _network.ServerManager.StopConnection(true);
            return Fail(out error, "Could not connect to the local server.");
        }

        /// <summary>
        /// Connects to a host: over EOS to the host's Product User Id, or in the Editor to the local Tugboat host.
        /// </summary>
        public bool StartClient(string hostUserId)
        {
            if (!Choose()) return false;

            if (!UsesEos)
            {
                return _network.ClientManager.StartConnection("127.0.0.1", _config.Port);
            }

            _eos.RemoteProductUserId = hostUserId;
            return _network.ClientManager.StartConnection();
        }

        public void Dispose()
        {
            CoopLobby.MemberJoined -= OnMemberJoined;
        }

        private void OnMemberJoined(Epic.OnlineServices.ProductUserId member)
        {
            _eos.RetryPendingPeers();
        }

        private bool Choose()
        {
            if (_multipass == null) return false;

            _multipass.SetClientTransport(UsesEos ? (FishNet.Transporting.Transport)_eos : _tugboat);
            return true;
        }

        private static bool Fail(out string error, string message)
        {
            error = message;
            return false;
        }
    }
}
