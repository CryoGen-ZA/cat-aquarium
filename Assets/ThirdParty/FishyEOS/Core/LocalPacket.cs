using System;
using FishNet.Utility.Performance;

namespace FishNet.Transporting.FishyEOSPlugin
{
    /// A packet between the host's server and its own client, which never goes through EOS.
    internal readonly struct LocalPacket
    {
        public readonly byte[] Data;
        public readonly int Length;
        public readonly Channel Channel;

        /// Copies the data into a pooled array; whoever takes the packet out returns it with <see cref="Release"/>.
        public LocalPacket(ArraySegment<byte> data, byte channelId)
        {
            Data = ByteArrayPool.Retrieve(data.Count);
            Length = data.Count;
            Buffer.BlockCopy(data.Array, data.Offset, Data, 0, Length);
            Channel = (Channel)channelId;
        }

        public ArraySegment<byte> Segment => new ArraySegment<byte>(Data, 0, Length);

        public void Release()
        {
            ByteArrayPool.Store(Data);
        }
    }
}
