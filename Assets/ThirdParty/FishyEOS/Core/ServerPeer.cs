using System;
using System.Collections.Generic;
using Epic.OnlineServices;
using Epic.OnlineServices.P2P;
using FishNet.Managing;
using UnityEngine;

namespace FishNet.Transporting.FishyEOSPlugin
{
    /// The host's listening socket and its remote peers.
    internal class ServerPeer : CommonPeer
    {
        // Bounds one frame's reading when packets keep arriving.
        private const int MaxPacketsPerFrame = 4096;

        private readonly Dictionary<int, ProductUserId> _clients = new Dictionary<int, ProductUserId>();
        private readonly Dictionary<ProductUserId, int> _ids = new Dictionary<ProductUserId, int>();
        // Accepted but not yet established, with the id they will get.
        private readonly Dictionary<ProductUserId, int> _connecting = new Dictionary<ProductUserId, int>();
        // Turned down by AcceptPeer, waiting for RetryPending.
        private readonly HashSet<ProductUserId> _pending = new HashSet<ProductUserId>();
        private readonly List<ProductUserId> _retryBuffer = new List<ProductUserId>();
        private readonly Queue<LocalPacket> _clientHostIncoming = new Queue<LocalPacket>();

        private ClientHostPeer _clientHost;
        private ProductUserId _localUserId;
        private SocketId _socketId;
        private ulong _requestHandle;
        private ulong _establishedHandle;
        private ulong _closedHandle;
        private int _nextId;

        internal bool StartConnection()
        {
            P2PInterface p2p = FishyEOS.P2P;
            _localUserId = FishyEOS.LocalUserId;
            if (p2p == null || _localUserId == null)
            {
                Transport.NetworkManager.LogError("FishyEOS: sign in to EOS Connect before hosting.");
                return false;
            }

            SetLocalConnectionState(LocalConnectionState.Starting, true);
            _socketId = new SocketId { SocketName = Transport.SocketName };
            _nextId = 0;

            AddNotifyPeerConnectionRequestOptions request = new AddNotifyPeerConnectionRequestOptions
            {
                LocalUserId = _localUserId, SocketId = _socketId
            };
            _requestHandle = p2p.AddNotifyPeerConnectionRequest(ref request, null, OnPeerConnectionRequest);
            AddNotifyPeerConnectionEstablishedOptions established = new AddNotifyPeerConnectionEstablishedOptions
            {
                LocalUserId = _localUserId, SocketId = _socketId
            };
            _establishedHandle = p2p.AddNotifyPeerConnectionEstablished(ref established, null,
                OnPeerConnectionEstablished);
            AddNotifyPeerConnectionClosedOptions closed = new AddNotifyPeerConnectionClosedOptions
            {
                LocalUserId = _localUserId, SocketId = _socketId
            };
            _closedHandle = p2p.AddNotifyPeerConnectionClosed(ref closed, null, OnPeerConnectionClosed);

            if (_requestHandle == Common.INVALID_NOTIFICATIONID || _establishedHandle == Common.INVALID_NOTIFICATIONID
                || _closedHandle == Common.INVALID_NOTIFICATIONID)
            {
                Transport.NetworkManager.LogError("FishyEOS: could not listen for connections.");
                StopConnection();
                return false;
            }

            SetLocalConnectionState(LocalConnectionState.Started, true);
            return true;
        }

