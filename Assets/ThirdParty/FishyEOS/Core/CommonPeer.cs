using System;
using Epic.OnlineServices;
using Epic.OnlineServices.P2P;
using UnityEngine;

namespace FishNet.Transporting.FishyEOSPlugin
{
    /// State and P2P send/receive shared by the server and client peers.
    internal abstract class CommonPeer
    {
        // One buffer for every packet read: FishNet handles a packet before the next is read.
        private readonly byte[] _receiveBuffer = new byte[P2PInterface.MAX_PACKET_SIZE];

        private LocalConnectionState _connectionState = LocalConnectionState.Stopped;

        protected FishyEOS Transport { get; private set; }

        internal void Initialize(FishyEOS transport)
        {
            Transport = transport;
        }

        internal LocalConnectionState GetLocalConnectionState()
        {
            return _connectionState;
        }

        protected virtual void SetLocalConnectionState(LocalConnectionState connectionState, bool server)
        {
            if (connectionState == _connectionState) return;

            _connectionState = connectionState;
            if (server)
            {
                Transport.HandleServerConnectionState(new ServerConnectionStateArgs(connectionState, Transport.Index));
            }
            else
            {
                Transport.HandleClientConnectionState(new ClientConnectionStateArgs(connectionState, Transport.Index));
            }
        }

        protected Result Send(ProductUserId localUserId, ProductUserId remoteUserId, SocketId socketId,
            byte channelId, ArraySegment<byte> segment)
        {
            P2PInterface p2p = FishyEOS.P2P;
            if (p2p == null || _connectionState != LocalConnectionState.Started) return Result.InvalidState;

            bool reliable = channelId == (byte)Channel.Reliable;
            SendPacketOptions options = new SendPacketOptions
            {
                LocalUserId = localUserId,
                RemoteUserId = remoteUserId,
                SocketId = socketId,
                Channel = channelId,
                Data = segment,
                Reliability = reliable ? PacketReliability.ReliableOrdered : PacketReliability.UnreliableUnordered,
                AllowDelayedDelivery = reliable
            };
            return p2p.SendPacket(ref options);
        }

        /// <summary>
        /// Reads the next waiting packet into the shared buffer. The data is valid only until the next call.
        /// </summary>
        protected bool Receive(ProductUserId localUserId, out ProductUserId remoteUserId,
            out ArraySegment<byte> data, out Channel channel)
        {
            remoteUserId = null;
            data = default;
            channel = Channel.Unreliable;
            P2PInterface p2p = FishyEOS.P2P;
            if (p2p == null) return false;

            ReceivePacketOptions options = new ReceivePacketOptions
            {
                LocalUserId = localUserId,
                MaxDataSizeBytes = (uint)_receiveBuffer.Length
            };
            SocketId socketId = default;
            Result result = p2p.ReceivePacket(ref options, ref remoteUserId, ref socketId, out byte channelByte,
                new ArraySegment<byte>(_receiveBuffer), out uint written);
            if (result == Result.NotFound) return false;

            if (result != Result.Success)
            {
                Debug.LogError($"FishyEOS: could not receive a packet: {result}");
                return false;
            }

            data = new ArraySegment<byte>(_receiveBuffer, 0, (int)written);
            channel = (Channel)channelByte;
            return true;
        }
    }
}
