using System;
using Epic.OnlineServices;
using Epic.OnlineServices.P2P;
using FishNet.Managing;
using UnityEngine;

namespace FishNet.Transporting.FishyEOSPlugin
{
    /// A remote client's connection to the host.
    internal class ClientPeer : CommonPeer
    {
        // EOS keeps retrying an unanswered request, so the client gives up on its own.
        private const float ConnectTimeout = 20f;
        private const int MaxPacketsPerFrame = 4096;

        private ProductUserId _localUserId;
        private ProductUserId _remoteUserId;
        private SocketId _socketId;
        private ulong _establishedHandle = Common.INVALID_NOTIFICATIONID;
        private ulong _closedHandle = Common.INVALID_NOTIFICATIONID;
        private float _giveUpAt;

        internal bool StartConnection()
        {
            P2PInterface p2p = FishyEOS.P2P;
            _localUserId = FishyEOS.LocalUserId;
            _remoteUserId = string.IsNullOrEmpty(Transport.RemoteProductUserId)
                ? null
                : ProductUserId.FromString(Transport.RemoteProductUserId);
            if (p2p == null || _localUserId == null || _remoteUserId == null || !_remoteUserId.IsValid())
            {
                Transport.NetworkManager.LogError("FishyEOS: sign in to EOS Connect and set the host to join.");
                return false;
            }

            SetLocalConnectionState(LocalConnectionState.Starting, false);
            _socketId = new SocketId { SocketName = Transport.SocketName };
            _giveUpAt = Time.unscaledTime + ConnectTimeout;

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

            // Accepting the host's connection is also how a client asks for it.
            AcceptConnectionOptions accept = new AcceptConnectionOptions
            {
                LocalUserId = _localUserId, RemoteUserId = _remoteUserId, SocketId = _socketId
            };
            Result result = p2p.AcceptConnection(ref accept);
            if (result != Result.Success)
            {
                Transport.NetworkManager.LogError($"FishyEOS: could not reach the host: {result}");
                StopConnection();
                return false;
            }

            return true;
        }

        internal bool StopConnection()
        {
            LocalConnectionState state = GetLocalConnectionState();
            if (state == LocalConnectionState.Stopped || state == LocalConnectionState.Stopping) return false;

            SetLocalConnectionState(LocalConnectionState.Stopping, false);
            P2PInterface p2p = FishyEOS.P2P;
            if (p2p != null)
            {
                p2p.RemoveNotifyPeerConnectionEstablished(_establishedHandle);
                p2p.RemoveNotifyPeerConnectionClosed(_closedHandle);
                CloseConnectionOptions close = new CloseConnectionOptions
                {
                    LocalUserId = _localUserId, RemoteUserId = _remoteUserId, SocketId = _socketId
                };
                p2p.CloseConnection(ref close);
            }

            _establishedHandle = _closedHandle = Common.INVALID_NOTIFICATIONID;
            SetLocalConnectionState(LocalConnectionState.Stopped, false);
            return true;
        }

        internal void IterateIncoming()
        {
            LocalConnectionState state = GetLocalConnectionState();
            if (state == LocalConnectionState.Starting && Time.unscaledTime > _giveUpAt)
            {
                Debug.LogWarning("FishyEOS: the host did not answer.");
                StopConnection();
                return;
            }

            if (state != LocalConnectionState.Started) return;

            for (int i = 0; i < MaxPacketsPerFrame; i++)
            {
                if (!Receive(_localUserId, out ProductUserId remote, out ArraySegment<byte> data,
                    out Channel channel)) break;

                if (remote != _remoteUserId) continue;

                Transport.HandleClientReceivedDataArgs(new ClientReceivedDataArgs(data, channel, Transport.Index));
            }
        }

        internal void SendToServer(byte channelId, ArraySegment<byte> segment)
        {
            if (GetLocalConnectionState() != LocalConnectionState.Started) return;

            Result result = Send(_localUserId, _remoteUserId, _socketId, channelId, segment);
            if (result == Result.NoConnection || result == Result.InvalidParameters)
            {
                StopConnection();
            }
            else if (result != Result.Success)
            {
                Debug.LogWarning($"FishyEOS: could not send to the host: {result}");
            }
        }

        private void OnPeerConnectionEstablished(ref OnPeerConnectionEstablishedInfo data)
        {
            if (data.RemoteUserId == _remoteUserId)
            {
                SetLocalConnectionState(LocalConnectionState.Started, false);
            }
        }

        private void OnPeerConnectionClosed(ref OnRemoteConnectionClosedInfo data)
        {
            if (data.RemoteUserId == _remoteUserId)
            {
                StopConnection();
            }
        }
    }
}