        internal bool StopConnection()
        {
            LocalConnectionState state = GetLocalConnectionState();
            if (state == LocalConnectionState.Stopped || state == LocalConnectionState.Stopping) return false;

            SetLocalConnectionState(LocalConnectionState.Stopping, true);
            _clientHost?.StopConnection();
            P2PInterface p2p = FishyEOS.P2P;
            if (p2p != null)
            {
                p2p.RemoveNotifyPeerConnectionRequest(_requestHandle);
                p2p.RemoveNotifyPeerConnectionEstablished(_establishedHandle);
                p2p.RemoveNotifyPeerConnectionClosed(_closedHandle);
                CloseConnectionsOptions close = new CloseConnectionsOptions
                {
                    LocalUserId = _localUserId, SocketId = _socketId
                };
                p2p.CloseConnections(ref close);
            }

            _requestHandle = _establishedHandle = _closedHandle = Common.INVALID_NOTIFICATIONID;
            _clients.Clear();
            _ids.Clear();
            _connecting.Clear();
            _pending.Clear();
            while (_clientHostIncoming.Count > 0)
            {
                _clientHostIncoming.Dequeue().Release();
            }

            SetLocalConnectionState(LocalConnectionState.Stopped, true);
            return true;
        }

        /// Disconnects one peer. FishNet hears of it at once, since EOS reports only remote closes.
        internal bool StopConnection(int connectionId)
        {
            if (connectionId == FishyEOS.ClientHostId)
            {
                return _clientHost != null && _clientHost.StopConnection();
            }

            if (!_clients.TryGetValue(connectionId, out ProductUserId remote)) return false;

            CloseConnectionOptions close = new CloseConnectionOptions
            {
                LocalUserId = _localUserId, RemoteUserId = remote, SocketId = _socketId
            };
            FishyEOS.P2P?.CloseConnection(ref close);
            Forget(remote, connectionId);
            return true;
        }

        internal RemoteConnectionState GetConnectionState(int connectionId)
        {
            bool started = connectionId == FishyEOS.ClientHostId
                ? _clientHost != null && _clientHost.GetLocalConnectionState() == LocalConnectionState.Started
                : _clients.ContainsKey(connectionId);
            return started ? RemoteConnectionState.Started : RemoteConnectionState.Stopped;
        }

        internal string GetConnectionAddress(int connectionId)
        {
            return _clients.TryGetValue(connectionId, out ProductUserId remote) ? remote.ToString() : string.Empty;
        }

        internal void RetryPending()
        {
            if (GetLocalConnectionState() != LocalConnectionState.Started) return;

            _retryBuffer.Clear();
            _retryBuffer.AddRange(_pending);
            foreach (ProductUserId remote in _retryBuffer)
            {
                _pending.Remove(remote);
                Consider(remote);
            }
        }

        internal void IterateIncoming()
        {
            if (GetLocalConnectionState() != LocalConnectionState.Started) return;

            while (_clientHostIncoming.Count > 0)
            {
                LocalPacket packet = _clientHostIncoming.Dequeue();
                Transport.HandleServerReceivedDataArgs(new ServerReceivedDataArgs(packet.Segment, packet.Channel,
                    FishyEOS.ClientHostId, Transport.Index));
                packet.Release();
            }

            for (int i = 0; i < MaxPacketsPerFrame; i++)
            {
                if (!Receive(_localUserId, out ProductUserId remote, out ArraySegment<byte> data,
                    out Channel channel)) break;

                // A peer that has not finished connecting, or has just been dropped.
                if (remote == null || !_ids.TryGetValue(remote, out int connectionId)) continue;

                Transport.HandleServerReceivedDataArgs(new ServerReceivedDataArgs(data, channel, connectionId,
                    Transport.Index));
            }
        }

        internal void SendToClient(byte channelId, ArraySegment<byte> segment, int connectionId)
        {
            if (GetLocalConnectionState() != LocalConnectionState.Started) return;

            if (connectionId == FishyEOS.ClientHostId)
            {
                _clientHost?.ReceivedFromLocalServer(new LocalPacket(segment, channelId));
                return;
            }

            if (!_clients.TryGetValue(connectionId, out ProductUserId remote)) return;

            Result result = Send(_localUserId, remote, _socketId, channelId, segment);
            if (result == Result.NoConnection || result == Result.InvalidParameters)
            {
                StopConnection(connectionId);
            }
            else if (result != Result.Success)
            {
                Debug.LogWarning($"FishyEOS: could not send to connection {connectionId}: {result}");
            }
        }

