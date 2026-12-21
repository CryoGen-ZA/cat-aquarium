using System;
using Epic.OnlineServices;
using Epic.OnlineServices.P2P;
using FishNet.Managing;
using PlayEveryWare.EpicOnlineServices;
using UnityEngine;

namespace FishNet.Transporting.FishyEOSPlugin
{
    /// <summary>
    /// FishNet transport over EOS P2P. Sign in to EOS Connect before starting it: it uses the first logged-in user.
    /// </summary>
    [AddComponentMenu("FishNet/Transport/FishyEOS")]
    public class FishyEOS : Transport
    {
        /// The connection id FishNet gives the host's own client.
        public const int ClientHostId = short.MaxValue;

        [Tooltip("Maximum number of remote players connected at once.")]
        [Range(1, 9999)]
        [SerializeField] private int maximumClients = 4;

        [Tooltip("EOS socket name. Must match on the host and every client.")]
        [SerializeField] private string socketName = "FishyEOS";

        private readonly ServerPeer _server = new ServerPeer();
        private readonly ClientPeer _client = new ClientPeer();
        private readonly ClientHostPeer _clientHost = new ClientHostPeer();

        /// <summary>
        /// Decides whether the host accepts a peer asking to connect. Null accepts everyone. A peer turned down
        /// waits, unaccepted, until <see cref="RetryPendingPeers"/> approves it or its request lapses.
        /// </summary>
        public Func<ProductUserId, bool> AcceptPeer { get; set; }

        /// The host's Product User Id, which a client connects to. Set before starting the client.
        public string RemoteProductUserId { get; set; }

        public string SocketName => socketName;

        /// The signed-in EOS user, or null before Connect login.
        public static ProductUserId LocalUserId =>
            PlatformInterface?.GetConnectInterface()?.GetLoggedInUserByIndex(0);

        internal static P2PInterface P2P => PlatformInterface?.GetP2PInterface();

        private static Epic.OnlineServices.Platform.PlatformInterface PlatformInterface =>
            EOSManager.Instance?.GetEOSPlatformInterface();

        public override event Action<ClientConnectionStateArgs> OnClientConnectionState;
        public override event Action<ServerConnectionStateArgs> OnServerConnectionState;
        public override event Action<RemoteConnectionStateArgs> OnRemoteConnectionState;
        public override event Action<ClientReceivedDataArgs> OnClientReceivedData;
        public override event Action<ServerReceivedDataArgs> OnServerReceivedData;

        private void OnDestroy()
        {
            Shutdown();
        }

        public override void Initialize(NetworkManager networkManager, int transportIndex)
        {
            base.Initialize(networkManager, transportIndex);
            _client.Initialize(this);
            _clientHost.Initialize(this);
            _server.Initialize(this);
        }

        /// Asks <see cref="AcceptPeer"/> again about every peer still waiting to be accepted.
        public void RetryPendingPeers()
        {
            _server.RetryPending();
        }

        /// The remote peer's Product User Id, or the host's own for the client host.
        public override string GetConnectionAddress(int connectionId)
        {
            if (connectionId == ClientHostId)
            {
                ProductUserId local = LocalUserId;
                return local != null ? local.ToString() : string.Empty;
            }

            return _server.GetConnectionAddress(connectionId);
        }

        public override LocalConnectionState GetConnectionState(bool server)
        {
            return server ? _server.GetLocalConnectionState() : ClientState();
        }

        public override RemoteConnectionState GetConnectionState(int connectionId)
        {
            return _server.GetConnectionState(connectionId);
        }

        public override void HandleClientConnectionState(ClientConnectionStateArgs connectionStateArgs)
        {
            OnClientConnectionState?.Invoke(connectionStateArgs);
        }

        public override void HandleServerConnectionState(ServerConnectionStateArgs connectionStateArgs)
        {
            OnServerConnectionState?.Invoke(connectionStateArgs);
        }

        public override void HandleRemoteConnectionState(RemoteConnectionStateArgs connectionStateArgs)
        {
            OnRemoteConnectionState?.Invoke(connectionStateArgs);
        }

        public override void HandleClientReceivedDataArgs(ClientReceivedDataArgs receivedDataArgs)
        {
            OnClientReceivedData?.Invoke(receivedDataArgs);
        }

        public override void HandleServerReceivedDataArgs(ServerReceivedDataArgs receivedDataArgs)
        {
            OnServerReceivedData?.Invoke(receivedDataArgs);
        }

        public override void IterateIncoming(bool server)
        {
            if (server)
            {
                _server.IterateIncoming();
            }
            else
            {
                _client.IterateIncoming();
                _clientHost.IterateIncoming();
            }
        }

        public override void IterateOutgoing(bool server)
        {
        }

        public override void SendToServer(byte channelId, ArraySegment<byte> segment)
        {
            _client.SendToServer(channelId, segment);
            _clientHost.SendToServer(channelId, segment);
        }

        public override void SendToClient(byte channelId, ArraySegment<byte> segment, int connectionId)
        {
            _server.SendToClient(channelId, segment, connectionId);
        }

        public override int GetMaximumClients()
        {
            return maximumClients;
        }

        public override void SetMaximumClients(int value)
        {
            maximumClients = value;
        }

        public override bool StartConnection(bool server)
        {
            return server ? StartServer() : StartClient();
        }

        public override bool StopConnection(bool server)
        {
            return server ? _server.StopConnection() : StopClient();
        }

        public override bool StopConnection(int connectionId, bool immediately)
        {
            return _server.StopConnection(connectionId);
        }

        public override void Shutdown()
        {
            StopConnection(false);
            StopConnection(true);
        }

        public override int GetMTU(byte channel)
        {
            return P2PInterface.MAX_PACKET_SIZE;
        }

        private LocalConnectionState ClientState()
        {
            LocalConnectionState host = _clientHost.GetLocalConnectionState();
            return host != LocalConnectionState.Stopped ? host : _client.GetLocalConnectionState();
        }

        private bool StartServer()
        {
            if (_server.GetLocalConnectionState() != LocalConnectionState.Stopped)
            {
                NetworkManager.LogError("FishyEOS: the server is already running.");
                return false;
            }

            if (_client.GetLocalConnectionState() != LocalConnectionState.Stopped)
            {
                NetworkManager.LogError("FishyEOS: stop the remote client before hosting.");
                return false;
            }

            return _server.StartConnection();
        }

        private bool StartClient()
        {
            if (ClientState() != LocalConnectionState.Stopped)
            {
                NetworkManager.LogError("FishyEOS: the client is already running.");
                return false;
            }

            return _server.GetLocalConnectionState() == LocalConnectionState.Stopped
                ? _client.StartConnection()
                : _clientHost.StartConnection(_server);
        }

        private bool StopClient()
        {
            bool stopped = _client.StopConnection();
            stopped |= _clientHost.StopConnection();
            return stopped;
        }
    }
}
