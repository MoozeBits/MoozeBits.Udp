using MoozeBits.Udp.Protocol;

namespace MoozeBits.Udp.Serialization;

public interface IDataPacketCodec
{
    int HeaderSize { get; }

    int Encode(
        PacketHeader header,
        DataPacketHeader dataHeader,
        ReadOnlySpan<byte> payload,
        Span<byte> destination
    );

    ReadOnlySpan<byte> Decode(
        ReadOnlySpan<byte> datagram,
        out PacketHeader header,
        out DataPacketHeader dataHeader
    );
}