        internal void SetClientHostPeer(ClientHostPeer clientHost)
        {
            _clientHost = clientHost;
        }

        internal void ReceivedFromClientHost(LocalPacket packet)
        {
            if (_clientHost == null || _clientHost.GetLocalConnectionState() != LocalConnectionState.Started)
            {
                packet.Release();
                return;
            }

            _clientHostIncoming.Enqueue(packet);
        }

        internal void HandleClientHostConnectionStateChange(LocalConnectionState state)
        {
            if (state == LocalConnectionState.Started || state == LocalConnectionState.Stopped)
            {
                RemoteConnectionState remote = state == LocalConnectionState.Started
                    ? RemoteConnectionState.Started
                    : RemoteConnectionState.Stopped;
                Transport.HandleRemoteConnectionState(new RemoteConnectionStateArgs(remote, FishyEOS.ClientHostId,
                    Transport.Index));
            }
        }

        private void OnPeerConnectionRequest(ref OnIncomingConnectionRequestInfo data)
        {
            ProductUserId remote = data.RemoteUserId;
            // A peer already known is asking again, for example after a dropped packet route.
            if (_ids.ContainsKey(remote) || _connecting.ContainsKey(remote))
            {
                Accept(remote);
                return;
            }

            Consider(remote);
        }

        private void Consider(ProductUserId remote)
        {
            if (_clients.Count + _connecting.Count >= Transport.GetMaximumClients())
            {
                Debug.LogWarning($"FishyEOS: turned away {remote}: the game is full.");
                return;
            }

            if (Transport.AcceptPeer != null && !Transport.AcceptPeer(remote))
            {
                _pending.Add(remote);
                return;
            }

            if (Accept(remote))
            {
                _connecting[remote] = NextId();
            }
        }

        private bool Accept(ProductUserId remote)
        {
            AcceptConnectionOptions accept = new AcceptConnectionOptions
            {
                LocalUserId = _localUserId, RemoteUserId = remote, SocketId = _socketId
            };
            Result result = FishyEOS.P2P?.AcceptConnection(ref accept) ?? Result.InvalidState;
            if (result != Result.Success)
            {
                Debug.LogWarning($"FishyEOS: could not accept {remote}: {result}");
            }

            return result == Result.Success;
        }

        private void OnPeerConnectionEstablished(ref OnPeerConnectionEstablishedInfo data)
        {
            ProductUserId remote = data.RemoteUserId;
            if (!_connecting.TryGetValue(remote, out int connectionId)) return;

            _connecting.Remove(remote);
            _clients[connectionId] = remote;
            _ids[remote] = connectionId;
            Transport.HandleRemoteConnectionState(new RemoteConnectionStateArgs(RemoteConnectionState.Started,
                connectionId, Transport.Index));
        }

        private void OnPeerConnectionClosed(ref OnRemoteConnectionClosedInfo data)
        {
            ProductUserId remote = data.RemoteUserId;
            _pending.Remove(remote);
            _connecting.Remove(remote);
            if (_ids.TryGetValue(remote, out int connectionId))
            {
                Forget(remote, connectionId);
            }
        }

        private void Forget(ProductUserId remote, int connectionId)
        {
            _clients.Remove(connectionId);
            _ids.Remove(remote);
            Transport.HandleRemoteConnectionState(new RemoteConnectionStateArgs(RemoteConnectionState.Stopped,
                connectionId, Transport.Index));
        }

        // Skips the client host's id and any still in use, so a long session cannot hand out a live one twice.
        private int NextId()
        {
            do
            {
                _nextId = _nextId >= FishyEOS.ClientHostId - 1 ? 1 : _nextId + 1;
            }
            while (_clients.ContainsKey(_nextId) || _connecting.ContainsValue(_nextId));

            return _nextId;
        }
    }
}
