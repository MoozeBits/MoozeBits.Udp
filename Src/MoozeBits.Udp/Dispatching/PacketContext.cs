using MoozeBits.Udp.Protocol;
using MoozeBits.Udp.Transport;

namespace MoozeBits.Udp.Dispatching;

public readonly record struct PacketContext(
    PacketHeader Header,
    DataPacketHeader DataHeader,
    UdpPeer Peer
);
