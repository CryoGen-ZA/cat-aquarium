using System;
using System.Collections.Generic;

namespace FishNet.Transporting.FishyEOSPlugin
{
    /// The host's own client, which talks to its server in memory instead of through EOS.
    internal class ClientHostPeer : CommonPeer
    {
        private readonly Queue<LocalPacket> _incoming = new Queue<LocalPacket>();
        private ServerPeer _server;

        internal bool StartConnection(ServerPeer server)
        {
            if (GetLocalConnectionState() != LocalConnectionState.Stopped) return false;
            if (server.GetLocalConnectionState() != LocalConnectionState.Started) return false;

            _server = server;
            _server.SetClientHostPeer(this);
            SetLocalConnectionState(LocalConnectionState.Starting, false);
            SetLocalConnectionState(LocalConnectionState.Started, false);
            return true;
        }

        internal bool StopConnection()
        {
            LocalConnectionState state = GetLocalConnectionState();
            if (state == LocalConnectionState.Stopped || state == LocalConnectionState.Stopping) return false;

            SetLocalConnectionState(LocalConnectionState.Stopping, false);
            while (_incoming.Count > 0)
            {
                _incoming.Dequeue().Release();
            }

            SetLocalConnectionState(LocalConnectionState.Stopped, false);
            _server.SetClientHostPeer(null);
            return true;
        }

        protected override void SetLocalConnectionState(LocalConnectionState connectionState, bool server)
        {
            base.SetLocalConnectionState(connectionState, server);
            _server.HandleClientHostConnectionStateChange(connectionState);
        }

        internal void IterateIncoming()
        {
            if (GetLocalConnectionState() != LocalConnectionState.Started) return;

            while (_incoming.Count > 0)
            {
                LocalPacket packet = _incoming.Dequeue();
                Transport.HandleClientReceivedDataArgs(new ClientReceivedDataArgs(packet.Segment, packet.Channel,
                    Transport.Index));
                packet.Release();
            }
        }

        internal void ReceivedFromLocalServer(LocalPacket packet)
        {
            if (GetLocalConnectionState() != LocalConnectionState.Started)
            {
                packet.Release();
                return;
            }

            _incoming.Enqueue(packet);
        }

        internal void SendToServer(byte channelId, ArraySegment<byte> segment)
        {
            if (GetLocalConnectionState() != LocalConnectionState.Started) return;

            _server.ReceivedFromClientHost(new LocalPacket(segment, channelId));
        }
    }
}
